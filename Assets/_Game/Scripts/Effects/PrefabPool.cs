using System.Collections.Generic;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Reuses bullets, grenades and effects instead of creating and destroying them, which
    /// avoids stutter on phones.
    /// </summary>
    public class PrefabPool : MonoBehaviour
    {
        readonly Dictionary<GameObject, Stack<GameObject>> idle = new Dictionary<GameObject, Stack<GameObject>>();
        readonly Dictionary<GameObject, GameObject> prefabOf = new Dictionary<GameObject, GameObject>();

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (idle.TryGetValue(prefab, out Stack<GameObject> stack) && stack.Count > 0)
            {
                GameObject reused = stack.Pop();
                reused.transform.SetPositionAndRotation(position, rotation);
                reused.SetActive(true);
                return reused;
            }

            GameObject created = Instantiate(prefab, position, rotation, transform);
            prefabOf[created] = prefab;
            if (created.TryGetComponent(out PooledEffect effect)) effect.Pool = this;
            return created;
        }

        public void Release(GameObject instance)
        {
            if (!instance.activeSelf) return;
            instance.SetActive(false);
            GameObject prefab = prefabOf[instance];
            if (!idle.TryGetValue(prefab, out Stack<GameObject> stack)) idle[prefab] = stack = new Stack<GameObject>();
            stack.Push(instance);
        }
    }
}
