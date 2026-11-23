using System;
using System.Collections.Generic;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Parte visual local de la Medusa Madre (host y clientes, en Render), además de EnemyVisual (Speed, Attack, Hit,
    // Stunned, Die y efectos del material). Lee BossPhases ([Networked]) y:
    //   - Fase 2: Phase2 = true y material Eco_MedusaMadre_Fase2 (EnemyVisual.SetBaseMaterial: los destellos ya no la
    //     devuelven al de la fase 1). PhaseChange solo si la ve cambiar (quien entra tarde pone el bool sin la animación).
    //   - Summon al empezar una invocación o una lluvia de niebla (el golpe lo dispara EnemyVisual con AttackCount).
    //   - Marcas de aviso en la cubierta (discos con el material de la fase, hijos del faro) y proyectiles de niebla.
    //   - Brillo del núcleo mientras la luz lo toca (EnemyVisual.SetExtraFlash).
    // Eventos C# locales para audio/VFX (@audio): OnAttackTelegraph, OnAttackImpact, OnWeakPointLitChanged, OnPhase2Started.
    // Marcas y proyectiles son placeholders (primitivas con el material de la Medusa) hasta que @audio haga los VFX.
    [RequireComponent(typeof(BossPhases))]
    [RequireComponent(typeof(EnemyVisual))]
    public class MedusaMadreVisual : NetworkBehaviour
    {
        private static readonly int Phase2Param = Animator.StringToHash("Phase2");
        private static readonly int PhaseChangeParam = Animator.StringToHash("PhaseChange");
        private static readonly int SummonParam = Animator.StringToHash("Summon");

        [SerializeField] private Material phase2Material;
        [Tooltip("Altura sobre la cubierta de las marcas de aviso.")]
        [SerializeField] private float markerLift = 0.04f;
        [Tooltip("Diámetro de cada proyectil de niebla.")]
        [SerializeField] private float orbSize = 0.8f;
        [Tooltip("Altura extra del arco de los proyectiles.")]
        [SerializeField] private float orbArc = 4f;

        // Todas las instancias, en local (para @audio / VFX)
        public static event Action<MedusaMadreVisual, MedusaAttack> OnAttackTelegraph;
        // Golpe de tentáculos o lluvia: impacto; invocación: suelta las Chispas. Posición: la Medusa.
        public static event Action<MedusaMadreVisual, MedusaAttack, Vector3> OnAttackImpact;
        public static event Action<MedusaMadreVisual, bool> OnWeakPointLitChanged;
        public static event Action<MedusaMadreVisual> OnPhase2Started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnAttackTelegraph = null;
            OnAttackImpact = null;
            OnWeakPointLitChanged = null;
            OnPhase2Started = null;
        }

        private BossPhases _phases;
        private EnemyVisual _visual;
        private EnemyBrain _brain;
        private MedusaMadreBehaviour _behaviour;
        private Animator _animator;
        private Transform _summonOrigin;
        private int _seenPhase;
        private int _seenSerial;
        private bool _impactRaised;
        private bool _seenLit;
        private bool _phase2Applied;
        private bool _spawned;
        private readonly List<Renderer> _markers = new List<Renderer>(BossPhases.MaxMarkers);
        private readonly List<Renderer> _orbs = new List<Renderer>(BossPhases.MaxMarkers);
        private readonly Vector3[] _orbFrom = new Vector3[BossPhases.MaxMarkers];

        public int VisibleMarkers { get; private set; }
        public int VisibleOrbs { get; private set; }

        private void Awake()
        {
            _phases = GetComponent<BossPhases>();
            _visual = GetComponent<EnemyVisual>();
            _brain = GetComponent<EnemyBrain>();
            _behaviour = GetComponent<MedusaMadreBehaviour>();
            _animator = GetComponentInChildren<Animator>(true);
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "SummonOrigin") _summonOrigin = t;
            }
        }

        public override void Spawned()
        {
            _seenPhase = _phases.Phase;
            _seenSerial = _phases.AttackSerial;
            _impactRaised = true; // un ataque que ya estaba en curso al entrar no suena
            _seenLit = false;
            _phase2Applied = false;
            _spawned = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _spawned = false;
            HideFrom(_markers, 0);
            HideFrom(_orbs, 0);
            VisibleMarkers = 0;
            VisibleOrbs = 0;
        }

        private void OnDestroy()
        {
            foreach (var r in _markers) if (r != null) Destroy(r.gameObject);
            foreach (var r in _orbs) if (r != null) Destroy(r.gameObject);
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
            UpdateWeakPoint(dying);
        }

        // ---------- Fase ----------

        private void UpdatePhase(bool dying)
        {
            var phase = (int)_phases.Phase;
            var phase2 = phase >= 1;
            // El bool se escribe cada frame: EnemyVisual hace Rebind al salir del pool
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
                if (phase == 1) OnPhase2Started?.Invoke(this);
            }
        }

        // ---------- Ataques ----------

        private void UpdateAttack(float renderTick, bool dying)
        {
            var kind = (MedusaAttack)_phases.AttackKind;
            if (_phases.AttackSerial != _seenSerial)
            {
                _seenSerial = _phases.AttackSerial;
                _impactRaised = false;
                // Llega tarde (el ataque ya acabó): no se anima
                if (kind != MedusaAttack.None && !dying && renderTick < Mathf.Max(_phases.AttackEndTick, _phases.AttackReleaseTick))
                {
                    if ((kind == MedusaAttack.Summon || kind == MedusaAttack.Rain) && _animator != null)
                    {
                        _animator.SetTrigger(SummonParam);
                    }
                    OnAttackTelegraph?.Invoke(this, kind);
                }
                // Origen de los proyectiles: SummonOrigin tal como se dibuja ahora
                for (var i = 0; i < _orbFrom.Length; i++)
                {
                    _orbFrom[i] = _summonOrigin != null ? _summonOrigin.position : transform.position + Vector3.up * 3.8f;
                }
            }
            if (_impactRaised || kind == MedusaAttack.None || dying)
            {
                return;
            }
            var eventTick = kind == MedusaAttack.Summon ? _phases.AttackReleaseTick : _phases.AttackImpactTick;
            if (eventTick > 0 && renderTick >= eventTick)
            {
                _impactRaised = true;
                OnAttackImpact?.Invoke(this, kind, transform.position);
            }
            if (kind == MedusaAttack.Rain && renderTick < _phases.AttackReleaseTick && _summonOrigin != null)
            {
                for (var i = 0; i < _orbFrom.Length; i++) _orbFrom[i] = _summonOrigin.position;
            }
        }

        // Discos de aviso sobre la cubierta y, en la lluvia, los proyectiles en vuelo.
        private void UpdateMarkers(float renderTick, bool dying)
        {
            var kind = (MedusaAttack)_phases.AttackKind;
            var count = dying || kind == MedusaAttack.None ? 0 : Mathf.Min(_phases.MarkerCount, BossPhases.MaxMarkers);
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
                var marker = GetOrCreate(_markers, i, PrimitiveType.Cylinder, "MedusaMarca", faro);
                if (marker.sharedMaterial != material) marker.sharedMaterial = material;
                var m = _phases.Markers[i];
                // Crece durante el aviso; tras el impacto (tentáculos sobre la cubierta) late a tamaño completo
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

            // Proyectiles: de SummonOrigin a cada marca entre la suelta y el impacto
            var orbs = 0;
            if (kind == MedusaAttack.Rain && count > 0 && !afterImpact && renderTick >= _phases.AttackReleaseTick)
            {
                var release = _phases.AttackReleaseTick;
                var p = Mathf.Clamp01((renderTick - release) / Mathf.Max(1f, impact - release));
                for (var i = 0; i < count; i++)
                {
                    var orb = GetOrCreate(_orbs, i, PrimitiveType.Sphere, "MedusaNiebla", null);
                    if (orb.sharedMaterial != material) orb.sharedMaterial = material;
                    var m = _phases.Markers[i];
                    var to = faro.TransformPoint(new Vector3(m.x, deckHeight, m.z));
                    var position = Vector3.Lerp(_orbFrom[i], to, p) + Vector3.up * (orbArc * 4f * p * (1f - p));
                    orb.transform.SetPositionAndRotation(position, Quaternion.identity);
                    orb.transform.localScale = Vector3.one * orbSize;
                    if (!orb.enabled) orb.enabled = true;
                    orbs++;
                }
            }
            HideFrom(_orbs, orbs);
            VisibleOrbs = orbs;
        }

        private void UpdateWeakPoint(bool dying)
        {
            var lit = _phases.WeakPointLit && !dying;
            if (lit != _seenLit)
            {
                _seenLit = lit;
                OnWeakPointLitChanged?.Invoke(this, lit);
            }
            // El núcleo "arde": brillo que late mientras la luz lo toca
            _visual.SetExtraFlash(lit ? 0.25f + 0.2f * Mathf.Sin(Time.time * 18f) : 0f);
        }

        // ---------- Utilidades ----------

        // Tick (con fracción) en que se dibuja la Medusa: host = local; cliente = remoto (como EnemyVisual).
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
            // Puede haberse destruido con su padre (el faro, al cambiar de escena)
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
