using UnityEngine;
using System.Collections.Generic;

namespace GasNCar.Data
{
    /// <summary>
    /// 道具类型枚举
    /// </summary>
    public enum ToolType
    {
        GasPump,    // 加油枪
        Sponge,     // 海绵
        Wrench,     // 扳手
        Bat,         // 球棒(捣乱用)
        Tomato    
    }

    /// <summary>
    /// 道具数据ScriptableObject
    /// 存储各种道具的配置信息
    /// </summary>
    [CreateAssetMenu(fileName = "ToolData", menuName = "Gas N Car/Tool Data")]
    public class ToolData : ScriptableObject
    {
        [Header("道具基本信息")]
        [Tooltip("道具类型")]
        public ToolType toolType;

        [Tooltip("道具名称")]
        public string toolName;

        [Tooltip("道具图标")]
        public Sprite icon;

        [Tooltip("道具预制体")]
        public GameObject toolPrefab;

        [Header("交互配置")]
        [Tooltip("交互距离")]
        public float interactionDistance = 2f;

        [Tooltip("交互时间(秒)")]
        public float interactionTime = 2f;

        [Header("加油枪专用配置")]
        [Tooltip("加油速度(升/秒)")]
        public float fuelFlowRate = 5f;

        [Tooltip("溢出惩罚金额")]
        public int overflowPenalty = 50;

        [Header("海绵专用配置")]
        [Tooltip("清洗范围")]
        public float washRadius = 0.5f;

        [Header("扳手专用配置")]
        [Tooltip("修理效率")]
        public float repairEfficiency = 1f;

        [Header("球棒专用配置")]
        [Tooltip("破坏力")]
        public int damageAmount = 25;

        [Tooltip("声誉惩罚")]
        public int reputationPenalty = 10;
    }

}
