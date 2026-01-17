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

    [Header("传感器配置参数")]
    public string sensorUnit = "";
    public float minValue = 0f;
    public float maxValue = 100f;
    public float warningThreshold = 80f;
    public float dangerThreshold = 90f;

    [Header("充电枪信息文本")]
    public TMP_Text txt_gunID;
    public TMP_Text txt_gunStatus;
    public TMP_Text txt_connectorType;
    public TMP_Text txt_currentPower;

    [Header("环境传感器接收器 (Receiver模式)")]
    public ChargerSensorDataReceiver recv_temperature;   // 温度
    public ChargerSensorDataReceiver recv_humidity;      // 湿度
    public ChargerSensorDataReceiver recv_airPressure;   // 气压

    [Header("安全传感器接收器 (Receiver模式)")]
    public ChargerSensorDataReceiver recv_smokeDensity;  // 烟雾浓度
    public ChargerSensorDataReceiver recv_noiseLevel;    // 噪音水平
    public ChargerSensorDataReceiver recv_moistureData;  // 浸水数据

    // 自动绑定 UI 核心逻辑
    void Start()
    {
        // 执行自动绑定 UI
        AutoBindUI();
    }

    void AutoBindUI()
    {
        Debug.Log($"[SensorDataDisplay] {name} 开始自动绑定 UI...");

        // 1. 绑定充电枪基础信息 (通过子物体名称匹配)
        BindOrFind(ref txt_gunID, "ID");
        BindOrFind(ref txt_gunStatus, "Status");
        BindOrFind(ref txt_connectorType, "CurrentType");
        BindOrFind(ref txt_currentPower, "CurrentPower");

        // 2. 绑定传感器接收器 (左侧环境类、右侧安全类，双重查找-局部+全局)

        // --- 左侧环境传感器 ---
        Transform leftFrame = FindFrame("LeftFrame");
        if (leftFrame != null)
        {
            // 遍历所有子物体的 ChargerSensorDataReceiver 组件
            var leftReceivers = leftFrame.GetComponentsInChildren<ChargerSensorDataReceiver>();
            Debug.Log($"[SensorDataDisplay] 在 LeftFrame 找到 {leftReceivers.Length} 个数据接收器");

            // 按顺序赋值，容错处理
            int index = 0;
            foreach (var r in leftReceivers)
            {
                // 赋值之前即使手动拖拽了也会重新赋值，因为要保证全局UI能正确匹配
                if (index == 0) { recv_temperature = r; Debug.Log($"绑定温度接收器: {r.name}"); }
                else if (index == 1) { recv_humidity = r; Debug.Log($"绑定湿度接收器: {r.name}"); }
                else if (index == 2) { recv_airPressure = r; Debug.Log($"绑定气压接收器: {r.name}"); }
                index++;
            }
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} 未找到 LeftFrame (环境传感器面板)");
        }

        // --- 右侧安全传感器 ---
        Transform rightFrame = FindFrame("RightFrame");
        if (rightFrame != null)
        {
            var rightReceivers = rightFrame.GetComponentsInChildren<ChargerSensorDataReceiver>();
            Debug.Log($"[SensorDataDisplay] 在 RightFrame 找到 {rightReceivers.Length} 个数据接收器");

            int index = 0;
            foreach (var r in rightReceivers)
            {
                if (index == 0) { recv_smokeDensity = r; Debug.Log($"绑定烟雾接收器: {r.name}"); }
                else if (index == 1) { recv_noiseLevel = r; Debug.Log($"绑定噪音接收器: {r.name}"); }
                else if (index == 2) { recv_moistureData = r; Debug.Log($"绑定浸水数据接收器: {r.name}"); }
                index++;
            }
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} 未找到 RightFrame (安全传感器面板)");
        }
    }

    // 复合型查找能力：先查局部、再查全局
    Transform FindFrame(string frameName)
    {
        // 1. 优先查找本物体子节点
        Transform canvas = transform.Find("Canvas");
        if (canvas == null) canvas = transform.Find("ChargerUI");
        if (canvas != null)
        {
            Transform localFrame = FindChildRecursive(canvas, frameName);
            if (localFrame != null) return localFrame;
        }

        // 2. 全局查找 (GameObject.Find)
        GameObject globalObj = GameObject.Find(frameName);
        if (globalObj != null)
        {
            Debug.Log($"[SensorDataDisplay] {name} 找到全局 UI 面板: {frameName}");
            return globalObj.transform;
        }

        return null;
    }

    // 递归查找子物体并绑定文本组件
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

        // 显示传感器数据的核心逻辑
        if (sensorData != null)
        {
            // 左侧：环境传感器
            // 使用 Receiver 的 UpdateData 方法赋值
            if (recv_temperature != null) recv_temperature.UpdateData("Temp", $"{sensorData.temperature:F1} °C");
            else Debug.LogWarning("温度接收器未绑定");

            if (recv_humidity != null) recv_humidity.UpdateData("Humi", $"{sensorData.humidity:F1} %");
            if (recv_airPressure != null) recv_airPressure.UpdateData("Press", $"{sensorData.airPressure:F0} hPa");

            // 右侧：安全传感器
            if (recv_smokeDensity != null) recv_smokeDensity.UpdateData("Smoke", $"{sensorData.smokeDensity:F3} %");
            if (recv_noiseLevel != null) recv_noiseLevel.UpdateData("Noise", $"{sensorData.noiseLevel:F1} dB");
            if (recv_moistureData != null) recv_moistureData.UpdateData("Water", $"{sensorData.moisture:F1} %");
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} 没有接收到 SensorData 数据");
        }
    }
}