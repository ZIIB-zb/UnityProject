using UnityEngine;
using GasNCar.Data;
using GasNCar.AI;
using GasNCar.Core;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 扳手修理交互脚本
    /// 玩家拿着扳手对着需要修理的车点击使用，播放动画后完成修理
    /// </summary>
    public class Wrench : MonoBehaviour, IInteractable, GasNCar.Controller.IPickupable
    {
        #region 序列化字段
        [Header("修理配置")]
        [Tooltip("修理检测范围")]
        [SerializeField] private float repairRadius = 2f;

        [Tooltip("射线检测距离")]
        [SerializeField] private float raycastDistance = 5f;

        [Tooltip("车辆层（用于射线检测过滤）")]
        [SerializeField] private LayerMask vehicleLayer;

        [Header("视觉反馈")]
        [Tooltip("修理动画预制体")]
        [SerializeField] private GameObject repairAnimationPrefab;

        [Tooltip("修理粒子效果")]
        [SerializeField] private ParticleSystem repairParticles;

        [Header("音效配置")]
        [Tooltip("修理音效")]
        [SerializeField] private AudioClip repairSound;

        [Tooltip("音频管理")]
        [SerializeField] private AudioSource audioSource;

        [Header("检测配置")]
        [Tooltip("修理部位的 Layer（用于射线检测过滤）")]
        [SerializeField] private LayerMask repairLayer;
        #endregion

        #region 私有变量
        private bool isHeld;
        private bool isAnimating;
        private CustomerAI currentCustomer;
        private RepairableArea currentRepairable;
        #endregion

        #region 属性
        public bool IsInteractable => !isHeld && !isAnimating;
        #endregion

        #region 交互接口实现
        public void OnInteract(GameObject player)
        {
            if (isHeld)
                return;

            isHeld = true;
            Debug.Log("扳手已拾取");
        }

        public void Release()
        {
            isHeld = false;
            isAnimating = false;
            StopRepairEffect();
            StopRepairSound();
            currentCustomer = null;
            currentRepairable = null;
            Debug.Log("扳手已放下");
        }
        #endregion

        #region 修理逻辑
        /// <summary>
        /// 执行修理 - 玩家拿着扳手点击使用
        /// 优先检测准心指向的部位
        /// </summary>
        public void PerformRepair()
        {
            if (!isHeld || isAnimating)
                return;

            isAnimating = true;
            PlayRepairEffect();
            PlayRepairSound();

            // 使用射线检测准心指向的部位
            RepairableArea targetArea = FindTargetAreaByRaycast();       
            
            // 如果射线检测没找到，回退到球形检测
            if (targetArea == null)
            {
                Debug.Log("zh:射线检测未找到");
                //targetArea = FindTargetAreaBySphere();
            }


            if (targetArea != null && !targetArea.IsRepaired)
            {
                CustomerAI customer = targetArea.CustomerAI;
                
                // 检查顾客是否有修理需求
                if (!HasRepairRequest(customer))
                {
                    Debug.LogWarning($"顾客 {customer?.name} 没有修理需求");
                    GasNCar.UI.GameUIManager.Instance?.ShowErrorMessage("这辆车不需要修理！", 2f);
                    isAnimating = false;
                    StopRepairEffect();
                    StopRepairSound();
                    return;
                }
                
                currentCustomer = customer;
                currentRepairable = targetArea;

                // 开始服务
                currentCustomer?.StartService(ServiceType.Repair);

                // 设置忙碌状态
                GasNCar.Controller.MobileInputController.Instance?.SetBusy(true, $"正在修理{targetArea.PartName}... ({targetArea.RequiredRepairTime:F1}秒)");

                // 播放修理动画（使用根据损坏程度计算的时间）
                PlayRepairAnimation(targetArea.transform.position, targetArea.RequiredRepairTime);

                // 延迟完成修理（使用根据损坏程度计算的时间）
                Invoke(nameof(CompleteRepair), targetArea.RequiredRepairTime);
                Debug.Log($"开始修理{targetArea.PartName}，时长: {targetArea.RequiredRepairTime:F1}秒");
            }
            else
            {
                // 没有找到可修理的零件
                isAnimating = false;
                StopRepairEffect();
                StopRepairSound();
                Debug.Log("没有找到需要修理的车辆");
            }
        }


        /// <summary>
        /// 使用球形检测查找可修理部位（备用）
        /// </summary>
        private RepairableArea FindTargetAreaBySphere()
        {
            // 检测范围内的所有碰撞体
            Collider[] allHits = Physics.OverlapSphere(transform.position, repairRadius);
            
            Debug.Log($"zh:球形检测找到 {allHits.Length} 个碰撞体");

            RepairableArea closestArea = null;
            float closestDistance = float.MaxValue;

            foreach (var hit in allHits)
            {
                // 查找 RepairableArea
                RepairableArea repairable = hit.GetComponent<RepairableArea>();
                if (repairable == null)
                    repairable = hit.GetComponentInChildren<RepairableArea>();
                if (repairable == null)
                    repairable = hit.GetComponentInParent<RepairableArea>();

                if (repairable != null && !repairable.IsRepaired)
                {
                    // 计算距离，选择最近的
                    float distance = Vector3.Distance(transform.position, repairable.transform.position);
                    Debug.Log($"zh:球形检测找到可修理部位: {repairable.PartName}, 距离: {distance:F2}米");
                    
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        closestArea = repairable;
                    }
                }
            }

            if (closestArea != null)
            {
                Debug.Log($"zh:选择最近的部位: {closestArea.PartName}");
            }
            else
            {
                Debug.Log("zh:球形检测也没有找到可修理的部位");
            }

            return closestArea;
        }

        /// <summary>
        /// 使用射线检测查找可修理部位（优先使用）
        /// </summary>
        private RepairableArea FindTargetAreaByRaycast()
        {
            Debug.Log($"=== 开始射线检测 ===");

            // 获取主相机
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.Log("zh:未找到主相机，使用球形检测");
                return FindTargetAreaBySphere();
            }

            // 从相机发出射线（穿过准心位置）
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            // 获取所有命中的对象（按距离排序）
            RaycastHit[] allHits = Physics.RaycastAll(ray, repairRadius);
            
            // 按距离排序（最近的在前）
            System.Array.Sort(allHits, (a, b) => a.distance.CompareTo(b.distance));

            Debug.Log($"zh:射线检测命中 {allHits.Length} 个物体");

            foreach (var hit in allHits)
            {
                Debug.Log($"zh:  - {hit.collider.gameObject.name}, 距离: {hit.distance:F2}米");

                // 查找 RepairableArea
                RepairableArea repairable = hit.collider.GetComponent<RepairableArea>();
                if (repairable == null)
                    repairable = hit.collider.GetComponentInChildren<RepairableArea>();
                if (repairable == null)
                    repairable = hit.collider.GetComponentInParent<RepairableArea>();

                if (repairable != null)
                {
                    if (!repairable.IsRepaired)
                    {
                        Debug.Log($"zh:找到可修理部位: {repairable.PartName}");
                        return repairable;
                    }
                    else
                    {
                        Debug.Log($"zh:{repairable.PartName}已经修好，继续查找");
                    }
                }
                else
                {
                    Debug.Log($"zh:{hit.collider.gameObject.name}没有 RepairableArea 组件");
                }
            }

            Debug.Log("zh:射线检测未找到可修理部位");
            return null;
        }

        /// <summary>
        /// 播放修理动画
        /// </summary>
        private void PlayRepairAnimation(Vector3 position, float duration)
        {
            if (repairAnimationPrefab != null)
            {
                // 创建动画对象
                GameObject animationObj = Instantiate(repairAnimationPrefab, position, Quaternion.identity);
                
                // 设置动画朝向相机
                Camera mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    animationObj.transform.LookAt(mainCamera.transform);
                    animationObj.transform.rotation = Quaternion.LookRotation(mainCamera.transform.forward);
                }

                // 动画结束后销毁
                Destroy(animationObj, duration);
            }
        }

        /// <summary>
        /// 完成修理
        /// </summary>
        private void CompleteRepair()
        {
            if (currentRepairable != null)
            {
                // 设置为修复状态
                currentRepairable.SetRepaired();

                // 发放奖励
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddMoney(currentRepairable.RepairReward);
                    Debug.Log($"{currentRepairable.PartName}修理完成！获得奖励: {currentRepairable.RepairReward}金币");
                    
                    // 显示 UI 提示
                    GasNCar.UI.GameUIManager.Instance?.ShowSuccessMessage($"{currentRepairable.PartName}修理完成！获得{currentRepairable.RepairReward}金币", 2f);
                }

                // 检查是否所有需要修理的部位都已完成
                if (currentCustomer != null && AreAllRepairPartsCompleted(currentCustomer))
                {
                    // 所有修理部位都完成了，才标记修理服务完成
                    currentCustomer.CompleteService(ServiceType.Repair);
                    Debug.Log("所有修理部位都已完成，修理服务完成");
                }
                else
                {
                    Debug.Log("还有其他部位需要修理，继续等待");
                }
            }

            // 重置状态
            currentCustomer = null;
            currentRepairable = null;
            isAnimating = false;
            StopRepairEffect();
            StopRepairSound();

            // 恢复忙碌状态
            GasNCar.Controller.MobileInputController.Instance?.SetBusy(false);
        }

        /// <summary>
        /// 检查顾客是否有修理需求
        /// </summary>
        /// <param name="customer">顾客AI</param>
        /// <returns>如果顾客有未完成的修理请求返回true</returns>
        private bool HasRepairRequest(CustomerAI customer)
        {
            if (customer == null || customer.ServiceRequests == null)
            {
                return false;
            }

            // 查找未完成的修理请求
            foreach (var request in customer.ServiceRequests)
            {
                if (request.serviceType == ServiceType.Repair && !request.isCompleted)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 检查是否所有需要修理的部位都已完成
        /// </summary>
        private bool AreAllRepairPartsCompleted(CustomerAI customer)
        {
            if (customer == null || customer.ServiceRequests == null)
            {
                Debug.Log("zh:顾客或服务请求为空，判定为完成");
                return true;
            }

            // 查找修理服务请求
            RepairServiceRequest repairRequest = null;
            foreach (var request in customer.ServiceRequests)
            {
                if (request.serviceType == ServiceType.Repair && !request.isCompleted)
                {
                    repairRequest = request as RepairServiceRequest;
                    break;
                }
            }

            if (repairRequest == null)
            {
                Debug.Log("zh:未找到未完成的修理服务请求");
                return true;
            }

            // 输出目标部位列表
            string targetPartsStr = "[" + string.Join(", ", repairRequest.targetParts) + "]";
            Debug.Log($"zh:修理请求目标部位: {targetPartsStr}");

            // 获取所有可修理部位
            RepairableArea[] allAreas = customer.GetComponentsInChildren<RepairableArea>();
            Debug.Log($"zh:找到 {allAreas.Length} 个可修理部位");
            foreach (var area in allAreas)
            {
                Debug.Log($"zh:部位: {area.PartName}, 类型: {area.PartType}, 是否已修复: {area.IsRepaired}");
            }

            // 检查车辆上实际存在的且需要修理的部位是否都已修复
            foreach (var area in allAreas)
            {
                // 只检查那些在修理请求目标列表中的部位
                if (repairRequest.targetParts.Contains(area.PartType))
                {
                    if (!area.IsRepaired)
                    {
                        Debug.Log($"zh:部位 {area.PartName}({area.PartType}) 还未修复");
                        return false;
                    }
                    else
                    {
                        Debug.Log($"zh:部位 {area.PartName}({area.PartType}) 已修复");
                    }
                }
            }

            Debug.Log("zh:所有需要修理的部位都已修复");
            return true;
        }
        #endregion

        #region 视觉效果
        private void PlayRepairEffect()
        {
            if (repairParticles != null)
            {
                repairParticles.Play();
            }
        }

        private void StopRepairEffect()
        {
            if (repairParticles != null)
            {
                repairParticles.Stop();
            }
        }
        #endregion

        #region 音效
        private void PlayRepairSound()
        {
            if (audioSource != null && repairSound != null)
            {
                audioSource.clip = repairSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        private void StopRepairSound()
        {
            if (audioSource != null)
            {
                audioSource.Stop();
            }
        }
        #endregion

        #region 编辑器可视化
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, repairRadius);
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
            // 使用扳手时执行修理
            if (isHeld && !isAnimating)
            {
                PerformRepair();
            }
        }
        #endregion
    }
}