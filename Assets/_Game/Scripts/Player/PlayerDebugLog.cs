using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Solo editor: escribe cada cierto tiempo la posición de este jugador tal como se ve
    // en esta instancia (local o proxy). Sirve para comprobar la red con MPPM leyendo los logs.
    // Además, cada N ticks (editorLogEveryTicks), la posición simulada al final del tick: en el cliente
    // dueño es la primera predicción; si coincide con la del host en el mismo tick, no hubo error de predicción.
    public class PlayerDebugLog : NetworkBehaviour, IAfterTick
    {
        [SerializeField] private PlayerConfig settings;

#if UNITY_EDITOR
        private float _nextLogTime;

        void IAfterTick.AfterTick()
        {
            if (settings == null || settings.editorLogEveryTicks <= 0 || !Runner.IsForward
                || Runner.Tick % settings.editorLogEveryTicks != 0)
            {
                return;
            }
            var peer = Runner.IsServer ? "Host" : "Client";
            Debug.Log($"[PlayerTick][{peer}] {Object.InputAuthority} tick={Runner.Tick.Raw} pos={transform.position.ToString("F4")}");
        }
#else
        void IAfterTick.AfterTick() { }
#endif

#if UNITY_EDITOR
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
            // Plataforma solo se conoce donde se simula este jugador (host, o el cliente dueño).
            var rider = GetComponent<PlayerPlatformRider>();
            var platform = Object.IsInSimulation ? (rider != null && rider.CurrentPlatform != null ? "si" : "no") : "-";
            Debug.Log($"[PlayerDebug][{peer}] {Object.InputAuthority} ({role}, {model}) pos={transform.position:F2} " +
                      $"speed={movement.HorizontalSpeed:F2} grounded={movement.IsGrounded} saltos={movement.JumpCount} " +
                      $"plataforma={platform}");
        }
#endif
    }
}
