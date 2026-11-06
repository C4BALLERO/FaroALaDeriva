using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Plataformas móviles (faro, botes).
    // Simulación: si el jugador estaba apoyado sobre una IMovingPlatform, hereda el desplazamiento de la
    // plataforma entre el tick anterior y el actual antes de moverse. Se llama desde
    // PlayerMovement.FixedUpdateNetwork: es determinista (pose de la plataforma = f(tick), posición y Grounded
    // del tick anterior), así que vale para la predicción y la re-simulación del cliente.
    // Se hereda la posición completa (también el pequeño desplazamiento lateral del balanceo) pero no la
    // rotación: el balanceo no gira en yaw y la cápsula del CharacterController va siempre vertical.
    // Visual: en un cliente, los compañeros (proxies) se dibujan en RemoteRenderTime y la plataforma en
    // LocalRenderTime. Para que no floten ni se hundan, solo el hijo visual se lleva al instante de la
    // plataforma; la raíz (colisiones, estado de red) no se toca.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerPlatformRider : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        [Tooltip("Hijo visual del jugador (el mismo que usa PlayerVisual). Solo se desplaza en los proxies.")]
        [SerializeField] private Transform visualRoot;

        // Valores de reserva si falta PlayerConfig.
        private const float DefaultProbeDistance = 0.3f;
        private const float DefaultVisualBlendTime = 0.15f;

        private const int MaxHits = 8;
        private readonly RaycastHit[] _hits = new RaycastHit[MaxHits];
        private CharacterController _controller;
        private bool _spawned;
        private float _visualWeight;
        private IMovingPlatform _visualPlatform;

        // Plataforma bajo los pies al empezar el último tick simulado (null = suelo fijo o en el aire).
        public IMovingPlatform CurrentPlatform { get; private set; }

        // La misma plataforma, replicada para que los proxies sepan si van encima (vacío = ninguna).
        [Networked] public NetworkBehaviourId PlatformId { get; private set; }

        private float ProbeDistance => settings != null ? settings.platformProbeDistance : DefaultProbeDistance;
        private float VisualBlendTime => settings != null ? settings.platformVisualBlendTime : DefaultVisualBlendTime;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        public override void Spawned()
        {
            _spawned = true;
            // Si aparece ya sobre una plataforma, la corrección visual de los proxies entra sin fundido.
            if (PlatformId.IsValid)
            {
                _visualWeight = 1f;
            }
            if (settings == null)
            {
                Debug.LogWarning("[PlatformRider] Falta PlayerConfig: se usan valores por defecto.", this);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _spawned = false;
            ResetVisual();
        }

        // Solo host, al crear el jugador (callback de Runner.Spawn): aparece apoyado en esta plataforma.
        public void SetInitialPlatform(NetworkBehaviour platform)
        {
            PlatformId = platform is IMovingPlatform ? platform.Id : default;
        }

        // wasGrounded: Grounded del tick anterior (estado de red del NetworkCharacterController).
        public void Carry(bool wasGrounded)
        {
            CurrentPlatform = wasGrounded ? FindPlatformBelow() : null;
            PlatformId = CurrentPlatform is NetworkBehaviour behaviour ? behaviour.Id : default;
            if (CurrentPlatform == null)
            {
                return;
            }

            int tick = Runner.Tick;
            var position = transform.position;
            var carried = CurrentPlatform.MovePoint(position, tick - 1, tick);
            if ((carried - position).sqrMagnitude < 1e-10f)
            {
                return;
            }
            // Se desactiva el CharacterController para que no conserve su posición interna (como Teleport).
            _controller.enabled = false;
            transform.position = carried;
            _controller.enabled = true;
        }

        // Solo visual. Después del Render de Fusion: la raíz ya está en su posición interpolada.
        private void LateUpdate()
        {
            if (!_spawned || visualRoot == null)
            {
                return;
            }
            // Host y cliente dueño: jugador y plataforma ya se dibujan en el mismo instante.
            if (Object.IsInSimulation)
            {
                ResetVisual();
                return;
            }

            IMovingPlatform platform = null;
            if (PlatformId.IsValid && Runner.TryFindBehaviour(PlatformId, out var behaviour))
            {
                platform = behaviour as IMovingPlatform;
            }
            if (platform != null)
            {
                _visualPlatform = platform;
            }
            // Al saltar o aterrizar el ajuste entra y sale suave (sin saltos de unos cm).
            var blend = VisualBlendTime;
            var target = platform != null ? 1f : 0f;
            _visualWeight = blend > 0f ? Mathf.MoveTowards(_visualWeight, target, Time.deltaTime / blend) : target;
            if (_visualWeight <= 0f || _visualPlatform == null)
            {
                ResetVisual();
                return;
            }

            var root = transform.position;
            var moved = _visualPlatform.MovePointAtTime(root, Runner.RemoteRenderTime, Runner.LocalRenderTime);
            visualRoot.position = root + (moved - root) * _visualWeight;
        }

        private void ResetVisual()
        {
            _visualWeight = 0f;
            _visualPlatform = null;
            if (visualRoot != null)
            {
                visualRoot.localPosition = Vector3.zero;
            }
        }

        // Esfera desde el centro de la cápsula hacia abajo hasta un poco por debajo de los pies.
        private IMovingPlatform FindPlatformBelow()
        {
            var radius = _controller.radius * 0.9f;
            var origin = transform.TransformPoint(_controller.center);
            var distance = Mathf.Max(0f, _controller.height * 0.5f - radius) + ProbeDistance;
            var count = Runner.GetPhysicsScene().SphereCast(origin, radius, Vector3.down, _hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            IMovingPlatform best = null;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                // distance 0 = ya solapaba al empezar (p. ej. rozando la barandilla): no es el suelo.
                if (hit.distance <= 0f || hit.collider is CharacterController || hit.distance >= bestDistance)
                {
                    continue;
                }
                var platform = hit.collider.GetComponentInParent<IMovingPlatform>();
                bestDistance = hit.distance;
                best = platform; // el suelo más cercano manda, aunque sea fijo (null)
            }
            return best;
        }
    }
}
