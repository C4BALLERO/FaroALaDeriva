using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Herramientas de prueba de la recolección (F2-06). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Gathering.GatherDebug.Dump()                 // cualquier instancia: estado de red y visual
    //   FaroALaDeriva.Gathering.GatherDebug.DepleteAll()           // host
    //   FaroALaDeriva.Gathering.GatherDebug.RegenAll()             // host
    //   FaroALaDeriva.Gathering.GatherDebug.Deplete(3) / Regen(3)  // host
    //   FaroALaDeriva.Gathering.GatherDebug.SetRegenSeconds(5)     // host, solo en memoria (-1 = la del asset)
    //   FaroALaDeriva.Gathering.GatherDebug.GoTo(0)                // host: lleva al jugador local junto al nodo 0
    //   FaroALaDeriva.Gathering.GatherDebug.GoTo(0, 2)             // host: lleva al jugador con PlayerId 2
    //   FaroALaDeriva.Gathering.GatherDebug.HitNearest()           // host: golpe sin input ni cadencia ni frente
    //   FaroALaDeriva.Gathering.GatherDebug.Press()                // jugador local: golpe por el input de red real
    //   FaroALaDeriva.Gathering.GatherDebug.SetSeed(777)           // host: cambia la semilla de islas
    //   FaroALaDeriva.Gathering.GatherDebug.SendToClones("Press")  // editor MPPM: lo ejecuta cada clon
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class GatherDebug
    {
        public static string Dump()
        {
            var state = ResourceNodeNetState.Instance;
            var sb = new StringBuilder();
            var peer = state != null && state.Runner != null ? (state.Runner.IsServer ? "Host" : "Client") : "-";
            sb.AppendLine($"[{peer}] registro seed={ResourceNodeRegistry.Seed} nodos={ResourceNodeRegistry.Count} " +
                          $"estado seed={(state != null ? state.StateSeed : 0)} listo={(state != null && state.IsReadyForHits)} " +
                          $"regenOverride={ResourceNodeNetState.RegenSecondsOverride}");
            if (state == null)
            {
                return sb.Append("sin ResourceNodeNetState").ToString();
            }
            int depleted = 0, mismatched = 0;
            for (var i = 0; i < ResourceNodeRegistry.Count; i++)
            {
                if (!ResourceNodeRegistry.TryGet(i, out var node) || !state.TryGetEntry(i, out var entry))
                {
                    continue;
                }
                if (entry.Depleted) depleted++;
                var mismatch = node.IsDepleted != entry.Depleted;
                if (mismatch) mismatched++;
                if (entry.HitsTaken == 0 && !entry.Depleted && !mismatch)
                {
                    continue; // solo los tocados, para no llenar la consola
                }
                sb.AppendLine($"  #{i:00} {node.NodeType} golpes={entry.HitsTaken}/{node.Data.HitsToDeplete} " +
                              $"agotado={(bool)entry.Depleted} visual={node.IsDepleted} hitCount={entry.HitCount} " +
                              $"regen={state.RegenSecondsLeft(i):F1}s{(mismatch ? " DESAJUSTE" : string.Empty)}");
            }
            sb.Append($"agotados={depleted} desajustes visual/red={mismatched}");
            return sb.ToString();
        }

        // Lista corta de nodos (id, tipo, isla, posición) para elegir a cuál ir.
        public static string List(int max = 64)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < ResourceNodeRegistry.Count && i < max; i++)
            {
                if (!ResourceNodeRegistry.TryGet(i, out var node)) continue;
                var p = node.RestHitPosition;
                sb.AppendLine($"#{i:00} {node.NodeType} isla={node.IslandIndex} hit=({p.x:F1},{p.y:F2},{p.z:F1})");
            }
            return sb.ToString();
        }

        // ---------- Host ----------

        public static string DepleteAll()
        {
            if (!TryHost(out var state, out var error)) return error;
            var n = 0;
            for (var i = 0; i < ResourceNodeRegistry.Count; i++) if (state.DebugDeplete(i)) n++;
            return $"agotados {n}";
        }

        public static string RegenAll()
        {
            if (!TryHost(out var state, out var error)) return error;
            var n = 0;
            for (var i = 0; i < ResourceNodeRegistry.Count; i++) if (state.IsDepleted(i) && state.Refill(i)) n++;
            return $"regenerados {n}";
        }

        public static string Deplete(int nodeId)
        {
            if (!TryHost(out var state, out var error)) return error;
            return state.DebugDeplete(nodeId) ? $"nodo {nodeId} agotado" : $"nodo {nodeId}: no se pudo (¿ya agotado?)";
        }

        public static string Regen(int nodeId)
        {
            if (!TryHost(out var state, out var error)) return error;
            return state.Refill(nodeId) ? $"nodo {nodeId} lleno" : $"nodo {nodeId}: no existe";
        }

        // Solo en memoria: no toca los assets. Afecta a los nodos que se agoten a partir de ahora.
        public static string SetRegenSeconds(float seconds)
        {
            ResourceNodeNetState.RegenSecondsOverride = seconds;
            return seconds >= 0f ? $"regeneración de prueba: {seconds} s" : "regeneración: la de cada ResourceNodeData";
        }

        public static string SetSeed(int seed)
        {
            var field = IslandField.Instance;
            if (field == null || !field.HasStateAuthority) return "SetSeed solo en el host con IslandField";
            field.SetSeed(seed);
            return $"semilla pedida {seed}";
        }

        // Lleva al jugador junto al nodo, mirándolo. distance = separación en el plano desde el punto de golpe.
        // En isla se apoya en el suelo (raycast); los restos flotantes se dejan en el agua (nadará).
        public static string GoTo(int nodeId, int playerId = -1, float distance = 1.3f)
        {
            if (!ResourceNodeRegistry.TryGet(nodeId, out var node)) return $"no hay nodo {nodeId}";
            var gatherer = Find(playerId);
            if (gatherer == null) return NotFound(playerId);
            if (!gatherer.HasStateAuthority) return "GoTo solo en el host";

            var hit = node.RestHitPosition;
            // Desde el lado del nodo que mira al centro del mundo (faro): suele ser terreno libre
            var away = new Vector3(-hit.x, 0f, -hit.z);
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.back;
            var feet = new Vector3(hit.x, hit.y, hit.z) + away * distance;
            if (node.NodeType != ResourceNodeType.FloatingDebris)
            {
                var top = feet + Vector3.up * 20f;
                if (Physics.Raycast(top, Vector3.down, out var ground, 40f, ~0, QueryTriggerInteraction.Ignore))
                {
                    feet = ground.point + Vector3.up * 0.1f;
                }
            }
            var look = hit - feet;
            look.y = 0f;
            var rotation = look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look.normalized) : Quaternion.identity;
            gatherer.DebugTeleport(feet, rotation);
            return $"{gatherer.Object.InputAuthority} -> {node.name} pies=({feet.x:F1},{feet.y:F2},{feet.z:F1}) " +
                   $"(isla {node.IslandIndex})";
        }

        public static string HitNearest(int playerId = -1)
        {
            var gatherer = Find(playerId);
            if (gatherer == null) return NotFound(playerId);
            var result = gatherer.DebugSwingNearest();
            return $"{result}. {Inventory(gatherer)}";
        }

        // ---------- Jugador local (pasa por el input de red) ----------

        public static string Press()
        {
            var gatherer = PlayerGatherer.Local;
            if (gatherer == null) return NotFound(-1);
            var input = gatherer.GetComponent<PlayerInputProvider>();
            if (input == null) return "sin PlayerInputProvider";
            input.DebugQueueGather();
            return "golpe encolado en el input";
        }

        public static string Last()
        {
            var gatherer = PlayerGatherer.Local;
            return gatherer == null ? NotFound(-1) : $"último aviso: {gatherer.LastNotice}. {Inventory(gatherer)}";
        }

        // ---------- Utilidades ----------

        public static PlayerGatherer Find(int playerId)
        {
            if (playerId < 0) return PlayerGatherer.Local;
            foreach (var inventory in PlayerInventory.All)
            {
                if (inventory != null && inventory.IsReady && inventory.Object.InputAuthority.PlayerId == playerId)
                {
                    return inventory.GetComponent<PlayerGatherer>();
                }
            }
            return null;
        }

        private static string Inventory(PlayerGatherer gatherer)
        {
            var inventory = gatherer.GetComponent<PlayerInventory>();
            return inventory != null && inventory.IsReady ? inventory.Describe() : "sin inventario";
        }

        private static bool TryHost(out ResourceNodeNetState state, out string error)
        {
            state = ResourceNodeNetState.Instance;
            error = null;
            if (state == null || !state.Object || !state.Object.IsValid) error = "sin ResourceNodeNetState";
            else if (!state.HasStateAuthority) error = "solo en el host";
            else if (!state.IsReadyForHits) error = "estado de nodos sin preparar";
            return error == null;
        }

        private static string NotFound(int playerId) =>
            playerId < 0 ? "no hay jugador local con PlayerGatherer" : $"no hay jugador {playerId}";

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<GatherDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<GatherDebugMppmCommand>();

        // Editor principal: manda una orden (Press, Dump, Last) al jugador local de cada clon.
        public static string SendToClones(string command, int a = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new GatherDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(GatherDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama PlayerGatherDebugView (Update del jugador local) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Press": result = Press(); break;
                    case "Dump": result = Dump(); break;
                    case "Last": result = Last(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[GatherDebug][MPPM] {command.Command}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de la recolección enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class GatherDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A;

        public override void Execute()
        {
            Debug.Log($"[GatherDebug][MPPM] recibido {Command}({A})");
            GatherDebug.Enqueue(this);
        }
    }
#endif
}
