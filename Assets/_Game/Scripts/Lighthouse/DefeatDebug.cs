using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using FaroALaDeriva.Combat;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using FaroALaDeriva.UI;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Herramientas de prueba de la derrota (F3-09). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Lighthouse.DefeatDebug.Dump()          // cualquiera: Bruma, derrumbe, instantánea, jugador local, avisos
    //   FaroALaDeriva.Lighthouse.DefeatDebug.Events()        // cualquiera: eventos locales recibidos
    //   FaroALaDeriva.Lighthouse.DefeatDebug.ResetEvents()   // cualquiera: vacía el registro
    //   FaroALaDeriva.Lighthouse.DefeatDebug.EmptyFuel()     // host: combustible a 0 (la luz se apaga)
    //   FaroALaDeriva.Lighthouse.DefeatDebug.Collapse()      // host: integridad a 0 por un eco (DamageKind.Enemy)
    //   FaroALaDeriva.Lighthouse.DefeatDebug.Snapshot()      // host: instantánea del amanecer guardada
    //   FaroALaDeriva.Lighthouse.DefeatDebug.SendToClones("Dump")  // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Events, ResetEvents, EmptyFuel, Collapse, Snapshot). En un clon las de host se rechazan.
    public static class DefeatDebug
    {
        private const int MaxLog = 40;
        private static readonly List<string> s_events = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            s_events.Clear();
            BrumaFlood.OnFloodChanged += f => Record($"OnFloodChanged({f})");
            BrumaFloodVisual.OnLocalInsideChanged += i => Record($"OnLocalInsideChanged({i})");
            NightRetry.OnCollapseStarted += (n, s) => Record($"OnCollapseStarted(noche {n}, {s:0.#} s)");
            NightRetry.OnNightRetried += d => Record($"OnNightRetried(día {d})");
            NightRetry.OnHostDawnSnapshot += snap => Record($"OnHostDawnSnapshot({snap})");
        }

        private static void Record(string text)
        {
            var state = LighthouseState.Instance;
            var tick = state != null && state.Runner != null ? state.Runner.Tick.Raw : -1;
            s_events.Add($"tick {tick} frame {Time.frameCount}: {text}");
            if (s_events.Count > MaxLog) s_events.RemoveAt(0);
        }

        public static string Dump()
        {
            var state = LighthouseState.Instance;
            var flood = BrumaFlood.Instance;
            var retry = NightRetry.Instance;
            if (state == null || !state.IsReady || flood == null || !flood.IsReady || retry == null || !retry.IsReady)
            {
                return "sin LighthouseState/BrumaFlood/NightRetry listos";
            }
            var sb = new StringBuilder();
            var cycle = DayNightCycle.Instance;
            var phase = cycle != null && cycle.IsReady
                ? $"{cycle.Phase} día {cycle.DayNumber} ({cycle.PhaseSecondsElapsed:0.0}/{cycle.PhaseDuration:0} s, serial {cycle.PhaseSerial})"
                : "sin ciclo";
            sb.Append($"[{Peer(state)}] tick {state.Runner.Tick.Raw} · {phase} · {state.Describe()}");
            sb.Append($"\n  Bruma: inunda {flood.Flooding}, golpes {flood.PulseCount}, {flood.DamagePerPulse:0.##} por golpe, radio {flood.Radius:0.#} m");
            if (flood.HasStateAuthority)
            {
                sb.Append($", último golpe a {flood.HostLastPulseHits} jugadores, daño total {flood.HostDamageDealt:0.#}");
            }
            sb.Append($"\n  Derrumbe: etapa {retry.Stage}, día de vuelta {retry.RetryDay}, quedan {retry.CollapseSecondsLeft:0.0} s, noches perdidas {retry.RetryCount}");
            if (retry.HasStateAuthority)
            {
                sb.Append($"\n  Instantánea: {retry.LastDawnSnapshot}");
            }
            var local = PlayerInventory.Local;
            if (local != null)
            {
                var health = local.GetComponent<PlayerHealth>();
                var life = local.GetComponent<PlayerLife>();
                var p = local.transform.position;
                var d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(state.transform.position.x, state.transform.position.z));
                sb.Append($"\n  Jugador local: vida {(health != null ? health.Health : -1f):0.#}, {(life != null ? life.State.ToString() : "-")}, " +
                          $"a {d:0.0} m del faro (dentro {flood.IsInside(p)}), en la Bruma {BrumaFloodVisual.LocalInside}");
            }
            var hud = GameHud.Instance;
            if (hud != null && hud.Notices != null)
            {
                sb.Append($"\n  Avisos: {hud.Notices.Describe()}");
            }
            return sb.ToString();
        }

        public static string Events()
        {
            var sb = new StringBuilder();
            var state = LighthouseState.Instance;
            sb.Append($"[{(state != null ? Peer(state) : "-")}] {s_events.Count} eventos");
            foreach (var line in s_events) sb.Append("\n  ").Append(line);
            return sb.ToString();
        }

        public static string ResetEvents()
        {
            s_events.Clear();
            return "eventos a cero";
        }

        // ---------- Host ----------

        public static string EmptyFuel() => Host(s => s.HostSetFuel(0f) ? "hecho" : "falló", "combustible = 0");

        public static string Collapse() =>
            Host(s => $"aplicado {s.HostDamageIntegrity(s.Integrity + 1f, new DamageSource(DamageKind.Enemy)):0.##}", "integridad a 0");

        public static string Snapshot()
        {
            var retry = NightRetry.Instance;
            if (retry == null || !retry.IsReady) return "sin NightRetry";
            if (!retry.HasStateAuthority) return "[Client] la instantánea solo vive en el host";
            return $"[Host] {retry.LastDawnSnapshot}";
        }

        private static string Host(System.Func<LighthouseState, string> command, string what)
        {
            var state = LighthouseState.Instance;
            if (state == null || !state.IsReady) return "sin LighthouseState listo";
            if (!state.HasStateAuthority) return $"[{Peer(state)}] rechazado ({what}): solo el host cambia el faro";
            return $"[{Peer(state)}] {what}: {command(state)} · {state.Describe()}";
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<DefeatDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<DefeatDebugMppmCommand>();

        public static string SendToClones(string command)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new DefeatDebugMppmCommand { Command = command });
            return $"enviado a los clones: {command}";
        }

        internal static void Enqueue(DefeatDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama BrumaFloodVisual (Update) en el hilo principal.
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
                    case "EmptyFuel": result = EmptyFuel(); break;
                    case "Collapse": result = Collapse(); break;
                    case "Snapshot": result = Snapshot(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[DefeatDebug][MPPM] {command.Command} -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de la derrota enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class DefeatDebugMppmCommand : FusionMppmCommand
    {
        public string Command;

        public override void Execute()
        {
            Debug.Log($"[DefeatDebug][MPPM] recibido {Command}");
            DefeatDebug.Enqueue(this);
        }
    }
#endif
}
