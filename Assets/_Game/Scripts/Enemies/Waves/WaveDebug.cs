using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Waves
{
    // Herramientas de prueba de las oleadas (F3-06). Las que cambian algo solo funcionan en el host. Para "script eval":
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.Dump()            // cualquiera: oleada, pendientes, creados, vivos, límite
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.Log()             // host: hora de cada eco creado en la oleada actual
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.Deck()            // cualquiera: Chispas de noche (fase, cubierta, objetivo)
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.StartNight(3)     // host: día 3 y fase Noche ya (lanza la oleada 3)
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.SkipToNextBatch() // host: adelanta el reloj de la oleada a la siguiente tanda
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.ClearWave()       // host: descarta lo pendiente y disuelve la oleada
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.ResetStats()      // host: pone a cero las medidas de las Chispas de cubierta
    //   FaroALaDeriva.Enemies.Waves.WaveDebug.SendToClones("Dump") // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Deck, Log, StartNight(a), SkipToNextBatch, ClearWave; en un clon las de host se rechazan)
    public static class WaveDebug
    {
        // Escribe en consola cada aviso de oleada recibido (en cada instancia).
        public static bool LogNotices = true;

        public static string Dump()
        {
            var director = NightWaveDirector.Instance;
            if (director == null || director.Object == null || !director.Object.IsValid) return "sin NightWaveDirector";
            var sb = new StringBuilder();
            var peer = director.Runner.IsServer ? "host" : "cliente";
            var cycle = DayNightCycle.Instance;
            var phase = cycle != null && cycle.IsReady ? $"{cycle.Phase} día {cycle.DayNumber} ({cycle.PhaseSecondsElapsed:0.0}/{cycle.PhaseDuration:0} s)" : "-";
            sb.AppendLine($"[{peer} tick {director.Runner.Tick.Raw}] ciclo {phase} · oleada noche {director.WaveNight}: " +
                          $"creados {director.WaveSpawned}, pendientes {director.WavePending}, vivos {director.WaveAlive}");
            var chispas = 0;
            var climbers = 0;
            var island = 0;
            var onDeck = 0;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.IsDead) continue;
                if (brain.Behaviour is DeckRaiderBehaviour) { chispas++; if (brain.PlatformId.IsValid) onDeck++; }
                else if (brain.Behaviour is TrepadorBehaviour) climbers++;
                else island++;
            }
            var cap = EnemyDirector.Instance != null ? EnemyDirector.Instance.MaxActiveEnemies : 40;
            sb.AppendLine($"  ecos activos {EnemyRegistry.Count}/{cap} (vivos {EnemyRegistry.AliveCount}): Chispas de noche {chispas} " +
                          $"(en el faro {onDeck}), Trepadores {climbers}, de isla {island}");
            if (director.HasStateAuthority)
            {
                var wave = director.CurrentWave;
                sb.AppendLine($"  datos {(wave != null ? wave.name : "-")} ×{director.GrowthMultiplier:0.##}, reloj oleada " +
                              $"{director.ElapsedWithSkip:0.0} s, siguiente {director.NextPendingTime:0.0} s, esperas por límite " +
                              $"{director.CapWaitTicks} ticks, descartados {director.Discarded}, pico activos {director.PeakActive}, " +
                              $"disolviendo {director.DissolvePending}");
                sb.AppendLine($"  Chispas de cubierta: subidas {DeckRaiderBehaviour.HostBoardings}, golpes a jugadores " +
                              $"{DeckRaiderBehaviour.HostPlayerHits} ({DeckRaiderBehaviour.HostPlayerDamage:0} de daño)");
            }
            return sb.ToString();
        }

        // Host: hora (s de noche) a la que salió cada eco de la oleada actual.
        public static string Log()
        {
            var director = NightWaveDirector.Instance;
            if (director == null || !director.HasStateAuthority) return "Log solo en el host";
            var sb = new StringBuilder();
            sb.AppendLine($"Oleada noche {director.WaveNight}: {director.SpawnLog.Count} ecos creados");
            foreach (var r in director.SpawnLog)
            {
                sb.AppendLine($"  t={r.Elapsed:0.00} s tick {r.Tick} tanda {r.Batch} {r.Prefab} rumbo {r.Bearing:0}° a {r.Distance:0} m");
            }
            return sb.ToString();
        }

        // Chispas de noche: en el host con fase y objetivo; en un cliente, lo que ve (pose local [Networked]).
        public static string Deck()
        {
            var sb = new StringBuilder();
            var state = LighthouseState.Instance;
            Transform faro = state != null ? state.transform : null;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                if (!(brain.Behaviour is DeckRaiderBehaviour raider)) continue;
                var p = brain.transform.position;
                var local = faro != null ? faro.InverseTransformPoint(p) : p;
                var net = brain.PlatformLocalPosition;
                var peer = brain.Runner.IsServer ? "host" : "cliente";
                var detail = brain.HasStateAuthority ? raider.Describe() : string.Empty;
                sb.AppendLine($"  [{peer} tick {brain.Runner.Tick.Raw}] {brain.name} {brain.State} vida={brain.Health:F0}/{brain.MaxHealth:F0} " +
                              $"plataforma={(brain.PlatformId.IsValid ? "faro" : "-")} local=({local.x:F2},{local.y:F2},{local.z:F2}) " +
                              $"red=({net.x:F2},{net.y:F2},{net.z:F2}) {detail}");
            }
            return sb.Length > 0 ? sb.ToString() : "sin Chispas de noche";
        }

        public static string StartNight(int night)
        {
            var cycle = DayNightCycle.Instance;
            if (cycle == null || !cycle.IsReady) return "sin DayNightCycle listo";
            if (!cycle.HasStateAuthority) return "rechazado: StartNight solo en el host";
            if (night < 1) return "noche >= 1";
            cycle.HostSetDay(night);
            cycle.HostSetPhase(DayNightPhase.Night);
            return $"pedido: día {night} y Noche (la oleada sale en el siguiente tick)";
        }

        public static string SkipToNextBatch()
        {
            var director = NightWaveDirector.Instance;
            if (director == null || director.Object == null || !director.Object.IsValid) return "sin NightWaveDirector";
            if (!director.HasStateAuthority) return "rechazado: SkipToNextBatch solo en el host";
            var skipped = director.HostSkipToNextBatch();
            return $"reloj de la oleada +{skipped:0.0} s (siguiente {director.NextPendingTime:0.0} s)";
        }

        public static string ClearWave()
        {
            var director = NightWaveDirector.Instance;
            if (director == null || director.Object == null || !director.Object.IsValid) return "sin NightWaveDirector";
            if (!director.HasStateAuthority) return "rechazado: ClearWave solo en el host";
            var count = director.HostClearWave();
            return $"oleada vaciada: {count} ecos se disuelven";
        }

        public static string ResetStats()
        {
            DeckRaiderBehaviour.ResetHostStats();
            return "medidas de las Chispas de cubierta a cero";
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<WaveDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<WaveDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new WaveDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(WaveDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama NightWaveDirector.Render en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Deck": result = Deck(); break;
                    case "Log": result = Log(); break;
                    case "StartNight": result = StartNight(Mathf.RoundToInt(command.A)); break;
                    case "SkipToNextBatch": result = SkipToNextBatch(); break;
                    case "ClearWave": result = ClearWave(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[WaveDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de las oleadas enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class WaveDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[WaveDebug][MPPM] recibido {Command}({A})");
            WaveDebug.Enqueue(this);
        }
    }
#endif
}
