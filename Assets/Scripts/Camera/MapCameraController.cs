using UnityEngine;

/// <summary>
/// 增强版地图摄像机控制器
/// 功能：WASD移动、滚轮缩放、鼠标右键旋转视角、鼠标左键拖拽
/// </summary>
public class EnhancedMapCameraController : MonoBehaviour
{
    [Header("移动设置")]
    [Tooltip("基础移动速度")]
    public float moveSpeed = 20.0f;
    [Tooltip("按住Shift键时的加速倍数")]
    public float sprintMultiplier = 2.5f;

    [Header("缩放设置")]
    [Tooltip("鼠标滚轮缩放速度")]
    public float zoomSpeed = 50.0f;
    [Tooltip("透视相机：视野角最小值/最大值")]
    public Vector2 perspectiveFOV = new Vector2(15f, 60f);
    [Tooltip("正交相机：视野大小最小值/最大值")]
    public Vector2 orthographicSize = new Vector2(5f, 100f);

    [Header("旋转设置")]
    [Tooltip("鼠标旋转速度")]
    public float rotationSpeed = 2.0f;
    [Tooltip("上下旋转角度限制 (向下为负)")]
    public Vector2 pitchLimit = new Vector2(-90f, -45f); // <--- 已修改
    [Tooltip("旋转平滑度")]
    public float rotationSmoothing = 5.0f;

    [Header("拖拽设置")]
    [Tooltip("鼠标拖拽速度")]
    public float dragSpeed = 0.1f;

    [Header("移动边界")]
    [Tooltip("限制摄像机在X轴上的移动范围")]
    public Vector2 xLimit = new Vector2(-1000f, 1000f);
    [Tooltip("限制摄像机在Z轴上的移动范围")]
    public Vector2 zLimit = new Vector2(-1000f, 1000f);
    [Tooltip("是否启用移动边界限制")]
    public bool enableBoundary = false;

    private Camera cam;
    private float targetFOV;
    private float targetOrthoSize;

    // 旋转相关变量
    private Vector3 currentRotation;
    private Vector3 targetRotation;
    private bool isRotating = false;

    // 拖拽相关变量
    private Vector3 dragOrigin;
    private bool isDragging = false;
    private Plane dragPlane;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            Debug.LogError("EnhancedMapCameraController 需要挂载在带有Camera组件的物体上。");
            return;
        }

        // 初始化旋转角度
        currentRotation = transform.eulerAngles;
        targetRotation = currentRotation;

        // 初始化缩放值
        if (cam.orthographic)
        {
            targetOrthoSize = cam.orthographicSize;
        }
        else
        {
            targetFOV = cam.fieldOfView;
        }

        // 初始化拖拽平面（XZ平面）
        dragPlane = new Plane(Vector3.up, Vector3.zero);
    }

    void Update()
    {
        HandleRotation();
        HandleDrag();
        HandleMovement();
        HandleZoom();
        ApplySmoothZoom();
        ApplySmoothRotation();
    }

    /// <summary>
    /// 处理鼠标右键视角旋转
    /// </summary>
    void HandleRotation()
    {
        // 右键按下开始旋转
        if (Input.GetMouseButtonDown(1))
        {
            isRotating = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // 右键释放结束旋转
        if (Input.GetMouseButtonUp(1))
        {
            isRotating = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // 旋转处理
        if (isRotating)
        {
            float mouseX = Input.GetAxis("Mouse X") * rotationSpeed;
            float mouseY = Input.GetAxis("Mouse Y") * rotationSpeed;

            // 更新目标旋转角度
            targetRotation.y += mouseX;
            targetRotation.x -= mouseY; // 反转Y轴以获得自然旋转

            // 限制俯仰角度
            targetRotation.x = Mathf.Clamp(targetRotation.x, pitchLimit.x, pitchLimit.y);
        }
    }

    /// <summary>
    /// 处理鼠标左键拖拽
    /// </summary>
    void HandleDrag()
    {
        // 左键按下开始拖拽
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter = 0.0f;

            if (dragPlane.Raycast(ray, out enter))
            {
                dragOrigin = ray.GetPoint(enter);
                isDragging = true;
            }
        }

        // 左键释放结束拖拽
        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        // 拖拽处理
        if (isDragging)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float enter = 0.0f;

            if (dragPlane.Raycast(ray, out enter))
            {
                Vector3 currentPos = ray.GetPoint(enter);
                Vector3 difference = dragOrigin - currentPos;

                // 应用拖拽移动
                transform.position += difference * dragSpeed;

                // 更新拖拽起点以实现连续拖拽
                dragOrigin = currentPos;
            }
        }
    }

    /// <summary>
    /// 处理键盘WASD移动（原有功能保留）
    /// </summary>
    void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        if (horizontal == 0 && vertical == 0) return;

        // 计算移动方向（基于世界坐标）
        Vector3 moveDir = new Vector3(horizontal, 0, vertical).normalized;

        // 计算当前帧的实际移动速度
        float currentSpeed = moveSpeed;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
            currentSpeed *= sprintMultiplier;
        }
        currentSpeed *= Time.deltaTime;

        // 计算新位置
        Vector3 newPosition = transform.position + moveDir * currentSpeed;

        // 边界限制
        if (enableBoundary)
        {
            newPosition.x = Mathf.Clamp(newPosition.x, xLimit.x, xLimit.y);
            newPosition.z = Mathf.Clamp(newPosition.z, zLimit.x, zLimit.y);
        }

        transform.position = newPosition;
    }

    /// <summary>
    /// 处理鼠标滚轮缩放（原有功能保留）
    /// </summary>
    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll == 0) return;

        if (cam.orthographic)
        {
            targetOrthoSize -= scroll * zoomSpeed;
            targetOrthoSize = Mathf.Clamp(targetOrthoSize, orthographicSize.x, orthographicSize.y);
        }
        else
        {
            targetFOV -= scroll * zoomSpeed;
            targetFOV = Mathf.Clamp(targetFOV, perspectiveFOV.x, perspectiveFOV.y);
        }
    }

    /// <summary>
    /// 应用平滑缩放效果
    /// </summary>
    void ApplySmoothZoom()
    {
        float smoothTime = 0.1f;

        if (cam.orthographic)
        {
            if (Mathf.Abs(cam.orthographicSize - targetOrthoSize) > 0.01f)
            {
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetOrthoSize, smoothTime);
            }
        }
        else
        {
            if (Mathf.Abs(cam.fieldOfView - targetFOV) > 0.01f)
            {
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, smoothTime);
            }
        }
    }

    /// <summary>
    /// 应用平滑旋转效果
    /// </summary>
    void ApplySmoothRotation()
    {
        if (Vector3.Distance(currentRotation, targetRotation) > 0.01f)
        {
            currentRotation = Vector3.Lerp(currentRotation, targetRotation, rotationSmoothing * Time.deltaTime);
            transform.eulerAngles = currentRotation;
        }
    }

    /// <summary>
    /// 重置摄像机到默认角度
    /// </summary>
    public void ResetRotation()
    {
        targetRotation = new Vector3(30f, 0f, 0f); // 默认俯视角度
    }

    /// <summary>
    /// 设置摄像机看向特定位置
    /// </summary>
    public void LookAtPosition(Vector3 worldPosition)
    {
        transform.LookAt(worldPosition);
        currentRotation = transform.eulerAngles;
        targetRotation = currentRotation;
    }

    /// <summary>
    /// 在Scene视图中绘制调试信息
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!enableBoundary) return;

        // 绘制移动边界
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3((xLimit.x + xLimit.y) * 0.5f, 0, (zLimit.x + zLimit.y) * 0.5f);
        Vector3 size = new Vector3(xLimit.y - xLimit.x, 0.1f, zLimit.y - zLimit.x);
        Gizmos.DrawWireCube(center, size);

        // 绘制当前拖拽平面
        Gizmos.color = Color.blue;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(1000f, 0.1f, 1000f));
    }
}