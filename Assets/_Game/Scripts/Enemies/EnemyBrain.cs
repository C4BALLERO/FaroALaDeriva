using FaroALaDeriva.Combat;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // IA base reutilizable de los ecos. Toda la lógica corre solo en el host (StateAuthority) dentro de
    // FixedUpdateNetwork: Idle/Patrol (busca) -> Chase -> Attack -> Stunned -> Dead (Despawn).
    // Los clientes solo reciben el transform (NetworkTransform) y este estado [Networked] para animar
    // (EnemyVisual). Cada tipo de eco es un EnemyData + como mucho un EnemyBehaviour propio.
    [DisallowMultipleComponent]
    public class EnemyBrain : NetworkBehaviour, IDamageable
    {
        [SerializeField] private EnemyData data;

        [Networked] public EnemyState State { get; private set; }
        [Networked] public float Health { get; private set; }
        // Objetivo actual (guardafaros); vacío si no tiene.
        [Networked] public NetworkId TargetId { get; private set; }
        // Contadores para eventos visuales (Hit, Attack) en todas las instancias.
        [Networked] public int HitCount { get; private set; }
        [Networked] public int AttackCount { get; private set; }
        // Isla y punto de aparición (patrulla y vuelta).
        [Networked] public int HomeIsland { get; private set; }
        [Networked] public Vector3 HomePosition { get; private set; }
        // Unidades de botín soltadas al morir (0 = nada). Para VFX/audio en todas las instancias (EnemyLoot).
        [Networked] public byte LootDropped { get; private set; }
        // Plataforma móvil a la que va pegado (el faro para el Trepador); vacío = suelo fijo o agua.
        // Los clientes la usan para dibujarlo pegado a ella (EnemyVisual).
        [Networked] public NetworkBehaviourId PlatformId { get; private set; }
        // Pose en el espacio local de la plataforma (válida mientras va pegado y justo antes de agarrarse). Los clientes
        // la interpolan y la colocan sobre la plataforma tal como se dibuja: pegado sin tirones (EnemyVisual).
        [Networked] public Vector3 PlatformLocalPosition { get; private set; }
        [Networked] public Quaternion PlatformLocalRotation { get; private set; }
        // Vida máxima de esta aparición (EnemyData.maxHealth × EnemyBehaviour.MaxHealthScale: jefes según jugadores).
        [Networked] public float HealthMax { get; private set; }

        // Fin del estado actual (espera en Idle, ataque, aturdido, muerte).
        [Networked] private TickTimer StateTimer { get; set; }
        [Networked] private TickTimer ImpactTimer { get; set; }
        [Networked] private TickTimer CooldownTimer { get; set; }
        [Networked] private TickTimer StaggerTimer { get; set; }

        public EnemyData Data => data;
        public bool IsDead => State == EnemyState.Dead;
        public bool IsStunned => State == EnemyState.Stunned;
        public float MaxHealth => HealthMax > 0f ? HealthMax : data != null ? data.maxHealth : 1f;
        public float NormalizedHealth => Health / MaxHealth;
        public EnemyBehaviour Behaviour => _behaviour;
        // El comportamiento propio mueve al eco (sin NavMesh): ver EnemyBehaviour.OwnsMovement.
        public bool BehaviourOwnsMovement => _behaviour != null && _behaviour.OwnsMovement;
        // Tiempo de simulación en s (tick * DeltaTime), igual que usan los temporizadores del cerebro.
        public float SimTime => Now;
        // Host: frenazo breve tras recibir un golpe (hitStaggerDuration).
        public bool IsStaggered => !StaggerTimer.ExpiredOrNotRunning(Runner);
        // Host: aturdido y ya cumplido su tiempo (para comportamientos con OwnsMovement).
        public bool IsStunOver => State == EnemyState.Stunned && StateTimer.ExpiredOrNotRunning(Runner);
        // Velocidad horizontal simulada (solo host).
        public Vector3 Velocity => _navigator.Velocity;

        public bool CanReceiveDamage => Object != null && Object.IsValid && !IsDead;

        // Solo host
        private readonly EnemyNavigator _navigator = new EnemyNavigator();
        private EnemyBehaviour _behaviour;
        private EnemyTarget _target;
        private float _nextSenseTime;
        private float _lastSeenTime;
        private float _unreachableTime;
        // Patrulla / vuelta: si en 1 s no se acerca a su destino (empujado por otro, atascado), se para
        private float _progressCheckTime;
        private float _progressRemaining;
        private uint _rng;

        private float Now => Runner.Tick.Raw * Runner.DeltaTime;

        private void Awake()
        {
            _behaviour = GetComponent<EnemyBehaviour>();
        }

        // Host: datos de aparición (llamar desde el onBeforeSpawned de Runner.Spawn).
        public void InitSpawn(int island, Vector3 home)
        {
            HomeIsland = island;
            HomePosition = home;
        }

        public override void Spawned()
        {
            EnemyRegistry.Add(this);
            if (data == null)
            {
                Debug.LogError($"[Enemy] {name} sin EnemyData.", this);
                return;
            }
            // El objeto puede venir del pool: se reinicia todo lo local
            _navigator.Reset();
            _target = default;
            _unreachableTime = 0f;
            _rng = Hash((uint)Object.Id.Raw) | 1u;
            name = $"{data.name.Replace("_Data", string.Empty)}_{Object.Id.Raw}";
            if (HasStateAuthority)
            {
                var scale = _behaviour != null ? Mathf.Max(0.01f, _behaviour.MaxHealthScale(this)) : 1f;
                HealthMax = data.maxHealth * scale;
                Health = HealthMax;
                LootDropped = 0;
                PlatformId = default;
                PlatformLocalPosition = default;
                PlatformLocalRotation = Quaternion.identity;
                // Desfase inicial para que el grupo no piense en el mismo tick
                _nextSenseTime = Now + Random01() * data.senseInterval;
                EnterIdle();
            }
            if (_behaviour != null)
            {
                _behaviour.OnBrainSpawned(this);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            EnemyRegistry.Remove(this);
            if (_behaviour != null)
            {
                _behaviour.OnBrainReset(this);
            }
            _target = default;
        }

        // ---------- API pública (host) ----------

        public bool ApplyDamage(float amount, DamageSource source)
        {
            if (!HasStateAuthority || !(amount > 0f) || !CanReceiveDamage)
            {
                return false;
            }
            if (_behaviour != null)
            {
                amount = _behaviour.ModifyDamage(this, amount, source);
                if (!(amount > 0f)) return false;
            }
            Health = Mathf.Max(0f, Health - amount);
            // Los golpes pequeños (pulsos del haz en un jefe) no animan Hit ni destello (EnemyData.hitReactMinDamage)
            if (amount >= data.hitReactMinDamage || Health <= 0f)
            {
                HitCount++;
            }
            if (EnemyDebug.LogStates)
            {
                Debug.Log($"[Enemy] {name} recibe {amount:F1} de {source}: vida {Health:F1}/{MaxHealth:F0}.");
            }
            if (Health <= 0f)
            {
                Die(source);
                return true;
            }
            if (data.hitStaggerDuration > 0f && State != EnemyState.Stunned)
            {
                StaggerTimer = TickTimer.CreateFromSeconds(Runner, data.hitStaggerDuration);
            }
            // Quien le pega pasa a ser su objetivo si no tenía uno (no si el comportamiento lleva el movimiento)
            if (!_target.IsValid && !BehaviourOwnsMovement)
            {
                var attacker = EnemyTargeting.FromAttacker(Runner, source.Attacker);
                if (attacker.IsValid && IsReachable(attacker))
                {
                    SetTarget(attacker);
                    if (State != EnemyState.Stunned) SetState(EnemyState.Chase);
                }
            }
            return true;
        }

        // Aturde (haz, linterna). seconds <= 0 usa EnemyData.stunDuration. No acorta un aturdido más largo.
        public bool Stun(float seconds = -1f)
        {
            if (!HasStateAuthority || IsDead)
            {
                return false;
            }
            if (seconds <= 0f) seconds = data.stunDuration;
            // Resistencia al aturdido (EnemyData.stunDurationScale; 0 = inmune, p. ej. los jefes)
            seconds *= data.stunDurationScale;
            if (seconds <= 0.01f)
            {
                return false;
            }
            if (State == EnemyState.Stunned)
            {
                var remaining = StateTimer.RemainingTime(Runner) ?? 0f;
                if (remaining >= seconds) return true;
            }
            ImpactTimer = default; // un ataque en curso se cancela
            _navigator.Stop();
            SetState(EnemyState.Stunned);
            StateTimer = TickTimer.CreateFromSeconds(Runner, seconds);
            if (_behaviour != null)
            {
                _behaviour.OnStunned(this);
            }
            return true;
        }

        // Empuje horizontal (golpe de un arma, F3-07). Se aplica en el siguiente Brake/Move: el frenazo del golpe
        // (hitStaggerDuration) lo deja deslizar y lo frena; nunca sale de la NavMesh.
        public void Knockback(Vector3 velocity)
        {
            if (!HasStateAuthority || IsDead)
            {
                return;
            }
            // Resistencia al empuje (EnemyData.knockbackScale; 1 = normal)
            _navigator.AddVelocity(velocity * (data != null ? data.knockbackScale : 1f));
        }

        // ---------- API para comportamientos con OwnsMovement (host) ----------

        // Cambia el estado de actividad (Idle, Patrol, Chase, Attack, Return). Aturdido y muerto solo los pone el cerebro.
        public void SetActivity(EnemyState state)
        {
            if (!HasStateAuthority || IsDead || state == EnemyState.Dead || state == EnemyState.Stunned)
            {
                return;
            }
            SetState(state);
        }

        // Inicio de un ataque propio: dispara la animación Attack en todas las instancias.
        public void CountAttack()
        {
            if (HasStateAuthority && !IsDead)
            {
                AttackCount++;
            }
        }

        // Pega el eco a una plataforma móvil (null = la suelta).
        public void SetPlatform(NetworkBehaviour platform)
        {
            if (HasStateAuthority)
            {
                PlatformId = platform != null ? platform.Id : default;
            }
        }

        // Pose en el espacio local de la plataforma (ver PlatformLocalPosition). Solo cambia mientras trepa.
        public void SetPlatformLocalPose(Vector3 localPosition, Quaternion localRotation)
        {
            if (HasStateAuthority)
            {
                PlatformLocalPosition = localPosition;
                PlatformLocalRotation = localRotation;
            }
        }

        // Empuje acumulado por Knockback (mundo, horizontal) y lo pone a cero. Para comportamientos con OwnsMovement,
        // que no usan el navegador de la NavMesh: aplican ellos el empuje en su propio espacio.
        public Vector3 TakeKnockback()
        {
            if (!HasStateAuthority)
            {
                return Vector3.zero;
            }
            var velocity = _navigator.Velocity;
            _navigator.Reset();
            return velocity;
        }

        // Aleatorio 0..1 propio del host de este eco.
        public float NextRandom() => Random01();

        // Evento propio a todas las instancias (incluido el host): EnemyBehaviour.OnBrainEvent. No llega a quien entre después.
        public void RaiseEvent(byte code, byte arg)
        {
            if (HasStateAuthority)
            {
                RPC_BehaviourEvent(code, arg);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_BehaviourEvent(byte code, byte arg)
        {
            if (_behaviour != null)
            {
                _behaviour.OnBrainEvent(this, code, arg);
            }
        }

        // Muerte inmediata (pruebas, caídas).
        public void Kill(DamageSource source)
        {
            if (HasStateAuthority && !IsDead)
            {
                ApplyDamage(Health, source);
            }
        }

        // ---------- Simulación (host) ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || data == null)
            {
                return;
            }
            var dt = Runner.DeltaTime;

            if (State == EnemyState.Dead)
            {
                // Muriendo pegado al faro: el comportamiento lo sigue moviendo con él
                if (BehaviourOwnsMovement)
                {
                    _behaviour.Simulate(this, dt);
                }
                if (StateTimer.ExpiredOrNotRunning(Runner))
                {
                    Runner.Despawn(Object);
                }
                return;
            }
            if (BehaviourOwnsMovement)
            {
                _behaviour.Simulate(this, dt);
                return;
            }
            if (State == EnemyState.Stunned)
            {
                Brake(dt);
                if (StateTimer.ExpiredOrNotRunning(Runner))
                {
                    if (_target.IsValid && IsTargetUsable(_target)) SetState(EnemyState.Chase);
                    else EnterReturn();
                }
                return;
            }

            UpdateTarget(dt);

            // Frenazo breve al recibir un golpe (un ataque en curso sigue su temporizador)
            if (!StaggerTimer.ExpiredOrNotRunning(Runner) && State != EnemyState.Attack)
            {
                Brake(dt);
                return;
            }

            switch (State)
            {
                case EnemyState.Idle:
                    Brake(dt);
                    if (StateTimer.ExpiredOrNotRunning(Runner)) EnterPatrol();
                    break;
                case EnemyState.Patrol:
                case EnemyState.Return:
                    TickWander(dt);
                    break;
                case EnemyState.Chase:
                    TickChase(dt);
                    break;
                case EnemyState.Attack:
                    TickAttack(dt);
                    break;
            }
        }

        // Busca objetivo (Idle/Patrol/Return) o comprueba que el actual sigue valiendo (Chase/Attack).
        private void UpdateTarget(float dt)
        {
            var now = Now;
            var sense = now >= _nextSenseTime;
            if (sense)
            {
                _nextSenseTime = now + data.senseInterval;
            }

            if (_target.IsValid)
            {
                // Puede haber desaparecido (se fue de la partida) o muerto
                if (!_target.Object.IsValid || !_target.IsAlive)
                {
                    LoseTarget();
                    return;
                }
                var distance = FlatDistance(transform.position, _target.Position);
                if (distance > data.loseTargetRadius)
                {
                    LoseTarget();
                    return;
                }
                // Nadando o fuera de su isla: se rinde tras un momento (los ecos no entran al agua)
                if (!IsReachable(_target))
                {
                    _unreachableTime += dt;
                    if (_unreachableTime >= data.unreachableGiveUp)
                    {
                        LoseTarget();
                    }
                    return;
                }
                _unreachableTime = 0f;
                if (sense)
                {
                    if (!data.requireLineOfSight || HasLineOfSight(_target)) _lastSeenTime = now;
                    else if (now - _lastSeenTime > data.lostSightMemory) LoseTarget();
                }
                return;
            }

            if (!sense || (State != EnemyState.Idle && State != EnemyState.Patrol && State != EnemyState.Return))
            {
                return;
            }
            var best = default(EnemyTarget);
            var bestDistance = data.detectionRadius;
            foreach (var candidate in EnemyTargeting.Get(Runner))
            {
                if (!candidate.IsAlive)
                {
                    continue;
                }
                var distance = FlatDistance(transform.position, candidate.Position);
                if (distance > bestDistance || !IsReachable(candidate))
                {
                    continue;
                }
                if (data.requireLineOfSight && !HasLineOfSight(candidate))
                {
                    continue;
                }
                best = candidate;
                bestDistance = distance;
            }
            if (best.IsValid)
            {
                SetTarget(best);
                SetState(EnemyState.Chase);
            }
        }

        private void TickWander(float dt)
        {
            var speed = State == EnemyState.Return ? data.chaseSpeed * 0.6f : data.patrolSpeed;
            if (!_navigator.HasDestination)
            {
                EnterIdle();
                Brake(dt);
                return;
            }
            Move(speed, 0.15f, dt, null);
            var remaining = _navigator.RemainingDistance(transform.position);
            if (remaining <= 0.35f)
            {
                EnterIdle();
                return;
            }
            var now = Now;
            if (now >= _progressCheckTime)
            {
                if (_progressRemaining - remaining < 0.2f)
                {
                    EnterIdle();
                    return;
                }
                _progressRemaining = remaining;
                _progressCheckTime = now + 1f;
            }
        }

        private void TickChase(float dt)
        {
            if (!_target.IsValid)
            {
                EnterReturn();
                return;
            }
            var targetPosition = _target.Position;
            var distance = FlatDistance(transform.position, targetPosition);

            if (distance <= data.attackRange && CooldownTimer.ExpiredOrNotRunning(Runner)
                && (_behaviour == null || _behaviour.CanStartAttack(this, _target)))
            {
                StartAttack();
                return;
            }

            var destination = _behaviour != null ? _behaviour.GetChaseDestination(this, _target) : targetPosition;
            if (!_navigator.SetDestination(transform.position, destination, Now, data.repathInterval))
            {
                // Destino fuera de la NavMesh: al menos hacia el jugador
                _navigator.SetDestination(transform.position, targetPosition, Now, data.repathInterval, true);
            }
            // Cerca del objetivo mira hacia él (rodeándolo), lejos mira hacia donde corre
            Vector3? face = distance < data.attackRange * 2f ? targetPosition : (Vector3?)null;
            Move(data.chaseSpeed, 0.05f, dt, face);
        }

        private void StartAttack()
        {
            _navigator.Stop();
            SetState(EnemyState.Attack);
            AttackCount++;
            StateTimer = TickTimer.CreateFromSeconds(Runner, data.attackDuration);
            ImpactTimer = TickTimer.CreateFromSeconds(Runner, data.attackImpactTime);
            var cooldown = Mathf.Max(data.attackCooldown, data.attackDuration) + Random01() * data.attackCooldownJitter;
            CooldownTimer = TickTimer.CreateFromSeconds(Runner, cooldown);
            if (_behaviour != null)
            {
                _behaviour.OnAttackStarted(this, _target);
            }
        }

        private void TickAttack(float dt)
        {
            Brake(dt);
            if (_target.IsValid)
            {
                FaceTowards(_target.Position, dt);
            }
            if (ImpactTimer.Expired(Runner))
            {
                ImpactTimer = default;
                TryHitTarget();
            }
            if (StateTimer.ExpiredOrNotRunning(Runner))
            {
                if (_target.IsValid) SetState(EnemyState.Chase);
                else EnterReturn();
            }
        }

        // Impacto del salto: daña si el objetivo sigue a su alcance.
        private void TryHitTarget()
        {
            if (!_target.IsAlive || _target.IsSwimming)
            {
                return;
            }
            var targetPosition = _target.Position;
            if (FlatDistance(transform.position, targetPosition) > data.attackRange + data.attackReach)
            {
                return;
            }
            var toEnemy = transform.position - targetPosition;
            toEnemy.y = 0f;
            var hitPoint = targetPosition + Vector3.up * 0.6f + (toEnemy.sqrMagnitude > 0.0001f ? toEnemy.normalized * 0.35f : Vector3.zero);
            _target.Damageable.ApplyDamage(data.attackDamage, new DamageSource(DamageKind.Enemy, Object, hitPoint));
        }

        // ---------- Estados ----------

        private void EnterIdle()
        {
            _navigator.Stop();
            SetState(EnemyState.Idle);
            var wait = Mathf.Lerp(data.patrolWait.x, data.patrolWait.y, Random01());
            StateTimer = TickTimer.CreateFromSeconds(Runner, wait);
        }

        private void EnterPatrol()
        {
            // Punto al azar cerca de su aparición, dentro de su isla
            for (var attempt = 0; attempt < 4; attempt++)
            {
                var angle = Random01() * Mathf.PI * 2f;
                var radius = Mathf.Sqrt(Random01()) * data.patrolRadius;
                var point = HomePosition + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (IslandNavMesh.Sample(point, 1f, out var onMesh) && IslandNavMesh.FindIsland(onMesh) == HomeIsland
                    && _navigator.SetDestination(transform.position, onMesh, Now, 0f, true))
                {
                    StartProgressCheck();
                    SetState(EnemyState.Patrol);
                    return;
                }
            }
            EnterIdle();
        }

        private void EnterReturn()
        {
            SetTarget(default);
            // Cada uno vuelve a un punto propio junto al de aparición: si no, el grupo se empuja sin llegar
            var angle = (Hash((uint)Object.Id.Raw) & 0xFFFF) / 65536f * Mathf.PI * 2f;
            var home = HomePosition + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * data.separationRadius;
            if (_navigator.SetDestination(transform.position, home, Now, 0f, true))
            {
                StartProgressCheck();
                SetState(EnemyState.Return);
            }
            else
            {
                EnterIdle();
            }
        }

        private void LoseTarget()
        {
            if (State == EnemyState.Attack)
            {
                ImpactTimer = default;
            }
            EnterReturn();
        }

        private void Die(DamageSource source)
        {
            ImpactTimer = default;
            _navigator.Reset();
            SetTarget(default);
            SetState(EnemyState.Dead);
            StateTimer = TickTimer.CreateFromSeconds(Runner, data.deathDuration);
            if (_behaviour != null)
            {
                _behaviour.OnBrainReset(this);
                if (_behaviour.OnDied(this, source)) return; // botín propio (jefes)
            }
            GiveLoot(source);
        }

        // Zona de daño más cercana a 'from' (armas, linterna). Por defecto, la esfera del cuerpo.
        public void GetHurtSphere(Vector3 from, out Vector3 center, out float radius)
        {
            if (_behaviour != null && _behaviour.TryGetHurtSphere(this, from, out center, out radius))
            {
                return;
            }
            center = transform.position + Vector3.up * (data != null ? data.bodyCenterHeight : 0.3f);
            radius = data != null ? data.hurtboxRadius : 0.35f;
        }

        // Botín al inventario de quien dio el golpe final. Una sola vez: Die solo ocurre al pasar a Dead y
        // ApplyDamage rechaza a un eco muerto (dos golpes en el mismo tick: el segundo ya no cuenta).
        private void GiveLoot(DamageSource source)
        {
            var receiver = EnemyLoot.Receiver(source);
            if (receiver == null)
            {
                return;
            }
            var amount = EnemyLoot.RollAmount(data, Random01());
            if (amount <= 0)
            {
                return;
            }
            LootDropped = (byte)Mathf.Min(amount, byte.MaxValue);
            HostGiveItem(receiver, data.lootItem, amount);
        }

        // Host: mete 'amount' de 'item' en el inventario (lo que no cabe se pierde) y avisa a su dueño. Devuelve lo dado.
        // También para el botín propio de los jefes (EnemyBehaviour.OnDied).
        public int HostGiveItem(FaroALaDeriva.Inventory.PlayerInventory receiver, FaroALaDeriva.Items.ItemData item, int amount)
        {
            if (!HasStateAuthority || receiver == null || !receiver.IsReady || item == null || amount <= 0)
            {
                return 0;
            }
            var itemId = item.Id;
            var give = Mathf.Clamp(receiver.SpaceFor(itemId), 0, amount);
            if (give > 0)
            {
                receiver.TryAdd(itemId, give, out _);
            }
            var lost = amount - give;
            if (EnemyDebug.LogLoot)
            {
                Debug.Log($"[Enemy][Botín] {name} -> {receiver.Object.InputAuthority}: +{give} {item.DisplayName}" +
                          $"{(lost > 0 ? $" (perdidos {lost}: inventario lleno)" : string.Empty)} (tick {Runner.Tick.Raw}).");
            }
            RPC_LootReceived(receiver.Object.InputAuthority, itemId, (byte)Mathf.Min(give, byte.MaxValue),
                (byte)Mathf.Min(lost, byte.MaxValue));
            return give;
        }

        // Host: unidades de botín soltadas (para VFX/audio de EnemyVisual). Jefes con botín propio.
        public void HostSetLootDropped(int amount)
        {
            if (HasStateAuthority) LootDropped = (byte)Mathf.Clamp(amount, 0, byte.MaxValue);
        }

        // Aviso solo al jugador que recibe el botín (en el host, si es él, se ejecuta en local).
        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_LootReceived([RpcTarget] PlayerRef player, ushort itemId, byte given, byte lost)
        {
            EnemyLoot.RaiseLocalLoot(new EnemyLootNotice(itemId, given, lost));
        }

        private void SetState(EnemyState state)
        {
            if (State == state)
            {
                return;
            }
            if (EnemyDebug.LogStates)
            {
                Debug.Log($"[Enemy] {name} {State} -> {state} (tick {Runner.Tick.Raw}).");
            }
            State = state;
        }

        private void SetTarget(EnemyTarget target)
        {
            if (_target.Id == target.Id && _target.IsValid == target.IsValid)
            {
                return;
            }
            _target = target;
            TargetId = target.Id;
            _lastSeenTime = Now;
            _unreachableTime = 0f;
            if (_behaviour != null)
            {
                _behaviour.OnTargetChanged(this, target);
            }
        }

        // ---------- Movimiento ----------

        private void Move(float speed, float stopDistance, float dt, Vector3? faceTarget)
        {
            var position = transform.position;
            var next = _navigator.Step(position, speed, stopDistance, SeparationPush(position), data.acceleration, dt);
            transform.position = next;
            if (faceTarget.HasValue)
            {
                FaceTowards(faceTarget.Value, dt);
            }
            else if (_navigator.Velocity.sqrMagnitude > 0.04f)
            {
                FaceTowards(next + _navigator.Velocity, dt);
            }
        }

        private void Brake(float dt)
        {
            if (_navigator.Velocity.sqrMagnitude < 0.0001f)
            {
                return;
            }
            transform.position = _navigator.Step(transform.position, 0f, 0f, Vector3.zero, data.acceleration, dt);
        }

        private void FaceTowards(Vector3 point, float dt)
        {
            var direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }
            var goal = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, data.turnSpeed * dt);
        }

        // Empuje entre enemigos de la misma isla para que no se amontonen.
        private Vector3 SeparationPush(Vector3 position)
        {
            if (data.separationRadius <= 0f || data.separationStrength <= 0f)
            {
                return Vector3.zero;
            }
            var push = Vector3.zero;
            var radius = data.separationRadius;
            foreach (var other in EnemyRegistry.All)
            {
                if (other == this || other == null || other.IsDead || other.HomeIsland != HomeIsland)
                {
                    continue;
                }
                var away = position - other.transform.position;
                away.y = 0f;
                var distance = away.magnitude;
                if (distance >= radius)
                {
                    continue;
                }
                // Si están exactamente encima, se separan por el id
                var direction = distance > 0.001f ? away / distance
                    : Quaternion.Euler(0f, (Object.Id.Raw * 137) % 360, 0f) * Vector3.forward;
                push += direction * ((1f - distance / radius) * data.separationStrength);
            }
            return push;
        }

        // ---------- Percepción ----------

        // El objetivo está en tierra, en la isla de este enemigo y sobre su NavMesh.
        private bool IsReachable(EnemyTarget target)
        {
            if (target.IsSwimming)
            {
                return false;
            }
            var position = target.Position;
            return IslandNavMesh.FindIsland(position, 0.5f) == HomeIsland && IslandNavMesh.Sample(position, 1.2f, out _);
        }

        private bool IsTargetUsable(EnemyTarget target)
        {
            return target.IsAlive && IsReachable(target)
                   && FlatDistance(transform.position, target.Position) <= data.loseTargetRadius;
        }

        private static readonly RaycastHit[] LosHits = new RaycastHit[8];
        // Todo menos Ignore Raycast (2) y Water (4)
        private const int LosMask = ~((1 << 2) | (1 << 4));

        // Línea de visión simple: nada sólido (salvo personajes) entre sus ojos y el pecho del objetivo.
        private bool HasLineOfSight(EnemyTarget target)
        {
            var eye = transform.position + Vector3.up * data.eyeHeight;
            var toTarget = target.AimPoint - eye;
            var distance = toTarget.magnitude;
            if (distance < 0.01f)
            {
                return true;
            }
            var count = Physics.RaycastNonAlloc(eye, toTarget / distance, LosHits, distance, LosMask, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var hit = LosHits[i].collider;
                if (hit is CharacterController || hit.transform.IsChildOf(transform))
                {
                    continue;
                }
                return false;
            }
            return true;
        }

        // ---------- Utilidades ----------

        private void StartProgressCheck()
        {
            _progressRemaining = float.MaxValue;
            _progressCheckTime = Now + 1f;
        }

        private static uint Hash(uint x)
        {
            x ^= x >> 16;
            x *= 0x7feb352d;
            x ^= x >> 15;
            x *= 0x846ca68b;
            x ^= x >> 16;
            return x;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // Aleatorio propio del host (xorshift), sin tocar UnityEngine.Random.
        private float Random01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / 16777216f;
        }
    }
}
