using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Ahogado (F4-08): eco grande de la Zona 2, lento y resistente. Solo host (OwnsMovement: EnemyBrain lo llama en cada
    // tick, también aturdido y muriendo). Fases, todas en el espacio local del faro (pegado a él desde que aparece, como la
    // Chispa de cubierta: publica la pose local [Networked] y EnemyVisual lo dibuja sobre el faro tal como se ve):
    //   Emerge: al aparecer se coloca en el agua junto al casco, en el rumbo por el que llega su tanda, con el agua a la
    //           cintura, y no mueve la raíz mientras dura el clip Emerge (2,4 s; el modelo sube solo). La primera mitad
    //           sigue bajo el agua: no recibe daño (sí se le puede aturdir).
    //   Haul:   se iza por el borde a la cubierta (deckLeapDuration, más lento que el salto de la Chispa).
    //   Deck:   camina despacio hacia el guardafaros más cercano que esté sobre la cubierta y le da un golpe de área
    //           delante de él (daña a todos los que pille en el arco). Si no hay nadie en la cubierta, va a la torre y la
    //           golpea (integridad del faro): no se puede dejar el faro solo con un Ahogado encima.
    // Resistente: mucha vida, casi no lo empujan (EnemyData.knockbackScale), no se frena al recibir golpes
    // (hitStaggerDuration 0) y el aturdido le dura la mitad (stunDurationScale). El haz ×2 y el botín son los de siempre.
    public class AhogadoBehaviour : EnemyBehaviour
    {
        public enum Phase : byte
        {
            Emerge, // saliendo del agua junto al casco (la raíz quieta)
            Haul,   // se iza por el borde a la cubierta
            Deck    // sobre la cubierta: persigue, golpea en área o golpea la torre
        }

        [Tooltip("Geometría de la cubierta del faro (Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset).")]
        [SerializeField] private LighthouseDeckLayout deck;

        // walkApothem del asset = cara interior de la barrera menos el cuerpo de una Chispa (0,35)
        private const float LayoutBodyRadius = 0.35f;
        private const float ObstacleMargin = 0.1f;
        private const string TowerName = "Torre";

        // Host: Ahogados vivos (reparto de puntos de salida, separación)
        private static readonly List<AhogadoBehaviour> s_active = new List<AhogadoBehaviour>();
        // Pose del faro del tick (la comparten todos los Ahogados del mismo tick)
        private static LighthouseFloat s_poseOwner;
        private static int s_poseTick = int.MinValue;
        private static Pose s_pose;

        // Host: medidas para depuración (EnemyDebug.Drowned)
        public static int HostEmerged { get; private set; }
        public static int HostBoardings { get; private set; }
        public static int HostSlams { get; private set; }
        public static int HostPlayerHits { get; private set; }
        public static float HostPlayerDamage { get; private set; }
        public static int HostStructureHits { get; private set; }
        public static float HostStructureDamage { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_active.Clear();
            s_poseOwner = null;
            s_poseTick = int.MinValue;
            ResetHostStats();
        }

        public static void ResetHostStats()
        {
            HostEmerged = 0;
            HostBoardings = 0;
            HostSlams = 0;
            HostPlayerHits = 0;
            HostPlayerDamage = 0f;
            HostStructureHits = 0;
            HostStructureDamage = 0f;
        }

        public override bool OwnsMovement => true;

        // Solo host
        public Phase CurrentPhase => _phase;
        public bool OnDeck => _phase == Phase.Deck;
        public bool IsSubmerged => _phase == Phase.Emerge && (!_placed || _brain == null || _brain.SimTime < _vulnerableAt);

        private EnemyBrain _brain;
        private LighthouseFloat _lighthouse;
        private Phase _phase;
        private bool _placed;
        // Salida del agua (local)
        private float _bearing;
        private Vector3 _emergeLocal;
        private float _emergeEnd;
        private float _vulnerableAt;
        // Izado (local)
        private Vector3 _haulFrom;
        private Vector3 _haulTo;
        private float _haulT;
        // Cubierta (XZ local) y rumbo local (grados, 0 = +Z)
        private Vector2 _local;
        private float _yaw;
        private Vector2 _velocity;
        // Objetivo y ataque
        private EnemyTarget _target;
        private float _nextSenseTime;
        private bool _attacking;
        private bool _attackOnStructure;
        private float _impactTime = -1f;
        private float _attackEndTime;
        private float _nextAttackTime;
        // Rodeo de un obstáculo (para no cambiar de lado cada tick)
        private int _avoidIndex = -1;
        private float _avoidSide;

        private EnemyData Data => _brain.Data;
        // Apotema máxima de su centro sobre la cubierta (es más ancho que una Chispa)
        private float WalkApothem => Mathf.Max(1f, deck.walkApothem + LayoutBodyRadius - Data.bodyRadius);

        public override void OnBrainSpawned(EnemyBrain brain)
        {
            _brain = brain;
            _lighthouse = null;
            _phase = Phase.Emerge;
            _placed = false;
            _haulT = 0f;
            _local = Vector2.zero;
            _velocity = Vector2.zero;
            _target = default;
            _nextSenseTime = 0f;
            _attacking = false;
            _impactTime = -1f;
            _nextAttackTime = 0f;
            _avoidIndex = -1;
            s_active.Remove(this);
            if (!brain.HasStateAuthority)
            {
                return;
            }
            s_active.Add(this);
            // Se coloca ya en el tick de aparición: los clientes no lo ven nunca en el punto de la tanda (a 26 m)
            if (EnsureLighthouse())
            {
                PlaceAtEmergence(PoseAtTick(_lighthouse, brain.Runner.Tick));
            }
        }

        public override void OnBrainReset(EnemyBrain brain)
        {
            // Muere o desaparece: deja de atacar (la pose se sigue aplicando muriendo)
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

        // Bajo el agua (primera mitad de Emerge) no recibe daño.
        public override float ModifyDamage(EnemyBrain brain, float amount, DamageSource source)
        {
            return IsSubmerged ? 0f : amount;
        }

        // ---------- Simulación (host) ----------

        public override void Simulate(EnemyBrain brain, float dt)
        {
            _brain = brain;
            var runner = brain.Runner;
            int tick = runner.Tick;
            // El empuje de las armas llega por EnemyBrain.Knockback (ya reducido por knockbackScale)
            var knockback = brain.TakeKnockback();
            if (!EnsureLighthouse())
            {
                FloatOnSea(tick * (double)runner.DeltaTime, dt);
                return;
            }
            var pose = PoseAtTick(_lighthouse, tick);
            if (!_placed)
            {
                PlaceAtEmergence(pose);
            }
            if (_phase == Phase.Deck && knockback.sqrMagnitude > 1e-4f)
            {
                var local = Quaternion.Inverse(pose.rotation) * knockback;
                _velocity += new Vector2(local.x, local.z);
            }

            if (brain.IsDead)
            {
                switch (_phase)
                {
                    case Phase.Emerge: ApplyLocal(pose, _emergeLocal, _yaw); break;
                    case Phase.Haul: TickHaul(pose, dt); break;
                    default:
                        _velocity = Vector2.zero;
                        ApplyDeck(pose);
                        break;
                }
                return;
            }

            var now = brain.SimTime;
            switch (_phase)
            {
                case Phase.Emerge:
                    ApplyLocal(pose, _emergeLocal, _yaw);
                    // El clip Emerge no lo cortan ni golpes ni aturdido; aturdido al acabar, espera en el agua
                    if (now >= _emergeEnd && !brain.IsStunned)
                    {
                        BeginHaul(pose);
                    }
                    break;
                case Phase.Haul:
                    // A medio izado sigue aunque lo aturdan (no se queda colgado del borde)
                    TickHaul(pose, dt);
                    break;
                default:
                    if (brain.IsStunned)
                    {
                        _velocity = Vector2.MoveTowards(_velocity, Vector2.zero, Data.acceleration * dt);
                        IntegrateDeck(dt);
                        ApplyDeck(pose);
                    }
                    else
                    {
                        TickDeck(pose, dt);
                    }
                    break;
            }
            if (brain.IsStunOver)
            {
                brain.SetActivity(_phase == Phase.Emerge ? EnemyState.Idle : EnemyState.Chase);
            }
        }

        // ---------- Salida del agua e izado ----------

        // Punto de salida: en el rumbo por el que llega (lejos de la rampa y separado de los otros Ahogados), fuera del casco.
        private void PlaceAtEmergence(Pose pose)
        {
            var data = Data;
            var local = Quaternion.Inverse(pose.rotation) * (transform.position - pose.position);
            var flat = new Vector2(local.x, local.z);
            var bearing = flat.sqrMagnitude > 0.01f ? LighthouseDeckLayout.BearingOf(flat) : _brain.NextRandom() * 360f;
            bearing = AvoidRamp(bearing);
            var spacing = data.emergeSpacingDegrees;
            if (spacing > 0f)
            {
                for (var pass = 0; pass < 6; pass++)
                {
                    var moved = false;
                    foreach (var other in s_active)
                    {
                        if (other == this || other == null || !other._placed || other._phase == Phase.Deck)
                        {
                            continue;
                        }
                        var delta = Mathf.DeltaAngle(other._bearing, bearing);
                        if (Mathf.Abs(delta) < spacing)
                        {
                            bearing = AvoidRamp(other._bearing + (delta >= 0f ? spacing : -spacing));
                            moved = true;
                        }
                    }
                    if (!moved) break;
                }
            }
            _bearing = Mathf.Repeat(bearing, 360f);
            var direction = LighthouseDeckLayout.BearingDirection(_bearing);
            var radius = LighthouseDeckLayout.OctagonRadius(deck.hullApothem, _bearing) + data.emergeHullGap;
            _emergeLocal = new Vector3(direction.x * radius, -data.emergeDepth, direction.y * radius);
            _yaw = _bearing + 180f; // mira al faro
            _phase = Phase.Emerge;
            _placed = true;
            var now = _brain.SimTime;
            _emergeEnd = now + data.emergeDuration;
            _vulnerableAt = now + data.emergeVulnerableAfter;
            _brain.SetPlatform(_lighthouse);
            _brain.SetActivity(EnemyState.Idle);
            ApplyLocal(pose, _emergeLocal, _yaw);
            HostEmerged++;
        }

        private void BeginHaul(Pose pose)
        {
            var direction = LighthouseDeckLayout.BearingDirection(_bearing);
            var land = direction * (LighthouseDeckLayout.OctagonRadius(WalkApothem, _bearing) - deck.landingInset);
            land = ResolveObstacles(land, Data.bodyRadius);
            land = LighthouseDeckLayout.ClampInsideOctagon(land, WalkApothem);
            _haulFrom = _emergeLocal;
            _haulTo = new Vector3(land.x, deck.deckHeight, land.y);
            _haulT = 0f;
            _phase = Phase.Haul;
            _brain.SetActivity(EnemyState.Chase);
            // Brazo arriba y golpe del clip de ataque: se agarra al borde y se iza (solo visual)
            _brain.CountAttack();
        }

        private void TickHaul(Pose pose, float dt)
        {
            var data = Data;
            _haulT = Mathf.Min(1f, _haulT + dt / Mathf.Max(0.05f, data.deckLeapDuration));
            // Pesado: arranca y llega despacio
            var s = Mathf.SmoothStep(0f, 1f, _haulT);
            var local = Vector3.Lerp(_haulFrom, _haulTo, s);
            var arc = Mathf.Max(0f, data.deckLeapApex - (_haulFrom.y + _haulTo.y) * 0.5f);
            local.y += 4f * arc * s * (1f - s);
            ApplyLocal(pose, local, _yaw);
            if (_haulT >= 1f)
            {
                _phase = Phase.Deck;
                _local = new Vector2(_haulTo.x, _haulTo.z);
                _velocity = Vector2.zero;
                _nextSenseTime = 0f;
                // Un respiro antes del primer golpe
                _nextAttackTime = _brain.SimTime + 0.5f;
                HostBoardings++;
            }
        }

        // ---------- Cubierta ----------

        private void TickDeck(Pose pose, float dt)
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
                _target = default;
            }

            var desired = Vector2.zero;
            Vector2? face = null;
            if (_attacking)
            {
                if (_impactTime >= 0f && now >= _impactTime)
                {
                    _impactTime = -1f;
                    if (_attackOnStructure) HitStructure();
                    else Slam(pose);
                }
                if (now >= _attackEndTime)
                {
                    _attacking = false;
                    _brain.SetActivity(EnemyState.Chase);
                }
                if (_attackOnStructure) face = TowerCenter;
                else if (_target.IsValid) face = TargetLocal(pose);
            }
            else if (_target.IsValid)
            {
                var targetLocal = TargetLocal(pose);
                var distance = (targetLocal - _local).magnitude;
                if (distance <= data.attackRange && now >= _nextAttackTime)
                {
                    StartAttack(now, false);
                    face = targetLocal;
                }
                else
                {
                    desired = Steer(targetLocal, data.chaseSpeed, data.attackRange * 0.7f);
                    if (distance < data.attackRange * 2f) face = targetLocal;
                    if (_brain.State != EnemyState.Chase) _brain.SetActivity(EnemyState.Chase);
                }
            }
            else if (CanHitStructure())
            {
                // Nadie en la cubierta: a la torre
                var stand = TowerStandPoint();
                if ((stand - _local).magnitude <= 0.35f)
                {
                    face = TowerCenter;
                    if (now >= _nextAttackTime) StartAttack(now, true);
                    else if (_brain.State != EnemyState.Idle) _brain.SetActivity(EnemyState.Idle);
                }
                else
                {
                    desired = Steer(stand, data.patrolSpeed, 0.2f);
                    if (_brain.State != EnemyState.Chase) _brain.SetActivity(EnemyState.Chase);
                }
            }
            else if (_brain.State != EnemyState.Idle)
            {
                _brain.SetActivity(EnemyState.Idle);
            }

            if (_attacking)
            {
                desired = Vector2.zero;
            }
            else
            {
                desired += Separation();
            }
            _velocity = Vector2.MoveTowards(_velocity, desired, data.acceleration * dt);
            IntegrateDeck(dt);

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

        private void StartAttack(float now, bool structure)
        {
            var data = Data;
            _attacking = true;
            _attackOnStructure = structure;
            _impactTime = now + data.attackImpactTime;
            _attackEndTime = now + data.attackDuration;
            _nextAttackTime = now + Mathf.Max(data.attackCooldown, data.attackDuration) + _brain.NextRandom() * data.attackCooldownJitter;
            _brain.CountAttack();
            _brain.SetActivity(EnemyState.Attack);
        }

        // Golpe de área: todos los guardafaros de la cubierta dentro del alcance y del arco delante de él.
        private void Slam(Pose pose)
        {
            var data = Data;
            HostSlams++;
            var inverse = Quaternion.Inverse(pose.rotation);
            var forward = LighthouseDeckLayout.BearingDirection(_yaw);
            var reach = data.attackRange + data.attackReach;
            var halfArc = data.attackArcDegrees * 0.5f;
            foreach (var candidate in EnemyTargeting.Get(_brain.Runner))
            {
                if (!candidate.IsAlive || candidate.IsSwimming)
                {
                    continue;
                }
                var local3 = inverse * (candidate.Position - pose.position);
                if (!IsOnDeck(local3))
                {
                    continue;
                }
                var to = new Vector2(local3.x, local3.z) - _local;
                var distance = to.magnitude;
                if (distance > reach)
                {
                    continue;
                }
                if (distance > 0.5f && halfArc < 180f && Vector2.Angle(forward, to) > halfArc)
                {
                    continue;
                }
                var position = candidate.Position;
                var toEnemy = transform.position - position;
                toEnemy.y = 0f;
                var hitPoint = position + Vector3.up * 0.6f + (toEnemy.sqrMagnitude > 1e-4f ? toEnemy.normalized * 0.35f : Vector3.zero);
                if (candidate.Damageable.ApplyDamage(data.attackDamage, new DamageSource(DamageKind.Enemy, _brain.Object, hitPoint)))
                {
                    HostPlayerHits++;
                    HostPlayerDamage += data.attackDamage;
                }
            }
        }

        private bool CanHitStructure()
        {
            var state = LighthouseState.Instance;
            return state != null && state.IsReady && state.CanReceiveDamage && Data.structureDamage > 0f;
        }

        // Golpe a la torre: resta integridad (el faro ignora el daño si ya está a 0).
        private void HitStructure()
        {
            var state = LighthouseState.Instance;
            if (state == null || !state.IsReady)
            {
                return;
            }
            var point = transform.position + transform.forward * (Data.bodyRadius + Data.structureStandoff) + Vector3.up * 1f;
            var applied = state.HostDamageIntegrity(Data.structureDamage, new DamageSource(DamageKind.Enemy, _brain.Object, point));
            if (applied > 0f)
            {
                HostStructureHits++;
                HostStructureDamage += applied;
            }
        }

        // Objetivo: el guardafaros vivo más cercano sobre la cubierta, a menos de detectionRadius (con apego al actual).
        private void UpdateTarget(Pose pose)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            var best = default(EnemyTarget);
            var bestDistance = Data.detectionRadius;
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
                _target = default;
                return;
            }
            // Cambia de objetivo solo si el nuevo está claramente más cerca
            if (_target.IsValid && currentDistance < float.MaxValue && currentDistance <= bestDistance + 1.5f)
            {
                return;
            }
            _target = best;
            _avoidIndex = -1;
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

        private Vector2 TowerCenter
        {
            get
            {
                var index = TowerIndex();
                return index >= 0 ? deck.obstacles[index].Center : Vector2.zero;
            }
        }

        // Punto junto a la pared de la torre por el lado en que está él.
        private Vector2 TowerStandPoint()
        {
            var index = TowerIndex();
            var center = index >= 0 ? deck.obstacles[index].Center : Vector2.zero;
            var radius = (index >= 0 ? deck.obstacles[index].radius : 2.8f) + Data.bodyRadius + Data.structureStandoff;
            var away = _local - center;
            var direction = away.sqrMagnitude > 1e-4f ? away.normalized : LighthouseDeckLayout.BearingDirection(_bearing);
            var point = ResolveObstacles(center + direction * radius, Data.bodyRadius);
            return LighthouseDeckLayout.ClampInsideOctagon(point, WalkApothem);
        }

        private int TowerIndex()
        {
            var obstacles = deck.obstacles;
            var fallback = -1;
            for (var i = 0; i < obstacles.Count; i++)
            {
                if (obstacles[i].name == TowerName) return i;
                if (obstacles[i].distance < 0.5f && (fallback < 0 || obstacles[i].radius > obstacles[fallback].radius)) fallback = i;
            }
            return fallback;
        }

        private void IntegrateDeck(float dt)
        {
            var next = _local + _velocity * dt;
            next = ResolveObstacles(next, Data.bodyRadius);
            next = LighthouseDeckLayout.ClampInsideOctagon(next, WalkApothem);
            if (dt > 0f) _velocity = (next - _local) / dt;
            _local = next;
        }

        private void ApplyDeck(Pose pose)
        {
            ApplyLocal(pose, new Vector3(_local.x, deck.deckHeight, _local.y), _yaw);
        }

        private void ApplyLocal(Pose pose, Vector3 local, float yaw)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(pose.position + pose.rotation * local, pose.rotation * rotation);
            _brain.SetPlatformLocalPose(local, rotation);
        }

        // Velocidad deseada hacia 'goal' rodeando el obstáculo más cercano que corte el camino (como DeckRaiderBehaviour).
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

        // Sin faro (no debería pasar en una oleada): flota en el sitio.
        private void FloatOnSea(double seaTime, float dt)
        {
            var position = transform.position;
            position.y = SeaWaves.Height(position.x, position.z, seaTime) - Data.emergeDepth;
            transform.position = position;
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
            var target = _target.IsValid ? _target.Object.InputAuthority.ToString() : (_phase == Phase.Deck ? "torre" : "-");
            var emerge = _phase == Phase.Emerge && _brain != null ? $" sale={Mathf.Max(0f, _emergeEnd - _brain.SimTime):F1}s bajoAgua={IsSubmerged}" : string.Empty;
            return $"fase={_phase} rumbo={_bearing:F0}° cubierta=({_local.x:F2},{_local.y:F2}) objetivo={target} " +
                   $"atacando={(_attacking ? (_attackOnStructure ? "torre" : "área") : "no")} izado={_haulT:F2}{emerge}";
        }
    }
}
