using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Provisional hasta el indicador real de la HUD (F6-01, @ui): lectura OnGUI pequeña arriba al centro, justo debajo
    // del reloj de depuración del ciclo (DayNightDebugClock). Solo visual y local: lee LighthouseState.
    // Se apaga con LighthouseConfig.showDebugReadout. Va en el mismo objeto que LighthouseState; también reparte las
    // órdenes MPPM de LighthouseDebug en cada clon.
    [RequireComponent(typeof(LighthouseState))]
    public class LighthouseDebugReadout : MonoBehaviour
    {
        // Debajo del reloj del ciclo (arriba 6, alto 26).
        private const float Width = 360f, Height = 24f, Top = 36f;

        private LighthouseState _state;
        private GUIStyle _style;

        private void Awake()
        {
            _state = GetComponent<LighthouseState>();
        }

#if UNITY_EDITOR
        private void Update()
        {
            LighthouseDebug.PumpMppmCommands();
        }
#endif

        private void OnGUI()
        {
            if (_state == null || !_state.IsReady || !_state.Config.showDebugReadout)
            {
                return;
            }
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold
                };
                _style.normal.textColor = Color.white;
            }
            var rect = new Rect((Screen.width - Width) * 0.5f, Top, Width, Height);
            GUI.Box(rect, Describe(_state), _style);
        }

        // "[debug] Combustible 74/100 · Integridad 100/100" (y "· apagado" sin luz).
        public static string Describe(LighthouseState state)
        {
            var fuel = Mathf.CeilToInt(state.Fuel);
            var integrity = Mathf.CeilToInt(state.Integrity);
            var off = state.IsLit ? string.Empty : " · apagado";
            return $"[debug] Combustible {fuel}/{state.FuelMax:0} · Integridad {integrity}/{state.IntegrityMax:0}{off}";
        }
    }
}
