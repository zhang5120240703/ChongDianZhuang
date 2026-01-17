using System;
using TMPro;
using UnityEngine;

// 充电场站数据脚本 - 纯被动调用，无自动逻辑，控制权完全交给UIManager
public class ChargingFieldData : MonoBehaviour
{
    // ========== 你的UI层级，完全对应你的截图 ==========
    private string uiRootPath = "UI";
    private string leftFrameName = "ChargerStationLeftFrame";
    private string rightFrameName = "ChargerStationRightFrame";

    // 所有UI文本组件
    private TMP_Text txt_StationName;
    private TMP_Text txt_StationID;
    private TMP_Text txt_StationStatus;
    private TMP_Text txt_Location;
    private TMP_Text txt_ChargerTotal;
    private TMP_Text txt_OutOfWarranty;
    private TMP_Text txt_Voltage;
    private TMP_Text txt_Current;
    private TMP_Text txt_TotalPower;
    private TMP_Text txt_EnergyTotal;

    // 缓存UI节点
    private Transform uiRoot;
    private GameObject leftFrameObj;
    private GameObject rightFrameObj;

    // 当前场站数据源
    private StationDataGenerate _stationData;

    // 是否已绑定UI的标记
    public bool isUIBinded = false;

    private void Awake()
    {
        // 提前初始化数据源，比Start更早执行，确保赋值时一定有数据
        _stationData = GameObject.Find("StationDataGenerate").GetComponent<StationDataGenerate>();
        // 提前找到UI根节点
        if (GameObject.Find(uiRootPath) != null)
        {
            uiRoot = GameObject.Find(uiRootPath).transform;
        }
    }

    // ========== 供UIManager手动调用：绑定UI组件 ==========
    public void AutoBindUI()
    {
        if (isUIBinded || uiRoot == null) return;

        // 找到左右Frame并缓存
        leftFrameObj = uiRoot.Find(leftFrameName).gameObject;
        rightFrameObj = uiRoot.Find(rightFrameName).gameObject;

        if (leftFrameObj == null || rightFrameObj == null)
        {
            Debug.LogWarning("未找到充电场站的左右Frame");
            return;
        }

        // 绑定右侧基础信息UI
        Transform rightTrans = rightFrameObj.transform;
        txt_StationName = GetTextComponent(rightTrans, "StationName");
        txt_StationID = GetTextComponent(rightTrans, "StationID");
        txt_StationStatus = GetTextComponent(rightTrans, "RunningState");
        txt_Location = GetTextComponent(rightTrans, "StationLocation");
        txt_ChargerTotal = GetTextComponent(rightTrans, "StationChargerCount");
        txt_OutOfWarranty = GetTextComponent(rightTrans, "OutofWarranty");

        // 绑定左侧电气参数UI
        Transform leftTrans = leftFrameObj.transform;
        txt_Voltage = GetTextComponent(leftTrans, "TotalVoltage");
        txt_Current = GetTextComponent(leftTrans, "TotalCurrent");
        txt_TotalPower = GetTextComponent(leftTrans, "TotalPower");
        txt_EnergyTotal = GetTextComponent(leftTrans, "TotalCharge");

        // 标记绑定完成
        isUIBinded = true;
    }

    // ========== 供UIManager手动调用：填充数据到UI ==========
    public void FillFieldDataToUI()
    {
        if (!isUIBinded || _stationData == null || _stationData.stationData == null || _stationData.stationData.electricParams == null)
            return;

        var fieldData = _stationData.stationData;
        int outWarrantyCount = _stationData.GetOutOfWarrantyChargerCount();
        int totalGunCount = _stationData.gunCount;

        // 右侧基础信息
        if (txt_StationName != null) txt_StationName.text = $"场站名称：{fieldData.stationName}";
        if (txt_StationID != null) txt_StationID.text = $"场站编号：{fieldData.stationID}";
        if (txt_StationStatus != null)
        {
            txt_StationStatus.text = $"运行状态：{fieldData.status}";
            txt_StationStatus.color = fieldData.status.Contains("正常") ? Color.green : Color.red;
        }
        if (txt_Location != null) txt_Location.text = $"场站地址：{fieldData.location.province} {fieldData.location.city}";
        if (txt_ChargerTotal != null) txt_ChargerTotal.text = $"场内桩数：{totalGunCount} 台";
        if (txt_OutOfWarranty != null) txt_OutOfWarranty.text = $"脱保桩数：{outWarrantyCount} 台";

        // 左侧电气参数
        if (txt_Voltage != null) txt_Voltage.text = $"总电压：{fieldData.electricParams.voltage:F1} V";
        if (txt_Current != null) txt_Current.text = $"总电流：{fieldData.electricParams.current:F1} A";
        if (txt_TotalPower != null) txt_TotalPower.text = $"场站功率：{fieldData.electricParams.power:F1} kW";
        if (txt_EnergyTotal != null) txt_EnergyTotal.text = $"累计电量：{fieldData.electricParams.energyTotal:F0} kWh";
    }

    // 辅助方法：查找文本组件
    private TMP_Text GetTextComponent(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }
}