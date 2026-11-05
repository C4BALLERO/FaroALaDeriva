using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Solo editor: escribe cada cierto tiempo la posición de este jugador tal como se ve
    // en esta instancia (local o proxy). Sirve para comprobar la red con MPPM leyendo los logs.
    public class PlayerDebugLog : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

#if UNITY_EDITOR
        private float _nextLogTime;

        public override void Render()
        {
            if (settings == null || settings.editorLogPositionsInterval <= 0f || Time.time < _nextLogTime)
            {
                return;
            }
            _nextLogTime = Time.time + settings.editorLogPositionsInterval;

            var movement = GetComponent<PlayerMovement>();
            var visual = GetComponent<PlayerVisual>();
            var role = HasInputAuthority ? "local" : "remoto";
            var peer = Runner.IsServer ? "Host" : "Client";
            var model = visual != null && visual.Model != null ? visual.Model.name : "-";
            Debug.Log($"[PlayerDebug][{peer}] {Object.InputAuthority} ({role}, {model}) pos={transform.position:F2} " +
                      $"speed={movement.HorizontalSpeed:F2} grounded={movement.IsGrounded} saltos={movement.JumpCount}");
        }
#endif
    }
}
