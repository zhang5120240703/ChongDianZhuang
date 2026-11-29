using UnityEngine;
using UnityEngine.UI; // 如果使用 TextMeshPro，请换成 TMPro 命名空间
using TMPro;// 引入 TMPro 命名空间

public class HolographicController : MonoBehaviour
{
    [Header("UI 引用")]
    public TMP_Text statusText; // 用于展示 AI 思考过程的 UI 文本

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
    /// 被主线程调用：执行 3D 元器件高亮与 UI 派单展示 (工业级增强版)
    /// </summary>
    public void TriggerFatalAlarm(TwinSystemPayload payload)
    {
        Debug.Log($"[Holo-System] 接收到终极派单，准备寻址...");

        try
        {
            GameObject targetComponent = GameObject.Find("PCB_Component_MOSFET");

            if (targetComponent != null)
            {
                Renderer renderer = targetComponent.GetComponent<Renderer>();
                if (renderer != null)
                {
                    // 暴力变红法则：直接修改基础颜色，兼容所有默认材质
                    renderer.material.color = Color.red;
                    if (renderer.material.HasProperty("_BaseColor")) renderer.material.SetColor("_BaseColor", Color.red);
                    Debug.Log($"[Holo-System] 成功将目标染红！");
                }
            }

            string cause = payload?.AgentDiagnosisResult?.RootCause?.Description ?? "原因解析失败";
            string action = payload?.AgentDiagnosisResult?.PrecisionDispatchPlan?.ActionRequired ?? "动作解析失败";

            // 打印到控制台，这是绝对不会被字体限制的证据
            Debug.Log($"=========== 终极指令 ===========\n原因: {cause}\n动作: {action}");

            UpdateCyberTypewriter($"<color=red>【致命故障指令】</color>\n原因: {cause}\n动作: {action}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Holo-System] 渲染管线崩溃: {e.Message}");
        }
    }

    /// <summary>
    /// 供外部（如“返回”按钮或退出模式脚本）调用：重置 AI 面板
    /// </summary>
    public void ResetAnalysisText()
    {
        // 1. 重置 UI 文本
        if (statusText != null)
        {
            statusText.text = "> Nexus-Prime:\n分析记录";
        }

        // ==========================================
        // [架构师附赠的高级体验]：顺手把发红的 Cube 变回白色
        // 这样你下次点进去别的桩，它就不会残留上一次的红光了
        // ==========================================
        try
        {
            GameObject targetComponent = GameObject.Find("PCB_Component_MOSFET");
            if (targetComponent != null)
            {
                Renderer renderer = targetComponent.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material.color = Color.white;
                    if (renderer.material.HasProperty("_BaseColor")) renderer.material.SetColor("_BaseColor", Color.white);
                }
            }
        }
        catch { }
    }
}