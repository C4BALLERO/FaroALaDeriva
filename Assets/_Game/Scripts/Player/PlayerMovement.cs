using System;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Movimiento en 3ª persona del guardafaros: caminar, correr y saltar.
    // Host autoritativo con predicción del cliente dueño (NetworkCharacterController).
    [RequireComponent(typeof(NetworkCharacterController))]
    public class PlayerMovement : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        // Contador de saltos: los proxies lo usan para disparar la animación de salto.
        [Networked] public int JumpCount { get; private set; }
        // Puntos de aparición (faro) a los que vuelve si cae al vacío (provisional hasta F1-08).
        // Se guarda el proveedor y no una posición: el punto se mueve con el faro.
        [Networked] public NetworkBehaviourId SpawnPointsId { get; set; }
        // Reserva si no hay puntos de aparición: posición de mundo donde apareció.
        [Networked] public Vector3 SpawnPosition { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }

        // Eventos visuales (UI, audio, animación), se lanzan en Render.
        public event Action OnJumped;

        public float HorizontalSpeed
        {
            get
            {
                var v = _ncc.Velocity;
                return new Vector2(v.x, v.z).magnitude;
            }
        }

        public bool IsGrounded => _ncc.Grounded;

        private NetworkCharacterController _ncc;
        private PlayerPlatformRider _platformRider;
        private PlayerIdentity _identity;
        private ChangeDetector _changes;
        private PropertyReader<int> _jumpCountReader;

        private void Awake()
        {
            _ncc = GetComponent<NetworkCharacterController>();
            _platformRider = GetComponent<PlayerPlatformRider>();
            _identity = GetComponent<PlayerIdentity>();
        }

        public override void Spawned()
        {
            ApplySettings();
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _jumpCountReader = GetPropertyReader<int>(nameof(JumpCount));
        }

        private void ApplySettings()
        {
            _ncc.maxSpeed = settings.walkSpeed;
            _ncc.acceleration = settings.acceleration;
            _ncc.braking = settings.braking;
            _ncc.rotationSpeed = settings.rotationSpeed;
            _ncc.gravity = settings.gravity;
        }

        public override void FixedUpdateNetwork()
        {
            // Primero se hereda el movimiento de la plataforma (faro) sobre la que estaba apoyado.
            if (_platformRider != null)
            {
                _platformRider.Carry(_ncc.Grounded);
            }

            if (!GetInput(out PlayerInputData input))
            {
                // Sin input (p. ej. se perdió el paquete): solo gravedad y frenado.
                _ncc.Move(Vector3.zero);
                CheckFallReset();
                return;
            }

            var pressed = input.Buttons.GetPressed(PreviousButtons);
            PreviousButtons = input.Buttons;

            // Dirección en el plano según el yaw de la vista que envió el jugador.
            var move = Quaternion.Euler(0f, input.ViewYaw, 0f) * new Vector3(input.Move.x, 0f, input.Move.y);
            var amount = Mathf.Clamp01(move.magnitude);

            var running = input.Buttons.IsSet(PlayerButton.Sprint);
            var targetSpeed = running ? settings.runSpeed : settings.walkSpeed;
            // Con stick analógico, la velocidad máxima escala con la inclinación.
            _ncc.maxSpeed = targetSpeed * amount;

            if (pressed.IsSet(PlayerButton.Jump) && _ncc.Grounded)
            {
                _ncc.Jump(false, JumpImpulse());
                JumpCount++;
            }

            _ncc.Move(move);
            CheckFallReset();
        }

        // Velocidad inicial para alcanzar jumpHeight; compensa la integración por ticks.
        private float JumpImpulse()
        {
            var g = Mathf.Abs(settings.gravity);
            return Mathf.Sqrt(2f * g * settings.jumpHeight) + 0.5f * g * Runner.DeltaTime;
        }

        // Por debajo de fallResetHeight vuelve a su punto del faro con la pose del faro en este tick
        // (determinista: el cliente lo predice igual que el host).
        private void CheckFallReset()
        {
            if (transform.position.y >= settings.fallResetHeight)
            {
                return;
            }

            var position = SpawnPosition;
            var rotation = transform.rotation;
            var onPlatform = false;
            if (TryGetSpawnPose(out var pose))
            {
                position = pose.position + Vector3.up * settings.spawnClearance;
                rotation = pose.rotation;
                onPlatform = true;
            }

            _ncc.Velocity = Vector3.zero;
            _ncc.Teleport(position, rotation);
            // Apoyado desde ya: el siguiente tick hereda el movimiento del faro (PlayerPlatformRider).
            _ncc.Grounded = onPlatform;

            if (Runner.IsForward)
            {
                Debug.Log($"[PlayerMovement] {Object.InputAuthority} cayó al vacío: vuelve a {position:F2} " +
                          $"({(onPlatform ? "punto del faro" : "posición de reserva")}).");
            }
        }

        private bool TryGetSpawnPose(out Pose pose)
        {
            pose = default;
            if (!SpawnPointsId.IsValid || _identity == null
                || !Runner.TryFindBehaviour(SpawnPointsId, out var behaviour)
                || !(behaviour is ISpawnPointProvider provider))
            {
                return false;
            }
            pose = provider.GetSpawnPose(_identity.SlotIndex, Runner.Tick);
            return true;
        }

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this, out var previous, out var current))
            {
                if (change != nameof(JumpCount))
                {
                    continue;
                }
                // Solo cuando sube: una corrección de predicción que lo baja no es un salto.
                var (before, after) = _jumpCountReader.Read(previous, current);
                if (after > before)
                {
                    OnJumped?.Invoke();
                }
            }
        }
    }
}
