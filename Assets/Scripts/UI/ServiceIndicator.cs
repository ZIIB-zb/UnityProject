using UnityEngine;
using System.Collections.Generic;
using GasNCar.AI;
using GasNCar.Core;
using GasNCar.Data;

namespace GasNCar.UI
{
    /// <summary>
    /// 车辆服务需求指示器
    /// 显示车辆需要哪些服务（加油、清洗、修理）
    /// 使用 Sprite 渲染器实现
    /// </summary>
    public class ServiceIndicator : MonoBehaviour
    {
        #region 序列化字段
        [Header("配置")]
        [Tooltip("相对于车辆的偏移位置")]
        [SerializeField] private Vector3 offset = new Vector3(0f, -10f, 0f);

        [Tooltip("图标尺寸")]
        [SerializeField] private float iconSize = 0.3f;

        [Tooltip("图标间距")]
        [SerializeField] private float iconSpacing = 0.4f;

        [Tooltip("服务图标材质")]
        [SerializeField] private Material iconMaterial;

        [Tooltip("服务类型对应的 Sprite 图标")]
        [SerializeField] private Sprite refuel92Sprite;   // 92 号汽油图标
        [SerializeField] private Sprite refuel98Sprite;   // 98 号汽油图标
        [SerializeField] private Sprite washSprite;
        [SerializeField] private Sprite repairSprite;

        [Tooltip("完成标记图标（√）")]
        [SerializeField] private Sprite checkmarkSprite;  // 完成的"√"图标

        [Header("背景配置")]
        [Tooltip("背景图 Sprite")]
        [SerializeField] private Sprite backgroundSprite;

        [Tooltip("背景尺寸缩放（相对于图标尺寸）")]
        [SerializeField] private float backgroundScale = 1.2f;

        [Tooltip("背景颜色")]
        [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.8f);
        #endregion

        #region 私有变量
        private CustomerAI customerAI;
        private Camera mainCamera;
        private List<SpriteRenderer> iconRenderers = new List<SpriteRenderer>();
        #endregion

        #region Unity 生命周期
        private void Awake()
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                mainCamera = FindObjectOfType<Camera>();
            }
        }

        private void Update()
        {
            // 更新位置
            UpdatePosition();

            // 更新图标状态
            UpdateIcons();
        }
        #endregion

        #region 初始化
        /// <summary>
        /// 初始化指示器
        /// </summary>
        public void Initialize(CustomerAI customer)
        {
            customerAI = customer;
            Debug.Log($"服务指示器初始化：{customerAI.gameObject.name}");

            // 创建服务图标
            CreateServiceIcons();
        }
        #endregion

        #region UI 更新
        /// <summary>
        /// 创建服务图标
        /// </summary>
        private void CreateServiceIcons()
        {
            // 清除现有图标
            ClearIcons();

            if (customerAI == null || customerAI.ServiceRequests == null)
            {
                Debug.Log("服务请求为空");
                return;
            }

            Debug.Log($"服务请求数量：{customerAI.ServiceRequests.Count}");

            // 为每个服务请求创建图标
            int index = 0;
            foreach (var request in customerAI.ServiceRequests)
            {
                // 创建图标父对象
                GameObject iconParent = new GameObject("ServiceIcon_" + request.serviceType);
                iconParent.transform.SetParent(transform);

                // 设置父对象位置和尺寸
                float totalWidth = (customerAI.ServiceRequests.Count - 1) * iconSpacing;
                float xOffset = (index * iconSpacing) - (totalWidth / 2f);
                iconParent.transform.localPosition = new Vector3(xOffset, 0f, 0f);
                //iconParent.transform.localScale = Vector3.one * iconSize;

                // 创建背景图标
                GameObject backgroundObj = new GameObject("Background");
                backgroundObj.transform.SetParent(iconParent.transform);
                backgroundObj.transform.localPosition = Vector3.zero;
                backgroundObj.transform.localScale = Vector3.one * iconSize * backgroundScale;

                SpriteRenderer backgroundRenderer = backgroundObj.AddComponent<SpriteRenderer>();
                backgroundRenderer.sprite = backgroundSprite;
                backgroundRenderer.color = backgroundColor;
                backgroundRenderer.sortingOrder = 9; // 在主图标下层

                if (iconMaterial != null)
                {
                    backgroundRenderer.material = iconMaterial;
                }

                // 创建主图标（服务类型）
                GameObject mainIconObj = new GameObject("MainIcon");
                mainIconObj.transform.SetParent(iconParent.transform);
                mainIconObj.transform.localPosition = Vector3.zero;
                mainIconObj.transform.localScale = Vector3.one * iconSize;

                SpriteRenderer mainRenderer = mainIconObj.AddComponent<SpriteRenderer>();
                mainRenderer.sprite = GetServiceSprite(request);
                mainRenderer.sortingOrder = 10;

                // 如果有材质则使用，否则使用默认材质
                if (iconMaterial != null)
                {
                    mainRenderer.material = iconMaterial;
                }

                // 创建完成标记（√图标）
                GameObject checkmarkObj = new GameObject("Checkmark");
                checkmarkObj.transform.SetParent(iconParent.transform);
                // "√"图标显示在主图标下方
                checkmarkObj.transform.localPosition = new Vector3(0f, -iconSize * 0.3f, 0f);
                checkmarkObj.transform.localScale = Vector3.one * iconSize * 0.3f;

                SpriteRenderer checkmarkRenderer = checkmarkObj.AddComponent<SpriteRenderer>();
                checkmarkRenderer.sprite = checkmarkSprite;
                checkmarkRenderer.sortingOrder = 11; // 在主图标上层

                if (iconMaterial != null)
                {
                    checkmarkRenderer.material = iconMaterial;
                }

                // 初始状态隐藏"√"图标
                checkmarkObj.SetActive(false);

                // 保存主图标渲染器用于后续更新
                iconRenderers.Add(mainRenderer);

                index++;

                //Debug.Log($"创建图标：{request.serviceType}, Sprite: {mainRenderer.sprite}");
            }
        }

        /// <summary>
        /// 更新图标状态
        /// </summary>
        private void UpdateIcons()
        {
            if (customerAI == null || customerAI.ServiceRequests == null)
                return;

            // 更新每个图标的状态
            for (int i = 0; i < customerAI.ServiceRequests.Count && i < iconRenderers.Count; i++)
            {
                var request = customerAI.ServiceRequests[i];
                var renderer = iconRenderers[i];

                if (renderer != null)
                {
                    // 查找"√"标记并显示/隐藏
                    Transform parent = renderer.transform.parent;
                    Transform checkmarkTransform = parent.Find("Checkmark");
                    if (checkmarkTransform != null)
                    {
                        checkmarkTransform.gameObject.SetActive(request.isCompleted);
                    }
                }
            }
        }

        /// <summary>
        /// 清除所有图标
        /// </summary>
        private void ClearIcons()
        {
            foreach (var renderer in iconRenderers)
            {
                if (renderer != null)
                {
                    Destroy(renderer.gameObject);
                }
            }
            iconRenderers.Clear();
        }

        /// <summary>
        /// 获取服务类型对应的 Sprite
        /// </summary>
        private Sprite GetServiceSprite(ServiceRequest request)
        {
            switch (request.serviceType)
            {
                case ServiceType.Refuel:
                    // 根据汽油类型返回不同图标
                    return request.requiredFuelType == FuelType.Unleaded92 ? refuel92Sprite : refuel98Sprite;
                case ServiceType.Wash:
                    return washSprite;
                case ServiceType.Repair:
                    return repairSprite;
                default:
                    return refuel92Sprite;
            }
        }
        #endregion

        #region 位置更新
        /// <summary>
        /// 更新指示器位置
        /// </summary>
        private void UpdatePosition()
        {
            if (customerAI == null)
                return;

            // 设置世界位置
            transform.position = customerAI.transform.position + offset;

            // 面向相机
            if (mainCamera != null)
            {
                transform.LookAt(mainCamera.transform);
                // 保持垂直方向向上（只绕 Y 轴旋转）
                Vector3 euler = transform.rotation.eulerAngles;
                transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
            }
        }
        #endregion
    }
}
