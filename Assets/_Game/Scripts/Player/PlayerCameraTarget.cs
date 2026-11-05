using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Marca al jugador con autoridad de input como objetivo de la cámara local.
    // Los proxies nunca se registran: cada instancia sigue solo a su propio jugador.
    public class PlayerCameraTarget : NetworkBehaviour
    {
        // Jugador propio de esta instancia (null antes del spawn o tras salir).
        public static PlayerCameraTarget Local { get; private set; }

        public override void Spawned()
        {
            if (!HasInputAuthority)
            {
                return;
            }
            Local = this;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Local != this)
            {
                return;
            }
            Local = null;
        }

        // Reset del estático al entrar en Play sin recargar dominio.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Local = null;
        }
    }
}
