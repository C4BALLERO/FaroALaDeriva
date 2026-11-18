using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Crafting
{
    // Herramientas de prueba del crafteo (F2-08). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Crafting.CraftingDebug.List()                   // cualquier instancia: recetas, coste y lo que tienes
    //   FaroALaDeriva.Crafting.CraftingDebug.Stations()               // cualquier instancia: mesas y distancia de cada jugador
    //   FaroALaDeriva.Crafting.CraftingDebug.Craft(1)                 // jugador local: pide la receta 1 (RPC en cliente)
    //   FaroALaDeriva.Crafting.CraftingDebug.Craft(1, 2)              // pide como el jugador 2 (debe fallar si no es el local)
    //   FaroALaDeriva.Crafting.CraftingDebug.TryCraftForOther(1)      // debe fallar: crafteo de otro jugador (API y RPC)
    //   FaroALaDeriva.Crafting.CraftingDebug.GiveIngredients(1)       // host: ingredientes de la receta 1 al jugador local
    //   FaroALaDeriva.Crafting.CraftingDebug.GiveIngredients(1, 2, 3) // host: x3 al jugador con PlayerId 2
    //   FaroALaDeriva.Crafting.CraftingDebug.GoToStation()            // host: pone al jugador local delante de la mesa
    //   FaroALaDeriva.Crafting.CraftingDebug.GoToStation(2, 6)        // host: jugador 2 a 6 m de la mesa (fuera de alcance)
    //   FaroALaDeriva.Crafting.CraftingDebug.SetUnlocked(0, 1)        // host, en memoria: piso 0 -> todo bloqueado (-1 = config)
    //   FaroALaDeriva.Crafting.CraftingDebug.Kill(2)                  // host: el jugador 2 cae como Alma
    //   FaroALaDeriva.Crafting.CraftingDebug.PressInteract()          // jugador local: E por el input de red real
    //   FaroALaDeriva.Crafting.CraftingDebug.Panel()                  // jugador local: mesa abierta, aviso y cursor
    //   FaroALaDeriva.Crafting.CraftingDebug.Last()                   // jugador local: último resultado
    //   FaroALaDeriva.Crafting.CraftingDebug.SendToClones("Craft", 1) // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Craft, CraftAs, TryCraftForOther, PressInteract, Panel, Last, List, Stations)
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class CraftingDebug
    {
        public static string List()
        {
            var crafting = PlayerCrafting.Local;
            var db = crafting != null ? crafting.Database : null;
            if (db == null) return "sin PlayerCrafting local o sin RecipeDatabase";
            var inventory = crafting.Inventory;
            var sb = new StringBuilder();
            sb.AppendLine($"[{Peer(crafting)}] {db.Count} recetas (desbloqueado piso {crafting.UnlockedFloor}, zona {crafting.UnlockedZone}):");
            foreach (var recipe in db.Recipes)
            {
                if (recipe == null) continue;
                sb.Append($"  #{recipe.Id} {recipe.DisplayName} x{recipe.ResultAmount} ({recipe.Category}, {recipe.Station}, " +
                          $"piso {recipe.RequiredFloor}, zona {recipe.UnlockZone}): ");
                foreach (var ingredient in recipe.Ingredients)
                {
                    var have = inventory != null && ingredient.item != null ? inventory.Count(ingredient.item.Id) : 0;
                    sb.Append($"{(ingredient.item != null ? ingredient.item.DisplayName : "?")} {have}/{ingredient.amount}  ");
                }
                sb.AppendLine(CraftingRules.HasIngredients(recipe, inventory) ? "[puede]" : "[faltan]");
            }
            return sb.ToString();
        }

        // Mesas de esta instancia (posición del punto de interacción) y distancia de cada jugador.
        public static string Stations()
        {
            var sb = new StringBuilder();
            foreach (var station in CraftingStation.All)
            {
                var p = station.InteractPoint;
                sb.Append($"{station.DisplayName} ({station.StationType}, piso {station.Floor}) punto=({p.x:F2},{p.y:F2},{p.z:F2}) " +
                          $"alcance {station.InteractRange:F1}:");
                foreach (var inventory in PlayerInventory.All)
                {
                    if (inventory == null || !inventory.IsReady) continue;
                    var crafting = inventory.GetComponent<PlayerCrafting>();
                    if (crafting == null) continue;
                    sb.Append($" {inventory.Object.InputAuthority}={crafting.DistanceTo(station):F2}m");
                }
                sb.AppendLine();
            }
            return sb.Length > 0 ? sb.ToString() : "no hay mesas";
        }

        // ---------- Jugador local (lo valida el host) ----------

        public static string Craft(int recipeId, int playerId = -1)
        {
            var crafting = Find(playerId);
            if (crafting == null) return NotFound(playerId);
            var sent = crafting.RequestCraft((ushort)recipeId);
            return sent ? $"pedido receta {recipeId} como {crafting.Object.InputAuthority}"
                        : $"rechazado al pedir: {crafting.Object.InputAuthority} no es el jugador local";
        }

        // Prueba de seguridad: intenta craftear con el PlayerCrafting de OTRO jugador por la API pública y llamando a
        // la RPC directamente. El resultado se comprueba con InventoryDebug.Dump() en el host.
        public static string TryCraftForOther(int recipeId)
        {
            PlayerCrafting other = null;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory != null && inventory.IsReady && !inventory.HasInputAuthority)
                {
                    other = inventory.GetComponent<PlayerCrafting>();
                    if (other != null) break;
                }
            }
            if (other == null) return "no hay otro jugador en esta instancia";
            var api = other.RequestCraft((ushort)recipeId);
            string rpc;
            try
            {
                var method = typeof(PlayerCrafting).GetMethod("RPC_RequestCraft", BindingFlags.Instance | BindingFlags.NonPublic);
                method.Invoke(other, new object[] { (ushort)recipeId, default(RpcInfo) });
                rpc = "RPC invocada (Fusion decide si se envía)";
            }
            catch (System.Exception e)
            {
                rpc = "RPC lanzó " + (e.InnerException ?? e).GetType().Name;
            }
            return $"otro={other.Object.InputAuthority} RequestCraft={api}; {rpc}";
        }

        public static string PressInteract()
        {
            var crafting = PlayerCrafting.Local;
            if (crafting == null) return NotFound(-1);
            var input = crafting.GetComponent<PlayerInputProvider>();
            if (input == null) return "sin PlayerInputProvider";
            input.DebugQueueInteract();
            return "E encolada en el input";
        }

        // Estado local: mesa abierta, objetivo del aviso, cursor.
        public static string Panel()
        {
            var crafting = PlayerCrafting.Local;
            if (crafting == null) return NotFound(-1);
            var interactor = crafting.GetComponent<PlayerInteractor>();
            var target = interactor != null ? interactor.LocalTarget : null;
            var focus = interactor != null ? interactor.LocalFocus : null;
            return $"[{Peer(crafting)}] mesa abierta={(crafting.OpenStation != null ? crafting.OpenStation.DisplayName : "-")} " +
                   $"aviso={(target != null ? target.InteractPrompt : "-")} foco={(focus != null ? focus.InteractPrompt : "-")} " +
                   $"cursorLibre={Cameras.UiCursor.IsFree} lockState={Cursor.lockState}";
        }

        public static string Last()
        {
            var crafting = PlayerCrafting.Local;
            if (crafting == null) return NotFound(-1);
            var inventory = crafting.Inventory;
            return $"[{Peer(crafting)}] último resultado: {(crafting.HasNotice ? crafting.LastNotice.ToString() : "-")}. " +
                   (inventory != null ? inventory.Describe() : string.Empty);
        }

        // ---------- Host ----------

        public static string GiveIngredients(int recipeId, int playerId = -1, int times = 1)
        {
            var crafting = Find(playerId);
            if (crafting == null) return NotFound(playerId);
            if (!crafting.HasStateAuthority) return "GiveIngredients solo en el host";
            var db = crafting.Database;
            if (db == null || !db.TryGet((ushort)recipeId, out var recipe)) return $"no hay receta {recipeId}";
            var sb = new StringBuilder();
            foreach (var ingredient in recipe.Ingredients)
            {
                if (ingredient.item == null) continue;
                crafting.Inventory.TryAdd(ingredient.item.Id, ingredient.amount * times, out var remainder);
                sb.Append($"{ingredient.item.DisplayName} +{ingredient.amount * times - remainder}. ");
            }
            return sb.Append(crafting.Inventory.Describe()).ToString();
        }

        // Pone al jugador delante de la primera mesa, mirándola, a 'distance' m del borde frontal (en el plano).
        public static string GoToStation(int playerId = -1, float distance = 0.8f)
        {
            var crafting = Find(playerId);
            if (crafting == null) return NotFound(playerId);
            if (!crafting.HasStateAuthority) return "GoToStation solo en el host";
            if (CraftingStation.All.Count == 0) return "no hay mesas";
            var gatherer = crafting.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            var station = CraftingStation.All[0];
            var front = station.transform.forward;
            front.y = 0f;
            front.Normalize();
            var point = station.InteractPoint;
            var feet = new Vector3(point.x, station.transform.position.y + 0.1f, point.z) + front * distance;
            gatherer.DebugTeleport(feet, Quaternion.LookRotation(-front));
            return $"{crafting.Object.InputAuthority} -> pies ({feet.x:F2},{feet.y:F2},{feet.z:F2}) delante de {station.DisplayName}";
        }

        public static string SetUnlocked(int floor, int zone)
        {
            PlayerCrafting.DebugUnlockedFloorOverride = floor;
            PlayerCrafting.DebugUnlockedZoneOverride = zone;
            return $"desbloqueo de prueba: piso {floor}, zona {zone} (-1 = el de CraftingConfig)";
        }

        public static string Kill(int playerId = -1)
        {
            var crafting = Find(playerId);
            if (crafting == null) return NotFound(playerId);
            if (!crafting.HasStateAuthority) return "Kill solo en el host";
            var health = crafting.GetComponent<PlayerHealth>();
            if (health == null) return "sin PlayerHealth";
            health.DebugDamage(health.MaxHealth * 10f);
            return $"{crafting.Object.InputAuthority} dañado (vida {health.Health:F0})";
        }

        // ---------- Utilidades ----------

        public static PlayerCrafting Find(int playerId)
        {
            if (playerId < 0) return PlayerCrafting.Local;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory != null && inventory.IsReady && inventory.Object.InputAuthority.PlayerId == playerId)
                {
                    return inventory.GetComponent<PlayerCrafting>();
                }
            }
            return null;
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

        private static string NotFound(int playerId) =>
            playerId < 0 ? "no hay jugador local con PlayerCrafting" : $"no hay jugador {playerId}";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<CraftingDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<CraftingDebugMppmCommand>();

        // Editor principal: manda una orden al jugador local de cada clon. CraftAs(a = receta, b = playerId).
        public static string SendToClones(string command, int a = 0, int b = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new CraftingDebugMppmCommand { Command = command, A = a, B = b });
            return $"enviado a los clones: {command}({a}, {b})";
        }

        internal static void Enqueue(CraftingDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama PlayerCraftingDebugView (Update del jugador local) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Craft": result = Craft(command.A); break;
                    case "CraftAs": result = Craft(command.A, command.B); break;
                    case "TryCraftForOther": result = TryCraftForOther(command.A); break;
                    case "PressInteract": result = PressInteract(); break;
                    case "Panel": result = Panel(); break;
                    case "Last": result = Last(); break;
                    case "List": result = List(); break;
                    case "Stations": result = Stations(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[CraftingDebug][MPPM] {command.Command}({command.A}, {command.B}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del crafteo enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class CraftingDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A;
        public int B;

        public override void Execute()
        {
            Debug.Log($"[CraftingDebug][MPPM] recibido {Command}({A}, {B})");
            CraftingDebug.Enqueue(this);
        }
    }
#endif
}
