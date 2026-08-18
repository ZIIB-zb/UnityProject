using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GasNCar.AI;

namespace GasNCar.UI
{
    /// <summary>
    /// 顾客耐心值倒计时UI组件
    /// 显示当前顾客的停留时间倒计时
    /// </summary>
    public class CustomerPatienceUI : MonoBehaviour
    {
        #region 序列化字段
        [Header("耐心值显示")]
        [Tooltip("耐心值进度条")]
        [SerializeField] private Slider patienceSlider;

        [Tooltip("剩余时间文本")]
        [SerializeField] private Text timeText;

        [Tooltip("警告图标")]
        [SerializeField] private Image warningIcon;

        [Tooltip("愤怒状态颜色")]
        [SerializeField] private Color angryColor = Color.red;

        [Tooltip("正常状态颜色")]
        [SerializeField] private Color normalColor = Color.green;

        [Tooltip("警告状态颜色")]
        [SerializeField] private Color warningColor = Color.yellow;
        #endregion

        #region 私有变量
        private CustomerAI currentCustomer;
        private float maxPatience;
        private float currentPatience;
        #endregion

        #region Unity生命周期
        private void Start()
        {
            // 初始状态隐藏
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (currentCustomer != null)
            {
                UpdatePatienceDisplay();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeCustomerEvents();
        }
        #endregion

        #region 公共方法
        /// <summary>
        /// 设置当前顾客
        /// </summary>
        public void SetCustomer(CustomerAI customer)
        {
            UnsubscribeCustomerEvents();
            
            currentCustomer = customer;
            
            if (customer != null)
            {
                maxPatience = customer.Patience;
                currentPatience = customer.Patience;
                
                // 订阅事件
                customer.OnPatienceChanged += OnPatienceChanged;
                customer.OnStateChanged += OnCustomerStateChanged;
                
                // 更新显示
                UpdatePatienceDisplay();
                gameObject.SetActive(true);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 清除当前顾客
        /// </summary>
        public void ClearCustomer()
        {
            SetCustomer(null);
        }
        #endregion

        #region 事件处理
        private void OnPatienceChanged(float newPatience)
        {
            currentPatience = newPatience;
            UpdatePatienceDisplay();
        }

        private void OnCustomerStateChanged(CustomerState state)
        {
            if (state == CustomerState.Leaving)
            {
                ClearCustomer();
            }
        }
        #endregion

        #region 显示更新
        private void UpdatePatienceDisplay()
        {
            // 检查进度条是否有效
            if (patienceSlider != null)
            {
                // 防止除零错误
                if (maxPatience <= 0)
                {
                    patienceSlider.value = 0;
                    Debug.LogWarning("CustomerPatienceUI: maxPatience is zero or negative!");
                }
                else
                {
                    float value = currentPatience / maxPatience;
                    // 确保值在有效范围内
                    patienceSlider.value = Mathf.Clamp01(value);
                }
                
                // 确保进度条的范围设置正确
                if (patienceSlider.minValue != 0 || patienceSlider.maxValue != 1)
                {
                    patienceSlider.minValue = 0;
                    patienceSlider.maxValue = 1;
                }
            }
            else
            {
                Debug.LogWarning("CustomerPatienceUI: patienceSlider is not assigned!");
            }

            // 计算剩余时间（秒）
            float remainingSeconds = currentPatience;
            
            if (timeText != null)
            {
                int minutes = Mathf.FloorToInt(remainingSeconds / 60);
                int seconds = Mathf.FloorToInt(remainingSeconds % 60);
                timeText.text = $"{minutes}:{seconds.ToString("00")}";
            }
            else
            {
                Debug.LogWarning("CustomerPatienceUI: timeText is not assigned!");
            }

            // 更新颜色和警告状态
            UpdateColorAndWarning();
        }

        private void UpdateColorAndWarning()
        {
            // 防止除零错误
            float percentage = maxPatience <= 0 ? 0 : currentPatience / maxPatience;
            
            // 设置进度条颜色
            if (patienceSlider != null && patienceSlider.fillRect != null)
            {
                Image fillImage = patienceSlider.fillRect.GetComponent<Image>();
                if (fillImage != null)
                {
                    fillImage.color = GetColorByPercentage(percentage);
                }
            }

            // 设置时间文本颜色
            if (timeText != null)
            {
                timeText.color = GetColorByPercentage(percentage);
            }

            // 设置警告图标
            if (warningIcon != null)
            {
                // 当耐心值低于30%时显示警告图标
                warningIcon.gameObject.SetActive(percentage < 0.3f);
                
                // 愤怒状态下警告图标闪烁
                if (currentCustomer != null && currentCustomer.State == CustomerState.Angry)
                {
                    warningIcon.color = Color.Lerp(angryColor, Color.clear, Mathf.PingPong(Time.time * 3f, 1f));
                }
                else
                {
                    warningIcon.color = GetColorByPercentage(percentage);
                }
            }
        }

        private Color GetColorByPercentage(float percentage)
        {
            if (percentage <= 0.2f)
            {
                return angryColor;
            }
            else if (percentage <= 0.5f)
            {
                return warningColor;
            }
            else
            {
                return normalColor;
            }
        }
        #endregion

        #region 事件订阅管理
        private void UnsubscribeCustomerEvents()
        {
            if (currentCustomer != null)
            {
                currentCustomer.OnPatienceChanged -= OnPatienceChanged;
                currentCustomer.OnStateChanged -= OnCustomerStateChanged;
            }
        }
        #endregion
    }
}