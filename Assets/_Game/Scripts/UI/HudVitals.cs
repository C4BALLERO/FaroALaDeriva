using FaroALaDeriva.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Vida y estamina del jugador local (abajo a la izquierda) y cuenta atrás del Alma. Solo lee: PlayerHealth,
    // PlayerStamina y PlayerLife (estado [Networked] y sus eventos visuales).
    public class HudVitals
    {
        private readonly UiTexts _texts;
        private readonly HudConfig _config;
        private readonly VisualElement _panel;
        private readonly VisualElement _healthFill;
        private readonly VisualElement _healthLag;
        private readonly Label _healthValue;
        private readonly VisualElement _staminaFill;
        private readonly Label _staminaValue;
        private readonly Label _soulLabel;
        private readonly Label _respawnLabel;

        private PlayerHealth _health;
        private PlayerStamina _stamina;
        private PlayerLife _life;
        private float _healthShown = 1f;
        private float _lagShown = 1f;
        private float _lagWaitUntil;
        private float _flashUntil;
        private int _shownHealth = -1, _shownStamina = -1, _shownSeconds = -1;

        public HudVitals(VisualElement root, UiTexts texts, HudConfig config)
        {
            _texts = texts;
            _config = config;
            _panel = root.Q("vitals");
            _healthFill = root.Q("healthFill");
            _healthLag = root.Q("healthLag");
            _healthValue = root.Q<Label>("healthValue");
            _staminaFill = root.Q("staminaFill");
            _staminaValue = root.Q<Label>("staminaValue");
            _soulLabel = root.Q<Label>("soulLabel");
            _respawnLabel = root.Q<Label>("respawnLabel");
            root.Q<Label>("healthLabel").text = texts.healthLabel;
            root.Q<Label>("staminaLabel").text = texts.staminaLabel;
            _soulLabel.text = texts.soulLabel;
        }

        public void Bind(PlayerHealth health, PlayerStamina stamina, PlayerLife life)
        {
            Unbind();
            _health = health;
            _stamina = stamina;
            _life = life;
            if (_health != null)
            {
                _health.OnHealthChanged += HandleHealth;
                _health.OnDamaged += HandleDamaged;
                HandleHealth(_health.Health, _health.MaxHealth);
                _lagShown = _healthShown;
            }
            if (_stamina != null)
            {
                _stamina.OnStaminaChanged += HandleStamina;
                HandleStamina(_stamina.Stamina, _stamina.MaxStamina);
            }
            if (_life != null)
            {
                _life.OnLifeStateChanged += HandleLife;
                HandleLife(_life.State);
            }
        }

        public void Unbind()
        {
            if (_health != null)
            {
                _health.OnHealthChanged -= HandleHealth;
                _health.OnDamaged -= HandleDamaged;
            }
            if (_stamina != null)
            {
                _stamina.OnStaminaChanged -= HandleStamina;
            }
            if (_life != null)
            {
                _life.OnLifeStateChanged -= HandleLife;
            }
            _health = null;
            _stamina = null;
            _life = null;
            _respawnLabel.AddToClassList("hud-hidden");
        }

        private void HandleHealth(float current, float max)
        {
            _healthShown = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            _healthFill.style.width = Length.Percent(_healthShown * 100f);
            if (_healthShown > _lagShown)
            {
                _lagShown = _healthShown; // curar no deja barra de daño
            }
            var shown = Mathf.CeilToInt(current);
            if (shown != _shownHealth)
            {
                _shownHealth = shown;
                _healthValue.text = UiTexts.Format(_texts.barValueFormat, shown, Mathf.RoundToInt(max));
            }
        }

        private void HandleDamaged(float amount)
        {
            _lagWaitUntil = Time.unscaledTime + _config.healthLagDelay;
            _flashUntil = Time.unscaledTime + _config.damageFlashSeconds;
            _healthFill.AddToClassList("bar-flash");
        }

        private void HandleStamina(float current, float max)
        {
            var normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            _staminaFill.style.width = Length.Percent(normalized * 100f);
            var shown = Mathf.CeilToInt(current);
            if (shown != _shownStamina)
            {
                _shownStamina = shown;
                _staminaValue.text = UiTexts.Format(_texts.barValueFormat, shown, Mathf.RoundToInt(max));
            }
        }

        private void HandleLife(PlayerLifeState state)
        {
            var soul = state == PlayerLifeState.Soul;
            _panel.EnableInClassList("vitals--soul", soul);
            _soulLabel.EnableInClassList("hud-hidden", !soul);
            _respawnLabel.EnableInClassList("hud-hidden", !soul);
            _shownSeconds = -1;
        }

        // Cada cuadro: barra de daño, destello y cuenta atrás del Alma.
        public void Tick()
        {
            var now = Time.unscaledTime;
            if (_flashUntil > 0f && now >= _flashUntil)
            {
                _flashUntil = 0f;
                _healthFill.RemoveFromClassList("bar-flash");
            }
            if (_lagShown > _healthShown && now >= _lagWaitUntil)
            {
                _lagShown = Mathf.MoveTowards(_lagShown, _healthShown, _config.healthLagSpeed * Time.unscaledDeltaTime);
            }
            _healthLag.style.width = Length.Percent(_lagShown * 100f);

            if (_life != null && _life.IsSoul)
            {
                var seconds = Mathf.Max(0, Mathf.CeilToInt(_life.RespawnSecondsLeft));
                if (seconds != _shownSeconds)
                {
                    _shownSeconds = seconds;
                    _respawnLabel.text = UiTexts.Format(_texts.respawnFormat, seconds);
                }
            }
        }
    }
}
