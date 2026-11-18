using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Herramientas de prueba de la lámpara de aceite (F2-14). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Lighthouse.OilLampDebug.Dump()                // cualquiera: lámpara, faro, aceite del jugador local
    //   FaroALaDeriva.Lighthouse.OilLampDebug.Prepare(7, 80)        // host: el jugador local con 7 de aceite y faro a 80
    //   FaroALaDeriva.Lighthouse.OilLampDebug.Prepare(3, 50, 2)     // host: lo mismo para el jugador con PlayerId 2
    //   FaroALaDeriva.Lighthouse.OilLampDebug.GoToLamp()            // host: pone al jugador delante de la lámpara
    //   FaroALaDeriva.Lighthouse.OilLampDebug.GoToLamp(2, 6)        // host: jugador 2 a 6 m (demasiado lejos)
    //   FaroALaDeriva.Lighthouse.OilLampDebug.LoadAsPlayer()        // host: carga como si ese jugador pulsara E (sin
    //                                                               //   mirar el frente; el resto de reglas, igual)
    //   FaroALaDeriva.Lighthouse.OilLampDebug.Race()                // host: todos los jugadores cargan en la misma llamada
    //   FaroALaDeriva.Lighthouse.OilLampDebug.PressInteract()       // jugador local: E por el input de red real
    //   FaroALaDeriva.Lighthouse.OilLampDebug.Last()                // jugador local: último aviso recibido del host
    //   FaroALaDeriva.Lighthouse.OilLampDebug.SendToClones("PressInteract")  // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Last, PressInteract, LoadAsPlayer(a), Race, Prepare(a, b), GoToLamp(a, b)). En un clon las
    //     órdenes de host deben rechazarse.
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class OilLampDebug
    {
        public static string Dump()
        {
            var lamp = OilLamp.Main;
            if (lamp == null || !lamp.IsReady) return "no hay lámpara lista";
            var state = LighthouseState.Instance;
            var inventory = PlayerInventory.Local;
            var oil = inventory != null && inventory.IsReady ? inventory.Count(lamp.OilItemId) : -1;
            var interactor = PlayerInteractor.Local;
            var target = interactor != null ? interactor.LocalTarget : null;
            var distance = interactor != null ? interactor.DistanceTo(lamp) : -1f;
            return $"[{Peer(lamp)}] tick {lamp.Runner.Tick.Raw} · {lamp.Describe()} · " +
                   $"{(state != null ? state.Describe() : "sin faro")} · aceite local {oil} · " +
                   $"distancia local {distance:F2} m (alcance {lamp.InteractRange:0.##}, host {lamp.HostRange:0.##}) · " +
                   $"aviso local \"{(target != null ? target.InteractPrompt : "-")}\" · " +
                   $"último aviso {(OilLamp.HasLocalNotice ? OilLamp.LastLocalNotice.ToString() : "-")}";
        }

        public static string Last() =>
            OilLamp.HasLocalNotice ? $"último aviso: {OilLamp.LastLocalNotice}" : "sin avisos de la lámpara";

        // Jugador local: una pulsación de E por el input de red (la valida el host como una pulsación real).
        public static string PressInteract()
        {
            var interactor = PlayerInteractor.Local;
            if (interactor == null) return "no hay jugador local";
            var input = interactor.GetComponent<PlayerInputProvider>();
            if (input == null) return "sin PlayerInputProvider";
            input.DebugQueueInteract();
            return $"[{Peer(interactor)}] E encolada (objetivo ahora: " +
                   $"{(interactor.LocalTarget != null ? interactor.LocalTarget.InteractPrompt : "-")})";
        }

        // ---------- Host ----------

        // Deja al jugador con exactamente 'oil' unidades de Aceite de Luz y el faro con 'fuel' de combustible (< 0 = no tocar).
        public static string Prepare(int oil, float fuel = -1f, int playerId = -1)
        {
            var lamp = OilLamp.Main;
            if (lamp == null || !lamp.IsReady) return "no hay lámpara lista";
            var inventory = InventoryDebug.Find(playerId);
            if (inventory == null) return NotFound(playerId);
            if (!inventory.HasStateAuthority) return "Prepare solo en el host";
            var id = lamp.OilItemId;
            inventory.TryRemove(id, inventory.Count(id));
            if (oil > 0) inventory.TryAdd(id, oil, out _);
            var state = LighthouseState.Instance;
            if (fuel >= 0f && state != null) state.HostSetFuel(fuel);
            return $"{inventory.Object.InputAuthority}: aceite {inventory.Count(id)} · " +
                   $"{(state != null ? state.Describe() : "sin faro")} · cabe {(state != null ? state.OilUnitsToFill : 0)}";
        }

        public static string LoadAsPlayer(int playerId = -1)
        {
            var lamp = OilLamp.Main;
            if (lamp == null || !lamp.IsReady) return "no hay lámpara lista";
            if (!lamp.HasStateAuthority) return $"[{Peer(lamp)}] rechazado: solo el host carga la lámpara";
            var interactor = FindInteractor(playerId);
            if (interactor == null) return NotFound(playerId);
            var inventory = interactor.GetComponent<PlayerInventory>();
            var before = inventory.Count(lamp.OilItemId);
            var result = lamp.HostLoad(interactor);
            var state = LighthouseState.Instance;
            return $"{interactor.Object.InputAuthority} -> {result}: aceite {before} -> {inventory.Count(lamp.OilItemId)} · " +
                   $"{(state != null ? state.Describe() : "sin faro")}";
        }

        // Todos los jugadores cargan en la misma llamada (mismo tick del host), uno detrás de otro.
        public static string Race()
        {
            var lamp = OilLamp.Main;
            if (lamp == null || !lamp.IsReady) return "no hay lámpara lista";
            if (!lamp.HasStateAuthority) return $"[{Peer(lamp)}] rechazado: solo el host carga la lámpara";
            var state = LighthouseState.Instance;
            var sb = new StringBuilder($"tick {lamp.Runner.Tick.Raw}, antes: {state.Describe()}, cabe {state.OilUnitsToFill}. ");
            var totalBefore = 0;
            var totalAfter = 0;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory == null || !inventory.IsReady) continue;
                var interactor = inventory.GetComponent<PlayerInteractor>();
                if (interactor == null) continue;
                var before = inventory.Count(lamp.OilItemId);
                var result = lamp.HostLoad(interactor);
                var after = inventory.Count(lamp.OilItemId);
                totalBefore += before;
                totalAfter += after;
                sb.Append($"{inventory.Object.InputAuthority}: {result} aceite {before}->{after}; ");
            }
            sb.Append($"tick {lamp.Runner.Tick.Raw}. Después: {state.Describe()}. Aceite gastado {totalBefore - totalAfter}.");
            return sb.ToString();
        }

        // Pone al jugador delante de la lámpara, mirándola, a 'distance' m del punto de interacción (en el plano).
        public static string GoToLamp(int playerId = -1, float distance = 0.6f)
        {
            var lamp = OilLamp.Main;
            if (lamp == null || !lamp.IsReady) return "no hay lámpara lista";
            var interactor = FindInteractor(playerId);
            if (interactor == null) return NotFound(playerId);
            if (!interactor.HasStateAuthority) return "GoToLamp solo en el host";
            var gatherer = interactor.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            var front = lamp.transform.forward;
            front.y = 0f;
            front.Normalize();
            var point = lamp.InteractPoint;
            var feet = new Vector3(point.x, lamp.transform.position.y + 0.1f, point.z) + front * distance;
            gatherer.DebugTeleport(feet, Quaternion.LookRotation(-front));
            return $"{interactor.Object.InputAuthority} -> pies ({feet.x:F2},{feet.y:F2},{feet.z:F2}) delante de la lámpara";
        }

        // ---------- Utilidades ----------

        private static PlayerInteractor FindInteractor(int playerId)
        {
            var inventory = InventoryDebug.Find(playerId);
            return inventory != null ? inventory.GetComponent<PlayerInteractor>() : null;
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

        private static string NotFound(int playerId) =>
            playerId < 0 ? "no hay jugador local" : $"no hay jugador {playerId}";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<OilLampDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<OilLampDebugMppmCommand>();

        public static string SendToClones(string command, float a = -1f, float b = -1f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new OilLampDebugMppmCommand { Command = command, A = a, B = b });
            return $"enviado a los clones: {command}({a}, {b})";
        }

        internal static void Enqueue(OilLampDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama OilLamp (Update, solo editor) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                var a = Mathf.RoundToInt(command.A);
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Last": result = Last(); break;
                    case "PressInteract": result = PressInteract(); break;
                    case "LoadAsPlayer": result = LoadAsPlayer(a); break;
                    case "Race": result = Race(); break;
                    case "Prepare": result = Prepare(a, command.B); break;
                    case "GoToLamp": result = GoToLamp(a, command.B < 0f ? 0.6f : command.B); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[OilLampDebug][MPPM] {command.Command}({command.A}, {command.B}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de la lámpara enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class OilLampDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A, B;

        public override void Execute()
        {
            Debug.Log($"[OilLampDebug][MPPM] recibido {Command}({A}, {B})");
            OilLampDebug.Enqueue(this);
        }
    }
#endif
}
