using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Estamina del guardafaros (0..max, GDD: 100). Estado de red: el host manda y el cliente dueño la predice.
    // No tiene FixedUpdateNetwork propio: PlayerMovement la simula en su tick (Simulate) para que el orden
    // gasto/recuperación sea fijo dentro del tick, también al re-simular.
    public class PlayerStamina : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        [Networked] public float Stamina { get; private set; }
        // Mientras corre, no se recupera (se reinicia en cada tick con gasto).
        [Networked] private TickTimer RegenDelay { get; set; }

        // Visual (UI, audio): (actual, máxima). Se lanza en Render cuando cambia el estado de red.
        public event Action<float, float> OnStaminaChanged;

        public float MaxStamina => settings.maxStamina;
        public float Normalized => settings.maxStamina > 0f ? Stamina / settings.maxStamina : 0f;
        public bool IsDepleted => Stamina <= 0f;

        private ChangeDetector _changes;

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                Stamina = settings.maxStamina;
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            OnStaminaChanged?.Invoke(Stamina, settings.maxStamina);
        }

        // Un tick de estamina. drainPerSecond > 0 gasta (y retrasa la recuperación); 0 recupera tras el retraso.
        public void Simulate(float drainPerSecond)
        {
            var dt = Runner.DeltaTime;
            if (drainPerSecond > 0f)
            {
                Stamina = Mathf.Max(0f, Stamina - drainPerSecond * dt);
                RegenDelay = TickTimer.CreateFromSeconds(Runner, settings.staminaRegenDelay);
                return;
            }
            if (Stamina < settings.maxStamina && RegenDelay.ExpiredOrNotRunning(Runner))
            {
                Stamina = Mathf.Min(settings.maxStamina, Stamina + settings.staminaRegen * dt);
            }
        }

        // Llena la estamina (reaparición tras el Alma). Solo host.
        public void Refill()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            Stamina = settings.maxStamina;
            RegenDelay = default;
        }

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this))
            {
                if (change == nameof(Stamina))
                {
                    OnStaminaChanged?.Invoke(Stamina, settings.maxStamina);
                    return;
                }
            }
        }
    }
}
