using UnityEngine;

namespace FaroALaDeriva.Network
{
    // Marca un prefab de red para que PooledNetworkObjectProvider reutilice sus instancias en vez de
    // crearlas y destruirlas (enemigos). Sus scripts deben reiniciar su estado local en Spawned().
    [DisallowMultipleComponent]
    public class NetworkPoolable : MonoBehaviour
    {
        [Tooltip("Instancias guardadas como máximo en el pool de este prefab (el resto se destruye).")]
        [Min(0)] public int maxPooled = 48;
    }
}
