using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public GameObject ReturnMapButton;      // 返回地图按钮
    public GameObject ReturnEditButton;     //返回编辑模式按钮
    public GameObject LeftFrame;
    public GameObject RightFrame;
    public GameObject ChargerStationLeftFrame;
    public GameObject ChargerStationRightFrame;
    public GameObject Frame;

    public GameObject ChargerCanvans;

    internal OptimizedUIRuntime Dashboard { get; set; }

    public ChargingFieldData chargingFieldData = null;

    //编辑模式切换到地图模式时调用此方法
    public void EditToMapFrameShows()
    {
        ChargerStationLeftFrame.SetActive(false);
        ChargerStationRightFrame.SetActive(false);
        Frame.SetActive(true);
        ReturnMapButton.SetActive(false);
        if (chargingFieldData != null)
        {
            chargingFieldData.isUIBinded = false; // 重置绑定标记
            chargingFieldData = null;
        }
    }

    //地图模式切换到编辑模式时调用此方法
    public void MapToEditFrameShows()
    {
        ChargerStationLeftFrame.SetActive(true);
        ChargerStationRightFrame.SetActive(true);
        Frame.SetActive(false);
        ReturnMapButton.SetActive(true);
        // ========== 核心修复：增加空值判断，避免空指针报错 ==========
        if (Dashboard == null && chargingFieldData != null)
        {
            chargingFieldData.AutoBindUI();  // 绑定UI
            chargingFieldData.FillFieldDataToUI(); // 填充数据
        }
    }

    //从充电桩特写到充电场景编辑模式时调用此方法
    public void ChargerToEditFrameShows()
    {
        ReturnMapButton.SetActive(true);
        ReturnEditButton.SetActive(false);
        ChargerStationLeftFrame.SetActive(true);
        ChargerStationRightFrame.SetActive(true);
        LeftFrame.SetActive(false);
        RightFrame.SetActive(false);
        if (ChargerCanvans != null) ChargerCanvans.SetActive(false);
        ChargerCanvans = null;
    }

    //从充电场景编辑模式到充电桩特写时调用此方法
    public void EditToChargerFrameShows()
    {
        ReturnMapButton.SetActive(false);
        ReturnEditButton.SetActive(true);
        ChargerStationLeftFrame.SetActive(false);
        ChargerStationRightFrame.SetActive(false);
        LeftFrame.SetActive(true);
        RightFrame.SetActive(true);
        if (ChargerCanvans != null) ChargerCanvans.SetActive(true);
    }
}