using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SensorDataDisplay : MonoBehaviour
{
    [Header("传感器简单显示")]
    public Text sensorNameText;
    public Text sensorValueText;
    public Image statusIndicator;
    public Slider valueSlider;

    [Header("传感器配置")]
    public string sensorUnit = "";
    public float minValue = 0f;
    public float maxValue = 100f;
    public float warningThreshold = 80f;
    public float dangerThreshold = 90f;

    [Header("核心信息")]
    public TMP_Text txt_gunID;
    public TMP_Text txt_gunStatus;
    public TMP_Text txt_connectorType;
    public TMP_Text txt_currentPower;

    [Header("左侧数据总览 (Receiver模式)")]
    public ChargerSensorDataReceiver recv_temperature;   // 温度
    public ChargerSensorDataReceiver recv_humidity;      // 湿度
    public ChargerSensorDataReceiver recv_airPressure;   // 气压

    [Header("右侧数据总览 (Receiver模式)")]
    public ChargerSensorDataReceiver recv_smokeDensity;  // 烟雾浓度
    public ChargerSensorDataReceiver recv_noiseLevel;    // 噪音水平
    public ChargerSensorDataReceiver recv_moistureData;  // 积水

    // 自动修复 UI 的逻辑
    void Start()
    {
        // 尝试自动绑定 UI
        AutoBindUI();
    }

    void AutoBindUI()
    {
        Debug.Log($"[SensorDataDisplay] {name} 开始自动绑定 UI...");
        
        // 1. 查找或绑定核心信息 (通常在充电桩本地)
        BindOrFind(ref txt_gunID, "ID");
        BindOrFind(ref txt_gunStatus, "Status");
        BindOrFind(ref txt_connectorType, "CurrentType");
        BindOrFind(ref txt_currentPower, "CurrentPower");

        // 2. 查找左右面板 (优先找本地，如果找不到，找全局！)
        
        // --- 左侧框架 ---
        Transform leftFrame = FindFrame("LeftFrame");
        if (leftFrame != null)
        {
            // 改为查找 ChargerSensorDataReceiver 组件
            var leftReceivers = leftFrame.GetComponentsInChildren<ChargerSensorDataReceiver>();
            Debug.Log($"[SensorDataDisplay] 在 LeftFrame 下找到 {leftReceivers.Length} 个数据接收器");
            
            // 简单分配策略：按顺序分配
            int index = 0;
            foreach (var r in leftReceivers)
            {
                // 即使之前绑定过，也要更新引用，因为全局UI可能被销毁重建
                if (index == 0) { recv_temperature = r; Debug.Log($"绑定温度接收器到: {r.name}"); }
                else if (index == 1) { recv_humidity = r; Debug.Log($"绑定湿度接收器到: {r.name}"); }
                else if (index == 2) { recv_airPressure = r; Debug.Log($"绑定气压接收器到: {r.name}"); }
                index++;
            }
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} 未找到 LeftFrame (本地或全局)");
        }

        // --- 右侧框架 ---
        Transform rightFrame = FindFrame("RightFrame");
        if (rightFrame != null)
        {
            var rightReceivers = rightFrame.GetComponentsInChildren<ChargerSensorDataReceiver>();
            Debug.Log($"[SensorDataDisplay] 在 RightFrame 下找到 {rightReceivers.Length} 个数据接收器");

            int index = 0;
            foreach (var r in rightReceivers)
            {
                if (index == 0) { recv_smokeDensity = r; Debug.Log($"绑定烟雾接收器到: {r.name}"); }
                else if (index == 1) { recv_noiseLevel = r; Debug.Log($"绑定噪音接收器到: {r.name}"); }
                else if (index == 2) { recv_moistureData = r; Debug.Log($"绑定积水接收器到: {r.name}"); }
                index++;
            }
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} 未找到 RightFrame (本地或全局)");
        }
    }

    // 智能查找框架：先找本地，再找全局
    Transform FindFrame(string frameName)
    {
        // 1. 尝试本地查找
        Transform canvas = transform.Find("Canvas");
        if (canvas == null) canvas = transform.Find("ChargerUI");
        if (canvas != null)
        {
            Transform localFrame = FindChildRecursive(canvas, frameName);
            if (localFrame != null) return localFrame;
        }

        // 2. 尝试全局查找 (GameObject.Find)
        GameObject globalObj = GameObject.Find(frameName);
        if (globalObj != null)
        {
            Debug.Log($"[SensorDataDisplay] {name} 找到了全局 UI 对象: {frameName}");
            return globalObj.transform;
        }

        return null;
    }

    // 辅助方法：绑定或查找
    void BindOrFind(ref TMP_Text targetField, string childName)
    {
        if (targetField != null) return;
        var obj = FindChildRecursive(transform, childName);
        if (obj != null) targetField = obj.GetComponentInChildren<TMP_Text>();
    }

    Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            var result = FindChildRecursive(child, name);
            if (result != null) return result;
        }
        return null;
    }


    public void Initialize(string sensorName, float value)
    {
        if (sensorNameText != null)
            sensorNameText.text = sensorName;

        UpdateValue(value);
    }

    public void UpdateValue(float value)
    {
        if (sensorValueText != null)
            sensorValueText.text = $"{value:F1}{sensorUnit}";

        if (valueSlider != null)
        {
            valueSlider.minValue = minValue;
            valueSlider.maxValue = maxValue;
            valueSlider.value = Mathf.Clamp(value, minValue, maxValue);
        }

        if (statusIndicator != null)
        {
            if (value >= dangerThreshold)
                statusIndicator.color = Color.red;
            else if (value >= warningThreshold)
                statusIndicator.color = Color.yellow;
            else
                statusIndicator.color = Color.green;
        }
    }

    //接收到匹配的充电枪数据，显示逻辑
    public void ShowGunDetail(ChargingGun clickGun, SensorData sensorData = null)
    {
        // 关键修改：每次点击时重新尝试绑定 UI，因为全局 UI 可能随时变化，或者 Start 时还没准备好
        AutoBindUI();

        if (clickGun != null)
        {
            if (txt_gunID != null) txt_gunID.text = clickGun.gunID;
            if (txt_gunStatus != null) txt_gunStatus.text = clickGun.status;
            if (txt_connectorType != null) txt_connectorType.text = clickGun.connectorType;
            if (txt_currentPower != null) txt_currentPower.text = clickGun.currentPower.ToString("F1") + " kW";

            if (txt_gunStatus != null)
            {
                if (clickGun.status.Contains("故障") || clickGun.status.Contains("损坏"))
                {
                    txt_gunStatus.color = Color.red;
                }
                else
                {
                    txt_gunStatus.color = Color.black; 
                }
            }
        }

        // 显示传感器数据到两侧总览
        if (sensorData != null)
        {
            // 左侧：环境基础
            // 使用 Receiver 的 UpdateData 方法
            if (recv_temperature != null) recv_temperature.UpdateData("Temp", $"{sensorData.temperature:F1} C");
            else Debug.LogWarning("recv_temperature 未绑定！");

            if (recv_humidity != null) recv_humidity.UpdateData("Humi", $"{sensorData.humidity:F1} %");
            if (recv_airPressure != null) recv_airPressure.UpdateData("Press", $"{sensorData.airPressure:F0}"); 

            // 右侧：安全监测
            if (recv_smokeDensity != null) recv_smokeDensity.UpdateData("Smoke", $"{sensorData.smokeDensity:F3}"); 
            if (recv_noiseLevel != null) recv_noiseLevel.UpdateData("Noise", $"{sensorData.noiseLevel:F1}"); 
            if (recv_moistureData != null) recv_moistureData.UpdateData("Water", $"{sensorData.moisture:F1} %");
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} 没有接收到 SensorData 数据！");
        }
    }
}
