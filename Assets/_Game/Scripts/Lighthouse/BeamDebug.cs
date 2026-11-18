using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Enemies;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Herramientas de prueba del haz del faro (F3-01). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Lighthouse.BeamDebug.Dump()               // cualquiera: estado de red, rumbo, ecos dentro/fuera
    //   FaroALaDeriva.Lighthouse.BeamDebug.Events()             // cualquiera: eventos OnBeamActiveChanged/OnBeamHitEnemy
    //   FaroALaDeriva.Lighthouse.BeamDebug.ResetEvents()        // cualquiera: contadores a cero
    //   FaroALaDeriva.Lighthouse.BeamDebug.SetSpeed(90)         // host: 90 °/s (sin saltos de rumbo)
    //   FaroALaDeriva.Lighthouse.BeamDebug.PointAt(120)         // host: rumbo 120° y quieto (SetSpeed lo vuelve a girar)
    //   FaroALaDeriva.Lighthouse.BeamDebug.PointAtNearest()     // host: apunta al eco vivo más cercano al faro, quieto
    //   FaroALaDeriva.Lighthouse.BeamDebug.PointAtNearest(40)   // host: igual pero 40° a un lado (fuera del cono)
    //   FaroALaDeriva.Lighthouse.BeamDebug.ForceActive(true)    // host: activo aunque sea de día o esté apagado
    //   FaroALaDeriva.Lighthouse.BeamDebug.ForceActive(false)   // host: apagado siempre
    //   FaroALaDeriva.Lighthouse.BeamDebug.Auto()               // host: vuelve a decidir por fase y combustible
    //   FaroALaDeriva.Lighthouse.BeamDebug.SetRangeScale(0.5)   // host: alcance x0,5 (prueba de Niebla espesa)
    //   FaroALaDeriva.Lighthouse.BeamDebug.ResetBeam()          // host: velocidad, alcance y modo de la config
    //   FaroALaDeriva.Lighthouse.BeamDebug.LogHits(true)        // cualquiera: el host escribe cada pulso (en memoria)
    //   FaroALaDeriva.Lighthouse.BeamDebug.SendToClones("Dump") // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Events, ResetEvents, SetSpeed(a), PointAt(a), PointAtNearest(a), ForceOn, ForceOff, Auto,
    //     SetRangeScale(a), ResetBeam). En un clon las órdenes de host deben rechazarse.
    public static class BeamDebug
    {
        private static int s_activeChanged, s_hits, s_kills;
        private static string s_lastActive = "-", s_lastHit = "-";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            ResetEvents();
            // LightBeam vacía sus eventos en SubsystemRegistration, antes de esto.
            LightBeam.OnBeamActiveChanged += active =>
            {
                s_activeChanged++;
                s_lastActive = $"{active} (frame {Time.frameCount})";
            };
            LightBeam.OnBeamHitEnemy += (brain, position, killed) =>
            {
                s_hits++;
                if (killed) s_kills++;
                s_lastHit = $"{(brain != null ? brain.name : "?")} vida {(brain != null ? brain.Health : 0f):0.##}" +
                            $"{(killed ? " (muerto)" : "")} en ({position.x:0.#},{position.z:0.#}) frame {Time.frameCount}";
            };
        }

        public static string Dump()
        {
            var beam = LightBeam.Instance;
            if (beam == null || !beam.IsReady) return "sin LightBeam listo";
            var runner = beam.Runner;
            var tick = runner.Tick.Raw;
            var cycle = DayNightCycle.Instance;
            var phase = cycle != null && cycle.IsReady ? $"{cycle.Phase} x{cycle.Speed:0.##}" : "sin ciclo";
            var state = LighthouseState.Instance;
            var lit = state != null && state.IsReady ? $"faro {(state.IsLit ? "encendido" : "apagado")} fuel {state.Fuel:0.##}" +
                                                       $"{(state.IsFuelLow ? " (bajo)" : "")}" : "sin faro";
            var visual = beam.GetComponent<LightBeamVisual>();
            var pivotYaw = visual != null && visual.Pivot != null ? visual.Pivot.eulerAngles.y : -1f;
            var o = beam.Origin;
            var sb = new StringBuilder();
            sb.Append($"[{beam.Peer}] tick {tick} · {beam.Describe()} · {phase} · {lit} · ");
            sb.Append($"red: StartTick {beam.StartTick} StartAngle {beam.StartAngle:0.###} Speed {beam.Speed:0.###} ");
            sb.Append($"RangeScale {beam.RangeScale:0.##} HitSerial {beam.HitSerial} · ");
            sb.Append($"rumbo tick {beam.AngleAtTick(tick):0.##}° render {beam.RenderAngle:0.##}° pivote {pivotYaw:0.##}° ");
            sb.Append($"fade {(visual != null ? visual.Fade : -1f):0.##} · origen ({o.x:0.##},{o.y:0.##},{o.z:0.##}) · ");
            sb.Append($"pulso {beam.IntervalTicks} ticks = {beam.DamagePerPulse:0.##} daño · ");
            sb.Append($"LightBeamQuery.Count {LightBeamQuery.Count}");
            if (beam.HasStateAuthority)
            {
                sb.Append($" · host: pulsos {beam.HostPulses} golpes {beam.HostHits} muertes {beam.HostKills} " +
                          $"daño {beam.HostDamageDealt:0.##} · última muerte: {beam.HostLastKillReport}");
            }
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid) continue;
                var p = brain.transform.position;
                var inside = beam.IsActive && beam.ContainsAtAngle(p, beam.AngleAtTick(tick));
                sb.Append($"\n  {brain.name} {brain.State} vida {brain.Health:0.##}/{brain.MaxHealth:0} · " +
                          $"{beam.HorizontalDistanceTo(p):0.#} m rumbo {beam.BearingTo(p):0.#}° · " +
                          $"{(inside ? "DENTRO" : "fuera")} · IsInBeam {LightBeamQuery.IsInBeam(p)}");
            }
            return sb.ToString();
        }

        public static string Events() =>
            $"[{(LightBeam.Instance != null ? LightBeam.Instance.Peer : "-")}] ActiveChanged={s_activeChanged} " +
            $"(último {s_lastActive}) HitEnemy={s_hits} kills={s_kills} · último golpe: {s_lastHit}";

        public static string ResetEvents()
        {
            s_activeChanged = s_hits = s_kills = 0;
            s_lastActive = s_lastHit = "-";
            return "eventos a cero";
        }

        public static string LogHits(bool on)
        {
            var beam = LightBeam.Instance;
            if (beam == null || beam.Config == null) return "sin LightBeam";
            beam.Config.logHits = on; // en memoria: no guardar el asset con esto cambiado
            return $"logHits = {on}";
        }

        // ---------- Host ----------

        public static string SetSpeed(float degreesPerSecond) => Host(b => b.HostSetSpeed(degreesPerSecond), $"velocidad {degreesPerSecond}");

        public static string PointAt(float angle) => Host(b => b.HostPointAt(angle), $"apuntar a {angle}");

        public static string PointAtNearest(float offset = 0f)
        {
            var beam = LightBeam.Instance;
            if (beam == null || !beam.IsReady) return "sin LightBeam listo";
            var brain = EnemyDebug.Nearest(beam.Origin);
            if (brain == null) return "sin ecos";
            var angle = beam.BearingTo(brain.transform.position) + offset;
            return Host(b => b.HostPointAt(angle), $"apuntar a {brain.name} ({beam.HorizontalDistanceTo(brain.transform.position):0.#} m) " +
                                                   $"{offset:+0;-0;0}° -> {Mathf.Repeat(angle, 360f):0.#}°");
        }

        public static string ForceActive(bool on) => Host(b => b.HostSetForce(on ? LightBeam.Force.On : LightBeam.Force.Off),
            on ? "forzar activo" : "forzar apagado");

        public static string Auto() => Host(b => b.HostSetForce(LightBeam.Force.Auto), "modo automático");

        public static string SetRangeScale(float scale) => Host(b => b.HostSetRangeScale(scale), $"alcance x{scale}");

        public static string ResetBeam() => Host(b => b.HostResetToConfig(), "valores de la config");

        private static string Host(System.Func<LightBeam, bool> command, string what)
        {
            var beam = LightBeam.Instance;
            if (beam == null || !beam.IsReady) return "sin LightBeam listo";
            if (!beam.HasStateAuthority) return $"[{beam.Peer}] rechazado ({what}): solo el host cambia el haz";
            var ok = command(beam);
            return $"[{beam.Peer}] {what}: {(ok ? "hecho" : "falló")} · {beam.Describe()}";
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<BeamDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<BeamDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new BeamDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(BeamDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama LightBeamVisual (Update) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Events": result = Events(); break;
                    case "ResetEvents": result = ResetEvents(); break;
                    case "SetSpeed": result = SetSpeed(command.A); break;
                    case "PointAt": result = PointAt(command.A); break;
                    case "PointAtNearest": result = PointAtNearest(command.A); break;
                    case "ForceOn": result = ForceActive(true); break;
                    case "ForceOff": result = ForceActive(false); break;
                    case "Auto": result = Auto(); break;
                    case "SetRangeScale": result = SetRangeScale(command.A); break;
                    case "ResetBeam": result = ResetBeam(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[BeamDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del haz enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class BeamDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[BeamDebug][MPPM] recibido {Command}({A})");
            BeamDebug.Enqueue(this);
        }
    }
#endif
}
