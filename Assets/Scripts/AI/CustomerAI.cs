using UnityEngine;
using System.Collections.Generic;
using GasNCar.Data;
using GasNCar.Core;
using GasNCar.Interactions;

namespace GasNCar.AI
{
    /// <summary>
    /// 顾客状态枚举
    /// </summary>
    public enum CustomerState
    {
        Entering,    // 正在进入加油站
        Waiting,     // 等待服务
        BeingServed, // 正在接受服务
        Angry,       // 愤怒状态
        Leaving      // 离开状态
    }

    /// <summary>
    /// 顾客AI状态机
    /// 管理顾客的行为状态和耐心值系统
    /// 包含Idle、Waiting、Angry、Leaving四种主要状态
    /// </summary>
    public class CustomerAI : MonoBehaviour
    {
        #region 序列化字段
        [Header("耐心值配置")]
        [Tooltip("使用自定义耐心值")]
        [SerializeField] private bool useCustomPatience = false;

        [Tooltip("初始耐心值（仅在使用自定义耐心值时生效）")]
        [SerializeField] private float customPatience = 100f;

        [Tooltip("耐心值下降速度(每秒)")]
        [SerializeField] public float patienceDecayRate;

        [Tooltip("愤怒阈值")]
        [SerializeField] private float angerThreshold = 20f;

        [Tooltip("服务完成耐心值奖励")]
        [SerializeField] private float servicePatienceBonus = 20f;

        [Header("油箱配置")]
        [Tooltip("油箱容量")]
        [SerializeField] private float fuelTankCapacity = 50f;

        [Tooltip("当前油量")]
        [SerializeField] private float currentFuel = 0f;

        [Header("视觉反馈")]
        [Tooltip("车辆渲染器")][SerializeField] private Renderer vehicleRenderer;
        [Tooltip("愤怒材质")][SerializeField] private Material angryMaterial;
        [Tooltip("冒烟粒子效果")][SerializeField] private ParticleSystem smokeParticles;

        [Header("服务指示器配置")]
        [Tooltip("服务指示器预制体")][SerializeField] private GameObject serviceIndicatorPrefab;

        [Header("视觉效果配置")]
        [Tooltip("车轮旋转速度")][SerializeField] private float wheelRotationSpeed = 360f;
        [Tooltip("窗户下降速度")][SerializeField] private float windowDownSpeed = 0.4f;
        [Tooltip("窗户原始Y位置")][SerializeField] private float windowOriginalY = 0f;
        [Tooltip("窗户下降后的Y位置")][SerializeField] private float windowLoweredY = -0.5f;

        [Header("NPC动画配置")]
        [Tooltip("转头动画触发延迟（秒）")][SerializeField] private float headTurnDelay = 1.5f;
        [Tooltip("转头动画参数名称")][SerializeField] private string headTurnParameter = "HeadTurn";
        [Tooltip("待机动画参数名称")][SerializeField] private string idleParameter = "Idle";
        #endregion

        #region 事件
        public System.Action<CustomerState> OnStateChanged;
        public System.Action<float> OnPatienceChanged;
        public System.Action<int> OnVehicleLeave; // 参数: 加油站索引
        public System.Action<int> OnServiceCompleted; // 参数: 奖励金额
        #endregion

        #region 私有变量
        private CustomerState currentState = CustomerState.Entering;
        private float currentPatience;
        private float initialPatience;
        private VehicleData vehicleData;
        private List<ServiceRequest> serviceRequests;
        private int pumpStationIndex;
        private bool allServicesCompleted;
        private bool isFinalDestination = false;
        private bool isCustomerSatisfied = true; // 顾客满意度标记
        
        // 组件引用
        private FuelInlet fuelInlet;
        private Animator animator;

        // 车轮和窗户引用
        private List<Transform> wheels = new List<Transform>();
        private List<Transform> windows = new List<Transform>();

        // 移动和动画状态
        private bool isMoving = false;
        private bool isWindowLowered = false;
        private float windowTargetY;
        #endregion

        #region 属性
        public CustomerState State => currentState;
        public float Patience => currentPatience;
        public float PatiencePercentage => currentPatience / initialPatience;
        public bool IsFuelTankFull => currentFuel >= fuelTankCapacity;
        public float FuelPercentage => currentFuel / fuelTankCapacity;
        public List<ServiceRequest> ServiceRequests => serviceRequests;
        public bool AllServicesCompleted => allServicesCompleted;
        public bool IsMoving => isMoving;
        public bool IsWindowLowered => isWindowLowered;

        public bool IsFinalDestination => isFinalDestination;

        /// <summary>
        /// 设置是否是最终目的地
        /// </summary>
        public void SetIsFinalDestination(bool isFinal)
        {
            isFinalDestination = isFinal;
           // Debug.Log($"[CustomerAI] 车辆 {gameObject.name} 设置最终目的地标志: {isFinal}");
        }

        /// <summary>
        /// 设置移动状态
        /// </summary>
        public void SetMoving(bool moving)
        {
            bool wasMoving = isMoving;
            isMoving = moving;
            //Debug.Log($"[CustomerAI] 车辆 {gameObject.name} 移动状态变化: wasMoving={wasMoving}, isMoving={isMoving}, 当前状态={currentState}, 是最终目的地={isFinalDestination}");

            // 当车辆从移动变为停止时，且是最终目的地，才触发到达动画
            if (wasMoving && !isMoving && currentState == CustomerState.Entering && isFinalDestination)
            {
               // Debug.Log($"[CustomerAI] 车辆 {gameObject.name} 到达最终目的地，触发动画");
                OnVehicleReachedDestination();
            }
            // 如果不是最终目的地，重置标志（为下次移动做准备）
            else if (!isMoving)
            {
                // 重置标志，避免影响后续移动
                isFinalDestination = false;
            }
        }

        /// <summary>
        /// 车辆到达目的地
        /// </summary>
        public void OnVehicleReachedDestination()
        {
            // 切换到等待状态
            ChangeState(CustomerState.Waiting);
        }

        /// <summary>
        /// 设置窗户下降状态
        /// </summary>
        public void SetWindowLowered(bool lowered)
        {
            if (lowered)
            {
                windowTargetY = windowLoweredY;
            }
            else
            {
                windowTargetY = windowOriginalY;
            }
        }

        /// <summary>
        /// 设置顾客状态（供外部调用）
        /// </summary>
        public void SetCustomerState(CustomerState newState)
        {
            ChangeState(newState);
        }
        #endregion

        #region 初始化
        /// <summary>
        /// 初始化顾客AI
        /// </summary>
        public void Initialize(VehicleData data, List<ServiceRequest> services, int stationIndex)
        {
            vehicleData = data;
            serviceRequests = services;
            pumpStationIndex = stationIndex;

            // 设置耐心值（优先使用自定义值）
            if (useCustomPatience)
            {
                initialPatience = customPatience;
            }
            else
            {
                initialPatience = data?.maxPatience ?? 100f;
            }
            currentPatience = initialPatience;

            // 设置油箱容量
            fuelTankCapacity = data?.fuelTankCapacity ?? 50f;
            currentFuel = Random.Range(0f, fuelTankCapacity * 0.3f); // 初始油量随机

            // 初始化油箱口组件（不再自动创建，需要手动配置）
            fuelInlet = GetComponentInChildren<FuelInlet>();
            if (fuelInlet == null)
            {
                Debug.LogWarning($"CustomerAI: 车辆 {gameObject.name} 没有配置 FuelInlet 组件！");
            }
            else
            {
                fuelInlet.Initialize(this);
            }

            // 初始化服务指示器
            InitializeServiceIndicator();

            // 初始化动画器
            animator = GetComponentInChildren<Animator>();

            // 初始化车轮和窗户
            InitializeWheelsAndWindows();
        }

        /// <summary>
        /// 初始化车轮和窗户
        /// </summary>
        private void InitializeWheelsAndWindows()
        {
            // 清空列表
            wheels.Clear();
            windows.Clear();

            // 查找所有标签为"Wheel"的车轮和一个"Windowdown"窗户
            foreach (Transform child in GetComponentsInChildren<Transform>())
            {
                // 使用字符串比较避免标签未定义报错
                string tag = child.tag;

                if (tag == "Wheel")
                {
                    wheels.Add(child);
                }
                else if (tag == "Windowdown" && windows.Count == 0)
                {
                    // 只添加第一个找到的窗户
                    windows.Add(child);
                    Debug.Log($"找到窗户: {child.name}");
                }
            }

            Debug.Log($"找到 {wheels.Count} 个车轮, {windows.Count} 个窗户");

            // 初始化窗户目标位置
            if (windows.Count > 0 && windowOriginalY == 0f)
            {
                // 使用第一个窗户的原始Y位置
                windowOriginalY = windows[0].localPosition.y;
                windowLoweredY = windowOriginalY - 0.5f;
                windowTargetY = windowOriginalY;
            }
        }

        /// <summary>
        /// 初始化服务指示器
        /// </summary>
        private void InitializeServiceIndicator()
        {
            // 尝试使用预制体创建
            if (serviceIndicatorPrefab != null)
            {
                // 创建服务指示器，并设置为车辆的子物体
                GameObject indicatorObj = Instantiate(serviceIndicatorPrefab, transform.position, Quaternion.identity, transform);

                // 获取组件并初始化
                UI.ServiceIndicator indicator = indicatorObj.GetComponent<UI.ServiceIndicator>();
                if (indicator != null)
                {
                    indicator.Initialize(this);
                    Debug.Log($"使用预制体创建服务指示器");
                    return;
                }
            }

            // 如果没有预制体，动态创建
            Debug.Log("动态创建服务指示器");
            GameObject newIndicatorObj = new GameObject("ServiceIndicator");
            newIndicatorObj.transform.SetParent(transform); // 设置为车辆的子物体
            UI.ServiceIndicator newIndicator = newIndicatorObj.AddComponent<UI.ServiceIndicator>();
            newIndicator.Initialize(this);
        }
        #endregion

        #region Unity生命周期
        private void Update()
        {
            // 更新车轮旋转
            UpdateWheelRotation();

            // 更新窗户下降动画
            UpdateWindowAnimation();

            // 根据当前状态执行逻辑
            switch (currentState)
            {
                case CustomerState.Waiting:
                    UpdateWaitingState();
                    break;

                case CustomerState.Angry:
                    UpdateAngryState();
                    break;

                case CustomerState.BeingServed:
                    UpdateBeingServedState();
                    break;
            }
        }
        #endregion

        #region 视觉效果更新
        /// <summary>
        /// 更新车轮旋转
        /// </summary>
        private void UpdateWheelRotation()
        {
            if (wheels.Count == 0)
                return;

            // 如果正在移动，旋转车轮
            if (isMoving)
            {
                float rotationAmount = wheelRotationSpeed * Time.deltaTime;
                foreach (Transform wheel in wheels)
                {
                    // 沿着X轴顺时针旋转（负值表示顺时针）
                    wheel.Rotate(rotationAmount, 0f, 0f);
                }
            }
        }

        /// <summary>
        /// 更新窗户下降动画
        /// </summary>
        private void UpdateWindowAnimation()
        {
            if (windows.Count == 0)
                return;

            // 检查窗户是否到达目标位置
            bool allWindowsAtTarget = true;
            foreach (Transform window in windows)
            {
                Vector3 localPos = window.localPosition;

                // 如果还没有到达目标位置
                if (Mathf.Abs(localPos.y - windowTargetY) > 0.001f)
                {
                    allWindowsAtTarget = false;

                    // 移动窗户
                    float direction = windowTargetY < localPos.y ? -1f : 1f;
                    float moveAmount = windowDownSpeed * Time.deltaTime * direction;

                    localPos.y += moveAmount;

                    // 限制在目标范围内
                    if (direction < 0 && localPos.y < windowTargetY)
                        localPos.y = windowTargetY;
                    if (direction > 0 && localPos.y > windowTargetY)
                        localPos.y = windowTargetY;

                    window.localPosition = localPos;
                }
            }

            // 更新窗户下降状态
            isWindowLowered = (windowTargetY < windowOriginalY);
        }
        #endregion

        #region 状态机
        /// <summary>
        /// 切换状态
        /// </summary>
        private void ChangeState(CustomerState newState)
        {
            if (currentState == newState)
                return;

            // 退出旧状态
            ExitState(currentState);

            // 进入新状态
            currentState = newState;
            EnterState(newState);

            // 触发事件
            OnStateChanged?.Invoke(newState);
        }

        /// <summary>
        /// 进入状态
        /// </summary>
        private void EnterState(CustomerState state)
        {
            switch (state)
            {
                case CustomerState.Waiting:
                    EnterWaitingState();
                    break;

                case CustomerState.Angry:
                    EnterAngryState();
                    break;

                case CustomerState.BeingServed:
                    EnterBeingServedState();
                    break;

                case CustomerState.Leaving:
                    EnterLeavingState();
                    break;
            }
        }

        /// <summary>
        /// 退出状态
        /// </summary>
        private void ExitState(CustomerState state)
        {
            switch (state)
            {
                case CustomerState.Angry:
                    ExitAngryState();
                    break;
            }
        }
        #endregion

        #region 等待状态
        private void EnterWaitingState()
        {
            // 显示服务请求UI
            Debug.Log($"顾客等待服务: {GetServiceRequestSummary()}");

            // 停止移动
            isMoving = false;

            // 触发窗户下降
            StartCoroutine(LowerWindowAndPlayHeadTurn());
        }

        /// <summary>
        /// 协程：窗户下降后播放转头动画
        /// </summary>
        private System.Collections.IEnumerator LowerWindowAndPlayHeadTurn()
        {
            // 1. 触发窗户下降
            SetWindowLowered(true);

            // 2. 等待窗户下降完成
            yield return new WaitUntil(() => isWindowLowered);

            // 3. 等待额外延迟
            yield return new WaitForSeconds(headTurnDelay);

            // 4. 播放转头动画
            PlayHeadTurnAnimation();
        }

        /// <summary>
        /// 播放转头动画
        /// </summary>
        private void PlayHeadTurnAnimation()
        {
            if (animator != null)
            {
                // 触发转头动画
                animator.SetTrigger(headTurnParameter);
                Debug.Log("播放转头动画");
            }
            else
            {
                Debug.LogWarning("CustomerAI: 未找到Animator组件，无法播放转头动画");
            }
        }

        private void UpdateWaitingState()
        {
            // 耐心值下降
            UpdatePatience(-patienceDecayRate * Time.deltaTime);

            // 检查是否进入愤怒状态
            if (currentPatience <= angerThreshold)
            {
                ChangeState(CustomerState.Angry);
            }

            // 检查是否所有服务完成
            if (CheckAllServicesCompleted())
            {
                CompleteAllServices();
            }
        }
        #endregion

        #region 愤怒状态
        private void EnterAngryState()
        {
            // 视觉反馈
            if (angryMaterial != null && vehicleRenderer != null)
            {
                vehicleRenderer.material = angryMaterial;
            }

            // 启动冒烟效果
            if (smokeParticles != null)
            {
                smokeParticles.Play();
            }

            // 播放愤怒动画
            animator?.SetTrigger("Angry");

            Debug.Log("顾客愤怒了!");
        }

        private void UpdateAngryState()
        {
            // 耐心值继续下降(速度加倍)
            UpdatePatience(-patienceDecayRate * 2f * Time.deltaTime);

            // 耐心值耗尽,离开
            if (currentPatience <= 0)
            {
                LeaveAngry();
            }
        }

        private void ExitAngryState()
        {
            // 停止冒烟效果
            if (smokeParticles != null)
            {
                smokeParticles.Stop();
            }
        }

        /// <summary>
        /// 愤怒离开
        /// </summary>
        private void LeaveAngry()
        {
            // 扣除玩家声誉
            GameManager.Instance?.ReduceReputation(10);

            // 显示 UI 提示
            GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage("顾客愤怒离开！扣除10荣誉值", 3f);

            // 切换到离开状态
            ChangeState(CustomerState.Leaving);
        }
        #endregion

        #region 正在接受服务状态
        private void EnterBeingServedState()
        {
            // 暂停耐心值下降
            Debug.Log("顾客正在接受服务");
        }

        private void UpdateBeingServedState()
        {
            // 服务过程中耐心值继续下降（速度减半，因为正在服务）
            UpdatePatience(-patienceDecayRate * 0.5f * Time.deltaTime);

            // 检查是否进入愤怒状态
            if (currentPatience <= angerThreshold)
            {
                ChangeState(CustomerState.Angry);
                return;
            }

            // 检查服务是否完成
            if (CheckAllServicesCompleted())
            {
                CompleteAllServices();
            }
        }
        #endregion

        #region 离开状态
        private void EnterLeavingState()
        {
            // 关闭油箱口访问
            if (fuelInlet != null)
            {
                fuelInlet.SetAccessible(false);
            }

            // 使用协程控制离开顺序
            StartCoroutine(LeaveSequence());
        }

        /// <summary>
        /// 离开顺序协程：NPC回头 → 窗户升起 → 触发离开事件
        /// </summary>
        private System.Collections.IEnumerator LeaveSequence()
        {
            Debug.Log("开始离开流程");

            // 1. 播放NPC回头动画
            PlayHeadBackAnimation();

            // 等待回头动画播放一段时间
            yield return new WaitForSeconds(headTurnDelay);

            // 2. 触发窗户升起
            SetWindowLowered(false);

            // 等待窗户升起完成
            yield return new WaitUntil(() => !isWindowLowered);

            // 3. 触发离开事件（车辆开始移动）
            //Debug.Log("触发 OnVehicleLeave 事件");
            OnVehicleLeave?.Invoke(pumpStationIndex);

           // Debug.Log("顾客离开加油站");
        }

        /// <summary>
        /// 播放回头动画
        /// </summary>
        private void PlayHeadBackAnimation()
        {
            if (animator != null)
            {
                // 触发回头动画（使用相同的参数，动画器中可以设置不同的动画片段）
                animator.SetTrigger(idleParameter);
                Debug.Log("播放回头动画");
            }
            else
            {
                Debug.LogWarning("CustomerAI: 未找到Animator组件，无法播放回头动画");
            }
        }
        #endregion

        #region 服务管理
        /// <summary>
        /// 开始接受服务
        /// </summary>
        public void StartService(ServiceType serviceType)
        {
            if (currentState == CustomerState.Waiting || currentState == CustomerState.Angry)
            {
                ChangeState(CustomerState.BeingServed);
            }

            // 找到对应的服务请求
            ServiceRequest request = serviceRequests.Find(s => s.serviceType == serviceType && !s.isCompleted);
            if (request != null)
            {
                Debug.Log($"开始服务: {serviceType}");
            }
        }

        /// <summary>
        /// 完成服务
        /// </summary>
        public void CompleteService(ServiceType serviceType)
        {
            ServiceRequest request = serviceRequests.Find(s => s.serviceType == serviceType && !s.isCompleted);
            if (request != null)
            {
                request.isCompleted = true;
                request.progress = 1f;

                // 增加耐心值
                UpdatePatience(servicePatienceBonus);

                // 触发事件（奖励由各个服务脚本自己处理）
                OnServiceCompleted?.Invoke(0);

                Debug.Log($"服务完成: {serviceType}");
            }
        }

        /// <summary>
        /// 更新服务进度
        /// </summary>
        public void UpdateServiceProgress(ServiceType serviceType, float progress)
        {
            ServiceRequest request = serviceRequests.Find(s => s.serviceType == serviceType && !s.isCompleted);
            if (request != null)
            {
                request.progress = Mathf.Clamp01(progress);
            }
        }

        /// <summary>
        /// 检查是否所有服务完成
        /// </summary>
        private bool CheckAllServicesCompleted()
        {
            foreach (var request in serviceRequests)
            {
                if (!request.isCompleted)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 完成所有服务
        /// </summary>
        private void CompleteAllServices()
        {
            allServicesCompleted = true;

            // 只有顾客满意时才有额外奖励
            if (isCustomerSatisfied)
            {
                // 额外奖励（基于剩余耐心值）
                int bonus = Mathf.RoundToInt(currentPatience * 0.5f);
                if (bonus > 0)
                {
                    GameManager.Instance?.AddMoney(bonus);
                    GasNCar.UI.GameUIManager.Instance?.ShowSuccessMessage($"顾客满意！额外奖励 {bonus} 金币", 2f);
                    Debug.Log($"所有服务完成! 额外奖励：{bonus}");
                }

                // 增加声誉
                GameManager.Instance?.AddReputation(5);
                GasNCar.UI.GameUIManager.Instance?.ShowSuccessMessage("声誉 +5", 2f);
            }
            else
            {
                Debug.Log("所有服务完成，但顾客不满意，没有额外奖励");
                GasNCar.UI.GameUIManager.Instance?.ShowWarningMessage("顾客不满意，没有额外奖励", 2f);
            }

            // 切换到离开状态
            ChangeState(CustomerState.Leaving);
        }

        /// <summary>
        /// 计算服务奖励
        /// </summary>
        private int CalculateServiceReward(ServiceType serviceType)
        {
            int baseReward = vehicleData?.baseServiceReward ?? 100;

            // 根据服务类型调整奖励
            switch (serviceType)
            {
                case ServiceType.Refuel:
                    return baseReward;
                case ServiceType.Wash:
                    return Mathf.RoundToInt(baseReward * 0.5f);
                case ServiceType.Repair:
                    return Mathf.RoundToInt(baseReward * 1.5f);
                default:
                    return baseReward;
            }
        }

        /// <summary>
        /// 获取服务请求摘要
        /// </summary>
        private string GetServiceRequestSummary()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (var request in serviceRequests)
            {
                sb.Append($"{request.serviceType} ");
            }
            return sb.ToString();
        }
        #endregion

        #region 加油相关
        /// <summary>
        /// 添加燃油
        /// </summary>
        public void AddFuel(float amount)
        {
            currentFuel = Mathf.Min(currentFuel + amount, fuelTankCapacity);
        }

        /// <summary>
        /// 移除燃油
        /// </summary>
        public void RemoveFuel(float amount)
        {
            currentFuel = Mathf.Max(currentFuel - amount, 0f);
        }

        /// <summary>
        /// 设置顾客满意度
        /// </summary>
        public void SetCustomerSatisfied(bool satisfied)
        {
            isCustomerSatisfied = satisfied;
        }
        #endregion

        #region 耐心值管理
        /// <summary>
        /// 更新耐心值
        /// </summary>
        private void UpdatePatience(float change)
        {
            currentPatience = Mathf.Clamp(currentPatience + change, 0f, initialPatience);
            OnPatienceChanged?.Invoke(currentPatience);
        }
        #endregion

        #region 捣乱响应
        /// <summary>
        /// 被捣乱(如被砸坏)
        /// </summary>
        public void OnVandalized(int damage)
        {
            // 大幅降低耐心值
            UpdatePatience(-damage);

            // 扣除玩家声誉
            GameManager.Instance?.ReduceReputation(10);

            // 直接进入愤怒状态
            if (currentState != CustomerState.Angry)
            {
                ChangeState(CustomerState.Angry);
            }

            Debug.Log("车辆被损坏!");
        }

        /// <summary>
        /// 零件被偷窃
        /// </summary>
        public void OnPartStolen(string partName)
        {
            // 降低耐心值
            UpdatePatience(-30f);

            // 检测是否被发现
            if (Random.value < (GameManager.Instance?.Config.theftDetectionChance ?? 0.3f))
            {
                // 被发现，扣除声誉
                Debug.Log($"偷窃 {partName} 被发现!");
                GameManager.Instance?.ReduceReputation(20);
                GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage("偷窃被发现！扣除20声誉", 3f);
            }

            // 进入愤怒状态
            ChangeState(CustomerState.Angry);
        }
        #endregion

        #region 调试工具
        /// <summary>
        /// 强制完成所有服务(调试用)
        /// </summary>
        [ContextMenu("Force Complete Services")]
        public void ForceCompleteServices()
        {
            foreach (var request in serviceRequests)
            {
                request.isCompleted = true;
            }
            CompleteAllServices();
        }

        /// <summary>
        /// 强制愤怒(调试用)
        /// </summary>
        [ContextMenu("Force Angry")]
        public void ForceAngry()
        {
            currentPatience = angerThreshold - 1f;
            ChangeState(CustomerState.Angry);
        }
        #endregion
    }
}
