using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class ChargerIDAssigner : MonoBehaviour
{
    // 确保在其他脚本的 Start 之前运行
    void Awake()
    {
        AssignIDsAndFixData();
    }

    void AssignIDsAndFixData()
    {
        // 1. 查找场景中所有的 ChargerClick 组件
        ChargerClick[] chargers = FindObjectsOfType<ChargerClick>();

        if (chargers == null || chargers.Length == 0)
        {
            Debug.LogWarning("[ChargerIDAssigner] 场景中未找到 ChargerClick 组件！");
            return;
        }

        // 2. 排序，确保 ID 分配顺序一致
        var sortedChargers = chargers.OrderBy(c => c.gameObject.name).ToArray();
        int chargerCount = sortedChargers.Length;

        Debug.Log($"[ChargerIDAssigner] 找到 {chargerCount} 个充电桩，开始自动分配 ID...");

        // 3. 分配 ID
        for (int i = 0; i < chargerCount; i++)
        {
            string newID = "CZ-" + (i + 1).ToString("D2");
            sortedChargers[i].gunID = newID;
            // Debug.Log($"[ChargerIDAssigner] 已分配: {sortedChargers[i].gameObject.name} -> {newID}");
        }

        // 4. 关键修复：找到数据生成脚本，并确保它生成的数量足够
        StationDataGenerate generator = FindObjectOfType<StationDataGenerate>();
        if (generator != null)
        {
            // 脚本默认是 8 个，如果场景里有 11 个，那么第 9-11 个就没有数据，点击就会显示空白
            if (generator.gunCount < chargerCount)
            {
                Debug.LogWarning($"[ChargerIDAssigner] 检测到数据生成数量 ({generator.gunCount}) 少于实际充电桩数量 ({chargerCount})，正在自动修正...");
                generator.gunCount = chargerCount;
            }
        }
        else
        {
            Debug.LogError("[ChargerIDAssigner] 场景中未找到 StationDataGenerate 脚本！请确保它挂载在某个物体上。");
        }
    }
}
