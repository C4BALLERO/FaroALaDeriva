using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Network
{
    // Proveedor de objetos de red con pool para los prefabs marcados con NetworkPoolable (enemigos).
    // Runner.Spawn / Runner.Despawn siguen siendo la única vía: Fusion pide la instancia a este proveedor y
    // al quitarla se desactiva y se guarda bajo el runner en vez de destruirse. El resto de prefabs se crean
    // y destruyen como en NetworkObjectProviderDefault. Funciona igual en host y clientes.
    public class PooledNetworkObjectProvider : NetworkObjectProviderDefault
    {
        private readonly Dictionary<NetworkObject, Stack<NetworkObject>> _pools = new Dictionary<NetworkObject, Stack<NetworkObject>>();
        // Instancia en uso -> prefab del que salió
        private readonly Dictionary<NetworkObject, NetworkObject> _owners = new Dictionary<NetworkObject, NetworkObject>();
        private Transform _poolRoot;

        protected override NetworkObject InstantiatePrefab(NetworkRunner runner, NetworkObject prefab)
        {
            var poolable = prefab.GetComponent<NetworkPoolable>();
            if (poolable == null)
            {
                return base.InstantiatePrefab(runner, prefab);
            }
            NetworkObject instance = null;
            if (_pools.TryGetValue(prefab, out var pool))
            {
                while (pool.Count > 0 && instance == null)
                {
                    instance = pool.Pop();
                }
            }
            if (instance != null)
            {
                instance.transform.SetParent(null, false);
                instance.gameObject.SetActive(true);
            }
            else
            {
                instance = Instantiate(prefab);
            }
            _owners[instance] = prefab;
            return instance;
        }

        protected override void DestroyPrefabInstance(NetworkRunner runner, NetworkPrefabId prefabId, NetworkObject instance)
        {
            if (instance == null || !_owners.TryGetValue(instance, out var prefab))
            {
                base.DestroyPrefabInstance(runner, prefabId, instance);
                return;
            }
            _owners.Remove(instance);
            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = new Stack<NetworkObject>();
                _pools.Add(prefab, pool);
            }
            var max = prefab.GetComponent<NetworkPoolable>().maxPooled;
            if (pool.Count >= max)
            {
                Destroy(instance.gameObject);
                return;
            }
            instance.gameObject.SetActive(false);
            instance.transform.SetParent(PoolRoot, false);
            pool.Push(instance);
        }

        // Bajo el objeto del runner (DontDestroyOnLoad): se destruye con él al cerrar la sesión.
        private Transform PoolRoot
        {
            get
            {
                if (_poolRoot == null)
                {
                    _poolRoot = new GameObject("NetworkPool").transform;
                    _poolRoot.SetParent(transform, false);
                }
                return _poolRoot;
            }
        }
    }
}
