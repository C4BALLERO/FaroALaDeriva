using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Herramientas de prueba de las trampas (F4-09). Para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Traps.TrapDebug.List()                 // cualquiera: trampas, casilla, usos, rotas + medidas del host
    //   FaroALaDeriva.Traps.TrapDebug.Give(3)                // host: 3 púas y 3 redes al jugador local (o playerId)
    //   FaroALaDeriva.Traps.TrapDebug.Hold(300)              // dueño: selecciona la ranura con ese item (300 púas, 301 red)
    //   FaroALaDeriva.Traps.TrapDebug.Aim()                  // dueño: casilla apuntada y si vale (previsualización)
    //   FaroALaDeriva.Traps.TrapDebug.Request(4, 0)          // dueño: pide al host (RPC real) la trampa en la mano en (4,0)
    //   FaroALaDeriva.Traps.TrapDebug.GoToCell(4, -1)        // host: pone al jugador (pies) en esa casilla de la cubierta
    //   FaroALaDeriva.Traps.TrapDebug.Cells()                // cualquiera: casillas libres y válidas
    //   FaroALaDeriva.Traps.TrapDebug.HostSpawn(300, 4, 0)   // host: crea la trampa sin pasar por el inventario
    //   FaroALaDeriva.Traps.TrapDebug.ClearAll()             // host: quita todas
    //   FaroALaDeriva.Traps.TrapDebug.SaveRoundTrip()        // host: guarda, quita y restaura (gancho de F4-13)
    //   FaroALaDeriva.Traps.TrapDebug.ResetStats()           // host: pone a cero las medidas
    //   FaroALaDeriva.Traps.TrapDebug.SendToClones("List")   // editor MPPM: lo ejecuta cada clon
    //     (órdenes: List, Aim, Cells, Hold(a = item), Request(a = x, b = z))
    public static class TrapDebug
    {
        public static string List()
        {
            var sb = new StringBuilder();
            var config = Config;
            sb.AppendLine($"Trampas {DeckTrap.ActiveCount}/{(config != null ? config.maxTraps : 0)} en pie (total {DeckTrap.All.Count}) · " +
                          $"host: púas {DeckTrap.HostSpikeHits} pinchazos, {DeckTrap.HostSpikeDamage:F0} de daño, " +
                          $"{DeckTrap.HostSpikeKills} abatidos · red {DeckTrap.HostNetCatches} atrapados · rotas {DeckTrap.HostBroken}");
            foreach (var trap in DeckTrap.All)
            {
                if (trap == null || !trap.IsReady) continue;
                var peer = trap.Runner.IsServer ? "host" : "cliente";
                sb.AppendLine($"  [{peer} tick {trap.Runner.Tick.Raw}] {trap.Data?.DisplayName} casilla {trap.Cell} local {trap.LocalPosition} " +
                              $"usos {trap.UsesLeft}/{trap.UsesMax} desgaste {trap.Wear01:P0} disparos {trap.TriggerCount} " +
                              $"rota={(bool)trap.Broken} modelo={(trap.VisualOnLighthouse ? "en el faro" : "sin colgar")}");
            }
            return sb.ToString();
        }

        public static string Give(int each = 3, int playerId = -1)
        {
            var inventory = FindInventory(playerId);
            var config = Config;
            if (inventory == null) return "sin jugador";
            if (!inventory.HasStateAuthority) return "Give solo en el host";
            if (config == null) return "sin TrapConfig (CombatConfig.traps)";
            var sb = new StringBuilder();
            foreach (var trap in config.traps)
            {
                if (trap == null || trap.item == null) continue;
                var ok = inventory.TryAdd(trap.item, each, out var rest);
                sb.Append($"{trap.DisplayName} +{each - rest}{(ok ? string.Empty : " (no cabe todo)")}; ");
            }
            return $"{inventory.Object.InputAuthority}: {sb}";
        }

        // Dueño: selecciona la ranura de la barra rápida que tiene ese item (si no está en la barra, la primera libre no vale).
        public static string Hold(int itemId)
        {
            var inventory = PlayerInventory.Local;
            if (inventory == null) return "sin jugador local";
            for (var slot = 0; slot < PlayerInventory.HotbarSize; slot++)
            {
                if (inventory.GetSlot(slot).ItemId == itemId)
                {
                    return inventory.RequestSelectSlot(slot) ? $"pedido seleccionar la ranura {slot}" : "rechazado al pedir";
                }
            }
            return $"el item {itemId} no está en la barra rápida";
        }

        public static string Aim()
        {
            var combat = PlayerCombat.Local;
            if (combat == null) return "sin jugador local";
            var preview = combat.TrapPreview;
            if (preview == null) return "sin previsualización (¿CombatConfig.traps?)";
            return $"en la mano: {(combat.SelectedTrap != null ? combat.SelectedTrap.DisplayName : "-")} · casilla {(preview.HasCell ? preview.Cell.ToString() : "-")} · " +
                   $"{TrapPlacement.Describe(preview.Status)} · último resultado: {TrapPlacement.Describe(combat.LastTrapResult)}";
        }

        // Dueño: pide al host (RPC real) la trampa que lleva en la mano en la casilla (x, z).
        public static string Request(int x, int z)
        {
            var combat = PlayerCombat.Local;
            if (combat == null) return "sin jugador local";
            var trap = combat.SelectedTrap;
            if (trap == null) return "no lleva ninguna trampa en la mano (Hold)";
            combat.RequestTrap(trap.ItemId, new Vector2Int(x, z));
            return $"pedido {trap.DisplayName} en ({x},{z}); mira Aim() o List()";
        }

        // Host: pone los pies del jugador en el centro de la casilla (x, z) de la cubierta, mirando hacia fuera.
        public static string GoToCell(int x, int z, int playerId = -1)
        {
            var inventory = FindInventory(playerId);
            var config = Config;
            var faro = TrapContacts.Lighthouse;
            if (inventory == null) return "sin jugador";
            if (!inventory.HasStateAuthority) return "GoToCell solo en el host";
            if (config == null || faro == null) return "sin TrapConfig o faro";
            var gatherer = inventory.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            var pose = faro.EvaluatePoseAtTick(faro.Runner.Tick);
            var cell = new Vector2Int(x, z);
            var feet = pose.position + pose.rotation * (TrapPlacement.CellToLocal(config, cell) + Vector3.up * 0.1f);
            gatherer.DebugTeleport(feet, pose.rotation * TrapPlacement.CellRotation(config, cell));
            return $"{inventory.Object.InputAuthority} -> casilla {cell} pies ({feet.x:F2},{feet.y:F2},{feet.z:F2})";
        }

        public static string Cells()
        {
            var config = Config;
            if (config == null) return "sin TrapConfig";
            var sb = new StringBuilder();
            var free = 0;
            for (var z = TrapPlacement.MaxCellIndex; z >= -TrapPlacement.MaxCellIndex; z--)
            {
                for (var x = -TrapPlacement.MaxCellIndex; x <= TrapPlacement.MaxCellIndex; x++)
                {
                    var result = TrapPlacement.CheckCell(config, new Vector2Int(x, z), LighthouseFloors.CurrentFloors);
                    if (result == TrapPlaceResult.Ok || result == TrapPlaceResult.LimitReached)
                    {
                        free++;
                        sb.Append($"({x},{z}) ");
                    }
                }
            }
            return $"{free} casillas válidas libres: {sb}";
        }

        public static string HostSpawn(int itemId, int x, int z)
        {
            var config = Config;
            var runner = Runner;
            if (config == null || runner == null) return "sin TrapConfig o runner";
            if (!runner.IsServer) return "HostSpawn solo en el host";
            var trap = config.GetTrap((ushort)itemId);
            if (trap == null) return $"el item {itemId} no es una trampa";
            var cell = new Vector2Int(x, z);
            var check = TrapPlacement.CheckCell(config, cell, LighthouseFloors.CurrentFloors);
            if (check != TrapPlaceResult.Ok) return $"casilla {cell}: {TrapPlacement.Describe(check)}";
            var spawned = DeckTrap.HostSpawn(runner, config, trap, cell);
            return spawned != null ? $"{trap.DisplayName} en {cell}" : "no se pudo crear";
        }

        public static string ClearAll()
        {
            var runner = Runner;
            if (runner == null || !runner.IsServer) return "ClearAll solo en el host";
            var count = 0;
            foreach (var trap in new List<DeckTrap>(DeckTrap.All))
            {
                if (trap != null) { trap.HostRemove(); count++; }
            }
            return $"{count} trampas quitadas";
        }

        public static string SaveRoundTrip()
        {
            var runner = Runner;
            var config = Config;
            if (runner == null || !runner.IsServer || config == null) return "SaveRoundTrip solo en el host";
            var saved = new List<TrapSaveEntry>();
            DeckTrap.CaptureSave(saved);
            var restored = DeckTrap.HostRestore(runner, config, saved);
            return $"guardadas {saved.Count} ({string.Join("; ", saved)}) · restauradas {restored} (se ven en el siguiente tick)";
        }

        public static string ResetStats()
        {
            DeckTrap.ResetHostStats();
            return "medidas de las trampas a cero";
        }

        // ---------- Utilidades ----------

        private static TrapConfig Config
        {
            get
            {
                var combat = PlayerCombat.Local;
                if (combat != null && combat.Config != null && combat.Config.traps != null) return combat.Config.traps;
                foreach (var trap in DeckTrap.All)
                {
                    if (trap != null && trap.Config != null) return trap.Config;
                }
                return null;
            }
        }

        private static NetworkRunner Runner
        {
            get
            {
                var inventory = PlayerInventory.Local;
                if (inventory != null && inventory.Runner != null) return inventory.Runner;
                var faro = TrapContacts.Lighthouse;
                return faro != null ? faro.Runner : null;
            }
        }

        private static PlayerInventory FindInventory(int playerId)
        {
            if (playerId < 0) return PlayerInventory.Local;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory != null && inventory.IsReady && inventory.Object.InputAuthority.PlayerId == playerId) return inventory;
            }
            return null;
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<TrapDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<TrapDebugMppmCommand>();

        public static string SendToClones(string command, int a = 0, int b = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new TrapDebugMppmCommand { Command = command, A = a, B = b });
            return $"enviado a los clones: {command}({a}, {b})";
        }

        internal static void Enqueue(TrapDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama TrapPlacementPreview (LateUpdate del jugador local) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "List": result = List(); break;
                    case "Aim": result = Aim(); break;
                    case "Cells": result = Cells(); break;
                    case "Hold": result = Hold(command.A); break;
                    case "Request": result = Request(command.A, command.B); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[TrapDebug][MPPM] {command.Command}({command.A}, {command.B}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de las trampas enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class TrapDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A;
        public int B;

        public override void Execute()
        {
            Debug.Log($"[TrapDebug][MPPM] recibido {Command}({A}, {B})");
            TrapDebug.Enqueue(this);
        }
    }
#endif
}
