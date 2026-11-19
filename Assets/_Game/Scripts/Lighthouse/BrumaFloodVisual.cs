using System;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Efecto local mínimo de la Bruma (F3-09), solo visual: tinte a pantalla completa (OnGUI) mientras el jugador local
    // vivo está dentro del radio y la Bruma inunda el faro. Provisional: @mundo (niebla) y @audio (sonido) pueden
    // suscribirse a OnLocalInsideChanged y apagar el tinte con DefeatConfig.showBrumaTint.
    // También reparte en cada clon las órdenes MPPM de DefeatDebug.
    [RequireComponent(typeof(BrumaFlood))]
    public class BrumaFloodVisual : MonoBehaviour
    {
        // Jugador local entra (true) o sale (false) de la Bruma activa. Solo en su instancia.
        public static event Action<bool> OnLocalInsideChanged;

        public static bool LocalInside { get; private set; }
        public float TintAlpha => _alpha;

        private BrumaFlood _flood;
        private float _alpha;
        private Texture2D _texture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnLocalInsideChanged = null;
            LocalInside = false;
        }

        private void Awake()
        {
            _flood = GetComponent<BrumaFlood>();
        }

        private void OnDisable()
        {
            SetInside(false);
            _alpha = 0f;
        }

        private void Update()
        {
#if UNITY_EDITOR
            DefeatDebug.PumpMppmCommands();
#endif
            var inside = false;
            var local = PlayerInventory.Local;
            if (_flood != null && _flood.IsFlooding && local != null)
            {
                var health = local.GetComponent<PlayerHealth>();
                inside = health != null && health.IsAlive && _flood.IsInside(local.transform.position);
            }
            SetInside(inside);

            var config = _flood != null ? _flood.Config : null;
            var fade = config != null ? config.brumaTintFadeSeconds : 1f;
            _alpha = Mathf.MoveTowards(_alpha, inside ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fade));
        }

        private static void SetInside(bool inside)
        {
            if (inside == LocalInside)
            {
                return;
            }
            LocalInside = inside;
            Debug.Log($"[Bruma][Local] el jugador {(inside ? "entra en" : "sale de")} la Bruma");
            OnLocalInsideChanged?.Invoke(inside);
        }

        private void OnGUI()
        {
            var config = _flood != null ? _flood.Config : null;
            if (_alpha <= 0.001f || config == null || !config.showBrumaTint || Event.current.type != EventType.Repaint)
            {
                return;
            }
            if (_texture == null)
            {
                _texture = Texture2D.whiteTexture;
            }
            // Detrás del resto de OnGUI (depuración).
            GUI.depth = 10;
            var previous = GUI.color;
            var tint = config.brumaTint;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * _alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _texture);
            GUI.color = previous;
        }
    }
}
