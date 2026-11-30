using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 增强版地图摄像机控制器 (已整合模型检视模式和动态抬头限制)
/// </summary>
public class MapCameraController : MonoBehaviour
{
    [Header("===== 通用设置 =====")]
    public Camera cam;
    public ModelManager modelManager;

    [Header("===== 地图模式设置 =====")]
    [Tooltip("基础移动速度")]
    public float moveSpeed = 20.0f;
    [Tooltip("按住Shift键时的加速倍数")]
    public float sprintMultiplier = 2.5f;
    [Tooltip("鼠标旋转速度")]
    public float rotationSpeed = 2.0f;
    [Tooltip("上下旋转角度限制 (x:下限, y:上限)")]
    public Vector2 pitchLimit = new Vector2(-90f, 44f); // 地图模式下的原始限制
    [Tooltip("旋转平滑度")]
    public float rotationSmoothing = 5.0f;
    [Tooltip("鼠标拖拽速度")]
    public float dragSpeed = 0.1f;
    [Tooltip("限制摄像机在X轴上的移动范围")]
    public Vector2 xLimit = new Vector2(-1000f, 1000f);
    [Tooltip("限制摄像机在Z轴上的移动范围")]
    public Vector2 zLimit = new Vector2(-1000f, 1000f);
    [Tooltip("是否启用移动边界限制")]
    public bool enableBoundary = false;

    [Header("===== 模型检视模式设置 =====")]
    [Tooltip("要操作的目标模型")]
    public Transform targetModel;
    [Tooltip("模型旋转/摄像机平移的中心点")]
    public Transform modelPivotPoint;
    [Tooltip("模型检视模式下的抬头限制 (上限)")]
    public float modelViewPitchLimit = 0f; // 模型模式下的新限制
    [Tooltip("模型旋转速度")]
    public float modelRotationSpeed = 3.0f;
    [Tooltip("摄像机平移速度")]
    public float modelPanSpeed = 0.5f;
    [Tooltip("摄像机推拉速度")]
    public float modelZoomSpeed = 50.0f;
    [Tooltip("与模型中心的最小距离")]
    public float minModelDistance = 5.0f;
    [Tooltip("与模型中心的最大距离")]
    public float maxModelDistance = 50.0f;

    [Header("===== 缩放设置 (两种模式通用) =====")]
    [Tooltip("鼠标滚轮缩放速度")]
    public float zoomSpeed = 50.0f;
    [Tooltip("透视相机：视野角最小值/最大值")]
    public Vector2 perspectiveFOV = new Vector2(15f, 60f);
    [Tooltip("正交相机：视野大小最小值/最大值")]
    public Vector2 orthographicSize = new Vector2(5f, 100f);

    // --- 私有变量 ---
    private bool isInModelEditMode = false;
    private Vector3 currentRotation;
    private Vector3 targetRotation;
    private bool isRotating = false;
    private Vector3 dragOrigin;
    private bool isDragging = false;
    private Plane dragPlane;
    private Vector3 lastMousePosition;
    private float currentModelDistance;
    private OptimizedUIRuntime dashboard;
    private float targetFOV;
    private float targetOrthoSize;
    private Vector2 originalPitchLimit; // 用于保存地图模式的原始抬头限制

    public bool isWatching = false;

    void Start()
    {
        modelManager = GameObject.Find("ModelManager").GetComponent<ModelManager>();
        dashboard = FindObjectOfType<OptimizedUIRuntime>();
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            Debug.LogError("MapCameraController 需要挂载在带有Camera组件的物体上。");
            this.enabled = false;
            return;
        }

        // 保存地图模式的原始抬头限制
        originalPitchLimit = pitchLimit;

        currentRotation = transform.eulerAngles;
        targetRotation = currentRotation;
        dragPlane = new Plane(Vector3.up, Vector3.zero);

        if (modelPivotPoint != null)
        {
            currentModelDistance = (transform.position - modelPivotPoint.position).magnitude;
        }

        if (cam.orthographic)
        {
            targetOrthoSize = cam.orthographicSize;
        }
        else
        {
            targetFOV = cam.fieldOfView;
        }
    }

    void Update()
    {
        //如果处于充电桩特写模式，则不响应其他输入
        if (modelManager.isInChargerFocus || modelManager.IsTransitioning ||
            (dashboard != null && dashboard.isActiveAndEnabled && modelManager.IsInEditMode))
        {
            return;
        }

        if (isInModelEditMode)
        {
            HandleModelEditInput();
        }
        else
        {
            HandleMapInput();
        }
        ApplySmoothZoom();
        if (!isInModelEditMode)
        {
            ApplySmoothRotation();
        }
    }

    #region --- 地图模式逻辑 ---
    internal void StopMapMotion()
    {
        if (isRotating)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        isRotating = isDragging = false;
        currentRotation = targetRotation = transform.eulerAngles;
        if (cam.orthographic)
            targetOrthoSize = cam.orthographicSize;
        else
            targetFOV = cam.fieldOfView;
    }

    void HandleMapInput()
    {
        HandleRotation();
        HandleDrag();
        HandleMovement();
        HandleZoom();
    }

    void HandleRotation()
    {
        if (Input.GetMouseButtonDown(1) && dashboard?.IsPointerOverDashboard() != true)
        {
            isRotating = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (Input.GetMouseButtonUp(1))
        {
            isRotating = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (isRotating)
        {
            float mouseX = Input.GetAxis("Mouse X") * rotationSpeed;
            float mouseY = Input.GetAxis("Mouse Y") * rotationSpeed;
            targetRotation.y += mouseX;
            targetRotation.x -= mouseY;
            // 使用当前的 pitchLimit 进行限制
            targetRotation.x = Mathf.Clamp(targetRotation.x, pitchLimit.x, pitchLimit.y);
        }
    }

    void HandleDrag()
    {
        if (Input.GetMouseButtonDown(0) && dashboard?.IsPointerOverDashboard() != true)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (dragPlane.Raycast(ray, out float enter))
            {
                dragOrigin = ray.GetPoint(enter);
                isDragging = true;
            }
        }
        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        if (isDragging)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (dragPlane.Raycast(ray, out float enter))
            {
                Vector3 currentPos = ray.GetPoint(enter);
                Vector3 difference = dragOrigin - currentPos;
                transform.position += difference * dragSpeed;
                dragOrigin = currentPos;
            }
        }
    }

    void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        if (horizontal == 0 && vertical == 0) return;

        Vector3 moveDir = new Vector3(horizontal, 0, vertical).normalized;
        float currentSpeed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? sprintMultiplier : 1f) * Time.deltaTime;
        Vector3 newPosition = transform.position + moveDir * currentSpeed;

        if (enableBoundary)
        {
            newPosition.x = Mathf.Clamp(newPosition.x, xLimit.x, xLimit.y);
            newPosition.z = Mathf.Clamp(newPosition.z, zLimit.x, zLimit.y);
        }
        transform.position = newPosition;
    }
    #endregion

    #region --- 模型检视模式逻辑 ---
    void HandleModelEditInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            CheckForModelPartClick();
        }

        if (Input.GetMouseButtonDown(1))
        {
            lastMousePosition = Input.mousePosition;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (Input.GetMouseButtonUp(1))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButton(1))
        {
            Vector3 delta = Input.mousePosition - lastMousePosition;
            lastMousePosition = Input.mousePosition;
            transform.Translate(-delta.x * modelPanSpeed * Time.deltaTime, -delta.y * modelPanSpeed * Time.deltaTime, 0, Space.Self);
        }

        if (Input.GetMouseButton(0))
        {
            Vector3 delta = Input.mousePosition - lastMousePosition;
            lastMousePosition = Input.mousePosition;
            if (targetModel != null && modelPivotPoint != null)
            {
                targetModel.RotateAround(modelPivotPoint.position, Vector3.up, delta.x * modelRotationSpeed);
                targetModel.RotateAround(modelPivotPoint.position, transform.right, -delta.y * modelRotationSpeed);
            }
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0 && modelPivotPoint != null)
        {
            currentModelDistance = Mathf.Clamp(currentModelDistance - scroll * modelZoomSpeed, minModelDistance, maxModelDistance);
            Vector3 direction = (transform.position - modelPivotPoint.position).normalized;
            transform.position = modelPivotPoint.position + direction * currentModelDistance;
        }
    }

    void CheckForModelPartClick()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (hit.transform.IsChildOf(targetModel))
            {
                IInteractable interactable = hit.transform.GetComponent<IInteractable>();
                if (interactable != null)
                {
                    interactable.OnClicked();
                }
            }
        }
    }
    #endregion

    #region --- 通用逻辑 ---
    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll == 0 || dashboard?.IsPointerOverDashboard() == true) return;

        if (cam.orthographic)
        {
            targetOrthoSize = Mathf.Clamp(targetOrthoSize - scroll * zoomSpeed, orthographicSize.x, orthographicSize.y);
        }
        else
        {
            targetFOV = Mathf.Clamp(targetFOV - scroll * zoomSpeed, perspectiveFOV.x, perspectiveFOV.y);
        }
    }

    void ApplySmoothZoom()
    {
        float smoothTime = 0.1f;
        if (cam.orthographic)
        {
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetOrthoSize, smoothTime);
        }
        else
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, smoothTime);
        }
    }

    void ApplySmoothRotation()
    {
        if (Vector3.Distance(currentRotation, targetRotation) > 0.01f)
        {
            currentRotation = Vector3.Lerp(currentRotation, targetRotation, rotationSmoothing * Time.deltaTime);
            transform.eulerAngles = currentRotation;
        }
    }
    #endregion

    #region --- 模式切换公共方法 ---
    public void EnterModelEditMode()
    {
        if (isInModelEditMode || targetModel == null || modelPivotPoint == null) return;

        isInModelEditMode = true;
        currentModelDistance = (transform.position - modelPivotPoint.position).magnitude;
        lastMousePosition = Input.mousePosition;

        // 进入模型模式时，修改抬头限制
        pitchLimit = new Vector2(pitchLimit.x, modelViewPitchLimit);

        Debug.Log("已进入模型检视模式。抬头限制已修改。");
    }

    public void ExitModelEditMode()
    {
        if (!isInModelEditMode) return;

        isInModelEditMode = false;
        isDragging = false;
        isRotating = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 退出模型模式时，恢复原始的抬头限制
        pitchLimit = originalPitchLimit;

        Debug.Log("已退出模型检视模式，返回地图模式。抬头限制已恢复。");
    }
    #endregion
}

public interface IInteractable
{
    void OnClicked();
}