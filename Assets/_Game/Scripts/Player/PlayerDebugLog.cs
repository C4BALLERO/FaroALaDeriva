using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Solo editor: escribe cada cierto tiempo la posición de este jugador tal como se ve
    // en esta instancia (local o proxy). Sirve para comprobar la red con MPPM leyendo los logs.
    // Además, cada N ticks (editorLogEveryTicks), la posición simulada al final del tick: en el cliente
    // dueño es la primera predicción; si coincide con la del host en el mismo tick, no hubo error de predicción.
    // F1-08: añade nado y estamina, y una barra de estamina OnGUI del jugador local (no es la HUD, que es de @ui).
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
            var movement = GetComponent<PlayerMovement>();
            var stamina = GetComponent<PlayerStamina>();
            Debug.Log($"[PlayerTick][{peer}] {Object.InputAuthority} tick={Runner.Tick.Raw} pos={transform.position.ToString("F4")} " +
                      $"nadando={movement.IsSwimming} estamina={(stamina != null ? stamina.Stamina : -1f):F2}");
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
                      $"plataforma={platform} nadando={movement.IsSwimming} " +
                      $"estamina={(GetComponent<PlayerStamina>() is PlayerStamina s ? s.Stamina : -1f):F1}");
        }

        // Barra de depuración de la estamina del jugador local (esquina inferior izquierda).
        private void OnGUI()
        {
            if (settings == null || !settings.editorShowStaminaBar || Object == null || !Object.IsValid || !HasInputAuthority)
            {
                return;
            }
            var stamina = GetComponent<PlayerStamina>();
            if (stamina == null)
            {
                return;
            }
            const float width = 200f, height = 18f, margin = 12f;
            var rect = new Rect(margin, Screen.height - height - margin, width, height);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = GetComponent<PlayerMovement>().IsSwimming ? new Color(0.3f, 0.7f, 1f) : new Color(0.9f, 0.8f, 0.3f);
            GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, (width - 4f) * stamina.Normalized, height - 4f), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(rect.x + 6f, rect.y, width, height + 4f), $"[debug] Estamina {stamina.Stamina:F0}");
        }
#endif
    }
}
