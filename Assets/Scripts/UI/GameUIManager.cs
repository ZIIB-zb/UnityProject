using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GasNCar.Core;
using GasNCar.AI;
using GasNCar.Data;
using UnityEngine.SceneManagement;

namespace GasNCar.UI
{
    /// <summary>
    /// 游戏UI管理器
    /// 管理顶部状态栏、底部道具栏、右侧任务提示
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        #region 单例模式
        public static GameUIManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        #endregion

        #region 序列化字段 - 顶部状态栏
        [Header("顶部状态栏")]
        [Tooltip("金钱显示文本")]
        [SerializeField] private Text moneyText;

        [Tooltip("声誉显示文本")]
        [SerializeField] private Text reputationText;

        #endregion

        #region 序列化字段 - 顾客耐心值
        [Header("顾客耐心值")]
        [Tooltip("耐心值UI组件")]
        [SerializeField] private CustomerPatienceUI patienceUI;
        #endregion

        #region 序列化字段 - 服务进度
        [Header("服务进度")]
        [Tooltip("加油进度条")]
        [SerializeField] private Slider refuelProgressBar;

        [Tooltip("加油进度文本")]
        [SerializeField] private Text refuelProgressText;
        #endregion

        #region 序列化字段 - 消息提示
        [Header("消息提示")]
        [Tooltip("消息提示面板")]
        [SerializeField] private GameObject messagePanel;

        [Tooltip("消息文本")]
        [SerializeField] private Text messageText;

        [Tooltip("消息背景图片")]
        [SerializeField] private Image messageBackground;

        [Tooltip("成功消息颜色")]
        [SerializeField] private Color successColor = new Color(0.2f, 0.6f, 0.2f, 0.9f);

        [Tooltip("警告消息颜色")]
        [SerializeField] private Color warningColor = new Color(0.8f, 0.6f, 0.2f, 0.9f);

        [Tooltip("错误消息颜色")]
        [SerializeField] private Color errorColor = new Color(0.8f, 0.2f, 0.2f, 0.9f);
        #endregion

        #region 序列化字段 - 暂停功能
        [Header("暂停功能栏")]
        [Tooltip("暂停按钮")]
        [SerializeField] private Button PauseButton;

        [Tooltip("暂停界面")]
        [SerializeField] private GameObject PausePanel;

        [Tooltip("继续游戏")]
        [SerializeField] private Button ContinueButton;

        [Tooltip("退出游戏")]
        [SerializeField] private Button QuitButton;
        #endregion

        #region 序列化字段 - 游戏结束功能
        [Header("游戏结束面板")]
        [Tooltip("游戏结束面板")]
        [SerializeField] private GameObject gameOverPanel;

        [Tooltip("游戏结束标题")]
        [SerializeField] private Text gameOverTitle;

        [Tooltip("游戏结束描述")]
        [SerializeField] private Text gameOverDescription;

        [Tooltip("重新开始按钮")]
        [SerializeField] private Button restartButton;
        #endregion

        #region 序列化字段 - 加速功能
        [Header("加速功能")]
        [Tooltip("加速按钮")]
        [SerializeField] private Button speedUpButton;

        [Tooltip("加速状态文本")]
        [SerializeField] private Text speedUpText;

        #endregion

        #region 私有变量
        private GameManager gameManager;
       // private MobileTouchController touchController;
        private System.Collections.Generic.List<GameObject> taskItems = new System.Collections.Generic.List<GameObject>();
        private float messageTimer;
        
        // 消息队列
        private System.Collections.Generic.Queue<MessageItem> messageQueue = new System.Collections.Generic.Queue<MessageItem>();
        private bool isShowingMessage = false;
        
        /// <summary>
        /// 消息项结构
        /// </summary>
        private struct MessageItem
        {
            public string message;
            public float duration;
            public MessageType messageType;
            
            public MessageItem(string msg, float dur, MessageType type)
            {
                message = msg;
                duration = dur;
                messageType = type;
            }
        }
        #endregion

        #region Unity生命周期
        private void Start()
        {
            gameManager = GameManager.Instance;
            //touchController = FindObjectOfType<MobileTouchController>();

            // 订阅事件
            SubscribeEvents();

            // 初始化UI
            InitializeUI();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }
        #endregion

        private void Update()
        {
            // 更新消息提示计时器
            if (messageTimer > 0)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0)
                {
                    HideMessage();
                }
            }
        }

        #region 事件订阅
        private void SubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnMoneyChanged += UpdateMoneyDisplay;
                gameManager.OnReputationChanged += UpdateReputationDisplay;
            }
        }

        private void UnsubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnMoneyChanged -= UpdateMoneyDisplay;
                gameManager.OnReputationChanged -= UpdateReputationDisplay;
            }
        }
        #endregion

        #region 初始化
        private void InitializeUI()
        {
            // 初始化金钱和声誉显示
            if (gameManager != null)
            {
                UpdateMoneyDisplay(gameManager.CurrentMoney);
                UpdateReputationDisplay(gameManager.CurrentReputation);
            }

            // 初始化加速按钮
            InitializeSpeedUpButton();

            // 初始化游戏结束面板
            InitializeGameOverPanel();
        }

        /// <summary>
        /// 初始化游戏结束面板
        /// </summary>
        private void InitializeGameOverPanel()
        {
            // 默认隐藏游戏结束面板
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            // 绑定重新开始按钮事件
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartButtonClicked);
            }
        }

        /// <summary>
        /// 初始化加速按钮
        /// </summary>
        private void InitializeSpeedUpButton()
        {
            if (speedUpButton != null)
            {
                speedUpButton.onClick.AddListener(OnSpeedUpButtonClicked);
                UpdateSpeedUpButtonUI(false);
            }
        }
        #endregion

        #region 顶部状态栏更新
        /// <summary>
        /// 更新金钱显示
        /// </summary>
        private void UpdateMoneyDisplay(int amount)
        {
            if (moneyText != null)
            {
                moneyText.text = $"金币：${amount:N0}";
            }
        }

        /// <summary>
        /// 更新声誉显示
        /// </summary>
        private void UpdateReputationDisplay(int reputation)
        {
            if (reputationText != null)
            {
                reputationText.text = $"声誉值：{reputation}%";
            }
        }
        #endregion

        #region 顾客耐心值更新
        /// <summary>
        /// 设置当前顾客（用于显示耐心值倒计时）
        /// </summary>
        public void SetCurrentCustomer(CustomerAI customer)
        {
            if (patienceUI != null)
            {
                patienceUI.SetCustomer(customer);
            }
        }

        /// <summary>
        /// 清除当前顾客
        /// </summary>
        public void ClearCurrentCustomer()
        {
            if (patienceUI != null)
            {
                patienceUI.ClearCustomer();
            }
        }
        #endregion

        #region 服务进度更新
        /// <summary>
        /// 更新加油进度
        /// </summary>
        public void UpdateRefuelProgress(float current, float max)
        {
            if (refuelProgressBar != null)
            {
                refuelProgressBar.value = current / max;
            }

            if (refuelProgressText != null)
            {
                refuelProgressText.text = $"{current:F1}L / {max:F1}L";
            }
        }

        /// <summary>
        /// 显示/隐藏加油进度
        /// </summary>
        public void ShowRefuelProgress(bool show)
        {
            if (refuelProgressBar != null)
            {
                refuelProgressBar.gameObject.SetActive(show);
            }
        }
        #endregion

        #region 提示消息
        /// <summary>
        /// 显示提示消息（成功）
        /// </summary>
        public void ShowMessage(string message, float duration = 2f)
        {
            ShowMessage(message, duration, MessageType.Info);
        }

        /// <summary>
        /// 显示提示消息（指定类型）
        /// </summary>
        public void ShowMessage(string message, float duration, MessageType messageType)
        {
            Debug.Log($"[UI提示] {message}");

            // 如果消息面板未设置，直接返回
            if (messagePanel == null || messageText == null)
            {
                Debug.LogWarning("GameUIManager: messagePanel 或 messageText 未赋值！");
                return;
            }

            // 将消息加入队列
            messageQueue.Enqueue(new MessageItem(message, duration, messageType));
            
            // 如果当前没有显示消息，立即显示
            if (!isShowingMessage)
            {
                ShowNextMessage();
            }
        }

        /// <summary>
        /// 显示队列中的下一条消息
        /// </summary>
        private void ShowNextMessage()
        {
            if (messageQueue.Count > 0)
            {
                isShowingMessage = true;
                MessageItem item = messageQueue.Dequeue();
                
                messageText.text = item.message;
                
                // 设置颜色
                if (messageBackground != null)
                {
                    switch (item.messageType)
                    {
                        case MessageType.Success:
                            messageBackground.color = successColor;
                            break;
                        case MessageType.Warning:
                            messageBackground.color = warningColor;
                            break;
                        case MessageType.Error:
                            messageBackground.color = errorColor;
                            break;
                        default:
                            messageBackground.color = successColor;
                            break;
                    }
                }

                messageTimer = item.duration;
                messagePanel.SetActive(true);
            }
            else
            {
                isShowingMessage = false;
            }
        }

        /// <summary>
        /// 显示成功消息
        /// </summary>
        public void ShowSuccessMessage(string message, float duration = 2f)
        {
            ShowMessage(message, duration, MessageType.Success);
        }

        /// <summary>
        /// 显示警告消息
        /// </summary>
        public void ShowWarningMessage(string message, float duration = 2f)
        {
            ShowMessage(message, duration, MessageType.Warning);
        }

        /// <summary>
        /// 显示错误消息
        /// </summary>
        public void ShowErrorMessage(string message, float duration = 3f)
        {
            ShowMessage(message, duration, MessageType.Error);
        }

        /// <summary>
        /// 隐藏消息
        /// </summary>
        private void HideMessage()
        {
            if (messagePanel != null)
            {
                messagePanel.SetActive(false);
            }
            
            // 显示队列中的下一条消息
            ShowNextMessage();
        }

        /// <summary>
        /// 消息类型
        /// </summary>
        public enum MessageType
        {
            Info,
            Success,
            Warning,
            Error
        }
        #endregion

        #region 游戏结束功能
        /// <summary>
        /// 显示游戏结束面板
        /// </summary>
        /// <param name="title">标题</param>
        /// <param name="description">描述</param>
        /// <param name="buttonText">按钮文本</param>
        public void ShowGameOverPanel(string title, string description, string buttonText)
        {
            if (gameOverPanel != null)
            {
                // 设置标题和描述
                if (gameOverTitle != null)
                {
                    gameOverTitle.text = title;
                }
                if (gameOverDescription != null)
                {
                    gameOverDescription.text = description;
                }
                if (restartButton != null && restartButton.GetComponentInChildren<Text>() != null)
                {
                    restartButton.GetComponentInChildren<Text>().text = buttonText;
                }

                // 显示面板
                gameOverPanel.SetActive(true);
                AdvertisingSystem.ADShowPop();
            }
        }

        /// <summary>
        /// 重新开始按钮点击事件
        /// </summary>
        public void OnRestartButtonClicked()
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            // 调用 GameManager 的重新开始方法
            GasNCar.Core.GameManager.Instance?.RestartGame();
        }
        #endregion

        #region 暂停功能

        public void PauseGame()
        {
            Time.timeScale = 0f;
            PausePanel.SetActive(true);
        }

        public void ContinueGame()
        {
            Time.timeScale = 1f;
            PausePanel.SetActive(false);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(0);
        }

        #endregion

        #region 加速功能
        private bool isSpeedUpActive = false;

        /// <summary>
        /// 加速按钮点击事件
        /// </summary>
        public void OnSpeedUpButtonClicked()
        {
            isSpeedUpActive = !isSpeedUpActive;

            // 设置服务时间倍率（确保管理器存在）
            ServiceTimeManager.GetOrCreate().SetTimeMultiplier(isSpeedUpActive ? 0.5f : 1f);

            // 更新按钮UI
            UpdateSpeedUpButtonUI(isSpeedUpActive);

            // 显示提示消息
            if (isSpeedUpActive)
            {
                ShowSuccessMessage("服务时间减半！", 1.5f);
            }
            else
            {
                ShowSuccessMessage("恢复正常速度", 1.5f);
            }
        }

        /// <summary>
        /// 更新加速按钮UI
        /// </summary>
        /// <param name="isActive">是否激活</param>
        private void UpdateSpeedUpButtonUI(bool isActive)
        {
            // 更新文本
            if (speedUpText != null)
            {
                speedUpText.text = isActive ? "2x" : "1x";
            }
        }
        #endregion
    }
}
