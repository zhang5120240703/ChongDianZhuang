using UnityEngine;

public class DynamicEmission : MonoBehaviour
{
    private Material targetMaterial;
    public float minIntensity = 0.5f; // 最小发光强度
    public float maxIntensity = 2.0f; // 最大发光强度
    public float pulseSpeed = 1.0f;   // 脉冲速度
    private Color baseEmissionColor; // 基础发光颜色

    void Start()
    {
        // 获取物体上的材质，确保使用的是实例化材质
        Renderer renderer = GetComponent<Renderer>();
        targetMaterial = renderer.material;

        // 启用材质的自发光关键字
        targetMaterial.EnableKeyword("_EMISSION");
        // 获取当前的自发光颜色作为基础颜色
        baseEmissionColor = targetMaterial.GetColor("_EmissionColor");
    }

    void Update()
    {
        // 计算一个在minIntensity和maxIntensity之间循环的值
        float intensity = minIntensity + Mathf.PingPong(Time.time * pulseSpeed, maxIntensity - minIntensity);

        // 将强度应用于基础颜色，并设置为新的自发光颜色
        Color currentEmission = baseEmissionColor * intensity;
        targetMaterial.SetColor("_EmissionColor", currentEmission);

        // 如果使用的是实时全局光照，可能需要通知引擎更新
        // DynamicGI.SetEmissive(GetComponent<Renderer>(), currentEmission);
    }
}