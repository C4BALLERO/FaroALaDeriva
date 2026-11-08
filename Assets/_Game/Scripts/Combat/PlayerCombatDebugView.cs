using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Provisional hasta la HUD (@ui, F2-10): aviso OnGUI breve al jugador local con el daño de su último golpe
    // ("-24  2 ecos  1 abatido"). Solo visual: escucha PlayerCombat.OnAttackResult. Se apaga con
    // CombatConfig.showDebugNotice. En el editor también ejecuta las órdenes MPPM de CombatDebug.
    [RequireComponent(typeof(PlayerCombat))]
    public class PlayerCombatDebugView : MonoBehaviour
    {
        [SerializeField] private CombatConfig config;

        private PlayerCombat _combat;
        private string _text;
        private Color _color;
        private float _hideAt;
        private GUIStyle _style;

        private static readonly Color HitColor = new Color(1f, 0.85f, 0.55f, 1f);
        private static readonly Color BeamColor = new Color(1f, 0.95f, 0.45f, 1f);
        private static readonly Color MissColor = new Color(0.8f, 0.8f, 0.8f, 1f);

        private void Awake()
        {
            _combat = GetComponent<PlayerCombat>();
            _combat.OnAttackResult += HandleResult;
        }

        private void OnDestroy()
        {
            if (_combat != null)
            {
                _combat.OnAttackResult -= HandleResult;
            }
        }

        private bool IsLocal => _combat != null && _combat.Object != null && _combat.Object.IsValid
                                && _combat.HasInputAuthority;

#if UNITY_EDITOR
        private void Update()
        {
            if (IsLocal)
            {
                CombatDebug.PumpMppmCommands();
            }
        }
#endif

        private void HandleResult(AttackNotice notice)
        {
            if (notice.Hits > 0)
            {
                _text = $"-{notice.Damage:F0}   {notice.Hits} eco{(notice.Hits > 1 ? "s" : string.Empty)}" +
                        (notice.Kills > 0 ? $"   {notice.Kills} abatido{(notice.Kills > 1 ? "s" : string.Empty)}" : string.Empty) +
                        (notice.BeamHits > 0 ? "   (luz ×2)" : string.Empty);
                _color = notice.BeamHits > 0 ? BeamColor : HitColor;
            }
            else
            {
                _text = "Al aire";
                _color = MissColor;
            }
            Debug.Log($"[Combate][Local] {_text}");
            _hideAt = Time.unscaledTime + (config != null ? config.noticeSeconds : 1.2f);
        }

        private void OnGUI()
        {
            if (config == null || !config.showDebugNotice || !IsLocal || string.IsNullOrEmpty(_text)
                || Time.unscaledTime > _hideAt)
            {
                return;
            }
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = config.noticeFontSize
                };
            }
            // Un poco por encima del aviso de recolección (62 %) para que no se pisen
            var rect = new Rect(0f, Screen.height * 0.55f, Screen.width, config.noticeFontSize * 2f);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), _text, _style);
            GUI.color = _color;
            GUI.Label(rect, _text, _style);
            GUI.color = previous;
        }
    }
}
