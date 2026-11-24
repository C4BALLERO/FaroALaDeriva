using System;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Movimiento en 3ª persona del guardafaros: caminar, correr, saltar y nadar.
    // Host autoritativo con predicción del cliente dueño (NetworkCharacterController).
    // Nado: el agua es la altura de gameplay del mar (SeaWaves) en el tiempo del tick, la misma en host y
    // clientes (también al re-simular). En el agua flota con un muelle hacia swimFloatDepth, se mueve lento
    // y gasta estamina (PlayerStamina); agotado se hunde y vuelve a su punto del faro.
    // Alma (PlayerLife, F2-02): se mueve despacio (soulMoveSpeed), sin correr ni saltar; en el agua flota
    // sin gastar estamina ni agotarse. El estado lo cambia el host; el cliente dueño lo lee al predecir.
    [RequireComponent(typeof(NetworkCharacterController), typeof(PlayerStamina))]
    public class PlayerMovement : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        // Contador de saltos: los proxies lo usan para disparar la animación de salto.
        [Networked] public int JumpCount { get; private set; }
        // En el agua (los proxies lo usan para animación y efectos).
        [Networked] public NetworkBool IsSwimming { get; private set; }
        // Puntos de aparición (faro) a los que vuelve si se agota nadando o cae al vacío.
        // Se guarda el proveedor y no una posición: el punto se mueve con el faro.
        [Networked] public NetworkBehaviourId SpawnPointsId { get; set; }
        // Reserva si no hay puntos de aparición: posición de mundo donde apareció.
        [Networked] public Vector3 SpawnPosition { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }
        // Corre mientras está agotado en el agua: al expirar vuelve a su punto del faro.
        [Networked] private TickTimer ExhaustedTimer { get; set; }

        // Eventos visuales (UI, audio, animación), se lanzan en Render.
        public event Action OnJumped;
        public event Action<bool> OnSwimmingChanged;

        public float HorizontalSpeed
        {
            get
            {
                var v = _ncc.Velocity;
                return new Vector2(v.x, v.z).magnitude;
            }
        }

        public bool IsGrounded => _ncc.Grounded;

        // Profundidad de los pies bajo el mar al flotar nadando (m). F3-10: al bajar del bote en el agua.
        public float SwimFloatDepth => settings.swimFloatDepth;

        // Por debajo de esta inclinación del input se considera que flota quieto (gasto reducido).
        private const float IdleInputThreshold = 0.05f;

        private NetworkCharacterController _ncc;
        private CharacterController _controller;
        private PlayerPlatformRider _platformRider;
        private PlayerIdentity _identity;
        private PlayerStamina _stamina;
        private PlayerLife _life;
        // F3-10 bote, F4-02 timón: el primero que dé pose manda.
        private IPlayerSeat[] _seats = new IPlayerSeat[0];
        private ChangeDetector _changes;
        private PropertyReader<int> _jumpCountReader;

        private void Awake()
        {
            _ncc = GetComponent<NetworkCharacterController>();
            _controller = GetComponent<CharacterController>();
            _platformRider = GetComponent<PlayerPlatformRider>();
            _identity = GetComponent<PlayerIdentity>();
            _stamina = GetComponent<PlayerStamina>();
            _life = GetComponent<PlayerLife>();
            _seats = GetComponents<IPlayerSeat>();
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
            // F3-10: sentado (bote) o al timón (F4-02): ni camina ni nada; va pegado al asiento.
            if (TryGetSeatPose(out var seatPose))
            {
                Sit(seatPose);
                return;
            }

            // Primero se hereda el movimiento de la plataforma (faro) sobre la que estaba apoyado.
            // Flotando nunca está apoyado: solo engancha si pisa la rampa desde el agua.
            if (_platformRider != null)
            {
                _platformRider.Carry(_ncc.Grounded);
            }

            // Sin input (p. ej. se perdió el paquete): quieto, solo gravedad / flotación y frenado.
            var hasInput = GetInput(out PlayerInputData input);
            var pressed = default(NetworkButtons);
            var move = Vector3.zero;
            if (hasInput)
            {
                pressed = input.Buttons.GetPressed(PreviousButtons);
                PreviousButtons = input.Buttons;
                // Dirección en el plano según el yaw de la vista que envió el jugador.
                move = Quaternion.Euler(0f, input.ViewYaw, 0f) * new Vector3(input.Move.x, 0f, input.Move.y);
            }
            var amount = Mathf.Clamp01(move.magnitude);

            var depth = SeaDepth();
            UpdateSwimState(depth);
            var soul = _life != null && _life.IsSoul;

            if (IsSwimming)
            {
                Swim(move, amount, depth, soul);
            }
            else if (soul)
            {
                // Alma: ni gasta ni recupera estamina (se llena al reaparecer), sin correr ni saltar.
                WalkAtSpeed(move, amount, settings.soulMoveSpeed, false);
            }
            else
            {
                _stamina.Simulate(0f);
                var running = hasInput && input.Buttons.IsSet(PlayerButton.Sprint);
                WalkAtSpeed(move, amount, running ? settings.runSpeed : settings.walkSpeed, pressed.IsSet(PlayerButton.Jump));
            }
            CheckFallReset();
        }

        private void WalkAtSpeed(Vector3 move, float amount, float targetSpeed, bool jumpPressed)
        {
            // Con stick analógico, la velocidad máxima escala con la inclinación.
            _ncc.maxSpeed = targetSpeed * amount;

            if (jumpPressed && _ncc.Grounded)
            {
                _ncc.Jump(false, JumpImpulse());
                JumpCount++;
            }

            _ncc.Move(move);
        }

        // ---------- Asiento (F3-10) ----------

        private bool TryGetSeatPose(out Pose pose)
        {
            for (var i = 0; i < _seats.Length; i++)
            {
                if (_seats[i] != null && _seats[i].TryGetSeatPose(out pose))
                {
                    return true;
                }
            }
            pose = default;
            return false;
        }

        // Pegado al asiento en la pose de este tick. Sin velocidad propia (anima en reposo) y apoyado; la
        // estamina se recupera como en tierra. Los botones se consumen para que al bajar no salte un flanco viejo.
        private void Sit(Pose seat)
        {
            if (_platformRider != null)
            {
                _platformRider.Carry(false); // fuera de la plataforma del faro (los proxies no la corrigen)
            }
            if (GetInput(out PlayerInputData input))
            {
                PreviousButtons = input.Buttons;
            }
            _stamina.Simulate(0f);
            if (IsSwimming)
            {
                IsSwimming = false;
            }
            ExhaustedTimer = default;
            _ncc.Velocity = Vector3.zero;
            _ncc.Grounded = true;
            // El CharacterController se desactiva para que no conserve su posición interna (como Teleport).
            var yaw = Quaternion.Euler(0f, seat.rotation.eulerAngles.y, 0f);
            _controller.enabled = false;
            transform.SetPositionAndRotation(seat.position, yaw);
            _controller.enabled = true;
        }

        // Host (simulación): deja al jugador fuera del asiento en esta pose. onGround = en tierra o en la cubierta
        // (apoyado: el siguiente tick hereda la plataforma); si no, en el agua a la profundidad de flotación.
        public void PlaceAfterSeat(Vector3 position, Quaternion rotation, bool onGround)
        {
            _ncc.Velocity = Vector3.zero;
            _ncc.Teleport(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            _ncc.Grounded = onGround;
            IsSwimming = !onGround && SeaDepth() >= settings.swimEnterDepth;
            ExhaustedTimer = default;
            if (Runner.IsForward)
            {
                Debug.Log($"[PlayerMovement] {Object.InputAuthority} se levanta del asiento: {position:F2} " +
                          $"({(onGround ? "en tierra" : IsSwimming ? "en el agua" : "en el aire")}, tick {Runner.Tick.Raw}).");
            }
        }

        // ---------- Nado ----------

        // Profundidad de los pies bajo el mar de gameplay en este tick (> 0 = bajo el agua).
        private float SeaDepth()
        {
            var p = transform.position;
            var seaTime = Runner.Tick * (double)Runner.DeltaTime;
            return SeaWaves.Height(p.x, p.z, seaTime) - p.y;
        }

        // Entra al pasar swimEnterDepth y sale por encima de swimExitDepth (histéresis: sin parpadeo en la rampa).
        private void UpdateSwimState(float depth)
        {
            var swimming = IsSwimming ? depth >= settings.swimExitDepth : depth >= settings.swimEnterDepth;
            if (swimming == IsSwimming)
            {
                return;
            }
            IsSwimming = swimming;
            ExhaustedTimer = default;
            if (Runner.IsForward)
            {
                Debug.Log($"[PlayerMovement] {Object.InputAuthority} {(swimming ? "entra en" : "sale del")} agua " +
                          $"(tick {Runner.Tick.Raw}, estamina {_stamina.Stamina:F1}).");
            }
        }

        private void Swim(Vector3 move, float amount, float depth, bool soul)
        {
            var moving = amount > IdleInputThreshold;
            if (!soul)
            {
                _stamina.Simulate(settings.swimStaminaDrain * (moving ? 1f : settings.swimIdleDrainFactor));
            }

            // El Alma flota sin agotarse (no gasta estamina).
            var exhausted = !soul && _stamina.IsDepleted;
            if (exhausted)
            {
                if (!ExhaustedTimer.IsRunning)
                {
                    ExhaustedTimer = TickTimer.CreateFromSeconds(Runner, settings.exhaustedReturnDelay);
                    if (Runner.IsForward)
                    {
                        Debug.Log($"[PlayerMovement] {Object.InputAuthority} sin estamina en el agua: se hunde (tick {Runner.Tick.Raw}).");
                    }
                }
                if (ExhaustedTimer.Expired(Runner) || depth >= settings.exhaustedReturnDepth)
                {
                    ReturnToSpawn("agotado en el agua");
                    return;
                }
            }
            else
            {
                ExhaustedTimer = default;
            }

            // Vertical: muelle hacia la profundidad de flotación (sigue las olas), limitado en velocidad y
            // aceleración; agotado, se hunde despacio.
            var targetVertical = exhausted
                ? -settings.exhaustedSinkSpeed
                : Mathf.Clamp((depth - settings.swimFloatDepth) * settings.buoyancyStiffness,
                    -settings.buoyancyMaxSpeed, settings.buoyancyMaxSpeed);
            var vertical = Mathf.MoveTowards(_ncc.Velocity.y, targetVertical, settings.buoyancyAcceleration * Runner.DeltaTime);

            var maxSpeed = exhausted ? settings.exhaustedSwimSpeed : settings.swimSpeed;
            if (soul)
            {
                maxSpeed = Mathf.Min(maxSpeed, settings.soulMoveSpeed);
            }
            var speed = maxSpeed * amount;
            SwimMove(move, speed, vertical);
        }

        // Como NetworkCharacterController.Move pero sin gravedad y con la velocidad vertical dada
        // (Move anula la vertical negativa al tocar suelo y en la rampa el apoyo parpadearía).
        private void SwimMove(Vector3 direction, float maxSpeed, float vertical)
        {
            var dt = Runner.DeltaTime;
            var previous = transform.position;
            var velocity = _ncc.Velocity;
            var horizontal = new Vector3(velocity.x, 0f, velocity.z);

            if (direction == Vector3.zero)
            {
                horizontal = Vector3.Lerp(horizontal, Vector3.zero, settings.swimBraking * dt);
            }
            else
            {
                direction = direction.normalized;
                horizontal = Vector3.ClampMagnitude(horizontal + direction * settings.swimAcceleration * dt, maxSpeed);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction),
                    settings.rotationSpeed * dt);
            }

            _controller.Move(new Vector3(horizontal.x, vertical, horizontal.z) * dt);
            _ncc.Velocity = (transform.position - previous) * Runner.TickRate;
            _ncc.Grounded = _controller.isGrounded;
        }

        // ---------- Salto y vuelta al faro ----------

        // Velocidad inicial para alcanzar jumpHeight; compensa la integración por ticks.
        private float JumpImpulse()
        {
            var g = Mathf.Abs(settings.gravity);
            return Mathf.Sqrt(2f * g * settings.jumpHeight) + 0.5f * g * Runner.DeltaTime;
        }

        // Red de seguridad: por debajo de fallResetHeight vuelve a su punto del faro.
        private void CheckFallReset()
        {
            if (transform.position.y < settings.fallResetHeight)
            {
                ReturnToSpawn("cayó al vacío");
            }
        }

        // Vuelve a su punto del faro con la pose del faro en este tick
        // (determinista: el cliente lo predice igual que el host).
        // Pública para PlayerLife (reaparición tras el Alma): llamarla solo desde la simulación (host o tick predicho).
        public void ReturnToSpawn(string reason)
        {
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
            IsSwimming = false;
            ExhaustedTimer = default;

            if (Runner.IsForward)
            {
                Debug.Log($"[PlayerMovement] {Object.InputAuthority} {reason}: vuelve a {position:F2} " +
                          $"({(onPlatform ? "punto del faro" : "posición de reserva")}, tick {Runner.Tick.Raw}).");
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
                switch (change)
                {
                    case nameof(JumpCount):
                        // Solo cuando sube: una corrección de predicción que lo baja no es un salto.
                        var (before, after) = _jumpCountReader.Read(previous, current);
                        if (after > before)
                        {
                            OnJumped?.Invoke();
                        }
                        break;
                    case nameof(IsSwimming):
                        OnSwimmingChanged?.Invoke(IsSwimming);
                        break;
                }
            }
        }
    }
}
