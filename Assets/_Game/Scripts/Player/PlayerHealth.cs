using System;
using FaroALaDeriva.Combat;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Vida del guardafaros (0..max, GDD: 100). Solo el host (StateAuthority) la cambia; los clientes la leen
    // (no se predice: el cliente dueño ve el daño cuando llega el estado del host).
    // Daño con invulnerabilidad breve tras cada golpe y regeneración lenta opcional. A 0 el jugador cae
    // como Alma (PlayerLife, F2-02): la vida se queda a 0 sin regenerar hasta que PlayerLife lo reaparece
    // y llama a RestoreFull.
    public class PlayerHealth : NetworkBehaviour, IDamageable
    {
        [SerializeField] private PlayerConfig settings;

        [Networked] public float Health { get; private set; }
        // Tras un golpe no recibe más daño hasta que expira (varios golpes del mismo tick no se suman).
        [Networked] private TickTimer Invulnerability { get; set; }
        // Tras un golpe no se regenera hasta que expira.
        [Networked] private TickTimer RegenDelay { get; set; }
        // Contadores para los eventos visuales: un golpe letal deja la vida igual en el mismo tick
        // (vuelve al máximo) y no se notaría mirando solo Health.
        [Networked] private int DamageCount { get; set; }
        [Networked] private float LastDamage { get; set; }
        [Networked] private int DepletedCount { get; set; }

        // Visual (HUD, audio, efectos). Se lanzan en Render cuando cambia el estado de red, en cada instancia.
        public event Action<float, float> OnHealthChanged; // (actual, máxima)
        public event Action<float> OnDamaged;              // cantidad del último golpe
        public event Action OnDepleted;                    // la vida llegó a 0

        public float MaxHealth => settings.maxHealth;
        public float Normalized => settings.maxHealth > 0f ? Health / settings.maxHealth : 0f;
        public bool IsDepleted => Health <= 0f;
        public bool IsInvulnerable => Object != null && Object.IsValid && !Invulnerability.ExpiredOrNotRunning(Runner);

        // Vivo: con vida y fuera del estado Alma (objetivo válido para los ecos).
        public bool IsAlive => Object != null && Object.IsValid && !IsDepleted && (_life == null || !_life.IsSoul);

        public bool CanReceiveDamage => IsAlive && !IsInvulnerable;

        private PlayerLife _life;
        private ChangeDetector _changes;
        private PropertyReader<int> _damageCountReader;
        private PropertyReader<int> _depletedCountReader;

        private void Awake()
        {
            _life = GetComponent<PlayerLife>();
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                Health = settings.maxHealth;
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _damageCountReader = GetPropertyReader<int>(nameof(DamageCount));
            _depletedCountReader = GetPropertyReader<int>(nameof(DepletedCount));
            OnHealthChanged?.Invoke(Health, settings.maxHealth);
        }

        // ---------- API de daño (solo host) ----------

        public bool ApplyDamage(float amount, DamageSource source)
        {
            if (Object == null || !Object.IsValid || !HasStateAuthority || !(amount > 0f) || !CanReceiveDamage)
            {
                return false;
            }

            var applied = Mathf.Min(amount, Health);
            Health -= applied;
            LastDamage = applied;
            DamageCount++;
            Invulnerability = TickTimer.CreateFromSeconds(Runner, settings.damageInvulnerability);
            RegenDelay = TickTimer.CreateFromSeconds(Runner, settings.healthRegenDelay);
            Debug.Log($"[PlayerHealth] {Object.InputAuthority} recibe {applied:F1} de {source}: vida {Health:F1}/{settings.maxHealth:F0} " +
                      $"(tick {Runner.Tick.Raw}).");

            if (Health <= 0f)
            {
                OnHealthDepleted(source);
            }
            return true;
        }

        // Cura (> 0) hasta el máximo. Solo host. Devuelve true si cambió la vida. Al Alma no se le cura.
        public bool Heal(float amount)
        {
            if (Object == null || !Object.IsValid || !HasStateAuthority || !(amount > 0f)
                || !IsAlive || Health >= settings.maxHealth)
            {
                return false;
            }
            Health = Mathf.Min(settings.maxHealth, Health + amount);
            return true;
        }

        // Único punto de "vida a 0": cae como Alma (PlayerLife). La vida se queda a 0 hasta reaparecer.
        private void OnHealthDepleted(DamageSource source)
        {
            Health = 0f;
            DepletedCount++;
            RegenDelay = default;
            Invulnerability = default;
            if (_life != null)
            {
                _life.EnterSoul(source);
            }
            else
            {
                Debug.LogError("[PlayerHealth] Falta PlayerLife: el jugador se queda sin vida y sin reaparecer.", this);
            }
        }

        // Host: vida llena al reaparecer (lo llama PlayerLife), con un margen de invulnerabilidad.
        public void RestoreFull()
        {
            if (Object == null || !Object.IsValid || !HasStateAuthority)
            {
                return;
            }
            Health = settings.maxHealth;
            RegenDelay = default;
            Invulnerability = settings.respawnInvulnerability > 0f
                ? TickTimer.CreateFromSeconds(Runner, settings.respawnInvulnerability)
                : default;
        }

        // ---------- Regeneración (host) ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !settings.healthRegenEnabled || !IsAlive || Health >= settings.maxHealth
                || !RegenDelay.ExpiredOrNotRunning(Runner))
            {
                return;
            }
            Health = Mathf.Min(settings.maxHealth, Health + settings.healthRegenPerSecond * Runner.DeltaTime);
        }

        // ---------- Pruebas ----------

        // Solo pruebas (editor o development build): daña a este jugador pasando por el host.
        // Desde el cliente dueño se envía por RPC; en el host se aplica directamente.
        public void DebugDamage(float amount)
        {
            if (!Debug.isDebugBuild || Object == null || !Object.IsValid)
            {
                return;
            }
            if (HasStateAuthority)
            {
                ApplyDamage(amount, new DamageSource(DamageKind.Debug));
            }
            else if (HasInputAuthority)
            {
                RPC_DebugDamage(amount);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_DebugDamage(float amount)
        {
            if (Debug.isDebugBuild)
            {
                ApplyDamage(amount, new DamageSource(DamageKind.Debug));
            }
        }

        // ---------- Visual ----------

        public override void Render()
        {
            var healthChanged = false;
            var damaged = false;
            var depleted = false;
            foreach (var change in _changes.DetectChanges(this, out var previous, out var current))
            {
                switch (change)
                {
                    case nameof(Health):
                        healthChanged = true;
                        break;
                    case nameof(DamageCount):
                        var (damageBefore, damageAfter) = _damageCountReader.Read(previous, current);
                        damaged = damageAfter > damageBefore;
                        break;
                    case nameof(DepletedCount):
                        var (depletedBefore, depletedAfter) = _depletedCountReader.Read(previous, current);
                        depleted = depletedAfter > depletedBefore;
                        break;
                }
            }

            if (damaged)
            {
                OnDamaged?.Invoke(LastDamage);
            }
            if (depleted)
            {
                OnDepleted?.Invoke();
            }
            if (healthChanged || damaged)
            {
                OnHealthChanged?.Invoke(Health, settings.maxHealth);
            }
        }
    }
}
