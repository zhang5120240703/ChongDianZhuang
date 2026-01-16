using TMPro;
using UnityEngine;

public class ChargerSensorDataReceiver : MonoBehaviour
{
    // 挂载在 "DataOverviewText" 上
    // 接收外部传来的数据并显示

    private TMP_Text myText;

    void Awake()
    {
        myText = GetComponent<TMP_Text>();
        if (myText == null)
        {
            Debug.LogError($"[ChargerSensorDataReceiver] {name} 缺少 TextMeshProUGUI 组件！");
        }
    }

    // 公开方法：供外部调用更新数据
    public void UpdateData(string label, string value)
    {
        if (myText != null)
        {
            // 格式化显示： "温度: 25.0 C"
            myText.text = $"{label}: {value}";
            
            // 调试日志，确保数据传过来
            Debug.Log($"[Receiver] {name} 更新为: {myText.text}");
        }
    }
}
