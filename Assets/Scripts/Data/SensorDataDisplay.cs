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

    // ========== 核心新增变量 ==========
    // 全局存储 当前选中的充电枪数据 + 传感器数据，供Update持续刷新
    private ChargingGun currentSelectGun;
    private SensorData currentSensorData;

    // 自动绑定 UI 核心逻辑
    void Start()
    {
        // 执行自动绑定 UI
        AutoBindUI();
    }

    // ========== 新增核心方法 ==========
    // Unity每一帧执行，持续刷新UI和传感器数据
    void Update()
    {
        // 有选中的充电枪数据，才执行刷新逻辑
        if (currentSelectGun != null)
        {
            RefreshGunAndSensorData();
        }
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
        Transform leftFrame = FindFrame("LeftFrame");
        if (leftFrame != null)
        {
            var leftReceivers = leftFrame.GetComponentsInChildren<ChargerSensorDataReceiver>();
            Debug.Log($"[SensorDataDisplay] 在 LeftFrame 找到 {leftReceivers.Length} 个数据接收器");
            int index = 0;
            foreach (var r in leftReceivers)
            {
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
        Transform canvas = transform.Find("Canvas");
        if (canvas == null) canvas = transform.Find("ChargerUI");
        if (canvas != null)
        {
            Transform localFrame = FindChildRecursive(canvas, frameName);
            if (localFrame != null) return localFrame;
        }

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

    // 点击充电桩时调用：只赋值，不刷新 → 刷新逻辑交给Update
    public void ShowGunDetail(ChargingGun clickGun, SensorData sensorData = null)
    {
        // 每次点击重新绑定UI，防止UI动态变化失效
        AutoBindUI();
        // 核心：把点击的数据赋值给全局变量，交给Update刷新
        currentSelectGun = clickGun;
        currentSensorData = sensorData;
    }

    // 封装所有显示逻辑，供Update调用，每一帧刷新最新数据
    private void RefreshGunAndSensorData()
    {
        // 刷新充电枪基础信息
        if (txt_gunID != null) txt_gunID.text = currentSelectGun.gunID;
        if (txt_gunStatus != null) txt_gunStatus.text = currentSelectGun.status;
        if (txt_connectorType != null) txt_connectorType.text = currentSelectGun.connectorType;
        if (txt_currentPower != null) txt_currentPower.text = currentSelectGun.currentPower.ToString("F1") + " kW";

        // 充电枪状态颜色逻辑
        if (txt_gunStatus != null)
        {
            if (currentSelectGun.status.Contains("故障") || currentSelectGun.status.Contains("损坏"))
            {
                txt_gunStatus.color = Color.red;
            }
            else
            {
                txt_gunStatus.color = Color.black;
            }
        }

        // 刷新传感器实时数据
        if (currentSensorData != null)
        {
            if (recv_temperature != null) recv_temperature.UpdateData("温度", $"{currentSensorData.temperature:F1} °C");
            if (recv_humidity != null) recv_humidity.UpdateData("湿度", $"{currentSensorData.humidity:F1} %");
            if (recv_airPressure != null) recv_airPressure.UpdateData("气压", $"{currentSensorData.airPressure:F0} hPa");

            if (recv_smokeDensity != null) recv_smokeDensity.UpdateData("烟雾浓度", $"{currentSensorData.smokeDensity:F3} %");
            if (recv_noiseLevel != null) recv_noiseLevel.UpdateData("噪音水平", $"{currentSensorData.noiseLevel:F1} dB");
            if (recv_moistureData != null) recv_moistureData.UpdateData("浸水数据", $"{currentSensorData.moisture:F1} %");
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} 没有接收到 SensorData 数据");
        }
    }
}