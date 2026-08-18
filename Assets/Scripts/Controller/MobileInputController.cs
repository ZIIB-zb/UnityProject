using UnityEngine;
using System.Collections.Generic;
using GasNCar.Interactions;

namespace GasNCar.Controller
{
    /// <summary>
    /// 移动端输入控制器
    /// </summary>
    public class MobileInputController : MonoBehaviour
    {
        #region 配置字段
        [Header("相机配置")]
        [Tooltip("主相机")]
        [SerializeField] private Camera mainCamera;

        [Tooltip("左侧区域 - 角色旋转速度（较高，适合大范围转身）")]
        [SerializeField] private float rotationSpeed = 2f;

        [Tooltip("右侧区域 - 准星移动速度（较低，适合精准瞄准）")]
        [SerializeField] private float aimSpeed = 0.5f;

        [Tooltip("屏幕分割比例（左侧占比，0.5表示左右各半）")]
        [SerializeField][Range(0.3f, 0.7f)] private float screenSplitRatio = 0.5f;

        [Tooltip("垂直旋转限制（-90到90）")]
        [SerializeField] private Vector2 verticalLimit = new Vector2(-60f, 60f);

        [Tooltip("是否启用屏幕分区控制")]
        [SerializeField] private bool enableScreenSplit = true;

        [Header("手模型配置")]
        [Tooltip("手模型（作为相机的子对象）")]
        [SerializeField] private Transform handTransform;

        [Tooltip("手的空闲状态动画名称")]
        [SerializeField] private string idleAnimationName = "Idle";

        [Tooltip("手的握住状态动画名称")]
        [SerializeField] private string holdAnimationName = "Hold";

        [Header("拾取配置")]
        [Tooltip("拾取检测距离")]
        [SerializeField] private float pickupDistance = 3f;

        [Tooltip("拾取层")]
        [SerializeField] private LayerMask pickupLayer;

        [Tooltip("手持物体位置偏移（相对于手）")]
        [SerializeField] private Vector3 holdOffset = new Vector3(0.1f, -0.1f, 0.2f);

        [Tooltip("手持物体旋转偏移")]
        [SerializeField] private Vector3 holdRotation = new Vector3(0f, 0f, 0f);

        [Header("UI配置")]
        [Tooltip("拿起按钮")]
        [SerializeField] private UnityEngine.UI.Button pickupButton;

        [Tooltip("放下按钮")]
        [SerializeField] private UnityEngine.UI.Button dropButton;

        [Tooltip("使用按钮")]
        [SerializeField] private UnityEngine.UI.Button useButton;

        [Tooltip("准星图像")]
        [SerializeField] private UnityEngine.UI.Image crosshair;

        [Tooltip("准星颜色（正常/可拾取）")]
        [SerializeField] private Color normalCrosshairColor = Color.white;
        [SerializeField] private Color pickupCrosshairColor = Color.green;

        [Header("忙碌状态配置")]
        [Tooltip("忙碌时的准星颜色")]
        [SerializeField] private Color busyCrosshairColor = Color.yellow;

        [Tooltip("忙碌提示文本")]
        [SerializeField] private UnityEngine.UI.Text busyText;
        #endregion

        #region 私有变量
        // 单例实例
        private static MobileInputController instance;

        // 视角旋转
        private float currentXRotation = 0f;
        private float currentYRotation = 0f;

        // 触摸状态
        private bool isTouchingLeft = false;
        private Vector2 lastTouchPos;
        private Vector2 touchDelta;

        // 拾取状态
        private GameObject currentTarget;
        private GameObject heldObject;
        private Rigidbody heldObjectRigidbody;
        private Collider heldObjectCollider;

        // 按钮状态
        private bool canPickup = false;
        private bool isHolding = false;

        // 手模型相关
        private Animator handAnimator;

        // 忙碌状态
        private bool isBusy = false;
        private string currentActionText = "";
        #endregion

        #region 属性
        public static MobileInputController Instance => instance;
        public bool IsHolding => isHolding;
        public GameObject HeldObject => heldObject;
        public bool IsBusy => isBusy;
        #endregion

        #region Unity生命周期
        private void Awake()
        {
            // 设置单例实例
            if (instance == null)
            {
                instance = this;
                //DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // 获取相机
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            // 获取手模型和动画器
            if (handTransform == null)
            {
                // 尝试从相机子对象中查找名为"Hand"的对象
                Transform handChild = mainCamera?.transform.Find("Hand");
                if (handChild != null)
                {
                    handTransform = handChild;
                    Debug.Log("自动找到手模型: " + handTransform.name);
                }
            }

            // 获取手模型的动画器
            if (handTransform != null)
            {
                handAnimator = handTransform.GetComponent<Animator>();
                if (handAnimator == null)
                {
                    handAnimator = handTransform.GetComponentInChildren<Animator>();
                }
            }

            // 初始化按钮状态
            UpdateButtonStates();

            // 注册按钮事件
            pickupButton.onClick.AddListener(OnPickupButtonClicked);
            dropButton.onClick.AddListener(OnDropButtonClicked);
            useButton.onClick.AddListener(OnUseButtonClicked);
        }

        private void Update()
        {
            // 处理触摸输入
            HandleTouchInput();

            // PC调试：鼠标模拟触摸
#if UNITY_EDITOR || UNITY_STANDALONE
            HandleMouseInput();
#endif

            // 检测可拾取物体
            DetectPickupTarget();

            // 更新准星颜色
            UpdateCrosshairColor();

            // 更新按钮状态
            UpdateButtonStates();
        }

        private void LateUpdate()
        {
            // 更新手持物体位置
            UpdateHeldObjectPosition();
        }

        private void OnDestroy()
        {
            // 取消注册按钮事件
            pickupButton.onClick.RemoveListener(OnPickupButtonClicked);
            dropButton.onClick.RemoveListener(OnDropButtonClicked);
            useButton.onClick.RemoveListener(OnUseButtonClicked);
        }
        #endregion

        #region 触摸输入处理
        private void HandleTouchInput()
        {
            // 忙碌状态下禁止操作
            if (isBusy)
            {
                isTouchingLeft = false;
                return;
            }

            if (Input.touchCount == 0)
            {
                isTouchingLeft = false;
                return;
            }

            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    lastTouchPos = touch.position;
                    // 判断触摸起始位置在屏幕左侧还是右侧
                    isTouchingLeft = IsTouchOnLeftSide(touch.position);
                    break;

                case TouchPhase.Moved:
                    touchDelta = touch.position - lastTouchPos;

                    // 根据触摸区域使用不同的旋转速度
                    RotateCamera(touchDelta, isTouchingLeft);

                    lastTouchPos = touch.position;
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    break;
            }
        }

        /// <summary>
        /// 判断触摸位置是否在屏幕左侧
        /// </summary>
        private bool IsTouchOnLeftSide(Vector2 touchPos)
        {
            if (!enableScreenSplit)
                return false;

            float screenWidth = Screen.width;
            float splitX = screenWidth * screenSplitRatio;
            return touchPos.x < splitX;
        }

        /// <summary>
        /// 旋转相机
        /// </summary>
        /// <param name="delta">触摸移动增量</param>
        /// <param name="isLeftSide">是否在屏幕左侧触摸</param>
        private void RotateCamera(Vector2 delta, bool isLeftSide)
        {
            // 忙碌状态下禁止旋转
            if (isBusy)
                return;

            // 根据触摸区域选择不同的旋转速度
            float currentSpeed = enableScreenSplit && isLeftSide ? rotationSpeed : aimSpeed;

            // 水平旋转（Y轴）
            currentYRotation += delta.x * currentSpeed * Time.deltaTime * 60f;

            // 垂直旋转（X轴）
            currentXRotation -= delta.y * currentSpeed * Time.deltaTime * 60f;
            currentXRotation = Mathf.Clamp(currentXRotation, verticalLimit.x, verticalLimit.y);

            // 检查相机是否有效
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null)
                    return;
            }

            // 应用旋转
            mainCamera.transform.localRotation = Quaternion.Euler(currentXRotation, currentYRotation, 0f);
        }

        /// <summary>
        /// PC调试：鼠标模拟触摸输入
        /// </summary>
        private void HandleMouseInput()
        {
            // 忙碌状态下禁止操作
            if (isBusy)
                return;

            if (Input.GetMouseButtonDown(0))
            {
                lastTouchPos = Input.mousePosition;
                // 判断鼠标按下位置在屏幕左侧还是右侧
                isTouchingLeft = IsTouchOnLeftSide(Input.mousePosition);
            }

            if (Input.GetMouseButton(0))
            {
                touchDelta = (Vector2)Input.mousePosition - lastTouchPos;

                // 根据触摸区域使用不同的旋转速度
                RotateCamera(touchDelta, isTouchingLeft);

                lastTouchPos = Input.mousePosition;
            }

            if (Input.GetMouseButtonUp(0))
            {
            }
        }
        #endregion

        #region 拾取检测
        private void DetectPickupTarget()
        {
            // 检查相机是否有效（场景切换时相机会被销毁）
            if (mainCamera == null)
            {
                // 尝试重新获取相机
                mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    // 相机仍然为空，重置状态并返回
                    currentTarget = null;
                    canPickup = false;
                    return;
                }
            }

            // 射线检测
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, pickupDistance, pickupLayer))
            {
                // 检测到可拾取物体
                // Debug.Log($"检测到物体: {hit.collider.gameObject.name}");

                IPickupable pickupable = hit.collider.GetComponent<IPickupable>();
                // Debug.Log($"IPickupable组件: {pickupable}");

                if (pickupable != null)
                {
                    // Debug.Log($"CanBePickedUp: {pickupable.CanBePickedUp()}");

                    if (pickupable.CanBePickedUp())
                    {
                        currentTarget = hit.collider.gameObject;
                        canPickup = !isHolding;
                        // Debug.Log($"设置currentTarget: {currentTarget.name}, canPickup: {canPickup}");
                        return;
                    }
                }
            }

            // 未检测到可拾取物体
            currentTarget = null;
            canPickup = false;
        }

        private void UpdateCrosshairColor()
        {
            if (crosshair != null)
            {
                if (isBusy)
                {
                    crosshair.color = busyCrosshairColor;
                }
                else
                {
                    crosshair.color = canPickup ? pickupCrosshairColor : normalCrosshairColor;
                }
            }

            // 更新忙碌提示文本
            if (busyText != null)
            {
                busyText.gameObject.SetActive(isBusy);
                busyText.text = currentActionText;
            }
        }
        #endregion

        #region 按钮交互
        private void UpdateButtonStates()
        {
            // 忙碌状态下禁用所有按钮
            if (isBusy)
            {
                pickupButton.interactable = false;
                dropButton.interactable = false;
                useButton.interactable = false;
                return;
            }

            pickupButton.interactable = canPickup && !isHolding;

            // 只有当持有工具且准心对准存放点时才能放下
            dropButton.interactable = isHolding && CanDropAtSpawnPoint();

            // 只有当持有工具且准心对准可交互目标时才能使用
            useButton.interactable = isHolding && CanUseToolOnTarget();
        }

        private void OnPickupButtonClicked()
        {
            if (canPickup && !isHolding && currentTarget != null && !isBusy)
            {
                PickupObject(currentTarget);
            }
        }

        private void OnDropButtonClicked()
        {
            if (isHolding && heldObject != null && !isBusy)
            {
                DropObject();
            }
        }

        /// <summary>
        /// 检查是否可以在当前目标上使用工具
        /// </summary>
        private bool CanUseToolOnTarget()
        {
            if (!isHolding || heldObject == null)
                return false;

            // 获取主相机
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return false;

            // 从相机准心发出射线
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            // 获取工具类型
            ToolSpawnHandler spawnHandler = heldObject.GetComponent<ToolSpawnHandler>();
            if (spawnHandler == null)
            {
                // 如果没有 ToolSpawnHandler，尝试根据名称识别
                return CanUseToolByName(heldObject.name, ray);
            }

            ToolType toolType = spawnHandler.ToolType;
            float detectionDistance = GetToolDetectionDistance(toolType);

            // 使用 RaycastAll 获取所有命中对象（解决被遮挡问题）
            RaycastHit[] allHits = Physics.RaycastAll(ray, detectionDistance);

            // 按距离排序（最近的在前）
            System.Array.Sort(allHits, (a, b) => a.distance.CompareTo(b.distance));

            // 根据工具类型检查所有命中对象
            switch (toolType)
            {
                case ToolType.GasPump:
                    // 优先检查 FuelInlet（可能被 WashableArea 遮挡）
                    foreach (var hit in allHits)
                    {
                        if (hit.collider.GetComponent<FuelInlet>() != null ||
                            hit.collider.GetComponentInChildren<FuelInlet>() != null ||
                            hit.collider.GetComponentInParent<FuelInlet>() != null)
                        {
                            return true;
                        }
                    }
                    break;

                case ToolType.Sponge:
                    // 检查 WashableArea
                    foreach (var hit in allHits)
                    {
                        if (hit.collider.GetComponent<WashableArea>() != null ||
                            hit.collider.GetComponentInChildren<WashableArea>() != null ||
                            hit.collider.GetComponentInParent<WashableArea>() != null)
                        {
                            return true;
                        }
                    }
                    break;

                case ToolType.Wrench:
                    // 检查 RepairableArea（可能被 WashableArea 遮挡）
                    foreach (var hit in allHits)
                    {
                        RepairableArea repairable = hit.collider.GetComponent<RepairableArea>();
                        if (repairable == null)
                            repairable = hit.collider.GetComponentInChildren<RepairableArea>();
                        if (repairable == null)
                            repairable = hit.collider.GetComponentInParent<RepairableArea>();
                        if (repairable != null && !repairable.IsRepaired)
                        {
                            return true;
                        }
                    }
                    break;

                default:
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 根据工具名称检查是否可以使用
        /// </summary>
        private bool CanUseToolByName(string toolName, Ray ray)
        {
            string lowerName = toolName.ToLower();
            float detectionDistance = 2f; // 默认检测距离

            if (lowerName.Contains("pump") || lowerName.Contains("gas"))
            {
                // 加油枪
                detectionDistance = 2f;
                if (Physics.Raycast(ray, out RaycastHit hit, detectionDistance))
                {
                    return hit.collider.GetComponent<FuelInlet>() != null ||
                           hit.collider.GetComponentInChildren<FuelInlet>() != null ||
                           hit.collider.GetComponentInParent<FuelInlet>() != null;
                }
            }
            else if (lowerName.Contains("sponge") || lowerName.Contains("清洗"))
            {
                // 海绵
                detectionDistance = 1f;
                if (Physics.Raycast(ray, out RaycastHit hit, detectionDistance))
                {
                    return hit.collider.GetComponent<WashableArea>() != null ||
                           hit.collider.GetComponentInChildren<WashableArea>() != null ||
                           hit.collider.GetComponentInParent<WashableArea>() != null;
                }
            }
            else if (lowerName.Contains("wrench") || lowerName.Contains("扳手"))
            {
                // 扳手
                detectionDistance = 2f;
                if (Physics.Raycast(ray, out RaycastHit hit, detectionDistance))
                {
                    RepairableArea repairable = hit.collider.GetComponent<RepairableArea>();
                    if (repairable == null)
                        repairable = hit.collider.GetComponentInChildren<RepairableArea>();
                    if (repairable == null)
                        repairable = hit.collider.GetComponentInParent<RepairableArea>();
                    return repairable != null && !repairable.IsRepaired;
                }
            }

            return false;
        }

        /// <summary>
        /// 获取工具的检测距离
        /// </summary>
        private float GetToolDetectionDistance(ToolType toolType)
        {
            switch (toolType)
            {
                case ToolType.GasPump:
                    return 2f;
                case ToolType.Sponge:
                    return 1f;
                case ToolType.Wrench:
                    return 2f;
                default:
                    return 2f;
            }
        }

        /// <summary>
        /// 检查是否可以在当前位置放下工具（对准存放点）
        /// </summary>
        private bool CanDropAtSpawnPoint()
        {
            if (!isHolding || heldObject == null)
            {
                Debug.Log("CanDropAtSpawnPoint: 没有持有工具");
                return false;
            }

            // 获取工具的存放处理器，如果没有则自动添加
            ToolSpawnHandler spawnHandler = heldObject.GetComponent<ToolSpawnHandler>();
            if (spawnHandler == null)
            {
                Debug.Log($"CanDropAtSpawnPoint: 工具 {heldObject.name} 没有 ToolSpawnHandler 组件，正在自动添加");
                spawnHandler = heldObject.AddComponent<ToolSpawnHandler>();

                // 根据工具名称自动识别类型
                ToolType toolType = DetectToolTypeByName(heldObject.name);
                spawnHandler.SetToolInfo(toolType, heldObject.name);

                // 尝试查找对应的存放点
                FindSpawnPointForTool(spawnHandler);
            }

            // 获取工具的存放点
            ToolSpawnPoint spawnPoint = spawnHandler.SpawnPoint;
            if (spawnPoint == null)
            {
                Debug.Log($"CanDropAtSpawnPoint: 工具 {heldObject.name} 没有设置存放点");
                return false;
            }

            // 检查存放点是否为空（可以放置工具）
            if (!spawnPoint.CanPlaceTool())
            {
                //Debug.Log($"CanDropAtSpawnPoint: 存放点 {spawnPoint.name} 已有工具");
                return false;
            }

            // 检查准心是否对准存放点
            bool isAimed = spawnPoint.IsAimedAt();
            if (!isAimed)
            {
                //Debug.Log($"CanDropAtSpawnPoint: 准心未对准存放点 {spawnPoint.name}");
            }

            return isAimed;
        }

        /// <summary>
        /// 尝试为工具查找对应的存放点
        /// </summary>
        private void FindSpawnPointForTool(ToolSpawnHandler spawnHandler)
        {
            // 查找场景中所有的 ToolSpawnPoint
            ToolSpawnPoint[] spawnPoints = FindObjectsOfType<ToolSpawnPoint>();

            foreach (ToolSpawnPoint spawnPoint in spawnPoints)
            {
                // 检查存放点是否为空且工具类型匹配
                if (spawnPoint.CanPlaceTool() && spawnPoint.ToolType == spawnHandler.ToolType)
                {
                    spawnHandler.SetSpawnPoint(spawnPoint);
                    Debug.Log($"为工具 {spawnHandler.ToolName} 找到存放点: {spawnPoint.name}");
                    return;
                }
            }

            Debug.Log($"没有找到工具 {spawnHandler.ToolName} 的存放点");
        }

        /// <summary>
        /// 根据工具名称识别工具类型
        /// </summary>
        private ToolType DetectToolTypeByName(string toolName)
        {
            string lowerName = toolName.ToLower();

            if (lowerName.Contains("sponge") || lowerName.Contains("清洗") || lowerName.Contains("海绵"))
            {
                return ToolType.Sponge;
            }
            else if (lowerName.Contains("wrench") || lowerName.Contains("扳手"))
            {
                return ToolType.Wrench;
            }
            else if (lowerName.Contains("pump") || lowerName.Contains("gas") || lowerName.Contains("加油"))
            {
                return ToolType.GasPump;
            }
            else if (lowerName.Contains("bat") || lowerName.Contains("球棒"))
            {
                return ToolType.Bat;
            }
            else if (lowerName.Contains("tomato") || lowerName.Contains("番茄"))
            {
                return ToolType.Tomato;
            }

            Debug.Log($"无法识别工具类型: {toolName}，默认使用 Sponge");
            return ToolType.Sponge;
        }

        private void OnUseButtonClicked()
        {
            if (isHolding && heldObject != null && !isBusy)
            {
                UseObject();
            }
        }

        /// <summary>
        /// 设置忙碌状态
        /// </summary>
        /// <param name="busy">是否忙碌</param>
        /// <param name="actionText">忙碌时显示的文本</param>
        public void SetBusy(bool busy, string actionText = "")
        {
            isBusy = busy;
            currentActionText = actionText;
            // Debug.Log($"忙碌状态: {isBusy}, 动作: {actionText}");
        }
        #endregion

        #region 拾取/放下逻辑
        private void PickupObject(GameObject target)
        {
            // 获取组件
            heldObject = target;
            heldObjectRigidbody = target.GetComponent<Rigidbody>();
            heldObjectCollider = target.GetComponent<Collider>();

            // 通知存放点工具被拾取
            ToolSpawnHandler spawnHandler = heldObject.GetComponent<ToolSpawnHandler>();
            if (spawnHandler != null)
            {
                spawnHandler.RemoveFromSpawnPoint();
                Debug.Log($"工具 {target.name} 已从存放点移除");
            }

            // 检查相机是否有效
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            // 保存原始父对象
            IPickupable pickupable = heldObject.GetComponent<IPickupable>();
            if (pickupable != null)
            {
                Transform holder = handTransform != null ? handTransform : (mainCamera != null ? mainCamera.transform : transform);
                pickupable.OnPickedUp(holder);
            }

            // 禁用物理和碰撞
            if (heldObjectRigidbody != null)
            {
                heldObjectRigidbody.isKinematic = true;
            }
            if (heldObjectCollider != null)
            {
                heldObjectCollider.enabled = false;
            }

            // 设置父对象为手模型（如果手模型存在）
            Transform parentTransform = handTransform != null ? handTransform : (mainCamera != null ? mainCamera.transform : transform);
            heldObject.transform.SetParent(parentTransform);

            // 播放手的握住动画
            PlayHandAnimation(holdAnimationName);

            // 更新状态
            isHolding = true;
            canPickup = false;
            currentTarget = null;

            // 更新按钮状态
            UpdateButtonStates();
        }

        private void DropObject()
        {
            // 获取组件
            IPickupable pickupable = heldObject.GetComponent<IPickupable>();
            ToolSpawnHandler spawnHandler = heldObject.GetComponent<ToolSpawnHandler>();

            // 播放手的空闲动画
            PlayHandAnimation(idleAnimationName);

            // 检查是否可以放回存放点
            bool returnedToSpawn = false;
            if (spawnHandler != null && spawnHandler.SpawnPoint != null && spawnHandler.SpawnPoint.CanPlaceTool())
            {
                // 放回存放点
                spawnHandler.ReturnToSpawnPoint();
                returnedToSpawn = true;
                Debug.Log("工具已放回存放点");
            }
            else
            {
                // 否则掉落
                // 启用物理和碰撞
                if (heldObjectRigidbody != null)
                {
                    heldObjectRigidbody.isKinematic = false;
                    // 添加一点随机力让物体掉落更自然
                    // 检查相机是否有效
                    if (mainCamera == null)
                    {
                        mainCamera = Camera.main;
                    }

                    Vector3 forward = mainCamera != null ? mainCamera.transform.forward : Vector3.forward;
                    forward.y = 0f;
                    heldObjectRigidbody.velocity = forward.normalized * 0.5f + Vector3.down * 0.5f;
                    heldObjectRigidbody.angularVelocity = Random.insideUnitSphere * 2f;
                }
                if (heldObjectCollider != null)
                {
                    heldObjectCollider.enabled = true;
                }

                // 脱离父对象
                heldObject.transform.SetParent(null);
                Debug.Log("工具掉落");
            }

            // 调用接口
            if (pickupable != null)
            {
                pickupable.OnDropped();
            }

            // 更新状态
            isHolding = false;
            heldObject = null;
            heldObjectRigidbody = null;
            heldObjectCollider = null;

            // 更新按钮状态
            UpdateButtonStates();
        }

        private void UseObject()
        {
            IPickupable pickupable = heldObject.GetComponent<IPickupable>();

            if (pickupable != null)
            {
                pickupable.OnUsed();
            }
        }

        private void UpdateHeldObjectPosition()
        {
            if (isHolding && heldObject != null)
            {
                // 获取父对象（优先使用手模型）
                Transform parentTransform = handTransform != null ? handTransform : mainCamera.transform;

                // 获取工具的手持配置（优先使用工具自身的配置）
                Vector3 currentOffset = holdOffset;
                Vector3 currentRotation = holdRotation;

                // 优先级1：优先读取 HoldConfig 组件（最灵活，可挂载到任何工具）
                GasNCar.Interactions.HoldConfig holdConfig = heldObject.GetComponent<GasNCar.Interactions.HoldConfig>();
                if (holdConfig != null)
                {
                    currentOffset = holdConfig.HoldOffset;
                    currentRotation = holdConfig.HoldRotation;
                    Debug.Log($"使用 HoldConfig 组件配置: offset={currentOffset}, rotation={currentRotation}");
                }
                // 优先级2：读取 ToolBase 组件的配置
                else
                {
                    GasNCar.Interactions.ToolBase toolBase = heldObject.GetComponent<GasNCar.Interactions.ToolBase>();
                    if (toolBase != null)
                    {
                        currentOffset = toolBase.HoldOffset;
                        currentRotation = toolBase.HoldRotation;
                        Debug.Log($"使用工具 {toolBase.ToolName} 的手持配置: offset={currentOffset}, rotation={currentRotation}");
                    }
                    // 优先级3：为现有工具提供默认配置（向后兼容）
                    else
                    {
                        GasNCar.Interactions.GasPump gasPump = heldObject.GetComponent<GasNCar.Interactions.GasPump>();
                        if (gasPump != null)
                        {
                            // 加油枪默认配置
                            currentOffset = new Vector3(0.15f, -0.05f, 0.3f);
                            currentRotation = new Vector3(-30f, 45f, 0f);
                        }
                        GasNCar.Interactions.Sponge sponge = heldObject.GetComponent<GasNCar.Interactions.Sponge>();
                        if (sponge != null)
                        {
                            // 海绵默认配置
                            currentOffset = new Vector3(0.1f, -0.1f, 0.2f);
                            currentRotation = new Vector3(0f, 90f, 45f);
                        }
                        GasNCar.Interactions.Wrench wrench = heldObject.GetComponent<GasNCar.Interactions.Wrench>();
                        if (wrench != null)
                        {
                            // 扳手默认配置
                            currentOffset = new Vector3(0.1f, -0.15f, 0.25f);
                            currentRotation = new Vector3(-45f, 0f, -30f);
                        }
                    }
                }

                // 设置手持物体位置（相对于父对象）
                heldObject.transform.localPosition = currentOffset;
                heldObject.transform.localRotation = Quaternion.Euler(currentRotation);
            }
        }

        /// <summary>
        /// 播放手的动画
        /// </summary>
        private void PlayHandAnimation(string animationName)
        {
            if (handAnimator != null && !string.IsNullOrEmpty(animationName))
            {
                handAnimator.Play(animationName);
                Debug.Log("播放手动画: " + animationName);
            }
        }
        #endregion

        #region 编辑器可视化
#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // 绘制拾取检测射线
            if (mainCamera != null)
            {
                Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                Gizmos.color = canPickup ? Color.green : Color.red;
                Gizmos.DrawRay(ray.origin, ray.direction * pickupDistance);
            }

            // 绘制手持位置预览
            if (mainCamera != null)
            {
                Gizmos.color = Color.blue;
                Vector3 holdPos = mainCamera.transform.TransformPoint(holdOffset);
                Gizmos.DrawWireSphere(holdPos, 0.1f);
            }
        }
#endif
        #endregion
    }

    /// <summary>
    /// 可拾取接口
    /// 所有可拾取物体必须实现此接口
    /// </summary>
    public interface IPickupable
    {
        /// <summary>
        /// 是否可以被拾取
        /// </summary>
        bool CanBePickedUp();

        /// <summary>
        /// 被拾取时调用
        /// </summary>
        void OnPickedUp(Transform holder);

        /// <summary>
        /// 被放下时调用
        /// </summary>
        void OnDropped();

        /// <summary>
        /// 被使用时调用
        /// </summary>
        void OnUsed();

    }
}