using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using FaroALaDeriva.Combat;
using FaroALaDeriva.DayNight;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Herramientas de prueba del estado del faro (F2-13). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.Dump()              // cualquier instancia: estado de red y derivados
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.Events()            // cualquier instancia: eventos recibidos (y del host)
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.ResetEvents()       // cualquier instancia: vacía el registro de eventos
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.AddFuel(20)         // host: +20 combustible (tope máximo)
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.AddOil(3)           // host: como cargar 3 Aceite de Luz (sin gastar items)
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.Consume(10)         // host: -10 combustible
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.SetFuel(30)         // host: combustible a 30
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.Damage(25)          // host: -25 integridad (DamageKind.Debug)
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.DamageMelee(25)     // host: debe rechazarse (arma de jugador)
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.Repair(10)          // host: +10 integridad (tope máximo)
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.SetIntegrity(50)    // host: integridad a 50
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.ResetState()        // host: valores de partida nueva
    //   FaroALaDeriva.Lighthouse.LighthouseDebug.SendToClones("Dump")  // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Events, ResetEvents, AddFuel(a), AddOil(a), Consume(a), SetFuel(a), Damage(a), DamageMelee(a),
    //     Repair(a), SetIntegrity(a), ResetState). En un clon las órdenes de host deben rechazarse.
    public static class LighthouseDebug
    {
        private const int MaxLog = 40;

        private static readonly List<string> s_events = new List<string>();
        private static int s_fuelChanged, s_integrityChanged, s_fuelLow, s_litChanged, s_fuelEmpty, s_integrityZero;
        private static int s_hostFuelEmpty, s_hostRelit, s_hostIntegrityZero;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            ResetEvents();
            // LighthouseState vacía sus eventos en SubsystemRegistration, antes de esto.
            // OnFuelChanged llega cada frame de noche: solo se cuenta, no se registra.
            LighthouseState.OnFuelChanged += (o, n) => s_fuelChanged++;
            LighthouseState.OnIntegrityChanged += (o, n) => Record(ref s_integrityChanged, $"OnIntegrityChanged({o:0.##} -> {n:0.##})");
            LighthouseState.OnFuelLow += f => Record(ref s_fuelLow, $"OnFuelLow({f:0.##})");
            LighthouseState.OnLitChanged += l => Record(ref s_litChanged, $"OnLitChanged({l})");
            LighthouseState.OnFuelEmpty += () => Record(ref s_fuelEmpty, "OnFuelEmpty");
            LighthouseState.OnIntegrityZero += () => Record(ref s_integrityZero, "OnIntegrityZero");
            LighthouseState.OnHostFuelEmpty += () => Record(ref s_hostFuelEmpty, "OnHostFuelEmpty");
            LighthouseState.OnHostRelit += () => Record(ref s_hostRelit, "OnHostRelit");
            LighthouseState.OnHostIntegrityZero += s => Record(ref s_hostIntegrityZero, $"OnHostIntegrityZero({s})");
        }

        private static void Record(ref int counter, string text)
        {
            counter++;
            var state = LighthouseState.Instance;
            var tick = state != null && state.Runner != null ? state.Runner.Tick.Raw : -1;
            s_events.Add($"tick {tick} frame {Time.frameCount}: {text}");
            if (s_events.Count > MaxLog)
            {
                s_events.RemoveAt(0);
            }
        }

        public static string Dump()
        {
            var state = LighthouseState.Instance;
            if (state == null || !state.IsReady) return "sin LighthouseState listo";
            var cycle = DayNightCycle.Instance;
            var phase = cycle != null && cycle.IsReady ? $"{cycle.Phase} noche {cycle.NightNumber} x{cycle.Speed:0.##}" : "sin ciclo";
            var tick = state.Runner != null ? state.Runner.Tick.Raw : -1;
            return $"[{Peer(state)}] tick {tick} · {state.Describe()} · " +
                   $"fuel01 {state.Fuel01:0.000} integridad01 {state.Integrity01:0.000} · bajo {state.IsFuelLow} " +
                   $"(umbral {state.Config.LowFuelThreshold:0.##}) · consume {state.IsConsuming} · " +
                   $"{state.FuelPerNight:0.##}/noche ({state.FuelPerNightSecond:0.#####}/s) · " +
                   $"noches {state.NightsOfFuelLeft:0.00} · segundos {state.FuelSecondsLeft:0.0} · " +
                   $"aceite para llenar {state.OilUnitsToFill} · {phase} · " +
                   $"lectura \"{LighthouseDebugReadout.Describe(state)}\" · " +
                   $"actual: {state.CurrentNightReport} · última: {state.LastNightReport}";
        }

        public static string Events()
        {
            var sb = new StringBuilder();
            var state = LighthouseState.Instance;
            sb.Append($"[{(state != null ? Peer(state) : "-")}] FuelChanged={s_fuelChanged} IntegrityChanged={s_integrityChanged} " +
                      $"FuelLow={s_fuelLow} LitChanged={s_litChanged} FuelEmpty={s_fuelEmpty} IntegrityZero={s_integrityZero} " +
                      $"HostFuelEmpty={s_hostFuelEmpty} HostRelit={s_hostRelit} HostIntegrityZero={s_hostIntegrityZero}");
            foreach (var line in s_events)
            {
                sb.Append("\n  ").Append(line);
            }
            return sb.ToString();
        }

        public static string ResetEvents()
        {
            s_events.Clear();
            s_fuelChanged = s_integrityChanged = s_fuelLow = s_litChanged = s_fuelEmpty = s_integrityZero = 0;
            s_hostFuelEmpty = s_hostRelit = s_hostIntegrityZero = 0;
            return "eventos a cero";
        }

        // ---------- Host ----------

        public static string AddFuel(float amount) => Host(s => $"aceptado {s.HostAddFuel(amount):0.##}", $"+{amount} combustible");

        public static string AddOil(int units) =>
            Host(s => $"aceptado {s.HostAddFuel(units * s.FuelPerOilUnit):0.##}", $"{units} Aceite de Luz");

        public static string Consume(float amount) => Host(s => $"gastado {s.HostConsumeFuel(amount):0.##}", $"-{amount} combustible");

        public static string SetFuel(float value) => Host(s => s.HostSetFuel(value) ? "hecho" : "falló", $"combustible = {value}");

        public static string Damage(float amount) =>
            Host(s => $"aplicado {s.HostDamageIntegrity(amount, new DamageSource(DamageKind.Debug)):0.##}", $"-{amount} integridad");

        // Prueba de que un arma de jugador no daña el faro (debe dar "aplicado 0").
        public static string DamageMelee(float amount) =>
            Host(s => $"aplicado {s.HostDamageIntegrity(amount, new DamageSource(DamageKind.Melee)):0.##}", $"-{amount} integridad (Melee)");

        public static string Repair(float amount) => Host(s => $"reparado {s.HostRepair(amount):0.##}", $"+{amount} integridad");

        public static string SetIntegrity(float value) =>
            Host(s => s.HostSetIntegrity(value) ? "hecho" : "falló", $"integridad = {value}");

        public static string ResetState() => Host(s => s.HostResetForNewGame() ? "hecho" : "falló", "partida nueva");

        private static string Host(System.Func<LighthouseState, string> command, string what)
        {
            var state = LighthouseState.Instance;
            if (state == null || !state.IsReady) return "sin LighthouseState listo";
            if (!state.HasStateAuthority) return $"[{Peer(state)}] rechazado ({what}): solo el host cambia el faro";
            var result = command(state);
            return $"[{Peer(state)}] {what}: {result} · {state.Describe()}";
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<LighthouseDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<LighthouseDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new LighthouseDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(LighthouseDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama LighthouseDebugReadout (Update) en el hilo principal.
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
                    case "AddFuel": result = AddFuel(command.A); break;
                    case "AddOil": result = AddOil(Mathf.RoundToInt(command.A)); break;
                    case "Consume": result = Consume(command.A); break;
                    case "SetFuel": result = SetFuel(command.A); break;
                    case "Damage": result = Damage(command.A); break;
                    case "DamageMelee": result = DamageMelee(command.A); break;
                    case "Repair": result = Repair(command.A); break;
                    case "SetIntegrity": result = SetIntegrity(command.A); break;
                    case "ResetState": result = ResetState(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[LighthouseDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del faro enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class LighthouseDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[LighthouseDebug][MPPM] recibido {Command}({A})");
            LighthouseDebug.Enqueue(this);
        }
    }
#endif
}
