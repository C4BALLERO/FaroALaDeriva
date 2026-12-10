using System;
using System.Collections.Generic;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Parte visual local del Capitán de Niebla (F4-11). Lee BossPhases ([Networked]) y EnemyVisual:
    //   - Fase 2: Phase2 = true y material de fase 2 (EnemyVisual.SetBaseMaterial).
    //   - Marcas de aviso en la cubierta (discos con el material de la fase, hijos del faro).
    //   - Brillo visual del tajo mientras el Capitán se prepara.
    // Eventos C# locales para audio/VFX (@audio): OnAttackTelegraph, OnAttackImpact, OnPhase2Started.
    [RequireComponent(typeof(BossPhases))]
    [RequireComponent(typeof(EnemyVisual))]
    public class CapitanNieblaVisual : NetworkBehaviour
    {
        private static readonly int Phase2Param = Animator.StringToHash("Phase2");
        private static readonly int PhaseChangeParam = Animator.StringToHash("PhaseChange");
        private static readonly int SummonParam = Animator.StringToHash("Summon");

        [SerializeField] private Material phase2Material;
        [Tooltip("Altura sobre la cubierta de las marcas de aviso.")]
        [SerializeField] private float markerLift = 0.04f;
        [Tooltip("Diámetro de cada marca de aviso del tajo.")]
        [SerializeField] private float markerSize = 2.2f;

        // Todas las instancias, en local (para @audio / VFX)
        public static event Action<CapitanNieblaVisual, CapitanAttack> OnAttackTelegraph;
        // Golpe de niebla: impacto; invocación: suelta los ecos. Posición: el Capitán.
        public static event Action<CapitanNieblaVisual, CapitanAttack, Vector3> OnAttackImpact;
        public static event Action<CapitanNieblaVisual, bool> OnPhase2Started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnAttackTelegraph = null;
            OnAttackImpact = null;
            OnPhase2Started = null;
        }

        private BossPhases _phases;
        private EnemyVisual _visual;
        private EnemyBrain _brain;
        private CapitanNieblaBehaviour _behaviour;
        private Animator _animator;
        private int _seenPhase;
        private int _seenSerial;
        private bool _impactRaised;
        private bool _phase2Applied;
        private bool _spawned;
        private readonly List<Renderer> _markers = new List<Renderer>(BossPhases.MaxMarkers);

        public int VisibleMarkers { get; private set; }

        private void Awake()
        {
            _phases = GetComponent<BossPhases>();
            _visual = GetComponent<EnemyVisual>();
            _brain = GetComponent<EnemyBrain>();
            _behaviour = GetComponent<CapitanNieblaBehaviour>();
            _animator = GetComponentInChildren<Animator>(true);
        }

        public override void Spawned()
        {
            _seenPhase = _phases.Phase;
            _seenSerial = _phases.AttackSerial;
            _impactRaised = true;
            _phase2Applied = false;
            _spawned = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _spawned = false;
            HideFrom(_markers, 0);
            VisibleMarkers = 0;
        }

        private void OnDestroy()
        {
            foreach (var r in _markers) if (r != null) Destroy(r.gameObject);
        }

        public override void Render()
        {
            if (!_spawned)
            {
                return;
            }
            var dying = _brain.IsDead;
            UpdatePhase(dying);
            var renderTick = RenderTick();
            UpdateAttack(renderTick, dying);
            UpdateMarkers(renderTick, dying);
        }

        private void UpdatePhase(bool dying)
        {
            var phase = (int)_phases.Phase;
            var phase2 = phase >= 1;
            if (_animator != null) _animator.SetBool(Phase2Param, phase2);
            if (phase2 && !_phase2Applied && phase2Material != null)
            {
                _visual.SetBaseMaterial(phase2Material);
                _phase2Applied = true;
            }
            if (phase == _seenPhase)
            {
                return;
            }
            var live = phase > _seenPhase && !dying;
            _seenPhase = phase;
            if (live)
            {
                if (_animator != null) _animator.SetTrigger(PhaseChangeParam);
                if (phase == 1) OnPhase2Started?.Invoke(this, true);
            }
        }

        private void UpdateAttack(float renderTick, bool dying)
        {
            var kind = (CapitanAttack)_phases.AttackKind;
            if (_phases.AttackSerial != _seenSerial)
            {
                _seenSerial = _phases.AttackSerial;
                _impactRaised = false;
                if (kind != CapitanAttack.None && !dying && renderTick < Mathf.Max(_phases.AttackEndTick, _phases.AttackReleaseTick))
                {
                    if (kind == CapitanAttack.Summon && _animator != null)
                    {
                        _animator.SetTrigger(SummonParam);
                    }
                    OnAttackTelegraph?.Invoke(this, kind);
                }
            }
            if (_impactRaised || kind == CapitanAttack.None || dying)
            {
                return;
            }
            var eventTick = kind == CapitanAttack.Summon ? _phases.AttackReleaseTick : _phases.AttackImpactTick;
            if (eventTick > 0 && renderTick >= eventTick)
            {
                _impactRaised = true;
                OnAttackImpact?.Invoke(this, kind, transform.position);
            }
        }

        private void UpdateMarkers(float renderTick, bool dying)
        {
            var kind = (CapitanAttack)_phases.AttackKind;
            var count = dying || kind == CapitanAttack.None ? 0 : Mathf.Min(_phases.MarkerCount, BossPhases.MaxMarkers);
            var faro = FaroTransform();
            var deckHeight = _behaviour != null && _behaviour.Deck != null ? _behaviour.Deck.deckHeight : 1.2f;
            if (faro == null || renderTick > _phases.AttackEndTick + 1)
            {
                count = 0;
            }
            var start = _phases.AttackStartTick;
            var impact = Mathf.Max(start + 1, _phases.AttackImpactTick);
            var warn = Mathf.Clamp01((renderTick - start) / (impact - start));
            var afterImpact = renderTick >= impact;
            var material = _visual.BaseMaterial;
            for (var i = 0; i < count; i++)
            {
                var marker = GetOrCreate(_markers, i, PrimitiveType.Cylinder, "CapitanMarca", faro);
                if (marker.sharedMaterial != material) marker.sharedMaterial = material;
                var m = _phases.Markers[i];
                var scale = afterImpact ? 0.9f + 0.1f * Mathf.Sin(Time.time * 12f) : Mathf.Lerp(0.35f, 1f, warn);
                var diameter = m.y * 2f * scale;
                var t = marker.transform;
                if (t.parent != faro) t.SetParent(faro, false);
                t.localPosition = new Vector3(m.x, deckHeight + markerLift, m.z);
                t.localRotation = Quaternion.identity;
                t.localScale = new Vector3(diameter, 0.01f, diameter);
                if (!marker.enabled) marker.enabled = true;
            }
            HideFrom(_markers, count);
            VisibleMarkers = count;
        }

        private float RenderTick()
        {
            var time = Object.IsInSimulation ? Runner.LocalRenderTime : Runner.RemoteRenderTime;
            return (float)(time / Runner.DeltaTime);
        }

        private static Transform FaroTransform()
        {
            var state = LighthouseState.Instance;
            return state != null ? state.transform : null;
        }

        private static Renderer GetOrCreate(List<Renderer> list, int index, PrimitiveType type, string label, Transform parent)
        {
            while (list.Count <= index)
            {
                list.Add(null);
            }
            if (list[index] == null)
            {
                list[index] = CreatePrimitive(type, $"{label}_{index}", parent);
            }
            return list[index];
        }

        private static Renderer CreatePrimitive(PrimitiveType type, string label, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = label;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            if (parent != null) go.transform.SetParent(parent, false);
            return renderer;
        }

        private static void HideFrom(List<Renderer> list, int from)
        {
            for (var i = from; i < list.Count; i++)
            {
                if (list[i] != null && list[i].enabled) list[i].enabled = false;
            }
        }
    }
}
