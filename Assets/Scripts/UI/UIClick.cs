using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIClick : MonoBehaviour,IPointerClickHandler//处理点击事件的接口
{
    public MapCameraController mapCameraController;
    public GameObject ChargerScene;
    public GameObject ChargerParent;
    private void Start()
    {
        ChargerParent = GameObject.Find("ChargerParent");
        mapCameraController = Camera.main.GetComponent<MapCameraController>();
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        mapCameraController.targetModel = ChargerScene.transform;
        Vector3 ChargerPosition = this.transform.position;
        Quaternion ChargerRotation = this.transform.rotation;
        Debug.Log("图片被点击了");
        ChargerScene.transform.localScale = new Vector3(1f, 1f, 1f);
    }


}
