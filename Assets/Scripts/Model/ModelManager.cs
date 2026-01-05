using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ModelManager : MonoBehaviour
{
    [Header("组件引用")]
    public GameObject Map; // 需要隐藏的原始场景父物体
    public List<GameObject> Chargers = new List<GameObject>();
    public GameObject ChargerUI;
    public Transform miniatureModel;          // 缩小的模型
    public Camera mainCamera;                // 主摄像机
    public UIManager UIManager;            // UI管理器引用
    public GameObject ChargerScene;


    [Header("位置与视角预设")]
    public Transform editViewPoint;           // 编辑视角的目标位置和旋转
    public Transform editModelPosition;       // 模型在编辑模式下的目标位置、旋转和缩放

    [Header("动画设置")]
    public float transitionDuration = 1.5f;   // 移动和缩放的总时长

    [Header("拖拽设置")]
    public float dragSpeed = 2f;

    private bool isInEditMode = false;
    private Vector3 dragOffset;
    private Plane dragPlane = new Plane(Vector3.up, Vector3.zero);

    //用于保存摄像机的原始状态
    private Vector3 originalCamPos;
    private Quaternion originalCamRot;
    private Vector3 originalModelPos;
    private Quaternion originalModelRot;
    private Vector3 originalModelScale;

    private void Start()
    {
        UIManager = GameObject.Find("UIManager").GetComponent<UIManager>();
        // 健壮性检查
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("场景中没有找到主摄像机！请确保有一个摄像机标记为 'MainCamera'。");
                this.enabled = false;
                return;
            }
        }

        GameObject ChargerManager = GameObject.Find("ChongdianzhuangManager");
        if (ChargerManager != null)
        {
            foreach (Transform child in ChargerManager.transform)
            {
                Chargers.Add(child.gameObject);
            }
        }
        else
        {
            Debug.LogError("未能找到名为 'ChongdianzhuangManager' 的游戏对象！");
        }
    }

    void Update()
    {
        if (isInEditMode)
        {
            HandleDrag();
        }
    }
    // 当图标被点击时，调用此方法开始编辑
    public void StartEditing()
    {
        if (isInEditMode) return;

        isInEditMode = true;

        // 1. 【关键】在开始动画前，保存摄像机和模型的原始状态
        originalCamPos = mainCamera.transform.position;
        originalCamRot = mainCamera.transform.rotation;
        originalModelPos = miniatureModel.position;
        originalModelRot = miniatureModel.rotation;
        originalModelScale = miniatureModel.localScale;

        // 2. 隐藏原始场景和图标
        Map.SetActive(false);
        if (ChargerUI != null) ChargerUI.SetActive(false);
        foreach (GameObject charger in Chargers)
        {
            if (charger != null) charger.SetActive(false);
        }

        // 3. 平滑地移动模型和摄像机到编辑位置
        StartCoroutine(AnimateToEditMode());
        
        UIManager.MapToEditFrameShows();
    }

    //协程：平滑地将模型和摄像机移动到编辑位置
    private IEnumerator AnimateToEditMode()
    {
        if (editViewPoint == null || editModelPosition == null)
        {
            Debug.LogError("editViewPoint 或 editModelPosition 未在 Inspector 中赋值！");
            yield break;
        }

        float elapsedTime = 0f;
        Vector3 startModelPos = miniatureModel.position;
        Quaternion startModelRot = miniatureModel.rotation;
        Vector3 startModelScale = miniatureModel.localScale;
        Vector3 startCamPos = mainCamera.transform.position;
        Quaternion startCamRot = mainCamera.transform.rotation;

        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsedTime / transitionDuration);

            miniatureModel.position = Vector3.Lerp(startModelPos, editModelPosition.position, t);
            miniatureModel.rotation = Quaternion.Lerp(startModelRot, editModelPosition.rotation, t);
            miniatureModel.localScale = Vector3.Lerp(startModelScale, editModelPosition.localScale, t);

            mainCamera.transform.position = Vector3.Lerp(startCamPos, editViewPoint.position, t);
            mainCamera.transform.rotation = Quaternion.Lerp(startCamRot, editViewPoint.rotation, t);

            yield return null;
        }

        // 确保最终状态完全正确
        miniatureModel.position = editModelPosition.position;
        miniatureModel.rotation = editModelPosition.rotation;
        miniatureModel.localScale = editModelPosition.localScale;
        mainCamera.transform.position = editViewPoint.position;
        mainCamera.transform.rotation = editViewPoint.rotation;
    }

    // 处理模型的拖拽逻辑
    private void HandleDrag()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (dragPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                dragOffset = miniatureModel.position - hitPoint;
            }
        }
        else if (Input.GetMouseButton(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (dragPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                miniatureModel.position = hitPoint + dragOffset;
            }
        }

    }

    // 返回按钮的方法
    public void ExitEditing()
    {
        if (!isInEditMode) return;

        isInEditMode = false;

        // 1. 恢复显示原始场景和图标
        Map.SetActive(true);
        if (ChargerUI != null) ChargerUI.SetActive(true);
        Chargers.Add(ChargerScene);
        foreach (GameObject charger in Chargers)
        {
            if (charger != null) charger.SetActive(true);
        }
        ChargerScene = null;
        // 2. 平滑地将模型和摄像机恢复到原始位置
        StartCoroutine(AnimateToOriginalMode());

        UIManager.EditToMapFrameShows();
    }

    ///协程：平滑地将模型和摄像机恢复到原始位置
    private IEnumerator AnimateToOriginalMode()
    {
        float elapsedTime = 0f;
        Vector3 startModelPos = miniatureModel.position;
        Quaternion startModelRot = miniatureModel.rotation;
        Vector3 startModelScale = miniatureModel.localScale;
        Vector3 startCamPos = mainCamera.transform.position;
        Quaternion startCamRot = mainCamera.transform.rotation;

        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsedTime / transitionDuration);

            // 使用之前保存的原始状态作为目标
            miniatureModel.position = Vector3.Lerp(startModelPos, originalModelPos, t);
            miniatureModel.rotation = Quaternion.Lerp(startModelRot, originalModelRot, t);
            miniatureModel.localScale = Vector3.Lerp(startModelScale, originalModelScale, t);

            mainCamera.transform.position = Vector3.Lerp(startCamPos, originalCamPos, t);
            mainCamera.transform.rotation = Quaternion.Lerp(startCamRot, originalCamRot, t);

            yield return null;
        }

        // 确保最终状态完全正确
        miniatureModel.position = originalModelPos;
        miniatureModel.rotation = originalModelRot;
        miniatureModel.localScale = originalModelScale;
        mainCamera.transform.position = originalCamPos;
        mainCamera.transform.rotation = originalCamRot;
    }

    
}
