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

    // 添加该布尔变量用于脚本内部判断聚焦状态
    private bool isFocused = false;

    [Header("绑定充电枪ID（必填）")]
    public string gunID = "CZ-01";  
    private StationDataGenerate dataGenerate; // ȫ��ģ�����ݽű�
    private ChargingGun clickGun; // 当前点击的充电桩对应的枪数据
    private SensorData clickSensorData; // 当前点击的充电桩对应的传感器数据

    void Start()
    {
        modelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();
        sensorDataDisplay = this.GetComponent<SensorDataDisplay>();
        UIManager = GameObject.Find("UIManager").GetComponent<UIManager>();

        // �Զ�����Ŀ��㣨����� Inspector ��δָ����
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
        modelManager.Target = cameraDestination.rotation;
        
        // 兼容不同的 UI 结构，有些可能是 "ChargerUI" 而不是 "Canvas"
        Transform uiCanvas = this.transform.Find("Canvas");
        if (uiCanvas == null) uiCanvas = this.transform.Find("ChargerUI");
        if (uiCanvas != null) UIManager.ChargerCanvans = uiCanvas.gameObject;

        modelManager.EnterChargerFocus(cameraDestination, lookAtTarget);
        isFocused = true;
        

        // �ҵ���ǰ����ĳ��׮ ��Ӧ�� ģ������
        if (dataGenerate != null && dataGenerate.allSingleChargerData != null)
        {
            // 通过 ID 查找完整的单一充电桩数据（包含枪数据和传感器数据）
            var singleData = dataGenerate.GetSingleChargerDataByID(gunID);
            
            if (singleData != null)
            {
                clickGun = singleData.gunData;
                clickSensorData = singleData.sensorData;
                
                Debug.Log("选中充电桩：" + gunID + " 状态：" + clickGun.status);
                // 把匹配到的枪数据和传感器数据，传给 SensorDataDisplay 显示逻辑
                sensorDataDisplay.ShowGunDetail(clickGun, clickSensorData);
            }
            else
        {
                // ���ֻ�ҵ��� Guns �б�������ݣ����߼����ݣ�
            clickGun = dataGenerate.stationData.guns.Find(g => g.gunID == gunID);
            if (clickGun != null)
            {
                Debug.Log("ѡ�г��׮��" + gunID + " ״̬��" + clickGun.status);
                // ��ƥ�䵽��ǹ���ݴ������SensorDataDisplay��ʾ����
                sensorDataDisplay.ShowGunDetail(clickGun);
            }
        }
    }
}
}
