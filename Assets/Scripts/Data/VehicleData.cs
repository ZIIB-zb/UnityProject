using UnityEngine;
using System.Collections.Generic;

namespace GasNCar.Data
{
    /// <summary>
    /// 服务类型枚举
    /// </summary>
    public enum ServiceType
    {
        Refuel,     // 加油
        Wash,       // 清洗
        Repair      // 修理
    }

    /// <summary>
    /// 车辆数据ScriptableObject
    /// 存储不同车型的配置信息
    /// </summary>
    [CreateAssetMenu(fileName = "VehicleData", menuName = "Gas N Car/Vehicle Data")]
    public class VehicleData : ScriptableObject
    {
        [Header("车辆基本信息")]
        [Tooltip("车辆名称")]
        public string vehicleName;

        [Tooltip("车辆预制体")]
        public GameObject vehiclePrefab;

        [Tooltip("车辆稀有度权重(越高越常见)")]
        [Range(1, 100)]
        public int spawnWeight = 50;

        [Header("油箱配置")]
        [Tooltip("油箱容量(升)")]
        public float fuelTankCapacity = 50f;


        [Header("修理配置")]
        [Tooltip("可修理的零件列表")]
        public List<RepairablePart> repairableParts = new List<RepairablePart>();

        [Header("奖励配置")]
        [Tooltip("基础服务奖励")]
        public int baseServiceReward = 100;

        [Tooltip("耐心值上限")]
        public float maxPatience = 100f;
    }

    /// <summary>
    /// 可修理零件配置
    /// </summary>
    [System.Serializable]
    public class RepairablePart
    {
        public string partName;
        public Transform partTransform;
        public int repairReward = 50;
        public float repairTime = 3f;
    }
}
