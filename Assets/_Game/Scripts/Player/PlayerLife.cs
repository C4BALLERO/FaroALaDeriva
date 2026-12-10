using System;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Inventory;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Estado de vida del guardafaros.
    public enum PlayerLifeState : byte
    {
        Alive = 0,
        Soul = 1 // "Alma": sin vida, esperando reaparecer en el faro
    }

    // Muerte y reaparición (GDD, Jugador): con la vida a 0 el guardafaros cae como Alma y, pasado
    // soulRespawnDelay (15 s), reaparece en su punto del faro con vida y estamina llenas.
    // Solo el host (StateAuthority) cambia el estado; los clientes lo leen (el cliente dueño lo usa en su
    // predicción de movimiento, sin cambiarlo). Como Alma: no recibe daño, los ecos lo ignoran, no regenera,
    // no gasta estamina, se mueve despacio sin correr ni saltar (PlayerMovement) y no debe interactuar
    // (los sistemas de interacción, armas y crafteo deben comprobar CanAct).
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerStamina), typeof(PlayerMovement))]
    public class PlayerLife : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        [Networked] public PlayerLifeState State { get; private set; }
        // Corre mientras es Alma: al expirar, el host lo reaparece.
        [Networked] private TickTimer RespawnTimer { get; set; }

        // Visual (cuerpo de Alma, HUD, audio). Se lanzan en Render cuando cambia el estado de red, en cada instancia.
        public event Action<PlayerLifeState> OnLifeStateChanged;
        public event Action OnBecameSoul;
        public event Action OnRespawned;

        public bool IsSoul => Object != null && Object.IsValid && State == PlayerLifeState.Soul;
        public bool IsAlive => Object != null && Object.IsValid && State == PlayerLifeState.Alive;
        // Puede interactuar, atacar, recoger o craftear (sistemas futuros).
        public bool CanAct => IsAlive;
        public float RespawnDelay => settings.soulRespawnDelay;

        // Segundos que faltan para reaparecer (0 si está vivo). Para HUD.
        public float RespawnSecondsLeft
        {
            get
            {
                if (!IsSoul)
                {
                    return 0f;
                }
                return RespawnTimer.RemainingTime(Runner) ?? 0f;
            }
        }

        private PlayerHealth _health;
        private PlayerStamina _stamina;
        private PlayerMovement _movement;
        private PlayerInventory _inventory;
        private ChangeDetector _changes;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _stamina = GetComponent<PlayerStamina>();
            _movement = GetComponent<PlayerMovement>();
            _inventory = GetComponent<PlayerInventory>();
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                State = PlayerLifeState.Alive;
                RespawnTimer = default;
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
        }

        // Host: la vida llegó a 0 (lo llama PlayerHealth). Pasa a Alma y arranca la cuenta atrás.
        public void EnterSoul(DamageSource source)
        {
            if (!HasStateAuthority || State == PlayerLifeState.Soul)
            {
                return;
            }
            State = PlayerLifeState.Soul;
            // Perder todo el inventario personal al morir.
            _inventory?.Clear();
            RespawnTimer = TickTimer.CreateFromSeconds(Runner, settings.soulRespawnDelay);
            Debug.Log($"[PlayerLife] {Object.InputAuthority} cae como Alma ({source}): reaparece en " +
                      $"{settings.soulRespawnDelay:F0} s (tick {Runner.Tick.Raw}).");
        }

        public override void FixedUpdateNetwork()
        {
            // Solo host: el cliente recibe la reaparición con el estado (posición, vida y estamina incluidas).
            if (!HasStateAuthority || State != PlayerLifeState.Soul || !RespawnTimer.Expired(Runner))
            {
                return;
            }
            Respawn("reaparece tras ser Alma");
        }

        // Host: reaparece ya, sin esperar la cuenta atrás (F3-09: se repite la noche desde el amanecer).
        // Devuelve false si no es el host o no es Alma. Llamar solo desde la simulación del host.
        public bool HostRevive(string reason)
        {
            if (Object == null || !Object.IsValid || !HasStateAuthority || State != PlayerLifeState.Soul)
            {
                return false;
            }
            Respawn(reason);
            return true;
        }

        // Host: vuelve a su punto del faro con vida y estamina llenas.
        private void Respawn(string reason)
        {
            _movement.ReturnToSpawn(reason);
            _health.RestoreFull();
            _stamina.Refill();
            State = PlayerLifeState.Alive;
            RespawnTimer = default;
            Debug.Log($"[PlayerLife] {Object.InputAuthority} reaparece en el faro con vida {_health.Health:F0} " +
                      $"y estamina {_stamina.Stamina:F0} (tick {Runner.Tick.Raw}).");
        }

        // ---------- Visual ----------

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this))
            {
                if (change != nameof(State))
                {
                    continue;
                }
                OnLifeStateChanged?.Invoke(State);
                if (State == PlayerLifeState.Soul)
                {
                    OnBecameSoul?.Invoke();
                }
                else
                {
                    OnRespawned?.Invoke();
                }
            }
        }
    }
}
