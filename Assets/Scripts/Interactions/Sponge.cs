using UnityEngine;
using GasNCar.Data;
using GasNCar.AI;
using GasNCar.Core;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 海绵清洗交互脚本
    /// 简化版本：点击使用后直接完成清洗
    /// </summary>
    public class Sponge : MonoBehaviour, IInteractable, GasNCar.Controller.IPickupable
    {
        #region 序列化字段
        [Header("清洗配置")]
        [Tooltip("清洗检测范围")]
        [SerializeField] private float washRadius = 1f;

        [Tooltip("清洗层")]
        [SerializeField] private LayerMask washLayer;

        [Header("视觉反馈")]
        [Tooltip("清洗动画预制体（2D Sprite动画）")]
        [SerializeField] private GameObject washAnimationPrefab;

        [Tooltip("动画持续时间")]
        [SerializeField] private float animationDuration = 1.5f;

        [Tooltip("水花粒子效果")]
        [SerializeField] private ParticleSystem waterParticles;

        [Tooltip("海绵渲染器")]
        [SerializeField] private Renderer spongeRenderer;
        #endregion

        #region 私有变量
        private bool isHeld;
        private CustomerAI currentCustomer;
        private WashableArea currentWashable;
        private bool isAnimating;
        #endregion

        #region 属性
        public bool IsInteractable => !isHeld && !isAnimating;
        #endregion

        #region Unity生命周期
        private void Update()
        {
            // 简化版：不需要持续检测
        }
        #endregion

        #region 交互接口实现
        public void OnInteract(GameObject player)
        {
            if (isHeld)
                return;

            isHeld = true;
            Debug.Log("海绵已拾取");
        }

        public void Release()
        {
            isHeld = false;
            StopWaterEffect();
            Debug.Log("海绵已放下");
        }
        #endregion

        #region 清洗逻辑
        /// <summary>
        /// 执行清洗
        /// </summary>
        public void PerformWash()
        {
            if (!isHeld || isAnimating)
                return;

            isAnimating = true;
            PlayWaterEffect();

            // 调试：显示检测信息
            Debug.Log($"=== 开始清洗检测 ===");

            // 使用射线检测（从相机准心发出）
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.Log("  错误：未找到主相机");
                isAnimating = false;
                StopWaterEffect();
                return;
            }

            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            /*Debug.Log($"  射线起点: {ray.origin}");
            Debug.Log($"  射线方向: {ray.direction}");
            Debug.Log($"  检测距离: {washRadius}");*/

            // 使用 RaycastAll 获取所有命中对象（解决被其他碰撞体遮挡问题）
            RaycastHit[] allHits = Physics.RaycastAll(ray, washRadius);
            
            // 按距离排序（最近的在前）
            System.Array.Sort(allHits, (a, b) => a.distance.CompareTo(b.distance));

            Debug.Log($"  射线检测命中 {allHits.Length} 个物体");

            // 遍历所有命中对象，查找 WashableArea
            foreach (var hit in allHits)
            {
                Debug.Log($"  - 命中: {hit.collider.gameObject.name}, 距离: {hit.distance:F2}米");

                // 检查是否是 WashableArea
                WashableArea washable = hit.collider.GetComponent<WashableArea>();
                if (washable == null)
                {
                    // 尝试从子物体获取
                    WashableArea[] childWashables = hit.collider.GetComponentsInChildren<WashableArea>();
                    if (childWashables.Length > 0)
                    {
                        washable = childWashables[0];
                        Debug.Log($"    从子物体找到 WashableArea: {washable.gameObject.name}");
                    }
                }

                if (washable == null)
                {
                    // 尝试从父物体获取
                    washable = hit.collider.GetComponentInParent<WashableArea>();
                    if (washable != null)
                    {
                        Debug.Log($"    从父物体找到 WashableArea: {washable.gameObject.name}");
                    }
                }

                if (washable != null)
                {
                    Debug.Log($"    找到 WashableArea, 脏污程度: {washable.Dirtiness:P0}, 洗车时间: {washable.RequiredWashTime:F1}秒, 奖励: {washable.WashReward}金币");
                    
                    if (!washable.IsClean)
                    {
                        // 获取顾客 AI
                        CustomerAI customer = washable.CustomerAI;
                        
                        // 检查顾客是否有清洗需求
                        if (!HasWashRequest(customer))
                        {
                            Debug.LogWarning($"    顾客 {customer?.name} 没有清洗需求");
                            GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage("这辆车不需要清洗！", 2f);
                            isAnimating = false;
                            StopWaterEffect();
                            return;
                        }
                        
                        if (currentCustomer == null)
                        {
                            currentCustomer = customer;
                            currentCustomer?.StartService(ServiceType.Wash);
                        }

                        // 记录当前清洗信息
                        currentWashable = washable;

                        // 设置忙碌状态
                        GasNCar.Controller.MobileInputController.Instance?.SetBusy(true, $"正在清洗... ({washable.RequiredWashTime:F1}秒)");

                        // 播放清洗动画（使用根据脏污程度计算的时间）
                        PlayWashAnimation(washable.transform.position, washable.RequiredWashTime);

                        // 延迟完成清洗（使用根据脏污程度计算的时间）
                        Invoke(nameof(CompleteWash), washable.RequiredWashTime);
                        Debug.Log($"=== 开始清洗动画，时长: {washable.RequiredWashTime:F1}秒 ===");
                        return;
                    }
                    else
                    {
                        Debug.Log($"    已经干净，跳过");
                    }
                }
            }

            // 没有找到 WashableArea
            isAnimating = false;
            StopWaterEffect();
            Debug.Log($"=== 没有找到可清洗的车辆 ===");
        }

        /// <summary>
        /// 完成清洗
        /// </summary>
        private void CompleteWash()
        {
            // 使用记录的 WashableArea 完成清洗
            if (currentWashable != null)
            {
                // 直接设置为干净状态
                currentWashable.SetClean();

                // 通知顾客AI完成服务
                currentCustomer?.CompleteService(ServiceType.Wash);

                // 发放奖励
                int reward = currentWashable.WashReward;
                if (reward > 0 && GameManager.Instance != null)
                {
                    GameManager.Instance.AddMoney(reward);
                    Debug.Log($"清洗完成！获得奖励: {reward}金币");
                    
                    // 显示 UI 提示
                    GasNCar.UI.GameUIManager.Instance?.ShowSuccessMessage($"清洗完成！获得{reward}金币", 2f);
                }
            }

            currentCustomer = null;
            currentWashable = null;

            isAnimating = false;
            StopWaterEffect();

            // 恢复忙碌状态
            GasNCar.Controller.MobileInputController.Instance?.SetBusy(false);
        }

        /// <summary>
        /// 播放清洗动画
        /// </summary>
        private void PlayWashAnimation(Vector3 position, float duration)
        {
            if (washAnimationPrefab != null)
            {
                // 创建动画对象
                GameObject animationObj = Instantiate(washAnimationPrefab, position, Quaternion.identity);
                
                // 设置动画朝向相机
                Camera mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    animationObj.transform.LookAt(mainCamera.transform);
                    animationObj.transform.rotation = Quaternion.LookRotation(mainCamera.transform.forward);
                }

                // 动画结束后销毁（使用根据脏污程度计算的时间）
                Destroy(animationObj, duration);
            }
        }
        #endregion

        #region 需求检查
        /// <summary>
        /// 检查顾客是否有清洗需求
        /// </summary>
        /// <param name="customer">顾客AI</param>
        /// <returns>如果顾客有未完成的清洗请求返回true</returns>
        private bool HasWashRequest(CustomerAI customer)
        {
            if (customer == null || customer.ServiceRequests == null)
            {
                return false;
            }

            // 查找未完成的清洗请求
            foreach (var request in customer.ServiceRequests)
            {
                if (request.serviceType == ServiceType.Wash && !request.isCompleted)
                {
                    return true;
                }
            }

            return false;
        }
        #endregion

        #region 视觉效果
        private void PlayWaterEffect()
        {
            if (waterParticles != null)
            {
                waterParticles.Play();
            }
        }

        private void StopWaterEffect()
        {
            if (waterParticles != null)
            {
                waterParticles.Stop();
            }
        }
        #endregion

        #region 编辑器可视化
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, washRadius);
        }
#endif
        #endregion

        #region IPickupable 接口实现
        public bool CanBePickedUp()
        {
            return !isHeld && !isAnimating;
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
            // 使用海绵时执行清洗
            if (isHeld && !isAnimating)
            {
                PerformWash();
            }
        }
        #endregion
    }
}
