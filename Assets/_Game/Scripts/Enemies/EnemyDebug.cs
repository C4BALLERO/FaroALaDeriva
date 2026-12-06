using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Herramientas de prueba para los ecos (solo host). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Enemies.EnemyDebug.List()
    //   FaroALaDeriva.Enemies.EnemyDebug.DamageAll(10)
    //   FaroALaDeriva.Enemies.EnemyDebug.StunAll(3)
    //   FaroALaDeriva.Enemies.EnemyDebug.KillNearest(new UnityEngine.Vector3(20, 0, -5))
    //   FaroALaDeriva.Enemies.EnemyDebug.KillNearestAsPlayer()     // host: golpe final de jugador (da botín)
    //   FaroALaDeriva.Enemies.EnemyDebug.KillNearestAsPlayer(2)    // host: como el jugador con PlayerId 2
    // Trepador (F3-05):
    //   FaroALaDeriva.Enemies.EnemyDebug.SpawnTrepador(0)          // host: Trepador en el mar al norte (rumbo 0°)
    //   FaroALaDeriva.Enemies.EnemyDebug.SpawnTrepador("este", 12) // host: por lado (norte/sur/este/oeste) y distancia
    //   FaroALaDeriva.Enemies.EnemyDebug.Climbers()                // cualquiera: fase, altura, plataforma, integridad
    //   FaroALaDeriva.Enemies.EnemyDebug.ResetStructureStats()     // host: pone a cero el daño medido a la estructura
    //   FaroALaDeriva.Enemies.EnemyDebug.WallJitter(true)          // cualquiera: empieza a medir los tirones en la pared
    //   FaroALaDeriva.Enemies.EnemyDebug.WallJitter()              // cualquiera: rango de la posición visual en el faro
    // Bebedor de Luz (F4-07):
    //   FaroALaDeriva.Enemies.EnemyDebug.SpawnBebedor(0)           // host (editor): Bebedor en el mar al norte (rumbo 0°)
    //   FaroALaDeriva.Enemies.EnemyDebug.SpawnBebedor(225, 20)     // host (editor): rumbo y distancia
    //   FaroALaDeriva.Enemies.EnemyDebug.Drinkers()                // cualquiera: fase, sitio, robado, bebe, combustible
    //   FaroALaDeriva.Enemies.EnemyDebug.ResetDrinkerStats()       // host: pone a cero lo robado/devuelto medido
    // Ahogado (F4-08):
    //   FaroALaDeriva.Enemies.EnemyDebug.SpawnAhogado(0)           // host (editor): sale del agua junto al faro, al norte
    //   FaroALaDeriva.Enemies.EnemyDebug.Drowned()                 // cualquiera: fase, cubierta, objetivo, daño hecho
    //   FaroALaDeriva.Enemies.EnemyDebug.ResetDrownedStats()       // host: pone a cero lo medido
    //   FaroALaDeriva.Enemies.EnemyDebug.SendToClones("Climbers")  // editor MPPM: lo ejecuta cada clon
    //     (órdenes: List, Climbers, Drinkers, Drowned, WallJitterStart, WallJitter, SpawnTrepador(a), Leave; en un clon las de
    //     host se rechazan. Leave: el clon sale de la partida y vuelve a entrar solo si el principal le reenvía el código)
    public static class EnemyDebug
    {
        // Escribe en consola los cambios de estado y el daño recibido (lo activa EnemyDirector según su config).
        public static bool LogStates;
        // Escribe en consola cada botín entregado (quién, cuánto, cuánto se perdió).
        public static bool LogLoot = true;
        // Escribe en consola cada aviso de Trepador recibido (en cada instancia).
        public static bool LogClimbers = true;
        // Escribe en consola cuando un Bebedor de Luz se va o escapa con lo robado (host).
        public static bool LogDrinkers = true;

        public static string List()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Enemigos: {EnemyRegistry.Count} (vivos {EnemyRegistry.AliveCount})");
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                var p = brain.transform.position;
                sb.AppendLine($"  {brain.name} id={brain.Object.Id} isla={brain.HomeIsland} {brain.State} " +
                              $"vida={brain.Health:F0}/{brain.MaxHealth:F0} botín={brain.LootDropped} pos=({p.x:F1},{p.y:F2},{p.z:F1}) objetivo={brain.TargetId}");
            }
            return sb.ToString();
        }

        public static int DamageAll(float amount)
        {
            var count = 0;
            foreach (var brain in EnemyRegistry.All.ToArraySafe())
            {
                if (brain.ApplyDamage(amount, new DamageSource(DamageKind.Debug))) count++;
            }
            return count;
        }

        public static int StunAll(float seconds = -1f)
        {
            var count = 0;
            foreach (var brain in EnemyRegistry.All.ToArraySafe())
            {
                if (brain.Stun(seconds)) count++;
            }
            return count;
        }

        public static int KillAll()
        {
            var count = 0;
            foreach (var brain in EnemyRegistry.All.ToArraySafe())
            {
                if (brain.IsDead) continue;
                brain.Kill(new DamageSource(DamageKind.Debug));
                count++;
            }
            return count;
        }

        public static string DamageNearest(Vector3 point, float amount)
        {
            var brain = Nearest(point);
            if (brain == null) return "sin enemigos";
            brain.ApplyDamage(amount, new DamageSource(DamageKind.Debug, null, brain.transform.position));
            return $"{brain.name} vida {brain.Health:F0}/{brain.MaxHealth:F0} {brain.State}";
        }

        public static string StunNearest(Vector3 point, float seconds = -1f)
        {
            var brain = Nearest(point);
            if (brain == null) return "sin enemigos";
            brain.Stun(seconds);
            return $"{brain.name} {brain.State}";
        }

        public static string KillNearest(Vector3 point)
        {
            var brain = Nearest(point);
            if (brain == null) return "sin enemigos";
            brain.Kill(new DamageSource(DamageKind.Debug));
            return $"{brain.name} {brain.State}";
        }

        // Mata al eco vivo más cercano al jugador como si le hubiera dado el golpe final (Melee con el jugador como
        // atacante): pasa por la misma regla de botín que un golpe real. playerId = PlayerRef.PlayerId; -1 = local.
        public static string KillNearestAsPlayer(int playerId = -1)
        {
            var inventory = InventoryDebug.Find(playerId);
            if (inventory == null) return playerId < 0 ? "no hay jugador local" : $"no hay jugador {playerId}";
            if (!inventory.HasStateAuthority) return "KillNearestAsPlayer solo en el host";
            var brain = Nearest(inventory.transform.position);
            if (brain == null) return "sin enemigos";
            brain.Kill(new DamageSource(DamageKind.Melee, inventory.Object, brain.transform.position));
            return $"{brain.name} {brain.State} botín={brain.LootDropped} -> {inventory.Describe()}";
        }

        public static EnemyBrain Nearest(Vector3 point)
        {
            EnemyBrain best = null;
            var bestDistance = float.MaxValue;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.IsDead) continue;
                var d = (brain.transform.position - point).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = brain;
                }
            }
            return best;
        }

        // ---------- Trepador (F3-05) ----------

        // Host: Trepador en el mar en el rumbo dado (grados en el mundo: 0 = norte/+Z, 90 = este/+X).
        public static string SpawnTrepador(float bearingDegrees = 0f, float distance = -1f)
        {
            var director = EnemyDirector.Instance;
            if (director == null || director.Object == null || !director.Object.IsValid) return "sin EnemyDirector";
            if (!director.HasStateAuthority) return "SpawnTrepador solo en el host";
            var brain = director.HostSpawnClimber(bearingDegrees, distance);
            if (brain == null) return "no se pudo crear (falta prefab o límite de enemigos)";
            var p = brain.transform.position;
            return $"{brain.name} rumbo {Mathf.Repeat(bearingDegrees, 360f):F0}° pos=({p.x:F1},{p.y:F2},{p.z:F1})";
        }

        // Host: por lado ("norte", "sur", "este", "oeste" o N/S/E/O).
        public static string SpawnTrepador(string side, float distance = -1f)
        {
            switch ((side ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "n": case "norte": case "north": return SpawnTrepador(0f, distance);
                case "e": case "este": case "east": return SpawnTrepador(90f, distance);
                case "s": case "sur": case "south": return SpawnTrepador(180f, distance);
                case "o": case "w": case "oeste": case "west": return SpawnTrepador(270f, distance);
                default: return "lado desconocido (norte, sur, este, oeste)";
            }
        }

        // Estado de los Trepadores. En el host incluye la fase y el daño a la estructura; en un cliente, lo que ve.
        public static string Climbers()
        {
            var sb = new StringBuilder();
            var state = LighthouseState.Instance;
            var integrity = state != null && state.IsReady ? $"{state.Integrity:0.##}/{state.IntegrityMax:0}" : "-";
            sb.AppendLine($"Integridad {integrity} · daño Trepadores {TrepadorBehaviour.HostStructureDamage:0.##} en " +
                          $"{TrepadorBehaviour.HostStructureHits} golpes (t {TrepadorBehaviour.HostFirstHitTime:F2} → {TrepadorBehaviour.HostLastHitTime:F2})");
            Transform faro = state != null ? state.transform : null;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                if (!(brain.Behaviour is TrepadorBehaviour climber)) continue;
                var p = brain.transform.position;
                var local = faro != null ? faro.InverseTransformPoint(p) : p;
                var peer = brain.Runner.IsServer ? "host" : "cliente";
                var detail = brain.HasStateAuthority ? climber.Describe() : string.Empty;
                sb.AppendLine($"  [{peer} tick {brain.Runner.Tick.Raw}] {brain.name} {brain.State} vida={brain.Health:F1}/{brain.MaxHealth:F0} " +
                              $"plataforma={(brain.PlatformId.IsValid ? "faro" : "-")} pos=({p.x:F2},{p.y:F2},{p.z:F2}) " +
                              $"local=({local.x:F2},{local.y:F2},{local.z:F2}) botín={brain.LootDropped} {detail}");
            }
            return sb.ToString();
        }

        // ---------- Bebedor de Luz (F4-07) ----------

        // Host: eco de 'prefab' en el mar en el rumbo dado (grados en el mundo: 0 = norte/+Z, 90 = este/+X).
        public static string SpawnAtSea(NetworkObject prefab, float bearingDegrees = 0f, float distance = 26f)
        {
            var director = EnemyDirector.Instance;
            if (director == null || director.Object == null || !director.Object.IsValid) return "sin EnemyDirector";
            if (!director.HasStateAuthority) return "SpawnAtSea solo en el host";
            if (prefab == null) return "sin prefab";
            var brain = director.HostSpawnAtSea(prefab, bearingDegrees, distance);
            if (brain == null) return "no se pudo crear (límite de enemigos)";
            var p = brain.transform.position;
            return $"{brain.name} rumbo {Mathf.Repeat(bearingDegrees, 360f):F0}° a {distance:F0} m pos=({p.x:F1},{p.y:F2},{p.z:F1})";
        }

#if UNITY_EDITOR
        public const string BebedorPrefabPath = "Assets/_Game/Prefabs/Enemies/BebedorDeLuz.prefab";

        // Host (solo editor): Bebedor de Luz en el mar.
        public static string SpawnBebedor(float bearingDegrees = 0f, float distance = 26f)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<NetworkObject>(BebedorPrefabPath);
            return prefab == null ? "falta " + BebedorPrefabPath : SpawnAtSea(prefab, bearingDegrees, distance);
        }
#endif

        // Estado de los Bebedores. En el host incluye la fase y el sitio; en un cliente, lo que ve (red).
        public static string Drinkers()
        {
            var sb = new StringBuilder();
            var state = LighthouseState.Instance;
            var fuel = state != null && state.IsReady ? $"{state.Fuel:0.##}/{state.FuelMax:0}" : "-";
            sb.AppendLine($"Combustible {fuel} · robado {LightDrinkerBehaviour.HostFuelStolen:0.##} en {LightDrinkerBehaviour.HostSips} tragos · " +
                          $"escapados {LightDrinkerBehaviour.HostFled} con {LightDrinkerBehaviour.HostFuelEscaped:0.##} · " +
                          $"aceite devuelto {LightDrinkerBehaviour.HostOilReturned} · mordiscos {LightDrinkerBehaviour.HostBites}");
            Transform faro = state != null ? state.transform : null;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                if (!(brain.Behaviour is LightDrinkerBehaviour drinker)) continue;
                var visual = brain.GetComponent<LightDrinkerVisual>();
                var p = brain.transform.position;
                var local = faro != null ? faro.InverseTransformPoint(p) : p;
                var peer = brain.Runner.IsServer ? "host" : "cliente";
                var detail = brain.HasStateAuthority ? drinker.Describe() : string.Empty;
                sb.AppendLine($"  [{peer} tick {brain.Runner.Tick.Raw}] {brain.name} {brain.State} vida={brain.Health:F1}/{brain.MaxHealth:F0} " +
                              $"bebe={(visual != null && visual.Drinking)} robado={(visual != null ? visual.FuelStolen : 0f):0.##} " +
                              $"plataforma={(brain.PlatformId.IsValid ? "faro" : "-")} pos=({p.x:F2},{p.y:F2},{p.z:F2}) " +
                              $"local=({local.x:F2},{local.y:F2},{local.z:F2}) botín={brain.LootDropped} {detail}");
            }
            return sb.ToString();
        }

        // ---------- Ahogado (F4-08) ----------

#if UNITY_EDITOR
        public const string AhogadoPrefabPath = "Assets/_Game/Prefabs/Enemies/Ahogado.prefab";

        // Host (solo editor): Ahogado por el rumbo dado; sale del agua junto al casco (la distancia no cuenta).
        public static string SpawnAhogado(float bearingDegrees = 0f)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<NetworkObject>(AhogadoPrefabPath);
            return prefab == null ? "falta " + AhogadoPrefabPath : SpawnAtSea(prefab, bearingDegrees, 26f);
        }
#endif

        // Estado de los Ahogados. En el host incluye la fase y el objetivo; en un cliente, lo que ve (red).
        public static string Drowned()
        {
            var sb = new StringBuilder();
            var state = LighthouseState.Instance;
            var integrity = state != null && state.IsReady ? $"{state.Integrity:0.##}/{state.IntegrityMax:0}" : "-";
            sb.AppendLine($"Integridad {integrity} · Ahogados salidos {AhogadoBehaviour.HostEmerged}, en cubierta {AhogadoBehaviour.HostBoardings} · " +
                          $"golpes {AhogadoBehaviour.HostSlams} ({AhogadoBehaviour.HostPlayerHits} a guardafaros, {AhogadoBehaviour.HostPlayerDamage:0.#} de daño) · " +
                          $"torre {AhogadoBehaviour.HostStructureHits} golpes, {AhogadoBehaviour.HostStructureDamage:0.##} de integridad");
            Transform faro = state != null ? state.transform : null;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                if (!(brain.Behaviour is AhogadoBehaviour drowned)) continue;
                var visual = brain.GetComponent<AhogadoVisual>();
                var p = brain.transform.position;
                var local = faro != null ? faro.InverseTransformPoint(p) : p;
                var peer = brain.Runner.IsServer ? "host" : "cliente";
                var detail = brain.HasStateAuthority ? drowned.Describe() : string.Empty;
                sb.AppendLine($"  [{peer} tick {brain.Runner.Tick.Raw}] {brain.name} {brain.State} vida={brain.Health:F1}/{brain.MaxHealth:F0} " +
                              $"saliendo={(visual != null && visual.IsEmerging)} plataforma={(brain.PlatformId.IsValid ? "faro" : "-")} " +
                              $"pos=({p.x:F2},{p.y:F2},{p.z:F2}) local=({local.x:F2},{local.y:F2},{local.z:F2}) botín={brain.LootDropped} {detail}");
            }
            return sb.ToString();
        }

        public static string ResetDrownedStats()
        {
            AhogadoBehaviour.ResetHostStats();
            return "estadísticas de los Ahogados a cero";
        }

        public static string ResetDrinkerStats()
        {
            LightDrinkerBehaviour.ResetHostStats();
            return "estadísticas de los Bebedores a cero";
        }

        public static string ResetStructureStats()
        {
            TrepadorBehaviour.ResetHostStats();
            return "estadísticas de daño a la estructura a cero";
        }

        // start = true: borra las medidas y empieza a medir. Sin argumento: devuelve el rango (máx - mín) de la posición
        // visual de cada Trepador en el espacio del faro, mientras ataca pegado a él, en cm.
        public static string WallJitter(bool start = false)
        {
            if (start)
            {
                EnemyVisual.WallSamples.Clear();
                EnemyVisual.TrackWallJitter = true;
                return "midiendo";
            }
            var sb = new StringBuilder();
            sb.AppendLine($"Tirones en la pared (midiendo={EnemyVisual.TrackWallJitter}):");
            foreach (var pair in EnemyVisual.WallSamples)
            {
                var range = (pair.Value.Max - pair.Value.Min) * 100f;
                var mid = (pair.Value.Max + pair.Value.Min) * 0.5f;
                sb.AppendLine($"  {pair.Key}: {pair.Value.Frames} frames, rango x={range.x:F2} y={range.y:F2} z={range.z:F2} cm, " +
                              $"centro local=({mid.x:F3},{mid.y:F3},{mid.z:F3})");
            }
            return sb.ToString();
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<EnemyDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<EnemyDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new EnemyDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(EnemyDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama EnemyDirector.Render en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "List": result = List(); break;
                    case "Climbers": result = Climbers(); break;
                    case "Drinkers": result = Drinkers(); break;
                    case "Drowned": result = Drowned(); break;
                    case "WallJitterStart": result = WallJitter(true); break;
                    case "WallJitter": result = WallJitter(); break;
                    case "SpawnTrepador": result = SpawnTrepador(command.A); break;
                    case "Leave":
                        var launcher = FaroALaDeriva.Network.NetworkLauncher.Instance;
                        if (launcher != null) launcher.LeaveGame();
                        result = launcher != null ? "saliendo de la partida" : "sin NetworkLauncher";
                        break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[EnemyDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif

        // Copia: matar o despawnear modifica el registro mientras se recorre.
        private static EnemyBrain[] ToArraySafe(this System.Collections.Generic.IReadOnlyList<EnemyBrain> list)
        {
            var copy = new EnemyBrain[list.Count];
            for (var i = 0; i < copy.Length; i++) copy[i] = list[i];
            return copy;
        }
    }
}

#if UNITY_EDITOR
namespace FaroALaDeriva.Enemies
{
    // Solo editor: orden de depuración de los ecos enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class EnemyDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[EnemyDebug][MPPM] recibido {Command}({A})");
            EnemyDebug.Enqueue(this);
        }
    }
}
#endif
