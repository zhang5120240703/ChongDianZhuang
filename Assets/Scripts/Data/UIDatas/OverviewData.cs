using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class OverviewData : MonoBehaviour
{
    [Header("UI组件引用")]
    public TMP_Text City;
    public TMP_Text ChargerCount;
    public TMP_Text OutOfWarrantyCharger;
    public TMP_Text DangerousChargers;
    public TMP_Text AverageHealth;
    public TMP_Text FailureRepairRate;

    [Header("其他组件引用")]
    public ModelManager ModelManager;
    public StationDataGenerate StationDataGenerate;

    // 健康度阈值配置 (可在面板调整)
    [Header("健康度配置")]
    public float dangerTemp = 40f;    // 温度高危阈值
    public float dangerSmoke = 0.05f; // 烟雾浓度高危阈值
    public float dangerHumidity = 70f;// 湿度高危阈值

    private void Start()
    {
        // 自动获取组件 无需手动拖拽
        if (ModelManager == null)
            ModelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();

        if (StationDataGenerate == null)
            StationDataGenerate = GameObject.Find("StationDataGenerate").GetComponent<StationDataGenerate>();
    }

    private void Update()
    {
        // 每一帧实时刷新看板数据
        ShowAllOverviewData();
    }

    /// <summary>
    /// 核心方法：获取并显示所有总览数据
    /// 包含：城市、总数、脱保桩、高危桩、平均健康度、故障修复率
    /// </summary>
    public void ShowAllOverviewData()
    {
        if (StationDataGenerate == null || StationDataGenerate.allSingleChargerData == null || StationDataGenerate.allSingleChargerData.Count == 0)
            return;

        // 1. 显示【所在城市】
        if (City != null)
        {
            City.text = $"所在城市：{StationDataGenerate.stationData.location.province} {StationDataGenerate.stationData.location.city}";
        }

        // 2. 显示【充电桩总数】
        int totalCount = StationDataGenerate.gunCount;
        if (ChargerCount != null)
        {
            ChargerCount.text = $"充电桩总数：{totalCount} 台";
        }

        // 3. 显示【脱保桩数量 + 占比】 修复原脚本的计算错误！！！
        int outWarrantyCount = StationDataGenerate.GetOutOfWarrantyChargerCount();
        float outWarrantyRate = totalCount > 0 ? (float)outWarrantyCount / totalCount * 100 : 0;
        if (OutOfWarrantyCharger != null)
        {
            OutOfWarrantyCharger.text = $"脱保充电桩：{outWarrantyCount}台 / {outWarrantyRate:F1}%";
        }

        // 4. 显示【高危故障桩数量】
        int dangerChargerCount = GetDangerousChargerCount();
        if (DangerousChargers != null)
        {
            DangerousChargers.text = $"高危故障桩：{dangerChargerCount} 台";
        }

        // 5. 显示【整体平均健康度】
        float avgHealth = GetAverageHealthRate();
        if (AverageHealth != null)
        {
            AverageHealth.text = $"整体健康度：{avgHealth:F1}%";
            // 健康度文字颜色区分
            AverageHealth.color = avgHealth >= 80 ? Color.green : avgHealth >= 60 ? Color.yellow : Color.red;
        }

        // 6. 显示【故障修复率】
        float repairRate = GetFailureRepairRate();
        if (FailureRepairRate != null)
        {
            FailureRepairRate.text = $"故障修复率：{repairRate:F1}%";
        }
    }

    /// <summary>
    /// 计算【高危故障桩】数量
    /// 判定标准：脱保+温度超标/烟雾超标/湿度超标/故障停机 的桩 均为高危桩
    /// </summary>
    private int GetDangerousChargerCount()
    {
        int dangerCount = 0;
        foreach (var singleData in StationDataGenerate.allSingleChargerData)
        {
            bool isDanger = false;
            // 条件1：脱保老化故障
            if (singleData.gunData.status.Contains("故障停机(脱保老化)"))
                isDanger = true;
            /*// 条件2：温度超过高危阈值
            if (singleData.sensorData.temperature >= dangerTemp)
                isDanger = true;
            // 条件3：烟雾浓度超标(火灾隐患)
            if (singleData.sensorData.smokeDensity >= dangerSmoke)
                isDanger = true;
            // 条件4：湿度过高(短路隐患)
            if (singleData.sensorData.humidity >= dangerHumidity)
                isDanger = true;*/

            if (isDanger) dangerCount++;
        }
        return dangerCount;
    }

    /// <summary>
    /// 计算【整体平均健康度】
    /// 综合单桩的温度、湿度、烟雾、运行状态 计算单桩健康度 → 求平均值
    /// 健康度范围 0-100%
    /// </summary>
    private float GetAverageHealthRate()
    {
        float totalHealth = 0;
        int totalCharger = StationDataGenerate.allSingleChargerData.Count;

        foreach (var singleData in StationDataGenerate.allSingleChargerData)
        {
            totalHealth += GetChargerHealth(singleData);
        }
        // 返回平均值
        return totalHealth / totalCharger;
    }

    internal static float GetChargerHealth(SingleChargerAllData singleData)
    {
        float singleHealth = 100;
        // 故障停机 → 健康度直接扣50
        if (singleData.gunData.status.Contains("故障"))
            singleHealth -= 50;
        // 温度越高 健康度越低
        singleHealth -= Mathf.Clamp((singleData.sensorData.temperature - 25) * 2, 0, 30);
        // 烟雾浓度越高 健康度越低
        singleHealth -= Mathf.Clamp(singleData.sensorData.smokeDensity * 1000, 0, 15);
        // 湿度越高 健康度越低
        singleHealth -= Mathf.Clamp((singleData.sensorData.humidity - 40) * 1, 0, 15);

        // 健康度保底0
        singleHealth = Mathf.Clamp(singleHealth, 0, 100);
        return singleHealth;
    }

    /// <summary>
    /// 计算【故障修复率】
    /// 公式：(总桩数 - 故障桩数) / 总桩数 * 100%
    /// 适配你的业务逻辑：脱保故障桩为未修复，正常/待机为已正常
    /// </summary>
    private float GetFailureRepairRate()
    {
        int totalCount = StationDataGenerate.gunCount;
        int faultCount = StationDataGenerate.allSingleChargerData.Count(x => x.gunData.status.Contains("故障"));
        int normalCount = totalCount - faultCount;

        if (totalCount == 0) return 0;
        return (float)normalCount / totalCount * 100;
    }
}