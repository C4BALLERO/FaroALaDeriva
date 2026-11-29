using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Enemies.Bosses;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.World.Zones
{
    // Herramientas de prueba del paso de zona (F4-04). Para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.World.Zones.ZoneDebug.Dump()            // cualquiera: zona, desbloqueo, semillas, islas, luz
    //   FaroALaDeriva.World.Zones.ZoneDebug.DefeatGateBoss()  // host: mata al jefe vivo de la zona (o lo da por derrotado)
    //   FaroALaDeriva.World.Zones.ZoneDebug.Unlock(2)         // host: desbloquea la Zona 2 sin jefe
    //   FaroALaDeriva.World.Zones.ZoneDebug.SailToNextZone()  // host: rumbo al borde (de día, desbloqueada)
    //   FaroALaDeriva.World.Zones.ZoneDebug.JumpToZone(2)     // host: entra ya en la zona 2 alrededor del faro (sin viaje)
    //   FaroALaDeriva.World.Zones.ZoneDebug.SendToClones("Dump") // editor MPPM: el clon escribe su Dump en su consola
    public static class ZoneDebug
    {
        public static string Dump()
        {
            var director = ZoneDirector.Instance;
            if (director == null || !director.IsReady) return "no hay ZoneDirector listo";
            var sb = new StringBuilder($"[{Peer(director)}] tick {director.Runner.Tick.Raw} · {director.Describe()}");
            var field = IslandField.Instance;
            if (field != null)
            {
                sb.Append($" · islas generadas zona {field.GeneratedZone} centro ({field.GeneratedOrigin.x:F1}, {field.GeneratedOrigin.y:F1}) " +
                          $"{field.Islands.Count} islas hash=0x{field.LayoutHash:X16}");
                var biomes = new StringBuilder();
                foreach (var island in field.Islands)
                {
                    if (island != null) biomes.Append($" {island.Index}:{island.Biome}");
                }
                sb.Append($" biomas{biomes}");
            }
            sb.Append($" · nodos hash=0x{ResourceNodeRegistry.LayoutHash:X16} ({ResourceNodeRegistry.Count} nodos)");
            var lighting = Lighting.DayNightLighting.Instance;
            if (lighting != null && director.EvaluateVisual(lighting.Config, out var v))
            {
                sb.Append($" · luz {(v.From != null ? v.From.name : "-")}→{(v.To != null ? v.To.name : "-")} mezcla {v.Mix:F2} banco {v.Bank:F2}" +
                          $" niebla {lighting.Current.FogStart:F0}-{lighting.Current.FogEnd:F0} m #{ColorUtility.ToHtmlStringRGB(lighting.Current.FogColor)}");
            }
            if (director.TryGetExit(out var exit, out var bearing, out var next, out var unlocked))
            {
                sb.Append($" · borde ({exit.x:F1}, {exit.y:F1}) rumbo {bearing:0}° hacia {next.displayName} {(unlocked ? "abierto" : "cerrado")}");
            }
            var navigation = LighthouseNavigation.Instance;
            if (navigation != null && navigation.IsReady)
            {
                var p = navigation.CurrentPlanar;
                sb.Append($" · faro ({p.x:F1}, {p.y:F1}) {navigation.Status} destino {navigation.DestinationName(navigation.Destination)}" +
                          $" a {(p - director.ZoneOrigin).magnitude:F1} m del centro");
            }
            return sb.ToString();
        }

        // Host: el jefe de la zona actual cae (si está vivo, muere como si lo matara un jugador; si no, se desbloquea).
        public static string DefeatGateBoss()
        {
            var director = ZoneDirector.Instance;
            if (director == null || !director.IsReady) return "no hay ZoneDirector listo";
            if (!director.HasStateAuthority) return "solo en el host";
            var current = director.Current;
            if (current == null || current.gateBoss == null) return "la zona no tiene jefe que abra otra";
            foreach (var boss in BossPhases.Active)
            {
                if (boss != null && boss.Data == current.gateBoss && boss.Brain != null && !boss.Brain.IsDead)
                {
                    boss.Brain.Kill(new DamageSource(DamageKind.Debug));
                    return $"{boss.DisplayName} muere (depuración) → desbloqueada {director.UnlockedZone >= current.zone + 1}";
                }
            }
            return director.HostUnlock(current.zone + 1, "jefe derrotado (depuración, sin jefe vivo)")
                ? $"zona {current.zone + 1} desbloqueada"
                : "ya estaba desbloqueada o no hay zona siguiente";
        }

        public static string Unlock(int zone)
        {
            var director = ZoneDirector.Instance;
            if (director == null || !director.IsReady) return "no hay ZoneDirector listo";
            if (!director.HasStateAuthority) return "solo en el host";
            return director.HostUnlock(zone, "depuración") ? $"zona {zone} desbloqueada" : "ya estaba desbloqueada o no existe";
        }

        // Host: rumbo al borde de la zona con las reglas del timón.
        public static string SailToNextZone()
        {
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null || !navigation.IsReady) return "no hay navegación lista";
            if (!navigation.HasStateAuthority) return "solo en el host";
            var result = navigation.HostSetCourse(ZoneDirector.ZoneEdgeIndex, PlayerRef.None);
            return $"{result} · {navigation.Describe()}";
        }

        // Host: entra ya en la zona, con su centro donde está el faro (sin viaje ni banco de niebla previo).
        public static string JumpToZone(int zone)
        {
            var director = ZoneDirector.Instance;
            var navigation = LighthouseNavigation.Instance;
            if (director == null || !director.IsReady || navigation == null || !navigation.IsReady) return "no hay zonas o navegación listas";
            if (!director.HasStateAuthority) return "solo en el host";
            if (navigation.IsSailing) return "el faro navega: echa el ancla antes";
            return director.HostEnterZone(zone, navigation.CurrentPlanar, "salto de depuración")
                ? Dump()
                : "no se pudo (misma zona o zona sin datos)";
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<ZoneDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<ZoneDebugMppmCommand>();

        public static string SendToClones(string command, float a = -1f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new ZoneDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(ZoneDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama ZoneDirector.Render (solo editor) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Unlock": result = Unlock(Mathf.RoundToInt(command.A)); break;
                    case "JumpToZone": result = JumpToZone(Mathf.RoundToInt(command.A)); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[ZoneDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de zonas enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class ZoneDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[ZoneDebug][MPPM] recibido {Command}({A})");
            ZoneDebug.Enqueue(this);
        }
    }
#endif
}
