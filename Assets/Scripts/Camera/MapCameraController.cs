using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 增强版地图摄像机控制器 (已整合模型检视模式)
/// 功能：
/// - 地图模式: WASD移动、滚轮缩放、鼠标右键旋转视角、鼠标左键拖拽
/// - 模型检视模式: 右键平移、左键旋转模型、滚轮缩放、左键点击交互
/// </summary>
public class MapCameraController : MonoBehaviour
{
    [Header("===== 通用设置 =====")]
    public Camera cam;

    [Header("===== 地图模式设置 =====")]
    [Tooltip("基础移动速度")]
    public float moveSpeed = 20.0f;
    [Tooltip("按住Shift键时的加速倍数")]
    public float sprintMultiplier = 2.5f;
    [Tooltip("鼠标旋转速度")]
    public float rotationSpeed = 2.0f;
    [Tooltip("上下旋转角度限制 (向下为负)")]
    public Vector2 pitchLimit = new Vector2(-90f, -45f);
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

    // --- 模式切换核心变量 ---
    private bool isInModelEditMode = false;

    // --- 地图模式变量 ---
    private Vector3 currentRotation;
    private Vector3 targetRotation;
    private bool isRotating = false;
    private Vector3 dragOrigin;
    private bool isDragging = false;
    private Plane dragPlane;

    // --- 模型检视模式变量 ---
    private Vector3 lastMousePosition;
    private float currentModelDistance;

    // --- 通用缩放变量 ---
    private float targetFOV;
    private float targetOrthoSize;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            Debug.LogError("EnhancedMapCameraController 需要挂载在带有Camera组件的物体上。");
            this.enabled = false;
            return;
        }

        // 初始化地图模式变量
        currentRotation = transform.eulerAngles;
        targetRotation = currentRotation;
        dragPlane = new Plane(Vector3.up, Vector3.zero);

        // 初始化模型检视模式变量
        if (modelPivotPoint != null)
        {
            currentModelDistance = (transform.position - modelPivotPoint.position).magnitude;
        }

        // 初始化缩放值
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
        // 如果鼠标在UI上，则不处理任何3D交互
        if (EventSystem.current.IsPointerOverGameObject())
        {
            // 重置拖拽和旋转状态，防止UI点击后继续拖动
            isDragging = false;
            isRotating = false;
            return;
        }

        // 根据模式执行不同的逻辑
        if (isInModelEditMode)
        {
            HandleModelEditInput();
        }
        else
        {
            HandleMapInput();
        }

        // 平滑效果在两种模式下都应用
        ApplySmoothZoom();
        if (!isInModelEditMode) // 模型检视模式下旋转是即时的，不需要平滑
        {
            ApplySmoothRotation();
        }
    }

    #region --- 地图模式逻辑 ---
    void HandleMapInput()
    {
        HandleRotation();
        HandleDrag();
        HandleMovement();
        HandleZoom();
    }

    void HandleRotation()
    {
        if (Input.GetMouseButtonDown(1))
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
            targetRotation.x = Mathf.Clamp(targetRotation.x, pitchLimit.x, pitchLimit.y);
        }
    }

    void HandleDrag()
    {
        if (Input.GetMouseButtonDown(0))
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
        // 优先检测点击交互
        if (Input.GetMouseButtonDown(0))
        {
            CheckForModelPartClick();
        }

        // 右键平移摄像机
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

        // 左键旋转模型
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

        // 滚轮推拉摄像机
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
            // 检查是否点击到了目标模型的子物体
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
        if (scroll == 0) return;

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
    /// <summary>
    /// 进入模型检视模式
    /// </summary>
    public void EnterModelEditMode()
    {
        if (isInModelEditMode || targetModel == null || modelPivotPoint == null) return;

        isInModelEditMode = true;
        // 记录当前与模型中心的距离，用于推拉
        currentModelDistance = (transform.position - modelPivotPoint.position).magnitude;
        lastMousePosition = Input.mousePosition;
        Debug.Log("已进入模型检视模式。");
    }

    /// <summary>
    /// 退出模型检视模式，返回地图模式
    /// </summary>
    public void ExitModelEditMode()
    {
        if (!isInModelEditMode) return;

        isInModelEditMode = false;
        // 重置鼠标状态，防止卡死
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        // 可以在这里添加返回地图视角的逻辑
        Debug.Log("已退出模型检视模式，返回地图模式。");
    }
    #endregion

    // ... OnDrawGizmosSelected 方法保持不变 ...
}

// 交互接口
public interface IInteractable
{
    void OnClicked();
}