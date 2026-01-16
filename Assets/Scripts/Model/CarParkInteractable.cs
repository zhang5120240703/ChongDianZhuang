using UnityEngine;

public class CarPartInteractable : MonoBehaviour, IInteractable
{
    public Color highlightColor = Color.yellow;
    private Color originalColor;
    private Renderer objectRenderer;

    void Start()
    {
        objectRenderer = GetComponent<Renderer>();
        if (objectRenderer != null)
        {
            originalColor = objectRenderer.material.color;
        }
    }

    // 实现 IInteractable 接口的方法
    public void OnClicked()
    {
        Debug.Log("你点击了: " + gameObject.name);
        // 这里可以添加任何你想要的交互逻辑
        // 例如：改变颜色、播放动画、显示信息等
        if (objectRenderer != null)
        {
            objectRenderer.material.color = highlightColor;
            Invoke("ResetColor", 1.0f); // 1秒后恢复颜色
        }
    }

    void ResetColor()
    {
        if (objectRenderer != null)
        {
            objectRenderer.material.color = originalColor;
        }
    }
}