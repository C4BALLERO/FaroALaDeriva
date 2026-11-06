using System.Collections.Generic;
using FaroALaDeriva.World.Islands;
using UnityEngine;
using UnityEngine.AI;

namespace FaroALaDeriva.Enemies
{
    // NavMesh en tiempo de ejecución de las islas procedurales (solo host: la IA solo corre allí).
    // Una NavMeshData por isla, construida con sus colliders (terreno, palmeras, rocas) y recortada por
    // debajo a minWalkableHeight sobre el nivel medio del mar: los enemigos nunca entran al agua.
    // No usa NavMeshAgent: EnemyNavigator consulta rutas y mueve el transform en FixedUpdateNetwork.
    public static class IslandNavMesh
    {
        private struct IslandInfo
        {
            public int Index;
            public Vector2 Center;
            public float Radius;
        }

        private static readonly List<NavMeshDataInstance> Instances = new List<NavMeshDataInstance>();
        private static readonly List<NavMeshData> Data = new List<NavMeshData>();
        private static readonly List<IslandInfo> Islands = new List<IslandInfo>();
        private static readonly List<NavMeshBuildSource> Sources = new List<NavMeshBuildSource>();
        private static readonly List<NavMeshBuildMarkup> Markups = new List<NavMeshBuildMarkup>();

        public static bool IsBuilt { get; private set; }
        public static int AgentTypeId { get; private set; }
        public static NavMeshQueryFilter Filter { get; private set; }
        public static int IslandCount => Islands.Count;

        // Construye (o reconstruye) la NavMesh de todas las islas. Devuelve los ms que tardó.
        public static float Build(IReadOnlyList<ProceduralIsland> islands, IslandEnemySpawnConfig config)
        {
            Clear();
            var watch = System.Diagnostics.Stopwatch.StartNew();

            // Ajustes del tipo de agente 0 con las medidas de los ecos pequeños (no toca los ajustes del proyecto)
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = config.navAgentRadius;
            settings.agentHeight = config.navAgentHeight;
            settings.agentClimb = config.navAgentClimb;
            settings.agentSlope = config.navAgentSlope;
            AgentTypeId = settings.agentTypeID;
            Filter = new NavMeshQueryFilter { agentTypeID = AgentTypeId, areaMask = NavMesh.AllAreas };

            foreach (var island in islands)
            {
                if (island == null)
                {
                    continue;
                }
                var root = island.transform;
                Sources.Clear();
                NavMeshBuilder.CollectSources(root, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, Markups, Sources);

                // Caja en coordenadas de mundo: solo lo que queda por encima del agua
                var center = root.position;
                var half = island.Radius * 1.5f + 2f;
                var bottom = config.minWalkableHeight;
                var top = island.HillHeight + 4f;
                var bounds = new Bounds(new Vector3(center.x, (bottom + top) * 0.5f, center.z),
                    new Vector3(half * 2f, top - bottom, half * 2f));

                var data = NavMeshBuilder.BuildNavMeshData(settings, Sources, bounds, Vector3.zero, Quaternion.identity);
                if (data == null)
                {
                    Debug.LogWarning($"[EnemyNav] No se pudo construir la NavMesh de {island.name}.");
                    continue;
                }
                data.name = "NavMesh_" + island.name;
                Data.Add(data);
                Instances.Add(NavMesh.AddNavMeshData(data));
                Islands.Add(new IslandInfo { Index = island.Index, Center = new Vector2(center.x, center.z), Radius = island.Radius });
            }
            IsBuilt = Islands.Count > 0;
            return (float)watch.Elapsed.TotalMilliseconds;
        }

        public static void Clear()
        {
            foreach (var instance in Instances)
            {
                instance.Remove();
            }
            Instances.Clear();
            foreach (var data in Data)
            {
                if (data != null)
                {
                    Object.Destroy(data);
                }
            }
            Data.Clear();
            Islands.Clear();
            IsBuilt = false;
        }

        // Proyecta un punto sobre la NavMesh (dentro de maxDistance).
        public static bool Sample(Vector3 position, float maxDistance, out Vector3 result)
        {
            if (IsBuilt && NavMesh.SamplePosition(position, out var hit, maxDistance, Filter))
            {
                result = hit.position;
                return true;
            }
            result = position;
            return false;
        }

        // Isla (ProceduralIsland.Index) a la que pertenece un punto: la más cercana en proporción a su radio,
        // si está dentro de su orilla (irregular: hasta +40 % del radio medio) más un margen. -1 si ninguna.
        public static int FindIsland(Vector3 position, float margin = 1.5f)
        {
            var p = new Vector2(position.x, position.z);
            var best = -1;
            var bestRatio = float.MaxValue;
            foreach (var info in Islands)
            {
                var distance = (p - info.Center).magnitude;
                if (distance > info.Radius * 1.4f + margin)
                {
                    continue;
                }
                var ratio = distance / Mathf.Max(0.1f, info.Radius);
                if (ratio < bestRatio)
                {
                    bestRatio = ratio;
                    best = info.Index;
                }
            }
            return best;
        }

    }
}
