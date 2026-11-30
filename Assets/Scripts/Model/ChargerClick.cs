using UnityEngine;
using UnityEngine.EventSystems;

public class ChargerClick : MonoBehaviour, IPointerClickHandler
{
    public ModelManager modelManager;
    public SensorDataDisplay sensorDataDisplay;
    public UIManager UIManager;

    [Header("相机聚焦目标位置")]
    [Tooltip("相机需要移动到的位置")]
    public Transform cameraDestination;

    [Tooltip("相机需要看向的点")]
    public Transform lookAtTarget;

    [Header("绑定充电枪ID（必填）")]
    public string gunID = "CZ-01";
    private StationDataGenerate dataGenerate; // 全局模拟数据脚本

    void Start()
    {
        if (modelManager == null) modelManager = FindObjectOfType<ModelManager>();
        if (sensorDataDisplay == null) sensorDataDisplay = GetComponent<SensorDataDisplay>();
        if (UIManager == null) UIManager = FindObjectOfType<UIManager>();

        // 自动绑定目标点（如果在 Inspector 中未指定）
        if (cameraDestination == null)
        {
            cameraDestination = transform.Find("ChargerCameraPoint");
            if (cameraDestination == null)
            {
                Debug.LogError("在 " + gameObject.name + " 上，没有找到名为 'ChargerCameraPoint' 的子物体作为 cameraDestination。");
            }
        }

        if (lookAtTarget == null)
        {
            lookAtTarget = transform.Find("ChargerLookPoint");
            if (lookAtTarget == null)
            {
                lookAtTarget = this.transform; // 找不到也可以就看物体本身
            }
        }

        // 自动获取全局的模拟数据生成脚本（不需要手动拖拽）
        if (dataGenerate == null)
        {
            dataGenerate = FindObjectOfType<StationDataGenerate>();
        }
        // 添加碰撞体自动添加检测，确保能点到（防止忘加BUG）
        if (GetComponent<Collider>() == null)
        {
            gameObject.AddComponent<MeshCollider>().convex = true;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Focus();
    }

    public void Focus()
    {
        if (!isActiveAndEnabled || modelManager == null || !modelManager.CanFocusCharger ||
            UIManager == null || cameraDestination == null) return;

        var dashboard = UIManager.Dashboard;
        Transform uiCanvas = transform.Find("Canvas") ?? transform.Find("ChargerUI");
        UIManager.ChargerCanvans = dashboard == null && uiCanvas != null ? uiCanvas.gameObject : null;
        modelManager.Target = cameraDestination.rotation;
        modelManager.EnterChargerFocus(cameraDestination, lookAtTarget, this);
        if (dashboard != null)
        {
            dashboard.SelectCharger(gunID);
            return;
        }

        var singleData = dataGenerate != null ? dataGenerate.GetSingleChargerDataByID(gunID) : null;
        var gun = singleData?.gunData ?? dataGenerate?.stationData?.guns?.Find(item => item.gunID == gunID);
        if (gun != null && sensorDataDisplay != null)
            sensorDataDisplay.ShowGunDetail(gun, singleData?.sensorData);
    }
}
