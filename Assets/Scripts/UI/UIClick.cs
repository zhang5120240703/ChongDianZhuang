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
    public ModelManager modelManager;
    public Transform editViewPoint;
    public Transform editModelPosition;
    public SceneLoaderManager sceneLoaderManager;

    private void Start()
    {
        editModelPosition = this.transform.parent.transform.parent.Find("editModelPosition").transform;
        editViewPoint = this.transform.parent.transform.parent.Find("editViewPoint").transform;
        mapCameraController = Camera.main.GetComponent<MapCameraController>();
        modelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();
        sceneLoaderManager = GameObject.Find("SceneLoaderManager").GetComponent<SceneLoaderManager>();
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        mapCameraController.targetModel = ChargerScene.transform;

        //更新ModelManager的状态
        modelManager.miniatureModel = ChargerScene.transform;
        modelManager.editModelPosition = editModelPosition;
        modelManager.editViewPoint = editViewPoint;
        modelManager.ChargerScene = this.transform.parent.transform.parent.gameObject;

        //删除列表中的这个充电桩
        modelManager.ChargerUI = this.gameObject;
        modelManager.Chargers.Remove(this.transform.parent.transform.parent.gameObject);

        //开始放大场景模型
        modelManager.StartEditing();

        Vector3 ChargerPosition = this.transform.position;
        Quaternion ChargerRotation = this.transform.rotation;
        Debug.Log("图片被点击了");
        ChargerScene.transform.localScale = new Vector3(1f, 1f, 1f);

        //sceneLoaderManager.LoadNextSceneAsync();
    }

}
