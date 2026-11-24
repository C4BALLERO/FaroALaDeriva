using System;
using System.Collections.Generic;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Player;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Boat
{
    // Asiento del bote. No cambiar los valores: viajan en red.
    public enum BoatSeat : byte
    {
        None = 0,
        Rower = 1,
        Passenger = 2
    }

    // Bote de remos (F3-10): 1 remero + 1 pasajero.
    // Red: el host tiene la autoridad. Estado [Networked] en el plano (posición, rumbo, velocidad, giro) + ocupantes.
    // El remero recibe la autoridad de input del bote (AssignInputAuthority): el bote lee su input con GetInput y su
    // cliente lo predice (sin retraso al remar); el host lo corrige. Los demás lo ven interpolado.
    // Altura e inclinación: función pura del plano y del tick (SeaFloat, la misma altura de gameplay que el faro), así
    // que no viajan por red.
    // - BeforeTick (simulación): casco en la pose del tick con el estado del tick anterior; los ocupantes se sientan
    //   en esa pose (independiente del orden de ejecución de los FixedUpdateNetwork).
    // - FixedUpdateNetwork: rema, choca con el faro, las islas y otros botes (cápsula horizontal), y en el host
    //   valida los ocupantes (desconectados, Almas).
    // - Render: pose interpolada (NetworkBehaviourBufferInterpolator) y eventos locales para UI y audio.
    // Los ecos aún no atacan el bote (gancho: IsOccupied, OccupantCount; sin IDamageable).
    [RequireComponent(typeof(Rigidbody))]
    public class RowBoat : NetworkBehaviour, IBeforeTick, IInteractable
    {
        [SerializeField] private BoatConfig config;
        [Tooltip("Hijo: dónde se sienta el remero (eje Z = hacia dónde mira).")]
        [SerializeField] private Transform rowerSeat;
        [Tooltip("Hijo: dónde se sienta el pasajero.")]
        [SerializeField] private Transform passengerSeat;
        [Tooltip("Cápsula del casco (eje Z). La usa el choque; la ajusta BoatBuilder con BoatConfig.")]
        [SerializeField] private CapsuleCollider hullCollider;

        // Posición en el plano (x, z) y rumbo (°, sin envolver: se interpola sin saltos).
        [Networked] public Vector2 Planar { get; private set; }
        [Networked] public float Yaw { get; private set; }
        // Velocidad en el plano (m/s, mundo) y giro (°/s).
        [Networked] public Vector2 PlanarVelocity { get; private set; }
        [Networked] public float YawRate { get; private set; }
        // Input del remero en el último tick (x = giro, y = avance): animación de remos y audio.
        [Networked] public Vector2 Oars { get; private set; }
        // Ocupantes (PlayerBoatPassenger). Vacío = asiento libre.
        [Networked] public NetworkBehaviourId RowerId { get; private set; }
        [Networked] public NetworkBehaviourId PassengerId { get; private set; }
        // Golpes contra el faro, islas u otros botes (sube en cada uno: audio, partículas).
        [Networked] public int BumpCount { get; private set; }

        private static readonly List<RowBoat> s_all = new List<RowBoat>();
        public static IReadOnlyList<RowBoat> All => s_all;

        // Locales (Render, todas las instancias).
        public event Action<RowBoat> OnOccupantsChanged;
        public event Action<RowBoat> OnBump;
        // Locales, cualquier bote (HUD, audio, música).
        public static event Action<RowBoat> OnAnyOccupantsChanged;

        public BoatConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid;
        public bool HasRower => IsReady && RowerId.IsValid;
        public bool IsOccupied => IsReady && (RowerId.IsValid || PassengerId.IsValid);
        public int OccupantCount => !IsReady ? 0 : (RowerId.IsValid ? 1 : 0) + (PassengerId.IsValid ? 1 : 0);
        // Velocidad hacia proa (m/s, negativa = marcha atrás).
        public float ForwardSpeed => IsReady ? Vector2.Dot(PlanarVelocity, Forward2(Yaw)) : 0f;
        public float HostBumpImpact { get; private set; }

        private const int MaxOverlaps = 16;
        private readonly Collider[] _overlaps = new Collider[MaxOverlaps];
        private Rigidbody _body;
        private Collider[] _ownColliders = new Collider[0];
        private Pose _rowerLocal = new Pose(new Vector3(0f, 0.25f, -0.5f), Quaternion.identity);
        private Pose _passengerLocal = new Pose(new Vector3(0f, 0.25f, 0.8f), Quaternion.identity);
        private ChangeDetector _changes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
            OnAnyOccupantsChanged = null;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.None;
            _ownColliders = GetComponentsInChildren<Collider>(true);
            if (hullCollider == null)
            {
                hullCollider = GetComponent<CapsuleCollider>();
            }
            // Asientos relativos al bote (relación rígida: valen en cualquier pose).
            if (rowerSeat != null)
            {
                _rowerLocal = LocalPose(rowerSeat);
            }
            if (passengerSeat != null)
            {
                _passengerLocal = LocalPose(passengerSeat);
            }
        }

        private Pose LocalPose(Transform child)
        {
            return new Pose(transform.InverseTransformPoint(child.position),
                Quaternion.Inverse(transform.rotation) * child.rotation);
        }

        public override void Spawned()
        {
            if (HasStateAuthority && Planar == default && Yaw == 0f)
            {
                // Runner.Spawn(prefab, posición, rotación): el estado nace de la pose de aparición.
                var p = transform.position;
                Planar = new Vector2(p.x, p.z);
                Yaw = transform.eulerAngles.y;
            }
            if (config == null)
            {
                Debug.LogError("[Bote] Falta BoatConfig (ejecuta ArtSource/Gameplay/Boat/BoatBuilder.cs).", this);
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
            InteractableRegistry.Register(this);
            ApplyPose(Planar, Yaw, TickTime(Runner.Tick));
            Log($"aparece en {Planar} rumbo {Yaw:0.#}°");
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            s_all.Remove(this);
            InteractableRegistry.Unregister(this);
        }

        // ---------- Simulación ----------

        void IBeforeTick.BeforeTick()
        {
            ApplyPose(Planar, Yaw, TickTime(Runner.Tick));
            // Sin autoSyncTransforms: el casco debe estar en la pose del tick antes de mover jugadores.
            Physics.SyncTransforms();
        }

        public override void FixedUpdateNetwork()
        {
            if (config == null)
            {
                return;
            }
            if (HasStateAuthority)
            {
                HostValidateOccupants();
            }

            var oars = Vector2.zero;
            if (RowerId.IsValid && GetInput(out PlayerInputData input))
            {
                oars = Vector2.ClampMagnitude(input.Move, 1f);
            }
            Oars = oars;
            FollowMooring(Runner.DeltaTime);
            Simulate(oars.y, oars.x, Runner.DeltaTime);
            ApplyPose(Planar, Yaw, TickTime(Runner.Tick));
        }

        // F4-02: bote vacío junto al amarre = atado. Hereda el desplazamiento del amarre entre el tick anterior y este
        // (el faro navega) y vuelve despacio a su sitio exacto. Determinista: estado del bote + pose del faro por tick.
        // Con alguien dentro o lejos del amarre no se ata (el faro se va sin él).
        private void FollowMooring(float dt)
        {
            var dock = BoatDock.Instance;
            if (!IsMooredAt(dock, Planar, Runner.Tick - 1, out var before))
            {
                return;
            }
            var after = dock.MooringPoseAtTick(Runner.Tick);
            var carry = after.position - before.position;
            var target = new Vector2(after.position.x, after.position.z);
            Planar = Vector2.MoveTowards(Planar + new Vector2(carry.x, carry.z), target, config.mooringPullSpeed * dt);
            Yaw = Mathf.MoveTowardsAngle(Yaw, after.rotation.eulerAngles.y, config.mooringTurnSpeed * dt);
        }

        // ¿Bote vacío a menos de mooringFollowRadius del amarre en ese tick?
        private bool IsMooredAt(BoatDock dock, Vector2 planar, int tick, out Pose mooring)
        {
            mooring = default;
            if (config == null || config.mooringFollowRadius <= 0f || IsOccupied || dock == null || !dock.IsReady)
            {
                return false;
            }
            mooring = dock.MooringPoseAtTick(tick);
            var dx = planar.x - mooring.position.x;
            var dz = planar.y - mooring.position.z;
            return dx * dx + dz * dz <= config.mooringFollowRadius * config.mooringFollowRadius;
        }

        // Bote atado (vacío y junto al amarre)? Para UI y depuración.
        public bool IsMoored => IsReady && Runner != null && IsMooredAt(BoatDock.Instance, Planar, Runner.Tick, out _);

        // Remo + choque de un tick. thrust/steer en -1..1.
        private void Simulate(float thrust, float steer, float dt)
        {
            var c = config;
            var forward = Forward2(Yaw);
            var right = Right2(Yaw);
            var velocity = PlanarVelocity;
            var vf = Vector2.Dot(velocity, forward);
            var vs = Vector2.Dot(velocity, right);

            // Avance: acelera hacia la velocidad pedida; sin remar (o pidiendo menos) frena el agua.
            var target = thrust >= 0f ? thrust * c.maxForwardSpeed : thrust * c.maxReverseSpeed;
            var pushing = Mathf.Abs(thrust) > 0.01f && (Mathf.Abs(target) > Mathf.Abs(vf) || Mathf.Sign(target) != Mathf.Sign(vf));
            vf = Mathf.MoveTowards(vf, target, (pushing ? c.acceleration : c.drag) * dt);
            vs = Mathf.MoveTowards(vs, 0f, c.lateralDrag * dt);

            // Giro: más rápido cuanto más avanza; parado gira más lento.
            var speed01 = c.maxForwardSpeed > 0f ? Mathf.Clamp01(Mathf.Abs(vf) / c.maxForwardSpeed) : 0f;
            var targetRate = steer * c.maxTurnRate * Mathf.Lerp(c.turnInPlaceFactor, 1f, speed01);
            var yawRate = Mathf.MoveTowards(YawRate, targetRate, c.turnAcceleration * dt);
            var yaw = Yaw + yawRate * dt;

            // La velocidad gira con el casco (sin resbalar de lado).
            velocity = Forward2(yaw) * vf + Right2(yaw) * vs;
            var planar = Resolve(Planar + velocity * dt, yaw, ref velocity, out var impact);

            Planar = planar;
            Yaw = yaw;
            YawRate = yawRate;
            PlanarVelocity = velocity;
            if (impact >= c.bumpSpeed)
            {
                BumpCount++;
                if (HasStateAuthority && Runner.IsForward)
                {
                    HostBumpImpact = impact;
                    Log($"golpe a {impact:0.0} m/s en {planar}");
                }
            }
        }

        // Saca la cápsula del casco de lo que solape (faro, islas, otros botes) solo en el plano, y quita a la
        // velocidad la parte que va contra el obstáculo. Devuelve la posición corregida y el golpe (m/s).
        private Vector2 Resolve(Vector2 planar, float yaw, ref Vector2 velocity, out float impact)
        {
            impact = 0f;
            if (hullCollider == null)
            {
                return planar;
            }
            var c = config;
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var time = TickTime(Runner.Tick);
            var scene = Runner.GetPhysicsScene();
            var half = Mathf.Max(0f, c.hullHalfLength - c.hullRadius);
            for (var iteration = 0; iteration < c.depenetrationIterations; iteration++)
            {
                var pivot = new Vector3(planar.x, SeaWaves.Height(planar.x, planar.y, time) + c.restHeight, planar.y);
                var axis = rotation * Vector3.forward * half;
                var center = pivot + Vector3.up * c.hullCenterHeight;
                var count = scene.OverlapCapsule(center + axis, center - axis, c.hullRadius, _overlaps, c.collisionMask,
                    QueryTriggerInteraction.Ignore);
                var push = Vector2.zero;
                for (var i = 0; i < count; i++)
                {
                    var other = _overlaps[i];
                    if (IsIgnored(other))
                    {
                        continue;
                    }
                    var otherTransform = other.transform;
                    if (!Physics.ComputePenetration(hullCollider, pivot, rotation, other, otherTransform.position,
                            otherTransform.rotation, out var direction, out var distance))
                    {
                        continue;
                    }
                    // Solo en el plano: una orilla en pendiente empuja hacia fuera aunque la normal suba.
                    var flat = new Vector2(direction.x, direction.z);
                    var length = flat.magnitude;
                    if (length < 0.05f)
                    {
                        continue; // fondo plano bajo el casco: no frena
                    }
                    var normal = flat / length;
                    push += normal * Mathf.Min(distance / length, distance * 4f);
                    var into = Vector2.Dot(velocity, normal);
                    if (into < 0f)
                    {
                        impact = Mathf.Max(impact, -into);
                        velocity -= normal * into;
                    }
                }
                if (push.sqrMagnitude < 1e-8f)
                {
                    break;
                }
                planar += push;
            }
            return planar;
        }

        private bool IsIgnored(Collider other)
        {
            if (other == null || other is CharacterController)
            {
                return true;
            }
            for (var i = 0; i < _ownColliders.Length; i++)
            {
                if (_ownColliders[i] == other)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------- Pose ----------

        // Pose del bote en un instante de red (s desde el tick 0) para un estado del plano.
        public Pose EvaluatePose(Vector2 planar, float yaw, double time)
        {
            var anchor = new Vector3(planar.x, 0f, planar.y);
            return config != null
                ? SeaFloat.Evaluate(anchor, yaw, config.GetHull(), time)
                : new Pose(anchor, Quaternion.Euler(0f, yaw, 0f));
        }

        private void ApplyPose(Vector2 planar, float yaw, double time)
        {
            var pose = EvaluatePose(planar, yaw, time);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        // Pose de un asiento con el bote tal como está ahora (simulación: pose del tick; Render: pose dibujada).
        public Pose GetSeatPose(BoatSeat seat)
        {
            var local = seat == BoatSeat.Passenger ? _passengerLocal : _rowerLocal;
            return new Pose(transform.TransformPoint(local.position), transform.rotation * local.rotation);
        }

        private double TickTime(int tick) => tick * (double)Runner.DeltaTime;

        private static Vector2 Forward2(float yaw)
        {
            var r = yaw * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        private static Vector2 Right2(float yaw)
        {
            var r = yaw * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
        }

        // ---------- Ocupantes ----------

        public PlayerBoatPassenger GetOccupant(BoatSeat seat)
        {
            var id = seat == BoatSeat.Rower ? RowerId : seat == BoatSeat.Passenger ? PassengerId : default;
            return id.IsValid && Runner.TryFindBehaviour(id, out PlayerBoatPassenger passenger) ? passenger : null;
        }

        public BoatSeat FreeSeat()
        {
            if (!IsReady)
            {
                return BoatSeat.None;
            }
            if (!RowerId.IsValid)
            {
                return BoatSeat.Rower;
            }
            return PassengerId.IsValid ? BoatSeat.None : BoatSeat.Passenger;
        }

        public bool IsSeatedHere(PlayerBoatPassenger passenger) =>
            IsReady && passenger != null && passenger.IsReady && passenger.BoatId == Id;

        // Host: sube al primer asiento libre (remero primero). false si no cabe o ya va en un bote.
        public bool HostBoard(PlayerBoatPassenger passenger)
        {
            if (!HasStateAuthority || passenger == null || !passenger.IsReady || passenger.IsSeated)
            {
                return false;
            }
            var seat = FreeSeat();
            if (seat == BoatSeat.None)
            {
                Log($"{passenger.Object.InputAuthority} no cabe: bote lleno");
                return false;
            }
            if (seat == BoatSeat.Rower)
            {
                RowerId = passenger.Id;
            }
            else
            {
                PassengerId = passenger.Id;
            }
            passenger.HostSit(this, seat);
            UpdateRowerAuthority();
            Log($"{passenger.Object.InputAuthority} sube como {seat} (ocupantes {OccupantCount}/2)");
            return true;
        }

        // Host: baja a un ocupante y lo deja en tierra, en la cubierta o nadando. Si baja el remero, el pasajero
        // pasa a remar.
        public void HostLeave(PlayerBoatPassenger passenger, string reason)
        {
            if (!HasStateAuthority || passenger == null)
            {
                return;
            }
            var seat = ClearSeat(passenger.Id);
            if (seat == BoatSeat.None)
            {
                return;
            }
            if (passenger.IsReady && passenger.BoatId == Id)
            {
                passenger.HostStandUp(this, reason);
            }
            Log($"{passenger.Object.InputAuthority} baja ({reason}) del asiento {seat}");
        }

        // Host: libera el asiento de ese ocupante y reparte el remo. Devuelve el asiento que tenía.
        private BoatSeat ClearSeat(NetworkBehaviourId id)
        {
            var seat = BoatSeat.None;
            if (RowerId == id && id.IsValid)
            {
                RowerId = default;
                seat = BoatSeat.Rower;
            }
            else if (PassengerId == id && id.IsValid)
            {
                PassengerId = default;
                seat = BoatSeat.Passenger;
            }
            if (seat == BoatSeat.Rower && PassengerId.IsValid)
            {
                // El pasajero se cambia al banco del remero.
                var promoted = GetOccupant(BoatSeat.Passenger);
                RowerId = PassengerId;
                PassengerId = default;
                if (promoted != null)
                {
                    promoted.HostSit(this, BoatSeat.Rower);
                    Log($"{promoted.Object.InputAuthority} pasa a remar");
                }
            }
            UpdateRowerAuthority();
            return seat;
        }

        // El remero tiene la autoridad de input del bote (lee su input y su cliente lo predice).
        private void UpdateRowerAuthority()
        {
            var rower = GetOccupant(BoatSeat.Rower);
            var player = rower != null ? rower.Object.InputAuthority : PlayerRef.None;
            if (Object.InputAuthority != player)
            {
                Object.AssignInputAuthority(player);
            }
        }

        // Host: ocupantes que ya no están (se fueron de la partida), que ya no apuntan a este bote o que cayeron
        // como Alma (se levantan donde estén).
        private void HostValidateOccupants()
        {
            ValidateSeat(BoatSeat.Rower);
            ValidateSeat(BoatSeat.Passenger);
        }

        private void ValidateSeat(BoatSeat seat)
        {
            var id = seat == BoatSeat.Rower ? RowerId : PassengerId;
            if (!id.IsValid)
            {
                return;
            }
            var passenger = GetOccupant(seat);
            if (passenger == null || !passenger.IsReady || passenger.BoatId != Id)
            {
                ClearSeat(id);
                Log($"asiento {seat} liberado (el jugador ya no está)");
                return;
            }
            if (!passenger.CanStaySeated)
            {
                HostLeave(passenger, "cae como Alma");
            }
        }

        // ---------- Interacción (E) ----------

        public string InteractPrompt
        {
            get
            {
                if (config == null)
                {
                    return string.Empty;
                }
                var local = PlayerBoatPassenger.Local;
                if (IsSeatedHere(local))
                {
                    return config.promptLeave;
                }
                return FreeSeat() == BoatSeat.Rower ? config.promptBoardRower : config.promptBoardPassenger;
            }
        }

        public Vector3 InteractPoint => transform.position + Vector3.up * (config != null ? config.interactHeight : 0.4f);

        public float InteractRange => config != null ? config.boardRange : 3f;

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (!IsReady || interactor == null || !interactor.CanAct)
            {
                return false;
            }
            var passenger = interactor.GetComponent<PlayerBoatPassenger>();
            if (passenger == null || !passenger.IsReady)
            {
                return false;
            }
            if (IsSeatedHere(passenger))
            {
                return true;
            }
            return !passenger.IsSeated && FreeSeat() != BoatSeat.None;
        }

        public void InteractHost(PlayerInteractor interactor)
        {
            var passenger = interactor != null ? interactor.GetComponent<PlayerBoatPassenger>() : null;
            if (passenger == null)
            {
                return;
            }
            if (IsSeatedHere(passenger))
            {
                HostLeave(passenger, "pulsa E");
                return;
            }
            var distance = interactor.DistanceTo(this);
            var limit = InteractRange + (config != null ? config.boardRangeTolerance : 0f);
            if (distance > limit)
            {
                Log($"{interactor.Object.InputAuthority} demasiado lejos para subir ({distance:0.00} m > {limit:0.00} m)");
                return;
            }
            HostBoard(passenger);
        }

        // Nada local: subir y bajar es estado de red.
        public void InteractLocal(PlayerInteractor interactor)
        {
        }

        // ---------- Visual ----------

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(RowerId):
                    case nameof(PassengerId):
                        OnOccupantsChanged?.Invoke(this);
                        OnAnyOccupantsChanged?.Invoke(this);
                        break;
                    case nameof(BumpCount):
                        OnBump?.Invoke(this);
                        break;
                }
            }

            // Pose interpolada en el instante en que se dibuja: el cliente del remero (predicción) en su tiempo
            // local; el resto, en el tiempo remoto. La altura del mar se toma en el mismo instante.
            var interpolator = new NetworkBehaviourBufferInterpolator(this);
            if (interpolator.Valid)
            {
                var planar = interpolator.Vector2(nameof(Planar));
                var yaw = interpolator.Float(nameof(Yaw));
                var fromTick = (int)interpolator.From.Tick;
                var toTick = (int)interpolator.To.Tick;
                var time = (fromTick + (toTick - fromTick) * (double)interpolator.Alpha) * Runner.DeltaTime;
                // F4-02: atado y dibujado en el tiempo remoto mientras el faro se dibuja en el local: se adelanta lo que
                // el faro se mueve entre los dos instantes (si no, se queda unos cm detrás del amarre al navegar).
                var dock = BoatDock.Instance;
                if (!Object.IsInSimulation && dock != null && dock.Floater != null
                    && IsMooredAt(dock, planar, Runner.Tick, out _))
                {
                    var local = Runner.LocalRenderTime;
                    var shift = dock.Floater.AnchorAt(local) - dock.Floater.AnchorAt(time);
                    planar += new Vector2(shift.x, shift.z);
                    time = local;
                }
                ApplyPose(planar, yaw, time);
            }
            else
            {
                ApplyPose(Planar, Yaw, Object.IsInSimulation ? Runner.LocalRenderTime : Runner.RemoteRenderTime);
            }
        }

        // ---------- Depuración ----------

        public string Describe()
        {
            if (!IsReady)
            {
                return $"{name} sin spawn";
            }
            var rower = GetOccupant(BoatSeat.Rower);
            var passenger = GetOccupant(BoatSeat.Passenger);
            var p = transform.position;
            return $"{name}#{Object.Id.Raw} plano=({Planar.x:0.00}, {Planar.y:0.00}) y={p.y:0.000} rumbo={Mathf.Repeat(Yaw, 360f):0.0}° " +
                   $"vel={ForwardSpeed:0.00} m/s giro={YawRate:0.0}°/s remos={Oars} golpes={BumpCount} atado={IsMoored} " +
                   $"remero={(rower != null ? rower.Object.InputAuthority.ToString() : "-")} " +
                   $"pasajero={(passenger != null ? passenger.Object.InputAuthority.ToString() : "-")} " +
                   $"inputAuth={Object.InputAuthority} simulado={Object.IsInSimulation}";
        }

        private void Log(string what)
        {
            if (config == null || config.logBoat)
            {
                var tick = Runner != null ? Runner.Tick.Raw : -1;
                var peer = Runner != null ? (Runner.IsServer ? "Host" : "Client") : "-";
                Debug.Log($"[Bote][{peer}] {name}: {what} (tick {tick}).", this);
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Boat/BoatBuilder.cs).
        public void EditorSetup(BoatConfig newConfig, Transform newRowerSeat, Transform newPassengerSeat,
                                CapsuleCollider newHull)
        {
            config = newConfig;
            rowerSeat = newRowerSeat;
            passengerSeat = newPassengerSeat;
            hullCollider = newHull;
        }
#endif
    }
}
