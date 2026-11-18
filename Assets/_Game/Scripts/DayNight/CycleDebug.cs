using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.DayNight
{
    // Herramientas de prueba del ciclo día/noche (F2-11). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.DayNight.CycleDebug.Dump()                 // cualquier instancia: estado de red y derivados
    //   FaroALaDeriva.DayNight.CycleDebug.Events()               // cualquier instancia: eventos recibidos (y del host)
    //   FaroALaDeriva.DayNight.CycleDebug.ResetEvents()          // cualquier instancia: vacía el registro de eventos
    //   FaroALaDeriva.DayNight.CycleDebug.SkipPhase()            // host: termina la fase ya
    //   FaroALaDeriva.DayNight.CycleDebug.SetPhase(3)            // host: empieza la fase (0 Dawn, 1 Day, 2 Dusk, 3 Night)
    //   FaroALaDeriva.DayNight.CycleDebug.SetPhase("Night")      // host: igual, por nombre
    //   FaroALaDeriva.DayNight.CycleDebug.SetDay(5)              // host: cambia el número de día/noche
    //   FaroALaDeriva.DayNight.CycleDebug.SetSpeed(20)           // host: velocidad x20 (solo en memoria; 1 = normal)
    //   FaroALaDeriva.DayNight.CycleDebug.SendToClones("Dump")   // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Events, ResetEvents, SkipPhase, SetPhase(a), SetDay(a), SetSpeed(a)). En un clon las órdenes
    //     de host deben fallar: el cliente no puede cambiar el ciclo.
    public static class CycleDebug
    {
        private const int MaxLog = 40;

        private static readonly List<string> s_events = new List<string>();
        private static int s_phaseChanged, s_newDay, s_newNight, s_nightApproaching, s_hostPhaseChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            ResetEvents();
            // DayNightCycle vacía sus eventos en SubsystemRegistration, antes de esto.
            DayNightCycle.OnPhaseChanged += (o, n) => Record(ref s_phaseChanged, $"OnPhaseChanged({o} -> {n})");
            DayNightCycle.OnNewDay += d => Record(ref s_newDay, $"OnNewDay({d})");
            DayNightCycle.OnNewNight += n => Record(ref s_newNight, $"OnNewNight({n})");
            DayNightCycle.OnNightApproaching += (n, s) => Record(ref s_nightApproaching, $"OnNightApproaching({n}, {s:0.0} s)");
            DayNightCycle.OnHostPhaseChanged += (o, n) => Record(ref s_hostPhaseChanged, $"OnHostPhaseChanged({o} -> {n})");
        }

        private static void Record(ref int counter, string text)
        {
            counter++;
            var cycle = DayNightCycle.Instance;
            var tick = cycle != null && cycle.Runner != null ? (int)cycle.Runner.Tick : -1;
            s_events.Add($"tick {tick} frame {Time.frameCount}: {text}");
            if (s_events.Count > MaxLog)
            {
                s_events.RemoveAt(0);
            }
        }

        public static string Dump()
        {
            var cycle = DayNightCycle.Instance;
            if (cycle == null || !cycle.IsReady) return "sin DayNightCycle listo";
            var runner = cycle.Runner;
            return $"[{Peer(cycle)}] {cycle.Phase} día {cycle.DayNumber} (noche {cycle.NightNumber}, zona {cycle.Zone}, " +
                   $"noche {cycle.NightInZone} de la zona{(cycle.IsBossNight ? ", jefe" : "")}) · " +
                   $"tick {(int)runner.Tick} inicio {cycle.PhaseStartTick} fin {cycle.PhaseEndTick} " +
                   $"({cycle.PhaseLengthTicks} ticks, quedan {cycle.PhaseTicksLeft}) dt {runner.DeltaTime:0.#####} · " +
                   $"progreso {cycle.PhaseProgress01:0.000} quedan {cycle.PhaseSecondsLeft:0.00} s de {cycle.PhaseDuration:0} · " +
                   $"ciclo {cycle.CycleProgress01:0.000} · noche en {cycle.SecondsUntilNight:0.0} s · " +
                   $"x{cycle.Speed:0.##} serie {cycle.PhaseSerial} · reloj \"{DayNightDebugClock.Describe(cycle)}\"";
        }

        public static string Events()
        {
            var sb = new StringBuilder();
            var cycle = DayNightCycle.Instance;
            sb.Append($"[{(cycle != null ? Peer(cycle) : "-")}] PhaseChanged={s_phaseChanged} NewDay={s_newDay} " +
                      $"NewNight={s_newNight} NightApproaching={s_nightApproaching} HostPhaseChanged={s_hostPhaseChanged}");
            foreach (var line in s_events)
            {
                sb.Append("\n  ").Append(line);
            }
            return sb.ToString();
        }

        public static string ResetEvents()
        {
            s_events.Clear();
            s_phaseChanged = s_newDay = s_newNight = s_nightApproaching = s_hostPhaseChanged = 0;
            return "eventos a cero";
        }

        // ---------- Host ----------

        public static string SkipPhase() => Host(c => c.HostSkipPhase(), "saltar fase");

        public static string SetPhase(int phase)
        {
            if (phase < 0 || phase >= DayNightConfig.PhaseCount) return "fase no válida (0..3)";
            return SetPhase((DayNightPhase)phase);
        }

        public static string SetPhase(string phase)
        {
            if (!System.Enum.TryParse(phase, true, out DayNightPhase parsed)) return "fase no válida: " + phase;
            return SetPhase(parsed);
        }

        public static string SetPhase(DayNightPhase phase) => Host(c => c.HostSetPhase(phase), "fase " + phase);

        public static string SetDay(int day) => Host(c => c.HostSetDay(day), "día " + day);

        public static string SetSpeed(float speed) => Host(c => c.HostSetSpeed(speed), $"velocidad x{speed:0.##}");

        private static string Host(System.Func<DayNightCycle, bool> command, string what)
        {
            var cycle = DayNightCycle.Instance;
            if (cycle == null || !cycle.IsReady) return "sin DayNightCycle listo";
            if (!cycle.HasStateAuthority) return $"[{Peer(cycle)}] rechazado ({what}): solo el host cambia el ciclo";
            return command(cycle) ? $"[{Peer(cycle)}] pedido: {what} (se aplica en el siguiente tick)" : $"rechazado: {what}";
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<CycleDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<CycleDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new CycleDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(CycleDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama DayNightDebugClock (Update) en el hilo principal.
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
                    case "SkipPhase": result = SkipPhase(); break;
                    case "SetPhase": result = SetPhase(Mathf.RoundToInt(command.A)); break;
                    case "SetDay": result = SetDay(Mathf.RoundToInt(command.A)); break;
                    case "SetSpeed": result = SetSpeed(command.A); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[CycleDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del ciclo enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class CycleDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[CycleDebug][MPPM] recibido {Command}({A})");
            CycleDebug.Enqueue(this);
        }
    }
#endif
}
