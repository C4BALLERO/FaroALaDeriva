using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Herramientas de prueba del combate (F3-07). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Combat.CombatDebug.Dump()                    // cualquier instancia: armas, golpes, ecos
    //   FaroALaDeriva.Combat.CombatDebug.GiveWeapons()             // host: remo-garrote y arpón al jugador local
    //   FaroALaDeriva.Combat.CombatDebug.GiveWeapons(2)            // host: al jugador con PlayerId 2
    //   FaroALaDeriva.Combat.CombatDebug.Select(1)                 // jugador local: ranura 1 (tecla 2)
    //   FaroALaDeriva.Combat.CombatDebug.Press()                   // jugador local: clic por el input de red real
    //   FaroALaDeriva.Combat.CombatDebug.GoToEnemy()               // host: lleva al jugador junto al eco más cercano
    //   FaroALaDeriva.Combat.CombatDebug.TeleportTo(19f, 1.45f, -28f, 150f) // host: jugador a un punto y yaw exactos
    //   FaroALaDeriva.Combat.CombatDebug.Place(1.5f, 0f)           // host: pone el eco más cercano a 1,5 m delante (aturdido)
    //   FaroALaDeriva.Combat.CombatDebug.Place(1.5f, 30f, -1, 1)   // host: el 2.º más cercano, 30° a la derecha
    //   FaroALaDeriva.Combat.CombatDebug.SetForceBeam(true)        // host: todo cuenta como dentro del haz (×2)
    //   FaroALaDeriva.Combat.CombatDebug.SendToClones("Press")     // editor MPPM: lo ejecuta cada clon (Press, Select, Dump, Last, Hold, Light)
    // Linterna (F3-08):
    //   FaroALaDeriva.Combat.CombatDebug.GiveFlashlight(5)         // host: linterna + exactamente 5 de Aceite de Luz
    //   FaroALaDeriva.Combat.CombatDebug.SetOil(0)                 // host: deja 0 de Aceite de Luz
    //   FaroALaDeriva.Combat.CombatDebug.Hold(true)                // jugador local: mantiene el clic (false = suelta)
    //   FaroALaDeriva.Combat.CombatDebug.Light()                   // cualquier instancia: linternas y ecos
    //   FaroALaDeriva.Combat.CombatDebug.SendToClones("Hold", 1)   // editor MPPM: el clon mantiene el clic (0 = suelta)
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class CombatDebug
    {
        public static string Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"luces={LightBeamQuery.Count} forzarHaz={LightBeamQuery.DebugForceInBeam}");
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory == null || !inventory.IsReady) continue;
                var combat = inventory.GetComponent<PlayerCombat>();
                var visual = inventory.GetComponent<PlayerWeaponVisual>();
                var life = inventory.GetComponent<PlayerLife>();
                if (combat == null) continue;
                var peer = combat.Runner != null ? (combat.Runner.IsServer ? "Host" : "Client") : "-";
                var selected = combat.SelectedWeapon;
                sb.AppendLine($"[{peer}] {combat.Object.InputAuthority} sel={inventory.SelectedSlot} " +
                              $"arma={(selected != null ? selected.DisplayName : "-")} golpes={combat.AttackCount} " +
                              $"ultimaArma={combat.AttackItemId} visible={(visual != null && visual.ShownItem != null ? visual.ShownItem.DisplayName : "-")} " +
                              $"alma={(life != null && life.IsSoul)} {inventory.Describe()}");
            }
            sb.Append(EnemyDebug.List());
            return sb.ToString();
        }

        public static string Last()
        {
            var combat = PlayerCombat.Local;
            return combat == null ? NotFound(-1) : $"último golpe: {combat.LastNotice}";
        }

        // ---------- Host ----------

        public static string GiveWeapons(int playerId = -1)
        {
            var combat = Find(playerId);
            if (combat == null) return NotFound(playerId);
            if (!combat.HasStateAuthority) return "GiveWeapons solo en el host";
            var config = combat.Config;
            if (config == null) return "sin CombatConfig";
            var sb = new StringBuilder();
            foreach (var weapon in config.weapons)
            {
                if (weapon == null) continue;
                sb.Append($"{weapon.DisplayName}: {(combat.GiveWeapon(weapon, -1) ? "dado" : "ya lo tiene o no cabe")}. ");
            }
            return sb.ToString();
        }

        // Lleva al jugador a "distance" m del eco vivo más cercano, mirándolo (se apoya en el suelo).
        public static string GoToEnemy(int playerId = -1, float distance = 3f)
        {
            var combat = Find(playerId);
            if (combat == null) return NotFound(playerId);
            if (!combat.HasStateAuthority) return "GoToEnemy solo en el host";
            var gatherer = combat.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            var enemy = EnemyDebug.Nearest(combat.transform.position);
            if (enemy == null) return "sin enemigos";
            var target = enemy.transform.position;
            var away = combat.transform.position - target;
            away.y = 0f;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.back;
            var feet = target + away * distance;
            // Sobre la NavMesh de la isla (tierra firme); si no, raycast al suelo
            if (IslandNavMesh.Sample(feet, distance, out var onMesh))
            {
                feet = onMesh + Vector3.up * 0.1f;
            }
            else if (Physics.Raycast(feet + Vector3.up * 20f, Vector3.down, out var ground, 40f, ~0, QueryTriggerInteraction.Ignore))
            {
                feet = ground.point + Vector3.up * 0.1f;
            }
            var look = target - feet;
            look.y = 0f;
            gatherer.DebugTeleport(feet, look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look.normalized) : Quaternion.identity);
            return $"{combat.Object.InputAuthority} -> junto a {enemy.name} (isla {enemy.HomeIsland}) pies=({feet.x:F1},{feet.y:F2},{feet.z:F1})";
        }

        // Coloca el n-ésimo eco vivo más cercano al jugador a "distance" m de su centro, "angle" grados del frente
        // del cuerpo (positivo = derecha), y lo aturde stunSeconds para que no se mueva durante la prueba.
        public static string Place(float distance, float angle, int playerId = -1, int nth = 0, float stunSeconds = 30f)
        {
            var combat = Find(playerId);
            if (combat == null) return NotFound(playerId);
            if (!combat.HasStateAuthority) return "Place solo en el host";
            var origin = combat.transform.position;
            var sorted = new List<EnemyBrain>();
            foreach (var brain in EnemyRegistry.All)
            {
                if (brain != null && !brain.IsDead) sorted.Add(brain);
            }
            if (nth < 0 || nth >= sorted.Count) return $"no hay eco nº {nth} (vivos {sorted.Count})";
            sorted.Sort((a, b) => (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude));
            var enemy = sorted[nth];
            var forward = combat.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            var point = origin + Quaternion.Euler(0f, angle, 0f) * forward * distance;
            if (IslandNavMesh.Sample(point, 1.5f, out var onMesh))
            {
                point = onMesh;
            }
            enemy.Stun(stunSeconds);
            enemy.transform.position = point;
            var flat = point - origin;
            flat.y = 0f;
            return $"{enemy.name} en ({point.x:F1},{point.y:F2},{point.z:F1}) a {flat.magnitude:F2} m, " +
                   $"{Vector3.SignedAngle(forward, flat, Vector3.up):F0}° del frente, vida {enemy.Health:F0}/{enemy.MaxHealth:F0}";
        }

        // Lleva al jugador a un punto exacto mirando a yaw grados (pruebas de alcance y arco).
        public static string TeleportTo(float x, float y, float z, float yaw, int playerId = -1)
        {
            var combat = Find(playerId);
            if (combat == null) return NotFound(playerId);
            if (!combat.HasStateAuthority) return "TeleportTo solo en el host";
            var gatherer = combat.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            gatherer.DebugTeleport(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
            return $"{combat.Object.InputAuthority} -> ({x:F1},{y:F2},{z:F1}) yaw {yaw:F0}";
        }

        // ---------- Linterna (F3-08) ----------

        // Host: da la primera arma de luz de CombatConfig (si no la tiene) y deja exactamente "oil" de Aceite de Luz.
        public static string GiveFlashlight(int oil = 5, int playerId = -1)
        {
            var combat = Find(playerId);
            if (combat == null) return NotFound(playerId);
            if (!combat.HasStateAuthority) return "GiveFlashlight solo en el host";
            var config = combat.Config;
            if (config == null || config.lightWeapons.Length == 0 || config.lightWeapons[0] == null) return "sin armas de luz en CombatConfig";
            var flashlight = config.lightWeapons[0];
            var given = combat.GiveWeapon(flashlight, -1);
            return $"{flashlight.DisplayName}: {(given ? "dada" : "ya la tiene o no cabe")}. {SetOil(oil, playerId)}";
        }

        // Host: deja exactamente "count" de Aceite de Luz (el combustible de la primera arma de luz) en el inventario.
        public static string SetOil(int count, int playerId = -1)
        {
            var combat = Find(playerId);
            if (combat == null) return NotFound(playerId);
            if (!combat.HasStateAuthority) return "SetOil solo en el host";
            var config = combat.Config;
            var oil = config != null && config.lightWeapons.Length > 0 && config.lightWeapons[0] != null
                ? config.lightWeapons[0].fuelItem
                : null;
            if (oil == null) return "sin fuelItem";
            var inventory = combat.GetComponent<PlayerInventory>();
            var have = inventory.Count(oil);
            if (have > 0) inventory.TryRemove(oil, have);
            if (count > 0) inventory.TryAdd(oil, count, out _);
            return $"aceite {have} -> {inventory.Count(oil)}";
        }

        // Jugador local: mantiene (true) o suelta (false) el clic por el input de red real.
        public static string Hold(bool held)
        {
            var combat = PlayerCombat.Local;
            if (combat == null) return NotFound(-1);
            var input = combat.GetComponent<PlayerInputProvider>();
            if (input == null) return "sin PlayerInputProvider";
            input.DebugHoldGather(held);
            return held ? "clic mantenido" : "clic suelto";
        }

        // Cualquier instancia: estado de la linterna de cada jugador y de los ecos (aturdidos).
        public static string Light()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"luces={LightBeamQuery.Count}");
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory == null || !inventory.IsReady) continue;
                var light = inventory.GetComponent<PlayerLightWeapon>();
                var visual = inventory.GetComponent<PlayerLightWeaponVisual>();
                if (light == null) continue;
                var peer = light.Runner != null ? (light.Runner.IsServer ? "Host" : "Client") : "-";
                var weapon = light.Config != null ? light.Config.GetLightWeapon(light.LitItemId) : null;
                var oil = weapon != null && weapon.fuelItem != null ? inventory.Count(weapon.fuelItem) : -1;
                var pos = inventory.transform.position;
                sb.AppendLine($"[{peer}] {light.Object.InputAuthority} encendida={light.IsLit} carga={light.Charge:F2}s " +
                              $"aceite={oil} visual={(visual != null ? visual.Fade : -1f):F2} " +
                              $"gastado={light.HostFuelUsed} pulsos={light.HostPulses} aturdidos={light.HostStuns} " +
                              $"aviso={light.LastNotice} pos=({pos.x:F1},{pos.y:F2},{pos.z:F1}) yaw={inventory.transform.eulerAngles.y:F0}");
            }
            sb.Append(EnemyDebug.List());
            return sb.ToString();
        }

        // Solo en memoria: todo punto cuenta como iluminado (para probar el ×2 antes de que exista el haz, F3-01).
        public static string SetForceBeam(bool on)
        {
            LightBeamQuery.DebugForceInBeam = on;
            return $"forzar haz: {on}";
        }

        // ---------- Jugador local (pasa por el input de red) ----------

        public static string Press()
        {
            var combat = PlayerCombat.Local;
            if (combat == null) return NotFound(-1);
            var input = combat.GetComponent<PlayerInputProvider>();
            if (input == null) return "sin PlayerInputProvider";
            input.DebugQueueGather();
            return "clic encolado en el input";
        }

        public static string Select(int slot)
        {
            var inventory = PlayerInventory.Local;
            if (inventory == null) return NotFound(-1);
            return inventory.RequestSelectSlot(slot) ? $"pedido seleccionar {slot}" : "rechazado al pedir";
        }

        // ---------- Utilidades ----------

        public static PlayerCombat Find(int playerId)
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

        private static string NotFound(int playerId) =>
            playerId < 0 ? "no hay jugador local con PlayerCombat" : $"no hay jugador {playerId}";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<CombatDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<CombatDebugMppmCommand>();

        // Editor principal: manda una orden (Press, Select, Dump, Last) al jugador local de cada clon.
        public static string SendToClones(string command, int a = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new CombatDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(CombatDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama PlayerCombatDebugView (Update del jugador local) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Press": result = Press(); break;
                    case "Select": result = Select(command.A); break;
                    case "Dump": result = Dump(); break;
                    case "Last": result = Last(); break;
                    case "Hold": result = Hold(command.A != 0); break;
                    case "Light": result = Light(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[CombatDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del combate enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class CombatDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A;

        public override void Execute()
        {
            Debug.Log($"[CombatDebug][MPPM] recibido {Command}({A})");
            CombatDebug.Enqueue(this);
        }
    }
#endif
}
