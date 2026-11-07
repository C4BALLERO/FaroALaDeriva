using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Provisional hasta la HUD (@ui, F2-10): aviso OnGUI breve al jugador local con el resultado de su golpe
    // ("+1 Madera", "Necesitas pico", "Inventario lleno"). Solo visual: escucha PlayerGatherer.OnGatherResult.
    // Se apaga con GatheringConfig.showDebugNotice.
    [RequireComponent(typeof(PlayerGatherer))]
    public class PlayerGatherDebugView : MonoBehaviour
    {
        [SerializeField] private GatheringConfig config;

        private PlayerGatherer _gatherer;
        private PlayerInventory _inventory;
        private string _text;
        private Color _color;
        private float _hideAt;
        private GUIStyle _style;

        private static readonly Color GoodColor = new Color(0.85f, 1f, 0.75f, 1f);
        private static readonly Color BadColor = new Color(1f, 0.75f, 0.55f, 1f);

        private void Awake()
        {
            _gatherer = GetComponent<PlayerGatherer>();
            _inventory = GetComponent<PlayerInventory>();
            _gatherer.OnGatherResult += HandleResult;
        }

        private void OnDestroy()
        {
            if (_gatherer != null)
            {
                _gatherer.OnGatherResult -= HandleResult;
            }
        }

        private bool IsLocal => _gatherer != null && _gatherer.Object != null && _gatherer.Object.IsValid
                                && _gatherer.HasInputAuthority;

#if UNITY_EDITOR
        private void Update()
        {
            if (IsLocal)
            {
                GatherDebug.PumpMppmCommands();
            }
        }
#endif

        private void HandleResult(GatherNotice notice)
        {
            switch (notice.Result)
            {
                case GatherResult.Gathered:
                    var name = _inventory != null ? _inventory.ItemName(notice.ItemId) : $"#{notice.ItemId}";
                    _text = $"+{notice.Amount} {name}" + (notice.Lost > 0 ? $"  (inventario lleno: se pierden {notice.Lost})" : string.Empty);
                    _color = GoodColor;
                    break;
                case GatherResult.NeedTool:
                    _text = $"Necesitas {ToolName(notice.Tool)}";
                    _color = BadColor;
                    break;
                case GatherResult.InventoryFull:
                    _text = "Inventario lleno";
                    _color = BadColor;
                    break;
                default:
                    return;
            }
            Debug.Log($"[Recolección][Local] {_text}");
            _hideAt = Time.unscaledTime + (config != null ? config.noticeSeconds : 1.6f);
        }

        // Nombres provisionales: los definitivos llegan con los items de herramienta (F2-07) y la HUD (F2-10).
        private static string ToolName(ToolType tool)
        {
            switch (tool)
            {
                case ToolType.Axe: return "hacha";
                case ToolType.Pickaxe: return "pico";
                case ToolType.Net: return "red";
                default: return "herramienta";
            }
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
            var rect = new Rect(0f, Screen.height * 0.62f, Screen.width, config.noticeFontSize * 2f);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), _text, _style);
            GUI.color = _color;
            GUI.Label(rect, _text, _style);
            GUI.color = previous;
        }
    }
}
