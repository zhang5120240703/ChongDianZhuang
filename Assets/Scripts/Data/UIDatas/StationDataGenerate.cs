using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Serializable]
public class Location
{
    public string province;
    public string city;
    public string address;
}

[System.Serializable]
public class ChargingStationData
{
    public string stationID;
    public string stationName;
    public string status; // 充电站状态
    public Location location;
    public ElectricParameters electricParams;
    public List<ChargingGun> guns;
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
    public string faultCode;//错误码
    public string description;//错误描述
    public DateTime occurTime;
    public string severity; // 严重程度
}

// ========== 【新增核心类】单桩完整数据封装 → 每个桩绑定一份，独立不重复 ==========
[System.Serializable]
public class SingleChargerAllData
{
    public ChargingGun gunData;          // 当前桩的基础信息
    public SensorData sensorData;        // 当前桩的专属传感器数据
    public List<FaultRecord> faultData;  // 当前桩的专属故障记录
}

//自动生成模拟数据的脚本 - 生成【每个桩的独立数据】
public class StationDataGenerate : MonoBehaviour
{
    public ChargingStationData stationData; // 充电站全局汇总数据
    public int gunCount = 8; // 你的充电桩总数，填多少生成多少份独立数据
    public List<SingleChargerAllData> allSingleChargerData; // 所有桩的独立数据列表【核心】

    // ====== 新增：传感器合理区间配置 (可在面板调节，一目了然) ======
    [Header("传感器数值安全区间")]
    public float tempMin = 26f; public float tempMax = 40f;
    public float humiMin = 40f; public float humiMax = 70f;
    public float moistMin = 25f; public float moistMax = 55f;
    public float smokeMin = 0f; public float smokeMax = 0.06f;
    public float pressMin = 998f; public float pressMax = 1020f;
    public float noiseMin = 50f; public float noiseMax = 75f;

    int count = 0;
    void Start()
    {
        GenerateAllSimulateData();
    }

    void Update()
    {
        // 全局数据轻微波动
        if (stationData != null && stationData.electricParams != null)
        {
            stationData.electricParams.voltage += UnityEngine.Random.Range(-0.2f, 0.2f);
            stationData.electricParams.current += UnityEngine.Random.Range(-0.1f, 0.1f);
            stationData.electricParams.power = Mathf.Round((stationData.electricParams.voltage * stationData.electricParams.current) / 1000 * 10) / 10;
            stationData.lastUpdateTime = DateTime.Now;
            // 电压电流也做区间限制，防止数值异常
            stationData.electricParams.voltage = Mathf.Clamp(stationData.electricParams.voltage, 370, 390);
            stationData.electricParams.current = Mathf.Clamp(stationData.electricParams.current, 15, 40);
        }

        // 【关键修复】每个桩的独立传感器数据 各自波动 + 区间锁定 → 永不负数、永不越界
        if (allSingleChargerData != null && allSingleChargerData.Count > 0)
        {
            foreach (var singleData in allSingleChargerData)
            {
                singleData.sensorData.temperature += UnityEngine.Random.Range(-0.15f, 0.15f);
                singleData.sensorData.humidity += UnityEngine.Random.Range(-0.3f, 0.3f);
                singleData.sensorData.smokeDensity += UnityEngine.Random.Range(-0.001f, 0.001f);
                singleData.sensorData.moisture += UnityEngine.Random.Range(-0.2f, 0.2f);
                singleData.sensorData.airPressure += UnityEngine.Random.Range(-0.5f, 0.5f);
                singleData.sensorData.noiseLevel += UnityEngine.Random.Range(-0.3f, 0.3f);

                // ========== 核心修复：数值区间锁定，彻底解决负数问题 ==========
                singleData.sensorData.temperature = Mathf.Clamp(singleData.sensorData.temperature, tempMin, tempMax);
                singleData.sensorData.humidity = Mathf.Clamp(singleData.sensorData.humidity, humiMin, humiMax);
                singleData.sensorData.smokeDensity = Mathf.Clamp(singleData.sensorData.smokeDensity, smokeMin, smokeMax);
                singleData.sensorData.moisture = Mathf.Clamp(singleData.sensorData.moisture, moistMin, moistMax);
                singleData.sensorData.airPressure = Mathf.Clamp(singleData.sensorData.airPressure, pressMin, pressMax);
                singleData.sensorData.noiseLevel = Mathf.Clamp(singleData.sensorData.noiseLevel, noiseMin, noiseMax);

                singleData.sensorData.lastSensorUpdate = DateTime.Now;
            }
        }
    }

    // ========== 核心方法：生成充电站全局数据 + 每个桩的【独立专属数据】 ==========
    void GenerateAllSimulateData()
    {
        stationData = new ChargingStationData();
        allSingleChargerData = new List<SingleChargerAllData>();//初始化独立数据列表

        //1. 充电站全局基础信息
        stationData.stationID = "CS-20260111-001";
        stationData.stationName = "充电桩运维站";
        stationData.status = "正常运行(脱保期)";
        stationData.lastUpdateTime = DateTime.Now;
        stationData.location = new Location() { province = "四川省", city = "绵阳市", address = "A区充电站" };

        //2. 充电站全局电气参数
        float vol = UnityEngine.Random.Range(378, 382);
        float cur = UnityEngine.Random.Range(20, 35);
        float pow = Mathf.Round((vol * cur) / 1000 * 10) / 10;
        stationData.electricParams = new ElectricParameters() { voltage = vol, current = cur, power = pow, energyTotal = UnityEngine.Random.Range(125000, 186000) };

        //3. 批量生成【每个充电桩的独立数据】- 核心！！！
        string[] faultCodes = { "E001", "E003", "E005", "E012" };
        string[] faultDesc = { "模块老化，功率偏低", "温度过高预警", "通信故障，数据中断", "接口接触不良" };
        string[] severity = { "轻微", "中等", "严重", "紧急" };

        for (int i = 1; i <= gunCount; i++)
        {
            // 创建单桩完整数据对象
            SingleChargerAllData singleData = new SingleChargerAllData();
            // ===== 3.1 单桩基础信息 - 独立随机，绝不重复 =====
            singleData.gunData = new ChargingGun();
            singleData.gunData.gunID = "CZ-" + i.ToString("D2");
            int stateRan = UnityEngine.Random.Range(1, 11);
            if (stateRan <= 5) singleData.gunData.status = "正常充电";
            else if (stateRan <= 8) singleData.gunData.status = "待机闲置";
            else singleData.gunData.status = "故障停机(脱保老化)";
            singleData.gunData.connectorType = UnityEngine.Random.Range(1, 3) == 1 ? "国标直流快充" : "交流慢充";
            singleData.gunData.currentPower = singleData.gunData.status.Contains("正常") ? UnityEngine.Random.Range(15, 60) : 0;

            // ===== 3.2 单桩专属传感器数据 - 独立随机，每个桩温湿度/烟雾都不同 =====
            singleData.sensorData = new SensorData();
            singleData.sensorData.temperature = UnityEngine.Random.Range(tempMin, tempMax);
            singleData.sensorData.humidity = UnityEngine.Random.Range(humiMin, humiMax);
            singleData.sensorData.moisture = UnityEngine.Random.Range(moistMin, moistMax);
            singleData.sensorData.airPressure = UnityEngine.Random.Range(pressMin, pressMax);
            singleData.sensorData.smokeDensity = UnityEngine.Random.Range(smokeMin, smokeMax);
            singleData.sensorData.noiseLevel = UnityEngine.Random.Range(noiseMin, noiseMax);
            singleData.sensorData.lastSensorUpdate = DateTime.Now;

            // ===== 3.3 单桩专属故障记录 - 独立随机 =====
            singleData.faultData = new List<FaultRecord>();
            int faultCount = UnityEngine.Random.Range(0, 3);
            for (int j = 0; j < faultCount; j++)
            {
                singleData.faultData.Add(new FaultRecord()
                {
                    faultCode = faultCodes[j],
                    description = faultDesc[j],
                    occurTime = DateTime.Now.AddDays(-UnityEngine.Random.Range(1, 10)),
                    severity = severity[j]
                });
            }
            // 添加到全局列表
            allSingleChargerData.Add(singleData);
        }
        stationData.guns = allSingleChargerData.ConvertAll(x => x.gunData);
    }

    public SingleChargerAllData GetSingleChargerDataByID(string gunID)
    {
        if (allSingleChargerData == null || allSingleChargerData.Count == 0) return null;
        return allSingleChargerData.Find(x => x.gunData.gunID == gunID);
    }

    public int GetOutOfWarrantyChargerCount()
    {
        count = 0;
        foreach (var singleData in allSingleChargerData)
        {
            if (singleData.gunData.status.Contains("故障停机(脱保老化)"))
            {
                count++;
            }
        }
        return count;
    }
}