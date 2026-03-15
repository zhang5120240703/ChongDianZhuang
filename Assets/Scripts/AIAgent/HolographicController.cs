using UnityEngine;
using UnityEngine.UI; // 如果使用 TextMeshPro，请换成 TMPro 命名空间

public class HolographicController : MonoBehaviour
{
    [Header("UI 引用")]
    public Text statusText; // 用于展示 AI 思考过程的 UI 文本

    [Header("材质警示配置")]
    [ColorUsage(true, true)] // 允许 HDR 颜色，实现光晕 (Bloom) 发光效果
    public Color criticalEmissionColor = Color.red * 5f; // 乘以 5f 增强发光强度

    /// <summary>
    /// 被主线程调用：更新 UI 呈现大模型思考过程
    /// </summary>
    public void UpdateCyberTypewriter(string message)
    {
        if (statusText != null)
        {
            statusText.text = $"> Nexus-Prime:\n{message}";
            // 真实项目中这里可以触发一个协程，做逐字敲击的音效和视觉特效
        }
    }

    /// <summary>
    /// 被主线程调用：执行 3D 元器件高亮与 UI 派单展示
    /// </summary>
    public void TriggerFatalAlarm(TwinSystemPayload payload)
    {
        Debug.Log($"[Holo-System] 接收到终极派单，目标锁定: {payload.TwinVisualTarget}");

        // 1. 动态寻址：在庞大的 3D 充电桩模型中找到那个损坏的元器件
        // 你的 Unity 场景中必须有一个 GameObject 的名字与 payload.TwinVisualTarget 绝对一致 (如 "PCB_Component_MOSFET_Q12")
        GameObject targetComponent = GameObject.Find(payload.TwinVisualTarget);

        if (targetComponent != null)
        {
            // 2. 物理材质入侵：开启高危泛红呼吸光
            Renderer renderer = targetComponent.GetComponent<Renderer>();
            if (renderer != null)
            {
                // 激活材质的发光关键字 (适用于 URP/HDRP 或标准材质)
                renderer.material.EnableKeyword("_EMISSION");
                renderer.material.SetColor("_EmissionColor", criticalEmissionColor);
                Debug.Log($"[Holo-System] {payload.TwinVisualTarget} 已点亮危急状态！");
            }
        }
        else
        {
            Debug.LogWarning($"[Holo-System] 未在 3D 场景中寻找到孪生坐标: {payload.TwinVisualTarget}。请检查模型命名。");
        }

        // 3. TODO: 弹出炫酷的 UI 面板，将 payload.AgentDiagnosisResult 里的【维修方案】、【备件列表】用图表展示出来。
        UpdateCyberTypewriter($"<color=red>【致命故障】</color>\n原因: {payload.AgentDiagnosisResult.RootCause.Description}\n动作: {payload.AgentDiagnosisResult.PrecisionDispatchPlan.ActionRequired}");
    }
}