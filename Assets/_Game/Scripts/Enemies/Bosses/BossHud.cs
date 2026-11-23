using FaroALaDeriva.UI;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // HUD mínima del jefe (F3-14), local en cada instancia. PLACEHOLDER hasta que @ui haga la barra y la pantalla de
    // victoria: barra de vida con OnGUI arriba en el centro (vida [Networked] de EnemyBrain: la misma en todas las
    // instancias) y avisos de BossPhases (aparece, fase nueva, derrotado, se retira) en GameHud.Notices.
    [RequireComponent(typeof(BossPhases))]
    public class BossHud : MonoBehaviour
    {
        [SerializeField] private bool showBar = true;
        [SerializeField] private float barWidth = 520f;
        [SerializeField] private float barHeight = 16f;
        [Tooltip("Distancia al borde superior (deja sitio a las etiquetas de depuración del ciclo y del faro).")]
        [SerializeField] private float top = 74f;

        private BossPhases _phases;
        private GUIStyle _label;
        private Texture2D _pixel;
        private float _shownHealth = -1f;

        private void Awake()
        {
            _phases = GetComponent<BossPhases>();
        }

        private void OnEnable()
        {
            BossPhases.OnBossNotice += HandleNotice;
        }

        private void OnDisable()
        {
            BossPhases.OnBossNotice -= HandleNotice;
        }

        private void OnDestroy()
        {
            if (_pixel != null) Destroy(_pixel);
        }

        private void HandleNotice(BossPhases boss, BossNoticeKind kind, int phase)
        {
            if (boss != _phases)
            {
                return;
            }
            var text = boss.NoticeText(kind, phase);
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            var noticeKind = kind == BossNoticeKind.Defeated || kind == BossNoticeKind.Retreat ? NoticeKind.Good : NoticeKind.Bad;
            var hud = GameHud.Instance;
            if (hud != null && hud.Notices != null)
            {
                hud.Notices.Push(text, noticeKind);
            }
            else
            {
                Debug.Log($"[Boss] aviso (sin HUD): {text}");
            }
        }

        private void OnGUI()
        {
            var brain = _phases != null ? _phases.Brain : null;
            if (!showBar || brain == null || brain.Object == null || !brain.Object.IsValid || brain.IsDead)
            {
                _shownHealth = -1f;
                return;
            }
            // Solo la barra del primer jefe activo
            if (BossPhases.Active.Count > 0 && BossPhases.Active[0] != _phases)
            {
                return;
            }
            if (_pixel == null)
            {
                _pixel = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _pixel.SetPixel(0, 0, Color.white);
                _pixel.Apply();
            }
            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold };
                _label.normal.textColor = new Color(0.92f, 0.88f, 0.97f);
            }
            var fraction = Mathf.Clamp01(brain.NormalizedHealth);
            _shownHealth = _shownHealth < 0f ? fraction : Mathf.MoveTowards(_shownHealth, fraction, Time.unscaledDeltaTime * 0.5f);
            var x = (Screen.width - barWidth) * 0.5f;
            var name = _phases.DisplayName + (_phases.PhaseCount > 1 ? $"  ·  fase {_phases.Phase + 1}" : string.Empty);
            GUI.Label(new Rect(x, top, barWidth, 22f), name, _label);
            var bar = new Rect(x, top + 24f, barWidth, barHeight);
            Fill(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), new Color(0.04f, 0.05f, 0.08f, 0.85f));
            Fill(new Rect(bar.x, bar.y, bar.width * _shownHealth, bar.height), new Color(0.9f, 0.85f, 0.95f, 0.5f));
            var color = _phases.Phase >= 1 ? new Color(1f, 0.37f, 0.64f) : new Color(0.78f, 0.49f, 1f);
            Fill(new Rect(bar.x, bar.y, bar.width * fraction, bar.height), color);
            // Marcas de los umbrales de fase
            var data = _phases.Data;
            if (data != null)
            {
                foreach (var threshold in data.phaseThresholds)
                {
                    Fill(new Rect(bar.x + bar.width * threshold - 1f, bar.y - 3f, 2f, bar.height + 6f), new Color(1f, 1f, 1f, 0.8f));
                }
            }
        }

        private void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _pixel);
            GUI.color = previous;
        }
    }
}
