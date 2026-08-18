using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using GasNCar.Data;
using GasNCar.Core;
using GasNCar.AI;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 加油枪状态枚举
    /// </summary>
    public enum GasPumpState
    {
        Idle,           // 空闲状态
        Held,           // 被玩家持有
        Refueling,      // 正在加油
        Overflow        // 溢出状态
    }

    /// <summary>
    /// 加油枪交互脚本
    /// 实现射线检测判断是否对准油箱口、加油进度条、溢出惩罚
    /// </summary>
    public class GasPump : MonoBehaviour, IInteractable, GasNCar.Controller.IPickupable
    {
        #region 序列化字段
        [Header("加油枪配置")]
        [Tooltip("汽油类型")]
        [SerializeField] private FuelType fuelType = FuelType.Unleaded92;

        [Tooltip("加油速度(升/秒)")]
        [SerializeField] private float fuelFlowRate = 5f;

        [Tooltip("最大加油量(升)")]
        [SerializeField] private float maxFuelAmount = 100f;

        [Tooltip("溢出惩罚金额")]
        [SerializeField] private int overflowPenalty = 50;

        [Tooltip("加错油惩罚荣誉值")]
        [SerializeField] private int wrongFuelPenalty = 10;

        [Header("射线检测配置")]
        [Tooltip("检测距离")]
        [SerializeField] private float detectionDistance = 2f;

        [Tooltip("检测半径")]
        [SerializeField] private float detectionRadius = 0.2f;

        [Tooltip("油箱口检测层")]
        [SerializeField] private LayerMask fuelInletLayer;

        [Header("视觉反馈")]
        [Tooltip("加油枪喷嘴")]
        [SerializeField] private Transform nozzleTransform;

        [Tooltip("油渍预制体")]
        [SerializeField] private GameObject oilSpillPrefab;

        [Tooltip("加油粒子效果")]
        [SerializeField] private ParticleSystem refuelParticles;
        #endregion

        #region 事件
        [System.Serializable]
        public class FuelEvent : UnityEvent<float, float> { } // 当前量, 最大量

        public UnityEvent OnPickUp;
        public UnityEvent OnPutDown;
        public FuelEvent OnFuelAmountChanged;
        public UnityEvent OnRefuelComplete;
        public UnityEvent OnOverflow;
        #endregion

        #region 私有变量
        private GasPumpState currentState = GasPumpState.Idle;
        private float currentFuelAmount;
        private bool isRefueling;
        private CustomerAI currentCustomer;
        private Transform fuelInletTarget;
        #endregion

        #region 属性
        public GasPumpState State => currentState;
        public float CurrentFuel => currentFuelAmount;
        public float MaxFuel => maxFuelAmount;
        public float FuelPercentage => currentFuelAmount / maxFuelAmount;
        public bool IsInteractable => currentState == GasPumpState.Idle;
        public FuelType FuelType => fuelType; // 汽油类型属性
        #endregion

        #region Unity生命周期
        private void FixedUpdate()
        {
            // 加油逻辑（保持原来的更新逻辑）
            if (isRefueling && currentState == GasPumpState.Refueling)
            {
                ProcessRefueling();
            }
        }
        #endregion

        #region 交互接口实现
        /// <summary>
        /// 玩家拾取加油枪
        /// </summary>
        public void OnInteract(GameObject player)
        {
            if (currentState != GasPumpState.Idle)
                return;

            currentState = GasPumpState.Held;
            OnPickUp?.Invoke();

            Debug.Log("加油枪已拾取");
        }

        /// <summary>
        /// 放下加油枪
        /// </summary>
        public void Release()
        {
            StopRefueling();
            currentState = GasPumpState.Idle;
            OnPutDown?.Invoke();

            Debug.Log("加油枪已放下");
        }
        #endregion

        #region 加油逻辑
        /// <summary>
        /// 检测油箱口
        /// </summary>
        private void CheckFuelInlet()
        {
            if (nozzleTransform == null)
            {
                Debug.LogWarning("GasPump: nozzleTransform 未设置！");
                return;
            }

            // 使用球形射线检测
            Collider[] hits = Physics.OverlapSphere(
                nozzleTransform.position,
                detectionRadius,
                fuelInletLayer
            );

            if (hits.Length == 0)
            {
                // 未检测到任何碰撞体
                return;
            }

            foreach (var hit in hits)
            {
                // 检查是否是车辆的油箱口
                FuelInlet inlet = hit.GetComponent<FuelInlet>();
                if (inlet != null && inlet.IsAccessible)
                {
                    fuelInletTarget = hit.transform;
                    currentCustomer = inlet.CustomerAI;
                    Debug.Log($"GasPump: 检测到油箱口！顾客：{(currentCustomer != null ? currentCustomer.name : "null")}");

                    // 显示提示UI
                    ShowRefuelPrompt(true);
                    return;
                }
            }

            // 未检测到油箱口
            if (fuelInletTarget != null)
            {
                Debug.Log("GasPump: 油箱口已离开检测范围");
            }
            fuelInletTarget = null;
            currentCustomer = null;
            ShowRefuelPrompt(false);
        }

        /// <summary>
        /// 开始加油
        /// </summary>
        public void StartRefueling()
        {
            if (currentState != GasPumpState.Held)
            {
                Debug.LogWarning($"GasPump: 无法开始加油，当前状态：{currentState}");
                return;
            }
            
            if (currentCustomer == null)
            {
                Debug.LogWarning("GasPump: 无法开始加油，未找到顾客");
                return;
            }

            // 检查顾客是否有加油需求
            if (!HasRefuelRequest(currentCustomer))
            {
                Debug.LogWarning($"GasPump: 顾客 {currentCustomer.name} 没有加油需求");
                GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage("这辆车不需要加油！", 2f);
                return;
            }

            isRefueling = true;
            currentState = GasPumpState.Refueling;

            // 设置忙碌状态
            GasNCar.Controller.MobileInputController.Instance?.SetBusy(true, $"正在加油中...");

            // 启动粒子效果
            if (refuelParticles != null)
            {
                refuelParticles.Play();
            }

            Debug.Log($"GasPump: 开始加油，顾客：{currentCustomer.name}, 当前油量：{currentCustomer.FuelPercentage * 100:F1}%");
        }

        /// <summary>
        /// 停止加油
        /// </summary>
        public void StopRefueling()
        {
            if (!isRefueling)
                return;

            isRefueling = false;
            currentState = GasPumpState.Held;

            // 停止粒子效果
            if (refuelParticles != null)
            {
                refuelParticles.Stop();
            }

            // 恢复忙碌状态
            GasNCar.Controller.MobileInputController.Instance?.SetBusy(false);

            Debug.Log("停止加油");
        }

        /// <summary>
        /// 处理加油过程(在FixedUpdate中调用)
        /// </summary>
        private void ProcessRefueling()
        {
            if (currentCustomer == null)
            {
                Debug.LogWarning("GasPump: 顾客丢失，停止加油");
                StopRefueling();
                return;
            }

            // 计算加油量（应用时间倍率）
            float effectiveFlowRate = fuelFlowRate;
            if (ServiceTimeManager.Instance != null)
            {
                // 时间减半时，加油速度翻倍
                effectiveFlowRate = fuelFlowRate / ServiceTimeManager.Instance.TimeMultiplier;
            }
            float fuelToAdd = effectiveFlowRate * Time.fixedDeltaTime;
            currentFuelAmount += fuelToAdd;

            // 更新车辆油量
            currentCustomer.AddFuel(fuelToAdd);

            // 触发事件更新UI
            OnFuelAmountChanged?.Invoke(currentFuelAmount, maxFuelAmount);

            // 调试日志：每10%输出一条
            float newPercentage = currentCustomer.FuelPercentage * 100f;
            if (Mathf.FloorToInt(newPercentage / 10f) != Mathf.FloorToInt((newPercentage - fuelToAdd / currentCustomer.FuelPercentage * 100f) / 10f))
            {
                //Debug.Log($"GasPump: 加油进度 {newPercentage:F0}%, 油箱：{currentCustomer.FuelPercentage * 100:F1}%");
            }

            // 更新忙碌提示（显示加油进度）
            GasNCar.Controller.MobileInputController.Instance?.SetBusy(true, $"正在加油中... ({newPercentage:F0}%)");

            // 检查是否溢出
            if (currentFuelAmount >= maxFuelAmount)
            {
                Debug.Log("GasPump: 达到最大加油量，处理溢出");
                HandleOverflow();
                return;
            }

            // 检查是否完成
            if (currentCustomer.IsFuelTankFull)
            {
                Debug.Log("GasPump: 油箱已加满！");
                CompleteRefuel();
            }
        }

        /// <summary>
        /// 完成加油
        /// </summary>
        private void CompleteRefuel()
        {
            StopRefueling();

            if (currentCustomer == null)
            {
                currentFuelAmount = 0f;
                return;
            }

            // 获取顾客的加油需求
            ServiceRequest refuelRequest = currentCustomer.ServiceRequests.Find(r => r.serviceType == ServiceType.Refuel);
            
            if (refuelRequest != null)
            {
                // 计算加油成本
                int fuelCost = Mathf.RoundToInt(currentFuelAmount * GameManager.Instance.Config.fuelCostPerLiter);
                
                // 检查汽油类型是否正确
                if (refuelRequest.requiredFuelType == fuelType)
                {
                    // 加对油：先扣除成本，再给予奖励
                    if (GameManager.Instance.SpendMoney(fuelCost))
                    {
                        // 计算收益
                        int earnings = Mathf.RoundToInt(currentFuelAmount * GameManager.Instance.Config.pricePerLiter);
                        int profit = earnings - fuelCost;
                        
                        // 给予收益
                        GameManager.Instance.AddMoney(earnings);
                        
                        // 标记服务完成
                        currentCustomer.CompleteService(ServiceType.Refuel);

                        OnRefuelComplete?.Invoke();
                        Debug.Log($"加油完成! 使用 {fuelType} 汽油, 成本: {fuelCost}, 收益: {earnings}, 净利润: {profit}");
                        
                        // 显示 UI 提示
                        GasNCar.UI.GameUIManager.Instance?.ShowSuccessMessage($"加油完成! 使用{GetFuelTypeName(fuelType)}，成本{fuelCost}，收益{earnings}金币", 2f);
                    }
                    else
                    {
                        // 金币不足，无法加油
                        Debug.LogWarning("金币不足，无法完成加油！");
                        GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage("金币不足，无法完成加油！", 2f);
                        
                        // 恢复顾客油量
                        currentCustomer.RemoveFuel(currentFuelAmount);
                        currentFuelAmount = 0f;
                        return;
                    }
                }
                else
                {
                    // 加错油：扣除成本，不给奖励，只扣除声誉
                    if (GameManager.Instance.SpendMoney(fuelCost))
                    {
                        GameManager.Instance.ReduceReputation(wrongFuelPenalty);
                        
                        // 标记顾客不满意
                        currentCustomer.SetCustomerSatisfied(false);
                        
                        // 标记服务完成（但没有奖励）
                        refuelRequest.isCompleted = true;
                        
                        Debug.Log($"加错油! 需要 {refuelRequest.requiredFuelType}, 加了 {fuelType}, 扣除成本: {fuelCost}, 扣除声誉: {wrongFuelPenalty}");
                        
                        // 显示 UI 提示
                        GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage($"加错油了! 需要{GetFuelTypeName(refuelRequest.requiredFuelType)}，加了{GetFuelTypeName(fuelType)}，扣除成本{fuelCost}金币，扣除{wrongFuelPenalty}声誉", 3f);
                    }
                    else
                    {
                        // 金币不足，无法加油
                        Debug.LogWarning("金币不足，无法完成加油！");
                        GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage("金币不足，无法完成加油！", 2f);
                        
                        // 恢复顾客油量
                        currentCustomer.RemoveFuel(currentFuelAmount);
                        currentFuelAmount = 0f;
                        return;
                    }
                }
            }

            // 重置
            currentFuelAmount = 0f;
            currentCustomer = null;
        }

        /// <summary>
        /// 处理溢出
        /// </summary>
        private void HandleOverflow()
        {
            // 扣除惩罚金
            GameManager.Instance.SpendMoney(overflowPenalty);

            // 扣除声誉
            GameManager.Instance.ReduceReputation(5);

            // 生成油渍
            CreateOilSpill();

            OnOverflow?.Invoke();
            Debug.Log($"油箱溢出! 惩罚 {overflowPenalty} 金币");

            // 停止加油
            StopRefueling();
            currentFuelAmount = 0f;
        }

        /// <summary>
        /// 创建油渍效果
        /// </summary>
        private void CreateOilSpill()
        {
            if (oilSpillPrefab == null)
                return;

            // 在加油枪下方生成油渍
            Vector3 spillPos = nozzleTransform.position;
            spillPos.y = 0.01f; // 略高于地面

            GameObject spill = Instantiate(oilSpillPrefab, spillPos, Quaternion.identity);

            // 设置油渍持续时间
            OilSpill oilSpill = spill.GetComponent<OilSpill>();
            if (oilSpill != null)
            {
                oilSpill.Initialize(GameManager.Instance.Config.oilSpillDuration);
            }
        }
        #endregion

        #region UI辅助
        /// <summary>
        /// 检查顾客是否有加油需求
        /// </summary>
        /// <param name="customer">顾客AI</param>
        /// <returns>如果顾客有未完成的加油请求返回true</returns>
        private bool HasRefuelRequest(CustomerAI customer)
        {
            if (customer == null || customer.ServiceRequests == null)
            {
                return false;
            }

            // 查找未完成的加油请求
            foreach (var request in customer.ServiceRequests)
            {
                if (request.serviceType == ServiceType.Refuel && !request.isCompleted)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 显示/隐藏加油提示
        /// </summary>
        private void ShowRefuelPrompt(bool show)
        {
            // 这里可以触发UI显示
            Debug.Log("未检测到油箱口");
        }

        /// <summary>
        /// 获取汽油类型的中文名称
        /// </summary>
        private string GetFuelTypeName(FuelType fuelType)
        {
            switch (fuelType)
            {
                case FuelType.Unleaded92:
                    return "92号汽油";
                case FuelType.Unleaded98:
                    return "98号汽油";
                default:
                    return "未知汽油";
            }
        }
        #endregion

        #region 编辑器可视化
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // 绘制检测范围
            if (nozzleTransform != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(nozzleTransform.position, detectionRadius);
            }
        }
#endif
        #endregion

        #region IPickupable 接口实现
        public bool CanBePickedUp()
        {
            return currentState == GasPumpState.Idle;
        }

        public void OnPickedUp(Transform holder)
        {
            OnInteract(holder.gameObject);
        }

        public void OnDropped()
        {
            Release();
        }

        public void OnUsed()
        {
            Debug.Log($"GasPump.OnUsed() 被调用");

            // 使用加油枪时执行加油（像 Sponge 一样）
            if (currentState == GasPumpState.Held && !isRefueling)
            {
                PerformRefuel();
            }
        }

        /// <summary>
        /// 执行加油（模仿 Sponge 的 PerformWash）
        /// </summary>
        private void PerformRefuel()
        {
            if (currentState != GasPumpState.Held || isRefueling)
                return;

            Debug.Log($"=== 开始加油检测 ===");

            // 使用射线检测（从相机准心发出）
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.Log("  错误：未找到主相机");
                return;
            }

            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            Debug.Log($"  射线起点: {ray.origin}");
            Debug.Log($"  射线方向: {ray.direction}");
            Debug.Log($"  检测距离: {detectionDistance}");

            // 使用 RaycastAll 获取所有命中对象（解决被 WashableArea 遮挡问题）
            RaycastHit[] allHits = Physics.RaycastAll(ray, detectionDistance);
            
            // 按距离排序（最近的在前）
            System.Array.Sort(allHits, (a, b) => a.distance.CompareTo(b.distance));

            Debug.Log($"  射线检测命中 {allHits.Length} 个物体");

            // 遍历所有命中对象，查找 FuelInlet
            foreach (var hit in allHits)
            {
                Debug.Log($"  - 命中: {hit.collider.gameObject.name}, 距离: {hit.distance:F2}米");

                // 检查是否是 FuelInlet
                FuelInlet inlet = hit.collider.GetComponent<FuelInlet>();
                if (inlet == null)
                {
                    // 尝试从子物体获取
                    FuelInlet[] childInlets = hit.collider.GetComponentsInChildren<FuelInlet>();
                    if (childInlets.Length > 0)
                    {
                        inlet = childInlets[0];
                        Debug.Log($"    从子物体找到 FuelInlet: {inlet.gameObject.name}");
                    }
                }

                if (inlet == null)
                {
                    // 尝试从父物体获取
                    inlet = hit.collider.GetComponentInParent<FuelInlet>();
                    if (inlet != null)
                    {
                        Debug.Log($"    从父物体找到 FuelInlet: {inlet.gameObject.name}");
                    }
                }

                if (inlet != null)
                {
                    Debug.Log($"    找到 FuelInlet, IsAccessible: {inlet.IsAccessible}, 顾客: {inlet.CustomerAI?.name}");

                    if (inlet.IsAccessible)
                    {
                        currentCustomer = inlet.CustomerAI;
                        fuelInletTarget = inlet.transform;

                        if (currentCustomer != null)
                        {
                            if (!currentCustomer.IsFuelTankFull)
                            {
                                // 开始加油
                                StartRefueling();
                                return;
                            }
                            else
                            {
                                Debug.Log($"    油箱已满");
                                //UIManager.Instance?.ShowMessage("油箱已满！");
                            }
                        }
                        else
                        {
                            Debug.Log($"    没有关联的顾客");
                        }
                    }
                    else
                    {
                        Debug.Log($"    FuelInlet 不可访问");
                    }
                }
            }

            // 没有找到 FuelInlet
            Debug.Log($"  未找到 FuelInlet 组件");
            //UIManager.Instance?.ShowMessage("请对准加油口！");
        }
        #endregion
    }

    /// <summary>
    /// 可交互接口
    /// </summary>
    public interface IInteractable
    {
        void OnInteract(GameObject player);
        void Release();
        bool IsInteractable { get; }
    }

    /// <summary>
    /// 油渍效果组件
    /// </summary>
    public class OilSpill : MonoBehaviour
    {
        private float duration;
        private float timer;
        private Material spillMaterial;

        public void Initialize(float lifeTime)
        {
            duration = lifeTime;
            timer = 0f;

            // 获取材质用于淡出效果
            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                spillMaterial = renderer.material;
            }
        }

        private void Update()
        {
            timer += Time.deltaTime;

            // 淡出效果
            if (spillMaterial != null)
            {
                float alpha = 1f - (timer / duration);
                Color color = spillMaterial.color;
                color.a = alpha;
                spillMaterial.color = color;
            }

            // 超时销毁
            if (timer >= duration)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (spillMaterial != null)
            {
                Destroy(spillMaterial);
            }
        }
    }
}