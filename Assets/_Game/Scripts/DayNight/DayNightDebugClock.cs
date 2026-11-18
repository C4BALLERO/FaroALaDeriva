using UnityEngine;

namespace FaroALaDeriva.DayNight
{
    // Provisional hasta el indicador real de la HUD (F6-01, @ui): reloj OnGUI pequeño arriba al centro con la fase,
    // el día/noche y los mm:ss que faltan. Solo visual y local: lee DayNightCycle. Se apaga con
    // DayNightConfig.showDebugClock. Va en el mismo objeto que DayNightCycle; también reparte las órdenes MPPM
    // de CycleDebug en cada clon.
    [RequireComponent(typeof(DayNightCycle))]
    public class DayNightDebugClock : MonoBehaviour
    {
        private const float Width = 300f, Height = 26f, Top = 6f;

        private DayNightCycle _cycle;
        private GUIStyle _style;

        private void Awake()
        {
            _cycle = GetComponent<DayNightCycle>();
        }

#if UNITY_EDITOR
        private void Update()
        {
            CycleDebug.PumpMppmCommands();
        }
#endif

        private void OnGUI()
        {
            if (_cycle == null || !_cycle.IsReady || !_cycle.Config.showDebugClock)
            {
                return;
            }
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
                _style.normal.textColor = Color.white;
            }
            var rect = new Rect((Screen.width - Width) * 0.5f, Top, Width, Height);
            GUI.Box(rect, Describe(_cycle), _style);
        }

        // "Atardecer · Noche 1 · 0:42" (y la velocidad si no es x1).
        public static string Describe(DayNightCycle cycle)
        {
            var left = Mathf.CeilToInt(cycle.PhaseSecondsLeft);
            var counter = cycle.IsNight || cycle.Phase == DayNightPhase.Dusk
                ? $"Noche {cycle.NightNumber}"
                : $"Día {cycle.DayNumber}";
            var speed = Mathf.Approximately(cycle.Speed, 1f) ? string.Empty : $" · x{cycle.Speed:0.##}";
            return $"[debug] {PhaseName(cycle.Phase)} · {counter} · {left / 60}:{left % 60:00}{speed}";
        }

        public static string PhaseName(DayNightPhase phase)
        {
            switch (phase)
            {
                case DayNightPhase.Dawn: return "Amanecer";
                case DayNightPhase.Day: return "Día";
                case DayNightPhase.Dusk: return "Atardecer";
                default: return "Noche";
            }
        }
    }
}
