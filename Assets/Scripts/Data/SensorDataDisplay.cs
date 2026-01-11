using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SensorDataDisplay : MonoBehaviour
{
    [Header("传感器数据显示")]
    public Text sensorNameText;
    public Text sensorValueText;
    public Image statusIndicator;
    public Slider valueSlider;

    [Header("传感器配置")]
    public string sensorUnit = "";
    public float minValue = 0f;
    public float maxValue = 100f;
    public float warningThreshold = 80f;
    public float dangerThreshold = 90f;

    public TMP_Text txt_gunID;
    public TMP_Text txt_gunStatus;
    public TMP_Text txt_connectorType;
    public TMP_Text txt_currentPower;

    public void Initialize(string sensorName, float value)
    {
        if (sensorNameText != null)
            sensorNameText.text = sensorName;

        UpdateValue(value);
    }

    public void UpdateValue(float value)
    {
        if (sensorValueText != null)
            sensorValueText.text = $"{value:F1}{sensorUnit}";

        if (valueSlider != null)
        {
            valueSlider.minValue = minValue;
            valueSlider.maxValue = maxValue;
            valueSlider.value = Mathf.Clamp(value, minValue, maxValue);
        }

        if (statusIndicator != null)
        {
            if (value >= dangerThreshold)
                statusIndicator.color = Color.red;
            else if (value >= warningThreshold)
                statusIndicator.color = Color.yellow;
            else
                statusIndicator.color = Color.green;
        }
    }

    //接收点击匹配的充电枪数据，显示详情
    public void ShowGunDetail(ChargingGun clickGun)
    {
        // 这里写你赋值UI的逻辑，示例如下，你替换成自己的文本框变量名就行
        if (clickGun != null)
        {
            // 示例：txt_gunID是你自己的UI文本框变量名，按你的实际名字改
            txt_gunID.text = clickGun.gunID;
            txt_gunStatus.text = clickGun.status;
            txt_connectorType.text = clickGun.connectorType;
            txt_currentPower.text = clickGun.currentPower.ToString("F1") + " kW";

            // 故障标红 可选加分
            if (clickGun.status.Contains("故障") || clickGun.status.Contains("老化"))
            {
                txt_gunStatus.color = Color.red;
            }
            else
            {
                txt_gunStatus.color = Color.black;
            }
        }
    }

}
