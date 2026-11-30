using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

[DefaultExecutionOrder(-20)]
public sealed class DigitalTwinPresentation : MonoBehaviour
{
    private const int StageLayer = 29;
    private const int StageDeviceLayer = 30;
    private const int DeviceMask = 1 << StageDeviceLayer;
    private const int StageMask = (1 << StageLayer) | DeviceMask;
    private const float StationFrameWidth = .71f;
    private const float StationFrameHeight = .72f;
    private const float ChargerApproach = .12f;
    private const float ChargerFrameWidth = .32f;
    private const float ChargerFrameHeight = .42f;
    private static readonly Color Backdrop = new Color32(7, 18, 32, 255);
    private static readonly Color Mint = new Color32(117, 235, 191, 255);
    private static readonly Color Blue = new Color32(130, 193, 255, 255);
    private static readonly Color Amber = new Color32(255, 202, 119, 255);
    private static readonly Color Rose = new Color32(255, 151, 152, 255);

    [SerializeField] private ModelManager model;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private Light daylight;
    [SerializeField] private Canvas dashboardCanvas;
    [SerializeField] private StationDataGenerate dataSource;
    [SerializeField] private Shader surfaceShader;
    [SerializeField] private Shader lineShader;

    private readonly Dictionary<Material, Material> finishes = new Dictionary<Material, Material>();
    private readonly List<(Renderer renderer, Material[] materials)> originalMaterials = new List<(Renderer, Material[])>();
    private readonly List<(GameObject target, int layer)> originalLayers = new List<(GameObject, int)>();
    private readonly List<MeshRenderer> hiddenBaseParts = new List<MeshRenderer>();
    private readonly Dictionary<Transform, List<Renderer>> mapMiniatures = new Dictionary<Transform, List<Renderer>>();
    private readonly List<DeviceMarker> markers = new List<DeviceMarker>();
    private PhysicsRaycaster raycaster;
    private CameraClearFlags originalClear;
    private Color originalBackground, originalAmbient;
    private AmbientMode originalAmbientMode;
    private float originalShadowDistance, originalReflections;
    private int originalMask, originalEventMask;
    private bool originalDaylight, originalFog;
    private Transform inspectedModel;
    private MeshRenderer formerPavement;
    private MeshRenderer parkingLines;
    private GameObject stageRoot;
    private GameObject markerRoot;
    private GameObject parkedVehicles;
    private ChargingVehicleModel vehicleModel;
    private Light keyLight, rimLight;
    private Material platformSurface, gridSurface, edgeSurface, outlineSurface;
    private Mesh platformMesh, gridMesh;
    private LineRenderer outline;
    private Vector3 stageOffset;
    private DeviceMarker selected;
    private bool initializedStation;
    private float nextStatusUpdate;
    private float lastAspect;

    private sealed class DeviceMarker
    {
        public ChargerClick Charger;
        public BoxCollider Body;
        public RectTransform Label;
        public Image Dot;
        public Image Leader;
        public Color Status;
        public GameObject Vehicle;
    }

    private void Awake()
    {
        foreach (var marker in FindObjectsOfType<UIClick>())
        {
            if (marker.gameObject.scene != gameObject.scene || marker.ChargerScene == null) continue;
            var station = marker.ChargerScene.transform;
            if (mapMiniatures.ContainsKey(station)) continue;
            var renderers = new List<Renderer>();
            foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                renderers.Add(renderer);
            }
            mapMiniatures.Add(station, renderers);
            // Keep the model available for ID assignment and station navigation.
            marker.ChargerScene.SetActive(true);
        }
    }

    private void Start()
    {
        if (model == null || viewCamera == null || dashboardCanvas == null ||
            surfaceShader == null || lineShader == null)
        {
            enabled = false;
            return;
        }

        raycaster = viewCamera.GetComponent<PhysicsRaycaster>();
        AddMapAttribution();
        var chargingGuns = new HashSet<string>();
        var stationGuns = new List<string[]>();
        var stations = new List<Transform>(mapMiniatures.Keys);
        stations.Sort((a, b) => a.parent.GetSiblingIndex().CompareTo(b.parent.GetSiblingIndex()));
        foreach (var station in stations)
        {
            var pivot = station.parent;
            var devices = station.GetComponentsInChildren<ChargerClick>();
            System.Array.Sort(devices, (a, b) => string.CompareOrdinal(a.gunID, b.gunID));
            int firstChargingIndex = devices.Length <= 2 ? 0 : pivot.GetSiblingIndex() % 2;
            var ids = new List<string>(devices.Length);
            for (int index = 0; index < devices.Length; index++)
            {
                string id = devices[index].gunID;
                if (string.IsNullOrEmpty(id)) continue;
                ids.Add(id);
                if (index % 2 == firstChargingIndex) chargingGuns.Add(id);
            }
            if (ids.Count > 0) stationGuns.Add(ids.ToArray());

            var cameraPoint = pivot.Find("editViewPoint");
            var destination = pivot.Find("editModelPosition");
            if (cameraPoint == null || destination == null) continue;

            Matrix4x4 finalPose = pivot.localToWorldMatrix * Matrix4x4.TRS(
                pivot.InverseTransformPoint(destination.position),
                Quaternion.Inverse(pivot.rotation) * destination.rotation, destination.localScale);
            var bounds = Measure(station, finalPose);
            if (bounds.size.sqrMagnitude < .01f) continue;
            var rotation = ViewingAngle(cameraPoint.forward, -18f, 34f);
            cameraPoint.SetPositionAndRotation(
                FittedPosition(WithPlatform(bounds), rotation, StationFrameWidth, StationFrameHeight), rotation);
        }
        if (dataSource != null) dataSource.ConfigureDemoGuns(chargingGuns, stationGuns);
    }

    private void SetStationVisible(Transform station, bool visible)
    {
        if (!mapMiniatures.TryGetValue(station, out var renderers)) return;
        foreach (var renderer in renderers)
            if (renderer != null) renderer.forceRenderingOff = !visible;
    }

    private void AddMapAttribution()
    {
        var mapFrame = dashboardCanvas.transform.Find("Frame");
        var reference = dashboardCanvas.GetComponentInChildren<TMP_Text>();
        if (mapFrame == null || reference == null) return;

        var item = new GameObject("底图来源", typeof(RectTransform));
        item.SetActive(false);
        item.layer = dashboardCanvas.gameObject.layer;
        var label = item.AddComponent<TextMeshProUGUI>();
        label.font = reference.font;
        label.text = "© OpenStreetMap contributors  ·  openstreetmap.org/copyright";
        label.fontSize = 13f;
        label.color = new Color32(178, 198, 210, 255);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        var rect = label.rectTransform;
        rect.SetParent(mapFrame, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(25, 23);
        rect.sizeDelta = new Vector2(485, 29);
        item.SetActive(true);
    }

    private void LateUpdate()
    {
        if (!model.IsInEditMode)
        {
            if (inspectedModel != null) LeaveStation();
            return;
        }

        if (inspectedModel == null)
        {
            if (model.miniatureModel == null) return;
            EnterStation(model.miniatureModel);
        }
        if (parkedVehicles != null && parkedVehicles.activeSelf == model.isInChargerFocus)
            parkedVehicles.SetActive(!model.isInChargerFocus);
        if (model.IsMoving) return;
        if (!initializedStation) BuildStation();
        if (!initializedStation) return;

        stageRoot.transform.position = inspectedModel.position + stageOffset;
        if (Mathf.Abs(lastAspect - viewCamera.aspect) > .01f && !model.isInChargerFocus)
            FrameStation();

        if (!model.isInChargerFocus) selected = null;

        if (Time.unscaledTime >= nextStatusUpdate)
        {
            nextStatusUpdate = Time.unscaledTime + .5f;
            foreach (var device in markers)
            {
                var data = dataSource != null ? dataSource.GetSingleChargerDataByID(device.Charger.gunID) : null;
                device.Status = StatusColor(data);
                if (device.Vehicle != null)
                    device.Vehicle.SetActive(OptimizedUIRuntime.IsCharging(data));
            }
        }
        RefreshMarkers();
    }

    private void EnterStation(Transform station)
    {
        inspectedModel = station;
        SetStationVisible(station, true);
        originalClear = viewCamera.clearFlags;
        originalBackground = viewCamera.backgroundColor;
        originalMask = viewCamera.cullingMask;
        viewCamera.clearFlags = CameraClearFlags.SolidColor;
        viewCamera.backgroundColor = Backdrop;
        // The dashboard uses a screen-space overlay, so only the two stage layers need camera rendering.
        viewCamera.cullingMask = StageMask;
        if (raycaster != null)
        {
            originalEventMask = raycaster.eventMask;
            raycaster.eventMask = DeviceMask;
        }

        originalAmbientMode = RenderSettings.ambientMode;
        originalAmbient = RenderSettings.ambientLight;
        originalReflections = RenderSettings.reflectionIntensity;
        originalFog = RenderSettings.fog;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(105, 134, 160, 255);
        RenderSettings.reflectionIntensity = .3f;
        RenderSettings.fog = false;
        originalShadowDistance = QualitySettings.shadowDistance;
        if (daylight != null)
        {
            originalDaylight = daylight.enabled;
            daylight.enabled = false;
        }

        var cameraDirection = model.editViewPoint.forward;
        var flat = Vector3.ProjectOnPlane(cameraDirection, Vector3.up).normalized;
        var across = Vector3.Cross(Vector3.up, flat);
        keyLight = MakeLight("展台主光", flat + across * .55f + Vector3.down * 1.45f,
            new Color32(222, 236, 255, 255), 1.24f, LightShadows.Soft);
        rimLight = MakeLight("展台轮廓光", -flat - across * .65f + Vector3.down * .52f,
            new Color32(119, 215, 228, 255), .90f, LightShadows.None);

        foreach (var child in station.GetComponentsInChildren<Transform>(true))
        {
            originalLayers.Add((child.gameObject, child.gameObject.layer));
            child.gameObject.layer = child.GetComponent<ChargerClick>() != null ? StageDeviceLayer : StageLayer;
        }
        foreach (var renderer in station.GetComponentsInChildren<MeshRenderer>())
        {
            if (!IsSceneMesh(renderer)) continue;
            var materials = renderer.sharedMaterials;
            if (materials.Length == 1 && materials[0] != null && materials[0].name == "0010_Snow")
                parkingLines = renderer;
            if (IsRoundBasePart(materials))
            {
                if (materials[0].name == "Polished_Concrete_New") formerPavement = renderer;
                hiddenBaseParts.Add(renderer);
                renderer.enabled = false;
                continue;
            }
            var toned = new Material[materials.Length];
            for (int index = 0; index < toned.Length; index++)
                toned[index] = CoolFinish(materials[index]);
            originalMaterials.Add((renderer, materials));
            renderer.sharedMaterials = toned;
        }
    }

    private void BuildStation()
    {
        var bounds = Measure(inspectedModel, inspectedModel.localToWorldMatrix);
        if (bounds.size.sqrMagnitude < .01f) return;
        var platform = WithPlatform(bounds);
        stageRoot = new GameObject("数字孪生展台") { layer = StageLayer };
        stageRoot.transform.SetParent(transform, false);
        float floor = formerPavement != null ? formerPavement.bounds.center.y : bounds.min.y;
        var origin = new Vector3(bounds.center.x, floor, bounds.center.z);
        stageOffset = origin - inspectedModel.position;
        stageRoot.transform.position = origin;
        float depth = Mathf.Max(.15f, Mathf.Min(bounds.size.x, bounds.size.z) * .028f);
        float width = platform.extents.x, length = platform.extents.z;
        platformSurface = MakeSurface(new Color32(29, 56, 73, 255), .32f);
        gridSurface = MakeLineMaterial(new Color32(29, 54, 74, 155));
        gridSurface.SetFloat("_FadeRadius", Mathf.Max(width, length) * (19f / 7f));
        edgeSurface = MakeLineMaterial(new Color32(60, 156, 179, 255));
        outlineSurface = MakeLineMaterial(Mint);
        var rim = ChamferedRim(width, length, Mathf.Min(width, length) * .11f, -.10f * depth);
        platformMesh = DeckMesh(rim, depth);
        AddMesh("展台底座", platformMesh, platformSurface);
        gridMesh = FloorGrid(width, length, -depth * 1.29f);
        AddMesh("展台地面网格", gridMesh, gridSurface);
        var edge = MakeLine("展台边缘", stageRoot.transform, edgeSurface, Mathf.Min(width, length) * .009f);
        edge.loop = true;
        edge.positionCount = rim.Length;
        for (int index = 0; index < rim.Length; index++)
            edge.SetPosition(index, rim[index] + Vector3.up * (.04f * depth));

        outline = MakeLine("选中设备高亮", stageRoot.transform, outlineSurface, .055f);
        outline.loop = true;
        outline.positionCount = 8;
        outline.gameObject.SetActive(false);
        markerRoot = new GameObject("场景设备标签", typeof(RectTransform));
        markerRoot.layer = dashboardCanvas.gameObject.layer;
        markerRoot.transform.SetParent(dashboardCanvas.transform, false);
        var markerRect = (RectTransform)markerRoot.transform;
        markerRect.anchorMin = Vector2.zero;
        markerRect.anchorMax = Vector2.one;
        markerRect.offsetMin = markerRect.offsetMax = Vector2.zero;
        var reference = dashboardCanvas.GetComponentInChildren<TMP_Text>();
        foreach (var charger in inspectedModel.GetComponentsInChildren<ChargerClick>())
        {
            var body = charger.GetComponent<BoxCollider>();
            if (body == null || charger.cameraDestination == null) continue;
            markers.Add(CreateDeviceMarker(charger, body, reference != null ? reference.font : null));
        }
        var cameraRight = model.editViewPoint.right;
        markers.Sort((a, b) => Vector3.Dot(a.Body.bounds.center - b.Body.bounds.center, cameraRight).CompareTo(0));
        BuildParkedVehicles();
        initializedStation = true;
        nextStatusUpdate = 0;
        FrameStation();
    }

    private void BuildParkedVehicles()
    {
        if (parkingLines == null || markers.Count == 0) return;

        var firstCharger = markers[0].Body.bounds.center;
        var lastCharger = markers[markers.Count - 1].Body.bounds.center;
        var right = Vector3.ProjectOnPlane(lastCharger - firstCharger, Vector3.up).normalized;
        if (right == Vector3.zero)
            right = Vector3.ProjectOnPlane(model.editViewPoint.right, Vector3.up).normalized;

        var towardParking = Vector3.Cross(right, Vector3.up);
        var centerOfRow = (firstCharger + lastCharger) * .5f;
        if (Vector3.Dot(towardParking, parkingLines.bounds.center - centerOfRow) < 0)
            towardParking = -towardParking;

        float left = float.PositiveInfinity, rightEdge = float.NegativeInfinity;
        float near = float.PositiveInfinity, far = float.NegativeInfinity;
        foreach (var corner in Corners(parkingLines.localBounds))
        {
            var world = parkingLines.transform.TransformPoint(corner);
            float lateral = Vector3.Dot(world, right);
            float depth = Vector3.Dot(world, towardParking);
            left = Mathf.Min(left, lateral);
            rightEdge = Mathf.Max(rightEdge, lateral);
            near = Mathf.Min(near, depth);
            far = Mathf.Max(far, depth);
        }

        float bayWidth = (rightEdge - left) / markers.Count;
        float scale = Mathf.Min(bayWidth * .69f / 1.99f, (far - near) * .74f / 4.30f);
        if (scale <= .01f) return;
        float middleDepth = (near + far) * .5f;
        float ground = parkingLines.bounds.center.y + .025f;
        var rotation = Quaternion.LookRotation(-towardParking);
        parkedVehicles = new GameObject("在充车辆") { layer = StageLayer };
        parkedVehicles.transform.SetParent(stageRoot.transform, false);
        if (vehicleModel == null) vehicleModel = new ChargingVehicleModel(surfaceShader);

        for (int index = 0; index < markers.Count; index++)
        {
            var device = markers[index];
            var position = right * (left + (index + .5f) * bayWidth) + towardParking * middleDepth + Vector3.up * ground;
            device.Vehicle = vehicleModel.Create(device.Charger.gunID + " 充电车辆", parkedVehicles.transform,
                index + inspectedModel.parent.GetSiblingIndex(), position, rotation, scale);
            device.Vehicle.SetActive(false);
        }
    }

    private void FrameStation()
    {
        lastAspect = viewCamera.aspect;
        var bounds = WithPlatform(Measure(inspectedModel, inspectedModel.localToWorldMatrix));
        var rotation = model.editViewPoint.rotation;
        viewCamera.transform.SetPositionAndRotation(
            FittedPosition(bounds, rotation, StationFrameWidth, StationFrameHeight), rotation);
        QualitySettings.shadowDistance = Mathf.Max(originalShadowDistance, Vector3.Distance(viewCamera.transform.position, bounds.center) + bounds.size.magnitude);
    }

    internal bool TryFrameCharger(ChargerClick charger, out Pose pose, out float fieldOfView)
    {
        pose = default;
        fieldOfView = 0f;
        if (charger == null || !initializedStation || viewCamera.orthographic) return false;
        var device = markers.Find(marker => marker.Charger == charger);
        if (device == null) return false;

        var bounds = device.Body.bounds;
        var start = viewCamera.transform.position;
        var offset = bounds.center - start;
        float distance = offset.magnitude;
        if (distance <= bounds.extents.magnitude + viewCamera.nearClipPlane) return false;

        var forward = offset / distance;
        var rotation = Quaternion.LookRotation(forward, Vector3.up);
        var right = rotation * Vector3.right;
        var up = rotation * Vector3.up;
        // Preserve the station viewpoint and do most of the framing with the lens.
        float travel = Mathf.Min(distance * ChargerApproach, distance - bounds.extents.magnitude - viewCamera.nearClipPlane);
        var position = start + forward * travel;
        float slope = 0f;
        foreach (var corner in Corners(bounds))
        {
            var delta = corner - position;
            float depth = Vector3.Dot(delta, forward);
            float horizontal = Mathf.Abs(Vector3.Dot(delta, right)) / (depth * viewCamera.aspect * ChargerFrameWidth);
            float vertical = Mathf.Abs(Vector3.Dot(delta, up)) / (depth * ChargerFrameHeight);
            slope = Mathf.Max(slope, Mathf.Max(horizontal, vertical));
        }
        float stationFieldOfView = viewCamera.fieldOfView;
        fieldOfView = Mathf.Clamp(2f * Mathf.Atan(slope) * Mathf.Rad2Deg, Mathf.Min(12f, stationFieldOfView), stationFieldOfView);
        pose = new Pose(position, rotation);
        selected = device;
        return true;
    }

    private DeviceMarker CreateDeviceMarker(ChargerClick charger, BoxCollider body, TMP_FontAsset font)
    {
        var badge = new GameObject(charger.gunID, typeof(RectTransform), typeof(Image), typeof(Button));
        badge.layer = markerRoot.layer;
        var rect = (RectTransform)badge.transform;
        rect.SetParent(markerRoot.transform, false);
        rect.sizeDelta = new Vector2(57, 22);
        var background = badge.GetComponent<Image>();
        background.color = new Color32(15, 30, 47, 240);
        var button = badge.GetComponent<Button>();
        button.targetGraphic = background;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(charger.Focus);
        var dotObject = new GameObject("状态", typeof(RectTransform), typeof(Image));
        dotObject.layer = badge.layer;
        var dot = dotObject.GetComponent<Image>();
        dot.raycastTarget = false;
        dot.rectTransform.SetParent(rect, false);
        dot.rectTransform.sizeDelta = new Vector2(3, 12);
        dot.rectTransform.anchoredPosition = new Vector2(-22, 0);

        var labelObject = new GameObject("设备编号", typeof(RectTransform));
        labelObject.layer = badge.layer;
        labelObject.SetActive(false);
        var text = labelObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.raycastTarget = false;
        text.fontSize = 13;
        text.alignment = TextAlignmentOptions.Center;
        text.text = charger.gunID;
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.sizeDelta = new Vector2(48, 22);
        text.rectTransform.anchoredPosition = new Vector2(3, 0);
        labelObject.SetActive(true);

        var leaderObject = new GameObject("定位连线", typeof(RectTransform), typeof(Image));
        leaderObject.layer = badge.layer;
        var leader = leaderObject.GetComponent<Image>();
        leader.raycastTarget = false;
        leader.rectTransform.SetParent(rect, false);
        leader.rectTransform.anchorMin = leader.rectTransform.anchorMax = new Vector2(.5f, 0);
        leader.rectTransform.pivot = new Vector2(.5f, 1);
        leader.rectTransform.anchoredPosition = Vector2.zero;
        return new DeviceMarker
        {
            Charger = charger, Body = body, Label = rect, Dot = dot, Leader = leader, Status = Blue
        };
    }

    private void RefreshMarkers()
    {
        if (markerRoot == null) return;
        var root = (RectTransform)markerRoot.transform;
        for (int index = 0; index < markers.Count; index++)
        {
            var device = markers[index];
            var bounds = device.Body.bounds;
            Vector3 top = bounds.center + Vector3.up * (bounds.extents.y * 1.06f);
            var viewport = viewCamera.WorldToViewportPoint(top);
            bool show = !model.isInChargerFocus && viewport.z > 0 && viewport.x > .24f && viewport.x < .76f &&
                viewport.y > .16f && viewport.y < .80f;
            device.Label.gameObject.SetActive(show);
            if (!show) continue;
            Vector2 point = root.rect.min + Vector2.Scale(new Vector2(viewport.x, viewport.y), root.rect.size);
            float rise = index % 2 == 0 ? 43f : 18f;
            device.Label.anchoredPosition = point + new Vector2(0, rise);
            device.Dot.color = device.Status;
            device.Leader.rectTransform.sizeDelta = new Vector2(1f, rise - 11f);
            device.Leader.color = new Color(device.Status.r, device.Status.g, device.Status.b, .65f);
        }

        outline.gameObject.SetActive(selected != null);
        if (selected == null) return;
        var subject = selected.Body.bounds;
        outlineSurface.color = selected.Status;
        outline.widthMultiplier = Mathf.Max(.025f, subject.size.y * .012f);
        float yFloor = subject.min.y + subject.size.y * .035f;
        var frame = ChamferedRim(subject.extents.x * 1.22f, subject.extents.z * 1.31f, subject.extents.z * .25f, yFloor);
        var offset = new Vector3(subject.center.x, 0, subject.center.z) - stageRoot.transform.position;
        for (int index = 0; index < frame.Length; index++)
            outline.SetPosition(index, frame[index] + offset);
    }

    private static Color StatusColor(SingleChargerAllData data)
    {
        var status = data?.gunData?.status ?? "";
        if (status.Contains("故障") || status.Contains("停运") || status.Contains("损坏")) return Rose;
        if (data?.sensorData != null && data.sensorData.temperature >= StationDataGenerate.HighTemperatureThreshold) return Amber;
        return OptimizedUIRuntime.IsCharging(data) ? Mint : Blue;
    }

    private void LeaveStation()
    {
        SetStationVisible(inspectedModel, false);
        markers.Clear();
        foreach (var (renderer, materials) in originalMaterials)
            if (renderer != null) renderer.sharedMaterials = materials;
        originalMaterials.Clear();
        foreach (var renderer in hiddenBaseParts)
            if (renderer != null) renderer.enabled = true;
        hiddenBaseParts.Clear();
        formerPavement = null;
        parkingLines = null;
        foreach (var (target, layer) in originalLayers)
            if (target != null) target.layer = layer;
        originalLayers.Clear();

        viewCamera.clearFlags = originalClear;
        viewCamera.backgroundColor = originalBackground;
        viewCamera.cullingMask = originalMask;
        if (raycaster != null) raycaster.eventMask = originalEventMask;
        RenderSettings.ambientMode = originalAmbientMode;
        RenderSettings.ambientLight = originalAmbient;
        RenderSettings.reflectionIntensity = originalReflections;
        RenderSettings.fog = originalFog;
        QualitySettings.shadowDistance = originalShadowDistance;
        if (daylight != null) daylight.enabled = originalDaylight;

        if (keyLight != null) keyLight.enabled = false;
        if (rimLight != null) rimLight.enabled = false;
        if (stageRoot != null) stageRoot.SetActive(false);
        if (markerRoot != null) markerRoot.SetActive(false);
        Destroy(keyLight != null ? keyLight.gameObject : null);
        Destroy(rimLight != null ? rimLight.gameObject : null);
        Destroy(stageRoot);
        parkedVehicles = null;
        Destroy(markerRoot);
        Destroy(platformMesh);
        Destroy(gridMesh);
        Destroy(platformSurface);
        Destroy(gridSurface);
        Destroy(edgeSurface);
        Destroy(outlineSurface);
        selected = null;
        initializedStation = false;
        inspectedModel = null;
    }

    private void OnDisable()
    {
        if (inspectedModel != null && viewCamera != null) LeaveStation();
    }

    private void OnDestroy()
    {
        vehicleModel?.Release();
        foreach (var finish in finishes.Values) Destroy(finish);
    }

    private Light MakeLight(string label, Vector3 direction, Color color, float intensity, LightShadows shadows)
    {
        var root = new GameObject(label) { layer = StageLayer };
        root.transform.SetParent(transform, false);
        root.transform.rotation = Quaternion.LookRotation(direction);
        var light = root.AddComponent<Light>();
        light.type = LightType.Directional;
        light.renderMode = LightRenderMode.ForcePixel;
        light.cullingMask = StageMask;
        light.color = color;
        light.intensity = intensity;
        light.shadows = shadows;
        light.shadowStrength = .62f;
        return light;
    }

    private Material CoolFinish(Material source)
    {
        if (source == null) return null;
        if (finishes.TryGetValue(source, out var finish)) return finish;

        Color from = source.HasProperty("_Color") ? source.GetColor("_Color") :
            source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.gray;
        float lightness = .2126f * from.r + .7152f * from.g + .0722f * from.b;
        var dark = new Color32(30, 52, 71, 255);
        var light = new Color32(159, 191, 204, 255);
        Color tone = Color.Lerp(dark, light, Mathf.Pow(lightness, 1.45f));
        if (from.r > .58f && from.g > .48f && from.b < from.g * .53f)
            tone = new Color32(60, 147, 157, 255);
        finish = MakeSurface(tone, .22f);
        finishes.Add(source, finish);
        return finish;
    }

    private Material MakeSurface(Color tone, float smoothness)
    {
        var material = new Material(surfaceShader) { color = tone };
        material.SetFloat("_Glossiness", smoothness);
        material.SetFloat("_Metallic", .12f);
        return material;
    }

    private Material MakeLineMaterial(Color color) => new Material(lineShader) { color = color };

    private void AddMesh(string label, Mesh mesh, Material material)
    {
        var part = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer)) { layer = StageLayer };
        part.transform.SetParent(stageRoot.transform, false);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static LineRenderer MakeLine(string label, Transform parent, Material material, float width)
    {
        var item = new GameObject(label) { layer = StageLayer };
        item.transform.SetParent(parent, false);
        var line = item.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = false;
        line.widthMultiplier = width;
        line.numCornerVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    private static Bounds WithPlatform(Bounds modelBounds)
    {
        modelBounds.Expand(new Vector3(modelBounds.size.x * .12f, 0, modelBounds.size.z * .18f));
        return modelBounds;
    }

    private static bool IsSceneMesh(MeshRenderer renderer) =>
        renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.GetComponentInParent<Canvas>() == null;

    // These three imported surfaces form the original circular pedestal. Parking stripes use their own mesh.
    private static bool IsRoundBasePart(Material[] materials)
    {
        if (materials.Length != 1 || materials[0] == null) return false;
        string name = materials[0].name;
        return name == "Asphalt_New" || name == "Polished_Concrete_New" || name == "edge_color676062255";
    }

    private static Bounds Measure(Transform station, Matrix4x4 pose)
    {
        var bounds = new Bounds(pose.MultiplyPoint3x4(Vector3.zero), Vector3.zero);
        bool hasPoint = false;
        var toStage = pose * station.worldToLocalMatrix;
        foreach (var renderer in station.GetComponentsInChildren<MeshRenderer>())
        {
            if (!IsSceneMesh(renderer) || IsRoundBasePart(renderer.sharedMaterials)) continue;
            var toWorld = toStage * renderer.localToWorldMatrix;
            foreach (var corner in Corners(renderer.localBounds))
            {
                var point = toWorld.MultiplyPoint3x4(corner);
                if (hasPoint) bounds.Encapsulate(point);
                else bounds = new Bounds(point, Vector3.zero);
                hasPoint = true;
            }
        }
        return bounds;
    }

    private Vector3 FittedPosition(Bounds bounds, Quaternion rotation, float width, float height)
    {
        var right = rotation * Vector3.right;
        var up = rotation * Vector3.up;
        var forward = rotation * Vector3.forward;
        float slope = Mathf.Tan(viewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        float distance = viewCamera.nearClipPlane + 1f;
        foreach (var corner in Corners(bounds))
        {
            var relative = corner - bounds.center;
            float depth = Vector3.Dot(forward, relative);
            float horizontal = Mathf.Abs(Vector3.Dot(right, relative)) / (slope * viewCamera.aspect * width);
            float vertical = Mathf.Abs(Vector3.Dot(up, relative)) / (slope * height);
            distance = Mathf.Max(distance, Mathf.Max(horizontal, vertical) - depth);
        }
        return bounds.center - forward * distance;
    }

    private static Quaternion ViewingAngle(Vector3 heading, float azimuth, float elevation)
    {
        var flat = Vector3.ProjectOnPlane(heading, Vector3.up).normalized;
        if (flat.sqrMagnitude < .001f) flat = Vector3.forward;
        var direction = Quaternion.AngleAxis(azimuth, Vector3.up) * flat;
        return Quaternion.LookRotation(direction + Vector3.down * Mathf.Tan(elevation * Mathf.Deg2Rad));
    }

    private static IEnumerable<Vector3> Corners(Bounds bounds)
    {
        for (int corner = 0; corner < 8; corner++)
            yield return bounds.center + new Vector3(
                (corner & 1) == 0 ? -bounds.extents.x : bounds.extents.x,
                (corner & 2) == 0 ? -bounds.extents.y : bounds.extents.y,
                (corner & 4) == 0 ? -bounds.extents.z : bounds.extents.z);
    }

    private static Vector3[] ChamferedRim(float x, float z, float cut, float y) => new[]
    {
        new Vector3(-x + cut, y, -z), new Vector3(-x, y, -z + cut),
        new Vector3(-x, y, z - cut), new Vector3(-x + cut, y, z),
        new Vector3(x - cut, y, z), new Vector3(x, y, z - cut),
        new Vector3(x, y, -z + cut), new Vector3(x - cut, y, -z)
    };

    private static Mesh DeckMesh(Vector3[] rim, float depth)
    {
        var vertices = new List<Vector3>(41) { new Vector3(0, rim[0].y, 0) };
        vertices.AddRange(rim);
        var triangles = new List<int>(72);
        for (int index = 0; index < rim.Length; index++)
        {
            int next = (index + 1) % rim.Length;
            triangles.AddRange(new[] { 0, index + 1, next + 1 });
            int side = vertices.Count;
            vertices.AddRange(new[] { rim[index], rim[index] - Vector3.up * depth, rim[next] - Vector3.up * depth, rim[next] });
            triangles.AddRange(new[] { side, side + 2, side + 3, side, side + 1, side + 2 });
        }
        return MeshFrom("展台底座网格", vertices, triangles);
    }

    private static Mesh FloorGrid(float x, float z, float y)
    {
        float gap = Mathf.Max(x, z) / 7;
        float stroke = gap * .027f;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int index = -19; index <= 19; index++)
        {
            float offset = index * gap, extent = gap * 19;
            AddGridStrip(vertices, triangles, new Vector3(offset - stroke, y, -extent), new Vector3(offset + stroke, y, extent));
            AddGridStrip(vertices, triangles, new Vector3(-extent, y, offset - stroke), new Vector3(extent, y, offset + stroke));
        }
        return MeshFrom("地面网格", vertices, triangles);
    }

    private static void AddGridStrip(List<Vector3> vertices, List<int> triangles, Vector3 min, Vector3 max)
    {
        int first = vertices.Count;
        vertices.AddRange(new[] { min, new Vector3(min.x, min.y, max.z), max, new Vector3(max.x, min.y, min.z) });
        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
    }

    private static Mesh MeshFrom(string label, List<Vector3> vertices, List<int> triangles)
    {
        var mesh = new Mesh { name = label };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
