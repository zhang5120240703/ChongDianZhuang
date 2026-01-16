using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public GameObject ReturnMapButton;      // 返回地图按钮
    public GameObject ReturnEditButton;     //返回编辑模式按钮
    public GameObject LeftFrame;
    public GameObject RightFrame;
    public GameObject ChargerStationFrame;
    public GameObject Frame;

    public GameObject ChargerCanvans;


    //编辑模式切换到地图模式时调用此方法
    public void EditToMapFrameShows()
    {
        ChargerStationFrame.SetActive(false);
        Frame.SetActive(true);
        ReturnMapButton.SetActive(false);
    }

    //地图模式切换到编辑模式时调用此方法
    public void MapToEditFrameShows()
    {
        ChargerStationFrame.SetActive(true);
        Frame.SetActive(false);
        ReturnMapButton.SetActive(true);
    }

    //从充电桩特写到充电场景编辑模式时调用此方法
    public void ChargerToEditFrameShows()
    {
        ReturnMapButton.SetActive(true);
        ReturnEditButton.SetActive(false);
        ChargerStationFrame.SetActive(true);
        LeftFrame.SetActive(false);
        RightFrame.SetActive(false);
        ChargerCanvans.SetActive(false);
        ChargerCanvans = null;
    }

    //从充电场景编辑模式到充电桩特写时调用此方法
    public void EditToChargerFrameShows()
    {
        ReturnMapButton.SetActive(false);
        ReturnEditButton.SetActive(true);
        ChargerStationFrame.SetActive(false);
        LeftFrame.SetActive(true);
        RightFrame.SetActive(true);
        ChargerCanvans.SetActive(true);
    }
}
