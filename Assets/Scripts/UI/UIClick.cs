using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIClick : MonoBehaviour, IPointerClickHandler//处理点击事件的接口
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
        // 修复冗余写法：transform.parent.transform.parent → transform.parent.parent
        editModelPosition = this.transform.parent.parent.Find("editModelPosition").transform;
        editViewPoint = this.transform.parent.parent.Find("editViewPoint").transform;
        mapCameraController = Camera.main.GetComponent<MapCameraController>();
        modelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();
        sceneLoaderManager = GameObject.Find("SceneLoaderManager").GetComponent<SceneLoaderManager>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("===== 点击充电桩图标，开始执行逻辑 =====");
        mapCameraController.targetModel = ChargerScene.transform;

        // ========== 你的核心逻辑：手动赋值脚本给UIManager，完全保留 ==========
        ChargingFieldData targetFieldData = this.transform.parent.parent.GetComponent<ChargingFieldData>();
        if (targetFieldData != null)
        {
            modelManager.UIManager.chargingFieldData = targetFieldData;
            Debug.Log("成功将充电站脚本赋值给UIManager");
        }
        else
        {
            Debug.LogError("未找到ChargingFieldData脚本，请检查是否挂载在充电站父物体上");
        }

        //更新ModelManager的状态
        modelManager.miniatureModel = ChargerScene.transform;
        modelManager.editModelPosition = editModelPosition;
        modelManager.editViewPoint = editViewPoint;
        modelManager.ChargerScene = this.transform.parent.parent.gameObject;

        //删除列表中的这个充电桩
        modelManager.ChargerUI = this.gameObject;
        modelManager.Chargers.Remove(this.transform.parent.parent.gameObject);

        //开始放大场景模型 → 内部调用UIManager.MapToEditFrameShows() → 手动赋值UI
        modelManager.StartEditing();

        Vector3 ChargerPosition = this.transform.position;
        Quaternion ChargerRotation = this.transform.rotation;
        Debug.Log("图片被点击了");
        ChargerScene.transform.localScale = new Vector3(1f, 1f, 1f);
    }
}