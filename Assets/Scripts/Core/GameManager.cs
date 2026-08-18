using UnityEngine;
using System.Collections.Generic;
using GasNCar.Data;

namespace GasNCar.Core
{
    /// <summary>
    /// 游戏管理器
    /// 管理全局游戏状态、金钱、声誉等核心数据
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        #region 单例模式
        public static GameManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            UpdateReputationDecay();
        }
        #endregion

        [Header("游戏配置")]
        [SerializeField] private GameConfig gameConfig;

        [Header("车辆数据库")]
        [SerializeField] private List<VehicleData> vehicleDatabase;

        [Header("道具数据库")]
        [SerializeField] private ToolDatabase toolDatabase;

        // 游戏状态
        private int currentMoney;
        private int currentReputation;
        private bool isGamePaused;
        
        // 声誉衰减计时器
        private float reputationDecayTimer;

        // 当前活跃车辆列表
        private List<GameObject> activeVehicles = new List<GameObject>();

        // 事件系统
        public System.Action<int> OnMoneyChanged;
        public System.Action<int> OnReputationChanged;
        public System.Action OnGamePaused;
        public System.Action OnGameResumed;

        #region 属性访问器
        public int CurrentMoney => currentMoney;
        public int CurrentReputation => currentReputation;
        public bool IsGamePaused => isGamePaused;
        public GameConfig Config => gameConfig;
        public ToolDatabase Tools => toolDatabase;
        #endregion

        private void Start()
        {
            InitializeGame();
        }

        /// <summary>
        /// 初始化游戏
        /// </summary>
        private void InitializeGame()
        {
            // 从PlayerPrefs加载存档，如果没有则使用默认值
            currentMoney = PlayerPrefs.GetInt("Money", gameConfig?.startingMoney ?? 500);
            currentReputation = PlayerPrefs.GetInt("Reputation", gameConfig?.startingReputation ?? 50);

            // 触发初始UI更新
            OnMoneyChanged?.Invoke(currentMoney);
            OnReputationChanged?.Invoke(currentReputation);
        }

        #region 金钱管理
        /// <summary>
        /// 增加金钱
        /// </summary>
        public void AddMoney(int amount)
        {
            currentMoney += amount;
            OnMoneyChanged?.Invoke(currentMoney);
            SaveGame();
            
            // 检查金币是否为0
            if (currentMoney <= 0)
            {
                GameOver(GameOverReason.Bankruptcy);
            }
        }

        /// <summary>
        /// 减少金钱
        /// </summary>
        public bool SpendMoney(int amount)
        {
            if (currentMoney < amount)
                return false;

            currentMoney -= amount;
            OnMoneyChanged?.Invoke(currentMoney);
            SaveGame();
            return true;
        }
        #endregion

        #region 声誉管理
        /// <summary>
        /// 增加声誉
        /// </summary>
        public void AddReputation(int amount)
        {
            currentReputation = Mathf.Clamp(currentReputation + amount, 0, 100);
            OnReputationChanged?.Invoke(currentReputation);
            SaveGame();

            // 检查游戏结束条件
            if (currentReputation <= 0)
            {
                GameOver(GameOverReason.PoliceEviction);
            }
        }

        /// <summary>
        /// 减少声誉
        /// </summary>
        public void ReduceReputation(int amount)
        {
            AddReputation(-amount);
        }

        /// <summary>
        /// 添加100金币（调试方法）
        /// </summary>
        public void Add100Gold()
        {
            AddMoney(100);
        }

        /// <summary>
        /// 添加10声誉值（调试方法）
        /// </summary>
        public void Add10Reputation()
        {
            AddReputation(10);
        }

        /// <summary>
        /// 按钮点击隐藏方法（使用PlayerPrefs保存状态）
        /// </summary>
        public void HideButtonOnClick(GameObject button)
        {
            if (button == null)
                return;

            // 隐藏按钮
            button.SetActive(false);

            // 保存隐藏状态到PlayerPrefs
            PlayerPrefs.SetInt(button.name, 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 检查按钮是否应该隐藏
        /// </summary>
        public bool IsButtonHidden(GameObject button)
        {
            if (button == null)
                return false;

            return PlayerPrefs.GetInt("ButtonHidden_" + button.name, 0) == 1;
        }

        /// <summary>
        /// 更新声誉衰减
        /// </summary>
        public void UpdateReputationDecay()
        {
            if (isGamePaused || gameConfig == null)
                return;

            reputationDecayTimer += Time.deltaTime;

            if (reputationDecayTimer >= gameConfig.reputationDecayInterval)
            {
                reputationDecayTimer = 0;
                
                // 计算衰减量（当前声誉的百分比）
                int decayAmount = Mathf.RoundToInt(currentReputation * (gameConfig.reputationDecayPercentPerMinute / 100f));
                
                if (decayAmount > 0)
                {
                    ReduceReputation(decayAmount);
                    Debug.Log($"声誉衰减: - {decayAmount}");
                    
                    // 显示提示消息
                    GasNCar.UI.GameUIManager.Instance?.ShowWarningMessage($"声誉 - {decayAmount}", 2f);
                }
            }
        }
        #endregion

        #region 车辆管理
        /// <summary>
        /// 注册新车辆
        /// </summary>
        public void RegisterVehicle(GameObject vehicle)
        {
            if (!activeVehicles.Contains(vehicle))
            {
                activeVehicles.Add(vehicle);
            }
        }

        /// <summary>
        /// 注销车辆
        /// </summary>
        public void UnregisterVehicle(GameObject vehicle)
        {
            activeVehicles.Remove(vehicle);
        }

        /// <summary>
        /// 获取当前车辆数量
        /// </summary>
        public int GetActiveVehicleCount()
        {
            return activeVehicles.Count;
        }

        /// <summary>
        /// 获取随机车辆数据
        /// </summary>
        public VehicleData GetRandomVehicleData()
        {
            if (vehicleDatabase == null || vehicleDatabase.Count == 0)
                return null;

            // 使用权重随机选择
            int totalWeight = 0;
            foreach (var data in vehicleDatabase)
            {
                totalWeight += data.spawnWeight;
            }

            int randomValue = Random.Range(0, totalWeight);
            int currentWeight = 0;

            foreach (var data in vehicleDatabase)
            {
                currentWeight += data.spawnWeight;
                if (randomValue < currentWeight)
                {
                    return data;
                }
            }

            return vehicleDatabase[0];
        }
        #endregion

        #region 游戏流程控制
        /// <summary>
        /// 保存游戏
        /// </summary>
        public void SaveGame()
        {
            PlayerPrefs.SetInt("Money", currentMoney);
            PlayerPrefs.SetInt("Reputation", currentReputation);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 游戏结束原因枚举
        /// </summary>
        public enum GameOverReason
        {
            Bankruptcy,      // 破产（金币为0）
            PoliceEviction   // 被警察驱逐（声誉为0）
        }

        /// <summary>
        /// 游戏结束
        /// </summary>
        private void GameOver(GameOverReason reason)
        {
            isGamePaused = true;
            Time.timeScale = 0f;

            switch (reason)
            {
                case GameOverReason.Bankruptcy:
                    Debug.Log("游戏结束! 加油站破产");
                    GasNCar.UI.GameUIManager.Instance?.ShowGameOverPanel("加油站破产", "你的加油站因资金耗尽而倒闭了...", "重新开始");
                    break;
                case GameOverReason.PoliceEviction:
                    Debug.Log("游戏结束! 被警察驱逐");
                    GasNCar.UI.GameUIManager.Instance?.ShowGameOverPanel("被警察驱逐", "你的声誉过低，警察将你驱逐出小镇...", "重新开始");
                    break;
            }
        }

        /// <summary>
        /// 重置游戏
        /// </summary>
        public void ResetGame()
        {
            // 删除保存的存档
            PlayerPrefs.DeleteAll();
            
            // 重置金钱和声誉到初始值
            currentMoney = gameConfig?.startingMoney ?? 500;
            currentReputation = gameConfig?.startingReputation ?? 50;
            
            // 触发UI更新
            OnMoneyChanged?.Invoke(currentMoney);
            OnReputationChanged?.Invoke(currentReputation);
        }

        /// <summary>
        /// 重新开始游戏
        /// </summary>
        public void RestartGame()
        {
            Time.timeScale = 1f;
            isGamePaused = false;
            
            // 重置游戏数据（包括删除保存的存档）
            ResetGame();
            
            // 重新加载当前场景
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
        #endregion

    }
}
