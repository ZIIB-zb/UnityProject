using UnityEngine;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 手持配置组件
    /// 可以挂载到任何需要自定义手持位置的工具上
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HoldConfig : MonoBehaviour
    {
        [Header("手持配置")]
        [Tooltip("手持位置偏移（相对于手）")]
        [SerializeField] private Vector3 holdOffset = new Vector3(0.1f, -0.1f, 0.2f);

        [Tooltip("手持旋转偏移")]
        [SerializeField] private Vector3 holdRotation = new Vector3(0f, 0f, 0f);

        /// <summary>
        /// 获取手持位置偏移
        /// </summary>
        public Vector3 HoldOffset => holdOffset;

        /// <summary>
        /// 获取手持旋转偏移
        /// </summary>
        public Vector3 HoldRotation => holdRotation;

        /// <summary>
        /// 设置手持配置
        /// </summary>
        public void SetHoldConfig(Vector3 offset, Vector3 rotation)
        {
            holdOffset = offset;
            holdRotation = rotation;
        }
    }
}
