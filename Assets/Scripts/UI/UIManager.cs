using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public GameObject ReturnButton;      // 返回按钮
    public GameObject LeftFrame;
    public GameObject RightFrame;
    public GameObject Frame;


    //编辑模式切换到地图模式时调用此方法
    public void EditToMapFrameShows()
    {
        LeftFrame.SetActive(false);
        RightFrame.SetActive(false);
        Frame.SetActive(true);
        ReturnButton.SetActive(false);
    }

    //地图模式切换到编辑模式时调用此方法
    public void MapToEditFrameShows()
    {
        LeftFrame.SetActive(true);
        RightFrame.SetActive(true);
        Frame.SetActive(false);
        ReturnButton.SetActive(true);
    }
}
