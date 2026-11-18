using System;
using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Lado del faro (rumbo en el mundo desde su centro: norte = +Z, este = +X).
    public enum CompassSide : byte
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    // Trepador (F3-05): nada hasta el faro, se agarra al casco, sube por la pared exterior y golpea la estructura
    // (LighthouseState.HostDamageIntegrity, DamageKind.Enemy) hasta que lo matan. Ignora a los jugadores.
    // Solo host (OwnsMovement: EnemyBrain lo llama en cada tick, también aturdido y muriendo).
    // Fases: Swim -> Grab -> Climb -> Attack. Aturdido en la pared (fallOnStun) -> Fall (cae al agua) -> Swim.
    // En la pared vive en el espacio local del faro (punto de la pared + altura) y cada tick se recoloca con la pose
    // del faro en ese tick (LighthouseFloat.EvaluatePoseAtTick): sigue el balanceo sin física ni NavMesh.
    // Los clientes reciben el transform por NetworkTransform y EnemyVisual lo lleva al instante de render del faro
    // con EnemyBrain.PlatformId (igual que PlayerPlatformRider con los jugadores).
    public class TrepadorBehaviour : EnemyBehaviour
    {
        public enum Phase : byte
        {
            Swim,   // nada hacia su punto de la pared (o flota aturdido)
            Grab,   // se agarra: gira de horizontal a pegado a la pared
            Climb,  // sube por la pared
            Attack, // a la altura de ataque: golpea la estructura
            Fall    // se soltó (aturdido): cae al agua
        }

        private const byte ClimbStartedEvent = 1;
        private const float Gravity = 9.81f;
        // Las garras golpean a esta distancia por delante del pivote (punto del impacto)
        private const float ClawReach = 0.6f;
        // Medio ancho del cuerpo con las patas abiertas (1,48 m): la pared debe seguir a los dos lados
        private const float BodyHalfWidth = 0.75f;
        // Nadando a menos de esto de su punto ya publica la pose local (EnemyVisual la interpola al agarrarse)
        private const float LocalPoseLeadDistance = 2f;

        // Todas las instancias: un Trepador empieza a trepar (aviso de la HUD).
        public static event Action<EnemyBrain, CompassSide> OnClimbStarted;

        // Host: integridad quitada por todos los Trepadores desde el último ResetHostStats (depuración y medidas).
        public static float HostStructureDamage { get; private set; }
        public static int HostStructureHits { get; private set; }
        public static float HostFirstHitTime { get; private set; } = -1f;
        public static float HostLastHitTime { get; private set; } = -1f;

        // Host: Trepadores vivos con punto elegido (reparto alrededor del faro).
        private static readonly List<TrepadorBehaviour> s_active = new List<TrepadorBehaviour>();
        private static readonly RaycastHit[] s_hits = new RaycastHit[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnClimbStarted = null;
            s_active.Clear();
            ResetHostStats();
        }

        public static void ResetHostStats()
        {
            HostStructureDamage = 0f;
            HostStructureHits = 0;
            HostFirstHitTime = -1f;
            HostLastHitTime = -1f;
        }

        public override bool OwnsMovement => true;

        // Solo host
        public Phase CurrentPhase => _phase;
        public bool IsAttached => _phase == Phase.Grab || _phase == Phase.Climb || _phase == Phase.Attack;
        public float WallHeight => _height;
        public float WallBearing => _bearing;
        public bool HasWallSpot => _hasSpot;
        public Vector3 WallPointLocal => _wallPoint;
        public float DamageDealt => _damageDealt;

        private EnemyBrain _brain;
        private LighthouseFloat _lighthouse;
        private Phase _phase;
        private bool _hasSpot;
        private Vector3 _wallPoint;   // local del faro, y = 0 (sobre la superficie de la pared)
        private Vector3 _wallNormal;  // local, horizontal, hacia fuera
        private float _bearing;       // grados alrededor del faro (local, 0 = +Z del faro)
        private float _height;        // altura local del pivote en la pared
        private float _grabT;
        private Vector3 _grabFrom;
        private Quaternion _grabFromRotation;
        private Vector3 _fallVelocity;
        private float _nextAttackTime;
        private float _impactTime;
        private float _lastNoticeTime;
        private float _damageDealt;

        private EnemyData Data => _brain.Data;

        public override void OnBrainSpawned(EnemyBrain brain)
        {
            _brain = brain;
            _lighthouse = null;
            _phase = Phase.Swim;
            _hasSpot = false;
            _height = 0f;
            _grabT = 0f;
            _fallVelocity = Vector3.zero;
            _nextAttackTime = 0f;
            _impactTime = -1f;
            _lastNoticeTime = float.NegativeInfinity;
            _damageDealt = 0f;
            s_active.Remove(this);
            if (brain.HasStateAuthority)
            {
                s_active.Add(this);
            }
        }

        public override void OnBrainReset(EnemyBrain brain)
        {
            // Muere o desaparece: deja de golpear y libera su sitio en la pared (la pose se sigue aplicando muriendo)
            _impactTime = -1f;
            s_active.Remove(this);
        }

        public override void OnStunned(EnemyBrain brain)
        {
            if (IsAttached && Data.fallOnStun && EnsureLighthouse())
            {
                StartFall(_lighthouse.EvaluatePoseAtTick(brain.Runner.Tick));
            }
            _impactTime = -1f;
        }

        public override void OnBrainEvent(EnemyBrain brain, byte code, byte arg)
        {
            if (code != ClimbStartedEvent)
            {
                return;
            }
            var side = (CompassSide)(arg & 3);
            if (EnemyDebug.LogClimbers)
            {
                Debug.Log($"[Trepador][{(brain.Runner.IsServer ? "Host" : "Client")}] {brain.name} sube por el lado {side} " +
                          $"(tick {brain.Runner.Tick.Raw}).");
            }
            OnClimbStarted?.Invoke(brain, side);
        }

        // ---------- Simulación (host) ----------

        public override void Simulate(EnemyBrain brain, float dt)
        {
            _brain = brain;
            var runner = brain.Runner;
            int tick = runner.Tick;
            var seaTime = tick * (double)runner.DeltaTime;
            if (!EnsureLighthouse())
            {
                // Sin faro (escena de prueba): flota donde está
                if (_phase == Phase.Fall) TickFall(dt, seaTime);
                else FloatOnSea(seaTime, dt);
                return;
            }
            var pose = _lighthouse.EvaluatePoseAtTick(tick);

            if (brain.IsDead)
            {
                // Muere pegado a la pared (el clip lo despega y lo da la vuelta) o en el agua
                if (IsAttached) ApplyAttached(pose);
                else if (_phase == Phase.Fall) TickFall(dt, seaTime);
                else FloatOnSea(seaTime, dt);
                return;
            }

            if (brain.IsStunned)
            {
                if (IsAttached && Data.fallOnStun) StartFall(pose);
                if (_phase == Phase.Fall) TickFall(dt, seaTime);
                else if (IsAttached) ApplyAttached(pose);
                else FloatOnSea(seaTime, dt);
                if (brain.IsStunOver)
                {
                    brain.SetActivity(_phase == Phase.Attack ? EnemyState.Attack : EnemyState.Chase);
                }
                return;
            }

            // Golpeado: se frena un momento (sigue pegado; un ataque en curso termina)
            var stalled = brain.IsStaggered;
            switch (_phase)
            {
                case Phase.Swim:
                    TickSwim(pose, seaTime, dt, stalled);
                    break;
                case Phase.Grab:
                    TickGrab(pose, dt, stalled);
                    break;
                case Phase.Climb:
                    TickClimb(pose, dt, stalled);
                    break;
                case Phase.Attack:
                    TickAttack(pose, stalled);
                    break;
                case Phase.Fall:
                    TickFall(dt, seaTime);
                    break;
            }
        }

        private void TickSwim(Pose pose, double seaTime, float dt, bool stalled)
        {
            if (!_hasSpot)
            {
                ChooseSpot(pose);
            }
            if (_brain.State != EnemyState.Chase)
            {
                _brain.SetActivity(EnemyState.Chase);
            }
            var data = Data;
            var target = pose.position + pose.rotation * (_wallPoint + _wallNormal * data.grabDistance);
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

            // Mira hacia donde nada (hacia la pared)
            var rotation = transform.rotation;
            var face = distance > 0.01f ? to / distance : pose.rotation * -_wallNormal;
            face.y = 0f;
            if (face.sqrMagnitude > 1e-4f)
            {
                rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(face, Vector3.up), data.turnSpeed * dt);
            }
            transform.SetPositionAndRotation(position, rotation);
            if (distance < LocalPoseLeadDistance)
            {
                PublishLocalPose(pose, position, rotation);
            }

            if (arrived && !stalled)
            {
                BeginGrab(pose);
            }
        }

        private void BeginGrab(Pose pose)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            _grabFrom = inverse * (transform.position - pose.position);
            _grabFromRotation = inverse * transform.rotation;
            _grabT = 0f;
            _height = Mathf.Min(_grabFrom.y, Data.wallAttackHeight);
            _phase = Phase.Grab;
            _brain.SetPlatform(_lighthouse);
            _brain.SetActivity(EnemyState.Chase);

            var now = _brain.SimTime;
            if (now - _lastNoticeTime >= Data.climbNoticeCooldown)
            {
                _lastNoticeTime = now;
                var wall = pose.position + pose.rotation * _wallPoint;
                _brain.RaiseEvent(ClimbStartedEvent, (byte)SideOf(pose.position, wall));
            }
        }

        private void TickGrab(Pose pose, float dt, bool stalled)
        {
            if (!stalled)
            {
                _grabT = Mathf.Min(1f, _grabT + dt / Mathf.Max(0.01f, Data.grabDuration));
            }
            ApplyAttached(pose);
            if (_grabT >= 1f)
            {
                _phase = Phase.Climb;
            }
        }

        private void TickClimb(Pose pose, float dt, bool stalled)
        {
            var data = Data;
            if (!stalled)
            {
                _height = Mathf.Min(data.wallAttackHeight, _height + data.climbSpeed * dt);
            }
            ApplyAttached(pose);
            if (_height >= data.wallAttackHeight)
            {
                _phase = Phase.Attack;
                _brain.SetActivity(EnemyState.Attack);
                // Primer golpe tras un respiro corto
                _nextAttackTime = _brain.SimTime + 0.3f;
                _impactTime = -1f;
            }
        }

        private void TickAttack(Pose pose, bool stalled)
        {
            ApplyAttached(pose);
            var data = Data;
            var now = _brain.SimTime;
            if (_impactTime >= 0f && now >= _impactTime)
            {
                _impactTime = -1f;
                HitStructure();
            }
            if (_impactTime < 0f && !stalled && now >= _nextAttackTime)
            {
                _brain.CountAttack();
                _impactTime = now + data.attackImpactTime;
                _nextAttackTime = now + Mathf.Max(data.attackCooldown, data.attackDuration) + _brain.NextRandom() * data.attackCooldownJitter;
            }
        }

        // Impacto de las garras: resta integridad (el faro ignora el daño si ya está a 0).
        private void HitStructure()
        {
            var state = LighthouseState.Instance;
            if (state == null || !state.IsReady)
            {
                return;
            }
            var point = transform.position + transform.forward * ClawReach;
            var applied = state.HostDamageIntegrity(Data.attackDamage, new DamageSource(DamageKind.Enemy, _brain.Object, point));
            if (applied <= 0f)
            {
                return;
            }
            _damageDealt += applied;
            HostStructureDamage += applied;
            HostStructureHits++;
            var now = _brain.SimTime;
            if (HostFirstHitTime < 0f) HostFirstHitTime = now;
            HostLastHitTime = now;
        }

        private void StartFall(Pose pose)
        {
            _phase = Phase.Fall;
            _impactTime = -1f;
            _brain.SetPlatform(null);
            _fallVelocity = pose.rotation * _wallNormal * Data.fallOutwardSpeed + Vector3.up;
        }

        private void TickFall(float dt, double seaTime)
        {
            _fallVelocity.y -= Gravity * dt;
            var position = transform.position + _fallVelocity * dt;
            // Gira a horizontal mirando al faro (para volver a nadar)
            var outward = new Vector3(_fallVelocity.x, 0f, _fallVelocity.z);
            var rotation = transform.rotation;
            if (outward.sqrMagnitude > 1e-4f)
            {
                rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(-outward, Vector3.up), 300f * dt);
            }
            var surface = SeaWaves.Height(position.x, position.z, seaTime) - Data.swimDepth;
            if (position.y <= surface && _fallVelocity.y < 0f)
            {
                position.y = surface;
                _fallVelocity = Vector3.zero;
                _phase = Phase.Swim; // vuelve nadando a su mismo punto
            }
            transform.SetPositionAndRotation(position, rotation);
        }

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

        // Pose en la pared (o a mitad del agarre) con la pose del faro de este tick.
        private void ApplyAttached(Pose pose)
        {
            var wallPosition = _wallPoint + Vector3.up * _height;
            var wallRotation = Quaternion.LookRotation(Vector3.up, _wallNormal);
            Vector3 local;
            Quaternion localRotation;
            if (_phase == Phase.Grab || _grabT < 1f)
            {
                var t = Mathf.SmoothStep(0f, 1f, _grabT);
                local = Vector3.Lerp(_grabFrom, wallPosition, t);
                localRotation = Quaternion.Slerp(_grabFromRotation, wallRotation, t);
            }
            else
            {
                local = wallPosition;
                localRotation = wallRotation;
            }
            transform.SetPositionAndRotation(pose.position + pose.rotation * local, pose.rotation * localRotation);
            _brain.SetPlatformLocalPose(local, localRotation);
        }

        private void PublishLocalPose(Pose pose, Vector3 position, Quaternion rotation)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            _brain.SetPlatformLocalPose(inverse * (position - pose.position), inverse * rotation);
        }

        // ---------- Punto de la pared ----------

        // Elige dónde trepar: la cara del faro en la dirección por la que llega, separada de otros Trepadores.
        private void ChooseSpot(Pose pose)
        {
            var data = Data;
            var local = Quaternion.Inverse(pose.rotation) * (transform.position - pose.position);
            local.y = 0f;
            var bearing = local.sqrMagnitude > 0.01f ? Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg : _brain.NextRandom() * 360f;
            bearing = AvoidOthers(bearing, data.wallSpacingDegrees);

            // Rayo hacia el centro bajo la cubierta; si da en algo que no es pared (la rampa), prueba a los lados.
            // También a medio cuerpo a cada lado: las patas no deben quedar sobre la rampa ni a caballo de una esquina.
            var side = Mathf.Asin(Mathf.Clamp01(BodyHalfWidth / data.wallFallbackRadius)) * Mathf.Rad2Deg;
            for (var i = 0; i <= 12; i++)
            {
                var offset = (i + 1) / 2 * 6f * (i % 2 == 0 ? 1f : -1f);
                var candidate = bearing + offset;
                if (TryProbe(pose, candidate, out var point, out var normal)
                    && TryProbe(pose, candidate - side, out _, out var left) && Vector3.Dot(left, normal) > 0.95f
                    && TryProbe(pose, candidate + side, out _, out var right) && Vector3.Dot(right, normal) > 0.95f)
                {
                    SetSpot(candidate, point, normal);
                    return;
                }
            }
            var direction = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
            SetSpot(bearing, direction * data.wallFallbackRadius, direction);
            Debug.LogWarning($"[Trepador] {_brain.name}: no encuentra la pared del faro a {bearing:F0}°; usa el radio de reserva.", this);
        }

        private void SetSpot(float bearing, Vector3 point, Vector3 normal)
        {
            _bearing = Mathf.Repeat(bearing, 360f);
            _wallPoint = new Vector3(point.x, 0f, point.z);
            _wallNormal = normal;
            _hasSpot = true;
        }

        private float AvoidOthers(float bearing, float spacing)
        {
            if (spacing <= 0f)
            {
                return bearing;
            }
            for (var pass = 0; pass < 8; pass++)
            {
                var moved = false;
                foreach (var other in s_active)
                {
                    if (other == this || other == null || !other._hasSpot)
                    {
                        continue;
                    }
                    var delta = Mathf.DeltaAngle(other._bearing, bearing);
                    if (Mathf.Abs(delta) < spacing)
                    {
                        bearing = other._bearing + (delta >= 0f ? spacing : -spacing);
                        moved = true;
                    }
                }
                if (!moved) break;
            }
            return bearing;
        }

        private bool TryProbe(Pose pose, float bearing, out Vector3 point, out Vector3 normal)
        {
            point = default;
            normal = default;
            var data = Data;
            var direction = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
            var reach = data.wallFallbackRadius + 6f;
            var origin = pose.position + pose.rotation * (direction * reach + Vector3.up * data.wallProbeHeight);
            var count = _brain.Runner.GetPhysicsScene().Raycast(origin, pose.rotation * -direction, s_hits, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = -1;
            var bestDistance = float.MaxValue;
            var root = _lighthouse.transform;
            for (var i = 0; i < count; i++)
            {
                var hit = s_hits[i];
                if (hit.distance >= bestDistance || hit.collider is CharacterController || !hit.collider.transform.IsChildOf(root))
                {
                    continue;
                }
                best = i;
                bestDistance = hit.distance;
            }
            if (best < 0)
            {
                return false;
            }
            var inverse = Quaternion.Inverse(pose.rotation);
            var localNormal = inverse * s_hits[best].normal;
            // Solo paredes casi verticales (la rampa está inclinada)
            if (Mathf.Abs(localNormal.y) > 0.35f)
            {
                return false;
            }
            localNormal.y = 0f;
            normal = localNormal.normalized;
            point = inverse * (s_hits[best].point - pose.position);
            return true;
        }

        private bool EnsureLighthouse()
        {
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

        // Lado del faro en el que está un punto (rumbo en el mundo desde el centro: norte = +Z, este = +X).
        public static CompassSide SideOf(Vector3 center, Vector3 point)
        {
            var bearing = Mathf.Repeat(Mathf.Atan2(point.x - center.x, point.z - center.z) * Mathf.Rad2Deg, 360f);
            return (CompassSide)(Mathf.RoundToInt(bearing / 90f) % 4);
        }

        public string Describe()
        {
            return $"fase={_phase} punto={(_hasSpot ? $"{_bearing:F0}° ({_wallPoint.x:F2},{_wallPoint.z:F2}) n=({_wallNormal.x:F2},{_wallNormal.z:F2})" : "-")} " +
                   $"altura={_height:F2} agarre={_grabT:F2} daño={_damageDealt:F1}";
        }
    }
}
