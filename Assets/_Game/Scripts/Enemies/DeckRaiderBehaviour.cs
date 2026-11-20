using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Chispa Gris de las oleadas nocturnas (F3-06): nada hasta el faro, salta por encima del borde a la cubierta y allí
    // persigue y ataca en enjambre a los guardafaros que estén sobre ella. Ignora a quien nada o está en una isla.
    // Solo host (OwnsMovement: EnemyBrain lo llama en cada tick, también aturdido y muriendo).
    // Fases: Swim -> Leap -> Deck. En Leap y Deck vive en el espacio local del faro (como el Trepador en la pared):
    // cada tick se recoloca con la pose del faro de ese tick (LighthouseFloat.EvaluatePoseAtTick) y publica la pose
    // local [Networked] (EnemyBrain.PlatformLocalPosition/Rotation); EnemyVisual la dibuja sobre el faro tal como se ve.
    // Sobre la cubierta no hay NavMesh (se mueve con el faro): steering 2D local con la torre, la lámpara, la mesa y
    // el cofre como círculos (LighthouseDeckLayout) y el octógono de la barrera como límite.
    // Las Chispas de día en las islas usan otro prefab (ChispaGris, SwarmAttackBehaviour) y no cambian.
    public class DeckRaiderBehaviour : EnemyBehaviour
    {
        public enum Phase : byte
        {
            Swim, // nada hacia su punto del casco (o flota aturdida)
            Leap, // salta del agua a la cubierta por encima del borde
            Deck  // sobre la cubierta: persigue, ataca o pasea
        }

        [Tooltip("Geometría de la cubierta del faro (Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset).")]
        [SerializeField] private LighthouseDeckLayout deck;

        // Nadando a menos de esto de su punto ya publica la pose local (EnemyVisual la interpola al saltar)
        private const float LocalPoseLeadDistance = 2f;
        private const float ObstacleMargin = 0.1f;

        // Host: Chispas de cubierta vivas (enjambre, reparto de puntos de subida)
        private static readonly List<DeckRaiderBehaviour> s_active = new List<DeckRaiderBehaviour>();
        // Host: inicio del último ataque del enjambre a cada jugador
        private static readonly Dictionary<NetworkId, float> s_lastAttackStart = new Dictionary<NetworkId, float>();
        // Pose del faro del tick (la comparten todas las Chispas del mismo tick)
        private static LighthouseFloat s_poseOwner;
        private static int s_poseTick = int.MinValue;
        private static Pose s_pose;

        // Host: medidas para depuración (WaveDebug)
        public static int HostBoardings { get; private set; }
        public static int HostPlayerHits { get; private set; }
        public static float HostPlayerDamage { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_active.Clear();
            s_lastAttackStart.Clear();
            s_poseOwner = null;
            s_poseTick = int.MinValue;
            ResetHostStats();
        }

        public static void ResetHostStats()
        {
            HostBoardings = 0;
            HostPlayerHits = 0;
            HostPlayerDamage = 0f;
        }

        public override bool OwnsMovement => true;

        // Solo host
        public Phase CurrentPhase => _phase;
        public bool OnDeck => _phase == Phase.Deck;
        public NetworkId CurrentTargetId => _target.IsValid ? _target.Id : default;
        public Vector2 DeckPosition => _local;

        private EnemyBrain _brain;
        private LighthouseFloat _lighthouse;
        private Phase _phase;
        // Punto de subida (rumbo local desde el centro del faro)
        private bool _hasEntry;
        private float _entryBearing;
        // Salto (local)
        private Vector3 _leapFrom;
        private Quaternion _leapFromRotation;
        private Vector3 _leapTo;
        private float _leapYaw;
        private float _leapT;
        // Cubierta (XZ local) y rumbo local (grados, 0 = +Z)
        private Vector2 _local;
        private float _yaw;
        private Vector2 _velocity;
        // Objetivo y ataque
        private EnemyTarget _target;
        private float _nextSenseTime;
        private bool _attacking;
        private float _impactTime;
        private float _attackEndTime;
        private float _nextAttackTime;
        // Paseo sin objetivo
        private bool _hasWander;
        private Vector2 _wanderPoint;
        private float _idleUntil;
        // Rodeo de un obstáculo (para no cambiar de lado cada tick)
        private int _avoidIndex = -1;
        private float _avoidSide;

        private EnemyData Data => _brain.Data;

        public override void OnBrainSpawned(EnemyBrain brain)
        {
            _brain = brain;
            _lighthouse = null;
            _phase = Phase.Swim;
            _hasEntry = false;
            _leapT = 0f;
            _local = Vector2.zero;
            _velocity = Vector2.zero;
            _target = default;
            _nextSenseTime = 0f;
            _attacking = false;
            _impactTime = -1f;
            _nextAttackTime = 0f;
            _hasWander = false;
            _idleUntil = 0f;
            _avoidIndex = -1;
            s_active.Remove(this);
            if (brain.HasStateAuthority)
            {
                s_active.Add(this);
            }
        }

        public override void OnBrainReset(EnemyBrain brain)
        {
            // Muere o desaparece: deja de atacar y sale del enjambre (la pose se sigue aplicando muriendo)
            _attacking = false;
            _impactTime = -1f;
            _target = default;
            s_active.Remove(this);
        }

        public override void OnStunned(EnemyBrain brain)
        {
            _attacking = false;
            _impactTime = -1f;
        }

        // ---------- Simulación (host) ----------

        public override void Simulate(EnemyBrain brain, float dt)
        {
            _brain = brain;
            var runner = brain.Runner;
            int tick = runner.Tick;
            var seaTime = tick * (double)runner.DeltaTime;
            // El empuje de las armas llega por EnemyBrain.Knockback (mundo): sobre la cubierta se aplica en local
            var knockback = brain.TakeKnockback();
            if (!EnsureLighthouse())
            {
                FloatOnSea(seaTime, dt);
                return;
            }
            var pose = PoseAtTick(_lighthouse, tick);
            if (_phase == Phase.Deck && knockback.sqrMagnitude > 1e-4f)
            {
                var local = Quaternion.Inverse(pose.rotation) * knockback;
                _velocity += new Vector2(local.x, local.z);
            }

            if (brain.IsDead)
            {
                if (_phase == Phase.Leap) TickLeap(pose, dt);
                else if (_phase == Phase.Deck) ApplyDeck(pose);
                else FloatOnSea(seaTime, dt);
                return;
            }

            if (brain.IsStunned)
            {
                switch (_phase)
                {
                    case Phase.Swim: FloatOnSea(seaTime, dt); break;
                    case Phase.Leap: TickLeap(pose, dt); break;
                    default:
                        _velocity = Vector2.MoveTowards(_velocity, Vector2.zero, Data.acceleration * dt);
                        IntegrateDeck(dt);
                        ApplyDeck(pose);
                        break;
                }
                if (brain.IsStunOver)
                {
                    brain.SetActivity(EnemyState.Chase);
                }
                return;
            }

            var stalled = brain.IsStaggered;
            switch (_phase)
            {
                case Phase.Swim:
                    TickSwim(pose, seaTime, dt, stalled);
                    break;
                case Phase.Leap:
                    TickLeap(pose, dt);
                    break;
                case Phase.Deck:
                    TickDeck(pose, dt, stalled);
                    break;
            }
        }

        // ---------- Nado y salto ----------

        private void TickSwim(Pose pose, double seaTime, float dt, bool stalled)
        {
            if (!_hasEntry)
            {
                ChooseEntry(pose);
            }
            if (_brain.State != EnemyState.Chase)
            {
                _brain.SetActivity(EnemyState.Chase);
            }
            var data = Data;
            var direction = LighthouseDeckLayout.BearingDirection(_entryBearing);
            var radius = LighthouseDeckLayout.OctagonRadius(deck.hullApothem, _entryBearing) + deck.leapStartGap;
            var target = pose.position + pose.rotation * new Vector3(direction.x * radius, 0f, direction.y * radius);
            var position = transform.position;
            var to = target - position;
            to.y = 0f;
            var distance = to.magnitude;
            var step = stalled ? 0f : data.swimSpeed * dt;
            var arrived = distance <= step + 0.02f;
            if (arrived)
            {
                position.x = target.x;
                position.z = target.z;
            }
            else if (step > 0f)
            {
                position += to / distance * step;
            }
            position.y = SeaWaves.Height(position.x, position.z, seaTime) - data.swimDepth;

            var rotation = transform.rotation;
            var face = distance > 0.01f ? to / distance : pose.rotation * new Vector3(-direction.x, 0f, -direction.y);
            face.y = 0f;
            if (face.sqrMagnitude > 1e-4f)
            {
                rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(face, Vector3.up), data.turnSpeed * dt);
            }
            transform.SetPositionAndRotation(position, rotation);
            if (distance < LocalPoseLeadDistance)
            {
                var inverse = Quaternion.Inverse(pose.rotation);
                _brain.SetPlatformLocalPose(inverse * (position - pose.position), inverse * rotation);
            }
            if (arrived && !stalled)
            {
                BeginLeap(pose);
            }
        }

        private void BeginLeap(Pose pose)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            _leapFrom = inverse * (transform.position - pose.position);
            _leapFromRotation = inverse * transform.rotation;
            var direction = LighthouseDeckLayout.BearingDirection(_entryBearing);
            var landRadius = LighthouseDeckLayout.OctagonRadius(deck.walkApothem, _entryBearing) - deck.landingInset;
            var land = ResolveObstacles(direction * landRadius, Data.bodyRadius);
            land = LighthouseDeckLayout.ClampInsideOctagon(land, deck.walkApothem);
            _leapTo = new Vector3(land.x, deck.deckHeight, land.y);
            var inward = land - new Vector2(_leapFrom.x, _leapFrom.z);
            _leapYaw = inward.sqrMagnitude > 1e-4f ? Mathf.Atan2(inward.x, inward.y) * Mathf.Rad2Deg : _entryBearing + 180f;
            _leapT = 0f;
            _phase = Phase.Leap;
            _hasEntry = false;
            _brain.SetPlatform(_lighthouse);
            _brain.SetActivity(EnemyState.Chase);
            // El salto erizado del clip de ataque acompaña la subida (solo visual)
            _brain.CountAttack();
        }

        private void TickLeap(Pose pose, float dt)
        {
            var data = Data;
            _leapT = Mathf.Min(1f, _leapT + dt / Mathf.Max(0.05f, data.deckLeapDuration));
            var t = _leapT;
            var local = Vector3.Lerp(_leapFrom, _leapTo, t);
            var arc = Mathf.Max(0f, data.deckLeapApex - (_leapFrom.y + _leapTo.y) * 0.5f);
            local.y += 4f * arc * t * (1f - t);
            var rotation = Quaternion.Slerp(_leapFromRotation, Quaternion.Euler(0f, _leapYaw, 0f), Mathf.Clamp01(t * 3f));
            transform.SetPositionAndRotation(pose.position + pose.rotation * local, pose.rotation * rotation);
            _brain.SetPlatformLocalPose(local, rotation);
            if (_leapT >= 1f)
            {
                _phase = Phase.Deck;
                _local = new Vector2(_leapTo.x, _leapTo.z);
                _yaw = _leapYaw;
                _velocity = Vector2.zero;
                _nextSenseTime = 0f;
                HostBoardings++;
            }
        }

        // ---------- Cubierta ----------

        private void TickDeck(Pose pose, float dt, bool stalled)
        {
            var data = Data;
            var now = _brain.SimTime;
            if (now >= _nextSenseTime)
            {
                _nextSenseTime = now + data.senseInterval;
                UpdateTarget(pose);
            }
            else if (_target.IsValid && (!_target.Object.IsValid || !_target.IsAlive || _target.IsSwimming))
            {
                LoseTarget();
            }

            var desired = Vector2.zero;
            Vector2? face = null;
            if (_attacking)
            {
                if (_impactTime >= 0f && now >= _impactTime)
                {
                    _impactTime = -1f;
                    TryHitTarget(pose);
                }
                if (now >= _attackEndTime)
                {
                    _attacking = false;
                    _brain.SetActivity(_target.IsValid ? EnemyState.Chase : EnemyState.Idle);
                }
                if (_target.IsValid) face = TargetLocal(pose);
            }
            else if (_target.IsValid)
            {
                var targetLocal = TargetLocal(pose);
                var distance = (targetLocal - _local).magnitude;
                if (distance <= data.attackRange && now >= _nextAttackTime && !stalled && CanStartAttack(now))
                {
                    StartAttack(now);
                    face = targetLocal;
                }
                else
                {
                    desired = Steer(ChaseGoal(targetLocal), data.chaseSpeed, 0.15f);
                    if (distance < data.attackRange * 2f) face = targetLocal;
                    if (_brain.State != EnemyState.Chase) _brain.SetActivity(EnemyState.Chase);
                }
            }
            else
            {
                desired = Wander(now);
            }
            if (stalled || _attacking)
            {
                desired = Vector2.zero;
            }
            else
            {
                desired += Separation();
            }
            _velocity = Vector2.MoveTowards(_velocity, desired, data.acceleration * dt);
            IntegrateDeck(dt);

            // Mira al objetivo de cerca; si no, hacia donde va
            float? goalYaw = null;
            if (face.HasValue)
            {
                var to = face.Value - _local;
                if (to.sqrMagnitude > 1e-4f) goalYaw = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            }
            else if (_velocity.sqrMagnitude > 0.04f)
            {
                goalYaw = Mathf.Atan2(_velocity.x, _velocity.y) * Mathf.Rad2Deg;
            }
            if (goalYaw.HasValue)
            {
                _yaw = Mathf.MoveTowardsAngle(_yaw, goalYaw.Value, data.turnSpeed * dt);
            }
            ApplyDeck(pose);
        }

        private void IntegrateDeck(float dt)
        {
            var next = _local + _velocity * dt;
            next = ResolveObstacles(next, Data.bodyRadius);
            next = LighthouseDeckLayout.ClampInsideOctagon(next, deck.walkApothem);
            // Si el límite la frenó, la velocidad no se acumula contra él
            if (dt > 0f) _velocity = (next - _local) / dt;
            _local = next;
        }

        private void ApplyDeck(Pose pose)
        {
            var local = new Vector3(_local.x, deck.deckHeight, _local.y);
            var rotation = Quaternion.Euler(0f, _yaw, 0f);
            transform.SetPositionAndRotation(pose.position + pose.rotation * local, pose.rotation * rotation);
            _brain.SetPlatformLocalPose(local, rotation);
        }

        // Objetivo: el guardafaros vivo más cercano que esté de pie sobre la cubierta (con algo de apego al actual).
        private void UpdateTarget(Pose pose)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            var best = default(EnemyTarget);
            var bestDistance = float.MaxValue;
            var currentDistance = float.MaxValue;
            foreach (var candidate in EnemyTargeting.Get(_brain.Runner))
            {
                if (!candidate.IsAlive || candidate.IsSwimming)
                {
                    continue;
                }
                var local = inverse * (candidate.Position - pose.position);
                if (!IsOnDeck(local))
                {
                    continue;
                }
                var distance = (new Vector2(local.x, local.z) - _local).magnitude;
                if (_target.IsValid && candidate.Id == _target.Id)
                {
                    currentDistance = distance;
                }
                if (distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            if (!best.IsValid)
            {
                LoseTarget();
                return;
            }
            // Cambia de objetivo solo si el nuevo está claramente más cerca
            if (_target.IsValid && currentDistance < float.MaxValue && currentDistance <= bestDistance + 1.5f)
            {
                return;
            }
            _target = best;
            _hasWander = false;
            _avoidIndex = -1;
        }

        private void LoseTarget()
        {
            _target = default;
            if (_attacking)
            {
                _attacking = false;
                _impactTime = -1f;
            }
        }

        private bool IsOnDeck(Vector3 local)
        {
            return Mathf.Abs(local.y - deck.deckHeight) < 1f
                   && LighthouseDeckLayout.InsideOctagon(new Vector2(local.x, local.z), deck.walkApothem + 0.3f);
        }

        private Vector2 TargetLocal(Pose pose)
        {
            var local = Quaternion.Inverse(pose.rotation) * (_target.Position - pose.position);
            return new Vector2(local.x, local.z);
        }

        // Lejos va directo al objetivo; cerca ocupa su hueco del anillo (orden estable por id, como SwarmAttackBehaviour).
        private Vector2 ChaseGoal(Vector2 targetLocal)
        {
            var data = Data;
            if ((targetLocal - _local).magnitude > data.deckRingApproach)
            {
                return targetLocal;
            }
            var id = _brain.Object.Id.Raw;
            var index = 0;
            var count = 0;
            DeckRaiderBehaviour leader = null;
            foreach (var other in s_active)
            {
                if (other == null || other._phase != Phase.Deck || !other._target.IsValid || other._target.Id != _target.Id
                    || other._brain == null || other._brain.Object == null)
                {
                    continue;
                }
                count++;
                var otherId = other._brain.Object.Id.Raw;
                if (otherId < id) index++;
                if (leader == null || otherId < leader._brain.Object.Id.Raw) leader = other;
            }
            if (count <= 1 || leader == null)
            {
                return targetLocal;
            }
            var offset = leader._local - targetLocal;
            var baseAngle = offset.sqrMagnitude > 1e-4f ? Mathf.Atan2(offset.y, offset.x) : 0f;
            var angle = baseAngle + index * (Mathf.PI * 2f / count);
            var slot = targetLocal + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * data.groupRingRadius;
            slot = ResolveObstacles(slot, data.bodyRadius);
            return LighthouseDeckLayout.ClampInsideOctagon(slot, deck.walkApothem);
        }

        private bool CanStartAttack(float now)
        {
            var data = Data;
            var id = _target.Id;
            if (s_lastAttackStart.TryGetValue(id, out var last) && now - last < data.groupAttackStagger)
            {
                return false;
            }
            var attacking = 0;
            foreach (var other in s_active)
            {
                if (other != this && other != null && other._attacking && other._target.IsValid && other._target.Id == id)
                {
                    attacking++;
                }
            }
            return attacking < data.groupMaxSimultaneousAttackers;
        }

        private void StartAttack(float now)
        {
            var data = Data;
            _attacking = true;
            _impactTime = now + data.attackImpactTime;
            _attackEndTime = now + data.attackDuration;
            _nextAttackTime = now + Mathf.Max(data.attackCooldown, data.attackDuration) + _brain.NextRandom() * data.attackCooldownJitter;
            s_lastAttackStart[_target.Id] = now;
            _brain.CountAttack();
            _brain.SetActivity(EnemyState.Attack);
        }

        // Impacto del salto: daña si el objetivo sigue a su alcance y sobre la cubierta.
        private void TryHitTarget(Pose pose)
        {
            if (!_target.IsValid || !_target.IsAlive || _target.IsSwimming)
            {
                return;
            }
            var data = Data;
            var targetLocal = TargetLocal(pose);
            if ((targetLocal - _local).magnitude > data.attackRange + data.attackReach)
            {
                return;
            }
            var targetPosition = _target.Position;
            var toEnemy = transform.position - targetPosition;
            toEnemy.y = 0f;
            var hitPoint = targetPosition + Vector3.up * 0.6f + (toEnemy.sqrMagnitude > 1e-4f ? toEnemy.normalized * 0.35f : Vector3.zero);
            if (_target.Damageable.ApplyDamage(data.attackDamage, new DamageSource(DamageKind.Enemy, _brain.Object, hitPoint)))
            {
                HostPlayerHits++;
                HostPlayerDamage += data.attackDamage;
            }
        }

        // Paseo por la cubierta sin nadie a quien atacar (espera a que vuelvan los guardafaros).
        private Vector2 Wander(float now)
        {
            var data = Data;
            if (!_hasWander)
            {
                if (now < _idleUntil)
                {
                    if (_brain.State != EnemyState.Idle) _brain.SetActivity(EnemyState.Idle);
                    return Vector2.zero;
                }
                var bearing = _brain.NextRandom() * 360f;
                var radius = Mathf.Lerp(deck.wanderRadius.x, deck.wanderRadius.y, _brain.NextRandom());
                var point = ResolveObstacles(LighthouseDeckLayout.BearingDirection(bearing) * radius, data.bodyRadius);
                _wanderPoint = LighthouseDeckLayout.ClampInsideOctagon(point, deck.walkApothem);
                _hasWander = true;
                _avoidIndex = -1;
                _brain.SetActivity(EnemyState.Patrol);
            }
            if ((_wanderPoint - _local).magnitude <= 0.3f)
            {
                _hasWander = false;
                _idleUntil = now + Mathf.Lerp(data.patrolWait.x, data.patrolWait.y, _brain.NextRandom());
                return Vector2.zero;
            }
            return Steer(_wanderPoint, data.patrolSpeed, 0.3f);
        }

        // Velocidad deseada hacia 'goal' rodeando el obstáculo más cercano que corte el camino (por su tangente).
        private Vector2 Steer(Vector2 goal, float speed, float stopDistance)
        {
            var to = goal - _local;
            var distance = to.magnitude;
            if (distance <= stopDistance)
            {
                return Vector2.zero;
            }
            var direction = to / distance;
            var body = Data.bodyRadius + ObstacleMargin;
            var hitIndex = -1;
            var hitAlong = float.MaxValue;
            var obstacles = deck.obstacles;
            var floors = LighthouseFloors.CurrentFloors;
            for (var i = 0; i < obstacles.Count; i++)
            {
                if (!obstacles[i].IsActive(floors))
                {
                    continue;
                }
                var center = obstacles[i].Center;
                var radius = obstacles[i].radius + body;
                var along = Vector2.Dot(center - _local, direction);
                if (along <= 0f || along > distance + radius)
                {
                    continue;
                }
                var t = Mathf.Clamp(along, 0f, distance);
                if ((center - (_local + direction * t)).magnitude >= radius || (goal - center).magnitude < radius)
                {
                    continue;
                }
                if (along < hitAlong)
                {
                    hitAlong = along;
                    hitIndex = i;
                }
            }
            if (hitIndex >= 0)
            {
                var center = obstacles[hitIndex].Center;
                var radius = obstacles[hitIndex].radius + body;
                var toCenter = center - _local;
                var centerDistance = toCenter.magnitude;
                if (centerDistance > radius * 0.98f)
                {
                    if (hitIndex != _avoidIndex)
                    {
                        var cross = toCenter.x * to.y - toCenter.y * to.x;
                        _avoidSide = Mathf.Abs(cross) > 0.01f ? Mathf.Sign(cross) : ((_brain.Object.Id.Raw & 1) == 0 ? 1f : -1f);
                        _avoidIndex = hitIndex;
                    }
                    var angle = Mathf.Asin(Mathf.Clamp01(radius / centerDistance)) + 0.05f;
                    direction = Rotate(toCenter / centerDistance, _avoidSide * angle);
                }
            }
            else
            {
                _avoidIndex = -1;
            }
            // Frena al llegar para no oscilar sobre el punto
            var arrival = Mathf.Clamp01((distance - stopDistance) / 0.6f);
            return direction * (speed * Mathf.Max(0.25f, arrival));
        }

        private Vector2 Separation()
        {
            var data = Data;
            var radius = data.separationRadius;
            if (radius <= 0f || data.separationStrength <= 0f)
            {
                return Vector2.zero;
            }
            var push = Vector2.zero;
            foreach (var other in s_active)
            {
                if (other == this || other == null || other._phase != Phase.Deck || other._brain == null || other._brain.IsDead)
                {
                    continue;
                }
                var away = _local - other._local;
                var distance = away.magnitude;
                if (distance >= radius)
                {
                    continue;
                }
                var direction = distance > 0.001f ? away / distance
                    : Rotate(Vector2.up, (_brain.Object.Id.Raw * 137 % 360) * Mathf.Deg2Rad);
                push += direction * ((1f - distance / radius) * data.separationStrength);
            }
            return push;
        }

        private Vector2 ResolveObstacles(Vector2 point, float body)
        {
            var obstacles = deck.obstacles;
            var floors = LighthouseFloors.CurrentFloors;
            for (var i = 0; i < obstacles.Count; i++)
            {
                if (!obstacles[i].IsActive(floors))
                {
                    continue;
                }
                var center = obstacles[i].Center;
                var radius = obstacles[i].radius + body;
                var away = point - center;
                var distance = away.magnitude;
                if (distance >= radius)
                {
                    continue;
                }
                point = center + (distance > 1e-4f ? away / distance : LighthouseDeckLayout.BearingDirection(obstacles[i].bearing)) * radius;
            }
            return point;
        }

        // ---------- Punto de subida ----------

        // Por la cara por la que llega, lejos de la rampa y separada de las que nadan a la vez.
        private void ChooseEntry(Pose pose)
        {
            var local = Quaternion.Inverse(pose.rotation) * (transform.position - pose.position);
            var bearing = new Vector2(local.x, local.z).sqrMagnitude > 0.01f
                ? LighthouseDeckLayout.BearingOf(new Vector2(local.x, local.z))
                : _brain.NextRandom() * 360f;
            bearing = AvoidRamp(bearing);
            var spacing = deck.entrySpacingDegrees;
            if (spacing > 0f)
            {
                for (var pass = 0; pass < 6; pass++)
                {
                    var moved = false;
                    foreach (var other in s_active)
                    {
                        if (other == this || other == null || other._phase != Phase.Swim || !other._hasEntry)
                        {
                            continue;
                        }
                        var delta = Mathf.DeltaAngle(other._entryBearing, bearing);
                        if (Mathf.Abs(delta) < spacing)
                        {
                            bearing = AvoidRamp(other._entryBearing + (delta >= 0f ? spacing : -spacing));
                            moved = true;
                        }
                    }
                    if (!moved) break;
                }
            }
            _entryBearing = Mathf.Repeat(bearing, 360f);
            _hasEntry = true;
        }

        private float AvoidRamp(float bearing)
        {
            var delta = Mathf.DeltaAngle(deck.rampBearing, bearing);
            if (Mathf.Abs(delta) < deck.rampHalfAngle)
            {
                bearing = deck.rampBearing + (delta >= 0f ? deck.rampHalfAngle : -deck.rampHalfAngle);
            }
            return bearing;
        }

        // ---------- Utilidades ----------

        private void FloatOnSea(double seaTime, float dt)
        {
            var position = transform.position;
            position.y = SeaWaves.Height(position.x, position.z, seaTime) - Data.swimDepth;
            var forward = transform.forward;
            forward.y = 0f;
            var rotation = transform.rotation;
            if (forward.sqrMagnitude > 1e-4f)
            {
                rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(forward, Vector3.up), 300f * dt);
            }
            transform.SetPositionAndRotation(position, rotation);
        }

        private static Pose PoseAtTick(LighthouseFloat lighthouse, int tick)
        {
            if (lighthouse != s_poseOwner || tick != s_poseTick)
            {
                s_poseOwner = lighthouse;
                s_poseTick = tick;
                s_pose = lighthouse.EvaluatePoseAtTick(tick);
            }
            return s_pose;
        }

        private bool EnsureLighthouse()
        {
            if (deck == null)
            {
                return false;
            }
            if (_lighthouse != null && _lighthouse.Object != null && _lighthouse.Object.IsValid)
            {
                return true;
            }
            _lighthouse = null;
            var state = LighthouseState.Instance;
            if (state != null)
            {
                _lighthouse = state.GetComponent<LighthouseFloat>();
            }
            if (_lighthouse == null && _brain.Runner.Tick % 32 == 0)
            {
                _lighthouse = FindAnyObjectByType<LighthouseFloat>();
            }
            return _lighthouse != null && _lighthouse.Object != null && _lighthouse.Object.IsValid;
        }

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            var c = Mathf.Cos(radians);
            var s = Mathf.Sin(radians);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public string Describe()
        {
            var target = _target.IsValid ? _target.Object.InputAuthority.ToString() : "-";
            return $"fase={_phase} subida={(_hasEntry ? $"{_entryBearing:F0}°" : "-")} cubierta=({_local.x:F2},{_local.y:F2}) " +
                   $"objetivo={target} atacando={_attacking} salto={_leapT:F2}";
        }
    }
}
