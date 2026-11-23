using System.Collections.Generic;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Parte visual local del eco (host y clientes, en Render): parámetros del Animator a partir del estado
    // [Networked] de EnemyBrain (comparado en cada Render) y efectos del material de niebla (_HitFlash, _Stunned, _Dissolve).
    // El material se anima con una instancia temporal (de EnemyMaterialPool) solo mientras dura el efecto;
    // nunca con MaterialPropertyBlock (rompe el SRP Batcher). No toca la simulación.
    // El material base se puede cambiar (SetBaseMaterial: fase 2 de la Medusa Madre, F3-14) sin que los efectos lo
    // devuelvan al del prefab; al salir del pool se repone el del prefab.
    // Pegado a una plataforma móvil (EnemyBrain.PlatformId, p. ej. el Trepador en el faro): Speed es la velocidad
    // sobre la plataforma (también en vertical, en la pared) y el hijo visual se coloca con la pose local [Networked]
    // (EnemyBrain.PlatformLocalPosition/Rotation, interpolada) sobre la plataforma tal como se dibuja: pegado a la pared
    // sin tirones aunque el faro (LocalRenderTime) y el eco (NetworkTransform, RemoteRenderTime en los clientes) se
    // dibujen en instantes distintos. La raíz (colisiones, estado de red) no se toca.
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyVisual : NetworkBehaviour
    {
        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int AttackParam = Animator.StringToHash("Attack");
        private static readonly int HitParam = Animator.StringToHash("Hit");
        private static readonly int StunnedParam = Animator.StringToHash("Stunned");
        private static readonly int DieParam = Animator.StringToHash("Die");
        // Opcional en el controller: pegado a una pared/plataforma (si el Animator no lo tiene, no se escribe).
        private static readonly int ClimbingParam = Animator.StringToHash("Climbing");
        private const float PlatformBlendTime = 0.15f;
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
        // Material base del prefab (Awake): se repone al salir del pool (SetBaseMaterial lo cambia, p. ej. fase 2 de un jefe)
        private Material _prefabMaterial;
        // Brillo extra pedido desde fuera (0-1, p. ej. núcleo del jefe iluminado): se suma al destello
        private float _extraFlash;
        private Material _instance;
        private Material[] _swap;
        private Vector3 _lastPosition;
        private float _speed;
        private float _flash;
        private float _dissolve;
        private bool _dying;
        private bool _stunned;
        private bool _hasClimbingParam;
        private bool _spawned;
        // Pose visual sobre la plataforma
        private Transform _visualRoot;
        private Vector3 _visualLocalPosition;
        private Quaternion _visualLocalRotation = Quaternion.identity;
        private float _platformWeight;
        private bool _hasPlatformPose;
        private bool _visualMoved;
        private Vector3 _platformPosition;
        private Quaternion _platformRotation = Quaternion.identity;
        // Velocidad sobre la plataforma: último punto y su instante de red
        private IMovingPlatform _speedPlatform;
        private double _lastRenderTime;

        // Depuración (EnemyDebug.WallJitter): posición visual en el espacio del faro mientras ataca pegado a él.
        public static bool TrackWallJitter;
        public struct WallSample
        {
            public Vector3 Min;
            public Vector3 Max;
            public int Frames;
        }
        public static readonly Dictionary<NetworkId, WallSample> WallSamples = new Dictionary<NetworkId, WallSample>();

        private void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                if (animator.transform != transform && animator.transform.IsChildOf(transform))
                {
                    _visualRoot = animator.transform;
                    _visualLocalPosition = _visualRoot.localPosition;
                    _visualLocalRotation = _visualRoot.localRotation;
                }
                if (animator.runtimeAnimatorController != null)
                {
                    foreach (var parameter in animator.parameters)
                    {
                        if (parameter.nameHash == ClimbingParam && parameter.type == AnimatorControllerParameterType.Bool)
                        {
                            _hasClimbingParam = true;
                        }
                    }
                }
            }
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                if (_sourceMaterial == null && shared.Length > 0) _sourceMaterial = shared[0];
                _slots.Add(new Slot { Renderer = renderer, Shared = shared });
            }
            _prefabMaterial = _sourceMaterial;
        }

        // Material base actual (el que se instancia para destello, aturdido y disolución).
        public Material BaseMaterial => _sourceMaterial;

        // Cambia el material base de todos los renderers que usan el actual (fase 2 de un jefe, F3-14). Suelta antes la
        // instancia temporal: los efectos en curso siguen con una instancia del material nuevo y, al acabar, se restaura
        // el nuevo (no el del prefab). Solo visual, local.
        public void SetBaseMaterial(Material material)
        {
            if (material == null || material == _sourceMaterial)
            {
                return;
            }
            ReleaseMaterial();
            var previous = _sourceMaterial;
            for (var s = 0; s < _slots.Count; s++)
            {
                var slot = _slots[s];
                var shared = (Material[])slot.Shared.Clone();
                for (var i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == previous) shared[i] = material;
                }
                slot.Shared = shared;
                _slots[s] = slot;
                if (slot.Renderer != null) slot.Renderer.sharedMaterials = shared;
            }
            _sourceMaterial = material;
        }

        // Brillo extra (0-1) que se suma al destello de golpe mientras se mantenga (lo pone otro visual cada frame).
        public void SetExtraFlash(float amount)
        {
            _extraFlash = Mathf.Clamp01(amount);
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
            _spawned = true;
            _speedPlatform = null;
            ResetPlatformVisual();
            // Si aparece ya pegado (entrar tarde), la corrección entra sin fundido
            if (_brain.PlatformId.IsValid) _platformWeight = 1f;
            ReleaseMaterial();
            // Del pool: vuelve al material del prefab (un jefe en fase 2 lo cambia otra vez en su Render)
            _extraFlash = 0f;
            if (_prefabMaterial != null) SetBaseMaterial(_prefabMaterial);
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
            _spawned = false;
            ResetPlatformVisual();
            WallSamples.Remove(Object.Id);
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
            if (_hasClimbingParam && animator != null)
            {
                animator.SetBool(ClimbingParam, _brain.PlatformId.IsValid && !_dying);
            }
            ReadPlatformPose();
        }

        // Pose local sobre la plataforma interpolada al instante en que se dibuja este eco. Si en un frame no hay
        // interpolación válida se conserva la última (o, la primera vez, el último valor recibido).
        private void ReadPlatformPose()
        {
            if (!_brain.PlatformId.IsValid)
            {
                _hasPlatformPose = false;
                return;
            }
            var interpolator = new NetworkBehaviourBufferInterpolator(_brain);
            if (!interpolator.Valid)
            {
                if (!_hasPlatformPose)
                {
                    _platformPosition = _brain.PlatformLocalPosition;
                    _platformRotation = _brain.PlatformLocalRotation;
                    _hasPlatformPose = Quaternion.Dot(_platformRotation, _platformRotation) > 0.25f;
                }
                return;
            }
            var rotation = interpolator.Quaternion(nameof(EnemyBrain.PlatformLocalRotation));
            var length = Mathf.Sqrt(rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w);
            if (length < 0.5f)
            {
                return; // conserva la última pose
            }
            _platformPosition = interpolator.Vector3(nameof(EnemyBrain.PlatformLocalPosition));
            _platformRotation = new Quaternion(rotation.x / length, rotation.y / length, rotation.z / length, rotation.w / length);
            _hasPlatformPose = true;
        }

        // Solo visual. Después del Render de Fusion: la raíz ya está en su posición interpolada.
        private void LateUpdate()
        {
            if (!_spawned || _visualRoot == null || Object == null || !Object.IsValid)
            {
                return;
            }
            var platform = FindPlatform();
            if (platform is Component component && _hasPlatformPose)
            {
                // Pegado: pose local sobre el faro tal como se dibuja ahora (entra con un fundido corto)
                _platformWeight = Mathf.MoveTowards(_platformWeight, 1f, Time.deltaTime / PlatformBlendTime);
                var surface = component.transform;
                var position = surface.position + surface.rotation * _platformPosition;
                var rotation = surface.rotation * _platformRotation;
                _visualRoot.SetPositionAndRotation(Vector3.Lerp(transform.position, position, _platformWeight),
                    Quaternion.Slerp(transform.rotation, rotation, _platformWeight) * _visualLocalRotation);
                _visualMoved = true;
            }
            else if (_visualMoved)
            {
                // Suelto (cae, nada): vuelve a la raíz sin fundido (en ese instante coinciden a pocos cm)
                ResetPlatformVisual();
            }
            if (TrackWallJitter)
            {
                SampleWallJitter(platform);
            }
        }

        private IMovingPlatform FindPlatform()
        {
            var id = _brain.PlatformId;
            if (!id.IsValid || Runner == null || !Runner.TryFindBehaviour(id, out var behaviour))
            {
                return null;
            }
            return behaviour as IMovingPlatform;
        }

        private void ResetPlatformVisual()
        {
            _platformWeight = 0f;
            _visualMoved = false;
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _visualLocalPosition;
                _visualRoot.localRotation = _visualLocalRotation;
            }
        }

        // Rango de la posición visual en el espacio del faro (tal como se dibuja) mientras ataca: ~0 = pegado sin tirones.
        private void SampleWallJitter(IMovingPlatform platform)
        {
            if (!(platform is Component component) || _brain.State != EnemyState.Attack)
            {
                return;
            }
            var visual = _visualRoot != null ? _visualRoot.position : transform.position;
            var local = component.transform.InverseTransformPoint(visual);
            var id = Object.Id;
            if (!WallSamples.TryGetValue(id, out var sample) || sample.Frames == 0)
            {
                sample = new WallSample { Min = local, Max = local, Frames = 0 };
            }
            sample.Min = Vector3.Min(sample.Min, local);
            sample.Max = Vector3.Max(sample.Max, local);
            sample.Frames++;
            WallSamples[id] = sample;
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

        // Speed = velocidad horizontal real (interpolada) en m/s. Pegado a una plataforma: velocidad sobre ella (3D).
        private void UpdateSpeed(float dt)
        {
            var position = transform.position;
            var platform = FindPlatform();
            // Instante de red en que se dibuja la raíz (host: local; cliente: remoto)
            var renderTime = Object.IsInSimulation ? Runner.LocalRenderTime : Runner.RemoteRenderTime;
            Vector3 delta;
            if (platform != null && platform == _speedPlatform)
            {
                delta = position - platform.MovePointAtTime(_lastPosition, _lastRenderTime, renderTime);
            }
            else
            {
                delta = position - _lastPosition;
                delta.y = 0f;
            }
            _speedPlatform = platform;
            _lastPosition = position;
            _lastRenderTime = renderTime;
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

            var flash = _dying ? _flash : Mathf.Max(_flash, _extraFlash);
            var active = flash > 0f || _stunned || _dying;
            if (!active)
            {
                ReleaseMaterial();
                return;
            }
            if (_instance == null) AcquireMaterial();
            if (_instance == null) return;
            _instance.SetFloat(HitFlashId, flash);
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
