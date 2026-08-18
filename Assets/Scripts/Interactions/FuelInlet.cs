using UnityEngine;
using GasNCar.AI;

namespace GasNCar.Interactions
{
    /// <summary>
    /// 油箱口组件(附加在车辆上)
    /// 玩家需要将加油枪对准此组件才能加油
    /// </summary>
    public class FuelInlet : MonoBehaviour
    {
        [Tooltip("是否默认可访问")]
        [SerializeField] private bool isAccessibleByDefault = true;

        public CustomerAI CustomerAI { get; private set; }
        public bool IsAccessible { get; private set; }

        private void Awake()
        {
            IsAccessible = isAccessibleByDefault;
        }

        /// <summary>
        /// 初始化油箱口
        /// </summary>
        /// <param name="customer">所属的顾客AI</param>
        public void Initialize(CustomerAI customer)
        {
            CustomerAI = customer;
        }

        /// <summary>
        /// 设置是否可访问
        /// </summary>
        public void SetAccessible(bool accessible)
        {
            IsAccessible = accessible;
        }
    }
}
