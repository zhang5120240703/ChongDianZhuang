using UnityEngine;
using UnityEngine.EventSystems;

public class ChargerClick : MonoBehaviour, IPointerClickHandler
{
    // 在 Inspector 中拖拽你的 ModelManager 对象到这里
    public ModelManager modelManager;

    [Header("聚焦目标点设置")]
    [Tooltip("摄像机将移动到的位置")]
    public Transform cameraDestination;

    [Tooltip("摄像机将看向的点")]
    public Transform lookAtTarget;

    // 【新增】用于在脚本内部管理聚焦状态
    private bool isFocused = false;

    void Start()
    {
        modelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();

        // 自动查找目标点（如果在 Inspector 中未指定）
        if (cameraDestination == null)
        {
            cameraDestination = transform.Find("ChargerCameraPoint");
            if (cameraDestination == null)
            {
                Debug.LogError("在 " + gameObject.name + " 上，没有找到名为 'ChargerCameraPoint' 的子物体作为 cameraDestination！");
            }
        }

        if (lookAtTarget == null)
        {
            lookAtTarget = transform.Find("ChargerLookPoint");
            if (lookAtTarget == null)
            {
                lookAtTarget = this.transform; // 如果找不到，就看向物体自身
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        modelManager.Target = cameraDestination.rotation;
        modelManager.EnterChargerFocus(cameraDestination, lookAtTarget);
        isFocused = true;
    }
}