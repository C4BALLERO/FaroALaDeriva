using System;
using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Bengala lanzada (F4-10). Objeto de red sin NetworkTransform: su sitio sale del estado [Networked] con la misma
    // fórmula en todas las instancias, así que quien entra tarde la ve en su sitio y encendida.
    //   Vuelo: arco balístico desde Origin con Velocity a partir de ThrowTick (sin predicción: lo crea el host al recibir
    //          el clic). El host comprueba cada tick el tramo recorrido contra el mundo (Physics.Raycast) y el mar
    //          (SeaWaves): al tocar, Landed + LandTick + LandPoint. Si cae sobre una plataforma móvil (IMovingPlatform:
    //          el faro) guarda su PlatformId y la sigue (MovePoint); en el mar flota con las olas.
    //   Encendido: al caer, o al acabarse la mecha (FlareData.fuseSeconds) en el aire. IgniteTick > 0.
    //   Arde burnSeconds: cada burnPulseSeconds quema (DamageKind.Flare) a los ecos dentro del cilindro (radio, media
    //          altura); al encenderse daña igniteDamage y aturde una vez a cada eco la primera vez que está dentro.
    //          Mientras arde está en LightBeamQuery (×2 de las armas, núcleo de la Medusa, púas).
    //   Apagada: linger segundos humeando y el host hace Runner.Despawn.
    // Botín: el atacante del daño es el jugador que la lanzó (ThrowerId): si remata a un eco, el botín es suyo.
    // Visual (ThrownFlareVisual) lee PositionAtTime / IgniteTime en Render.
    public class ThrownFlare : NetworkBehaviour, ILightBeam
    {
        [SerializeField] private FlareData data;

        [Networked] public NetworkId ThrowerId { get; private set; }
        [Networked] public Vector3 Origin { get; private set; }
        [Networked] public Vector3 Velocity { get; private set; }
        [Networked] public int ThrowTick { get; private set; }
        [Networked] public NetworkBool Landed { get; private set; }
        [Networked] public int LandTick { get; private set; }
        // Punto de caída en el mundo en LandTick (sobre una plataforma: se mueve con ella).
        [Networked] public Vector3 LandPoint { get; private set; }
        [Networked] public NetworkBehaviourId PlatformId { get; private set; }
        [Networked] public NetworkBool OnSea { get; private set; }
        // Tick en que se encendió (0 = aún no).
        [Networked] public int IgniteTick { get; private set; }
        // Host: próximo pulso de quemadura y retirada.
        [Networked] private TickTimer PulseTimer { get; set; }
        [Networked] private TickTimer DespawnTimer { get; set; }

        private static readonly List<ThrownFlare> s_all = new List<ThrownFlare>();
        private static readonly List<EnemyBrain> s_buffer = new List<EnemyBrain>(48);
        private static readonly RaycastHit[] s_hits = new RaycastHit[8];
        // Todo menos Ignore Raycast (2) y Water (4), como la línea de visión de los ecos
        private const int WorldMask = ~((1 << 2) | (1 << 4));
        // Altura de la bengala sobre el punto de caída (que no se hunda en el suelo ni en el agua)
        private const float RestLift = 0.06f;
        // Choque contra una pared (normal casi horizontal): cae a plomo buscando suelo hasta DropProbe m
        private const float WallNormalY = 0.45f;
        private const float WallBackOff = 0.15f;
        private const float DropProbe = 30f;

        // Bengalas en esta instancia (host y clientes).
        public static IReadOnlyList<ThrownFlare> All => s_all;

        // Host: medidas desde el último ResetHostStats (RangedWeaponDebug).
        public static int HostThrown { get; private set; }
        public static int HostIgnited { get; private set; }
        public static int HostStuns { get; private set; }
        public static int HostHits { get; private set; }
        public static float HostDamage { get; private set; }
        public static int HostKills { get; private set; }

        public FlareData Data => data;
        public bool IsReady => Object != null && Object.IsValid;
        public bool IsIgnited => IsReady && IgniteTick > 0;
        public float DeltaTime => Runner != null ? Runner.DeltaTime : 1f / 60f;
        public double ThrowTime => ThrowTick * (double)DeltaTime;
        public double LandTime => LandTick * (double)DeltaTime;
        public double IgniteTime => IgniteTick * (double)DeltaTime;
        public double BurnEndTime => IgniteTime + (data != null ? data.burnSeconds : 0f);

        // Arde en el tick de simulación actual (no cuenta la que aún vuela sin encender ni la apagada).
        public bool IsBurning => IsIgnited && Runner.Tick < IgniteTick + BurnTicks;
        // Cuenta para el límite de la partida: vuela o arde.
        public bool IsActive => IsReady && (IgniteTick == 0 || Runner.Tick < IgniteTick + BurnTicks);

        private int BurnTicks => data != null ? Mathf.CeilToInt(data.burnSeconds / DeltaTime) : 0;

        // Ecos ya aturdidos por esta bengala (solo host; una vez por eco).
        private readonly HashSet<NetworkId> _stunned = new HashSet<NetworkId>();
        private int _centerTick = int.MinValue;
        private Vector3 _center;
        private bool _registered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
            ResetHostStats();
        }

        public static void ResetHostStats()
        {
            HostThrown = HostIgnited = HostStuns = HostHits = HostKills = 0;
            HostDamage = 0f;
        }

        // Bengalas que cuentan para el límite (CombatConfig.maxActiveFlares).
        public static int ActiveCount
        {
            get
            {
                var count = 0;
                foreach (var flare in s_all)
                {
                    if (flare != null && flare.IsActive) count++;
                }
                return count;
            }
        }

        // Host: crea una bengala con su arco. Devuelve null si no hay prefab o no es el host.
        public static ThrownFlare HostSpawn(NetworkRunner runner, FlareData flare, NetworkObject thrower, Vector3 origin, Vector3 velocity)
        {
            if (runner == null || !runner.IsServer || flare == null || flare.projectilePrefab == null)
            {
                return null;
            }
            var rotation = velocity.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(velocity) : Quaternion.identity;
            var spawned = runner.Spawn(flare.projectilePrefab, origin, rotation, PlayerRef.None,
                (r, obj) =>
                {
                    var thrown = obj.GetComponent<ThrownFlare>();
                    if (thrown != null) thrown.HostInit(thrower, origin, velocity, r.Tick);
                });
            if (spawned != null)
            {
                HostThrown++;
            }
            return spawned != null ? spawned.GetComponent<ThrownFlare>() : null;
        }

        private void HostInit(NetworkObject thrower, Vector3 origin, Vector3 velocity, int tick)
        {
            ThrowerId = thrower != null ? thrower.Id : default;
            Origin = origin;
            Velocity = velocity;
            ThrowTick = tick;
        }

        public override void Spawned()
        {
            if (data == null)
            {
                Debug.LogError($"[Bengala] {name} sin FlareData.", this);
            }
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
            _registered = data != null && data.countsAsLight;
            if (_registered)
            {
                LightBeamQuery.Register(this);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            s_all.Remove(this);
            if (_registered)
            {
                LightBeamQuery.Unregister(this);
                _registered = false;
            }
            _stunned.Clear();
        }

        // ---------- Posición (determinista con el estado de red) ----------

        // Punto del arco a 'seconds' del lanzamiento.
        public Vector3 FlightPoint(double seconds)
        {
            var t = (float)Math.Max(0.0, seconds);
            var g = data != null ? data.gravity : 9.81f;
            return Origin + Velocity * t + Vector3.down * (0.5f * g * t * t);
        }

        // Velocidad del arco a 'seconds' del lanzamiento (para orientar el modelo).
        public Vector3 FlightVelocity(double seconds)
        {
            var g = data != null ? data.gravity : 9.81f;
            return Velocity + Vector3.down * (g * (float)Math.Max(0.0, seconds));
        }

        // Dónde está en un instante de red (s). platformTime = instante en que se dibuja la plataforma (faro: tiempo de
        // render local en todas las instancias) y seaTime = el del mar dibujado; en la simulación, los tres iguales.
        public Vector3 PositionAtTime(double time, double platformTime, double seaTime)
        {
            if (!Landed || time < LandTime)
            {
                return FlightPoint(time - ThrowTime);
            }
            if (PlatformId.IsValid && Runner.TryFindBehaviour(PlatformId, out var behaviour) && behaviour is IMovingPlatform platform)
            {
                return platform.MovePointAtTime(LandPoint, LandTime, platformTime);
            }
            if (OnSea)
            {
                var p = LandPoint;
                p.y = SeaWaves.Height(p.x, p.z, seaTime) + RestLift;
                return p;
            }
            return LandPoint;
        }

        // Centro del área en el tick de simulación actual (cacheado por tick).
        public Vector3 CurrentCenter
        {
            get
            {
                int tick = Runner.Tick;
                if (tick != _centerTick)
                {
                    var time = tick * (double)DeltaTime;
                    _center = PositionAtTime(time, time, time);
                    _centerTick = tick;
                }
                return _center;
            }
        }

        // Punto (con un radio) dentro del cilindro encendido alrededor de 'center'.
        public bool InArea(Vector3 center, Vector3 point, float radius = 0f)
        {
            if (data == null)
            {
                return false;
            }
            if (Mathf.Abs(point.y - center.y) > data.halfHeight + radius)
            {
                return false;
            }
            var dx = point.x - center.x;
            var dz = point.z - center.z;
            var reach = data.radius + radius;
            return dx * dx + dz * dz <= reach * reach;
        }

        // ILightBeam (simulación): dentro del área mientras arde.
        public bool Contains(Vector3 point)
        {
            return IsReady && data != null && data.countsAsLight && IsBurning && InArea(CurrentCenter, point);
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || data == null)
            {
                return;
            }
            if (DespawnTimer.Expired(Runner))
            {
                Runner.Despawn(Object);
                return;
            }
            int tick = Runner.Tick;
            var dt = (double)DeltaTime;
            if (!Landed)
            {
                HostFly(tick, dt);
            }
            if (IgniteTick == 0 && tick - ThrowTick >= Mathf.CeilToInt(data.fuseSeconds / (float)dt))
            {
                Ignite(tick, "mecha");
            }
            if (IgniteTick == 0 || !DespawnTimer.ExpiredOrNotRunning(Runner))
            {
                return;
            }
            if (tick >= IgniteTick + BurnTicks)
            {
                DespawnTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(data.linger, dt > 0 ? (float)dt : 0.02f));
                if (LogEnabled)
                {
                    Debug.Log($"[Bengala][Host] {name} se apaga (tick {tick}).");
                }
                return;
            }
            if (PulseTimer.ExpiredOrNotRunning(Runner))
            {
                Burn(tick == IgniteTick);
                PulseTimer = TickTimer.CreateFromSeconds(Runner, data.burnPulseSeconds);
            }
        }

        // Tramo del arco de este tick contra el mundo y el mar.
        private void HostFly(int tick, double dt)
        {
            var elapsed = (tick - ThrowTick) * dt;
            var from = FlightPoint(elapsed - dt);
            var to = FlightPoint(elapsed);
            if (elapsed > 0 && TryHitWorld(from, to, out var hit))
            {
                // Contra una pared (borde del faro, roca): cae a plomo hasta el suelo o el mar de debajo
                if (hit.normal.y < WallNormalY)
                {
                    var start = hit.point + hit.normal * WallBackOff;
                    if (TryHitWorld(start, start + Vector3.down * DropProbe, out var floor) && floor.normal.y >= WallNormalY)
                    {
                        hit = floor;
                    }
                    else
                    {
                        Land(tick, new Vector3(start.x, SeaWaves.Height(start.x, start.z, tick * dt) + RestLift, start.z), null, true);
                        return;
                    }
                }
                var behaviour = hit.collider.GetComponentInParent<IMovingPlatform>() as NetworkBehaviour;
                Land(tick, hit.point + hit.normal * RestLift, behaviour, false);
                return;
            }
            var sea = SeaWaves.Height(to.x, to.z, tick * dt);
            if (to.y <= sea || elapsed >= data.maxFlightSeconds)
            {
                Land(tick, new Vector3(to.x, sea + RestLift, to.z), null, true);
            }
        }

        private bool TryHitWorld(Vector3 from, Vector3 to, out RaycastHit best)
        {
            best = default;
            var delta = to - from;
            var length = delta.magnitude;
            if (length < 1e-4f)
            {
                return false;
            }
            var count = Physics.RaycastNonAlloc(from, delta / length, s_hits, length, WorldMask, QueryTriggerInteraction.Ignore);
            var found = false;
            for (var i = 0; i < count; i++)
            {
                var c = s_hits[i].collider;
                // Atraviesa personajes (guardafaros y ecos): cae al suelo, no se queda pegada a nadie
                if (c is CharacterController || c.GetComponentInParent<EnemyBrain>() != null || c.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (!found || s_hits[i].distance < best.distance)
                {
                    best = s_hits[i];
                    found = true;
                }
            }
            return found;
        }

        private void Land(int tick, Vector3 point, NetworkBehaviour platform, bool onSea)
        {
            Landed = true;
            LandTick = tick;
            LandPoint = point;
            PlatformId = platform != null && platform.Object != null ? platform.Id : default;
            OnSea = onSea;
            _centerTick = int.MinValue;
            if (LogEnabled)
            {
                Debug.Log($"[Bengala][Host] {name} cae {(onSea ? "al mar" : platform != null ? $"en {platform.name}" : "en el suelo")} " +
                          $"en ({point.x:F1},{point.y:F2},{point.z:F1}) a {(tick - ThrowTick) * DeltaTime:F2} s.");
            }
            if (IgniteTick == 0)
            {
                Ignite(tick, "al caer");
            }
        }

        private void Ignite(int tick, string reason)
        {
            IgniteTick = tick;
            PulseTimer = default; // el primer pulso (con el daño de encendido) sale ya
            HostIgnited++;
            if (LogEnabled)
            {
                var c = CurrentCenter;
                Debug.Log($"[Bengala][Host] {name} se enciende {reason} en ({c.x:F1},{c.y:F2},{c.z:F1}) (tick {tick}).");
            }
        }

        // Quema a los ecos dentro; el primer pulso añade el daño de encendido. Aturde una vez a cada eco.
        private void Burn(bool first)
        {
            var center = CurrentCenter;
            var attacker = Thrower;
            s_buffer.Clear();
            s_buffer.AddRange(EnemyRegistry.All);
            foreach (var brain in s_buffer)
            {
                if (brain == null || !brain.CanReceiveDamage)
                {
                    continue;
                }
                brain.GetHurtSphere(center, out var point, out var radius);
                if (!InArea(center, point, radius))
                {
                    continue;
                }
                var damage = data.burnDamage + (first ? data.igniteDamage : 0f);
                if (damage > 0f && brain.ApplyDamage(damage, new DamageSource(DamageKind.Flare, attacker, point)))
                {
                    HostHits++;
                    HostDamage += damage;
                    if (brain.IsDead)
                    {
                        HostKills++;
                        if (LogEnabled) Debug.Log($"[Bengala][Host] {name} abate a {brain.name}.");
                        continue;
                    }
                }
                if (data.stunSeconds > 0f && _stunned.Add(brain.Object.Id) && brain.Stun(data.stunSeconds))
                {
                    HostStuns++;
                    if (LogEnabled) Debug.Log($"[Bengala][Host] {name} aturde a {brain.name}.");
                }
            }
            s_buffer.Clear();
        }

        // Jugador que la lanzó (null si ya no está): atacante del daño, para el botín.
        public NetworkObject Thrower =>
            ThrowerId.IsValid && Runner != null && Runner.TryFindObject(ThrowerId, out var obj) ? obj : null;

        private bool LogEnabled
        {
            get
            {
                var thrower = Thrower;
                var combat = thrower != null ? thrower.GetComponent<PlayerCombat>() : null;
                return combat == null || combat.Config == null || combat.Config.logRangedWeapons;
            }
        }

#if UNITY_EDITOR
        // Área de la bengala encendida al seleccionarla en la escena.
        private void OnDrawGizmosSelected()
        {
            if (!IsReady || data == null)
            {
                return;
            }
            var c = CurrentCenter;
            Gizmos.color = IsBurning ? new Color(1f, 0.83f, 0.3f, 0.9f) : new Color(0.6f, 0.6f, 0.6f, 0.6f);
            Gizmos.DrawWireSphere(c, 0.2f);
            const int steps = 24;
            for (var y = -1; y <= 1; y += 2)
            {
                var prev = c + new Vector3(data.radius, y * data.halfHeight, 0f);
                for (var i = 1; i <= steps; i++)
                {
                    var a = i * Mathf.PI * 2f / steps;
                    var next = c + new Vector3(Mathf.Cos(a) * data.radius, y * data.halfHeight, Mathf.Sin(a) * data.radius);
                    Gizmos.DrawLine(prev, next);
                    prev = next;
                }
            }
        }

        // Solo para builders del editor (ArtSource/Gameplay/Combat/RangedWeaponsBuilder.cs).
        public void EditorSetup(FlareData newData)
        {
            data = newData;
        }
#endif
    }
}
