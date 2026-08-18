using UnityEngine;
using System.Collections.Generic;

namespace GasNCar.AI
{
    /// <summary>
    /// NPC角色随机生成器
    /// 用于随机生成NPC的外观（头发、衣服、裤子、鼻子等）
    /// </summary>
    public class NpcCharacterGenerator : MonoBehaviour
    {
        [Header("NPC配置")]
        [Tooltip("NPC预制体路径（相对于Resources文件夹）")]
        [SerializeField] private string npcPrefabPath = "npc";

        [Tooltip("Body对象名称（通用身体）")]
        [SerializeField] private string bodyObjectName = "body";

        [Tooltip("Clothes对象父节点名称")]
        [SerializeField] private string clothesParentName = "Clothes";

        [Tooltip("Hair对象父节点名称")]
        [SerializeField] private string hairParentName = "hair";

        [Tooltip("Nose对象父节点名称")]
        [SerializeField] private string noseParentName = "nose";

        [Tooltip("Pants对象父节点名称")]
        [SerializeField] private string pantsParentName = "Pants";

        [Header("调试配置")]
        [Tooltip("是否在Awake时自动生成")]
        [SerializeField] private bool generateOnAwake = true;

        [Tooltip("生成的NPC是否设为子对象")]
        [SerializeField] private bool setAsChild = true;

        // 当前生成的NPC实例
        private GameObject currentNpc;

        // 生成标志（防止无限递归）
        private bool hasGenerated = false;

        private void Awake()
        {
            // 防止无限递归：检查是否已经生成过
            if (hasGenerated)
            {
                Debug.LogWarning($"NPC生成器 {gameObject.name} 已经生成过，跳过");
                return;
            }

            // 防止无限递归：检查当前对象是否是另一个NPC生成器的子对象
            if (IsChildOfGenerator())
            {
                Debug.LogWarning($"NPC生成器 {gameObject.name} 是另一个生成器的子对象，跳过生成");
                return;
            }

            if (generateOnAwake)
            {
                GenerateRandomNpc();
            }
        }

        /// <summary>
        /// 检查当前对象是否是另一个NPC生成器的子对象
        /// </summary>
        private bool IsChildOfGenerator()
        {
            Transform parent = transform.parent;
            while (parent != null)
            {
                if (parent.GetComponent<NpcCharacterGenerator>() != null)
                {
                    return true;
                }
                parent = parent.parent;
            }
            return false;
        }

        /// <summary>
        /// 生成随机NPC
        /// </summary>
        public void GenerateRandomNpc()
        {
            // 设置生成标志，防止重复生成
            if (hasGenerated)
            {
                Debug.LogWarning($"NPC生成器 {gameObject.name} 已经生成过，跳过");
                return;
            }
            hasGenerated = true;

            // 如果已有NPC，先销毁
            if (currentNpc != null)
            {
                Destroy(currentNpc);
            }

            // 从Resources加载NPC预制体
            GameObject npcPrefab = Resources.Load<GameObject>(npcPrefabPath);
            if (npcPrefab == null)
            {
                Debug.LogError($"无法找到NPC预制体: {npcPrefabPath}");
                return;
            }

            // 检查预制体是否包含NpcCharacterGenerator组件（防止无限递归）
            if (npcPrefab.GetComponent<NpcCharacterGenerator>() != null)
            {
                Debug.LogError($"NPC预制体 {npcPrefab.name} 包含NpcCharacterGenerator组件，会导致无限递归！请移除该组件。");
                return;
            }

            // 实例化NPC
            currentNpc = Instantiate(npcPrefab, transform.position, transform.rotation);
            
            // 是否设为子对象
            if (setAsChild)
            {
                currentNpc.transform.SetParent(transform);
            }

            // 随机选择各部位
            RandomizeParts(currentNpc.transform);

            Debug.Log($"NPC生成完成，位置: {transform.position}，父对象: {(setAsChild ? transform.name : "无")}");
        }

        /// <summary>
        /// 随机选择各部位
        /// </summary>
        private void RandomizeParts(Transform npcTransform)
        {
            // 禁用所有部位
            DisableAllParts(npcTransform, clothesParentName);
            DisableAllParts(npcTransform, hairParentName);
            DisableAllParts(npcTransform, noseParentName);
            DisableAllParts(npcTransform, pantsParentName);

            // 随机选择衣服
            RandomEnablePart(npcTransform, clothesParentName, "衣服");

            // 随机选择头发
            RandomEnablePart(npcTransform, hairParentName, "头发");

            // 随机选择鼻子
            RandomEnablePart(npcTransform, noseParentName, "鼻子");

            // 随机选择裤子
            RandomEnablePart(npcTransform, pantsParentName, "裤子");
        }

        /// <summary>
        /// 禁用指定父节点下的所有子对象
        /// </summary>
        private void DisableAllParts(Transform parent, string parentName)
        {
            Transform partsParent = FindChildByName(parent, parentName);
            if (partsParent != null)
            {
                foreach (Transform child in partsParent)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// 随机启用一个部位
        /// </summary>
        private void RandomEnablePart(Transform parent, string parentName, string partTypeName)
        {
            Transform partsParent = FindChildByName(parent, parentName);
            if (partsParent == null)
            {
                Debug.LogWarning($"未找到 {parentName} 对象");
                return;
            }

            List<Transform> children = new List<Transform>();
            foreach (Transform child in partsParent)
            {
                children.Add(child);
            }

            if (children.Count == 0)
            {
                Debug.LogWarning($"{parentName} 下没有子对象");
                return;
            }

            // 随机选择一个
            int randomIndex = Random.Range(0, children.Count);
            children[randomIndex].gameObject.SetActive(true);
            //Debug.Log($"选择{partTypeName}: {children[randomIndex].name}");
        }

        /// <summary>
        /// 按名称查找子对象
        /// </summary>
        private Transform FindChildByName(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child;
                }
                Transform found = FindChildByName(child, name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        /// <summary>
        /// 重新生成随机NPC
        /// </summary>
        public void RegenerateNpc()
        {
            // 重置生成标志
            hasGenerated = false;
            GenerateRandomNpc();
        }

        /// <summary>
        /// 获取当前NPC实例
        /// </summary>
        public GameObject GetCurrentNpc()
        {
            return currentNpc;
        }
    }
}
