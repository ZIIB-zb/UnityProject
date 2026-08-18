using UnityEngine;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 工具存放点处理器
    /// 专门处理工具的存放点逻辑，不影响现有的 IPickupable 实现
    /// </summary>
    public class ToolSpawnHandler : MonoBehaviour
    {
        [Header("工具配置")]
        [Tooltip("工具类型")]
        [SerializeField] private ToolType toolType;

        [Tooltip("工具名称")]
        [SerializeField] private string toolName;

        // 存放点引用
        private ToolSpawnPoint spawnPoint;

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
        /// 设置工具信息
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
        /// 放回存放点
        /// </summary>
        public void ReturnToSpawnPoint()
        {
            if (spawnPoint != null && spawnPoint.CanPlaceTool())
            {
                spawnPoint.PlaceTool(gameObject);
            }
        }

        /// <summary>
        /// 从存放点移除
        /// </summary>
        public void RemoveFromSpawnPoint()
        {
            if (spawnPoint != null)
            {
                spawnPoint.RemoveTool();
            }
        }
    }
}
