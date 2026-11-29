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
    public Camera chargerFocusCamera; // 副摄像机

    [Header("位置与视角预设")]
    public Transform editViewPoint;           // 编辑视角的目标位置和旋转
    public Transform editModelPosition;       // 模型在编辑模式下的目标位置、旋转和缩放

    [Header("充电桩特写设置")]
    public float chargerFocusDuration = 1.0f; // 特写镜头的过渡时间
    public AnimationCurve focusMovementCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public Quaternion Target;

    // 用于存储特写镜头的状态
    public bool isInChargerFocus = false;
    private Vector3 originalCamPosForFocus;
    private Quaternion originalCamRotForFocus;

    [Header("动画设置")]
    public float transitionDuration = 1.5f;   // 移动和缩放的总时长

    [Header("拖拽设置")]
    public float dragSpeed = 2f;

    private bool isInEditMode = false;
    private bool movingCamera;
    private bool movingModel;
    private bool draggingModel;

    public bool IsInEditMode => isInEditMode;
    public bool IsTransitioning => movingCamera || movingModel;
    public bool CanFocusCharger => isInEditMode && !isInChargerFocus && !IsTransitioning;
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
        if (CanFocusCharger)
        {
            HandleDrag();
        }
    }
    // 当图标被点击时，调用此方法开始编辑
    public void StartEditing()
    {
        if (isInEditMode || IsTransitioning) return;

        isInEditMode = true;

        //保存摄像机和模型的原始状态
        originalCamPos = mainCamera.transform.position;
        originalCamRot = mainCamera.transform.rotation;
        originalModelPos = miniatureModel.position;
        originalModelRot = miniatureModel.rotation;
        originalModelScale = miniatureModel.localScale;

        //隐藏原始场景和图标
        Map.SetActive(false);
        if (ChargerUI != null) ChargerUI.SetActive(false);
        foreach (GameObject charger in Chargers)
        {
            if (charger != null) charger.SetActive(false);
        }

        //调用新的通用协程来移动摄像机
        StartCoroutine(MoveCamera(
            mainCamera.transform.position,
            mainCamera.transform.rotation,
            editViewPoint.position,
            editViewPoint.rotation,
            transitionDuration, // 使用为编辑模式定义的时间
            AnimationCurve.EaseInOut(0, 0, 1, 1) //定义一个专门的缓动曲线
        ));

        //调用新的通用协程来移动和缩放模型
        StartCoroutine(MoveAndScaleModel(
            miniatureModel.position,
            miniatureModel.rotation,
            miniatureModel.localScale,
            editModelPosition.position,
            editModelPosition.rotation,
            editModelPosition.localScale,
            transitionDuration
        ));

        // ========== 仅增加这行空值判断，其余不变 ==========
        if (UIManager != null)
            UIManager.MapToEditFrameShows();
    }

    // 处理模型的拖拽逻辑
    private void HandleDrag()
    {
        if (!Input.GetMouseButton(0)) draggingModel = false;
        if (Input.GetMouseButtonDown(0))
        {
            draggingModel = false;
            if (UIManager.Dashboard?.IsPointerOverDashboard() == true) return;

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (dragPlane.Raycast(ray, out float enter))
            {
                draggingModel = true;
                dragOffset = miniatureModel.position - ray.GetPoint(enter);
            }
        }
        else if (draggingModel)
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
        if (!isInEditMode || IsTransitioning) return;

        draggingModel = false;

        isInEditMode = false;

        //恢复显示原始场景和图标
        Map.SetActive(true);
        if (ChargerUI != null) ChargerUI.SetActive(true);
        Chargers.Add(ChargerScene);
        foreach (GameObject charger in Chargers)
        {
            if (charger != null) charger.SetActive(true);
        }
        ChargerScene = null;

        //调用新的通用协程来移动摄像机
        StartCoroutine(MoveCamera(
            mainCamera.transform.position,
            mainCamera.transform.rotation,
            originalCamPos,
            originalCamRot,
            transitionDuration, // 使用为编辑模式定义的时间
            AnimationCurve.EaseInOut(0, 0, 1, 1)
        ));

        //调用新的通用协程来移动和缩放模型
        StartCoroutine(MoveAndScaleModel(
            miniatureModel.position,
            miniatureModel.rotation,
            miniatureModel.localScale,
            originalModelPos,
            originalModelRot,
            originalModelScale,
            transitionDuration
        ));

        UIManager.EditToMapFrameShows();
    }

    //进入充电桩特写状态
    public void EnterChargerFocus(Transform cameraDestination, Transform lookAtTarget)
    {
        if (!CanFocusCharger) return;

        draggingModel = false;

        isInChargerFocus = true;

        //保存摄像机的原始状态，以便返回
        originalCamPosForFocus = mainCamera.transform.position;
        originalCamRotForFocus = mainCamera.transform.rotation;

        //开始平滑移动协程
        StartCoroutine(MoveCamera(
            mainCamera.transform.position,
            mainCamera.transform.rotation,
            cameraDestination.position,
            Target,
            chargerFocusDuration,
            focusMovementCurve
        ));

        UIManager.EditToChargerFrameShows();
    }

    public void ExitChargerFocus()
    {
        if (!isInChargerFocus || IsTransitioning) return;

        isInChargerFocus = false;

        // 开始平滑移动协程，返回原始位置
        StartCoroutine(MoveCamera(
            mainCamera.transform.position,
            mainCamera.transform.rotation,
            originalCamPosForFocus,
            originalCamRotForFocus,
            chargerFocusDuration,
            focusMovementCurve
        ));

        UIManager.ChargerToEditFrameShows();
    }

    //一个通用的摄像机移动协程
    private IEnumerator MoveCamera(
        Vector3 startPos,
        Quaternion startRot,
        Vector3 endPos,
        Quaternion endRot,
        float duration,
        AnimationCurve curve
    )
    {
        movingCamera = true;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = curve.Evaluate(elapsedTime / duration);

            mainCamera.transform.position = Vector3.Lerp(startPos, endPos, t);
            mainCamera.transform.rotation = Quaternion.Lerp(startRot, endRot, t);

            yield return null;
        }

        // 确保摄像机精确到达目标位置
        mainCamera.transform.position = endPos;
        mainCamera.transform.rotation = endRot;
        movingCamera = false;
    }

    // 一个通用的模型移动和缩放协程
    private IEnumerator MoveAndScaleModel(
        Vector3 startPos,
        Quaternion startRot,
        Vector3 startScale,
        Vector3 endPos,
        Quaternion endRot,
        Vector3 endScale,
        float duration
    )
    {
        movingModel = true;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

            miniatureModel.position = Vector3.Lerp(startPos, endPos, t);
            miniatureModel.rotation = Quaternion.Lerp(startRot, endRot, t);
            miniatureModel.localScale = Vector3.Lerp(startScale, endScale, t);

            yield return null;
        }

        // 确保模型精确到达目标状态
        miniatureModel.position = endPos;
        miniatureModel.rotation = endRot;
        miniatureModel.localScale = endScale;
        movingModel = false;
    }
}