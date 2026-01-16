using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ChargerCount : MonoBehaviour
{
    public int chargerCount = 0;
    private TMP_Text CountText;
    public ModelManager ModelManager;
    private void Start()
    {
        ModelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();
        CountText = this.GetComponent<TMP_Text>();
    }
    private void Update()
    {
        CountText.text = $"充电桩总数量：{ModelManager.Chargers.Count}";
    }
}
