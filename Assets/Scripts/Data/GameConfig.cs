using UnityEngine;

namespace GasNCar.Data
{
    /// <summary>
    /// 游戏配置ScriptableObject
    /// 存储全局游戏参数
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Gas N Car/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("车辆生成配置")]
        [Tooltip("最小生成间隔(秒)")]
        public float minSpawnInterval = 10f;

        [Tooltip("最大生成间隔(秒)")]
        public float maxSpawnInterval = 30f;

        [Tooltip("最大同时存在的车辆数")]
        public int maxVehicles = 5;

        [Tooltip("入口点位置(备用，建议在VehicleSpawner中直接引用场景对象)")]
        public Vector3 spawnPointPosition = new Vector3(-10, 0, 0);

        [Tooltip("出口点位置(备用，建议在VehicleSpawner中直接引用场景对象)")]
        public Vector3 exitPointPosition = new Vector3(10, 0, 0);

        [Header("加油泵配置")]
        [Tooltip("油枪软管关节数")]
        [Range(3, 8)]
        public int hoseJointCount = 5;

        [Tooltip("油枪软管长度")]
        public float hoseLength = 3f;

        [Header("经济配置")]
        [Tooltip("初始金钱")]
        public int startingMoney = 500;

        [Tooltip("初始声誉")]
        public int startingReputation = 50;

        [Tooltip("每升油价")]
        public int pricePerLiter = 10;

        [Tooltip("每升油成本")]
        public int fuelCostPerLiter = 7;

        [Header("顾客配置")]
        [Tooltip("耐心值下降速度(每秒)")]
        public float patienceDecayRate = 1f;

        [Tooltip("服务完成耐心值奖励")]
        public float servicePatienceBonus = 10f;

        [Tooltip("愤怒阈值")]
        public float angerThreshold = 10f;

        [Header("捣乱配置")]
        [Tooltip("油渍持续时间(秒)")]
        public float oilSpillDuration = 60f;

        [Tooltip("偷窃被发现概率")]
        [Range(0f, 1f)]
        public float theftDetectionChance = 0.3f;

        [Header("声誉衰减配置")]
        [Tooltip("每分钟声誉值扣除百分比(0-100)")]
        [Range(0f, 100f)]
        public float reputationDecayPercentPerMinute = 5f;

        [Tooltip("声誉衰减间隔(秒)")]
        public float reputationDecayInterval = 60f;
    }
}
