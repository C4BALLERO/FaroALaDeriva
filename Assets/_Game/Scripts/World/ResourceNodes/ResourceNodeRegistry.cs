using System;
using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.World.ResourceNodes
{
    // Lista local de los nodos de recurso por NodeId (host y clientes la tienen igual con la misma semilla).
    // Sin red: F2-06 guarda en el host un array [Networked] de tamaño MaxNodes indexado por NodeId y usa
    // este registro para encontrar el nodo de cada índice y para buscar el nodo más cercano a un jugador.
    public static class ResourceNodeRegistry
    {
        // Capacidad para el array [Networked] de F2-06. Peor caso actual: 6 islas x 6 + 8 restos = 44, más los nodos
        // de las islas fijas (F3-11: 17), que van primero. 96 deja margen para la Zona 2.
        public const int MaxNodes = 96;

        private static readonly List<ResourceNodeView> Slots = new List<ResourceNodeView>();

        // Nodos por NodeId (una entrada puede ser null si su isla se destruyó).
        public static IReadOnlyList<ResourceNodeView> Nodes => Slots;
        public static int Count => Slots.Count;
        // Semilla de islas con la que se colocaron (0 = sin nodos).
        public static int Seed { get; private set; }
        // Hash de la colocación (tipo, variante, posición, giro y escala por NodeId) para comparar instancias.
        public static ulong LayoutHash { get; private set; }
        public static bool IsReady => Seed != 0;

        // Se lanza en local cuando cambia la lista (colocación nueva o vaciado).
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Slots.Clear();
            Seed = 0;
            LayoutHash = 0;
            Changed = null;
        }

        // Lo llama ResourceNodeField tras colocar; nodes[i].NodeId == i.
        public static void Set(int seed, ulong hash, IReadOnlyList<ResourceNodeView> nodes)
        {
            Slots.Clear();
            for (var i = 0; i < nodes.Count; i++)
            {
                Slots.Add(nodes[i]);
            }
            Seed = seed;
            LayoutHash = hash;
            Changed?.Invoke();
        }

        public static void Clear()
        {
            if (Slots.Count == 0 && Seed == 0)
            {
                return;
            }
            Slots.Clear();
            Seed = 0;
            LayoutHash = 0;
            Changed?.Invoke();
        }

        public static bool TryGet(int nodeId, out ResourceNodeView node)
        {
            node = nodeId >= 0 && nodeId < Slots.Count ? Slots[nodeId] : null;
            return node != null;
        }

        // Nodo más cercano cuyo punto de golpe en reposo está dentro de su InteractRange + extraRange.
        // Sin GC; recorre como mucho MaxNodes. includeDepleted = false ignora los agotados.
        public static ResourceNodeView FindNearest(Vector3 position, float extraRange = 0f, bool includeDepleted = false)
        {
            ResourceNodeView best = null;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < Slots.Count; i++)
            {
                var node = Slots[i];
                if (node == null || (!includeDepleted && node.IsDepleted))
                {
                    continue;
                }
                var distance = node.DistanceFromRest(position);
                if (distance <= node.InteractRange + extraRange && distance < bestDistance)
                {
                    best = node;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // Lo llama el propio nodo al destruirse: deja el hueco para que los NodeId no se desplacen.
        internal static void Unregister(ResourceNodeView node)
        {
            var id = node.NodeId;
            if (id >= 0 && id < Slots.Count && ReferenceEquals(Slots[id], node))
            {
                Slots[id] = null;
            }
        }
    }
}
