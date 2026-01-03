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
}
