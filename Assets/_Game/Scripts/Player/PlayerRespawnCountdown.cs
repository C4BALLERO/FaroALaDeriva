using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Provisional hasta la HUD (@ui): texto OnGUI centrado con la cuenta atrás del Alma del jugador local
    // ("Reapareces en N s"). La HUD real debe leer PlayerLife (IsSoul, RespawnSecondsLeft, OnLifeStateChanged)
    // y sustituir este componente (o desactivar PlayerConfig.showRespawnCountdown).
    [RequireComponent(typeof(PlayerLife))]
    public class PlayerRespawnCountdown : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        private PlayerLife _life;
        private GUIStyle _style;
        private int _shownSeconds = -1;
        private string _text;

        private void Awake()
        {
            _life = GetComponent<PlayerLife>();
        }

        private void OnGUI()
        {
            if (settings == null || !settings.showRespawnCountdown || Object == null || !Object.IsValid
                || !HasInputAuthority || !_life.IsSoul)
            {
                return;
            }
            var seconds = Mathf.Max(0, Mathf.CeilToInt(_life.RespawnSecondsLeft));
            if (seconds != _shownSeconds || _text == null)
            {
                _shownSeconds = seconds;
                var format = string.IsNullOrEmpty(settings.respawnCountdownFormat) ? "{0}" : settings.respawnCountdownFormat;
                _text = format.Replace("{0}", seconds.ToString());
            }
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 32,
                    fontStyle = FontStyle.Bold
                };
            }

            var rect = new Rect(0f, Screen.height * 0.3f, Screen.width, 60f);
            var previous = GUI.color;
            // Sombra simple para que se lea sobre el mar y el cielo.
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), _text, _style);
            GUI.color = new Color(0.8f, 0.92f, 1f, 1f);
            GUI.Label(rect, _text, _style);
            GUI.color = previous;
        }
    }
}
