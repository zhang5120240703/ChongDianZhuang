using System;
using System.Collections.Generic;
using static UnityEditor.FilePathAttribute;

[System.Serializable]
public class ChargingStationData
{
    public string stationID;
    public string stationName;
    public string status; // 充电站状态
    public Location location;
    public ElectricParameters electricParams;
    public List<ChargingGun> guns;
    public SensorData sensorData; // 新增传感器数据
    public OrderInfo currentOrder;
    public List<FaultRecord> faultRecords;
    public DateTime lastUpdateTime;
}

[System.Serializable]
public class ElectricParameters
{
    public float voltage; // 电压
    public float current; // 电流
    public float power; // 功率
    public float energyTotal; // 累计电量
}

[System.Serializable]
public class ChargingGun
{
    public string gunID;
    public string status; // 状态
    public string connectorType; // 接口类型
    public float currentPower;
}

[System.Serializable]
public class SensorData
{
    public float temperature; // 温度
    public float humidity; // 湿度
    public float moisture; // 潮湿度
    public float airPressure; // 气压
    public float smokeDensity; // 烟雾浓度
    public float noiseLevel; // 噪音水平
    public DateTime lastSensorUpdate;
}

[System.Serializable]
public class OrderInfo
{
    public string orderID;
    public string userID;
    public DateTime startTime;
    public DateTime endTime;
    public float chargedEnergy;
    public float amount;
}

[System.Serializable]
public class FaultRecord
{
    public string faultCode;
    public string description;
    public DateTime occurTime;
    public string severity; // 严重程度
}