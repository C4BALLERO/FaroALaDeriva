using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.World.Chests
{
    // Herramientas de prueba de las islas fijas y sus cofres (F3-11). Para "script eval" del Unity CLI:
    //   FaroALaDeriva.World.Chests.IslandChestDebug.Islands()          // cualquiera: islas (fijas primero), hash, nodos
    //   FaroALaDeriva.World.Chests.IslandChestDebug.Dump()             // cualquiera: cofres, estado, contenido, aviso
    //   FaroALaDeriva.World.Chests.IslandChestDebug.GoTo(0)            // host: jugador local delante del cofre 0
    //   FaroALaDeriva.World.Chests.IslandChestDebug.GoTo(0, 2)         // host: jugador 2 delante del cofre 0
    //   FaroALaDeriva.World.Chests.IslandChestDebug.GoToStory(0)       // host: jugador local junto al marcador de historia de la isla fija 0
    //   FaroALaDeriva.World.Chests.IslandChestDebug.Reset(-1)          // host: vuelve a cerrar los cofres (-1 = todos)
    //   FaroALaDeriva.World.Chests.IslandChestDebug.Last()             // jugador local: último resultado de cofre
    //   FaroALaDeriva.World.Chests.IslandChestDebug.SendToClones("Dump") // editor MPPM: lo ejecuta el clon (Dump, Islands, Last)
    // La E por el input real: FaroALaDeriva.Crafting.CraftingDebug.PressInteract() (y su SendToClones("PressInteract")).
    public static class IslandChestDebug
    {
        public static string Islands()
        {
            var field = IslandField.Instance;
            if (field == null || !field.IsGenerated) return "sin islas generadas";
            var sb = new StringBuilder();
            sb.AppendLine($"[{Peer()}] seed={field.Seed} hash=0x{field.LayoutHash:X16} islas={field.Islands.Count} " +
                          $"nodos={ResourceNodeRegistry.Count} hashNodos=0x{ResourceNodeRegistry.LayoutHash:X16}");
            foreach (var island in field.Islands)
            {
                if (island == null) continue;
                var p = island.transform.position;
                var fixedIsland = island.GetComponent<FixedIsland>();
                var nodes = 0;
                for (var i = 0; i < ResourceNodeRegistry.Count; i++)
                {
                    if (ResourceNodeRegistry.TryGet(i, out var node) && node.IslandIndex == island.Index) nodes++;
                }
                sb.AppendLine($"  [{island.Index}] {(fixedIsland != null ? "FIJA " + fixedIsland.IslandId : "procedural")} " +
                              $"c=({p.x:F1},{p.z:F1}) r={island.Radius:F1} cima={island.HillHeight:F1} nodos={nodes} " +
                              $"distFaro={new Vector2(p.x, p.z).magnitude:F1}");
            }
            return sb.ToString();
        }

        public static string Dump()
        {
            var state = IslandChestNetState.Instance;
            if (state == null || state.Object == null || !state.Object.IsValid) return "sin IslandChestNetState";
            var sb = new StringBuilder();
            sb.AppendLine($"[{Peer()}] cofres={state.Chests.Count} listo={state.IsReady} semillaEstado={state.StateSeed}");
            for (var i = 0; i < state.Chests.Count; i++)
            {
                var chest = state.Chests[i];
                var p = chest.InteractPoint;
                sb.Append($"  #{i} {chest.name} {state.GetState(i)} abrió={state.OpenedBy(i)} punto=({p.x:F1},{p.y:F2},{p.z:F1}) dentro:");
                for (var k = 0; k < IslandChestNetState.SlotsPerChest; k++)
                {
                    var stack = state.GetContent(i, k);
                    if (!stack.IsEmpty) sb.Append($" {stack}");
                }
                sb.AppendLine();
            }
            var local = PlayerInteractor.Local;
            if (local != null)
            {
                var target = local.LocalTarget;
                var inventory = local.GetComponent<PlayerInventory>();
                sb.AppendLine($"  local {local.Object.InputAuthority}: aviso={(target != null ? target.InteractPrompt : "-")} " +
                              $"inventario={(inventory != null && inventory.IsReady ? inventory.Describe() : "-")}");
            }
            sb.Append($"  último aviso: {IslandChestNetState.LastLocalNotice}");
            return sb.ToString();
        }

        public static string Last() => IslandChestNetState.LastLocalNotice;

        // Host: pone al jugador delante del cofre, mirándolo.
        public static string GoTo(int chestId, int playerId = -1)
        {
            var state = IslandChestNetState.Instance;
            if (state == null || !state.IsReadyFor(chestId)) return $"no hay cofre {chestId}";
            var chest = state.Chests[chestId];
            var point = chest.InteractPoint;
            var front = chest.transform.forward;
            front.y = 0f;
            var feet = point + front.normalized * 1.1f;
            return Teleport(feet, point, playerId, chest.name);
        }

        // Host: junto al marcador de historia de la isla fija n (0 = la primera).
        public static string GoToStory(int fixedIndex, int playerId = -1)
        {
            var field = IslandField.Instance;
            if (field == null) return "sin islas";
            var n = 0;
            foreach (var island in field.Islands)
            {
                if (island == null || !island.TryGetComponent<FixedIsland>(out var fixedIsland)) continue;
                if (n++ != fixedIndex) continue;
                if (fixedIsland.Story == null) return "la isla no tiene marcador de historia";
                var t = fixedIsland.Story.transform;
                return Teleport(t.position + t.forward * 1.5f, t.position, playerId, fixedIsland.Story.StoryId);
            }
            return $"no hay isla fija {fixedIndex}";
        }

        public static string Reset(int chestId = -1)
        {
            var state = IslandChestNetState.Instance;
            if (state == null || !state.HasStateAuthority) return "solo en el host";
            return state.DebugReset(chestId) ? $"cofre(s) {chestId} cerrados" : "no se pudo";
        }

        private static string Teleport(Vector3 feet, Vector3 lookAt, int playerId, string what)
        {
            var gatherer = GatherDebug.Find(playerId);
            if (gatherer == null) return playerId < 0 ? "no hay jugador local" : $"no hay jugador {playerId}";
            if (!gatherer.HasStateAuthority) return "solo en el host";
            if (Physics.Raycast(feet + Vector3.up * 20f, Vector3.down, out var ground, 40f, ~0, QueryTriggerInteraction.Ignore))
            {
                feet = ground.point + Vector3.up * 0.1f;
            }
            var look = lookAt - feet;
            look.y = 0f;
            var rotation = look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look.normalized) : Quaternion.identity;
            gatherer.DebugTeleport(feet, rotation);
            return $"{gatherer.Object.InputAuthority} -> {what} pies=({feet.x:F1},{feet.y:F2},{feet.z:F1})";
        }

        private static string Peer()
        {
            var state = IslandChestNetState.Instance;
            var runner = state != null ? state.Runner : null;
            return runner == null ? "Local" : runner.IsServer ? "Host" : "Client";
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<IslandChestDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<IslandChestDebugMppmCommand>();

        public static string SendToClones(string command, int a = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new IslandChestDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(IslandChestDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama IslandChestNetState.Render en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Islands": result = Islands(); break;
                    case "Last": result = Last(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[IslandChestDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de cofres de isla enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class IslandChestDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A;

        public override void Execute()
        {
            Debug.Log($"[IslandChestDebug][MPPM] recibido {Command}({A})");
            IslandChestDebug.Enqueue(this);
        }
    }
#endif
}
