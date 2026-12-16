using System.Collections.Generic;
using UnityEngine;

namespace Watermelon.Services
{
    /// <summary>
    /// 轻量泛型对象池：对象用完后不 Destroy，只 SetActive(false) 并收回到 poolRoot，下次 Get 复用。
    /// 约定：
    ///   - Get() 返回的对象由调用方负责重置自身状态；
    ///   - Release() 仅接受当前处于激活状态的对象，重复归还会被忽略；
    ///   - prewarmCount 会在构造时立即预实例化，避免首次使用时才产生 Instantiate 峰值。
    /// </summary>
    public class GameObjectPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform poolRoot;
        private readonly Stack<T> inactive = new Stack<T>();

        /// <summary>当前池中闲置对象数量（诊断用）。</summary>
        public int InactiveCount => inactive.Count;

        public GameObjectPool(T prefab, Transform poolRoot = null, int prewarmCount = 0)
        {
            if (prefab == null)
            {
                throw new System.ArgumentNullException(nameof(prefab));
            }

            this.prefab = prefab;
            this.poolRoot = poolRoot;

            for (int i = 0; i < prewarmCount; i++)
            {
                inactive.Push(CreateInstance());
            }
        }

        private T CreateInstance()
        {
            T instance = Object.Instantiate(prefab, poolRoot);
            instance.name = prefab.name + " (Pooled)";
            instance.gameObject.SetActive(false);
            return instance;
        }

        /// <summary>取出一个对象并激活；可指定激活时的父节点（UI 需挂到 Canvas 下）。</summary>
        public T Get(Transform parent = null)
        {
            T instance = null;
            while (inactive.Count > 0)
            {
                T candidate = inactive.Pop();
                if (candidate != null)
                {
                    instance = candidate;
                    break;
                }
            }

            if (instance == null)
            {
                instance = Object.Instantiate(prefab, parent != null ? parent : poolRoot);
                instance.name = prefab.name + " (Pooled)";
            }
            else if (parent != null)
            {
                instance.transform.SetParent(parent, false);
            }

            instance.gameObject.SetActive(true);
            return instance;
        }

        /// <summary>取出并设置世界位置/旋转（世界空间对象用；不改变父节点）。</summary>
        public T Get(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            T instance = Get(parent);
            instance.transform.SetPositionAndRotation(position, rotation);
            return instance;
        }

        /// <summary>归还对象：停用并收回池根节点；对已停用/空对象重复调用会被忽略。</summary>
        public void Release(T instance)
        {
            if (instance == null || !instance.gameObject.activeSelf)
            {
                return;
            }

            instance.gameObject.SetActive(false);
            if (poolRoot != null)
            {
                instance.transform.SetParent(poolRoot, false);
            }

            inactive.Push(instance);
        }
    }
}
