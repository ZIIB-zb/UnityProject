using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GasNCar.UI
{
    /// <summary>
    /// 菜单管理器
    /// 处理主菜单场景的交互逻辑
    /// </summary>
    public class MenuManager : MonoBehaviour
    {
        #region 序列化字段
        [Header("场景配置")]
        [Tooltip("游戏场景名称")]
        [SerializeField] private string gameSceneName = "GamePlay";

        [Tooltip("主菜单场景名称（用于返回）")]
        [SerializeField] private string menuSceneName = "MainMenu";

        [Header("UI 引用")]
        [Tooltip("开始游戏按钮")]
        [SerializeField] private Button startGameButton;

        [Tooltip("退出游戏按钮")]
        [SerializeField] private Button exitGameButton;

        [Tooltip("加载提示文本")]
        [SerializeField] private UnityEngine.UI.Text loadingText;

        [Tooltip("加载面板")]
        [SerializeField] private GameObject loadingPanel;
        #endregion

        #region 私有变量
        private bool isLoading = false;
        #endregion

        #region Unity 生命周期
        private void Awake()
        {
            // 初始化加载面板状态
            if (loadingPanel != null)
            {
                loadingPanel.SetActive(false);
            }
        }

        private void Start()
        {
            // 绑定按钮事件
            if (startGameButton != null)
            {
                startGameButton.onClick.AddListener(OnStartGameClicked);
            }

            if (exitGameButton != null)
            {
                exitGameButton.onClick.AddListener(OnExitGameClicked);
            }
        }

        private void OnDestroy()
        {
            // 解绑事件
            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveListener(OnStartGameClicked);
            }

            if (exitGameButton != null)
            {
                exitGameButton.onClick.RemoveListener(OnExitGameClicked);
            }
        }
        #endregion

        #region 按钮事件处理
        /// <summary>
        /// 开始游戏按钮点击事件
        /// </summary>
        public void OnStartGameClicked()
        {
            if (isLoading)
                return;

            isLoading = true;

            // 显示加载面板
            if (loadingPanel != null)
            {
                loadingPanel.SetActive(true);
            }

            if (loadingText != null)
            {
                loadingText.text = "正在加载...";
            }

            // 异步加载游戏场景
            StartCoroutine(LoadGameSceneAsync());
        }

        /// <summary>
        /// 退出游戏按钮点击事件
        /// </summary>
        public void OnExitGameClicked()
        {
            Debug.Log("退出游戏");
#if UNITY_EDITOR
            // 在编辑器中退出播放模式
            UnityEditor.EditorApplication.isPlaying = false;
#else
            // 在发布版本中退出应用
            Application.Quit();
#endif
        }

        /// <summary>
        /// 返回主菜单（从游戏场景调用）
        /// </summary>
        public void ReturnToMenu()
        {
            SceneManager.LoadScene(menuSceneName);
        }
        #endregion

        #region 场景加载
        /// <summary>
        /// 异步加载游戏场景
        /// </summary>
        private System.Collections.IEnumerator LoadGameSceneAsync()
        {
            // 异步加载场景
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(gameSceneName);

            // 设置为不自动激活场景
            asyncLoad.allowSceneActivation = false;

            // 等待加载完成
            while (!asyncLoad.isDone)
            {
                // 更新加载进度
                float progress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
                
                if (loadingText != null)
                {
                    loadingText.text = $"正在加载... {Mathf.RoundToInt(progress * 100)}%";
                }

                // 当加载进度达到 90% 时（Unity 的异步加载完成阈值）
                if (asyncLoad.progress >= 0.9f)
                {
                    // 激活场景
                    asyncLoad.allowSceneActivation = true;
                }

                yield return null;
            }
        }
        #endregion
    }
}
