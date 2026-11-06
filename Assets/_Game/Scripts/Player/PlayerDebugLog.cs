using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Player
{
    // Solo editor: escribe cada cierto tiempo la posición de este jugador tal como se ve
    // en esta instancia (local o proxy). Sirve para comprobar la red con MPPM leyendo los logs.
    // Además, cada N ticks (editorLogEveryTicks), la posición simulada al final del tick: en el cliente
    // dueño es la primera predicción; si coincide con la del host en el mismo tick, no hubo error de predicción.
    // F1-08: añade nado y estamina, y una barra de estamina OnGUI del jugador local (no es la HUD, que es de @ui).
    // F2-01: añade la vida (barra encima de la de estamina) y una tecla de depuración que daña al jugador local.
    // F2-02: añade el estado Alma a los registros y a la barra de vida.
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
            var health = GetComponent<PlayerHealth>();
            Debug.Log($"[PlayerTick][{peer}] {Object.InputAuthority} tick={Runner.Tick.Raw} pos={transform.position.ToString("F4")} " +
                      $"nadando={movement.IsSwimming} estamina={(stamina != null ? stamina.Stamina : -1f):F2} " +
                      $"vida={(health != null ? health.Health : -1f):F2} " +
                      $"alma={(GetComponent<PlayerLife>() is PlayerLife life && life.IsSoul)}");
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
                      $"estamina={(GetComponent<PlayerStamina>() is PlayerStamina s ? s.Stamina : -1f):F1} " +
                      $"vida={(GetComponent<PlayerHealth>() is PlayerHealth h ? h.Health : -1f):F1} " +
                      $"alma={(GetComponent<PlayerLife>() is PlayerLife l && l.IsSoul)}");
        }

        // Tecla de depuración: daña al jugador local (PlayerHealth.DebugDamage lo manda al host).
        // Solo visual/herramienta: no es lógica de red, el daño lo aplica el host en su simulación.
        private void Update()
        {
            if (settings == null || settings.editorDebugDamageKey == Key.None || Object == null || !Object.IsValid
                || !HasInputAuthority)
            {
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[settings.editorDebugDamageKey].wasPressedThisFrame
                && TryGetComponent<PlayerHealth>(out var health))
            {
                health.DebugDamage(settings.editorDebugDamageAmount);
            }
        }

        // Barras de depuración del jugador local (esquina inferior izquierda): estamina abajo, vida encima.
        private void OnGUI()
        {
            if (settings == null || Object == null || !Object.IsValid || !HasInputAuthority)
            {
                return;
            }
            const float width = 200f, height = 18f, margin = 12f, gap = 4f;
            var stamina = GetComponent<PlayerStamina>();
            if (settings.editorShowStaminaBar && stamina != null)
            {
                var color = GetComponent<PlayerMovement>().IsSwimming ? new Color(0.3f, 0.7f, 1f) : new Color(0.9f, 0.8f, 0.3f);
                var rect = new Rect(margin, Screen.height - height - margin, width, height);
                DrawBar(rect, stamina.Normalized, color, $"[debug] Estamina {stamina.Stamina:F0}");
            }
            var health = GetComponent<PlayerHealth>();
            if (settings.editorShowHealthBar && health != null)
            {
                var color = health.IsInvulnerable ? new Color(1f, 1f, 1f) : new Color(0.85f, 0.25f, 0.25f);
                var rect = new Rect(margin, Screen.height - 2f * height - margin - gap, width, height);
                var soul = GetComponent<PlayerLife>() is PlayerLife life && life.IsSoul;
                DrawBar(rect, health.Normalized, color, soul
                    ? "[debug] Alma"
                    : $"[debug] Vida {health.Health:F0} ({settings.editorDebugDamageKey}: daño)");
            }
        }

        private static void DrawBar(Rect rect, float fill, Color color, string text)
        {
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * Mathf.Clamp01(fill), rect.height - 4f), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(rect.x + 6f, rect.y, rect.width, rect.height + 4f), text);
        }
#endif
    }
}
