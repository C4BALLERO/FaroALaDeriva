using FaroALaDeriva.Items;
using FaroALaDeriva.World.ResourceNodes;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Resultado de un golpe de recolección (lo decide el host). No cambiar los valores: viajan por RPC.
    public enum GatherResult : byte
    {
        Gathered = 0,      // golpe válido: el item entró en el inventario (quizá solo una parte)
        NoTarget = 1,      // no hay nodo activo delante y al alcance (no se avisa al jugador)
        NeedTool = 2,      // a mano no da nada: hace falta RequiredTool
        InventoryFull = 3, // no cabe ni una unidad: el golpe no cuenta
        Soul = 4,          // el Alma no recolecta (no se avisa al jugador)
        NotReady = 5       // estado de nodos aún sin preparar para esta semilla
    }

    // Aviso de un golpe para el jugador local (HUD, audio). Llega por RPC del host al que golpeó.
    public readonly struct GatherNotice
    {
        public readonly GatherResult Result;
        public readonly int NodeId;
        public readonly ushort ItemId;
        public readonly int Amount;       // unidades que entraron en el inventario
        public readonly int Lost;         // unidades que no cupieron (no hay objetos de suelo: se pierden)
        public readonly ToolType Tool;    // herramienta necesaria (NeedTool) o la usada (Gathered)

        public GatherNotice(GatherResult result, int nodeId, ushort itemId, int amount, int lost, ToolType tool)
        {
            Result = result;
            NodeId = nodeId;
            ItemId = itemId;
            Amount = amount;
            Lost = lost;
            Tool = tool;
        }

        public override string ToString() =>
            $"{Result} nodo={NodeId} item={ItemId} +{Amount} perdidos={Lost} herramienta={Tool}";
    }

    // Lo implementa el componente de herramientas del jugador (PlayerTools, F2-07) y PlayerGatherer lo consulta
    // en el host en cada golpe. Sin implementación = a mano (ToolType.None, nivel 0).
    public interface IGatherToolProvider
    {
        // Herramienta equipada ahora (estado [Networked] del host). tier: 1 madera, 2 metal, 3 cristal.
        void GetEquippedTool(out ToolType tool, out int tier);

        // Mejora del nivel de la herramienta equipada (F3-12): unidades extra por golpe y multiplicador de la cadencia.
        // A mano: 0 y 1.
        void GetEquippedToolBonus(out int bonusPerHit, out float cooldownMultiplier);
    }

    // Reglas puras del golpe (sin red): las usan el host y la depuración.
    public static class GatherRules
    {
        // Unidades por golpe según la herramienta. 0 = este golpe no da nada (falta herramienta).
        // bonusPerHit (nivel de la herramienta, F3-12) solo suma si la herramienta es la adecuada para el nodo.
        public static int AmountPerHit(ResourceNodeData data, ToolType tool, int tier, int bonusPerHit = 0)
        {
            if (data == null)
            {
                return 0;
            }
            var proper = tool != ToolType.None && tool == data.RequiredTool && tier >= data.MinToolTier;
            return proper ? data.AmountPerHit + Mathf.Max(0, bonusPerHit) : data.BareHandAmountPerHit;
        }

        // Nadando solo se golpean restos flotantes y plantas de fibra (algas, F3-11), salvo que la config lo permita.
        public static bool CanReachWhileSwimming(ResourceNodeView node, GatheringConfig config)
        {
            return node.NodeType == ResourceNodeType.FloatingDebris || node.NodeType == ResourceNodeType.Plant
                   || (config != null && config.landNodesWhileSwimming);
        }
    }
}
