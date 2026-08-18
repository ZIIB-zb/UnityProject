using UnityEngine;
using GasNCar.AI;
using GasNCar.Data;
using GasNCar.Core;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 可修理区域组件
    /// 附加在车辆的各个可修理部位
    /// 每个部位可以独立决定是否需要修理
    /// </summary>
    public class RepairableArea : MonoBehaviour
    {
        #region 序列化字段
        [Tooltip("该部位对应的修理类型")]
        [SerializeField] private RepairPartType partType;

        [Tooltip("基础修理时间（秒）")]
        [SerializeField] private float baseRepairTime = 2f;

        [Tooltip("基础修理奖励（金币）")]
        [SerializeField] private int baseReward = 20;

        [Tooltip("零件名称")]
        [SerializeField] private string partName = "零件";

        [Tooltip("红色发光材质（损坏时显示）")]
        [SerializeField] private Material redGlowMaterial;
        #endregion

        #region 私有变量
        [SerializeField] private bool isRepaired;
        [SerializeField] private float damageLevel;
        private CustomerAI customerAI;
        private Renderer areaRenderer;
        private Material originalMaterial;
        #endregion

        #region 属性
        public bool IsRepaired => isRepaired;
        public CustomerAI CustomerAI => customerAI;
        public RepairPartType PartType => partType;

        /// <summary>
        /// 损坏程度 (0=完好, 1=完全损坏)
        /// </summary>
        public float DamageLevel => damageLevel;

        /// <summary>
        /// 当前修理所需时间（根据损坏程度和时间倍率计算）
        /// </summary>
        public float RequiredRepairTime
        {
            get
            {
                float baseTime = baseRepairTime * (1f + damageLevel * 1.5f);
                // 应用时间倍率（如果管理器存在）
                if (ServiceTimeManager.Instance != null)
                {
                    return ServiceTimeManager.Instance.ApplyMultiplier(baseTime);
                }
                return baseTime;
            }
        }

        /// <summary>
        /// 当前修理奖励（根据损坏程度计算）
        /// </summary>
        public int RepairReward => Mathf.RoundToInt(baseReward * (1f + damageLevel * 0.5f));

        /// <summary>
        /// 零件名称
        /// </summary>
        public string PartName => partName;
        #endregion

        #region Unity生命周期
        private void Start()
        {
            areaRenderer = GetComponent<Renderer>();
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

            InitializeRepairState();
        }

        private void OnEnable()
        {
            InitializeRepairState();
        }
        #endregion

        #region 初始化
        /// <summary>
        /// 根据顾客需求初始化修理状态
        /// 每个部位独立判断是否需要修理
        /// 确保当有维修需求时，至少有一个部位需要修理
        /// </summary>
        private void InitializeRepairState()
        {
            if (customerAI != null && customerAI.ServiceRequests != null)
            {
                // 检查是否有修理需求
                bool hasRepairRequest = HasRepairRequest();
                
                if (hasRepairRequest)
                {
                    // 有修理需求：检查此部位是否在目标列表中
                    bool needsRepair = CheckIfNeedsRepair();
                    
                    if (needsRepair)
                    {
                        // 需要修理：随机设置损坏程度 [0.3, 1.0)
                        damageLevel = Random.Range(0.3f, 1.0f);
                        isRepaired = false;
                       // Debug.Log($"车辆{partName}需要修理，损坏程度: {damageLevel:P0}, 修理时间: {RequiredRepairTime:F1}秒, 奖励: {RepairReward}金币");
                    }
                    else
                    {
                        // 检查是否已经有其他部位需要修理
                        if (HasAnyPartNeedsRepair())
                        {
                            // 其他部位已经需要修理，此部位不需要
                            damageLevel = 0f;
                            isRepaired = true;
                           // Debug.Log($"车辆{partName}不需要修理（已有其他部位需要修理）");
                        }
                        else
                        {
                            // 没有任何部位需要修理，强制此部位需要修理
                            damageLevel = Random.Range(0.3f, 1.0f);
                            isRepaired = false;
                           // Debug.Log($"车辆{partName}强制需要修理（没有其他部位需要修理），损坏程度: {damageLevel:P0}");
                        }
                    }
                }
                else
                {
                    // 没有修理需求：设置为修复状态
                    damageLevel = 0f;
                    isRepaired = true;
                    Debug.Log($"车辆{partName}不需要修理（无修理需求）");
                }
            }
            else
            {
                // 默认设置为未损坏状态
                damageLevel = 0f;
                isRepaired = true;
            }

            UpdateVisual();
        }

        /// <summary>
        /// 检查是否有修理服务需求
        /// </summary>
        private bool HasRepairRequest()
        {
            if (customerAI == null || customerAI.ServiceRequests == null)
                return false;

            foreach (var request in customerAI.ServiceRequests)
            {
                if (request.serviceType == ServiceType.Repair && !request.isCompleted)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 检查此部位是否需要修理
        /// </summary>
        private bool CheckIfNeedsRepair()
        {
            if (customerAI == null || customerAI.ServiceRequests == null)
                return false;

            foreach (var request in customerAI.ServiceRequests)
            {
                // 检查是否是修理服务且未完成
                if (request.serviceType == ServiceType.Repair && !request.isCompleted)
                {
                    // 检查该修理请求是否针对此部位类型
                    RepairServiceRequest repairRequest = request as RepairServiceRequest;
                    if (repairRequest != null)
                    {
                        // 如果指定了具体部位，则只修理指定部位
                        return repairRequest.targetParts.Contains(partType);
                    }
                    else
                    {
                        // 如果没有指定具体部位，则随机决定是否需要修理
                        return Random.value > 0.5f;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 检查是否有其他部位需要修理
        /// </summary>
        private bool HasAnyPartNeedsRepair()
        {
            if (customerAI == null)
                return false;

            // 查找车辆上所有的RepairableArea组件
            RepairableArea[] allAreas = customerAI.GetComponentsInChildren<RepairableArea>();
            
            foreach (var area in allAreas)
            {
                // 跳过自己
                if (area == this)
                    continue;
                
                // 检查是否有需要修理的部位（通过检查是否在修理请求的目标列表中）
                foreach (var request in customerAI.ServiceRequests)
                {
                    if (request.serviceType == ServiceType.Repair && !request.isCompleted)
                    {
                        RepairServiceRequest repairRequest = request as RepairServiceRequest;
                        if (repairRequest != null)
                        {
                            if (repairRequest.targetParts.Contains(area.partType))
                            {
                                return true;
                            }
                        }
                        else
                        {
                            // 如果没有指定具体部位，随机决定
                            if (Random.value > 0.5f)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }
        #endregion

        #region 修理逻辑
        /// <summary>
        /// 设置为修复状态
        /// </summary>
        public void SetRepaired()
        {
            isRepaired = true;
            damageLevel = 0f;
            UpdateVisual();
            Debug.Log($"{partName}修理完成！");
        }

        /// <summary>
        /// 重置为损坏状态
        /// </summary>
        public void ResetBroken()
        {
            isRepaired = false;
            damageLevel = Random.Range(0.3f, 1.0f);
            UpdateVisual();
        }

        /// <summary>
        /// 更新视觉效果
        /// </summary>
        private void UpdateVisual()
        {
            if (areaRenderer == null)
                return;

            if (isRepaired)
            {
                // 已修复：恢复原始材质
                if (originalMaterial != null)
                {
                    areaRenderer.material = originalMaterial;
                }
            }
            else
            {
                // 未修复：显示红色发光材质
                if (redGlowMaterial != null)
                {
                    areaRenderer.material = redGlowMaterial;
                }
            }
        }
        #endregion

        #region 编辑器可视化
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // 显示修理状态
            Gizmos.color = isRepaired ? Color.green : Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.2f);

            // 显示标签
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.3f, 
                $"{partName}\n类型: {partType}\n损坏: {damageLevel:P0}");
        }
#endif
        #endregion
    }

    /// <summary>
    /// 修理部位类型枚举
    /// </summary>
    public enum RepairPartType
    {
        Tire,       // 轮胎
        Window,     // 玻璃
    }

    /// <summary>
    /// 修理服务请求（扩展自ServiceRequest）
    /// 支持指定具体需要修理的部位
    /// </summary>
    [System.Serializable]
    public class RepairServiceRequest : ServiceRequest
    {
        public System.Collections.Generic.List<RepairPartType> targetParts;

        public RepairServiceRequest() : base(ServiceType.Repair)
        {
            targetParts = new System.Collections.Generic.List<RepairPartType>();
        }

        public RepairServiceRequest(System.Collections.Generic.List<RepairPartType> parts) : base(ServiceType.Repair)
        {
            targetParts = parts;
        }
    }
}