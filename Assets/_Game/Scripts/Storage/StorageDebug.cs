using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Inventory;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Storage
{
    // Herramientas de prueba del cofre compartido (F2-09). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Storage.StorageDebug.Dump()                  // cualquier instancia: cofre, usuarios, distancias e inventarios
    //   FaroALaDeriva.Storage.StorageDebug.Fill(1, 30)             // host: 30 de Madera (id 1) al cofre
    //   FaroALaDeriva.Storage.StorageDebug.Clear()                 // host: vacía el cofre
    //   FaroALaDeriva.Storage.StorageDebug.Deposit(6)              // jugador local: ranura 6 del inventario al cofre (RPC en cliente)
    //   FaroALaDeriva.Storage.StorageDebug.Deposit(6, 10)          // solo 10 unidades
    //   FaroALaDeriva.Storage.StorageDebug.Withdraw(0)             // jugador local: ranura 0 del cofre al inventario
    //   FaroALaDeriva.Storage.StorageDebug.DepositResources()      // jugador local: todos los recursos al cofre
    //   FaroALaDeriva.Storage.StorageDebug.Deposit(6, 0, 2)        // como el jugador 2 (debe fallar si no es el local)
    //   FaroALaDeriva.Storage.StorageDebug.TryForOther(6)          // debe fallar: depositar desde el inventario de otro (API y RPC)
    //   FaroALaDeriva.Storage.StorageDebug.Race(0)                 // host: todos los jugadores sacan la ranura 0 en el mismo tick
    //   FaroALaDeriva.Storage.StorageDebug.GoToChest()             // host: pone al jugador local delante del cofre
    //   FaroALaDeriva.Storage.StorageDebug.GoToChest(2, 6)         // host: jugador 2 a 6 m del cofre (fuera de alcance)
    //   FaroALaDeriva.Storage.StorageDebug.Open()                  // jugador local: abre la ventana (sin E)
    //   FaroALaDeriva.Storage.StorageDebug.Panel()                 // jugador local: cofre abierto, foco, cursor
    //   FaroALaDeriva.Storage.StorageDebug.Last()                  // jugador local: último resultado
    //   FaroALaDeriva.Storage.StorageDebug.SendToClones("Withdraw", 0)  // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Deposit, Withdraw, DepositResources, DepositAs, TryForOther, Open, Close, PressInteract, Panel,
    //      Last, Dump, Leave)
    //   FaroALaDeriva.Storage.StorageDebug.SendToClones("Leave")      // el clon sale de la partida (prueba de entrar tarde)
    //   FaroALaDeriva.Storage.StorageDebug.RejoinClones()             // editor principal: el clon vuelve a entrar en la sala
    // E y Alma: CraftingDebug.PressInteract() y CraftingDebug.Kill(playerId).
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia. Se usa el primer cofre (piso 1).
    public static class StorageDebug
    {
        public static SharedChest Chest => SharedChest.All.Count > 0 ? SharedChest.All[0] : null;

        public static string Dump()
        {
            var chest = Chest;
            if (chest == null) return "no hay cofre spawneado";
            var sb = new StringBuilder();
            var p = chest.InteractPoint;
            sb.AppendLine($"[{Peer(chest)}] {chest.Describe()} usuarios={chest.UserCount} punto=({p.x:F2},{p.y:F2},{p.z:F2}) " +
                          $"alcance {chest.InteractRange:F1}");
            foreach (var storage in PlayerStorage.All)
            {
                if (storage == null || !storage.IsReady) continue;
                sb.AppendLine($"  {storage.Object.InputAuthority}: a {storage.DistanceTo(chest):F2} m, " +
                              $"abierto(host)={(storage.OpenChestId == chest.Id)}" +
                              (storage.HasInputAuthority ? $", abierto(local)={(storage.OpenChest == chest)}" : string.Empty) +
                              $" | {storage.Inventory.Describe()}");
            }
            return sb.ToString();
        }

        // ---------- Host ----------

        public static string Fill(int itemId, int count)
        {
            var chest = Chest;
            if (chest == null) return "no hay cofre";
            if (!chest.HasStateAuthority) return "Fill solo en el host";
            var all = chest.TryAdd((ushort)itemId, count, out var remainder);
            return $"{(all ? "cupo todo" : "no cupo todo")}: añadidos {count - remainder}, sobran {remainder}. {chest.Describe()}";
        }

        public static string Clear()
        {
            var chest = Chest;
            if (chest == null) return "no hay cofre";
            if (!chest.HasStateAuthority) return "Clear solo en el host";
            chest.Clear();
            return chest.Describe();
        }

        // Todos los jugadores piden sacar la misma ranura en la misma llamada (mismo tick del host), uno detrás de otro.
        public static string Race(int chestSlot)
        {
            var chest = Chest;
            if (chest == null) return "no hay cofre";
            if (!chest.HasStateAuthority) return "Race solo en el host";
            var before = chest.GetSlot(chestSlot);
            var sb = new StringBuilder($"tick {chest.Runner.Tick.Raw}, ranura {chestSlot} antes: {before}. ");
            foreach (var storage in PlayerStorage.All)
            {
                if (storage == null || !storage.IsReady) continue;
                var result = storage.DebugHostApply(StorageAction.Withdraw, chest, chestSlot, 0);
                sb.Append($"{storage.Object.InputAuthority} -> {result}; ");
            }
            sb.Append($"tick {chest.Runner.Tick.Raw}. {chest.Describe()}");
            return sb.ToString();
        }

        // Pone al jugador delante del cofre, mirándolo, a 'distance' m del punto de interacción (en el plano).
        public static string GoToChest(int playerId = -1, float distance = 0.6f)
        {
            var storage = Find(playerId);
            if (storage == null) return NotFound(playerId);
            if (!storage.HasStateAuthority) return "GoToChest solo en el host";
            var chest = Chest;
            if (chest == null) return "no hay cofre";
            var gatherer = storage.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            var front = chest.transform.forward;
            front.y = 0f;
            front.Normalize();
            var point = chest.InteractPoint;
            var feet = new Vector3(point.x, chest.transform.position.y + 0.1f, point.z) + front * distance;
            gatherer.DebugTeleport(feet, Quaternion.LookRotation(-front));
            return $"{storage.Object.InputAuthority} -> pies ({feet.x:F2},{feet.y:F2},{feet.z:F2}) delante de {chest.DisplayName}";
        }

        // ---------- Jugador local (lo valida el host) ----------

        public static string Deposit(int inventorySlot, int amount = 0, int playerId = -1) =>
            Request(StorageAction.Deposit, inventorySlot, amount, playerId);

        public static string Withdraw(int chestSlot, int amount = 0, int playerId = -1) =>
            Request(StorageAction.Withdraw, chestSlot, amount, playerId);

        public static string DepositResources(int playerId = -1) =>
            Request(StorageAction.DepositResources, 0, 0, playerId);

        private static string Request(StorageAction action, int slot, int amount, int playerId)
        {
            var storage = Find(playerId);
            if (storage == null) return NotFound(playerId);
            var chest = Chest;
            if (chest == null) return "no hay cofre";
            bool sent;
            switch (action)
            {
                case StorageAction.Deposit: sent = storage.RequestDeposit(chest, slot, amount); break;
                case StorageAction.Withdraw: sent = storage.RequestWithdraw(chest, slot, amount); break;
                default: sent = storage.RequestDepositResources(chest); break;
            }
            return sent ? $"pedido {action} ranura {slot} x{(amount <= 0 ? "todo" : amount.ToString())} como {storage.Object.InputAuthority}"
                        : $"rechazado al pedir: {storage.Object.InputAuthority} no es el jugador local (o cofre/ranura inválidos)";
        }

        // Prueba de seguridad: intenta depositar con el PlayerStorage de OTRO jugador por la API pública y llamando a la
        // RPC directamente. El resultado se comprueba con Dump() en el host.
        public static string TryForOther(int inventorySlot)
        {
            PlayerStorage other = null;
            foreach (var storage in PlayerStorage.All)
            {
                if (storage != null && storage.IsReady && !storage.HasInputAuthority)
                {
                    other = storage;
                    break;
                }
            }
            if (other == null) return "no hay otro jugador en esta instancia";
            var chest = Chest;
            if (chest == null) return "no hay cofre";
            var api = other.RequestDeposit(chest, inventorySlot);
            string rpc;
            try
            {
                var method = typeof(PlayerStorage).GetMethod("RPC_Request", BindingFlags.Instance | BindingFlags.NonPublic);
                method.Invoke(other, new object[] { (byte)StorageAction.Deposit, chest.Id, (byte)inventorySlot, 0, default(RpcInfo) });
                rpc = "RPC invocada (Fusion decide si se envía)";
            }
            catch (System.Exception e)
            {
                rpc = "RPC lanzó " + (e.InnerException ?? e).GetType().Name;
            }
            return $"otro={other.Object.InputAuthority} RequestDeposit={api}; {rpc}";
        }

        public static string Open()
        {
            var storage = PlayerStorage.Local;
            if (storage == null) return NotFound(-1);
            var chest = Chest;
            if (chest == null) return "no hay cofre";
            storage.OpenChestLocal(chest);
            return Panel();
        }

        public static string Close()
        {
            var storage = PlayerStorage.Local;
            if (storage == null) return NotFound(-1);
            storage.CloseChestLocal();
            return Panel();
        }

        public static string Panel()
        {
            var storage = PlayerStorage.Local;
            if (storage == null) return NotFound(-1);
            var interactor = storage.GetComponent<Interaction.PlayerInteractor>();
            var target = interactor != null ? interactor.LocalTarget : null;
            var focus = interactor != null ? interactor.LocalFocus : null;
            return $"[{Peer(storage)}] cofre abierto={(storage.OpenChest != null ? storage.OpenChest.DisplayName : "-")} " +
                   $"aviso={(target != null ? target.InteractPrompt : "-")} foco={(focus != null ? focus.InteractPrompt : "-")} " +
                   $"cursorLibre={Cameras.UiCursor.IsFree} lockState={Cursor.lockState}";
        }

        public static string Last()
        {
            var storage = PlayerStorage.Local;
            if (storage == null) return NotFound(-1);
            return $"[{Peer(storage)}] último resultado: {(storage.HasNotice ? storage.LastNotice.ToString() : "-")}. " +
                   storage.Inventory.Describe();
        }

        // ---------- Utilidades ----------

        public static PlayerStorage Find(int playerId)
        {
            if (playerId < 0) return PlayerStorage.Local;
            foreach (var storage in PlayerStorage.All)
            {
                if (storage != null && storage.IsReady && storage.Object.InputAuthority.PlayerId == playerId)
                {
                    return storage;
                }
            }
            return null;
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

        private static string NotFound(int playerId) =>
            playerId < 0 ? "no hay jugador local con PlayerStorage" : $"no hay jugador {playerId}";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<StorageDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<StorageDebugMppmCommand>();

        // Editor principal: manda una orden al jugador local de cada clon. Deposit/Withdraw(a = ranura, b = cantidad);
        // DepositAs(a = ranura, b = playerId); TryForOther(a = ranura).
        public static string SendToClones(string command, int a = 0, int b = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new StorageDebugMppmCommand { Command = command, A = a, B = b });
            return $"enviado a los clones: {command}({a}, {b})";
        }

        // Editor principal: vuelve a mandar el código de la sala; los clones sin partida entran solos (NetworkLauncher).
        public static string RejoinClones()
        {
            var launcher = Network.NetworkLauncher.Instance;
            if (launcher == null || string.IsNullOrEmpty(launcher.SessionCode)) return "sin sala";
            Network.MppmJoinSessionCommand.Broadcast(launcher.SessionCode);
            return "código reenviado: " + launcher.SessionCode;
        }

        internal static void Enqueue(StorageDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama PlayerStorageDebugView (Update del jugador local) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Deposit": result = Deposit(command.A, command.B); break;
                    case "Withdraw": result = Withdraw(command.A, command.B); break;
                    case "DepositResources": result = DepositResources(); break;
                    case "DepositAs": result = Deposit(command.A, 0, command.B); break;
                    case "TryForOther": result = TryForOther(command.A); break;
                    case "Open": result = Open(); break;
                    case "Close": result = Close(); break;
                    case "PressInteract": result = CraftingDebug.PressInteract(); break;
                    case "Panel": result = Panel(); break;
                    case "Last": result = Last(); break;
                    case "Dump": result = Dump(); break;
                    case "Leave":
                        if (Network.NetworkLauncher.Instance != null) Network.NetworkLauncher.Instance.LeaveGame();
                        result = "saliendo de la partida";
                        break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[StorageDebug][MPPM] {command.Command}({command.A}, {command.B}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del cofre enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class StorageDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A;
        public int B;

        public override void Execute()
        {
            Debug.Log($"[StorageDebug][MPPM] recibido {Command}({A}, {B})");
            StorageDebug.Enqueue(this);
        }
    }
#endif
}
