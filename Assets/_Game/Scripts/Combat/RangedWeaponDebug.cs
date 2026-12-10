using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Herramientas de prueba de las armas a distancia (F4-10). Para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Combat.RangedWeaponDebug.Give(4, 6)          // host: 4 bengalas, ballesta y 6 de Aceite al jugador local (o playerId)
    //   FaroALaDeriva.Combat.RangedWeaponDebug.Hold(200)           // dueño: selecciona la ranura con ese item (200 bengala, 154 ballesta)
    //   FaroALaDeriva.Combat.RangedWeaponDebug.YawToNearest()      // cualquiera: yaw del jugador local al eco vivo más cercano
    //   FaroALaDeriva.Combat.RangedWeaponDebug.HostUse(-1f)        // host: usa el arma a distancia de la mano hacia ese yaw
    //                                                              //       (-1 = hacia el eco más cercano) sin pasar por el input
    //   FaroALaDeriva.Combat.RangedWeaponDebug.Request(-1f)        // dueño: lo mismo, pidiéndolo al host por RPC (también en clones)
    //   FaroALaDeriva.Combat.CombatDebug.Press()                   // dueño: clic real por el input de red (yaw de la cámara)
    //   FaroALaDeriva.Combat.RangedWeaponDebug.List()              // cualquiera: bengalas, virotes, luces y medidas del host
    //   FaroALaDeriva.Combat.RangedWeaponDebug.ResetStats()        // host: medidas a cero
    //   FaroALaDeriva.Combat.RangedWeaponDebug.SendToClones("Request", -1)  // editor MPPM: lo ejecuta cada clon
    //     (órdenes: List, Hold(a = item), Request(a = yaw; -1 = eco más cercano), Press)
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class RangedWeaponDebug
    {
        public static string Give(int flares = 4, int oil = 6, bool crossbow = true, int playerId = -1)
        {
            var combat = Find(playerId);
            if (combat == null) return "sin jugador";
            if (!combat.HasStateAuthority) return "Give solo en el host";
            var config = combat.Config;
            var inventory = combat.GetComponent<PlayerInventory>();
            var sb = new StringBuilder($"{combat.Object.InputAuthority}: ");
            var flare = config.flares.Length > 0 ? config.flares[0] : null;
            if (flare != null && flare.item != null && flares > 0)
            {
                inventory.TryAdd(flare.item, flares, out var rest);
                sb.Append($"{flare.DisplayName} +{flares - rest}; ");
            }
            var bow = config.crossbows.Length > 0 ? config.crossbows[0] : null;
            if (bow != null && crossbow)
            {
                sb.Append($"{bow.DisplayName} {(combat.GiveWeapon(bow, -1) ? "dada" : "ya la tiene o no cabe")}; ");
            }
            var fuel = bow != null ? bow.fuelItem : null;
            if (fuel != null && oil > 0)
            {
                inventory.TryAdd(fuel, oil, out var rest);
                sb.Append($"{fuel.DisplayName} +{oil - rest} (total {inventory.Count(fuel)})");
            }
            return sb.ToString();
        }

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

        // Yaw (grados) desde el jugador hasta el eco vivo más cercano (NaN si no hay).
        public static float NearestEnemyYaw(PlayerCombat combat)
        {
            if (combat == null) return float.NaN;
            var feet = combat.transform.position;
            EnemyBrain best = null;
            var bestDistance = float.MaxValue;
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain == null || !brain.CanReceiveDamage) continue;
                var d = Vector3.Distance(feet, brain.transform.position);
                if (d < bestDistance) { bestDistance = d; best = brain; }
            }
            if (best == null) return float.NaN;
            var to = best.transform.position - feet;
            return Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        public static string YawToNearest()
        {
            var yaw = NearestEnemyYaw(PlayerCombat.Local);
            return float.IsNaN(yaw) ? "sin ecos" : $"yaw {yaw:F1}";
        }

        // Host: usa el arma a distancia de la mano (yaw < 0 = hacia el eco más cercano).
        public static string HostUse(float yaw = -1f, int playerId = -1)
        {
            var combat = Find(playerId);
            if (combat == null) return "sin jugador";
            if (!combat.HasStateAuthority) return "HostUse solo en el host (en un clon usa Request)";
            if (yaw < 0f) yaw = NearestEnemyYaw(combat);
            if (float.IsNaN(yaw)) yaw = combat.transform.eulerAngles.y;
            var flare = combat.SelectedFlare;
            var bow = combat.SelectedCrossbow;
            if (flare != null) return $"bengala hacia {yaw:F0}: {(combat.HostThrowFlare(flare, yaw) ? "lanzada" : "no (cadencia, límite o sin unidades)")}";
            if (bow != null) return $"ballesta hacia {yaw:F0}: {(combat.HostFireCrossbow(bow, yaw) ? $"disparo ({combat.LastNotice})" : "no (cadencia o sin Aceite)")}";
            return "no lleva bengala ni ballesta en la mano (Hold)";
        }

        // Dueño: pide al host (RPC) usar el arma a distancia de la mano (yaw < 0 = hacia el eco más cercano).
        public static string Request(float yaw = -1f)
        {
            var combat = PlayerCombat.Local;
            if (combat == null) return "sin jugador local";
            if (yaw < 0f) yaw = NearestEnemyYaw(combat);
            if (float.IsNaN(yaw)) yaw = combat.transform.eulerAngles.y;
            combat.DebugRequestRanged(yaw);
            return $"pedido al host usar el arma de la mano hacia {yaw:F0}";
        }

        public static string List()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"luces={LightBeamQuery.Count} · bengalas {ThrownFlare.ActiveCount} activas (total {ThrownFlare.All.Count}) · " +
                          $"host: lanzadas {ThrownFlare.HostThrown}, encendidas {ThrownFlare.HostIgnited}, quemaduras {ThrownFlare.HostHits} " +
                          $"({ThrownFlare.HostDamage:F0} de daño), aturdidos {ThrownFlare.HostStuns}, abatidos {ThrownFlare.HostKills} · " +
                          $"virotes {PlayerCombat.HostShots} ({PlayerCombat.HostShotHits} aciertos, {PlayerCombat.HostShotDamage:F0} de daño, " +
                          $"{PlayerCombat.HostShotKills} abatidos, {PlayerCombat.HostShotOilUsed} de Aceite)");
            foreach (var flare in ThrownFlare.All)
            {
                if (flare == null || !flare.IsReady) continue;
                var peer = flare.Runner.IsServer ? "host" : "cliente";
                var p = flare.transform.position;
                sb.AppendLine($"  [{peer} tick {flare.Runner.Tick.Raw}] {flare.name} lanzada {flare.ThrowTick} caída={(bool)flare.Landed}@{flare.LandTick} " +
                              $"{(flare.OnSea ? "mar" : flare.PlatformId.IsValid ? "plataforma" : "suelo")} encendida@{flare.IgniteTick} " +
                              $"ardiendo={flare.IsBurning} pos=({p.x:F1},{p.y:F2},{p.z:F1})");
            }
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory == null || !inventory.IsReady) continue;
                var combat = inventory.GetComponent<PlayerCombat>();
                if (combat == null || combat.Config == null) continue;
                var peer = combat.Runner.IsServer ? "host" : "cliente";
                var bow = combat.Config.crossbows.Length > 0 ? combat.Config.crossbows[0] : null;
                var flare = combat.Config.flares.Length > 0 ? combat.Config.flares[0] : null;
                sb.AppendLine($"  [{peer}] {combat.Object.InputAuthority} mano={inventory.SelectedStack} usos={combat.RangedCount} " +
                              $"virotes={combat.CrossbowShots} aceite={(bow != null && bow.fuelItem != null ? inventory.Count(bow.fuelItem) : -1)} " +
                              $"bengalas={(flare != null ? inventory.Count(flare.ItemId) : -1)} aviso={combat.LastRangedNotice} último={combat.LastNotice}");
            }
            sb.Append(EnemyDebug.List());
            return sb.ToString();
        }

        public static string ResetStats()
        {
            PlayerCombat.ResetRangedHostStats();
            return "medidas de las armas a distancia a cero";
        }

        private static PlayerCombat Find(int playerId)
        {
            if (playerId < 0) return PlayerCombat.Local;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory != null && inventory.IsReady && inventory.Object.InputAuthority.PlayerId == playerId)
                {
                    return inventory.GetComponent<PlayerCombat>();
                }
            }
            return null;
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<RangedDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<RangedDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new RangedDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(RangedDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama PlayerCombat.Render del jugador local, en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "List": result = List(); break;
                    case "Hold": result = Hold((int)command.A); break;
                    case "Request": result = Request(command.A); break;
                    case "Press": result = CombatDebug.Press(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[RangedDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de las armas a distancia enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class RangedDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[RangedDebug][MPPM] recibido {Command}({A})");
            RangedWeaponDebug.Enqueue(this);
        }
    }
#endif
}
