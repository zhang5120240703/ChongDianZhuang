using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SensorDataDisplay : MonoBehaviour
{
    [Header("传感器简单显示")]
    public Text sensorNameText;
    public Text sensorValueText;
    public Image statusIndicator;
    public Slider valueSlider;

    [Header("����������")]
    public string sensorUnit = "";
    public float minValue = 0f;
    public float maxValue = 100f;
    public float warningThreshold = 80f;
    public float dangerThreshold = 90f;

    [Header("������Ϣ")]
    public TMP_Text txt_gunID;
    public TMP_Text txt_gunStatus;
    public TMP_Text txt_connectorType;
    public TMP_Text txt_currentPower;

    [Header("����������� (Receiverģʽ)")]
    public ChargerSensorDataReceiver recv_temperature;   // �¶�
    public ChargerSensorDataReceiver recv_humidity;      // ʪ��
    public ChargerSensorDataReceiver recv_airPressure;   // ��ѹ

    [Header("�Ҳ��������� (Receiverģʽ)")]
    public ChargerSensorDataReceiver recv_smokeDensity;  // ����Ũ��
    public ChargerSensorDataReceiver recv_noiseLevel;    // ����ˮƽ
    public ChargerSensorDataReceiver recv_moistureData;  // ��ˮ

    // �Զ��޸� UI ���߼�
    void Start()
    {
        // �����Զ��� UI
        AutoBindUI();
    }

    void AutoBindUI()
    {
        Debug.Log($"[SensorDataDisplay] {name} ��ʼ�Զ��� UI...");
        
        // 1. ���һ�󶨺�����Ϣ (ͨ���ڳ��׮����)
        BindOrFind(ref txt_gunID, "ID");
        BindOrFind(ref txt_gunStatus, "Status");
        BindOrFind(ref txt_connectorType, "CurrentType");
        BindOrFind(ref txt_currentPower, "CurrentPower");

        // 2. ����������� (�����ұ��أ�����Ҳ�������ȫ�֣�)
        
        // --- ����� ---
        Transform leftFrame = FindFrame("LeftFrame");
        if (leftFrame != null)
        {
            // ��Ϊ���� ChargerSensorDataReceiver ���
            var leftReceivers = leftFrame.GetComponentsInChildren<ChargerSensorDataReceiver>();
            Debug.Log($"[SensorDataDisplay] �� LeftFrame ���ҵ� {leftReceivers.Length} �����ݽ�����");
            
            // �򵥷�����ԣ���˳�����
            int index = 0;
            foreach (var r in leftReceivers)
            {
                // ��ʹ֮ǰ�󶨹���ҲҪ�������ã���Ϊȫ��UI���ܱ������ؽ�
                if (index == 0) { recv_temperature = r; Debug.Log($"���¶Ƚ�������: {r.name}"); }
                else if (index == 1) { recv_humidity = r; Debug.Log($"��ʪ�Ƚ�������: {r.name}"); }
                else if (index == 2) { recv_airPressure = r; Debug.Log($"����ѹ��������: {r.name}"); }
                index++;
            }
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} δ�ҵ� LeftFrame (���ػ�ȫ��)");
        }

        // --- �Ҳ��� ---
        Transform rightFrame = FindFrame("RightFrame");
        if (rightFrame != null)
        {
            var rightReceivers = rightFrame.GetComponentsInChildren<ChargerSensorDataReceiver>();
            Debug.Log($"[SensorDataDisplay] �� RightFrame ���ҵ� {rightReceivers.Length} �����ݽ�����");

            int index = 0;
            foreach (var r in rightReceivers)
            {
                if (index == 0) { recv_smokeDensity = r; Debug.Log($"�������������: {r.name}"); }
                else if (index == 1) { recv_noiseLevel = r; Debug.Log($"�������������: {r.name}"); }
                else if (index == 2) { recv_moistureData = r; Debug.Log($"�󶨻�ˮ��������: {r.name}"); }
                index++;
            }
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} δ�ҵ� RightFrame (���ػ�ȫ��)");
        }
    }

    // ���ܲ��ҿ�ܣ����ұ��أ�����ȫ��
    Transform FindFrame(string frameName)
    {
        // 1. ���Ա��ز���
        Transform canvas = transform.Find("Canvas");
        if (canvas == null) canvas = transform.Find("ChargerUI");
        if (canvas != null)
        {
            Transform localFrame = FindChildRecursive(canvas, frameName);
            if (localFrame != null) return localFrame;
        }

        // 2. ����ȫ�ֲ��� (GameObject.Find)
        GameObject globalObj = GameObject.Find(frameName);
        if (globalObj != null)
        {
            Debug.Log($"[SensorDataDisplay] {name} �ҵ���ȫ�� UI ����: {frameName}");
            return globalObj.transform;
        }

        return null;
    }

    // �����������󶨻����
    void BindOrFind(ref TMP_Text targetField, string childName)
    {
        if (targetField != null) return;
        var obj = FindChildRecursive(transform, childName);
        if (obj != null) targetField = obj.GetComponentInChildren<TMP_Text>();
    }

    Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            var result = FindChildRecursive(child, name);
            if (result != null) return result;
        }
        return null;
    }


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

    //接收到匹配的充电枪数据，显示逻辑
    public void ShowGunDetail(ChargingGun clickGun, SensorData sensorData = null)
    {
        // 关键修改：每次点击时重新尝试绑定 UI，因为全局 UI 可能随时变化，或者 Start 时还没准备好
        AutoBindUI();

        if (clickGun != null)
        {
            if (txt_gunID != null) txt_gunID.text = clickGun.gunID;
            if (txt_gunStatus != null) txt_gunStatus.text = clickGun.status;
            if (txt_connectorType != null) txt_connectorType.text = clickGun.connectorType;
            if (txt_currentPower != null) txt_currentPower.text = clickGun.currentPower.ToString("F1") + " kW";

            if (txt_gunStatus != null)
            {
                if (clickGun.status.Contains("故障") || clickGun.status.Contains("损坏"))
            {
                txt_gunStatus.color = Color.red;
            }
            else
            {
                txt_gunStatus.color = Color.black;
            }
        }
    }

        // ��ʾ���������ݵ���������
        if (sensorData != null)
        {
            // ��ࣺ��������
            // ʹ�� Receiver �� UpdateData ����
            if (recv_temperature != null) recv_temperature.UpdateData("Temp", $"{sensorData.temperature:F1} C");
            else Debug.LogWarning("recv_temperature δ�󶨣�");

            if (recv_humidity != null) recv_humidity.UpdateData("Humi", $"{sensorData.humidity:F1} %");
            if (recv_airPressure != null) recv_airPressure.UpdateData("Press", $"{sensorData.airPressure:F0}"); 

            // �Ҳࣺ��ȫ���
            if (recv_smokeDensity != null) recv_smokeDensity.UpdateData("Smoke", $"{sensorData.smokeDensity:F3}"); 
            if (recv_noiseLevel != null) recv_noiseLevel.UpdateData("Noise", $"{sensorData.noiseLevel:F1}"); 
            if (recv_moistureData != null) recv_moistureData.UpdateData("Water", $"{sensorData.moisture:F1} %");
        }
        else
        {
            Debug.LogWarning($"[SensorDataDisplay] {name} û�н��յ� SensorData ���ݣ�");
        }
    }
}
