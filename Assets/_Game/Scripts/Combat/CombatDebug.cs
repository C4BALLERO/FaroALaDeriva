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
    //   FaroALaDeriva.Combat.CombatDebug.SendToClones("Press")     // editor MPPM: lo ejecuta cada clon (Press, Select, Dump, Last)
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
                              $"ultimaArma={combat.AttackItemId} visible={(visual != null && visual.ShownWeapon != null ? visual.ShownWeapon.DisplayName : "-")} " +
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
