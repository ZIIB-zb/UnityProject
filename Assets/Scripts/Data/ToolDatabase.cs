using UnityEngine;
using System.Collections.Generic;

namespace GasNCar.Data
{
    /// <summary>
    /// 道具数据库
    /// 存储所有道具的引用
    /// </summary>
    [CreateAssetMenu(fileName = "ToolDatabase", menuName = "Gas N Car/Tool Database")]
    public class ToolDatabase : ScriptableObject
    {
        public List<ToolData> tools = new List<ToolData>();

        /// <summary>
        /// 根据类型获取道具数据
        /// </summary>
        public ToolData GetToolData(ToolType type)
        {
            return tools.Find(t => t.toolType == type);
        }
    }
}
