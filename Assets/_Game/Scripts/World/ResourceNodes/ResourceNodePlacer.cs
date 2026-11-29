using System.Collections.Generic;
using System.Text;
using FaroALaDeriva.World.Islands;
using UnityEngine;

namespace FaroALaDeriva.World.ResourceNodes
{
    // Resultado de una colocación: nodos por NodeId, hash y resumen para el log.
    public sealed class ResourceNodePlacement
    {
        public readonly List<ResourceNodeView> Nodes = new List<ResourceNodeView>();
        public ulong Hash;
        public int IslandNodes;
        public int Trees;
        public int Rocks;
        public int Metal; // vetas de metal (F4-04), incluidas en Rocks
        public int Debris;
        public int Plants;
        public string Summary;
    }

    // Colocación determinista de los nodos de recurso (F2-05) a partir de la semilla de las islas.
    // Misma semilla + mismas islas + mismo ResourceNodeLayout = mismos nodos, en el mismo orden, en todas las
    // instancias. Usa solo IslandRandom (nunca UnityEngine.Random). Crea objetos locales (sin NetworkObject).
    //
    // NodeId: primero los nodos de isla (islas por Index, y dentro de cada una los marcadores Resource en orden),
    // después los restos flotantes en orden de colocación. Es el índice en ResourceNodeRegistry.
    public static class ResourceNodePlacer
    {
        // Sales de los streams (independientes de los que usa IslandGenerator).
        private const int IslandSalt = 0x5E50;
        private const int DebrisSalt = 0x0DEB;

        private static readonly List<IslandMarker> Markers = new List<IslandMarker>();

        // islandParent: los nodos de isla van dentro de cada isla (hijo "Recursos"), así la NavMesh de la isla
        // ve sus colliders y se borran con ella. seaParent: padre de los restos flotantes.
        public static ResourceNodePlacement Place(int seed, IReadOnlyList<ProceduralIsland> islands,
            IslandGenConfig islandConfig, ResourceNodeLayout layout, Transform seaParent)
        {
            return Place(seed, islands, islandConfig, layout, seaParent, Vector2.zero);
        }

        // origin (F4-04): centro de la zona (dónde estaba el faro al generar). La Zona 1 está en el origen: mismo
        // resultado y mismo hash que la versión sin origen.
        public static ResourceNodePlacement Place(int seed, IReadOnlyList<ProceduralIsland> islands,
            IslandGenConfig islandConfig, ResourceNodeLayout layout, Transform seaParent, Vector2 origin)
        {
            var result = new ResourceNodePlacement();
            var hash = new Fnv64();
            hash.Add(seed);
            if (layout == null || islands == null)
            {
                result.Summary = "sin ResourceNodeLayout";
                return result;
            }
            var log = new StringBuilder();

            // ---------- Nodos de isla ----------
            var vegetationFraction = islandConfig != null ? islandConfig.vegetationHeightFraction : 0.45f;
            foreach (var island in islands)
            {
                if (island == null)
                {
                    continue;
                }
                // Isla fija (F3-11): sus nodos ya están colocados en el prefab; solo se les da NodeId en su orden
                var fixedIsland = island.GetComponent<FixedIsland>();
                if (fixedIsland != null)
                {
                    var fixedHere = RegisterFixedNodes(fixedIsland, island, result, hash, log);
                    result.IslandNodes += fixedHere;
                    log.Append($" [{island.Index}]{fixedHere}f");
                    continue;
                }
                Markers.Clear();
                island.GetMarkers(IslandMarkerType.Resource, Markers);
                if (Markers.Count == 0)
                {
                    continue;
                }
                var rng = new IslandRandom(seed).Fork(IslandSalt + island.Index);
                var parent = new GameObject("Recursos").transform;
                parent.SetParent(island.transform, false);
                var placedHere = 0;
                for (var k = 0; k < Markers.Count; k++)
                {
                    // Siempre las mismas tiradas por marcador: cambiar una lista de prefabs no desplaza las demás
                    var typeRoll = rng.Value();
                    var variantRoll = rng.Value();
                    var yaw = rng.Range(0f, 360f);
                    var scale = rng.Range(layout.scaleRange.x, layout.scaleRange.y);
                    if (result.Nodes.Count >= ResourceNodeRegistry.MaxNodes)
                    {
                        log.Append(" (límite de nodos)");
                        break;
                    }

                    var ensured = layout.ensureTreeAndRock && Markers.Count >= 2 && k < 2;
                    var isTree = ensured
                        ? k == 0
                        : typeRoll < layout.treeChance;
                    // Metal (F4-04): sin tiradas nuevas (con metalChance 0 y sin ensureMetal sale lo mismo que antes)
                    var hasMetal = layout.metalPrefabs != null && layout.metalPrefabs.Length > 0;
                    var isMetal = !isTree && hasMetal && (ensured
                        ? layout.ensureMetal
                        : typeRoll >= 1f - layout.metalChance);
                    var marker = Markers[k];
                    var position = marker.transform.position;
                    ResourceNodeView[] pool;
                    if (isTree)
                    {
                        var onVegetation = position.y >= island.HillHeight * vegetationFraction;
                        pool = onVegetation ? Fallback(layout.vegetationTreePrefabs, layout.sandTreePrefabs)
                            : Fallback(layout.sandTreePrefabs, layout.vegetationTreePrefabs);
                    }
                    else
                    {
                        pool = isMetal ? layout.metalPrefabs : layout.rockPrefabs;
                    }
                    var variant = Pick(pool, variantRoll);
                    if (variant < 0)
                    {
                        continue;
                    }
                    position.y -= layout.groundSink;
                    var node = Spawn(pool[variant], parent, position, Quaternion.Euler(0f, yaw, 0f), scale);
                    node.Initialize(result.Nodes.Count, island.Index, marker.Index);
                    AddToHash(hash, node, variant, yaw, scale);
                    result.Nodes.Add(node);
                    placedHere++;
                    if (isTree) result.Trees++; else result.Rocks++;
                    if (isMetal) result.Metal++;
                }
                result.IslandNodes += placedHere;
                log.Append($" [{island.Index}]{placedHere}");
            }

            // ---------- Restos flotantes ----------
            var debrisRng = new IslandRandom(seed).Fork(DebrisSalt);
            var target = debrisRng.Range(Mathf.Min(layout.floatingDebrisCount.x, layout.floatingDebrisCount.y),
                Mathf.Max(layout.floatingDebrisCount.x, layout.floatingDebrisCount.y) + 1);
            var placedDebris = new List<Vector2>();
            for (var i = 0; i < target; i++)
            {
                if (result.Nodes.Count >= ResourceNodeRegistry.MaxNodes)
                {
                    log.Append(" (límite de nodos)");
                    break;
                }
                var near = i < layout.debrisNearLighthouse;
                var range = near ? layout.nearLighthouseDistance : layout.debrisDistance;
                if (!TryPlaceDebris(debrisRng, range, near, islands, islandConfig, layout, placedDebris, origin, out var point))
                {
                    log.Append($" (resto {i} sin sitio)");
                    continue;
                }
                var variantRoll = debrisRng.Value();
                var yaw = debrisRng.Range(0f, 360f);
                var variant = Pick(layout.debrisPrefabs, variantRoll);
                if (variant < 0)
                {
                    continue;
                }
                placedDebris.Add(point);
                var node = Spawn(layout.debrisPrefabs[variant], seaParent, new Vector3(origin.x + point.x, 0f, origin.y + point.y),
                    Quaternion.Euler(0f, yaw, 0f), 1f);
                node.Initialize(result.Nodes.Count, -1, result.Debris);
                var motion = node.GetComponent<FloatingDebrisMotion>();
                if (motion != null)
                {
                    motion.SetRest(node.NodeId * 0.37f);
                }
                AddToHash(hash, node, variant, yaw, 1f);
                result.Nodes.Add(node);
                result.Debris++;
            }

            result.Hash = hash.Value;
            result.Summary = $"{result.Nodes.Count} nodos: {result.Trees} árboles, {result.Rocks} rocas ({result.Metal} de metal), " +
                             $"{result.Plants} plantas de fibra, {result.Debris} restos; por isla{log}";
            return result;
        }

        // Nodos de una isla fija: los del prefab, en el orden de FixedIsland.ResourceNodes (variante 0, sin giro ni
        // escala aleatorios). SlotIndex = posición en esa lista.
        private static int RegisterFixedNodes(FixedIsland fixedIsland, ProceduralIsland island,
            ResourceNodePlacement result, Fnv64 hash, StringBuilder log)
        {
            var placed = 0;
            var nodes = fixedIsland.ResourceNodes;
            for (var k = 0; k < nodes.Count; k++)
            {
                var node = nodes[k];
                if (node == null)
                {
                    continue;
                }
                if (result.Nodes.Count >= ResourceNodeRegistry.MaxNodes)
                {
                    log.Append(" (límite de nodos)");
                    break;
                }
                node.Initialize(result.Nodes.Count, island.Index, k);
                // El hash antes de SetRest: el balanceo de las algas cambia el giro según la hora del agua
                AddToHash(hash, node, 0, node.transform.eulerAngles.y, node.transform.lossyScale.y);
                var motion = node.GetComponent<FloatingDebrisMotion>();
                if (motion != null)
                {
                    motion.SetRest(node.NodeId * 0.37f);
                }
                result.Nodes.Add(node);
                placed++;
                switch (node.NodeType)
                {
                    case ResourceNodeType.Tree: result.Trees++; break;
                    case ResourceNodeType.Rock: result.Rocks++; break;
                    case ResourceNodeType.Plant: result.Plants++; break;
                    default: result.Debris++; break;
                }
            }
            return placed;
        }

        // Radio máximo de la orilla de una isla (las fijas lo dan; las procedurales, radio medio + irregularidad).
        private static float MaxShore(ProceduralIsland island, float irregularity)
        {
            return island.TryGetComponent<FixedIsland>(out var fixedIsland)
                ? fixedIsland.MaxShoreRadius
                : island.Radius * (1f + irregularity);
        }

        private static float MinShore(ProceduralIsland island, float irregularity)
        {
            return island.TryGetComponent<FixedIsland>(out var fixedIsland)
                ? fixedIsland.MinShoreRadius
                : island.Radius * (1f - irregularity);
        }

        // Rechazo en un anillo alrededor del faro: lejos de las orillas y de otros restos, y alcanzable nadando.
        // Todo en coordenadas relativas al centro de la zona (origin); 'point' sale relativo.
        private static bool TryPlaceDebris(IslandRandom rng, Vector2 range, bool nearLighthouse,
            IReadOnlyList<ProceduralIsland> islands, IslandGenConfig config, ResourceNodeLayout layout,
            List<Vector2> placed, Vector2 origin, out Vector2 point)
        {
            var irregularity = config != null ? config.shoreIrregularity : 0.2f;
            var rampExit = config != null ? config.rampExit : new Vector2(8.2f, -8.2f);
            var hull = config != null ? config.lighthouseSwimAroundRadius : 7.5f;
            var minDistance = Mathf.Max(range.x, config != null ? config.lighthouseClearRadius + 1f : 15f);
            var maxDistance = Mathf.Max(minDistance, range.y);
            for (var attempt = 0; attempt < layout.debrisPlacementAttempts; attempt++)
            {
                var angle = rng.Range(0f, Mathf.PI * 2f);
                // sqrt: reparto uniforme en área del anillo
                var distance = Mathf.Sqrt(rng.Range(minDistance * minDistance, maxDistance * maxDistance));
                point = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * distance;

                var ok = true;
                var swim = float.MaxValue;
                foreach (var island in islands)
                {
                    if (island == null) continue;
                    var center = new Vector2(island.transform.position.x, island.transform.position.z) - origin;
                    var gap = Vector2.Distance(point, center);
                    if (gap < MaxShore(island, irregularity) + layout.debrisShoreClearance)
                    {
                        ok = false;
                        break;
                    }
                    swim = Mathf.Min(swim, gap - MinShore(island, irregularity));
                }
                if (!ok)
                {
                    continue;
                }
                foreach (var other in placed)
                {
                    if (Vector2.Distance(point, other) < layout.debrisMinSpacing)
                    {
                        ok = false;
                        break;
                    }
                }
                if (!ok)
                {
                    continue;
                }
                // Desde la rampa: en línea recta sin cruzar el casco del faro
                var fromRamp = ClearOfHull(rampExit, point, hull) ? Vector2.Distance(rampExit, point) : float.MaxValue;
                var reachable = nearLighthouse ? fromRamp <= layout.debrisMaxSwim
                    : Mathf.Min(fromRamp, swim) <= layout.debrisMaxSwim;
                if (!reachable)
                {
                    continue;
                }
                return true;
            }
            point = default;
            return false;
        }

        // El segmento a-b no entra en el círculo de radio r centrado en el origen.
        private static bool ClearOfHull(Vector2 a, Vector2 b, float r)
        {
            var ab = b - a;
            var t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(-Vector2.Dot(a, ab) / ab.sqrMagnitude) : 0f;
            return (a + ab * t).magnitude >= r;
        }

        private static ResourceNodeView[] Fallback(ResourceNodeView[] preferred, ResourceNodeView[] other)
        {
            return preferred != null && preferred.Length > 0 ? preferred : other;
        }

        // Índice de variante a partir de una tirada [0, 1); -1 si la lista está vacía o el prefab falta.
        private static int Pick(ResourceNodeView[] pool, float roll)
        {
            if (pool == null || pool.Length == 0)
            {
                return -1;
            }
            var index = Mathf.Min((int)(roll * pool.Length), pool.Length - 1);
            return pool[index] != null ? index : -1;
        }

        private static ResourceNodeView Spawn(ResourceNodeView prefab, Transform parent, Vector3 position,
            Quaternion rotation, float scale)
        {
            var node = Object.Instantiate(prefab, position, rotation, parent);
            node.transform.localScale = prefab.transform.localScale * scale;
            return node;
        }

        private static void AddToHash(Fnv64 hash, ResourceNodeView node, int variant, float yaw, float scale)
        {
            hash.Add(node.NodeId);
            hash.Add((int)node.NodeType);
            hash.Add(node.IslandIndex);
            hash.Add(node.SlotIndex);
            hash.Add(variant);
            hash.Add(node.RestPosition);
            hash.Add(yaw);
            hash.Add(scale);
        }

        // FNV-1a de 64 bits sobre valores cuantizados a 1 mm (para comparar instancias en los logs).
        private sealed class Fnv64
        {
            public ulong Value { get; private set; } = 14695981039346656037UL;

            public void Add(int value)
            {
                unchecked
                {
                    for (var i = 0; i < 4; i++)
                    {
                        Value ^= (byte)(value >> (i * 8));
                        Value *= 1099511628211UL;
                    }
                }
            }

            public void Add(float value)
            {
                Add(Mathf.RoundToInt(value * 1000f));
            }

            public void Add(Vector3 value)
            {
                Add(value.x);
                Add(value.y);
                Add(value.z);
            }
        }
    }
}
