using System;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Boat
{
    // El jugador como ocupante de un bote (F3-10). Va en el prefab del jugador.
    // Estado [Networked] (lo cambia solo el host, al pulsar E o al validar): en qué bote y en qué asiento.
    // Simulación: IPlayerSeat -> PlayerMovement se coloca en el asiento en cada tick (pose del bote en BeforeTick).
    // Interacción: IInteractionLock -> sentado, E siempre va a su bote ("Bajar del bote").
    // Visual: en LateUpdate (después del Render de Fusion y antes de la cámara) la raíz se pega al asiento tal como
    // se dibuja el bote en esta instancia. Así el jugador, sus compañeros y la cámara van con el bote sin tirones,
    // aunque el bote se dibuje en otro instante (remero: predicción; resto: interpolado). La simulación restaura la
    // raíz desde el estado de red antes de cada tick (NetworkCharacterController), así que esto no afecta al juego.
    [DefaultExecutionOrder(50)] // ThirdPersonCamera va en 100
    public class PlayerBoatPassenger : NetworkBehaviour, IPlayerSeat, IInteractionLock
    {
        [Networked] public NetworkBehaviourId BoatId { get; private set; }
        [Networked] public BoatSeat Seat { get; private set; }

        // Jugador propio de esta instancia.
        public static PlayerBoatPassenger Local { get; private set; }

        // Local (Render, todas las instancias): se sienta, cambia de asiento o baja (bote null, BoatSeat.None).
        public event Action<RowBoat, BoatSeat> OnSeatChanged;

        public bool IsReady => Object != null && Object.IsValid;
        public bool IsSeated => IsReady && BoatId.IsValid && Seat != BoatSeat.None;
        public RowBoat Boat => IsSeated && Runner.TryFindBehaviour(BoatId, out RowBoat boat) ? boat : null;
        // Un Alma no puede seguir sentada (el host la levanta).
        public bool CanStaySeated => _life == null || _life.IsAlive;

        public IInteractable LockedTarget => Boat;

        private PlayerMovement _movement;
        private PlayerLife _life;
        private CharacterController _controller;
        private ChangeDetector _changes;
        private bool _spawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Local = null;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _life = GetComponent<PlayerLife>();
            _controller = GetComponent<CharacterController>();
        }

        public override void Spawned()
        {
            _spawned = true;
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (HasInputAuthority)
            {
                Local = this;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _spawned = false;
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Simulación ----------

        public bool TryGetSeatPose(out Pose pose)
        {
            var boat = Boat;
            if (boat == null)
            {
                pose = default;
                return false;
            }
            pose = boat.GetSeatPose(Seat);
            return true;
        }

        // Host (lo llama RowBoat): sentado en ese asiento.
        internal void HostSit(RowBoat boat, BoatSeat seat)
        {
            BoatId = boat.Id;
            Seat = seat;
        }

        // Host (lo llama RowBoat): se levanta y queda en tierra, en la cubierta o nadando junto al bote.
        internal void HostStandUp(RowBoat boat, string reason)
        {
            var seatPose = boat != null ? boat.GetSeatPose(Seat) : new Pose(transform.position, transform.rotation);
            BoatId = default;
            Seat = BoatSeat.None;
            if (_movement == null || boat == null || boat.Config == null)
            {
                return;
            }
            var radius = _controller != null ? _controller.radius : 0.35f;
            var height = _controller != null ? _controller.height : 1.8f;
            var exit = BoatExitFinder.Find(boat, seatPose, boat.Config, Runner.GetPhysicsScene(),
                Runner.Tick * (double)Runner.DeltaTime, radius, height, _movement.SwimFloatDepth, _controller);
            _movement.PlaceAfterSeat(exit.Position, Quaternion.Euler(0f, exit.Yaw, 0f), exit.OnGround);
        }

        // ---------- Visual ----------

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this))
            {
                if (change == nameof(BoatId) || change == nameof(Seat))
                {
                    OnSeatChanged?.Invoke(Boat, IsSeated ? Seat : BoatSeat.None);
                    break;
                }
            }
        }

        private void LateUpdate()
        {
            if (!_spawned || !IsSeated)
            {
                return;
            }
            var boat = Boat;
            if (boat == null)
            {
                return;
            }
            var pose = boat.GetSeatPose(Seat);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
