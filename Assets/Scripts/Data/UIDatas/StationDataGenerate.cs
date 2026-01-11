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

//自动生成模拟数据的脚本
public class StationDataGenerate : MonoBehaviour
{
    // 全局公开变量：你的充电站完整数据，赋值后其他脚本可以直接调用，拖拽绑定UI都靠它
    public ChargingStationData stationData;
    // 可自定义充电枪数量，比如你的场景有8个桩/16个枪，改这个数字就行
    public int gunCount = 8;

    

    void Start()
    {
        //启动自动生成所有模拟数据
        GenerateAllSimulateData();
    }

    void Update()
    {
        //让电压/电流/温度/功率 轻微波动，模拟真实传感器实时传回的数据
        if (stationData != null)
        {
            stationData.electricParams.voltage += UnityEngine.Random.Range(-0.2f, 0.2f);
            stationData.electricParams.current += UnityEngine.Random.Range(-0.1f, 0.1f);
            stationData.electricParams.power = Mathf.Round((stationData.electricParams.voltage * stationData.electricParams.current) / 1000 * 10) / 10;
            stationData.sensorData.temperature += UnityEngine.Random.Range(-0.1f, 0.1f);
            stationData.sensorData.humidity += UnityEngine.Random.Range(-0.2f, 0.2f);
            // 刷新最后更新时间
            stationData.lastUpdateTime = DateTime.Now;
            stationData.sensorData.lastSensorUpdate = DateTime.Now;
        }
    }

    // ========== 核心方法：生成所有模拟数据 ==========
    void GenerateAllSimulateData()
    {
        stationData = new ChargingStationData();

        //充电站基础信息
        stationData.stationID = "CS-20260111-001";
        stationData.stationName = "充电桩运维站";
        stationData.status = "正常运行";
        stationData.lastUpdateTime = DateTime.Now;

        //充电站位置信息
        stationData.location = new Location()
        {
            province = "四川省",
            city = "绵阳市",
            address = "A区充电站"
        };

        //充电站总电气参数（全站汇总）
        stationData.electricParams = new ElectricParameters()
        {
            voltage = UnityEngine.Random.Range(378, 382), // 充电桩国标电压380V
            current = UnityEngine.Random.Range(20, 35),
            power = Mathf.Round((stationData.electricParams.voltage * stationData.electricParams.current) / 1000 * 10) / 10,
            energyTotal = UnityEngine.Random.Range(125000, 186000) // 累计发电量，真实区间
        };

        //传感器实时数据（温湿度/烟雾/潮湿度 等，运维核心，脱保桩重点监控）
        stationData.sensorData = new SensorData()
        {
            temperature = UnityEngine.Random.Range(28, 38), // 脱保桩老化，温度偏高，合理
            humidity = UnityEngine.Random.Range(45, 65),
            moisture = UnityEngine.Random.Range(30, 50),
            airPressure = UnityEngine.Random.Range(998, 1020),
            smokeDensity = UnityEngine.Random.Range(0, 0.05f), // 正常无烟雾，故障时会升高
            noiseLevel = UnityEngine.Random.Range(55, 70),
            lastSensorUpdate = DateTime.Now
        };

        //批量生成【充电枪/充电桩】数据
        stationData.guns = new List<ChargingGun>();
        for (int i = 1; i <= gunCount; i++)
        {
            ChargingGun gun = new ChargingGun();
            gun.gunID = "CZ-" + i.ToString("D2"); // 自动生成编号 CZ-01 CZ-02 ... CZ-08
            // 随机分配枪的状态，贴合真实场站
            int stateRan = UnityEngine.Random.Range(1, 11);
            if (stateRan <= 5) gun.status = "正常充电";
            else if (stateRan <= 8) gun.status = "待机闲置";       
            else gun.status = "故障停机(脱保老化)"; // 核心标注脱保故障

            // 随机分配接口类型
            gun.connectorType = UnityEngine.Random.Range(1, 3) == 1 ? "国标直流快充" : "交流慢充";
            // 实时功率根据状态赋值
            gun.currentPower = gun.status.Contains("正常") ? UnityEngine.Random.Range(15, 60) : 0;
            // 添加到列表
            stationData.guns.Add(gun);
        }

        //当前订单信息（模拟有用户充电）
        stationData.currentOrder = new OrderInfo()
        {
            orderID = "OD-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
            userID = "USER-00762",
            startTime = DateTime.Now.AddHours(-1),
            endTime = DateTime.Now.AddHours(1),
            chargedEnergy = UnityEngine.Random.Range(15, 40),
            amount = UnityEngine.Random.Range(25, 70)
        };

        //故障记录（脱保桩核心！模拟历史故障，贴合运维痛点）
        stationData.faultRecords = new List<FaultRecord>();
        string[] faultCodes = { "E001", "E003", "E005", "E012" };
        string[] faultDesc = { "模块老化，功率偏低", "温度过高预警", "通信故障，数据中断", "接口接触不良" };
        string[] severity = { "轻微", "中等", "严重", "紧急" };
        for (int i = 0; i < 3; i++)
        {
            stationData.faultRecords.Add(new FaultRecord()
            {
                faultCode = faultCodes[i],
                description = faultDesc[i],
                occurTime = DateTime.Now.AddDays(-UnityEngine.Random.Range(1, 10)),
                severity = severity[i]
            });
        }
    }

    
}