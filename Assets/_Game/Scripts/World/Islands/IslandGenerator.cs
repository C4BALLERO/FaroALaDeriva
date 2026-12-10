using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Resultado de una generación: islas creadas, hash del contenido y resumen para el log.
    public sealed class IslandGenerationResult
    {
        public int Seed;
        public ulong Hash;
        public int Triangles;
        public readonly List<ProceduralIsland> Islands = new List<ProceduralIsland>();
        // Mallas creadas (las borra quien limpie las islas; static batching crea además las combinadas).
        public readonly List<Mesh> Meshes = new List<Mesh>();
        public string Summary;
    }

    // Generador determinista de islas alrededor del faro (F4-01).
    // Misma semilla + mismo IslandGenConfig = mismas islas exactas (posiciones, mallas, piezas y marcadores)
    // en todas las instancias. Usa solo IslandRandom (nunca UnityEngine.Random). No toca la red ni la física
    // de simulación: crea objetos locales y estáticos.
    //
    // Cada isla se arma con piezas de layout: Base (terreno polar: playa sumergida + arena + cima de vegetación),
    // rocas, palmeras y arbustos; encima, marcadores vacíos (Resource, Chest, EnemySpawn).
    public static class IslandGenerator
    {
        private const float TwoPi = Mathf.PI * 2f;
        // Anillos interiores del terreno (fracción del radio en la línea de agua). El último es la orilla.
        private static readonly float[] InnerRings = { 0.25f, 0.5f, 0.75f, 1f };
        private const int SandSubMesh = 0;
        private const int VegetationSubMesh = 1;

        // Colocación de una isla (plano XZ de mundo, faro en el origen).
        private struct Placement
        {
            public Vector2 Center;
            public float Radius;
            // Orilla mínima y máxima desde el centro (procedurales: Radius ± irregularidad; fijas: las de su prefab).
            public float MinShore;
            public float MaxShore;
        }

        // Forma de una isla: radio por ángulo (armónicos) y perfil de alturas.
        private sealed class Shape
        {
            public float Radius;
            public float Irregularity;
            public float[] Weights = new float[3];
            public float[] Phases = new float[3];
            public float HillHeight;
            // Triángulos del terreno (local) para muestrear la altura exacta de la malla.
            public readonly List<Vector3> Triangles = new List<Vector3>();

            public float RadiusAt(float angle)
            {
                var sum = 0f;
                var total = 0f;
                for (var k = 0; k < Weights.Length; k++)
                {
                    sum += Weights[k] * Mathf.Sin((k + 1) * angle + Phases[k]);
                    total += Weights[k];
                }
                return Radius * (1f + Irregularity * (total > 0f ? sum / total : 0f));
            }

            // Altura del terreno en un punto local (XZ); float.NegativeInfinity fuera de la isla.
            public float SampleHeight(Vector2 p)
            {
                for (var i = 0; i < Triangles.Count; i += 3)
                {
                    var a = Triangles[i];
                    var b = Triangles[i + 1];
                    var c = Triangles[i + 2];
                    var v0 = new Vector2(b.x - a.x, b.z - a.z);
                    var v1 = new Vector2(c.x - a.x, c.z - a.z);
                    var v2 = new Vector2(p.x - a.x, p.y - a.z);
                    var den = v0.x * v1.y - v1.x * v0.y;
                    if (Mathf.Abs(den) < 1e-8f)
                    {
                        continue;
                    }
                    var u = (v2.x * v1.y - v1.x * v2.y) / den;
                    var v = (v0.x * v2.y - v2.x * v0.y) / den;
                    if (u >= -1e-5f && v >= -1e-5f && u + v <= 1f + 1e-5f)
                    {
                        return a.y + u * (b.y - a.y) + v * (c.y - a.y);
                    }
                }
                return float.NegativeInfinity;
            }
        }

        public static IslandGenerationResult Generate(int seed, IslandGenConfig config, Transform parent, bool combineStatic)
        {
            var result = new IslandGenerationResult { Seed = seed };
            var hash = new Fnv64();
            hash.Add(seed);
            var summary = new StringBuilder();
            if (config == null)
            {
                result.Summary = "sin IslandGenConfig";
                return result;
            }

            // Islas fijas (F3-11): siempre las mismas, en su sitio, con los primeros índices. No gastan aleatorios.
            var fixedPlacements = new List<Placement>();
            if (config.fixedIslands != null)
            {
                foreach (var slot in config.fixedIslands)
                {
                    if (slot.prefab == null)
                    {
                        continue;
                    }
                    var index = result.Islands.Count;
                    var island = BuildFixedIsland(index, slot, parent, hash, ref result.Triangles, combineStatic);
                    result.Islands.Add(island);
                    var fixedIsland = island.GetComponent<FixedIsland>();
                    fixedPlacements.Add(new Placement
                    {
                        Center = slot.position,
                        Radius = fixedIsland.WaterlineRadius,
                        MinShore = fixedIsland.MinShoreRadius,
                        MaxShore = fixedIsland.MaxShoreRadius
                    });
                    summary.Append($" [{index}] fija {fixedIsland.IslandId} c=({slot.position.x:F1},{slot.position.y:F1})");
                }
            }
            var fixedCount = result.Islands.Count;

            var rng = new IslandRandom(seed);
            var placements = PlanPlacements(config, rng, summary, fixedPlacements);
            for (var i = 0; i < placements.Count; i++)
            {
                // El stream de cada procedural depende de su orden entre las procedurales (no del índice global)
                var islandRng = rng.Fork(i);
                var index = fixedCount + i;
                var island = BuildIsland(index, placements[i], config, islandRng, parent, hash, ref result.Triangles);
                result.Islands.Add(island);
                foreach (var filter in island.GetComponentsInChildren<MeshFilter>())
                {
                    result.Meshes.Add(filter.sharedMesh);
                }
                if (combineStatic)
                {
                    CombineScenery(island.gameObject);
                }
                PlantFerns(island.gameObject);
                summary.Append($" [{index}] c=({placements[i].Center.x:F1},{placements[i].Center.y:F1}) r={placements[i].Radius:F1}");
            }
            result.Hash = hash.Value;
            result.Summary = $"{result.Islands.Count} islas ({fixedCount} fijas), {result.Triangles} tris:" + summary;
            return result;
        }

        // ---------- Islas fijas (F3-11) ----------

        // Instancia el prefab de la isla fija en su sitio. Sus mallas son assets (no van a result.Meshes) y solo
        // se combinan las piezas (IslandPiece): nodos de recurso y cofres se animan en local y no pueden ser estáticos.
        private static ProceduralIsland BuildFixedIsland(int index, FixedIslandSlot slot, Transform parent, Fnv64 hash,
            ref int triangles, bool combineStatic)
        {
            var fixedIsland = Object.Instantiate(slot.prefab, parent, false);
            var root = fixedIsland.gameObject;
            root.name = $"Isla_{index:00}_{fixedIsland.IslandId}";
            root.transform.localPosition = new Vector3(slot.position.x, 0f, slot.position.y);
            root.transform.localRotation = Quaternion.Euler(0f, slot.yaw, 0f);
            var island = root.GetComponent<ProceduralIsland>();
            island.Setup(index, fixedIsland.WaterlineRadius, fixedIsland.HillHeight);
            island.RebindMarkers();
            fixedIsland.CaptureSourceMeshes();

            hash.Add(fixedIsland.IslandId);
            hash.Add(root.transform.position);
            hash.Add(slot.yaw);
            var pieces = new List<GameObject>();
            foreach (var piece in root.GetComponentsInChildren<IslandPiece>(true))
            {
                if (!UsesBreeze(piece.Kind)) pieces.Add(piece.gameObject);
                if (piece.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                {
                    triangles += CountTriangles(filter.sharedMesh);
                    hash.Add((int)piece.Kind);
                    hash.Add(piece.transform.position);
                    hash.Add(filter.sharedMesh.vertexCount);
                }
            }
            foreach (var marker in island.Markers)
            {
                if (marker == null) continue;
                hash.Add((int)marker.Type);
                hash.Add(marker.transform.position);
            }
            if (combineStatic && pieces.Count > 0)
            {
                StaticBatchingUtility.Combine(pieces.ToArray(), root);
            }
            PlantFerns(root);
            return island;
        }

        // ---------- Colocación ----------

        // fixedPlacements: islas fijas ya colocadas. Cuentan para la separación y para el alcance a nado, pero no
        // para el número de islas procedurales ni se devuelven.
        private static List<Placement> PlanPlacements(IslandGenConfig config, IslandRandom rng, StringBuilder log,
            List<Placement> fixedPlacements)
        {
            var placements = new List<Placement>();
            var blockers = new List<Placement>(fixedPlacements);
            var minCount = Mathf.Min(config.minIslands, config.maxIslands);
            var target = rng.Range(minCount, Mathf.Max(config.minIslands, config.maxIslands) + 1);
            var beachRun = BeachRun(config);
            var irregularity = config.shoreIrregularity;

            for (var i = 0; i < target; i++)
            {
                var placed = false;
                for (var attempt = 0; attempt < config.placementAttempts && !placed; attempt++)
                {
                    var angle = rng.Range(0f, TwoPi);
                    var radius = rng.Range(config.islandDiameter.x, config.islandDiameter.y) * 0.5f;
                    var maxRadius = radius * (1f + irregularity);
                    var minRadius = radius * (1f - irregularity);
                    // La orilla más cercana al faro queda entre shore y shore + (maxRadius - minRadius):
                    // se acota el máximo para que nunca pase del rango de la config
                    var shoreMax = Mathf.Max(config.shoreDistanceFromLighthouse.x,
                        config.shoreDistanceFromLighthouse.y - (maxRadius - minRadius));
                    var shore = rng.Range(config.shoreDistanceFromLighthouse.x, shoreMax);
                    var distance = config.lighthouseRadius + shore + maxRadius;
                    var center = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * distance;

                    // Ni la playa sumergida puede tocar el faro (ni su rampa al balancearse)
                    if (distance - maxRadius - beachRun < config.lighthouseClearRadius)
                    {
                        continue;
                    }

                    var overlaps = false;
                    var reachable = SwimPath(config.rampExit, center, config.lighthouseSwimAroundRadius) - minRadius
                                    <= config.maxSwimDistance;
                    foreach (var other in blockers)
                    {
                        var gap = Vector2.Distance(center, other.Center);
                        if (gap < maxRadius + other.MaxShore + config.minShoreGap)
                        {
                            overlaps = true;
                            break;
                        }
                        if (gap - minRadius - other.MinShore <= config.maxSwimDistance)
                        {
                            reachable = true; // se llega nadando desde otra isla (se recupera estamina en tierra)
                        }
                    }
                    if (overlaps || !reachable)
                    {
                        continue;
                    }
                    var placement = new Placement { Center = center, Radius = radius, MinShore = minRadius, MaxShore = maxRadius };
                    placements.Add(placement);
                    blockers.Add(placement);
                    placed = true;
                }
                if (!placed)
                {
                    log.Append($" (solo caben {placements.Count} de {target})");
                    break;
                }
            }
            return placements;
        }

        // Distancia nadando de a a b rodeando el casco del faro (círculo de radio 'around' en el origen).
        private static float SwimPath(Vector2 a, Vector2 b, float around)
        {
            var ab = b - a;
            var t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(-Vector2.Dot(a, ab) / ab.sqrMagnitude) : 0f;
            if ((a + ab * t).magnitude >= around)
            {
                return ab.magnitude;
            }
            var da = Mathf.Max(a.magnitude, around);
            var db = Mathf.Max(b.magnitude, around);
            var angle = Mathf.Acos(Mathf.Clamp(Vector2.Dot(a, b) / (da * db), -1f, 1f));
            var arc = angle - Mathf.Acos(around / da) - Mathf.Acos(around / db);
            return Mathf.Sqrt(da * da - around * around) + Mathf.Sqrt(db * db - around * around)
                   + around * Mathf.Max(arc, 0f);
        }

        // Anchura horizontal de la playa sumergida (de la orilla al borde del zócalo).
        private static float BeachRun(IslandGenConfig config)
        {
            return config.underwaterBeachDepth / Mathf.Tan(config.underwaterSlope * Mathf.Deg2Rad);
        }

        // ---------- Construcción de una isla ----------

        private static ProceduralIsland BuildIsland(int index, Placement placement, IslandGenConfig config,
            IslandRandom rng, Transform parent, Fnv64 hash, ref int triangles)
        {
            var shape = new Shape
            {
                Radius = placement.Radius,
                Irregularity = config.shoreIrregularity
            };
            for (var k = 0; k < shape.Weights.Length; k++)
            {
                shape.Weights[k] = rng.Range(0.4f, 1f) / (k + 1);
                shape.Phases[k] = rng.Range(0f, TwoPi);
            }
            shape.HillHeight = placement.Radius * rng.Range(config.hillHeightPerRadius.x, config.hillHeightPerRadius.y);
            var yaw = rng.Range(0f, 360f);
            // Bioma (F4-04): sin lista de biomas no gasta aleatorios (la Zona 1 sale igual que antes).
            var biome = config.biomes != null && config.biomes.Length > 0
                ? config.PickBiome(rng.Fork(0xB10E))
                : IslandBiome.Tropical;

            var root = new GameObject($"Isla_{index:00}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(placement.Center.x, 0f, placement.Center.y);
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var island = root.AddComponent<ProceduralIsland>();
            island.Setup(index, placement.Radius, shape.HillHeight);
            island.SetBiome(biome);
            hash.Add(root.transform.position);
            hash.Add(yaw);
            if (biome != IslandBiome.Tropical)
            {
                hash.Add((int)biome);
            }

            // Pieza base: terreno
            var terrain = BuildTerrain(shape, config, rng);
            triangles += CountTriangles(terrain);
            foreach (var v in terrain.vertices)
            {
                hash.Add(v);
            }
            var baseObject = CreatePiece(root.transform, "Base", IslandPieceKind.Base, Vector3.zero, Quaternion.identity,
                terrain, new[] { config.sand, config.vegetation });
            var baseCollider = baseObject.AddComponent<MeshCollider>();
            baseCollider.sharedMesh = terrain;

            var pieces = new GameObject("Piezas").transform;
            pieces.SetParent(root.transform, false);
            var occupied = new List<Vector3>(); // (x, z, radio)

            // Marcadores primero (tienen prioridad sobre la decoración): vacíos, en suelo transitable
            var markers = new GameObject("Marcadores").transform;
            markers.SetParent(root.transform, false);
            var markerIndex = 0;
            var enemyCount = rng.Range(config.enemySpawnsPerIsland.x, config.enemySpawnsPerIsland.y + 1);
            var resourceCount = rng.Range(config.resourcesPerIsland.x, config.resourcesPerIsland.y + 1);
            var hasChest = placement.Radius >= config.chestAlwaysRadius || rng.Chance(config.chestChance);
            for (var i = 0; i < enemyCount; i++)
            {
                AddMarker(island, markers, IslandMarkerType.EnemySpawn, shape, rng, occupied, 0.15f, 0.7f, 0.6f, config, hash, ref markerIndex);
            }
            for (var i = 0; i < resourceCount; i++)
            {
                AddMarker(island, markers, IslandMarkerType.Resource, shape, rng, occupied, 0.15f, 0.75f, config.resourceMarkerRadius, config, hash, ref markerIndex);
            }
            if (hasChest)
            {
                AddMarker(island, markers, IslandMarkerType.Chest, shape, rng, occupied, 0f, 0.5f, 0.6f, config, hash, ref markerIndex);
            }

            // Ruinas o cementerio de barcos (F4-04): otras piezas con las mismas reglas de colocación
            if (biome != IslandBiome.Tropical)
            {
                BuildBiomeProps(biome, placement, shape, config, rng, pieces, occupied, hash, ref triangles);
                return island;
            }

            // Palmeras
            var palmCount = Mathf.Max(1, Mathf.RoundToInt(placement.Radius * config.palmsPerRadius + rng.Range(-0.5f, 0.5f)));
            for (var i = 0; i < palmCount; i++)
            {
                if (!TryPlace(shape, rng, occupied, 0.12f, 0.65f, 0.6f, 0.25f, config.minPropSpacing, out var p, out var h, out var angle))
                {
                    continue;
                }
                var height = rng.Range(config.palmHeight.x, config.palmHeight.y);
                var mesh = IslandMeshes.Palm(rng, height, out _);
                var lean = rng.Range(4f, 14f);
                var heading = angle * Mathf.Rad2Deg + rng.Range(-50f, 50f); // inclinada hacia fuera de la isla
                var rotation = Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(lean, 0f, 0f);
                var go = CreatePiece(pieces, $"Palmera_{i}", IslandPieceKind.Palm, new Vector3(p.x, h - 0.1f, p.y),
                    rotation, mesh, new[] { config.palmTrunk, config.palmLeaves });
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = 0.3f;
                capsule.height = height;
                capsule.center = new Vector3(0f, height * 0.5f, 0f);
                triangles += CountTriangles(mesh);
                HashPiece(hash, IslandPieceKind.Palm, go.transform, mesh);
            }

            // Rocas: la mitad en la orilla (medio sumergidas), el resto tierra adentro
            var rockCount = Mathf.Max(1, Mathf.RoundToInt(placement.Radius * config.rocksPerRadius + rng.Range(-0.5f, 0.5f)));
            for (var i = 0; i < rockCount; i++)
            {
                var size = rng.Range(config.rockSize.x, config.rockSize.y);
                var shoreline = i % 2 == 0;
                if (!TryPlace(shape, rng, occupied, shoreline ? 0.88f : 0.3f, shoreline ? 1.05f : 0.8f,
                        size * 0.6f, shoreline ? -1f : 0.2f, config.minPropSpacing, out var p, out var h, out _))
                {
                    continue;
                }
                var mesh = IslandMeshes.Rock(rng, size, out var extents);
                var rotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
                var go = CreatePiece(pieces, $"Roca_{i}", IslandPieceKind.Rock, new Vector3(p.x, h - extents.y * 0.25f, p.y),
                    rotation, mesh, new[] { config.rock });
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;
                triangles += CountTriangles(mesh);
                HashPiece(hash, IslandPieceKind.Rock, go.transform, mesh);
            }

            // Arbustos (sin collider: se atraviesan)
            var bushCount = Mathf.Max(1, Mathf.RoundToInt(placement.Radius * config.bushesPerRadius + rng.Range(-0.5f, 0.5f)));
            for (var i = 0; i < bushCount; i++)
            {
                var size = rng.Range(config.bushSize.x, config.bushSize.y);
                if (!TryPlace(shape, rng, occupied, 0.1f, 0.8f, size * 0.5f, 0.2f, config.minPropSpacing * 0.6f, out var p, out var h, out _))
                {
                    continue;
                }
                var mesh = IslandMeshes.Bush(rng, size);
                var rotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
                var go = CreatePiece(pieces, $"Arbusto_{i}", IslandPieceKind.Bush, new Vector3(p.x, h - 0.05f, p.y),
                    rotation, mesh, new[] { config.palmLeaves });
                triangles += CountTriangles(mesh);
                HashPiece(hash, IslandPieceKind.Bush, go.transform, mesh);
            }

            return island;
        }

        // ---------- Biomas de la Zona 2 (F4-04) ----------

        // Piezas de ruina o de naufragio (la primera es la "grande" del bioma), y después rocas, musgo y palmeras
        // según los factores del bioma. Mismo TryPlace que la Zona 1: nada pisa marcadores ni otras piezas.
        private static void BuildBiomeProps(IslandBiome biome, Placement placement, Shape shape, IslandGenConfig config,
            IslandRandom rng, Transform pieces, List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var landmarks = Mathf.Max(1, Mathf.RoundToInt(placement.Radius * config.landmarksPerRadius + rng.Range(-0.5f, 0.5f)));
            for (var i = 0; i < landmarks; i++)
            {
                var roll = i == 0 ? 0f : rng.Value();
                if (biome == IslandBiome.SunkenRuins)
                {
                    if (roll < 0.45f) PlaceWall(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                    else if (roll < 0.7f) PlaceColumn(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                    else if (roll < 0.85f) PlaceFallenColumn(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                    else PlaceSlabs(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                }
                else
                {
                    if (roll < 0.3f) PlaceHull(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                    else if (roll < 0.5f) PlaceRibs(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                    else if (roll < 0.75f) PlaceMast(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                    else PlaceCannon(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                }
            }

            // Rocas (la mitad en la orilla) con la piedra de la zona
            var rockCount = Mathf.RoundToInt((placement.Radius * config.rocksPerRadius + rng.Range(-0.5f, 0.5f)) * config.biomeRockFactor);
            for (var i = 0; i < rockCount; i++)
            {
                var size = rng.Range(config.rockSize.x, config.rockSize.y);
                var shoreline = i % 2 == 0;
                if (!TryPlace(shape, rng, occupied, shoreline ? 0.88f : 0.3f, shoreline ? 1.05f : 0.8f,
                        size * 0.6f, shoreline ? -1f : 0.2f, config.minPropSpacing, out var p, out var h, out _))
                {
                    continue;
                }
                var mesh = IslandMeshes.Rock(rng, size, out var extents);
                var go = CreatePiece(pieces, $"Roca_{i}", IslandPieceKind.Rock, new Vector3(p.x, h - extents.y * 0.25f, p.y),
                    Quaternion.Euler(0f, rng.Range(0f, 360f), 0f), mesh, new[] { config.rock });
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;
                triangles += CountTriangles(mesh);
                HashPiece(hash, IslandPieceKind.Rock, go.transform, mesh);
            }

            // Matas de musgo y algas secas (sin collider)
            var bushCount = Mathf.RoundToInt((placement.Radius * config.bushesPerRadius + rng.Range(-0.5f, 0.5f)) * config.biomeBushFactor);
            for (var i = 0; i < bushCount; i++)
            {
                var size = rng.Range(config.bushSize.x, config.bushSize.y) * 0.8f;
                if (!TryPlace(shape, rng, occupied, 0.1f, 0.8f, size * 0.5f, 0.2f, config.minPropSpacing * 0.6f, out var p, out var h, out _))
                {
                    continue;
                }
                var mesh = IslandMeshes.Bush(rng, size);
                var go = CreatePiece(pieces, $"Arbusto_{i}", IslandPieceKind.Bush, new Vector3(p.x, h - 0.1f, p.y),
                    Quaternion.Euler(0f, rng.Range(0f, 360f), 0f), mesh, new[] { config.palmLeaves });
                triangles += CountTriangles(mesh);
                HashPiece(hash, IslandPieceKind.Bush, go.transform, mesh);
            }

            // Alguna palmera superviviente (factor 0 = ninguna)
            var palmCount = Mathf.RoundToInt((placement.Radius * config.palmsPerRadius + rng.Range(-0.5f, 0.5f)) * config.biomePalmFactor);
            for (var i = 0; i < palmCount; i++)
            {
                if (!TryPlace(shape, rng, occupied, 0.12f, 0.65f, 0.6f, 0.25f, config.minPropSpacing, out var p, out var h, out var angle))
                {
                    continue;
                }
                var height = rng.Range(config.palmHeight.x, config.palmHeight.y);
                var mesh = IslandMeshes.Palm(rng, height, out _);
                var rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + rng.Range(-50f, 50f), 0f) * Quaternion.Euler(rng.Range(4f, 14f), 0f, 0f);
                var go = CreatePiece(pieces, $"Palmera_{i}", IslandPieceKind.Palm, new Vector3(p.x, h - 0.1f, p.y),
                    rotation, mesh, new[] { config.palmTrunk, config.palmLeaves });
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = 0.3f;
                capsule.height = height;
                capsule.center = new Vector3(0f, height * 0.5f, 0f);
                triangles += CountTriangles(mesh);
                HashPiece(hash, IslandPieceKind.Palm, go.transform, mesh);
            }
        }

        private static void PlaceWall(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var length = rng.Range(3f, 5.2f);
            var height = rng.Range(1.6f, 3f);
            var mesh = IslandBiomeMeshes.RuinWall(rng, length, height, rng.Range(0.35f, 0.5f), out var extents);
            if (!TryPlace(shape, rng, occupied, 0.1f, 0.7f, extents.x, 0.25f, config.minPropSpacing, out var p, out var h, out var angle))
            {
                DestroyMesh(mesh);
                return;
            }
            // Muro de través a la pendiente (paralelo a la orilla)
            var rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f + rng.Range(-25f, 25f), 0f);
            var go = CreatePiece(pieces, $"Muro_{i}", IslandPieceKind.Wall, new Vector3(p.x, h, p.y), rotation, mesh,
                new[] { Mat(config.ruinBrick, config.rock) });
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Wall, go.transform, mesh);
        }

        private static void PlaceColumn(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var height = rng.Range(2.2f, 4.2f);
            var radius = rng.Range(0.26f, 0.38f);
            var mesh = IslandBiomeMeshes.Column(rng, height, radius);
            if (!TryPlace(shape, rng, occupied, 0.1f, 0.7f, radius * 1.6f, 0.25f, config.minPropSpacing, out var p, out var h, out _))
            {
                DestroyMesh(mesh);
                return;
            }
            var rotation = Quaternion.Euler(rng.Range(-4f, 4f), rng.Range(0f, 360f), rng.Range(-4f, 4f));
            var go = CreatePiece(pieces, $"Columna_{i}", IslandPieceKind.Column, new Vector3(p.x, h, p.y), rotation, mesh,
                new[] { Mat(config.ruinStone, config.rock) });
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = height;
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Column, go.transform, mesh);
        }

        private static void PlaceFallenColumn(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var radius = rng.Range(0.26f, 0.36f);
            var mesh = IslandBiomeMeshes.FallenColumn(rng, rng.Range(2.2f, 3.6f), radius, out var extents);
            if (!TryPlace(shape, rng, occupied, 0.1f, 0.75f, extents.y, 0.2f, config.minPropSpacing, out var p, out var h, out _))
            {
                DestroyMesh(mesh);
                return;
            }
            var go = CreatePiece(pieces, $"ColumnaCaida_{i}", IslandPieceKind.Column, new Vector3(p.x, h - radius * 0.35f, p.y),
                Quaternion.Euler(0f, rng.Range(0f, 360f), 0f), mesh, new[] { Mat(config.ruinStone, config.rock) });
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Column, go.transform, mesh);
        }

        private static void PlaceSlabs(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var area = rng.Range(0.9f, 1.5f);
            var mesh = IslandBiomeMeshes.Slabs(rng, area);
            if (!TryPlace(shape, rng, occupied, 0.05f, 0.55f, area + 0.4f, 0.25f, config.minPropSpacing * 0.6f, out var p, out var h, out _))
            {
                DestroyMesh(mesh);
                return;
            }
            var go = CreatePiece(pieces, $"Losas_{i}", IslandPieceKind.Slab, new Vector3(p.x, h - 0.05f, p.y),
                Quaternion.Euler(0f, rng.Range(0f, 360f), 0f), mesh, new[] { Mat(config.ruinStone, config.rock) });
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Slab, go.transform, mesh);
        }

        private static void PlaceHull(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var length = rng.Range(6f, 8.5f);
            var width = rng.Range(2.4f, 3.2f);
            var height = rng.Range(1.4f, 1.9f);
            var mesh = IslandBiomeMeshes.Hull(rng, length, width, height, out var extents);
            // Varado en la orilla: medio en el agua
            if (!TryPlace(shape, rng, occupied, 0.6f, 0.95f, extents.y * 0.75f, -0.6f, config.minPropSpacing, out var p, out var h, out var angle))
            {
                DestroyMesh(mesh);
                PlaceRibs(i, shape, config, rng, pieces, occupied, hash, ref triangles);
                return;
            }
            // De costado a la orilla (se lee el casco entero), algo escorado y medio enterrado en la arena
            var roll = rng.Range(12f, 28f) * (rng.Chance(0.5f) ? 1f : -1f);
            var rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f + rng.Range(-30f, 30f), 0f)
                           * Quaternion.Euler(rng.Range(-5f, 5f), 0f, roll);
            var go = CreatePiece(pieces, $"Casco_{i}", IslandPieceKind.Hull, new Vector3(p.x, h - height * 0.2f, p.y), rotation,
                mesh, new[] { Mat(config.wreckWood, config.palmTrunk) });
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Hull, go.transform, mesh);
        }

        private static void PlaceRibs(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var mesh = IslandBiomeMeshes.Ribs(rng, rng.Range(3.2f, 5f), rng.Range(1.8f, 2.6f), rng.Range(1f, 1.6f), out var extents);
            if (!TryPlace(shape, rng, occupied, 0.15f, 0.85f, extents.y * 0.8f, 0f, config.minPropSpacing, out var p, out var h, out _))
            {
                DestroyMesh(mesh);
                return;
            }
            var rotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f) * Quaternion.Euler(0f, 0f, rng.Range(-15f, 15f));
            var go = CreatePiece(pieces, $"Costillar_{i}", IslandPieceKind.Ribs, new Vector3(p.x, h - 0.2f, p.y), rotation, mesh,
                new[] { Mat(config.wreckWood, config.palmTrunk) });
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Ribs, go.transform, mesh);
        }

        private static void PlaceMast(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var height = rng.Range(3.5f, 6f);
            var mesh = IslandBiomeMeshes.Mast(rng, height);
            if (!TryPlace(shape, rng, occupied, 0.15f, 0.8f, 0.6f, 0.1f, config.minPropSpacing, out var p, out var h, out var angle))
            {
                DestroyMesh(mesh);
                return;
            }
            var rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + rng.Range(-60f, 60f), 0f) * Quaternion.Euler(rng.Range(10f, 32f), 0f, 0f);
            var go = CreatePiece(pieces, $"Mastil_{i}", IslandPieceKind.Mast, new Vector3(p.x, h, p.y), rotation, mesh,
                new[] { Mat(config.wreckWood, config.palmTrunk) });
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = 0.18f;
            capsule.height = height;
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Mast, go.transform, mesh);
        }

        private static void PlaceCannon(int i, Shape shape, IslandGenConfig config, IslandRandom rng, Transform pieces,
            List<Vector3> occupied, Fnv64 hash, ref int triangles)
        {
            var length = rng.Range(1.4f, 2.1f);
            var radius = rng.Range(0.16f, 0.24f);
            var mesh = IslandBiomeMeshes.Cannon(rng, length, radius);
            if (!TryPlace(shape, rng, occupied, 0.1f, 0.8f, length * 0.6f, 0.2f, config.minPropSpacing, out var p, out var h, out _))
            {
                DestroyMesh(mesh);
                return;
            }
            var go = CreatePiece(pieces, $"Canon_{i}", IslandPieceKind.Cannon, new Vector3(p.x, h - radius * 0.3f, p.y),
                Quaternion.Euler(0f, rng.Range(0f, 360f), rng.Range(-8f, 8f)), mesh, new[] { Mat(config.wreckMetal, config.rock) });
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            triangles += CountTriangles(mesh);
            HashPiece(hash, IslandPieceKind.Cannon, go.transform, mesh);
        }

        private static Material Mat(Material preferred, Material fallback) => preferred != null ? preferred : fallback;

        // Malla descartada (no cupo la pieza). En el editor sin Play (Verify) no se puede usar Destroy.
        private static void DestroyMesh(Mesh mesh)
        {
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }

        private static void AddMarker(ProceduralIsland island, Transform parent, IslandMarkerType type, Shape shape,
            IslandRandom rng, List<Vector3> occupied, float rhoMin, float rhoMax, float clearRadius, IslandGenConfig config,
            Fnv64 hash, ref int markerIndex)
        {
            // clearRadius: radio que el marcador reserva (las piezas y otros marcadores quedan fuera)
            if (!TryPlace(shape, rng, occupied, rhoMin, rhoMax, clearRadius, 0.3f, config.minPropSpacing, out var p, out var h, out var angle))
            {
                return;
            }
            var go = new GameObject($"{type}_{markerIndex}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(p.x, h, p.y);
            go.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f); // mira hacia fuera
            var marker = go.AddComponent<IslandMarker>();
            marker.Setup(type, island.Index, markerIndex);
            island.AddMarker(marker);
            hash.Add((int)type);
            hash.Add(go.transform.position);
            markerIndex++;
        }

        // Busca un sitio libre en coordenadas polares (ángulo, fracción del radio) por encima de minHeight.
        private static bool TryPlace(Shape shape, IslandRandom rng, List<Vector3> occupied, float rhoMin, float rhoMax,
            float radius, float minHeight, float spacing, out Vector2 position, out float height, out float angle)
        {
            const int Attempts = 30;
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                angle = rng.Range(0f, TwoPi);
                // sqrt: reparto uniforme en área
                var rho = Mathf.Sqrt(rng.Range(rhoMin * rhoMin, rhoMax * rhoMax));
                position = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (rho * shape.RadiusAt(angle));
                height = shape.SampleHeight(position);
                if (height < minHeight)
                {
                    continue;
                }
                var free = true;
                foreach (var o in occupied)
                {
                    if (Vector2.Distance(position, new Vector2(o.x, o.y)) < Mathf.Max(spacing, radius + o.z))
                    {
                        free = false;
                        break;
                    }
                }
                if (!free)
                {
                    continue;
                }
                occupied.Add(new Vector3(position.x, position.y, radius));
                return true;
            }
            position = default;
            height = 0f;
            angle = 0f;
            return false;
        }

        // Terreno polar: centro, anillos interiores (cima a orilla) y anillos exteriores (playa sumergida y zócalo).
        // Pendientes: arriba ~ atan(2 * altura/radio) <= 28°, playa sumergida = underwaterSlope (< 40° del criterio).
        private static Mesh BuildTerrain(Shape shape, IslandGenConfig config, IslandRandom rng)
        {
            var segments = config.terrainSegments;
            var tanBeach = Mathf.Tan(config.underwaterSlope * Mathf.Deg2Rad);
            var tanSkirt = Mathf.Tan(config.skirtSlope * Mathf.Deg2Rad);
            var depth = config.underwaterBeachDepth;
            var outerOffsets = new[]
            {
                depth * 0.5f / tanBeach,
                depth / tanBeach,
                depth / tanBeach + (config.skirtDepth - depth) / tanSkirt
            };
            var outerHeights = new[] { -depth * 0.5f, -depth, -config.skirtDepth };
            var ringCount = InnerRings.Length + outerOffsets.Length;
            var nodes = new Vector3[ringCount, segments];

            for (var s = 0; s < segments; s++)
            {
                var angle = s * TwoPi / segments;
                var dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                var shoreRadius = shape.RadiusAt(angle);
                for (var k = 0; k < InnerRings.Length; k++)
                {
                    var rho = InnerRings[k];
                    var y = shape.HillHeight * (1f - rho * rho);
                    if (rho < 1f)
                    {
                        // Ruido limitado por el tamaño de la faceta: nunca crea pendientes imposibles
                        var segmentLength = TwoPi * rho * shoreRadius / segments;
                        var noise = config.terrainNoise * Mathf.Min(1f, segmentLength / 1.5f);
                        y += rng.Range(-noise, noise);
                    }
                    nodes[k, s] = dir * (rho * shoreRadius) + Vector3.up * y;
                }
                for (var k = 0; k < outerOffsets.Length; k++)
                {
                    nodes[InnerRings.Length + k, s] = dir * (shoreRadius + outerOffsets[k]) + Vector3.up * outerHeights[k];
                }
            }

            var builder = new FlatMeshBuilder(2);
            var vegetationHeight = shape.HillHeight * config.vegetationHeightFraction;
            var top = new Vector3(0f, shape.HillHeight + rng.Range(-0.5f, 0.5f) * config.terrainNoise * 0.5f, 0f);

            void Add(Vector3 a, Vector3 b, Vector3 c)
            {
                var sub = (a.y + b.y + c.y) / 3f >= vegetationHeight ? VegetationSubMesh : SandSubMesh;
                builder.Tri(sub, a, b, c, Vector3.up);
                shape.Triangles.Add(a);
                shape.Triangles.Add(b);
                shape.Triangles.Add(c);
            }

            for (var s = 0; s < segments; s++)
            {
                var n = (s + 1) % segments;
                Add(top, nodes[0, s], nodes[0, n]);
                for (var k = 0; k < ringCount - 1; k++)
                {
                    // Diagonal alterna: facetas menos repetitivas
                    if ((s + k) % 2 == 0)
                    {
                        Add(nodes[k, s], nodes[k + 1, s], nodes[k + 1, n]);
                        Add(nodes[k, s], nodes[k + 1, n], nodes[k, n]);
                    }
                    else
                    {
                        Add(nodes[k, s], nodes[k + 1, s], nodes[k, n]);
                        Add(nodes[k, n], nodes[k + 1, s], nodes[k + 1, n]);
                    }
                }
            }
            return builder.ToMesh("Isla_Base");
        }

        // ---------- Utilidades ----------

        private static GameObject CreatePiece(Transform parent, string name, IslandPieceKind kind, Vector3 localPosition,
            Quaternion localRotation, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            go.AddComponent<IslandPiece>().Setup(kind);
            return go;
        }

        private static bool UsesBreeze(IslandPieceKind kind)
        {
            return kind == IslandPieceKind.Palm || kind == IslandPieceKind.Bush;
        }

        // Cada planta necesita su pivote original para que el viento deje las raíces quietas.
        private static void CombineScenery(GameObject root)
        {
            var batch = new List<GameObject>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.TryGetComponent<IslandPiece>(out var piece) || !UsesBreeze(piece.Kind))
                    batch.Add(filter.gameObject);
            }
            if (batch.Count != 0) StaticBatchingUtility.Combine(batch.ToArray(), root);
        }

        private static GameObject fernPrefab;
        private static GameObject[] woodlandPrefabs;

        private static void PlantFerns(GameObject root)
        {
            if (fernPrefab == null) fernPrefab = Resources.Load<GameObject>("HelechoCostero");
            if (woodlandPrefabs == null)
            {
                woodlandPrefabs = Resources.LoadAll<GameObject>("Sotobosque");
                System.Array.Sort(woodlandPrefabs, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            int variant = Mathf.Abs(Mathf.RoundToInt(root.transform.position.x + root.transform.position.z));

            int index = 0;
            foreach (var piece in root.GetComponentsInChildren<IslandPiece>())
            {
                if (piece.Kind != IslandPieceKind.Bush) continue;
                int slot = index++ % 3;
                var prefab = fernPrefab;
                if (slot == 2) continue;
                if (slot == 1)
                {
                    if (woodlandPrefabs.Length == 0) continue;
                    prefab = woodlandPrefabs[variant++ % woodlandPrefabs.Length];
                }
                if (prefab == null) continue;
                var decoration = Object.Instantiate(prefab, piece.transform, false);
                float angle = index * 137.5f;
                decoration.transform.localRotation = Quaternion.Euler(0, angle, 0);
                var bounds = piece.GetComponent<MeshFilter>().sharedMesh.bounds;
                float clearance = Mathf.Max(bounds.extents.x, bounds.extents.z) + .44f;
                decoration.transform.localPosition = decoration.transform.localRotation * new Vector3(clearance, 0, 0);
                decoration.transform.localScale = Vector3.one * (.78f + (index % 5) * .08f);
            }
        }
        private static int CountTriangles(Mesh mesh)
        {
            var count = 0;
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                count += (int)mesh.GetIndexCount(i) / 3;
            }
            return count;
        }

        private static void HashPiece(Fnv64 hash, IslandPieceKind kind, Transform piece, Mesh mesh)
        {
            hash.Add((int)kind);
            hash.Add(piece.position);
            hash.Add(piece.rotation.eulerAngles);
            hash.Add(mesh.vertexCount);
            foreach (var v in mesh.vertices)
            {
                hash.Add(v);
            }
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

            // Texto (ids de islas fijas): carácter a carácter, igual en cualquier plataforma.
            public void Add(string value)
            {
                foreach (var c in value ?? string.Empty)
                {
                    Add((int)c);
                }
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
