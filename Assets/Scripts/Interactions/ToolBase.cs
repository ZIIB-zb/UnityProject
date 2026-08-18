using UnityEngine;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 工具类型枚举
    /// </summary>
    public enum ToolType
    {
        GasPump,    // 加油枪
        Sponge,     // 海绵
        Wrench,     // 扳手
        Bat,        // 球棒(捣乱用)
        Tomato      // 西红柿
    }

    /// <summary>
    /// 工具基础类
    /// 提供工具的基本功能和存放点管理
    /// </summary>
    public abstract class ToolBase : MonoBehaviour, GasNCar.Controller.IPickupable
    {
        [Header("工具基础配置")]
        [Tooltip("工具类型")]
        [SerializeField] protected ToolType toolType;

        [Tooltip("工具名称")]
        [SerializeField] protected string toolName;

        [Header("手持配置")]
        [Tooltip("手持位置偏移（相对于手）")]
        [SerializeField] protected Vector3 holdOffset = new Vector3(0.1f, -0.1f, 0.2f);

        [Tooltip("手持旋转偏移")]
        [SerializeField] protected Vector3 holdRotation = new Vector3(0f, 0f, 0f);

        // 存放点引用
        protected ToolSpawnPoint spawnPoint;

        // 是否被持有
        protected bool isHeld = false;

        // 原始父对象（拾取前）
        protected Transform originalParent;

        // 原始位置和旋转（拾取前）
        protected Vector3 originalPosition;
        protected Quaternion originalRotation;

        /// <summary>
        /// 获取工具类型
        /// </summary>
        public ToolType ToolType => toolType;

        /// <summary>
        /// 获取工具名称
        /// </summary>
        public string ToolName => toolName;

        /// <summary>
        /// 获取存放点
        /// </summary>
        public ToolSpawnPoint SpawnPoint => spawnPoint;

        /// <summary>
        /// 是否被持有
        /// </summary>
        public bool IsHeld => isHeld;

        /// <summary>
        /// 获取手持位置偏移
        /// </summary>
        public Vector3 HoldOffset => holdOffset;

        /// <summary>
        /// 获取手持旋转偏移
        /// </summary>
        public Vector3 HoldRotation => holdRotation;

        /// <summary>
        /// 设置工具信息（用于动态添加组件）
        /// </summary>
        public void SetToolInfo(ToolType type, string name)
        {
            toolType = type;
            toolName = name;
        }

        /// <summary>
        /// 设置存放点
        /// </summary>
        public void SetSpawnPoint(ToolSpawnPoint point)
        {
            spawnPoint = point;
        }

        /// <summary>
        /// 是否可以被拾取
        /// </summary>
        public virtual bool CanBePickedUp()
        {
            return !isHeld;
        }

        /// <summary>
        /// 被拾取时调用
        /// </summary>
        public virtual void OnPickedUp(Transform holder)
        {
            isHeld = true;

            // 保存原始状态
            originalParent = transform.parent;
            originalPosition = transform.position;
            originalRotation = transform.rotation;

            // 从存放点移除引用
            if (spawnPoint != null)
            {
                spawnPoint.RemoveTool();
            }

            // 设置父对象
            transform.SetParent(holder);

            Debug.Log($"工具 {toolName} 被拾取");
        }

        /// <summary>
        /// 被放下时调用
        /// </summary>
        public virtual void OnDropped()
        {
            isHeld = false;

            // 如果有存放点且存放点为空，尝试放回存放点
            if (spawnPoint != null && spawnPoint.CanPlaceTool())
            {
                spawnPoint.PlaceTool(gameObject);
            }
            else
            {
                // 否则保持当前状态（自由掉落）
                Debug.Log($"工具 {toolName} 被放下");
            }
        }

        /// <summary>
        /// 被使用时调用
        /// </summary>
        public virtual void OnUsed()
        {
            // 默认实现：不做任何事情
            // 子类可以重写此方法
        }

        /// <summary>
        /// 放回存放点
        /// </summary>
        public virtual void ReturnToSpawnPoint()
        {
            if (spawnPoint != null && spawnPoint.CanPlaceTool())
            {
                spawnPoint.PlaceTool(gameObject);
                isHeld = false;
            }
        }
    }
}
