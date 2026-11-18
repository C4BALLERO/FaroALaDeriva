using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Parte visual local del eco (host y clientes, en Render): parámetros del Animator a partir del estado
    // [Networked] de EnemyBrain (comparado en cada Render) y efectos del material de niebla (_HitFlash, _Stunned, _Dissolve).
    // El material se anima con una instancia temporal (de EnemyMaterialPool) solo mientras dura el efecto;
    // nunca con MaterialPropertyBlock (rompe el SRP Batcher). No toca la simulación.
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyVisual : NetworkBehaviour
    {
        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int AttackParam = Animator.StringToHash("Attack");
        private static readonly int HitParam = Animator.StringToHash("Hit");
        private static readonly int StunnedParam = Animator.StringToHash("Stunned");
        private static readonly int DieParam = Animator.StringToHash("Die");
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
        private static readonly int StunnedId = Shader.PropertyToID("_Stunned");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

        [Tooltip("Animator del prefab visual (vacío = el primero de los hijos).")]
        [SerializeField] private Animator animator;

        private struct Slot
        {
            public Renderer Renderer;
            public Material[] Shared;
        }

        private EnemyBrain _brain;
        // Últimos valores vistos del estado de red del cerebro (se comparan en cada Render)
        private int _seenHits;
        private int _seenAttacks;
        private EnemyState _seenState;
        private readonly List<Slot> _slots = new List<Slot>();
        private Material _sourceMaterial;
        private Material _instance;
        private Material[] _swap;
        private Vector3 _lastPosition;
        private float _speed;
        private float _flash;
        private float _dissolve;
        private bool _dying;
        private bool _stunned;

        private void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                if (_sourceMaterial == null && shared.Length > 0) _sourceMaterial = shared[0];
                _slots.Add(new Slot { Renderer = renderer, Shared = shared });
            }
        }

        public override void Spawned()
        {
            _seenHits = _brain.HitCount;
            _seenAttacks = _brain.AttackCount;
            _seenState = _brain.State;
            _lastPosition = transform.position;
            _speed = 0f;
            _flash = 0f;
            _dissolve = 0f;
            _dying = false;
            _stunned = false;
            ReleaseMaterial();
            if (animator != null)
            {
                animator.Rebind();
                // Cada eco empieza su ciclo en un punto distinto: el grupo no salta a la vez (solo local)
                animator.Play(IdleState, 0, Random.value);
                animator.SetFloat(SpeedParam, 0f);
            }
            // Un cliente que entra tarde ve el estado actual
            ApplyState(_brain.State, true);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ReleaseMaterial();
        }

        public override void Render()
        {
            if (_brain.State != _seenState)
            {
                _seenState = _brain.State;
                ApplyState(_seenState, false);
            }
            if (_brain.HitCount != _seenHits)
            {
                _seenHits = _brain.HitCount;
                OnHit();
            }
            if (_brain.AttackCount != _seenAttacks)
            {
                _seenAttacks = _brain.AttackCount;
                OnAttack();
            }

            var dt = Time.deltaTime;
            UpdateSpeed(dt);
            UpdateMaterial(dt);
        }

        private void OnHit()
        {
            if (_dying) return;
            _flash = 1f;
            if (animator != null) animator.SetTrigger(HitParam);
        }

        private void OnAttack()
        {
            if (animator == null || _dying) return;
            if (_stunned)
            {
                animator.ResetTrigger(AttackParam);
                return;
            }
            animator.SetTrigger(AttackParam);
        }

        private void ApplyState(EnemyState state, bool immediate)
        {
            _stunned = state == EnemyState.Stunned;
            if (animator != null)
            {
                animator.SetBool(StunnedParam, _stunned);
                if (_stunned) animator.ResetTrigger(AttackParam);
            }
            if (state == EnemyState.Dead && !_dying)
            {
                _dying = true;
                if (animator != null)
                {
                    animator.ResetTrigger(AttackParam);
                    animator.ResetTrigger(HitParam);
                    animator.SetTrigger(DieParam);
                }
                // Entrando tarde a mitad de una muerte: casi disuelto
                if (immediate) _dissolve = 0.5f;
                // Botín soltado: evento local para VFX/audio (no se repite al entrar tarde)
                else if (_brain.LootDropped > 0 && _brain.Data != null && _brain.Data.lootItem != null)
                {
                    EnemyLoot.RaiseLootDropped(transform.position, _brain.Data.lootItem.Id, _brain.LootDropped);
                }
            }
        }

        // Speed = velocidad horizontal real (interpolada) en m/s.
        private void UpdateSpeed(float dt)
        {
            var position = transform.position;
            var delta = position - _lastPosition;
            delta.y = 0f;
            _lastPosition = position;
            if (dt <= 0f) return;
            var raw = _dying || _stunned ? 0f : delta.magnitude / dt;
            var damping = _brain.Data != null ? _brain.Data.animatorSpeedDamping : 0.08f;
            _speed = damping > 0f ? Mathf.Lerp(_speed, raw, 1f - Mathf.Exp(-dt / damping)) : raw;
            if (animator != null) animator.SetFloat(SpeedParam, _speed < 0.05f ? 0f : _speed);
        }

        private void UpdateMaterial(float dt)
        {
            var data = _brain.Data;
            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt / (data != null ? data.hitFlashDuration : 0.18f));
            }
            if (_dying)
            {
                _dissolve = Mathf.Min(1f, _dissolve + dt / Mathf.Max(0.05f, data != null ? data.deathDuration : 0.8f));
            }

            var active = _flash > 0f || _stunned || _dying;
            if (!active)
            {
                ReleaseMaterial();
                return;
            }
            if (_instance == null) AcquireMaterial();
            if (_instance == null) return;
            _instance.SetFloat(HitFlashId, _flash);
            _instance.SetFloat(StunnedId, _stunned ? 1f : 0f);
            _instance.SetFloat(DissolveId, _dissolve);
        }

        private void AcquireMaterial()
        {
            if (_sourceMaterial == null) return;
            _instance = EnemyMaterialPool.Get(_sourceMaterial);
            foreach (var slot in _slots)
            {
                if (slot.Renderer == null) continue;
                var count = slot.Shared.Length;
                if (_swap == null || _swap.Length != count) _swap = new Material[count];
                for (var i = 0; i < count; i++)
                {
                    _swap[i] = slot.Shared[i] == _sourceMaterial ? _instance : slot.Shared[i];
                }
                slot.Renderer.sharedMaterials = _swap;
            }
        }

        // Devuelve el sharedMaterial original y la instancia al pool.
        private void ReleaseMaterial()
        {
            if (_instance == null) return;
            foreach (var slot in _slots)
            {
                if (slot.Renderer != null) slot.Renderer.sharedMaterials = slot.Shared;
            }
            EnemyMaterialPool.Release(_sourceMaterial, _instance);
            _instance = null;
        }
    }
}
