using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Bebedor de Luz (F4-07; GDD "Enemigos (ecos)": va directo a la lámpara y roba combustible). Ignora a los jugadores:
    // sale del mar, vuela hasta la lámpara de aceite del faro (OilLamp, base de la torre), se pega a ella y bebe
    // combustible (LighthouseState.HostConsumeFuel) a tragos. Lleno (o con el faro sin combustible) se va volando con lo
    // robado y desaparece lejos. Si lo matan, devuelve parte de lo robado como Aceite de Luz a quien dio el golpe final.
    // Solo host (OwnsMovement: EnemyBrain lo llama en cada tick, también aturdido y muriendo). El estado visual
    // (Drinking, combustible robado = bolsa amarilla) va en LightDrinkerVisual ([Networked]).
    //
    // Fases: Approach -> Latch -> Drink -> Flee. Golpeado, empujado o aturdido mientras bebe -> Detached (se suelta,
    // retrocede; aturdido, baja despacio) -> Approach otra vez.
    // Marcos: volando usa el marco del ancla del faro (posición sin oleaje + rumbo fijo, LighthouseFloat.AnchorAtTick):
    // sigue al faro si navega sin cabecear con las olas. Pegado (Latch, Drink) usa la pose del tick
    // (LighthouseFloat.EvaluatePoseAtTick) y publica la pose local para que EnemyVisual lo dibuje pegado sin tirones,
    // igual que el Trepador en la pared.
    // Ruta (waypoints): si llega por el otro lado del faro, rodea la torre por un círculo de orbitRadius hasta quedar
    // dentro del sector de la lámpara; luego baja en rampa hasta su sitio de beber. Hasta 3 sitios (delante y a los
    // lados de la boca de carga); si están ocupados espera en el aire delante de la lámpara.
    // Mordisco: si un guardafaros se le pone delante mientras bebe, muerde (Attack, impacto a 0,42 s, daño pequeño).
    public class LightDrinkerBehaviour : EnemyBehaviour
    {
        public enum Phase : byte
        {
            Approach, // vuela hacia la lámpara (rodea la torre si hace falta)
            Latch,    // se pega a la lámpara (fundido hasta la pose de beber)
            Drink,    // bebe a tragos
            Detached, // soltado por un golpe o aturdido: retrocede y vuelve
            Flee      // lleno: se va volando y desaparece
        }

        private const float MaxPushSpeed = 6f;
        private const float PushDamping = 5f;
        private const float WaterClearance = 0.3f;
        private const float DeckClearance = 0.02f;
        // Radio de la cubierta (barrera a 6,1 m): dentro, aturdido baja hasta la cubierta; fuera, hasta el mar
        private const float DeckRadius = 6.1f;
        private const float DeckHeight = 1.2f;
        // Centro del cuerpo y cabeza (ficha: cápsula de 1,6 m, centro a 0,9; esfera de 0,25 en la cabeza)
        private static readonly Vector3 BodyCenter = new Vector3(0f, 0.9f, 0.1f);
        private static readonly Vector3 RestMouth = new Vector3(0f, 1.83f, 0.56f);
        private const float HeadRadius = 0.3f;

        // Host: Bebedores vivos (reparto de los sitios de la lámpara).
        private static readonly List<LightDrinkerBehaviour> s_active = new List<LightDrinkerBehaviour>();

        // Host: medidas desde el último ResetHostStats (depuración y equilibrio).
        public static float HostFuelStolen { get; private set; }
        public static int HostSips { get; private set; }
        public static int HostFled { get; private set; }
        public static float HostFuelEscaped { get; private set; }
        public static int HostOilReturned { get; private set; }
        public static int HostBites { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_active.Clear();
            ResetHostStats();
        }

        public static void ResetHostStats()
        {
            HostFuelStolen = 0f;
            HostSips = 0;
            HostFled = 0;
            HostFuelEscaped = 0f;
            HostOilReturned = 0;
            HostBites = 0;
        }

        public override bool OwnsMovement => true;

        // Solo host
        public Phase CurrentPhase => _phase;
        public int Slot => _slot;
        public bool IsAttached => _phase == Phase.Latch || _phase == Phase.Drink;
        public float Stolen => _state != null ? _state.FuelStolen : 0f;

        private EnemyBrain _brain;
        private LightDrinkerVisual _state;
        private LighthouseFloat _lighthouse;
        private bool _hasLamp;
        private Vector3 _lampLocalPosition; // lámpara en el espacio local del faro
        private Quaternion _lampLocalRotation = Quaternion.identity;
        private Phase _phase;
        private int _slot = -1;
        private float _latchT;
        private Vector3 _latchFrom;
        private Quaternion _latchFromRotation = Quaternion.identity;
        private Vector3 _push; // mundo, horizontal y vertical
        private float _recoverTime;
        private float _nextSipTime;
        private float _nextBiteTime;
        private float _impactTime = -1f;
        private EnemyTarget _biteTarget;
        private bool _despawning;

        private EnemyData Data => _brain.Data;

        private void Awake()
        {
            _state = GetComponent<LightDrinkerVisual>();
        }

        public override void OnBrainSpawned(EnemyBrain brain)
        {
            _brain = brain;
            _lighthouse = null;
            _hasLamp = false;
            _phase = Phase.Approach;
            _slot = -1;
            _latchT = 0f;
            _push = Vector3.zero;
            _recoverTime = 0f;
            _nextSipTime = 0f;
            _nextBiteTime = 0f;
            _impactTime = -1f;
            _biteTarget = default;
            _despawning = false;
            s_active.Remove(this);
            if (brain.HasStateAuthority)
            {
                s_active.Add(this);
            }
        }

        public override void OnBrainReset(EnemyBrain brain)
        {
            // Muere o desaparece: libera su sitio (muriendo pegado sigue dibujándose en él). Drinking no se toca:
            // LightDrinkerVisual no lo anima muerto y lo pone a false al salir del pool.
            _impactTime = -1f;
            s_active.Remove(this);
        }

        public override void OnStunned(EnemyBrain brain)
        {
            _impactTime = -1f;
        }

        // Botín: lootAmount + parte de lo robado en Aceite de Luz, al inventario de quien dio el golpe final.
        public override bool OnDied(EnemyBrain brain, DamageSource source)
        {
            var receiver = EnemyLoot.Receiver(source);
            var data = brain.Data;
            if (receiver == null || data.lootItem == null)
            {
                return true; // sin jugador atacante (haz, amanecer, depuración): no suelta nada
            }
            var amount = EnemyLoot.RollAmount(data, brain.NextRandom()) + ReturnedOil(data, Stolen);
            if (amount <= 0)
            {
                return true;
            }
            brain.HostSetLootDropped(amount);
            var given = brain.HostGiveItem(receiver, data.lootItem, amount);
            HostOilReturned += given;
            return true;
        }

        // Aceite de Luz que devuelve por lo robado (redondeo hacia abajo).
        public static int ReturnedOil(EnemyData data, float stolen)
        {
            var state = LighthouseState.Instance;
            var perUnit = state != null && state.FuelPerOilUnit > 0f ? state.FuelPerOilUnit : 5f;
            return Mathf.FloorToInt(stolen * data.stolenOilReturn / perUnit + 0.001f);
        }

        // Cuerpo (cápsula) o cabeza, la más cercana a 'from' (armas y linterna).
        public override bool TryGetHurtSphere(EnemyBrain brain, Vector3 from, out Vector3 center, out float radius)
        {
            var t = transform;
            var body = t.TransformPoint(BodyCenter);
            var head = t.TransformPoint(_phase == Phase.Drink || _phase == Phase.Latch ? Data.drinkMouthOffset : RestMouth);
            var bodyRadius = Data.hurtboxRadius;
            if (Vector3.Distance(head, from) - HeadRadius < Vector3.Distance(body, from) - bodyRadius)
            {
                center = head;
                radius = HeadRadius;
            }
            else
            {
                center = body;
                radius = bodyRadius;
            }
            return true;
        }

        // ---------- Simulación (host) ----------

        public override void Simulate(EnemyBrain brain, float dt)
        {
            _brain = brain;
            if (_despawning)
            {
                return;
            }
            int tick = brain.Runner.Tick;
            // El empuje de las armas llega por EnemyBrain.Knockback (mundo)
            var knockback = brain.TakeKnockback();
            if (!EnsureLighthouse())
            {
                // Sin faro ni lámpara (escena de prueba): flota donde está
                HoverInPlace(dt);
                return;
            }
            var pose = _lighthouse.EvaluatePoseAtTick(tick);
            var anchor = _lighthouse.AnchorAtTick(tick);
            var anchorRotation = Quaternion.Euler(0f, _lighthouse.AnchorYaw, 0f);

            if (brain.IsDead)
            {
                if (IsAttached) ApplyAttached(pose);
                else Sink(anchor, anchorRotation, dt);
                return;
            }

            if (knockback.sqrMagnitude > 1e-4f)
            {
                if (IsAttached) Detach(pose, knockback);
                else _push = Vector3.ClampMagnitude(_push + knockback, MaxPushSpeed);
            }

            if (brain.IsStunned)
            {
                if (IsAttached) Detach(pose, Outward(pose) * (Data.detachPushSpeed * 0.5f));
                if (_phase == Phase.Flee) TickFlee(anchor, anchorRotation, dt, true);
                else Sink(anchor, anchorRotation, dt);
                if (brain.IsStunOver)
                {
                    brain.SetActivity(_phase == Phase.Flee ? EnemyState.Return : EnemyState.Chase);
                    if (_phase != Phase.Flee)
                    {
                        _phase = Phase.Detached;
                        _recoverTime = brain.SimTime + Data.detachRecoverTime;
                    }
                }
                return;
            }

            // Golpeado: se suelta de la lámpara (o se frena en el aire un momento)
            var stalled = brain.IsStaggered;
            if (stalled && IsAttached)
            {
                Detach(pose, Outward(pose) * Data.detachPushSpeed);
            }

            switch (_phase)
            {
                case Phase.Approach:
                    TickApproach(pose, anchor, anchorRotation, dt, stalled);
                    break;
                case Phase.Latch:
                    TickLatch(pose, dt);
                    break;
                case Phase.Drink:
                    TickDrink(pose);
                    break;
                case Phase.Detached:
                    TickDetached(anchor, anchorRotation, dt, stalled);
                    break;
                case Phase.Flee:
                    TickFlee(anchor, anchorRotation, dt, stalled);
                    break;
            }
        }

        private void TickApproach(Pose pose, Vector3 anchor, Quaternion anchorRotation, float dt, bool stalled)
        {
            var data = Data;
            if (_brain.State != EnemyState.Chase)
            {
                _brain.SetActivity(EnemyState.Chase);
            }
            if (_slot < 0)
            {
                _slot = ClaimSlot();
            }
            var inverse = Quaternion.Inverse(anchorRotation);
            var local = inverse * (transform.position - anchor);
            DrinkPose(_slot >= 0 ? _slot : 0, out var drinkPosition, out var drinkRotation);

            var flat = new Vector3(local.x, 0f, local.z);
            var myBearing = flat.sqrMagnitude > 0.01f ? Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg : 0f;
            var lampBearing = Mathf.Atan2(drinkPosition.x, drinkPosition.z) * Mathf.Rad2Deg;
            var delta = Mathf.DeltaAngle(myBearing, lampBearing);

            Vector3 goal;
            var final = false;
            if (Mathf.Abs(delta) > data.approachSectorDegrees)
            {
                // Por el otro lado: rodea la torre (punto del círculo un poco por delante, hacia la lámpara)
                var bearing = (myBearing + Mathf.Clamp(delta, -45f, 45f)) * Mathf.Deg2Rad;
                goal = new Vector3(Mathf.Sin(bearing), 0f, Mathf.Cos(bearing)) * data.orbitRadius;
                goal.y = data.flyHeight;
            }
            else if (_slot < 0)
            {
                // Sitios ocupados: espera en el aire delante de la lámpara, cada uno en su hueco (por id)
                var id = _brain.Object.Id.Raw;
                var bearing = (lampBearing + ((int)(id % 5) - 2) * 9f) * Mathf.Deg2Rad;
                goal = new Vector3(Mathf.Sin(bearing), 0f, Mathf.Cos(bearing)) * data.orbitRadius;
                goal.y = data.flyHeight + (id / 5 % 3) * 0.7f;
            }
            else
            {
                // Recto a su sitio: a la altura de crucero y, en los últimos metros, baja en rampa
                final = true;
                goal = drinkPosition;
                var horizontal = new Vector2(drinkPosition.x - local.x, drinkPosition.z - local.z).magnitude;
                var t = Mathf.Clamp01((horizontal - data.latchDistance * 0.5f) / data.descendDistance);
                goal.y = Mathf.Lerp(drinkPosition.y, Mathf.Max(data.flyHeight, drinkPosition.y), t);
            }

            var to = goal - local;
            var distance = to.magnitude;
            var step = stalled ? 0f : data.flySpeed * dt;
            var moved = distance > 1e-4f ? to * (Mathf.Min(step, distance) / distance) : Vector3.zero;
            local += moved + inverse * Integrate(dt);
            local.y = Mathf.Max(local.y, MinHeight(local, anchor, anchorRotation));

            // Mira hacia donde vuela; cerca de su sitio, hacia la lámpara
            Quaternion facing;
            var nearDrink = final && (drinkPosition - local).magnitude < 2f;
            if (nearDrink)
            {
                facing = drinkRotation;
            }
            else
            {
                var dir = new Vector3(moved.x, 0f, moved.z);
                if (dir.sqrMagnitude < 1e-6f) dir = new Vector3(to.x, 0f, to.z);
                facing = dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir, Vector3.up) : inverse * transform.rotation;
            }
            var rotation = Quaternion.RotateTowards(transform.rotation, anchorRotation * facing, data.turnSpeed * dt);
            transform.SetPositionAndRotation(anchor + anchorRotation * local, rotation);

            if (final && !stalled && (drinkPosition - local).magnitude <= data.latchDistance)
            {
                BeginLatch(pose);
            }
        }

        private void BeginLatch(Pose pose)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            _latchFrom = inverse * (transform.position - pose.position);
            _latchFromRotation = inverse * transform.rotation;
            _latchT = 0f;
            _push = Vector3.zero;
            _phase = Phase.Latch;
            _brain.SetPlatform(_lighthouse);
            _brain.SetActivity(EnemyState.Attack);
            ApplyAttached(pose);
        }

        private void TickLatch(Pose pose, float dt)
        {
            _latchT = Mathf.Min(1f, _latchT + dt / Mathf.Max(0.01f, Data.latchDuration));
            ApplyAttached(pose);
            if (_latchT >= 1f)
            {
                _phase = Phase.Drink;
                _nextSipTime = _brain.SimTime + Data.sipInterval;
                _state.HostSetDrinking(true);
            }
        }

        private void TickDrink(Pose pose)
        {
            ApplyAttached(pose);
            var data = Data;
            var now = _brain.SimTime;
            var lighthouse = LighthouseState.Instance;
            if (lighthouse == null || !lighthouse.IsReady)
            {
                return;
            }

            // Trago: quita combustible del faro (lo que haya y le quepa)
            if (now >= _nextSipTime)
            {
                _nextSipTime = now + data.sipInterval;
                var room = data.fuelCapacity - _state.FuelStolen;
                var taken = room > 0f ? lighthouse.HostConsumeFuel(Mathf.Min(data.fuelPerSip, room)) : 0f;
                if (taken > 0f)
                {
                    _state.HostAddStolen(taken);
                    HostFuelStolen += taken;
                    HostSips++;
                }
                if (_state.FuelStolen >= data.fuelCapacity - 1e-3f || lighthouse.Fuel <= 0f)
                {
                    BeginFlee(pose);
                    return;
                }
            }

            TickBite(now);
        }

        // Mordisco a un guardafaros que se le pone delante mientras bebe.
        private void TickBite(float now)
        {
            var data = Data;
            if (_impactTime >= 0f)
            {
                if (now >= _impactTime)
                {
                    _impactTime = -1f;
                    var mouthPoint = transform.TransformPoint(data.drinkMouthOffset);
                    if (_biteTarget.IsAlive && !_biteTarget.IsSwimming
                        && FlatDistance(_biteTarget.Position, transform.position) <= data.attackRange + data.attackReach
                        && Mathf.Abs(_biteTarget.Position.y - transform.position.y) < 2f)
                    {
                        _biteTarget.Damageable.ApplyDamage(data.attackDamage, new DamageSource(DamageKind.Enemy, _brain.Object, mouthPoint));
                        HostBites++;
                    }
                    _biteTarget = default;
                }
                return;
            }
            if (now < _nextBiteTime || data.attackDamage <= 0f)
            {
                return;
            }
            var best = default(EnemyTarget);
            var bestDistance = data.attackRange;
            foreach (var target in EnemyTargeting.Get(_brain.Runner))
            {
                if (!target.IsAlive || target.IsSwimming || Mathf.Abs(target.Position.y - transform.position.y) > 2f)
                {
                    continue;
                }
                var distance = FlatDistance(target.Position, transform.position);
                if (distance < bestDistance)
                {
                    best = target;
                    bestDistance = distance;
                }
            }
            if (!best.IsValid)
            {
                return;
            }
            _biteTarget = best;
            _brain.CountAttack();
            _impactTime = now + data.attackImpactTime;
            _nextBiteTime = now + Mathf.Max(data.attackCooldown, data.attackDuration) + _brain.NextRandom() * data.attackCooldownJitter;
        }

        // Se suelta de la lámpara con un empuje (mundo). Conserva su sitio.
        private void Detach(Pose pose, Vector3 push)
        {
            _phase = Phase.Detached;
            _impactTime = -1f;
            _biteTarget = default;
            _brain.SetPlatform(null);
            _state.HostSetDrinking(false);
            _push = Vector3.ClampMagnitude(push, MaxPushSpeed);
            _recoverTime = _brain.SimTime + Data.detachRecoverTime;
            if (_brain.State == EnemyState.Attack)
            {
                _brain.SetActivity(EnemyState.Chase);
            }
        }

        private void TickDetached(Vector3 anchor, Quaternion anchorRotation, float dt, bool stalled)
        {
            var position = transform.position + Integrate(dt);
            var local = Quaternion.Inverse(anchorRotation) * (position - anchor);
            local.y = Mathf.Max(local.y, MinHeight(local, anchor, anchorRotation));
            transform.position = anchor + anchorRotation * local;
            if (!stalled && _brain.SimTime >= _recoverTime && _push.sqrMagnitude < 0.25f)
            {
                _phase = Phase.Approach;
            }
        }

        // Aturdido o muerto en el aire: baja despacio hasta la cubierta o el mar (y se le acaba el empuje).
        private void Sink(Vector3 anchor, Quaternion anchorRotation, float dt)
        {
            var position = transform.position + Integrate(dt);
            position.y -= Data.stunSinkSpeed * dt;
            var local = Quaternion.Inverse(anchorRotation) * (position - anchor);
            local.y = Mathf.Max(local.y, MinHeight(local, anchor, anchorRotation));
            transform.position = anchor + anchorRotation * local;
        }

        private void BeginFlee(Pose pose)
        {
            if (IsAttached)
            {
                Detach(pose, Outward(pose) * (Data.detachPushSpeed * 0.5f));
            }
            _phase = Phase.Flee;
            ReleaseSlot();
            _state.HostSetDrinking(false);
            _brain.SetActivity(EnemyState.Return);
            if (EnemyDebug.LogDrinkers)
            {
                Debug.Log($"[Bebedor][Host] {_brain.name} se va con {_state.FuelStolen:0.##} de combustible (tick {_brain.Runner.Tick.Raw}).");
            }
        }

        private void TickFlee(Vector3 anchor, Quaternion anchorRotation, float dt, bool stalled)
        {
            var data = Data;
            var inverse = Quaternion.Inverse(anchorRotation);
            var local = inverse * (transform.position - anchor);
            var outward = new Vector3(local.x, 0f, local.z);
            outward = outward.sqrMagnitude > 0.01f ? outward.normalized : Vector3.forward;
            if (!stalled && !_brain.IsStunned)
            {
                // Sube despacio hacia la altura de crucero mientras se aleja (un rato a tiro desde la cubierta)
                var climb = Mathf.Clamp(data.flyHeight - local.y, -1f, 1f) * 0.5f;
                var velocity = (outward + Vector3.up * climb).normalized * data.fleeSpeed;
                local += velocity * dt;
                var rotation = Quaternion.RotateTowards(transform.rotation,
                    anchorRotation * Quaternion.LookRotation(outward, Vector3.up), data.turnSpeed * dt);
                transform.rotation = rotation;
            }
            else
            {
                local.y -= data.stunSinkSpeed * dt;
            }
            local += inverse * Integrate(dt);
            local.y = Mathf.Max(local.y, MinHeight(local, anchor, anchorRotation));
            transform.position = anchor + anchorRotation * local;

            if (new Vector2(local.x, local.z).magnitude >= data.fleeDistance && !_brain.IsDead)
            {
                // Se escapa con lo robado: desaparece sin botín
                HostFled++;
                HostFuelEscaped += _state.FuelStolen;
                _despawning = true;
                if (EnemyDebug.LogDrinkers)
                {
                    Debug.Log($"[Bebedor][Host] {_brain.name} escapa con {_state.FuelStolen:0.##} de combustible.");
                }
                _brain.Runner.Despawn(_brain.Object);
            }
        }

        private void HoverInPlace(float dt)
        {
            transform.position += Integrate(dt);
        }

        // Empuje que se va apagando (golpes). Devuelve el desplazamiento de este tick (mundo).
        private Vector3 Integrate(float dt)
        {
            if (_push.sqrMagnitude < 1e-6f)
            {
                _push = Vector3.zero;
                return Vector3.zero;
            }
            var step = _push * dt;
            _push *= Mathf.Exp(-PushDamping * dt);
            return step;
        }

        // Altura mínima del pivote (local del ancla): la cubierta si está sobre ella, el mar si no.
        private float MinHeight(Vector3 local, Vector3 anchor, Quaternion anchorRotation)
        {
            var radius = new Vector2(local.x, local.z).magnitude;
            if (radius < DeckRadius)
            {
                return DeckHeight + DeckClearance;
            }
            var world = anchor + anchorRotation * local;
            var runner = _brain.Runner;
            var sea = SeaWaves.Height(world.x, world.z, runner.Tick.Raw * (double)runner.DeltaTime);
            return sea - anchor.y + WaterClearance;
        }

        // Pose en la lámpara (o a mitad del enganche) con la pose del faro de este tick.
        private void ApplyAttached(Pose pose)
        {
            DrinkPose(_slot >= 0 ? _slot : 0, out var drinkPosition, out var drinkRotation);
            Vector3 local;
            Quaternion localRotation;
            if (_phase == Phase.Latch && _latchT < 1f)
            {
                var t = Mathf.SmoothStep(0f, 1f, _latchT);
                local = Vector3.Lerp(_latchFrom, drinkPosition, t);
                localRotation = Quaternion.Slerp(_latchFromRotation, drinkRotation, t);
            }
            else
            {
                local = drinkPosition;
                localRotation = drinkRotation;
            }
            transform.SetPositionAndRotation(pose.position + pose.rotation * local, pose.rotation * localRotation);
            _brain.SetPlatformLocalPose(local, localRotation);
        }

        // Sitio de beber 'slot' en el espacio local del faro: la boca (drinkMouthOffset del clip Drink) junto a
        // drinkMouthTarget de la lámpara, mirándola; los sitios 1 y 2 giran alrededor de la boca a cada lado.
        private void DrinkPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            var data = Data;
            var lampForward = _lampLocalRotation * Vector3.forward;
            lampForward.y = 0f;
            lampForward = lampForward.sqrMagnitude > 1e-4f ? lampForward.normalized : Vector3.forward;
            var mouthTarget = _lampLocalPosition + _lampLocalRotation * data.drinkMouthTarget;
            var yaw = slot == 1 ? -data.drinkSlotDegrees : slot == 2 ? data.drinkSlotDegrees : 0f;
            rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.LookRotation(-lampForward, Vector3.up);
            position = mouthTarget - rotation * data.drinkMouthOffset;
        }

        // Hacia fuera de la lámpara (mundo): para soltarse.
        private Vector3 Outward(Pose pose)
        {
            var forward = pose.rotation * (_lampLocalRotation * Vector3.forward);
            forward.y = 0f;
            return (forward.sqrMagnitude > 1e-4f ? forward.normalized : -transform.forward) + Vector3.up * 0.3f;
        }

        private int ClaimSlot()
        {
            var slots = Mathf.Clamp(Data.drinkSlots, 1, 3);
            for (var slot = 0; slot < slots; slot++)
            {
                var taken = false;
                foreach (var other in s_active)
                {
                    if (other != this && other != null && other._slot == slot && !other._brain.IsDead)
                    {
                        taken = true;
                        break;
                    }
                }
                if (!taken) return slot;
            }
            return -1;
        }

        private void ReleaseSlot()
        {
            _slot = -1;
        }

        private bool EnsureLighthouse()
        {
            if (_lighthouse != null && _lighthouse.Object != null && _lighthouse.Object.IsValid && _hasLamp)
            {
                return true;
            }
            _lighthouse = null;
            _hasLamp = false;
            var state = LighthouseState.Instance;
            if (state != null)
            {
                _lighthouse = state.GetComponent<LighthouseFloat>();
            }
            if (_lighthouse == null || _lighthouse.Object == null || !_lighthouse.Object.IsValid)
            {
                return false;
            }
            var lamp = OilLamp.Main;
            if (lamp == null)
            {
                return false;
            }
            // La lámpara es hija del faro: su pose local es fija (se toma una vez)
            var root = _lighthouse.transform;
            _lampLocalPosition = root.InverseTransformPoint(lamp.transform.position);
            _lampLocalRotation = Quaternion.Inverse(root.rotation) * lamp.transform.rotation;
            _hasLamp = true;
            return true;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public string Describe()
        {
            return $"fase={_phase} sitio={_slot} robado={Stolen:0.##}/{(_brain != null ? Data.fuelCapacity : 0f):0} " +
                   $"bebe={(_state != null && _state.Drinking)} enganche={_latchT:F2} empuje={_push.magnitude:F2}";
        }
    }
}
