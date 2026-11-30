using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
public partial class OptimizedUIRuntime : MonoBehaviour
{
    private static readonly Color Ink = new Color32(237, 246, 247, 255);
    private static readonly Color Muted = new Color32(160, 181, 190, 255);
    private static readonly Color Surface = new Color32(15, 30, 42, 248);
    private static readonly Color Line = new Color32(52, 76, 88, 255);
    private static readonly Color Tile = new Color32(27, 47, 60, 255);
    private static readonly Color Mint = new Color32(117, 235, 191, 255);
    private static readonly Color Blue = new Color32(130, 193, 255, 255);
    private static readonly Color Amber = new Color32(255, 202, 119, 255);
    private static readonly Color Rose = new Color32(255, 151, 152, 255);
    private static readonly Vector2 TopLeft = new Vector2(0, 1);
    private static readonly Vector2 TopRight = Vector2.one;
    private static readonly Vector2 Top = new Vector2(.5f, 1);
    private static readonly Vector2 Bottom = new Vector2(.5f, 0);
    private static readonly Vector2 BottomRight = new Vector2(1, 0);
    private const float LeftWidth = 304f;
    private const float RightWidth = 328f;
    private const float Gutter = 24f;
    private const float PanelTop = 120f;

    [SerializeField] private Font dashboardFont;
    [SerializeField] private Font fallbackFont;

    private UIManager manager;
    private ModelManager model;
    private StationDataGenerate station;
    private HolographicController hologram;
    private DeepSeekDiagnosisClient deepSeekDiagnosis;
    private GraphicRaycaster raycaster;
    private Image stationFade;
    private PointerEventData pointer;
    private EventSystem pointerEventSystem;
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private int pointerFrame = -1;
    private bool pointerOverDashboard;

    private Texture2D roundedTexture;
    private Sprite roundedSprite;
    private TMP_FontAsset dashboardTextFont;
    private TMP_FontAsset fallbackTextFont;
    private TMP_Text modeText, updatedText, mapLocation, fleetTotal, chargingCount, idleCount, faultCount, health, warranty;
    private TMP_Text stationName, stationId, stationLocation, stationStatus, stationSummary, focusTitle;
    private TMP_Text focusStatus, focusConnector, focusUpdated, historyEmpty;
    private TMP_Text[] stationValues, sensorValues;
    private RectTransform chargingBar, idleBar, faultBar, historyContent, diagnostics;
    private TMP_Text diagnosticsText;
    private TMP_InputField diagnosisKeyInput;
    private RectTransform diagnosisKeySummary, diagnosisKeyEditor;
    private TMP_Text diagnosisKeyStatus, diagnosisKeyButtonLabel, diagnosisKeyNotice;
    private Button deleteDiagnosisKey;
    private string savedDiagnosisKey;
    private ScrollRect diagnosticsScroll;
    private string lastDiagnostic;
    private Button startDiagnosis;
    private Button mapBack, stationBack;
    private EquipmentList mapEquipment, stationEquipment;
    private readonly List<SingleChargerAllData> equipment = new List<SingleChargerAllData>();
    private readonly Dictionary<string, ChargerClick> stationModels = new Dictionary<string, ChargerClick>();
    private readonly Dictionary<string, ChargerLocation> mapModels = new Dictionary<string, ChargerLocation>();
    private readonly List<FaultRecord> history = new List<FaultRecord>();
    private Transform activeModel;
    private ChargerClick pendingCharger;
    private string selectedGunId;
    private float nextRefresh;
    private View view;

    private enum View { None, Map, Station, Charger }
    private enum EquipmentState { Idle, Charging, Fault, Unknown }

    private sealed class EquipmentList
    {
        public RectTransform Panel;
        public ScrollRect Scroll;
        public TMP_Text Summary, Empty, FilterText;
        public Button Filter;
        public bool AttentionOnly, StationOnly;
        public readonly List<EquipmentRow> Rows = new List<EquipmentRow>();
    }

    private sealed class EquipmentRow
    {
        public RectTransform Rect;
        public TMP_Text Id, State, Reading;
        public Image Dot;
        public Button Button;
        public ChargerLocation Location;
    }

    private struct ChargerLocation
    {
        public ChargerClick Charger;
        public UIClick Marker;
    }

    private void Awake()
    {
        manager = FindObjectOfType<UIManager>();
        model = FindObjectOfType<ModelManager>();
        station = FindObjectOfType<StationDataGenerate>();
        deepSeekDiagnosis = FindObjectOfType<DeepSeekDiagnosisClient>();
        hologram = FindObjectOfType<HolographicController>();
        raycaster = GetComponent<GraphicRaycaster>();
        if (manager == null || model == null)
        {
            enabled = false;
            return;
        }

        // The scene keeps its authored UI objects for Inspector references.
        foreach (Transform child in transform)
        {
            child.name = "Legacy_" + child.name;
            child.gameObject.SetActive(false);
        }

        manager.Dashboard = this;
        transform.localScale = Vector3.one;
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        dashboardTextFont = CreateTextFont(dashboardFont);
        fallbackTextFont = CreateTextFont(fallbackFont);
        if (dashboardTextFont != null && fallbackTextFont != null)
            dashboardTextFont.fallbackFontAssetTable = new List<TMP_FontAsset> { fallbackTextFont };
        CreateRoundedSprite();
        BuildDashboard();
    }

    private void Start()
    {
        foreach (var marker in FindObjectsOfType<UIClick>())
        {
            if (marker.ChargerScene == null) continue;
            foreach (var charger in marker.ChargerScene.GetComponentsInChildren<ChargerClick>())
            {
                if (!string.IsNullOrEmpty(charger.gunID))
                    mapModels[charger.gunID] = new ChargerLocation { Charger = charger, Marker = marker };
            }
        }
        IndexChartStations();
    }

    private void LateUpdate()
    {
        if (pendingCharger != null && model.CanFocusCharger)
        {
            var charger = pendingCharger;
            pendingCharger = null;
            charger.Focus();
        }

        bool isFocus = model.isInChargerFocus;
        View currentView = isFocus ? View.Charger : model.IsInEditMode ? View.Station : View.Map;
        mapBack.interactable = !model.IsTransitioning;
        stationBack.interactable = !model.IsTransitioning;

        if (currentView != view)
        {
            if (deepSeekDiagnosis != null && view == View.Charger && currentView != View.Charger)
            {
                deepSeekDiagnosis.Cancel();
                selectedGunId = null;
            }
            view = currentView;
            modeText.text = view == View.Map ? "地图总览" : view == View.Station ? "站点详情" : "设备详情";
            if (view == View.Map)
            {
                activeModel = null;
                stationModels.Clear();
            }
            else if (view == View.Station && activeModel != model.miniatureModel)
            {
                BindStationModels();
            }
            nextRefresh = 0;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && !model.IsTransitioning)
        {
            if (diagnostics != null && diagnostics.gameObject.activeSelf)
                CloseDiagnostics();
            else if (isFocus)
                model.ExitChargerFocus();
            else if (model.IsInEditMode)
                ReturnToMap();
        }

        UpdateDiagnostics();
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 1f;
        RefreshData();
    }

    // Only graphics on this canvas block a map gesture. World-space station markers stay clickable.
    public bool IsPointerOverDashboard()
    {
        if (!isActiveAndEnabled || EventSystem.current == null) return false;
        if (pointerFrame == Time.frameCount) return pointerOverDashboard;

        if (pointerEventSystem != EventSystem.current)
        {
            pointerEventSystem = EventSystem.current;
            pointer = new PointerEventData(pointerEventSystem);
        }
        pointer.position = Input.mousePosition;
        hits.Clear();
        raycaster.Raycast(pointer, hits);
        pointerOverDashboard = hits.Count > 0;
        pointerFrame = Time.frameCount;
        return pointerOverDashboard;
    }

    public void SelectCharger(string gunId)
    {
        if (selectedGunId != gunId) deepSeekDiagnosis?.Cancel();
        selectedGunId = gunId;
        history.Clear();
        var records = station?.GetSingleChargerDataByID(gunId)?.faultData;
        if (records != null)
        {
            foreach (var record in records)
                if (record != null) history.Add(record);
            history.Sort((a, b) => b.occurTime.CompareTo(a.occurTime));
        }
        BuildHistoryRows();
        nextRefresh = 0;
    }

    private void BuildDashboard()
    {
        BuildHeader();

        var overview = Empty("Frame", transform);
        Stretch(overview, Vector2.zero, Vector2.zero);
        BuildOverview(overview);
        mapEquipment = BuildEquipmentPanel(overview, "设备告警", false);
        BuildHint(overview, "左键拖动  /  右键旋转  /  滚轮缩放  /  点击站点查看详情");

        var stationLeft = SidePanel(transform, "ChargerStationLeftFrame", false, 520);
        BuildStation(stationLeft);
        stationEquipment = BuildEquipmentPanel(transform, "站内设备", true);
        var stationRight = stationEquipment.Panel;
        stationRight.name = "ChargerStationRightFrame";
        BuildHint(stationLeft, "点击设备列表或模型中的充电桩", new Vector2(LeftWidth / 2, -16));

        var focusLeft = SidePanel(transform, "LeftFrame", false, 540);
        var focusRight = SidePanel(transform, "RightFrame", true, 550);
        BuildDevice(focusLeft, focusRight);
        if (showCharts)
        {
            powerChart = BuildChart(stationRight, "站点功率趋势", "模拟电表 · kW", true);
            temperatureChart = BuildChart(focusLeft, "单桩温度趋势", "°C", true);
        }

        mapBack = CreateBack("ReturnMapButton", "返回地图   /   Esc", ReturnToMap);
        stationBack = CreateBack("ReturnEditButton", "返回站点   /   Esc", model.ExitChargerFocus);
        if (deepSeekDiagnosis != null || hologram != null) BuildDiagnostics();

        manager.Frame = overview.gameObject;
        manager.ChargerStationLeftFrame = stationLeft.gameObject;
        manager.ChargerStationRightFrame = stationRight.gameObject;
        manager.LeftFrame = focusLeft.gameObject;
        manager.RightFrame = focusRight.gameObject;
        manager.ReturnMapButton = mapBack.gameObject;
        manager.ReturnEditButton = stationBack.gameObject;

        stationLeft.gameObject.SetActive(false);
        stationRight.gameObject.SetActive(false);
        focusLeft.gameObject.SetActive(false);
        focusRight.gameObject.SetActive(false);
        mapBack.gameObject.SetActive(false);
        stationBack.gameObject.SetActive(false);
    }

    private void BuildHeader()
    {
        var header = SurfaceRect("导航栏", transform, Surface);
        header.anchorMin = TopLeft;
        header.anchorMax = TopRight;
        header.pivot = Top;
        header.anchoredPosition = new Vector2(0, -22);
        header.sizeDelta = new Vector2(-2 * Gutter, 74);
        var mark = SurfaceRect("品牌图形", header, Mint, false);
        At(mark, 16, 16, 42, 42);
        var upper = Solid("上笔画", mark, Surface);
        At(upper, 18, 7, 5, 16);
        upper.localRotation = Quaternion.Euler(0, 0, -33);
        var lower = Solid("下笔画", mark, Surface);
        At(lower, 21, 19, 5, 16);
        lower.localRotation = Quaternion.Euler(0, 0, -33);
        At(Solid("横笔画", mark, Surface), 13, 19, 16, 5);
        Label(header, "充电设施运维", 26, Ink, 71, 10, 290, 35, true);
        Label(header, "充电桩数字孪生", 14, Muted, 72, 45, 260, 19);

        var mode = SurfaceRect("当前位置", header, Tile, false);
        Place(mode, Top, Top, new Vector2(0, -17), new Vector2(150, 40));
        modeText = FitLabel(mode, "地图总览", 17, Ink, TextAlignmentOptions.Center, true);

        var source = SurfaceRect("数据来源", header, Tile, false);
        Place(source, TopRight, TopRight, new Vector2(-143, -21), new Vector2(109, 32));
        At(Solid("模拟标记", source, Amber, true), 10, 12, 8, 8);
        Label(source, "模拟数据", 15, Amber, 23, 2, 78, 28, true);
        updatedText = NewLabel(header, "等待数据", 16, Muted, TextAlignmentOptions.MidlineRight);
        Place(updatedText.rectTransform, TopRight, TopRight, new Vector2(-18, -15), new Vector2(119, 44));
    }

    private void BuildOverview(RectTransform parent)
    {
        var panel = SidePanel(parent, "区域总览", false, 521);
        Label(panel, "区域总览", 22, Ink, 18, 14, 270, 32, true);
        mapLocation = Label(panel, "等待数据", 16, Muted, 19, 52, 268, 27);
        Divider(panel, LeftWidth, 93);

        Label(panel, "监测设备", 15, Muted, 19, 109, 170, 25);
        fleetTotal = Label(panel, "—", 50, Ink, 16, 132, 215, 70, true);
        Label(panel, "台", 16, Muted, 21, 195, 70, 22);

        var track = SurfaceRect("状态分布", panel, Tile, false);
        At(track, 18, 232, LeftWidth - 36, 9);
        chargingBar = Solid("充电中", track, Mint);
        idleBar = Solid("空闲", track, Blue);
        faultBar = Solid("故障停运", track, Rose);

        chargingCount = LegendRow(panel, "充电中", Mint, 260);
        idleCount = LegendRow(panel, "空闲", Blue, 306);
        faultCount = LegendRow(panel, "故障停运", Rose, 352);
        health = Metric(panel, "平均健康度", 18, 407, 128, 73, Mint);
        warranty = Metric(panel, "脱保设备", 158, 407, 128, 73, Amber);
        Label(panel, $"高温告警阈值  {StationDataGenerate.HighTemperatureThreshold:0} °C", 14, Muted, 19, 488, 266, 24);
        if (showCharts) stationBars = BuildChart(panel, "各站设备状态", "台", false);
    }

    private TMP_Text LegendRow(RectTransform panel, string label, Color color, float y)
    {
        var row = SurfaceRect(label, panel, Tile, false);
        At(row, 18, y, LeftWidth - 36, 39);
        At(Solid("状态", row, color, true), 12, 15, 9, 9);
        Label(row, label, 16, Ink, 30, 0, 150, 39);
        return Label(row, "—", 20, color, 183, 0, 70, 39, true, TextAlignmentOptions.MidlineRight);
    }

    private void BuildStation(RectTransform panel)
    {
        Label(panel, "站点运行", 22, Ink, 18, 14, 270, 35, true);
        stationName = Label(panel, "—", 20, Ink, 18, 56, 270, 28, true);
        stationId = Label(panel, "—", 15, Muted, 19, 88, 266, 24);
        stationLocation = Label(panel, "—", 15, Muted, 19, 117, 266, 24);
        stationStatus = Label(panel, "—", 15, Mint, 19, 145, 266, 27);
        Divider(panel, LeftWidth, 183);
        stationValues = new[]
        {
            Metric(panel, "实时功率", 18, 203, 268, 81, Mint),
            Metric(panel, "总电压", 18, 298, 128, 77, Ink),
            Metric(panel, "总电流", 158, 298, 128, 77, Ink),
            Metric(panel, "累计电量", 18, 387, 268, 80, Ink)
        };
        stationSummary = Label(panel, "—", 15, Muted, 19, 477, 266, 29);
    }

    private void BuildDevice(RectTransform left, RectTransform right)
    {
        Label(left, "设备遥测", 22, Ink, 18, 14, 270, 35, true);
        focusUpdated = Label(left, "等待数据", 15, Muted, 19, 52, 266, 27);
        Divider(left, LeftWidth, 92);
        sensorValues = new[]
        {
            Metric(left, "温度", 18, 111, 268, 84, Ink),
            Metric(left, "湿度", 18, 207, 128, 76, Ink),
            Metric(left, "环境噪声", 158, 207, 128, 76, Ink),
            Metric(left, "浸水读数", 18, 295, 128, 76, Ink),
            Metric(left, "气压", 158, 295, 128, 76, Ink),
            Metric(left, "烟雾浓度", 18, 383, 128, 76, Ink),
            Metric(left, "输出功率", 158, 383, 128, 76, Mint)
        };
        Label(left, "采样显示每秒刷新", 14, Muted, 19, 479, 266, 24);

        Label(right, "设备档案", 22, Ink, 18, 14, 292, 35, true);
        focusTitle = Label(right, "—", 33, Ink, 17, 55, 290, 45, true);
        focusStatus = Label(right, "—", 17, Mint, 19, 105, 292, 27, true);
        focusConnector = Label(right, "—", 15, Muted, 19, 142, 292, 27);
        Divider(right, RightWidth, 188);
        Label(right, "故障记录", 20, Ink, 18, 199, 292, 32, true);
        var scroll = VerticalScroll(right, "故障列表", 18, 244, 292, 284);
        historyContent = scroll.content;
        historyEmpty = Label(right, "暂无故障记录", 16, Muted, 19, 257, 290, 38);
    }

    private EquipmentList BuildEquipmentPanel(Transform parent, string title, bool stationOnly)
    {
        var panel = SidePanel(parent, title, true, 537);
        Label(panel, title, 22, Ink, 18, 14, 292, 34, true);
        var list = new EquipmentList
        {
            Panel = panel,
            StationOnly = stationOnly,
            AttentionOnly = !stationOnly,
            Summary = Label(panel, "等待数据", 15, Muted, 19, 52, 292, 26),
            Scroll = VerticalScroll(panel, "设备列表", 18, 137, 292, 347),
            Empty = Label(panel, "", 16, Muted, 19, 153, 292, 35)
        };
        var filter = MakeButton("筛选", panel, "", () => ToggleFilter(list), out var filterText);
        At((RectTransform)filter.transform, 18, 85, 292, 37);
        list.FilterText = filterText;
        list.Filter = filter;
        UpdateFilterLabel(list);
        Divider(panel, RightWidth, 500);
        Label(panel, "点击设备定位到 3D 模型", 14, Muted, 18, 505, 292, 25);
        return list;
    }

    private void ToggleFilter(EquipmentList list)
    {
        list.AttentionOnly = !list.AttentionOnly;
        UpdateFilterLabel(list);
        list.Scroll.verticalNormalizedPosition = 1;
        RefreshEquipmentList(list);
    }

    private void UpdateFilterLabel(EquipmentList list)
    {
        list.FilterText.text = list.AttentionOnly ? "仅看异常   /   切换为全部" : "全部设备   /   切换为异常";
        list.FilterText.color = list.AttentionOnly ? Amber : Ink;
        ApplyButtonPalette(list.Filter, list.AttentionOnly ? new Color32(72, 57, 43, 255) : Tile);
    }

    private void BindStationModels()
    {
        activeModel = model.miniatureModel;
        stationModels.Clear();
        if (activeModel == null) return;
        foreach (var charger in activeModel.GetComponentsInChildren<ChargerClick>())
        {
            if (!string.IsNullOrEmpty(charger.gunID))
                stationModels[charger.gunID] = charger;
        }
        stationEquipment.Scroll.verticalNormalizedPosition = 1;
    }

    private void RefreshData()
    {
        var data = station != null ? station.stationData : null;
        updatedText.text = data != null && data.lastUpdateTime != default
            ? data.lastUpdateTime.ToString("HH:mm:ss") : "等待数据";

        equipment.Clear();
        if (station != null && station.allSingleChargerData != null)
            foreach (var item in station.allSingleChargerData)
                if (item?.gunData != null && !string.IsNullOrEmpty(item.gunData.gunID))
                    equipment.Add(item);

        float now = Time.unscaledTime;
        if (showCharts) RecordChartSamples(data, now);
        if (view == View.Map)
        {
            RefreshOverview(data);
            RefreshEquipmentList(mapEquipment);
            if (showCharts) RefreshStationBars();
        }
        else if (view == View.Station)
        {
            RefreshStation(data);
            RefreshEquipmentList(stationEquipment);
            if (showCharts) RefreshTrend(powerChart, powerSamples, now, 1f, Mint);
        }
        else
        {
            RefreshDevice();
            if (showCharts)
            {
                RecentSamples samples = null;
                if (selectedGunId != null) temperatures.TryGetValue(selectedGunId, out samples);
                RefreshTrend(temperatureChart, samples, now, 2f, Blue, StationDataGenerate.HighTemperatureThreshold);
            }
        }
    }

    private void RefreshOverview(ChargingStationData data)
    {
        mapLocation.text = data?.location == null ? "等待区域数据" : $"{data.location.province}  {data.location.city}";
        int charging = 0, idle = 0, fault = 0;
        int healthSamples = 0;
        float healthTotal = 0;
        foreach (var item in equipment)
        {
            switch (GetState(item))
            {
                case EquipmentState.Charging: charging++; break;
                case EquipmentState.Idle: idle++; break;
                case EquipmentState.Fault: fault++; break;
            }
            if (item.sensorData != null && !string.IsNullOrEmpty(item.gunData.status))
            {
                healthTotal += OverviewData.GetChargerHealth(item);
                healthSamples++;
            }
        }
        fleetTotal.text = data == null ? "—" : equipment.Count.ToString("N0");
        chargingCount.text = data == null ? "—" : charging.ToString();
        idleCount.text = data == null ? "—" : idle.ToString();
        faultCount.text = data == null ? "—" : fault.ToString();
        float averageHealth = healthTotal / Mathf.Max(1, healthSamples);
        health.text = healthSamples == 0 ? "—" : $"{averageHealth:F1}%";
        health.color = healthSamples == 0 ? Muted : averageHealth >= 80 ? Mint : averageHealth >= 60 ? Amber : Rose;
        warranty.text = data == null ? "—" : $"{station.GetOutOfWarrantyChargerCount()} 台";
        float count = Mathf.Max(equipment.Count, 1);
        SetBar(chargingBar, 0, charging / count);
        SetBar(idleBar, charging / count, (charging + idle) / count);
        SetBar(faultBar, (charging + idle) / count, (charging + idle + fault) / count);
    }

    private void RefreshStation(ChargingStationData data)
    {
        stationName.text = data?.stationName ?? "—";
        stationId.text = data?.stationID ?? "—";
        stationLocation.text = data?.location == null ? "—" : $"{data.location.city} · {data.location.address}";
        stationStatus.text = data?.status ?? "—";
        stationSummary.text = $"本站模型设备  {stationModels.Count} 台";
        var electric = data?.electricParams;
        stationValues[0].text = electric == null ? "—" : $"{electric.power:F1} kW";
        stationValues[1].text = electric == null ? "—" : $"{electric.voltage:F1} V";
        stationValues[2].text = electric == null ? "—" : $"{electric.current:F1} A";
        stationValues[3].text = electric == null ? "—" : $"{electric.energyTotal:N0} kWh";
    }

    private void RefreshEquipmentList(EquipmentList list)
    {
        int total = 0, alerts = 0, shown = 0;
        foreach (var item in equipment)
        {
            string gunId = item.gunData.gunID;
            ChargerLocation location;
            if (list.StationOnly)
            {
                if (!stationModels.TryGetValue(gunId, out var target)) continue;
                location = new ChargerLocation { Charger = target };
            }
            else
            {
                mapModels.TryGetValue(gunId, out location);
            }
            total++;
            bool attention = NeedsAttention(item);
            if (attention) alerts++;
            if (list.AttentionOnly && !attention) continue;

            var row = shown < list.Rows.Count ? list.Rows[shown] : AddEquipmentRow(list, shown);
            row.Location = location;
            row.Rect.gameObject.SetActive(true);
            row.Button.interactable = location.Charger != null;
            row.Id.text = gunId;
            var state = GetState(item);
            row.State.text = HasHighTemperature(item)
                ? state == EquipmentState.Fault ? "停运 · 高温" : "高温告警"
                : StateLabel(state);
            row.State.color = row.Dot.color = StateColor(item);
            row.Reading.text = item.sensorData == null ? "—" : $"{item.sensorData.temperature:F1} °C";
            shown++;
        }
        for (int i = shown; i < list.Rows.Count; i++) list.Rows[i].Rect.gameObject.SetActive(false);
        SetContentHeight(list.Scroll, shown * 61);
        list.Summary.text = $"异常 {alerts} 台  /  共 {total} 台";
        list.Empty.text = total == 0 ? "暂无设备数据" : "当前没有异常设备";
        list.Empty.gameObject.SetActive(shown == 0);
    }

    private EquipmentRow AddEquipmentRow(EquipmentList list, int index)
    {
        var row = new EquipmentRow();
        row.Button = MakeButton("打开设备", list.Scroll.content, null, () => LocateCharger(row.Location), out _);
        row.Rect = (RectTransform)row.Button.transform;
        At(row.Rect, 0, index * 61, 290, 54);
        row.Dot = Solid("状态点", row.Rect, Muted, true).GetComponent<Image>();
        At(row.Dot.rectTransform, 12, 22, 9, 9);
        row.Id = Label(row.Rect, "—", 18, Ink, 30, 3, 144, 27, true);
        row.State = Label(row.Rect, "—", 14, Muted, 31, 29, 142, 20);
        row.Reading = Label(row.Rect, "—", 16, Ink, 155, 0, 107, 54, true,
            TextAlignmentOptions.MidlineRight);
        Label(row.Rect, "›", 21, Mint, 268, 0, 16, 54, true, TextAlignmentOptions.Center);
        list.Rows.Add(row);
        return row;
    }

    private void LocateCharger(ChargerLocation location)
    {
        if (location.Charger == null || model.IsTransitioning) return;
        if (location.Marker == null)
        {
            location.Charger.Focus();
            return;
        }

        if (model.IsInEditMode) return;
        location.Marker.OpenStation();
        if (model.IsInEditMode || model.IsTransitioning) pendingCharger = location.Charger;
    }

    internal void SetStationFade(float opacity)
    {
        if (stationFade == null)
        {
            var overlay = Empty("站点转场", transform);
            Stretch(overlay, Vector2.zero, Vector2.zero);
            var canvas = overlay.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1000;
            overlay.gameObject.AddComponent<GraphicRaycaster>();
            stationFade = Graphic("淡入淡出遮罩", overlay, new Color32(7, 18, 32, 255), false, true);
            Stretch(stationFade.rectTransform, Vector2.zero, Vector2.zero);
        }
        var color = stationFade.color;
        color.a = opacity;
        stationFade.color = color;
        stationFade.transform.parent.gameObject.SetActive(opacity > 0f);
    }

    private void RefreshDevice()
    {
        var item = station?.GetSingleChargerDataByID(selectedGunId);
        var gun = item?.gunData;
        var sensor = item?.sensorData;
        focusTitle.text = gun?.gunID ?? selectedGunId ?? "—";
        focusStatus.text = HasHighTemperature(item)
            ? $"{StateLabel(GetState(item))}  /  高温告警" : gun?.status ?? "暂无设备数据";
        focusStatus.color = StateColor(item);
        focusConnector.text = gun?.connectorType ?? "—";
        focusUpdated.text = sensor == null || sensor.lastSensorUpdate == default
            ? "暂无传感器数据" : $"最近采样  {sensor.lastSensorUpdate:HH:mm:ss}";

        sensorValues[0].text = sensor == null ? "—" : $"{sensor.temperature:F1} °C";
        sensorValues[0].color = HasHighTemperature(item) ? Amber : Ink;
        sensorValues[1].text = sensor == null ? "—" : $"{sensor.humidity:F1} %";
        sensorValues[2].text = sensor == null ? "—" : $"{sensor.noiseLevel:F1} dB";
        sensorValues[3].text = sensor == null ? "—" : $"{sensor.moisture:F1} %";
        sensorValues[4].text = sensor == null ? "—" : $"{sensor.airPressure:F0} hPa";
        sensorValues[5].text = sensor == null ? "—" : $"{sensor.smokeDensity:F3} %";
        sensorValues[6].text = gun == null ? "—" : $"{gun.currentPower:F1} kW";
    }

    private void BuildHistoryRows()
    {
        foreach (Transform row in historyContent)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        for (int i = 0; i < history.Count; i++)
        {
            var record = history[i];
            var row = SurfaceRect("故障记录", historyContent, Tile, false);
            At(row, 0, i * 83, 290, 75);
            Label(row, $"{record.faultCode}   {record.severity}", 15, Amber, 11, 5, 265, 20, true);
            Label(row, record.description, 15, Ink, 11, 25, 265, 24);
            Label(row, record.occurTime.ToString("MM-dd HH:mm"), 13, Muted, 11, 50, 265, 19);
        }
        var scroll = historyContent.GetComponentInParent<ScrollRect>(true);
        SetContentHeight(scroll, history.Count * 83);
        scroll.verticalNormalizedPosition = 1;
        historyEmpty.gameObject.SetActive(history.Count == 0);
    }

    private void BuildDiagnostics()
    {
        var button = MakeButton("打开诊断", transform, "AI 诊断", ToggleDiagnostics, out _);
        Place((RectTransform)button.transform, BottomRight, BottomRight, new Vector2(-Gutter, 24), new Vector2(114, 42));
        diagnostics = SurfaceRect("AI 诊断面板", transform, Surface);
        bool hasDeepSeek = deepSeekDiagnosis != null;
        Place(diagnostics, Bottom, Bottom, new Vector2(0, 79), new Vector2(556, 190));
        Label(diagnostics, deepSeekDiagnosis == null ? "AI 诊断" : "DeepSeek 诊断", 19, Ink, 17, 10, 300, 31, true);
        var close = MakeButton("关闭诊断", diagnostics, "关闭", CloseDiagnostics, out _);
        At((RectTransform)close.transform, 465, 10, 75, 32);
        if (hasDeepSeek)
        {
            startDiagnosis = MakeButton("开始诊断", diagnostics, "开始诊断", DiagnoseSelectedCharger, out _);
            At((RectTransform)startDiagnosis.transform, 345, 10, 109, 32);
            BuildDiagnosisKeyInput();
        }
        diagnosticsScroll = VerticalScroll(diagnostics, "诊断内容", 17, 51, 522, 124);
        diagnosticsText = Label(diagnosticsScroll.content, "等待诊断记录", 16, Ink, 1, 0, 510, 124,
            false, TextAlignmentOptions.TopLeft);
        diagnosticsText.richText = deepSeekDiagnosis == null;
        diagnosticsText.enableWordWrapping = true;
        diagnosticsText.overflowMode = TextOverflowModes.Overflow;
        if (hasDeepSeek)
        {
            savedDiagnosisKey = DeepSeekCredentialStore.Read();
            SetDiagnosisKeyEditing(false);
        }
        else
        {
            hologram.statusText = diagnosticsText;
        }
        lastDiagnostic = diagnosticsText.text;
        diagnostics.gameObject.SetActive(false);
    }

    private void BuildDiagnosisKeyInput()
    {
        diagnosisKeySummary = Empty("API Key 状态", diagnostics);
        At(diagnosisKeySummary, 17, 51, 522, 33);
        diagnosisKeyStatus = Label(diagnosisKeySummary, "", 15, Muted, 0, 0, 345, 33);
        var edit = MakeButton("更换 API Key", diagnosisKeySummary, "设置 API Key",
            () => SetDiagnosisKeyEditing(true), out diagnosisKeyButtonLabel);
        At((RectTransform)edit.transform, 372, 0, 150, 33);

        diagnosisKeyEditor = Empty("API Key 设置", diagnostics);
        At(diagnosisKeyEditor, 17, 51, 522, 118);
        var field = SurfaceRect("DeepSeek API Key", diagnosisKeyEditor, Tile);
        At(field, 0, 0, 522, 38);
        var viewport = Empty("密钥视口", field);
        Stretch(viewport, new Vector2(10, 3), new Vector2(-10, -3));
        viewport.gameObject.AddComponent<RectMask2D>();
        var placeholder = FitLabel(viewport, "输入你自己的 DeepSeek API Key", 16, Muted, TextAlignmentOptions.MidlineLeft);
        var value = FitLabel(viewport, "", 16, Ink, TextAlignmentOptions.MidlineLeft);
        value.overflowMode = TextOverflowModes.Overflow;

        diagnosisKeyInput = field.gameObject.AddComponent<TMP_InputField>();
        diagnosisKeyInput.targetGraphic = field.GetComponent<Image>();
        diagnosisKeyInput.textViewport = viewport;
        diagnosisKeyInput.textComponent = value;
        diagnosisKeyInput.placeholder = placeholder;
        diagnosisKeyInput.contentType = TMP_InputField.ContentType.Password;
        diagnosisKeyInput.characterLimit = 512;
        diagnosisKeyInput.richText = false;

        var save = MakeButton("保存 API Key", diagnosisKeyEditor, "保存", SaveDiagnosisKey, out _);
        ApplyButtonPalette(save, new Color(.10f, .30f, .29f));
        At((RectTransform)save.transform, 444, 46, 78, 33);
        var cancel = MakeButton("取消修改密钥", diagnosisKeyEditor, "取消", () => SetDiagnosisKeyEditing(false), out _);
        At((RectTransform)cancel.transform, 356, 46, 78, 33);
        deleteDiagnosisKey = MakeButton("删除 API Key", diagnosisKeyEditor, "删除密钥", DeleteDiagnosisKey, out _);
        At((RectTransform)deleteDiagnosisKey.transform, 0, 46, 104, 33);
        diagnosisKeyNotice = Label(diagnosisKeyEditor, "", 14, Muted, 0, 85, 522, 23);
    }

    private void ToggleDiagnostics()
    {
        if (diagnostics.gameObject.activeSelf)
        {
            CloseDiagnostics();
            return;
        }
        diagnostics.gameObject.SetActive(true);
        if (deepSeekDiagnosis != null) SetDiagnosisKeyEditing(string.IsNullOrEmpty(savedDiagnosisKey));
    }

    private void CloseDiagnostics()
    {
        if (deepSeekDiagnosis != null) SetDiagnosisKeyEditing(false);
        diagnostics.gameObject.SetActive(false);
    }

    private void SetDiagnosisKeyEditing(bool editing)
    {
        bool hasKey = !string.IsNullOrEmpty(savedDiagnosisKey);
        diagnosisKeyInput.DeactivateInputField();
        diagnosisKeyInput.SetTextWithoutNotify("");
        diagnosisKeyEditor.gameObject.SetActive(editing);
        diagnosisKeySummary.gameObject.SetActive(!editing);
        deleteDiagnosisKey.gameObject.SetActive(hasKey);
        diagnosisKeyStatus.text = !hasKey ? "未设置 API Key" :
            DeepSeekCredentialStore.CanPersist ? "API Key 已保存" : "API Key 已设置 · 本次运行";
        diagnosisKeyStatus.color = hasKey ? Mint : Muted;
        diagnosisKeyButtonLabel.text = hasKey ? "更换 API Key" : "设置 API Key";
        diagnosisKeyNotice.color = Muted;
        diagnosisKeyNotice.text = DeepSeekCredentialStore.CanPersist
            ? "密钥保存在当前 Windows 账户中"
            : "密钥仅在本次运行有效";
        float resultTop = editing ? 173 : 95;
        diagnostics.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, resultTop + 139);
        At((RectTransform)diagnosticsScroll.transform, 17, resultTop, 522, 124);
    }

    private void SaveDiagnosisKey()
    {
        var key = diagnosisKeyInput.text.Trim();
        if (!DeepSeekDiagnosisClient.IsValidApiKey(key))
        {
            diagnosisKeyNotice.text = "请输入有效的 DeepSeek API Key。";
            diagnosisKeyNotice.color = Amber;
            return;
        }
        if (DeepSeekCredentialStore.CanPersist && !DeepSeekCredentialStore.Save(key))
        {
            diagnosisKeyNotice.text = "无法保存密钥，请检查 Windows 凭据管理器。";
            diagnosisKeyNotice.color = Amber;
            return;
        }
        savedDiagnosisKey = key;
        deepSeekDiagnosis.Cancel();
        SetDiagnosisKeyEditing(false);
    }

    private void DeleteDiagnosisKey()
    {
        if (DeepSeekCredentialStore.CanPersist && !DeepSeekCredentialStore.Delete())
        {
            diagnosisKeyNotice.text = "无法从 Windows 凭据管理器删除密钥。";
            diagnosisKeyNotice.color = Amber;
            return;
        }
        savedDiagnosisKey = null;
        deepSeekDiagnosis.Cancel();
        SetDiagnosisKeyEditing(false);
    }

    private void UpdateDiagnostics()
    {
        if (deepSeekDiagnosis != null && diagnosticsText != null)
        {
            var charger = model.isInChargerFocus ? station?.GetSingleChargerDataByID(selectedGunId) : null;
            startDiagnosis.interactable = charger?.sensorData != null && !deepSeekDiagnosis.IsRunning && !model.IsTransitioning;
            diagnosticsText.text = deepSeekDiagnosis.DisplayText ?? (charger == null
                ? "请选择一台充电桩，再开始诊断。"
                : charger.sensorData == null
                    ? $"{selectedGunId}  ·  暂无传感器数据。"
                    : $"{selectedGunId}  ·  模拟数据\n点击「开始诊断」分析当前设备。");
            switch (deepSeekDiagnosis.Severity)
            {
                case "fault": diagnosticsText.color = Rose; break;
                case "warning": diagnosticsText.color = Amber; break;
                default: diagnosticsText.color = Ink; break;
            }
        }
        if (diagnosticsText == null || diagnosticsText.text == lastDiagnostic) return;
        lastDiagnostic = diagnosticsText.text;
        float height = diagnosticsText.GetPreferredValues(lastDiagnostic, 510, 0).y + 6;
        diagnosticsText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        SetContentHeight(diagnosticsScroll, height);
        diagnosticsScroll.verticalNormalizedPosition = 1;
        if (deepSeekDiagnosis == null) diagnostics.gameObject.SetActive(true);
    }

    private void DiagnoseSelectedCharger()
    {
        if (deepSeekDiagnosis == null || !model.isInChargerFocus || model.IsTransitioning ||
            string.IsNullOrEmpty(selectedGunId)) return;
        var charger = station?.GetSingleChargerDataByID(selectedGunId);
        if (charger?.sensorData != null)
            _ = deepSeekDiagnosis.DiagnoseAsync(charger, GetState(charger) == EquipmentState.Fault, savedDiagnosisKey);
    }

    private void ReturnToMap()
    {
        model.ExitEditing();
        if (deepSeekDiagnosis != null)
        {
            deepSeekDiagnosis.Cancel();
            CloseDiagnostics();
            return;
        }
        if (hologram == null) return;
        hologram.ResetAnalysisText();
        lastDiagnostic = null;
        UpdateDiagnostics();
        diagnostics.gameObject.SetActive(false);
    }

    private static EquipmentState GetState(SingleChargerAllData item)
    {
        string status = item?.gunData?.status ?? "";
        if (status.Contains("故障") || status.Contains("停运") || status.Contains("损坏")) return EquipmentState.Fault;
        if (status.Contains("充电") && !status.Contains("空闲")) return EquipmentState.Charging;
        if (status.Contains("空闲") || status.Contains("待机")) return EquipmentState.Idle;
        return EquipmentState.Unknown;
    }

    private static bool HasHighTemperature(SingleChargerAllData item) =>
        item?.sensorData != null && item.sensorData.temperature >= StationDataGenerate.HighTemperatureThreshold;

    internal static bool IsCharging(SingleChargerAllData item) =>
        GetState(item) == EquipmentState.Charging;

    private static bool NeedsAttention(SingleChargerAllData item) =>
        GetState(item) == EquipmentState.Fault || HasHighTemperature(item);

    private static string StateLabel(EquipmentState state)
    {
        switch (state)
        {
            case EquipmentState.Idle: return "空闲";
            case EquipmentState.Charging: return "充电中";
            case EquipmentState.Fault: return "故障停运";
            default: return "状态未知";
        }
    }

    private static Color StateColor(SingleChargerAllData item)
    {
        var state = GetState(item);
        if (state == EquipmentState.Fault) return Rose;
        if (HasHighTemperature(item)) return Amber;
        if (state == EquipmentState.Charging) return Mint;
        if (state == EquipmentState.Idle) return Blue;
        return Muted;
    }

    private RectTransform SidePanel(Transform parent, string name, bool right, float height)
    {
        var anchor = right ? TopRight : TopLeft;
        var position = new Vector2(right ? -Gutter : Gutter, -PanelTop);
        var size = new Vector2(right ? RightWidth : LeftWidth, height);
        var panel = SurfaceRect(name, parent, Line);
        Place(panel, anchor, anchor, position, size);
        // A nested fill draws the inner surface over the one-pixel border.
        var fill = SurfaceRect("面板底色", panel, Surface, false);
        Stretch(fill, Vector2.one, -Vector2.one);
        return panel;
    }

    private TMP_Text Metric(RectTransform parent, string name, float x, float y, float width, float height, Color valueColor)
    {
        var card = SurfaceRect(name, parent, Tile, false);
        At(card, x, y, width, height);
        Label(card, name, 14, Muted, 11, 8, width - 22, 23);
        return Label(card, "—", width > 150 ? 30 : 21, valueColor, 10, 30, width - 20, height - 34, true);
    }

    private Button CreateBack(string name, string text, UnityEngine.Events.UnityAction action)
    {
        var button = MakeButton(name, transform, text, action, out var label);
        label.color = Mint;
        Place((RectTransform)button.transform, Bottom, Bottom, new Vector2(0, 24), new Vector2(182, 42));
        return button;
    }

    private void BuildHint(RectTransform parent, string text, Vector2? belowPanel = null)
    {
        var hint = SurfaceRect("操作提示", parent, Surface, false);
        if (belowPanel.HasValue)
            Place(hint, new Vector2(0, 0), Top, belowPanel.Value, new Vector2(LeftWidth, 39));
        else
            Place(hint, Bottom, Bottom, new Vector2(0, 24), new Vector2(480, 42));
        FitLabel(hint, text, 15, Muted, TextAlignmentOptions.Center);
    }

    private void Divider(RectTransform parent, float width, float y) =>
        At(Solid("分隔线", parent, Line), 18, y, width - 36, 1);

    private Button MakeButton(string name, Transform parent, string value, UnityEngine.Events.UnityAction action, out TMP_Text label)
    {
        var rect = SurfaceRect(name, parent, Color.white);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        ApplyButtonPalette(button, Tile);
        button.onClick.AddListener(action);
        label = value == null ? null : FitLabel(rect, value, 16, Ink, TextAlignmentOptions.Center, true);
        return button;
    }

    private static void ApplyButtonPalette(Button button, Color background)
    {
        var colors = button.colors;
        colors.normalColor = background;
        colors.highlightedColor = Color.Lerp(background, Blue, .23f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = Color.Lerp(background, Mint, .30f);
        colors.disabledColor = Color.Lerp(background, Surface, .65f);
        button.colors = colors;
    }

    private ScrollRect VerticalScroll(RectTransform parent, string name, float x, float y, float width, float height)
    {
        var rect = Empty(name, parent);
        At(rect, x, y, width, height);
        var scroll = rect.gameObject.AddComponent<ScrollRect>();
        var viewport = Empty("视口", rect);
        Stretch(viewport, Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Empty("内容", viewport);
        content.anchorMin = TopLeft;
        content.anchorMax = TopRight;
        content.pivot = TopLeft;
        content.anchoredPosition = Vector2.zero;
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 32;
        return scroll;
    }

    private static void SetContentHeight(ScrollRect scroll, float height) =>
        scroll.content.sizeDelta = new Vector2(0, Mathf.Max(height, scroll.viewport.rect.height));

    private static void SetBar(RectTransform bar, float start, float end)
    {
        bar.anchorMin = new Vector2(start, 0);
        bar.anchorMax = new Vector2(end, 1);
        bar.offsetMin = bar.offsetMax = Vector2.zero;
    }

    private TMP_Text FitLabel(RectTransform parent, string content, int size, Color color, TextAlignmentOptions alignment, bool bold = false)
    {
        var label = NewLabel(parent, content, size, color, alignment, bold);
        Stretch(label.rectTransform, new Vector2(6, 0), new Vector2(-6, 0));
        return label;
    }

    private TMP_Text Label(RectTransform parent, string content, int size, Color color, float x, float y, float width, float height,
        bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var label = NewLabel(parent, content, size, color, alignment, bold);
        // Ellipsis also clips vertically. Keep a full line of the CJK font inside compact labels.
        var face = label.font.faceInfo;
        float lineHeight = Mathf.Max(height, Mathf.Ceil(size * face.lineHeight / face.pointSize) + 2f);
        At(label.rectTransform, x, y - (lineHeight - height) / 2f, width, lineHeight);
        return label;
    }

    private TMP_Text NewLabel(RectTransform parent, string content, int size, Color color, TextAlignmentOptions alignment, bool bold = false)
    {
        var rect = Empty("文字", parent);
        rect.gameObject.SetActive(false);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = dashboardTextFont ?? fallbackTextFont ?? TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.richText = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.text = content;
        rect.gameObject.SetActive(true);
        return text;
    }

    private RectTransform SurfaceRect(string name, Transform parent, Color color, bool blocksPointer = true) =>
        Graphic(name, parent, color, true, blocksPointer).rectTransform;

    private RectTransform Solid(string name, Transform parent, Color color, bool rounded = false) =>
        Graphic(name, parent, color, rounded, false).rectTransform;

    private Image Graphic(string name, Transform parent, Color color, bool rounded, bool blocksPointer)
    {
        var rect = Empty(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = blocksPointer;
        if (rounded)
        {
            image.sprite = roundedSprite;
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    private static RectTransform Empty(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void At(RectTransform rect, float x, float y, float width, float height) =>
        Place(rect, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private void CreateRoundedSprite()
    {
        const int size = 32;
        const float radius = 11;
        roundedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        roundedTexture.name = "Dashboard rounded rectangle";
        roundedTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var point = new Vector2(x + .5f, y + .5f);
            var corner = new Vector2(Mathf.Clamp(point.x, radius, size - radius), Mathf.Clamp(point.y, radius, size - radius));
            byte alpha = (byte)(255 * Mathf.Clamp01(radius + .5f - Vector2.Distance(point, corner)));
            pixels[y * size + x] = new Color32(255, 255, 255, alpha);
        }
        roundedTexture.SetPixels32(pixels);
        roundedTexture.Apply(false, true);
        roundedSprite = Sprite.Create(roundedTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    private void OnDestroy()
    {
        if (roundedSprite != null) Destroy(roundedSprite);
        if (roundedTexture != null) Destroy(roundedTexture);
        DestroyTextFont(dashboardTextFont);
        DestroyTextFont(fallbackTextFont);
    }

    private static TMP_FontAsset CreateTextFont(Font font) =>
        font != null ? TMP_FontAsset.CreateFontAsset(font, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024) : null;

    private static void DestroyTextFont(TMP_FontAsset font)
    {
        if (font == null) return;
        foreach (var atlas in font.atlasTextures)
            if (atlas != null) Destroy(atlas);
        Destroy(font.material);
        Destroy(font);
    }
}
