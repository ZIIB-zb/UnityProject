using UnityEngine;
using UnityEngine.UI;

namespace GasNCar.Core
{
    /// <summary>
    /// 服务时间管理器
    /// 管理所有服务的时间倍率
    /// </summary>
    public class ServiceTimeManager : MonoBehaviour
    {
        #region 单例模式
        public static ServiceTimeManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        /// <summary>
        /// 获取或创建实例（如果不存在则自动创建）
        /// </summary>
        public static ServiceTimeManager GetOrCreate()
        {
            if (Instance == null)
            {
                GameObject go = new GameObject("ServiceTimeManager");
                Instance = go.AddComponent<ServiceTimeManager>();
                Debug.Log("ServiceTimeManager 自动创建");
            }
            return Instance;
        }
        #endregion

        #region 序列化字段
        [Header("时间倍率配置")]
        [Tooltip("当前服务时间倍率（1.0=正常，0.5=减半）")]
        [SerializeField] [Range(0.1f, 2f)] private float timeMultiplier = 1f;

        [Tooltip("最小时间倍率")]
        [SerializeField] private float minMultiplier = 0.25f;

        [Tooltip("最大时间倍率")]
        [SerializeField] private float maxMultiplier = 2f;

        [Header("UI引用")]
        [Tooltip("加速按钮")]
        [SerializeField] private Button speedUpButton;

        [Tooltip("倍率显示文本")]
        [SerializeField] private UnityEngine.UI.Text multiplierText;

        [Tooltip("按钮激活时的颜色")]
        [SerializeField] private Color activeColor = new Color(0.2f, 0.8f, 0.2f);

        [Tooltip("按钮默认颜色")]
        [SerializeField] private Color defaultColor = new Color(0.6f, 0.6f, 0.6f);
        #endregion

        #region 属性
        /// <summary>
        /// 当前服务时间倍率
        /// </summary>
        public float TimeMultiplier => timeMultiplier;

        /// <summary>
        /// 是否处于加速状态
        /// </summary>
        public bool IsSpeedUp => timeMultiplier < 1f;
        #endregion

        #region Unity生命周期
        private void Start()
        {
            // 绑定按钮事件
            if (speedUpButton != null)
            {
                speedUpButton.onClick.AddListener(OnSpeedUpButtonClicked);
            }

            UpdateUI();
        }

        private void OnDestroy()
        {
            // 解绑事件
            if (speedUpButton != null)
            {
                speedUpButton.onClick.RemoveListener(OnSpeedUpButtonClicked);
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }
        #endregion

        #region 公共方法
        /// <summary>
        /// 设置时间倍率
        /// </summary>
        /// <param name="multiplier">时间倍率</param>
        public void SetTimeMultiplier(float multiplier)
        {
            timeMultiplier = Mathf.Clamp(multiplier, minMultiplier, maxMultiplier);
            UpdateUI();
            Debug.Log($"服务时间倍率已设置为: {timeMultiplier}");
        }

        /// <summary>
        /// 切换加速状态（时间减半）
        /// </summary>
        public void ToggleSpeedUp()
        {
            if (timeMultiplier == 1f)
            {
                // 当前正常速度，切换到减半
                SetTimeMultiplier(0.5f);
            }
            else
            {
                // 当前加速状态，切换回正常
                SetTimeMultiplier(1f);
            }
        }

        /// <summary>
        /// 应用时间倍率
        /// </summary>
        /// <param name="baseTime">基础时间</param>
        /// <returns>应用倍率后的时间</returns>
        public float ApplyMultiplier(float baseTime)
        {
            return baseTime * timeMultiplier;
        }

        /// <summary>
        /// 重置为正常速度
        /// </summary>
        public void ResetToNormal()
        {
            SetTimeMultiplier(1f);
        }
        #endregion

        #region 按钮事件
        /// <summary>
        /// 加速按钮点击事件
        /// </summary>
        private void OnSpeedUpButtonClicked()
        {
            ToggleSpeedUp();
        }
        #endregion

        #region UI更新
        /// <summary>
        /// 更新UI显示
        /// </summary>
        private void UpdateUI()
        {
            // 更新倍率文本
            if (multiplierText != null)
            {
                if (timeMultiplier == 1f)
                {
                    multiplierText.text = "正常速度";
                }
                else
                {
                    multiplierText.text = $"加速 {Mathf.RoundToInt(1f / timeMultiplier)}x";
                }
            }

            // 更新按钮颜色
            if (speedUpButton != null)
            {
                Image buttonImage = speedUpButton.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = IsSpeedUp ? activeColor : defaultColor;
                }
            }
        }
        #endregion
    }
}