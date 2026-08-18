using UnityEngine;
using GasNCar.AI;
using GasNCar.Data;
using GasNCar.Core;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 可清洗区域组件
    /// 附加在车辆的各个可清洗部位
    /// </summary>
    public class WashableArea : MonoBehaviour
    {
        #region 序列化字段
        [Tooltip("污渍材质")]
        [SerializeField] private Material dirtyMaterial;

        [Tooltip("干净材质")]
        [SerializeField] private Material cleanMaterial;

        [Tooltip("基础洗车时间（秒）")]
        [SerializeField] private float baseWashTime = 1f;

        [Tooltip("基础洗车奖励（金币）")]
        [SerializeField] private int baseReward = 10;
        #endregion

        #region 私有变量
        [SerializeField] private float cleanProgress;
        private Renderer areaRenderer;
        private CustomerAI customerAI;
        private Material originalMaterial;
        #endregion

        #region 属性
        public bool IsClean => cleanProgress >= 1f;
        public CustomerAI CustomerAI => customerAI;
        public float CleanProgress 
        { 
            get => cleanProgress; 
            set 
            { 
                cleanProgress = Mathf.Clamp01(value); 
                UpdateVisual(); 
            } 
        }

        /// <summary>
        /// 脏污程度 (0=干净, 1=最脏)
        /// </summary>
        public float Dirtiness => 1f - cleanProgress;

        /// <summary>
        /// 当前洗车所需时间（根据脏污程度和时间倍率计算）
        /// </summary>
        public float RequiredWashTime
        {
            get
            {
                float baseTime = baseWashTime * (1f + Dirtiness * 2f);
                // 应用时间倍率（如果管理器存在）
                if (ServiceTimeManager.Instance != null)
                {
                    return ServiceTimeManager.Instance.ApplyMultiplier(baseTime);
                }
                return baseTime;
            }
        }

        /// <summary>
        /// 当前洗车奖励（根据脏污程度计算）
        /// </summary>
        public int WashReward => Mathf.RoundToInt(baseReward * (1f + Dirtiness));
        #endregion

        #region Unity生命周期
        private void Start()
        {
            areaRenderer = GetComponent<Renderer>();
            
            // 如果没有 Renderer，尝试查找父物体的 Renderer
            if (areaRenderer == null)
            {
                areaRenderer = GetComponentInParent<Renderer>();
            }

            customerAI = GetComponentInParent<CustomerAI>();

            // 保存原始材质
            if (areaRenderer != null && areaRenderer.sharedMaterial != null)
            {
                originalMaterial = new Material(areaRenderer.sharedMaterial);
            }

            // 根据顾客需求初始化清洁度
            InitializeCleanProgress();
        }

        private void OnEnable()
        {
            // 重新初始化（用于对象池复用）
            InitializeCleanProgress();
        }
        #endregion

        #region 初始化
        /// <summary>
        /// 根据顾客需求初始化清洁度
        /// </summary>
        private void InitializeCleanProgress()
        {
            if (customerAI != null && customerAI.ServiceRequests != null)
            {
                // 检查是否有清洗需求
                bool hasWashRequest = false;
                foreach (var request in customerAI.ServiceRequests)
                {
                    if (request.serviceType == ServiceType.Wash && !request.isCompleted)
                    {
                        hasWashRequest = true;
                        break;
                    }
                }

                if (hasWashRequest)
                {
                    // 有清洗需求：随机设置脏污程度 [0, 1)
                    cleanProgress = Random.Range(0f, 0.9f);
                    Debug.Log($"车辆需要清洗，脏污程度: {Dirtiness:P0}, 洗车时间: {RequiredWashTime:F1}秒, 奖励: {WashReward}金币");
                }
                else
                {
                    // 没有清洗需求：设置为干净状态
                    cleanProgress = 1f;
                    Debug.Log("车辆不需要清洗");
                }
            }
            else
            {
                // 默认设置为脏状态
                cleanProgress = Random.Range(0f, 0.9f);
            }

            UpdateVisual();
        }
        #endregion

        #region 清洗逻辑
        /// <summary>
        /// 清洗
        /// </summary>
        public void Clean(float amount)
        {
            cleanProgress = Mathf.Clamp01(cleanProgress + amount);
            UpdateVisual();

            // 清洗完成时的提示
            if (cleanProgress >= 1f && customerAI != null)
            {
                Debug.Log($"清洗完成！奖励: {WashReward}金币");
            }
        }

        /// <summary>
        /// 更新视觉效果
        /// </summary>
        private void UpdateVisual()
        {
            if (areaRenderer == null)
                return;

            if (cleanProgress >= 1f)
            {
                // 清洗完成：使用干净材质
                SetCleanMaterial();
            }
            else
            {
                // 未完成：使用脏材质
                SetDirtyMaterial();
            }
        }

        /// <summary>
        /// 设置脏材质
        /// </summary>
        private void SetDirtyMaterial()
        {
            if (dirtyMaterial != null)
            {
                areaRenderer.material = dirtyMaterial;
            }
        }

        /// <summary>
        /// 设置干净材质
        /// </summary>
        private void SetCleanMaterial()
        {
            if (cleanMaterial != null)
            {
                areaRenderer.material = cleanMaterial;
            }
        }

        /// <summary>
        /// 重置为脏状态
        /// </summary>
        public void ResetDirty()
        {
            cleanProgress = 0f;
            UpdateVisual();
        }

        /// <summary>
        /// 设置为干净状态
        /// </summary>
        public void SetClean()
        {
            cleanProgress = 1f;
            UpdateVisual();
        }
        #endregion

        #region 编辑器可视化
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // 显示清洁进度
            Gizmos.color = Color.Lerp(Color.red, Color.green, cleanProgress);
            Gizmos.DrawWireSphere(transform.position, 0.2f);

            // 显示标签
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.3f, 
                $"脏污: {Dirtiness:P0}");
        }
#endif
        #endregion
    }
}
