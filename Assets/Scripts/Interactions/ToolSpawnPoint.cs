using UnityEngine;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 工具存放点组件
    /// 用于标记工具的存放位置
    /// </summary>
    public class ToolSpawnPoint : MonoBehaviour
    {
        [Header("工具配置")]
        [Tooltip("存放的工具类型")]
        [SerializeField] private ToolType toolType;

        [Tooltip("工具预制体")]
        [SerializeField] private GameObject toolPrefab;

        [Tooltip("工具相对于存放点的偏移")]
        [SerializeField] private Vector3 toolOffset = Vector3.zero;

        [Tooltip("工具相对于存放点的旋转")]
        [SerializeField] private Vector3 toolRotation = Vector3.zero;

        [Header("检测配置")]
        [Tooltip("检测半径（准心对准此范围时可放置）")]
        [SerializeField] private float detectionRadius = 0.5f;

        [Tooltip("检测距离")]
        [SerializeField] private float detectionDistance = 2f;

        [Header("占位符配置")]
        [Tooltip("是否启用半透明占位符")]
        [SerializeField] private bool enablePlaceholder = true;

        [Tooltip("占位符透明度 (0-1)")]
        [Range(0.1f, 0.5f)]
        [SerializeField] private float placeholderOpacity = 0.3f;

        // 当前存放的工具实例
        private GameObject currentTool;

        // 半透明占位符
        private GameObject placeholder;

        // 是否已放置工具
        public bool HasTool => currentTool != null;

        // 工具类型
        public ToolType ToolType => toolType;

        private void Awake()
        {
            // 如果没有工具，生成一个
            if (currentTool == null && toolPrefab != null)
            {
                SpawnTool();
            }
        }

        /// <summary>
        /// 生成工具
        /// </summary>
        private void SpawnTool()
        {
            if (toolPrefab == null)
                return;

            // 在存放点生成工具
            Vector3 spawnPosition = transform.position + transform.TransformDirection(toolOffset);
            Quaternion spawnRotation = transform.rotation * Quaternion.Euler(toolRotation);

            currentTool = Instantiate(toolPrefab, spawnPosition, spawnRotation);
            
            // 设置工具的存放点引用
            ToolSpawnHandler spawnHandler = currentTool.GetComponent<ToolSpawnHandler>();
            if (spawnHandler == null)
            {
                spawnHandler = currentTool.AddComponent<ToolSpawnHandler>();
            }
            spawnHandler.SetToolInfo(toolType, toolPrefab.name);
            spawnHandler.SetSpawnPoint(this);

            //Debug.Log($"工具 {toolType} 生成在存放点: {transform.name}");
        }

        /// <summary>
        /// 检查是否可以放置工具
        /// </summary>
        public bool CanPlaceTool()
        {
            return !HasTool;
        }

        /// <summary>
        /// 将工具放置到存放点
        /// </summary>
        public void PlaceTool(GameObject tool)
        {
            if (tool == null)
                return;

            Vector3 targetPosition = transform.position + transform.TransformDirection(toolOffset);
            Quaternion targetRotation = transform.rotation * Quaternion.Euler(toolRotation);

            tool.transform.position = targetPosition;
            tool.transform.rotation = targetRotation;

            Rigidbody rb = tool.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            Collider collider = tool.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = true;
            }

            tool.transform.SetParent(null);

            currentTool = tool;

            // 销毁占位符
            DestroyPlaceholder();

          //  Debug.Log($"工具 {toolType} 已放回存放点");
        }

        /// <summary>
        /// 移除工具
        /// </summary>
        public void RemoveTool()
        {
            currentTool = null;

            // 创建半透明占位符
            CreatePlaceholder();

            Debug.Log($"工具 {toolType} 已从存放点移除");
        }

        /// <summary>
        /// 创建半透明占位符
        /// </summary>
        private void CreatePlaceholder()
        {
            if (!enablePlaceholder || toolPrefab == null)
                return;

            DestroyPlaceholder();

            Vector3 spawnPosition = transform.position + transform.TransformDirection(toolOffset);
            Quaternion spawnRotation = transform.rotation * Quaternion.Euler(toolRotation);

            placeholder = Instantiate(toolPrefab, spawnPosition, spawnRotation);
            
            // 禁用物理和碰撞
            Rigidbody rb = placeholder.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Destroy(rb);
            }

            Collider collider = placeholder.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            // 设置半透明材质
            SetTransparentMaterial(placeholder);

            placeholder.name = $"{toolPrefab.name}_Placeholder";

            Debug.Log($"创建工具占位符: {placeholder.name}");
        }

        /// <summary>
        /// 销毁占位符
        /// </summary>
        private void DestroyPlaceholder()
        {
            if (placeholder != null)
            {
                Destroy(placeholder);
                placeholder = null;
                Debug.Log($"销毁工具占位符");
            }
        }

        /// <summary>
        /// 设置对象为半透明
        /// </summary>
        private void SetTransparentMaterial(GameObject obj)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            
            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material transparentMaterial = new Material(materials[i]);
                    
                    transparentMaterial.SetFloat("_Mode", 3);
                    transparentMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    transparentMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    transparentMaterial.SetInt("_ZWrite", 0);
                    transparentMaterial.DisableKeyword("_ALPHATEST_ON");
                    transparentMaterial.EnableKeyword("_ALPHABLEND_ON");
                    transparentMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    transparentMaterial.renderQueue = 3000;

                    Color color = transparentMaterial.color;
                    color.a = placeholderOpacity;
                    transparentMaterial.color = color;

                    materials[i] = transparentMaterial;
                }
                renderer.materials = materials;
            }
        }

        /// <summary>
        /// 检测准心是否对准存放点
        /// </summary>
        public bool IsAimedAt()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.Log("未找到主相机");
                return false;
            }

            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            
            float distanceToSpawnPoint = Vector3.Distance(transform.position, mainCamera.transform.position);
            
            Vector3 directionToSpawn = transform.position - mainCamera.transform.position;
            directionToSpawn.y = 0f;
            Vector3 rayDirection = ray.direction;
            rayDirection.y = 0f;
            
            float angle = Vector3.Angle(directionToSpawn.normalized, rayDirection.normalized);
            
            bool isAimed = angle < 30f && distanceToSpawnPoint < detectionDistance;
            
            if (isAimed)
            {
               // Debug.Log($"存放点 {gameObject.name} 被对准，角度: {angle:F2}度，距离: {distanceToSpawnPoint:F2}米");
            }
            
            return isAimed;
        }

        /// <summary>
        /// 获取存放点位置（用于放置工具）
        /// </summary>
        public Vector3 GetSpawnPosition()
        {
            return transform.position + transform.TransformDirection(toolOffset);
        }

        /// <summary>
        /// 获取存放点旋转（用于放置工具）
        /// </summary>
        public Quaternion GetSpawnRotation()
        {
            return transform.rotation * Quaternion.Euler(toolRotation);
        }

        /// <summary>
        /// 绘制 Gizmos
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);

            Gizmos.color = Color.green;
            Vector3 toolPosition = transform.position + transform.TransformDirection(toolOffset);
            Gizmos.DrawSphere(toolPosition, 0.1f);

            if (enablePlaceholder && !HasTool)
            {
                Gizmos.color = new Color(0.5f, 0.5f, 1f, 0.3f);
                Gizmos.DrawSphere(toolPosition, 0.2f);
            }
        }
    }
}
