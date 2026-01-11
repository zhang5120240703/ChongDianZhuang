//using System;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.SceneManagement;
//using UnityEngine.UI;

//public class MonitoringSceneInitializer : MonoBehaviour
//{
//    [Header("基础信息UI")]
//    public Text stationNameText;
//    public Text statusText;

//    [Header("电力参数UI")]
//    public Text voltageText;
//    public Text currentText;
//    public Text powerText;
//    public Text energyTotalText;

//    [Header("传感器数据UI")]
//    public Text temperatureText;
//    public Text humidityText;
//    public Text moistureText;
//    public Text airPressureText;
//    public Text smokeDensityText;
//    public Text noiseLevelText;

//    [Header("传感器状态指示器")]
//    public Image temperatureStatusIcon;
//    public Image humidityStatusIcon;
//    public Image moistureStatusIcon;

//    [Header("报警阈值")]
//    public float temperatureAlertThreshold = 60f; // 温度报警阈值
//    public float humidityAlertThreshold = 80f; // 湿度报警阈值
//    public float moistureAlertThreshold = 70f; // 潮湿度报警阈值

//    private string currentStationID;

//    void Start()
//    {
//        InitializeMonitoringScene();
//        DataManager.Instance.OnStationDataUpdated += OnStationDataUpdated;
//    }

//    void OnDestroy()
//    {
//        if (DataManager.Instance != null)
//        {
//            DataManager.Instance.OnStationDataUpdated -= OnStationDataUpdated;
//        }
//    }

//    void InitializeMonitoringScene()
//    {
//        currentStationID = DataManager.Instance.SelectedStationID;

//        if (string.IsNullOrEmpty(currentStationID))
//        {
//            Debug.LogError("未找到选中的充电站ID");
//            ShowErrorState("未选择充电站");
//            return;
//        }

//        ShowLoadingState();
//        DataManager.Instance.GetStationDataByID(currentStationID, OnStationDataReceived);
//    }

//    void OnStationDataReceived(ChargingStationData data)
//    {
//        if (data != null)
//        {
//            UpdateUI(data);
//        }
//        else
//        {
//            ShowErrorState("无法获取充电站数据");
//        }
//    }

//    void OnStationDataUpdated(string stationID, ChargingStationData data)
//    {
//        if (stationID == currentStationID)
//        {
//            UpdateUI(data);
//        }
//    }

//    void UpdateUI(ChargingStationData data)
//    {
//        // 更新基础信息
//        stationNameText.text = data.stationName;
//        statusText.text = data.status;
//        statusText.color = GetStatusColor(data.status);

//        // 更新电力参数
//        if (data.electricParams != null)
//        {
//            voltageText.text = $"{data.electricParams.voltage:F1} V";
//            currentText.text = $"{data.electricParams.current:F1} A";
//            powerText.text = $"{data.electricParams.power:F1} kW";
//            energyTotalText.text = $"{data.electricParams.energyTotal:F1} kWh";
//        }

//        // 更新传感器数据
//        if (data.sensorData != null)
//        {
//            UpdateSensorDataDisplay(data.sensorData);
//        }
//        else
//        {
//            // 如果没有传感器数据，显示默认值或提示
//            SetDefaultSensorValues();
//        }
//    }

//    void UpdateSensorDataDisplay(SensorData sensorData)
//    {
//        // 温度
//        temperatureText.text = $"{sensorData.temperature:F1}°C";
//        UpdateSensorStatusIcon(temperatureStatusIcon, sensorData.temperature, temperatureAlertThreshold);

//        // 湿度
//        humidityText.text = $"{sensorData.humidity:F1}%";
//        UpdateSensorStatusIcon(humidityStatusIcon, sensorData.humidity, humidityAlertThreshold);

//        // 潮湿度
//        moistureText.text = $"{sensorData.moisture:F1}%";
//        UpdateSensorStatusIcon(moistureStatusIcon, sensorData.moisture, moistureAlertThreshold);

//        // 气压
//        airPressureText.text = $"{sensorData.airPressure:F1} hPa";

//        // 烟雾浓度
//        smokeDensityText.text = $"{sensorData.smokeDensity:F2} mg/m³";

//        // 噪音水平
//        noiseLevelText.text = $"{sensorData.noiseLevel:F1} dB";

//        // 显示传感器最后更新时间
//        if (sensorData.lastSensorUpdate != DateTime.MinValue)
//        {
//            // 可以添加时间显示UI
//        }
//    }

//    void UpdateSensorStatusIcon(Image statusIcon, float value, float threshold)
//    {
//        if (statusIcon == null) return;

//        if (value > threshold)
//        {
//            statusIcon.color = Color.red; // 报警状态
//        }
//        else if (value > threshold * 0.8f)
//        {
//            statusIcon.color = Color.yellow; // 警告状态
//        }
//        else
//        {
//            statusIcon.color = Color.green; // 正常状态
//        }
//    }

//    void SetDefaultSensorValues()
//    {
//        temperatureText.text = "N/A";
//        humidityText.text = "N/A";
//        moistureText.text = "N/A";
//        airPressureText.text = "N/A";
//        smokeDensityText.text = "N/A";
//        noiseLevelText.text = "N/A";
//    }

//    Color GetStatusColor(string status)
//    {
//        switch (status.ToLower())
//        {
//            case "available": return Color.green;
//            case "charging": return Color.blue;
//            case "fault": return Color.red;
//            case "offline": return Color.gray;
//            default: return Color.white;
//        }
//    }

//    void ShowLoadingState()
//    {
//        stationNameText.text = "加载中...";
//        statusText.text = "查询中";
//        SetDefaultSensorValues();
//    }

//    void ShowErrorState(string errorMessage)
//    {
//        statusText.text = errorMessage;
//        statusText.color = Color.red;
//    }

//    // 手动刷新数据的方法
//    public void RefreshData()
//    {
//        if (!string.IsNullOrEmpty(currentStationID))
//        {
//            ShowLoadingState();
//            DataManager.Instance.GetStationDataByID(currentStationID, OnStationDataReceived, true);
//        }
//    }

//    // 返回地图场景的方法
//    public void ReturnToMap()
//    {
//        SceneManager.LoadScene("MapScene");
//    }
//}