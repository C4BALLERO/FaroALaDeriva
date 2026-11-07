using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Inventory
{
    // Herramientas de prueba del inventario. Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Inventory.InventoryDebug.Give(1, 120)        // host: 120 de Madera al jugador local del host
    //   FaroALaDeriva.Inventory.InventoryDebug.Give(2, 30, 2)      // host: 30 de Piedra al jugador con PlayerId 2
    //   FaroALaDeriva.Inventory.InventoryDebug.Remove(1, 70)       // host: todo o nada
    //   FaroALaDeriva.Inventory.InventoryDebug.Clear()             // host
    //   FaroALaDeriva.Inventory.InventoryDebug.Dump()              // cualquier instancia: inventarios que ve
    //   FaroALaDeriva.Inventory.InventoryDebug.Move(0, 6, 10)      // jugador local: pasa por el host (RPC en cliente)
    //   FaroALaDeriva.Inventory.InventoryDebug.Split(0)
    //   FaroALaDeriva.Inventory.InventoryDebug.Select(3)
    //   FaroALaDeriva.Inventory.InventoryDebug.TryModifyOther()    // debe fallar: inventario de otro jugador
    //   FaroALaDeriva.Inventory.InventoryDebug.SendToClones("Move", 0, 6, 10)  // editor MPPM: lo ejecuta cada clon
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class InventoryDebug
    {
        // ---------- Host ----------

        public static string Give(int itemId, int count, int playerId = -1)
        {
            var inventory = Find(playerId);
            if (inventory == null) return NotFound(playerId);
            if (!inventory.HasStateAuthority) return "Give solo en el host";
            var all = inventory.TryAdd((ushort)itemId, count, out var remainder);
            return $"{(all ? "cupo todo" : "no cupo todo")}: añadidos {count - remainder}, sobran {remainder}. " +
                   inventory.Describe();
        }

        public static string Remove(int itemId, int count, int playerId = -1)
        {
            var inventory = Find(playerId);
            if (inventory == null) return NotFound(playerId);
            if (!inventory.HasStateAuthority) return "Remove solo en el host";
            var ok = inventory.TryRemove((ushort)itemId, count);
            return $"{(ok ? "quitado" : "no hay suficiente: sin cambios")}. {inventory.Describe()}";
        }

        public static string Clear(int playerId = -1)
        {
            var inventory = Find(playerId);
            if (inventory == null) return NotFound(playerId);
            if (!inventory.HasStateAuthority) return "Clear solo en el host";
            inventory.Clear();
            return inventory.Describe();
        }

        public static string Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Inventarios: {PlayerInventory.All.Count}");
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory == null || !inventory.IsReady) continue;
                var role = inventory.HasInputAuthority ? "local" : "remoto";
                sb.AppendLine($"  [{role}] {inventory.Describe()}");
            }
            return sb.ToString();
        }

        // ---------- Jugador local (acciones que valida el host) ----------

        public static string Move(int from, int to, int amount = 0)
        {
            var inventory = PlayerInventory.Local;
            if (inventory == null) return NotFound(-1);
            return inventory.RequestMove(from, to, amount) ? $"pedido mover {from}->{to} ({amount})" : "rechazado al pedir";
        }

        public static string Split(int from)
        {
            var inventory = PlayerInventory.Local;
            if (inventory == null) return NotFound(-1);
            return inventory.RequestSplit(from) ? $"pedido partir {from}" : "rechazado al pedir";
        }

        public static string Select(int slot)
        {
            var inventory = PlayerInventory.Local;
            if (inventory == null) return NotFound(-1);
            return inventory.RequestSelectSlot(slot) ? $"pedido seleccionar {slot}" : "rechazado al pedir";
        }

        // Prueba de seguridad: intenta mover ranuras del inventario de OTRO jugador desde esta instancia,
        // por la API pública y llamando a la RPC directamente. El resultado se comprueba con Dump() en el host.
        public static string TryModifyOther(int from = 0, int to = 1)
        {
            PlayerInventory other = null;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory != null && inventory.IsReady && !inventory.HasInputAuthority)
                {
                    other = inventory;
                    break;
                }
            }
            if (other == null) return "no hay inventario de otro jugador en esta instancia";

            var api = other.RequestMove(from, to);
            string rpc;
            try
            {
                var method = typeof(PlayerInventory).GetMethod("RPC_RequestMove", BindingFlags.Instance | BindingFlags.NonPublic);
                method.Invoke(other, new object[] { (byte)from, (byte)to, 0, default(RpcInfo) });
                rpc = "RPC invocada (Fusion decide si se envía)";
            }
            catch (System.Exception e)
            {
                rpc = "RPC lanzó " + (e.InnerException ?? e).GetType().Name;
            }
            return $"otro={other.Object.InputAuthority} RequestMove={api}; {rpc}";
        }

        // ---------- Utilidades ----------

        public static PlayerInventory Find(int playerId)
        {
            if (playerId < 0) return PlayerInventory.Local;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory != null && inventory.IsReady && inventory.Object.InputAuthority.PlayerId == playerId)
                {
                    return inventory;
                }
            }
            return null;
        }

        private static string NotFound(int playerId) =>
            playerId < 0 ? "no hay jugador local con inventario" : $"no hay inventario del jugador {playerId}";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<InventoryDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<InventoryDebugMppmCommand>();

        // Editor principal: manda una orden (Move, Split, Select, Dump, TryModifyOther) al jugador local de cada clon.
        public static string SendToClones(string command, int a = 0, int b = 0, int c = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new InventoryDebugMppmCommand { Command = command, A = a, B = b, C = c });
            return $"enviado a los clones: {command}({a}, {b}, {c})";
        }

        internal static void Enqueue(InventoryDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama PlayerInventoryDebugView (Update del jugador local) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Move": result = Move(command.A, command.B, command.C); break;
                    case "Split": result = Split(command.A); break;
                    case "Select": result = Select(command.A); break;
                    case "Dump": result = Dump(); break;
                    case "TryModifyOther": result = TryModifyOther(command.A, command.B); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[InventoryDebug][MPPM] {command.Command}({command.A}, {command.B}, {command.C}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del inventario enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class InventoryDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A, B, C;

        public override void Execute()
        {
            Debug.Log($"[InventoryDebug][MPPM] recibido {Command}({A}, {B}, {C})");
            InventoryDebug.Enqueue(this);
        }
    }
#endif
}
