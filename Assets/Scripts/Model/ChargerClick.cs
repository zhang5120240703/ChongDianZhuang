using UnityEngine;
using UnityEngine.EventSystems;

public class ChargerClick : MonoBehaviour, IPointerClickHandler
{
    public ModelManager modelManager;
    public SensorDataDisplay sensorDataDisplay;
    public UIManager UIManager;

    [Header("聚焦目标点设置")]
    [Tooltip("摄像机将移动到的位置")]
    public Transform cameraDestination;

    [Tooltip("摄像机将看向的点")]
    public Transform lookAtTarget;

    // 【新增】用于在脚本内部管理聚焦状态
    private bool isFocused = false;

    [Header("充电桩枪ID配置【必填】")]
    public string gunID = "CZ-01";  
    private StationDataGenerate dataGenerate; // 全局模拟数据脚本
    private ChargingGun clickGun; // 当前点击的充电桩对应的数据

    void Start()
    {
        modelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();
        sensorDataDisplay = this.GetComponent<SensorDataDisplay>();
        UIManager = GameObject.Find("UIManager").GetComponent<UIManager>();

        // 自动查找目标点（如果在 Inspector 中未指定）
        if (cameraDestination == null)
        {
            cameraDestination = transform.Find("ChargerCameraPoint");
            if (cameraDestination == null)
            {
                Debug.LogError("在 " + gameObject.name + " 上，没有找到名为 'ChargerCameraPoint' 的子物体作为 cameraDestination！");
            }
        }

        if (lookAtTarget == null)
        {
            lookAtTarget = transform.Find("ChargerLookPoint");
            if (lookAtTarget == null)
            {
                lookAtTarget = this.transform; // 如果找不到，就看向物体自身
            }
        }

        // 自动获取全局的模拟数据生成脚本，不用手动拖拽
        if (dataGenerate == null)
        {
            dataGenerate = FindObjectOfType<StationDataGenerate>();
        }
        // 给模型自动加碰撞体，确保能点击到（防止点不到的BUG）
        if (GetComponent<Collider>() == null)
        {
            gameObject.AddComponent<MeshCollider>().convex = true;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        modelManager.Target = cameraDestination.rotation;
        UIManager.ChargerCanvans = this.transform.Find("Canvas").gameObject;
        modelManager.EnterChargerFocus(cameraDestination, lookAtTarget);
        isFocused = true;
        

        // 找到当前点击的充电桩 对应的 模拟数据
        if (dataGenerate != null && dataGenerate.stationData != null)
        {
            clickGun = dataGenerate.stationData.guns.Find(g => g.gunID == gunID);
            if (clickGun != null)
            {
                Debug.Log("选中充电桩：" + gunID + " 状态：" + clickGun.status);
                // 把匹配到的枪数据传给你的SensorDataDisplay显示详情
                sensorDataDisplay.ShowGunDetail(clickGun);
            }
        }
    }
}