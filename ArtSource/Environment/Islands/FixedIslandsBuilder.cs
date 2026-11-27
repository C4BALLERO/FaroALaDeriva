// Faro a la Deriva - F3-11. Islas especiales fijas de la Zona 1: Playa tropical y Arrecife.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Art/Environment/Islands/M_Isla_Coral.mat, M_Isla_CoralTurquesa.mat (Simple Lit, paleta Zona 1)
//   Assets/_Game/Art/Environment/ResourceNodes/M_Nodo_Alga.mat
//   Assets/_Game/Art/Environment/Islands/Fixed/Meshes/*.asset    (mallas low-poly por código, deterministas)
//   Assets/_Game/Data/ResourceNodes/Nodo_Fibra.asset              (ResourceNodeData: Fibra, red o a mano)
//   Assets/_Game/Prefabs/World/ResourceNodes/Nodo_Fibra_Planta.prefab, Nodo_Fibra_Alga.prefab
//   Assets/_Game/Data/World/Chests/CofreIsla_Zona1.asset          (IslandChestLoot)
//   Assets/_Game/Prefabs/World/Islands/Cofre_Isla.prefab           (IslandChest: cuerpo, tapa, punto de uso)
//   Assets/_Game/Prefabs/World/Islands/Isla_PlayaTropical.prefab, Isla_Arrecife.prefab (FixedIsland)
//   Assets/_Game/Data/World/IslandGenConfig.asset: fixedIslands (sitio y giro de las dos islas)
//   Assets/_Game/Scenes/Mar.unity: IslandChestNetState en el NetworkObject de IslandField.
// Reutiliza los materiales de las islas (M_Isla_*) y de los nodos (M_Nodo_Cuerda, M_Nodo_Fleje, M_Nodo_MaderaVieja).
// Orden de builders: ... -> IslandFieldBuilder -> ResourceNodesBuilder -> GatheringBuilder -> ItemsBuilder -> este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Islands/FixedIslandsBuilder.cs" --entry "FixedIslandsBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.
// AVISO (2026-11-27): los visuales de roca, restos, fibra, árboles y palmeras ahora son realistas
// (ArtSource/Environment/Realista/EntornoRealistaSetup.cs). Este builder los rehace low-poly: si se vuelve a ejecutar,
// ejecuta después ese setup.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Items;
using FaroALaDeriva.World.Chests;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FixedIslandsBuilder
{
    const string IslandArtDir = "Assets/_Game/Art/Environment/Islands";
    const string MeshDir = IslandArtDir + "/Fixed/Meshes";
    const string NodeArtDir = "Assets/_Game/Art/Environment/ResourceNodes";
    const string NodeDataDir = "Assets/_Game/Data/ResourceNodes";
    const string NodePrefabDir = "Assets/_Game/Prefabs/World/ResourceNodes";
    const string IslandPrefabDir = "Assets/_Game/Prefabs/World/Islands";
    const string ChestDataDir = "Assets/_Game/Data/World/Chests";
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string ConfigPath = "Assets/_Game/Data/World/IslandGenConfig.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string FieldName = "IslandField";
    const string ShaderName = "Universal Render Pipeline/Simple Lit";

    // style.md 1.6, Zona 1: turquesa arrecife, coral. Alga: verde oliva derivado de la vegetación (sin amarillo).
    const string CoralHex = "#F27C6B";
    const string TurquoiseHex = "#3CC4B4";
    const string AlgaHex = "#6E8B3D";

    // Sitios: a 48 m del faro, la orilla más cercana a ~24 m de su borde y a menos de 30 m a nado desde la rampa.
    // El giro es el rumbo del centro: el -Z local mira al faro (playa de desembarco / canal del arrecife).
    static readonly Vector2 PlayaCenter = Bearing(165f, 48f);
    const float PlayaYaw = 165f;
    static readonly Vector2 ArrecifeCenter = Bearing(62f, 45f);
    const float ArrecifeYaw = 62f;

    static Material sand, vegetation, rock, trunk, leaves, coral, turquoise, alga, rope, band, drift;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";
        foreach (var dir in new[] { MeshDir, NodeDataDir, NodePrefabDir, IslandPrefabDir, ChestDataDir }) EnsureFolder(dir);
        var shader = Shader.Find(ShaderName);
        if (shader == null) return "ABORT: no se encuentra el shader " + ShaderName;

        // ---------- Materiales ----------
        sand = Mat(IslandArtDir + "/M_Isla_Arena.mat");
        vegetation = Mat(IslandArtDir + "/M_Isla_Vegetacion.mat");
        rock = Mat(IslandArtDir + "/M_Isla_Roca.mat");
        trunk = Mat(IslandArtDir + "/M_Isla_Tronco.mat");
        leaves = Mat(IslandArtDir + "/M_Isla_Palmera.mat");
        rope = Mat(NodeArtDir + "/M_Nodo_Cuerda.mat");
        band = Mat(NodeArtDir + "/M_Nodo_Fleje.mat");
        drift = Mat(NodeArtDir + "/M_Nodo_MaderaVieja.mat");
        if (new[] { sand, vegetation, rock, trunk, leaves, rope, band, drift }.Any(m => m == null))
            return "ABORT: faltan materiales de isla o de nodos (IslandFieldBuilder y ResourceNodesBuilder)";
        coral = LoadOrCreateMaterial(IslandArtDir + "/M_Isla_Coral.mat", shader, CoralHex);
        turquoise = LoadOrCreateMaterial(IslandArtDir + "/M_Isla_CoralTurquesa.mat", shader, TurquoiseHex);
        alga = LoadOrCreateMaterial(NodeArtDir + "/M_Nodo_Alga.mat", shader, AlgaHex);
        AssetDatabase.SaveAssets();

        // ---------- Nodo de Fibra ----------
        var fibra = AssetDatabase.LoadAssetAtPath<ItemData>(ItemsDir + "/Fibra.asset");
        if (fibra == null) return "ABORT: falta Fibra.asset (ItemsBuilder)";
        var fiberData = LoadOrCreate<ResourceNodeData>(NodeDataDir + "/Nodo_Fibra.asset");
        // Fibra: 2 por golpe con la red, 1 a mano; 3 golpes; vuelve en medio día. Plantas en tierra y algas en el agua.
        fiberData.EditorSetup(ResourceNodeType.Plant, "Planta de fibra", fibra, 2, 3, ToolType.Net, 1, 1, 240f, 2.5f);
        EditorUtility.SetDirty(fiberData);
        var plantMesh = SaveMesh("Nodo_Fibra_Planta", FiberPlantMesh());
        var plantCut = SaveMesh("Nodo_Fibra_Cortada", FiberCutMesh());
        var algaMesh = SaveMesh("Nodo_Fibra_Alga", AlgaMesh());
        var pPlant = SaveNodePrefab("Nodo_Fibra_Planta", fiberData,
            Visual("Visual_Lleno", plantMesh, new[] { leaves, rope }),
            Visual("Visual_Agotado", plantCut, new[] { leaves, rope }), new Vector3(0f, 0.5f, 0f), false);
        var pAlga = SaveNodePrefab("Nodo_Fibra_Alga", fiberData,
            Visual("Visual_Lleno", algaMesh, new[] { alga, leaves }), null, new Vector3(0f, 0.1f, 0f), true);
        log.AppendLine($"Nodo de Fibra: {Tris(plantMesh)} / {Tris(plantCut)} / {Tris(algaMesh)} tris");

        // ---------- Cofre ----------
        var loot = LoadOrCreate<IslandChestLoot>(ChestDataDir + "/CofreIsla_Zona1.asset");
        var madera = Item("Madera"); var aceite = Item("AceiteDeLuz"); var perla = Item("PerlaDeBruma");
        if (madera == null || aceite == null || perla == null) return "ABORT: faltan items (Madera, AceiteDeLuz, PerlaDeBruma)";
        loot.EditorSetEntries(new[]
        {
            new IslandChestLoot.Entry { item = madera, amount = new Vector2Int(4, 8), chance = 1f },
            new IslandChestLoot.Entry { item = fibra, amount = new Vector2Int(3, 6), chance = 1f },
            new IslandChestLoot.Entry { item = aceite, amount = new Vector2Int(1, 2), chance = 0.75f },
            new IslandChestLoot.Entry { item = perla, amount = new Vector2Int(1, 1), chance = 0.2f }
        });
        EditorUtility.SetDirty(loot);
        var chestBody = SaveMesh("Cofre_Cuerpo", ChestBodyMesh());
        var chestLid = SaveMesh("Cofre_Tapa", ChestLidMesh());
        var chestPrefab = SaveChestPrefab(loot, chestBody, chestLid);
        log.AppendLine($"Cofre: {Tris(chestBody) + Tris(chestLid)} tris");

        // ---------- Piezas compartidas ----------
        var palms = new[] { SaveMesh("Fija_Palmera_A", IslandMeshes.Palm(new IslandRandom(0x1101), 5.4f, out _)),
                            SaveMesh("Fija_Palmera_B", IslandMeshes.Palm(new IslandRandom(0x1102), 4.4f, out _)),
                            SaveMesh("Fija_Palmera_C", IslandMeshes.Palm(new IslandRandom(0x1103), 6.2f, out _)) };
        var bushes = new[] { SaveMesh("Fija_Arbusto_A", IslandMeshes.Bush(new IslandRandom(0x1201), 1.4f)),
                             SaveMesh("Fija_Arbusto_B", IslandMeshes.Bush(new IslandRandom(0x1202), 1.0f)) };
        var rocks = new[] { SaveMesh("Fija_Roca_A", IslandMeshes.Rock(new IslandRandom(0x1301), 1.6f, out _)),
                            SaveMesh("Fija_Roca_B", IslandMeshes.Rock(new IslandRandom(0x1302), 1.1f, out _)),
                            SaveMesh("Fija_Roca_C", IslandMeshes.Rock(new IslandRandom(0x1303), 2.2f, out _)) };
        var corals = new[] { SaveMesh("Fija_Coral_Rama", CoralBranchMesh(new IslandRandom(0x1401))),
                             SaveMesh("Fija_Coral_Cerebro", CoralBrainMesh(new IslandRandom(0x1402))),
                             SaveMesh("Fija_Coral_Abanico", CoralFanMesh(new IslandRandom(0x1403))) };
        var camp = SaveMesh("Fija_Campamento", CampMesh());
        var wreck = SaveMesh("Fija_MastilRoto", WreckMesh());

        var treePalm = AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabDir + "/Nodo_Arbol_Palmera.prefab");
        var treeTropical = AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabDir + "/Nodo_Arbol_Tropical.prefab");
        var rockVein = AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabDir + "/Nodo_Roca_Veta.prefab");
        var rockStack = AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabDir + "/Nodo_Roca_Apilada.prefab");
        if (treePalm == null || treeTropical == null || rockVein == null || rockStack == null)
            return "ABORT: faltan prefabs de nodos (ResourceNodesBuilder)";
        var kit = new Kit
        {
            Palms = palms, Bushes = bushes, Rocks = rocks, Corals = corals, Camp = camp, Wreck = wreck,
            TreePalm = treePalm, TreeTropical = treeTropical, RockVein = rockVein, RockStack = rockStack,
            Plant = pPlant.gameObject, Alga = pAlga.gameObject, Chest = chestPrefab
        };

        // ---------- Islas ----------
        var playa = BuildPlaya(kit, log);
        var arrecife = BuildArrecife(kit, log);
        AssetDatabase.SaveAssets();

        // ---------- Config del generador ----------
        var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        if (config == null) return log + "ABORT: falta IslandGenConfig (IslandFieldBuilder)";
        config.fixedIslands = new[]
        {
            new FixedIslandSlot { prefab = playa, position = PlayaCenter, yaw = PlayaYaw },
            new FixedIslandSlot { prefab = arrecife, position = ArrecifeCenter, yaw = ArrecifeYaw }
        };
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        log.AppendLine($"IslandGenConfig.fixedIslands: Playa ({PlayaCenter.x:F1}, {PlayaCenter.y:F1}) giro {PlayaYaw}, " +
                       $"Arrecife ({ArrecifeCenter.x:F1}, {ArrecifeCenter.y:F1}) giro {ArrecifeYaw}");

        // ---------- Escena ----------
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FieldName);
        if (root == null || root.GetComponent<IslandField>() == null)
        {
            EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            return log + "ABORT: no hay IslandField en Mar.unity (ejecuta IslandFieldBuilder)";
        }
        if (root.GetComponent<IslandChestNetState>() == null)
        {
            root.AddComponent<IslandChestNetState>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("IslandChestNetState añadido a IslandField; Mar.unity guardada");
        }
        else
        {
            log.AppendLine("IslandChestNetState ya estaba (Mar.unity sin cambios)");
        }
        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    class Kit
    {
        public Mesh[] Palms, Bushes, Rocks, Corals;
        public Mesh Camp, Wreck;
        public GameObject TreePalm, TreeTropical, RockVein, RockStack, Plant, Alga, Chest;
    }

    // Isla en construcción: raíz, terreno con collider y listas de lo que se va colgando.
    class Draft
    {
        public GameObject Root;
        public MeshCollider Ground;
        public Transform Pieces, Nodes, Markers;
        public readonly List<IslandMarker> MarkerList = new List<IslandMarker>();
        public readonly List<ResourceNodeView> NodeList = new List<ResourceNodeView>();
        public readonly List<IslandChest> ChestList = new List<IslandChest>();
        public readonly List<Vector3> Occupied = new List<Vector3>(); // (x, z, radio)
        public int PieceTris;
        public string Warnings = "";
    }

    // =====================================================================================
    // Playa tropical: isla grande y alargada de arena, cima baja con vegetación, playa ancha.
    // =====================================================================================
    static FixedIsland BuildPlaya(Kit kit, System.Text.StringBuilder log)
    {
        const int Segments = 44;
        const float A = 17f, B = 11.5f, H = 3.2f;
        float Shore(float t)
        {
            var ellipse = A * B / Mathf.Sqrt(Sq(B * Mathf.Sin(t)) + Sq(A * Mathf.Cos(t)));
            return ellipse * (1f + 0.05f * Mathf.Sin(3f * t + 1.1f) + 0.035f * Mathf.Sin(5f * t + 2.3f));
        }
        // ρ (fracción de la orilla) y perfil (1-ρ²)^1.6: playa casi llana junto al agua, cima suave.
        var inner = new[] { 0.15f, 0.3f, 0.45f, 0.6f, 0.72f, 0.84f, 0.93f, 1f };
        var outerOffset = new[] { 1.5f, 3.5f, 6.2f, 8.2f };
        var outerHeight = new[] { -0.35f, -1.2f, -2.6f, -6f };
        var rng = new IslandRandom(0x2101);
        var nodes = new Vector3[inner.Length + outerOffset.Length, Segments];
        float minR = float.MaxValue, maxR = 0f, sumR = 0f;
        for (var s = 0; s < Segments; s++)
        {
            var t = s * Mathf.PI * 2f / Segments;
            var dir = new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t));
            var r = Shore(t);
            minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r); sumR += r;
            for (var k = 0; k < inner.Length; k++)
            {
                var rho = inner[k];
                var y = H * Mathf.Pow(1f - rho * rho, 1.6f);
                if (rho < 0.99f) y += rng.Range(-0.07f, 0.07f);
                nodes[k, s] = dir * (rho * r) + Vector3.up * y;
            }
            for (var k = 0; k < outerOffset.Length; k++)
                nodes[inner.Length + k, s] = dir * (r + outerOffset[k]) + Vector3.up * outerHeight[k];
        }
        var top = new Vector3(0f, H + 0.05f, 0f);
        var terrain = PolarTerrain("Fija_PlayaTropical_Base", top, nodes, H * 0.42f);
        var mean = sumR / Segments;

        var d = NewDraft("Isla_PlayaTropical", terrain, new[] { sand, vegetation });
        // --- Historia: campamento del náufrago (círculo de piedras, hoguera apagada y troncos) en la playa, a la sombra
        var campPos = Place(d, new Vector2(-7.5f, -1.5f), 2.2f);
        Piece(d, "Campamento", IslandPieceKind.Prop, kit.Camp, new[] { rock, trunk, drift }, campPos, 20f, 1f, null);
        var story = Story(d, Ground(d, new Vector2(-7.5f, -3.4f)), 180f, "Z1_PlayaTropical_Historia",
            "Campamento del náufrago: alguien esperó aquí al faro. F5-10: bitácora + receta clave de la Zona 1.");
        // --- Cofre: junto al campamento, de frente a la playa de desembarco (-Z)
        Chest(d, kit, Place(d, new Vector2(-4.6f, 0.6f), 1.2f), 200f);

        // --- Nodos (orden = NodeId dentro de la isla)
        Node(d, kit.TreePalm, new Vector2(9.5f, -3.5f), 30f);
        Node(d, kit.TreePalm, new Vector2(12.5f, 2.2f), 140f);
        Node(d, kit.TreePalm, new Vector2(-12.2f, -3.2f), 250f);
        Node(d, kit.TreeTropical, new Vector2(-0.8f, 2.8f), 75f);
        Node(d, kit.RockVein, new Vector2(4.2f, 6.5f), 10f);
        Node(d, kit.RockStack, new Vector2(-11.8f, 4.6f), 200f);
        Node(d, kit.Plant, new Vector2(4.8f, -4.2f), 0f);
        Node(d, kit.Plant, new Vector2(8.2f, 2.4f), 120f);
        Node(d, kit.Plant, new Vector2(-2.4f, -6.2f), 240f);

        // --- Marcadores de enemigos (Chispas Grises, F3-03/F3-04)
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(2.5f, -1.2f));
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(-6f, 6.2f));
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(11.5f, -0.4f));

        // --- Decoración: palmeras inclinadas hacia fuera, arbustos en la cima, rocas en la orilla
        var palmSpots = new[] { new Vector2(6.8f, -6.3f), new Vector2(14.6f, -1.6f), new Vector2(10.6f, 5.8f),
            new Vector2(1.6f, 7.9f), new Vector2(-4.5f, -6.8f), new Vector2(-14.6f, 0.6f), new Vector2(-8.6f, 7.4f),
            new Vector2(-10.4f, -6.2f), new Vector2(0.4f, -8.4f) };
        for (var i = 0; i < palmSpots.Length; i++)
            DecorPalm(d, kit, palmSpots[i], i);
        var bushSpots = new[] { new Vector2(1.8f, 1.2f), new Vector2(-3.4f, 4.4f), new Vector2(5.5f, 1.4f),
            new Vector2(-1.2f, -2.8f), new Vector2(3f, 4.2f), new Vector2(-5.4f, 3.6f), new Vector2(7.6f, -0.6f) };
        for (var i = 0; i < bushSpots.Length; i++)
            DecorAt(d, $"Arbusto_{i}", IslandPieceKind.Bush, kit.Bushes[i % 2], new[] { leaves }, bushSpots[i], i * 47f, 0.9f + (i % 3) * 0.15f, 0.7f, -0.05f, false);
        var rockSpots = new[] { new Vector2(16.4f, 1.8f), new Vector2(-15.8f, 3.4f), new Vector2(5.2f, 10.4f),
            new Vector2(-6.2f, -10.3f), new Vector2(12.8f, -7.2f) };
        for (var i = 0; i < rockSpots.Length; i++)
            DecorAt(d, $"Roca_{i}", IslandPieceKind.Rock, kit.Rocks[i % 3], new[] { rock }, rockSpots[i], i * 71f, 1f, 1.1f, -0.3f, true);

        return SaveIsland(d, "Isla_PlayaTropical", "Z1_PlayaTropical", "Playa tropical", mean, maxR, minR,
            maxR + outerOffset[3], H, story, log);
    }

    // =====================================================================================
    // Arrecife: atolón bajo en anillo con laguna; canal hacia el faro (-Z local) para entrar en bote o nadando.
    // =====================================================================================
    const float RingRadius = 13f;      // radio del lomo del anillo
    const float RingCurve = 0.09f;     // y = cresta - k·d² sobre el agua
    const float LagoonFloor = -1.8f;
    const float ChannelCrest = -1.3f;  // fondo del canal (el bote pasa; se cruza nadando)
    const float ChannelHalf = 17f;     // grados de canal a cada lado de -Z (cresta bajo el agua)
    const float ChannelBlend = 44f;

    // Cresta del lomo en tierra (sin canal) y peso de tierra (0 en el canal, 1 lejos de él).
    static float LandCrest(float tDeg)
    {
        var t = tDeg * Mathf.Deg2Rad;
        return 1.12f + 0.24f * Mathf.Sin(2f * t + 0.7f) + 0.1f * Mathf.Sin(5f * t + 1.3f);
    }

    static float LandWeight(float tDeg)
    {
        var off = Mathf.Abs(Mathf.DeltaAngle(tDeg, 180f)); // distancia angular al canal
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ChannelHalf, ChannelHalf + ChannelBlend, off));
    }

    // Altura en (d, rumbo): mezcla de dos perfiles completos (canal sumergido y anillo de tierra). Mezclar perfiles y
    // no la cresta evita que la orilla salte de golpe cuando la cresta pasa por 0 (pendientes > 40° en la transición).
    static float AtollHeight(float d, float tDeg) =>
        Mathf.Lerp(RingHeight(d, ChannelCrest), RingHeight(d, LandCrest(tDeg)), LandWeight(tDeg));

    static float Crest(float tDeg) => AtollHeight(0f, tDeg);

    // Distancia del lomo a la orilla (y = 0) hacia fuera (side = 1) o hacia la laguna (side = -1). 0 si el lomo está bajo el agua.
    static float ShoreOffset(float tDeg, float side)
    {
        if (AtollHeight(0f, tDeg) <= 0f) return 0f;
        var d = 0f;
        while (d < 8f && AtollHeight(side * (d + 0.02f), tDeg) > 0f) d += 0.02f;
        return d;
    }

    // Altura del atolón en (distancia al lomo d, cresta c). d < 0: hacia la laguna.
    static float RingHeight(float d, float c)
    {
        var tan24 = Mathf.Tan(24f * Mathf.Deg2Rad);
        float y;
        var a = Mathf.Abs(d);
        if (c > 0f)
        {
            var hw = Mathf.Sqrt(c / RingCurve);
            y = a <= hw ? c - RingCurve * d * d : -tan24 * (a - hw);
        }
        else
        {
            y = c - tan24 * a;
        }
        if (d < 0f) return Mathf.Max(y, LagoonFloor);
        if (y < -2.6f)
        {
            // zócalo exterior a 60° bajo la playa sumergida
            var u = (-2.6f - y) / tan24;
            y = Mathf.Max(-6f, -2.6f - Mathf.Tan(60f * Mathf.Deg2Rad) * u);
        }
        return y;
    }

    static FixedIsland BuildArrecife(Kit kit, System.Text.StringBuilder log)
    {
        const int Segments = 90;
        var rng = new IslandRandom(0x2201);
        var tan24 = Mathf.Tan(24f * Mathf.Deg2Rad);
        // Radios de muestra relativos al ancho del lomo (los del perfil de tierra, también en el canal)
        float[] Offsets(float hw) => new[]
        {
            -(hw + -LagoonFloor / tan24), -(hw + 2.7f), -(hw + 1.35f), -hw, -hw * 0.66f, -hw * 0.33f, 0f,
            hw * 0.33f, hw * 0.66f, hw, hw + 1.5f, hw + 3.5f, hw + 2.6f / tan24, hw + 2.6f / tan24 + 3.4f / Mathf.Tan(60f * Mathf.Deg2Rad)
        };
        var ringCount = Offsets(1f).Length;
        var nodes = new Vector3[ringCount, Segments];
        float minR = float.MaxValue, maxR = 0f, sumR = 0f, footprint = 0f;
        for (var s = 0; s < Segments; s++)
        {
            var tDeg = s * 360f / Segments;
            var t = tDeg * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t));
            var hwSample = Mathf.Sqrt(LandCrest(tDeg) / RingCurve);
            var offsets = Offsets(hwSample);
            for (var k = 0; k < ringCount; k++)
            {
                var y = AtollHeight(offsets[k], tDeg);
                if (y > 0.2f && Mathf.Abs(offsets[k]) < hwSample * 0.8f) y += rng.Range(-0.05f, 0.05f);
                nodes[k, s] = dir * (RingRadius + offsets[k]) + Vector3.up * y;
            }
            // Orilla exterior real (y = 0) en este rumbo
            var shore = RingRadius + ShoreOffset(tDeg, 1f);
            minR = Mathf.Min(minR, shore); maxR = Mathf.Max(maxR, shore); sumR += shore;
            footprint = Mathf.Max(footprint, RingRadius + offsets[ringCount - 1]);
        }
        var center = new Vector3(0f, LagoonFloor, 0f);
        var terrain = PolarTerrain("Fija_Arrecife_Base", center, nodes, 0.95f);
        var mean = sumR / Segments;

        var d = NewDraft("Isla_Arrecife", terrain, new[] { sand, vegetation });
        Vector2 P(float deg, float dr) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * (RingRadius + dr);

        // --- Historia: mástil roto de un bote varado en el lado opuesto al canal (+Z), mirando a la laguna
        var wreckPos = Place(d, P(8f, 0.6f), 2f);
        Piece(d, "MastilRoto", IslandPieceKind.Prop, kit.Wreck, new[] { drift, rope }, wreckPos, 190f, 1f, null);
        var story = Story(d, Ground(d, P(-4f, -0.8f)), 180f, "Z1_Arrecife_Historia",
            "Bote varado con el mástil roto en el arrecife. F5-10: bitácora + receta clave de la Zona 1.");
        // --- Cofre: junto al bote varado, de frente a la laguna
        Chest(d, kit, Place(d, P(-14f, -0.4f), 1.2f), 180f + (-14f));

        // --- Nodos
        Node(d, kit.TreePalm, P(48f, 0.2f), 20f);
        Node(d, kit.TreePalm, P(-62f, 0.3f), 200f);
        Node(d, kit.RockVein, P(96f, 0.4f), 60f);
        Node(d, kit.RockStack, P(-108f, 0.2f), 300f);
        Node(d, kit.Plant, P(-36f, 1.2f), 90f);
        // Algas: flotan en la laguna (fibra nadando, desde la orilla o desde el bote)
        NodeAt(d, kit.Alga, new Vector3(P(30f, -6.4f).x, 0f, P(30f, -6.4f).y), 0f);
        NodeAt(d, kit.Alga, new Vector3(P(150f, -7.2f).x, 0f, P(150f, -7.2f).y), 130f);
        NodeAt(d, kit.Alga, new Vector3(P(-120f, -6.8f).x, 0f, P(-120f, -6.8f).y), 250f);

        // --- Marcadores de enemigos sobre el anillo (lejos del canal)
        Marker(d, IslandMarkerType.EnemySpawn, P(72f, 0f));
        Marker(d, IslandMarkerType.EnemySpawn, P(-82f, 0f));
        Marker(d, IslandMarkerType.EnemySpawn, P(130f, 0f));

        // --- Decoración: palmeras en el lomo, rocas y coral en las dos orillas y a los lados del canal
        var palmAngles = new[] { 22f, 118f, -26f, -138f, 84f };
        for (var i = 0; i < palmAngles.Length; i++)
            DecorPalm(d, kit, P(palmAngles[i], (i % 2 == 0 ? 0.5f : -0.4f)), i);
        DecorAt(d, "Arbusto_0", IslandPieceKind.Bush, kit.Bushes[0], new[] { leaves }, P(-50f, -0.6f), 10f, 0.9f, 0.7f, -0.05f, false);
        DecorAt(d, "Arbusto_1", IslandPieceKind.Bush, kit.Bushes[1], new[] { leaves }, P(104f, -0.5f), 80f, 1f, 0.7f, -0.05f, false);
        DecorAt(d, "Roca_0", IslandPieceKind.Rock, kit.Rocks[1], new[] { rock }, P(-150f, 3.6f), 30f, 1f, 1f, -0.3f, true);
        DecorAt(d, "Roca_1", IslandPieceKind.Rock, kit.Rocks[0], new[] { rock }, P(140f, 3.8f), 120f, 0.9f, 1f, -0.3f, true);
        var coralIndex = 0;
        for (var i = 0; i < 16; i++)
        {
            var deg = -170f + i * 22.5f + rng.Range(-6f, 6f);
            if (Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < ChannelHalf + 4f) continue;
            var outside = i % 2 == 0;
            var dr = outside ? ShoreOffset(deg, 1f) + rng.Range(-0.3f, 0.4f) : -(ShoreOffset(deg, -1f) + rng.Range(-0.3f, 0.3f));
            Coral(d, kit, P(deg, dr), coralIndex++, rng);
        }
        // Cabezas de coral a los lados del canal (el centro queda libre para el bote)
        foreach (var side in new[] { -1f, 1f })
            for (var j = 0; j < 3; j++)
                Coral(d, kit, P(180f + side * (ChannelHalf + 2f + j * 4f), (j - 1) * 2.2f), coralIndex++, rng);

        return SaveIsland(d, "Isla_Arrecife", "Z1_Arrecife", "Arrecife", mean, maxR, minR, footprint, 1.4f, story, log);
    }

    // ---------- Montaje de islas ----------

    static Draft NewDraft(string name, Mesh terrain, Material[] materials)
    {
        var d = new Draft { Root = new GameObject(name) };
        d.Root.AddComponent<ProceduralIsland>();
        var baseGo = new GameObject("Base");
        baseGo.transform.SetParent(d.Root.transform, false);
        baseGo.AddComponent<MeshFilter>().sharedMesh = terrain;
        baseGo.AddComponent<MeshRenderer>().sharedMaterials = materials;
        baseGo.AddComponent<IslandPiece>().Setup(IslandPieceKind.Base);
        d.Ground = baseGo.AddComponent<MeshCollider>();
        d.Ground.sharedMesh = terrain;
        d.PieceTris += Tris(terrain);
        d.Pieces = Child(d.Root, "Piezas");
        d.Nodes = Child(d.Root, "Recursos");
        d.Markers = Child(d.Root, "Marcadores");
        Physics.SyncTransforms();
        return d;
    }

    static Transform Child(GameObject root, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root.transform, false);
        return t;
    }

    // Punto del suelo (local) bajo (x, z). Por debajo del agua devuelve la altura del fondo.
    static Vector3 Ground(Draft d, Vector2 p)
    {
        var ray = new Ray(new Vector3(p.x, 30f, p.y), Vector3.down);
        if (d.Ground.Raycast(ray, out var hit, 60f)) return hit.point;
        d.Warnings += $" sin suelo en ({p.x:F1},{p.y:F1});";
        return new Vector3(p.x, 0f, p.y);
    }

    // Reserva un sitio (radio) y devuelve el punto de suelo. Avisa si se solapa con algo ya puesto.
    static Vector3 Place(Draft d, Vector2 p, float radius)
    {
        foreach (var o in d.Occupied)
        {
            if (Vector2.Distance(p, new Vector2(o.x, o.y)) < radius + o.z - 0.05f)
            {
                d.Warnings += $" solape en ({p.x:F1},{p.y:F1});";
                break;
            }
        }
        d.Occupied.Add(new Vector3(p.x, p.y, radius));
        return Ground(d, p);
    }

    static GameObject Piece(Draft d, string name, IslandPieceKind kind, Mesh mesh, Material[] mats, Vector3 pos,
        float yaw, float scale, System.Action<GameObject> collider)
    {
        var go = new GameObject(name);
        go.transform.SetParent(d.Pieces, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats.Take(mesh.subMeshCount).ToArray();
        go.AddComponent<IslandPiece>().Setup(kind);
        collider?.Invoke(go);
        d.PieceTris += Tris(mesh);
        return go;
    }

    static void DecorAt(Draft d, string name, IslandPieceKind kind, Mesh mesh, Material[] mats, Vector2 p, float yaw,
        float scale, float radius, float sink, bool convex)
    {
        var pos = Place(d, p, radius) + Vector3.up * sink;
        Piece(d, name, kind, mesh, mats, pos, yaw, scale, convex ? go =>
        {
            var c = go.AddComponent<MeshCollider>();
            c.sharedMesh = mesh;
            c.convex = true;
        } : (System.Action<GameObject>)null);
    }

    static void DecorPalm(Draft d, Kit kit, Vector2 p, int i)
    {
        var pos = Place(d, p, 0.8f) + Vector3.down * 0.1f;
        var mesh = kit.Palms[i % kit.Palms.Length];
        // Inclinada hacia fuera de la isla, como en las procedurales
        var heading = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg + ((i * 37) % 60 - 30);
        var go = Piece(d, $"Palmera_{i}", IslandPieceKind.Palm, mesh, new[] { trunk, leaves }, pos, 0f, 1f, null);
        go.transform.localRotation = Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(5f + (i % 3) * 4f, 0f, 0f);
        var capsule = go.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.radius = 0.3f;
        capsule.height = mesh.bounds.size.y * 0.8f;
        capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);
    }

    static void Coral(Draft d, Kit kit, Vector2 p, int i, IslandRandom rng)
    {
        var g = Ground(d, p);
        // Coral bajo el agua o asomando: se pega al fondo y nunca pasa de 0,35 m sobre el nivel medio
        var mesh = kit.Corals[i % kit.Corals.Length];
        var mats = i % 3 == 1 ? new[] { turquoise, coral } : new[] { coral, turquoise };
        var scale = rng.Range(0.8f, 1.25f);
        var lift = Mathf.Min(0f, 0.6f - (g.y + mesh.bounds.max.y * scale));
        Piece(d, $"Coral_{i}", IslandPieceKind.Coral, mesh, mats, g + Vector3.up * (lift - 0.05f), rng.Range(0f, 360f), scale, null);
    }

    static void Node(Draft d, GameObject prefab, Vector2 p, float yaw)
    {
        var view = prefab.GetComponent<ResourceNodeView>();
        var sink = view.NodeType == ResourceNodeType.Plant ? 0.05f : 0.12f;
        NodeAt(d, prefab, Place(d, p, view.NodeType == ResourceNodeType.Tree ? 1.1f : 0.9f) + Vector3.down * sink, yaw);
    }

    static void NodeAt(Draft d, GameObject prefab, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(d.Nodes, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.name = $"{prefab.name}_{d.NodeList.Count}";
        d.NodeList.Add(go.GetComponent<ResourceNodeView>());
    }

    static void Marker(Draft d, IslandMarkerType type, Vector2 p)
    {
        var pos = Place(d, p, 0.6f);
        var go = new GameObject($"{type}_{d.MarkerList.Count}");
        go.transform.SetParent(d.Markers, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, 0f);
        var marker = go.AddComponent<IslandMarker>();
        marker.Setup(type, 0, d.MarkerList.Count);
        d.MarkerList.Add(marker);
    }

    static void Chest(Draft d, Kit kit, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(kit.Chest);
        go.transform.SetParent(d.Root.transform, false);
        go.transform.localPosition = pos - Vector3.up * 0.04f;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.name = $"Cofre_{d.ChestList.Count}";
        d.ChestList.Add(go.GetComponent<IslandChest>());
        // Marcador Chest (como en las procedurales) en el sitio del cofre
        var marker = new GameObject($"Chest_{d.MarkerList.Count}");
        marker.transform.SetParent(d.Markers, false);
        marker.transform.localPosition = pos;
        marker.transform.localRotation = go.transform.localRotation;
        var m = marker.AddComponent<IslandMarker>();
        m.Setup(IslandMarkerType.Chest, 0, d.MarkerList.Count);
        d.MarkerList.Add(m);
    }

    static IslandStoryMarker Story(Draft d, Vector3 pos, float yaw, string id, string note)
    {
        var go = new GameObject("Historia");
        go.transform.SetParent(d.Root.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var story = go.AddComponent<IslandStoryMarker>();
        story.EditorSetup(id, note);
        return story;
    }

    static FixedIsland SaveIsland(Draft d, string file, string id, string displayName, float mean, float maxR, float minR,
        float footprint, float height, IslandStoryMarker story, System.Text.StringBuilder log)
    {
        try
        {
            var island = d.Root.GetComponent<ProceduralIsland>();
            island.Setup(0, mean, height);
            island.EditorSetMarkers(d.MarkerList);
            var fixedIsland = d.Root.AddComponent<FixedIsland>();
            fixedIsland.EditorSetup(id, displayName, 1, mean, maxR, minR, footprint, height, d.NodeList, d.ChestList, story);
            // LOD: piezas pequeñas (palmeras, arbustos, coral, props) se apagan lejos; el terreno no (lo tapa la niebla)
            var lod = d.Pieces.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.01f, d.Pieces.GetComponentsInChildren<Renderer>(true)) });
            lod.RecalculateBounds();
            var path = IslandPrefabDir + "/" + file + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(d.Root, path);
            var nodeTris = d.NodeList.Sum(n => n.GetComponentsInChildren<MeshFilter>(true).Sum(f => Tris(f.sharedMesh)));
            log.AppendLine($"{file}: orilla media {mean:F1} m (min {minR:F1}, máx {maxR:F1}), huella {footprint:F1} m, " +
                           $"cima {height:F1} m, {d.PieceTris} tris de piezas + {nodeTris} de nodos, {d.NodeList.Count} nodos, " +
                           $"{d.ChestList.Count} cofre(s), {d.MarkerList.Count} marcadores{(d.Warnings.Length > 0 ? " AVISOS:" + d.Warnings : "")}");
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<FixedIsland>();
        }
        finally
        {
            Object.DestroyImmediate(d.Root);
        }
    }

    // Terreno polar: centro, anillos[k, s] (de dentro afuera). Submesh 0 arena, 1 vegetación (por encima de vegY).
    static Mesh PolarTerrain(string name, Vector3 center, Vector3[,] rings, float vegY)
    {
        var b = new FlatMeshBuilder(2);
        var count = rings.GetLength(0);
        var segments = rings.GetLength(1);
        void Add(Vector3 a, Vector3 c1, Vector3 c2) => b.Tri((a.y + c1.y + c2.y) / 3f >= vegY ? 1 : 0, a, c1, c2, Vector3.up);
        for (var s = 0; s < segments; s++)
        {
            var n = (s + 1) % segments;
            Add(center, rings[0, s], rings[0, n]);
            for (var k = 0; k < count - 1; k++)
            {
                if ((s + k) % 2 == 0)
                {
                    Add(rings[k, s], rings[k + 1, s], rings[k + 1, n]);
                    Add(rings[k, s], rings[k + 1, n], rings[k, n]);
                }
                else
                {
                    Add(rings[k, s], rings[k + 1, s], rings[k, n]);
                    Add(rings[k, n], rings[k + 1, s], rings[k + 1, n]);
                }
            }
        }
        return SaveMesh(name, b.ToMesh(name));
    }

    // ---------- Prefabs de nodo y cofre ----------

    static GameObject Visual(string name, Mesh mesh, Material[] materials)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials.Take(mesh.subMeshCount).ToArray();
        return go;
    }

    static ResourceNodeView SaveNodePrefab(string name, ResourceNodeData data, GameObject full, GameObject depleted,
        Vector3 hitPoint, bool floating)
    {
        var root = new GameObject(name);
        try
        {
            full.transform.SetParent(root.transform, false);
            if (depleted != null)
            {
                depleted.transform.SetParent(root.transform, false);
                depleted.SetActive(false);
            }
            var hit = new GameObject("PuntoGolpe").transform;
            hit.SetParent(root.transform, false);
            hit.localPosition = hitPoint;
            var view = root.AddComponent<ResourceNodeView>();
            view.EditorSetup(data, full, depleted, hit);
            if (floating)
            {
                // Alga: sigue las olas sin apenas derivar (está anclada al fondo)
                var motion = root.AddComponent<FloatingDebrisMotion>();
                var so = new SerializedObject(motion);
                so.FindProperty("draft").floatValue = 0.02f;
                so.FindProperty("driftRadius").floatValue = 0.12f;
                so.FindProperty("yawSway").floatValue = 10f;
                so.FindProperty("tiltFollow").floatValue = 0.6f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.015f, root.GetComponentsInChildren<Renderer>(true)) });
            lod.RecalculateBounds();
            var path = NodePrefabDir + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ResourceNodeView>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static GameObject SaveChestPrefab(IslandChestLoot loot, Mesh body, Mesh lidMesh)
    {
        var root = new GameObject("Cofre_Isla");
        try
        {
            var bodyGo = Visual("Cuerpo", body, new[] { trunk, band });
            bodyGo.transform.SetParent(root.transform, false);
            var box = bodyGo.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.3f, 0f);
            box.size = new Vector3(0.95f, 0.62f, 0.66f);
            // Bisagra en el canto trasero superior: la tapa gira en X local
            var hinge = new GameObject("Bisagra").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(0f, 0.5f, -0.3f);
            var lidGo = Visual("Tapa", lidMesh, new[] { trunk, band });
            lidGo.transform.SetParent(hinge, false);
            var point = new GameObject("PuntoUso").transform;
            point.SetParent(root.transform, false);
            point.localPosition = new Vector3(0f, 0.45f, 0.5f);
            var chest = root.AddComponent<IslandChest>();
            chest.EditorSetup(loot, "Cofre de la isla", "Cofre de la isla (queda botín)", point, hinge);
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.01f, root.GetComponentsInChildren<Renderer>(true)) });
            lod.RecalculateBounds();
            var path = IslandPrefabDir + "/Cofre_Isla.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------- Mallas ----------

    static readonly Vector3[] Ico = BuildIco();
    static readonly int[] IcoFaces =
    {
        0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
        1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
        3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
        4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
    };

    static Vector3[] BuildIco()
    {
        var t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        var v = new[]
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        for (var i = 0; i < v.Length; i++) v[i] = v[i].normalized;
        return v;
    }

    static void Blob(FlatMeshBuilder b, int sub, IslandRandom rng, Vector3 center, Vector3 size, float jitter)
    {
        var pts = new Vector3[Ico.Length];
        for (var i = 0; i < pts.Length; i++)
            pts[i] = center + Vector3.Scale(Ico[i] * (1f + rng.Range(-jitter, jitter)), size * 0.5f);
        for (var f = 0; f < IcoFaces.Length; f += 3)
        {
            var a = pts[IcoFaces[f]]; var c1 = pts[IcoFaces[f + 1]]; var c2 = pts[IcoFaces[f + 2]];
            b.Tri(sub, a, c1, c2, (a + c1 + c2) / 3f - center);
        }
    }

    static void Prism(FlatMeshBuilder b, int sub, Vector3 p0, Vector3 p1, float r0, float r1, int sides, int capSub)
    {
        var axis = (p1 - p0).normalized;
        var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        var up = Vector3.Cross(side, axis);
        var ring0 = new Vector3[sides];
        var ring1 = new Vector3[sides];
        for (var k = 0; k < sides; k++)
        {
            var a = k * Mathf.PI * 2f / sides;
            ring0[k] = p0 + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r0;
            ring1[k] = p1 + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r1;
        }
        for (var k = 0; k < sides; k++)
        {
            var n = (k + 1) % sides;
            var face = (ring0[k] + ring0[n] + ring1[k] + ring1[n]) * 0.25f;
            var outward = face - (p0 + axis * Vector3.Dot(face - p0, axis));
            b.Tri(sub, ring0[k], ring0[n], ring1[n], outward);
            b.Tri(sub, ring0[k], ring1[n], ring1[k], outward);
            if (capSub >= 0 && r1 > 0.001f) b.Tri(capSub, p1, ring1[k], ring1[n], axis);
        }
    }

    static void Box(FlatMeshBuilder b, int sub, Vector3 center, Vector3 size, Quaternion rot)
    {
        var h = size * 0.5f;
        Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
        var c = new[] { P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1) };
        void Q(int a, int b2, int c2, int d, Vector3 n) => b.Quad(sub, c[a], c[b2], c[c2], c[d], rot * n);
        Q(0, 1, 2, 3, Vector3.back); Q(5, 4, 7, 6, Vector3.forward);
        Q(4, 0, 3, 7, Vector3.left); Q(1, 5, 6, 2, Vector3.right);
        Q(3, 2, 6, 7, Vector3.up); Q(4, 5, 1, 0, Vector3.down);
    }

    // Hoja larga plegada (dos caras): de la base hacia 'dir' con caída.
    static void Blade(FlatMeshBuilder b, int sub, Vector3 baseP, Vector3 dir, float length, float width, float droop)
    {
        var side = Vector3.Cross(Vector3.up, dir).normalized * (width * 0.5f);
        var mid = baseP + dir * (length * 0.55f) + Vector3.up * (length * 0.15f);
        var tip = baseP + dir * length + Vector3.down * droop;
        b.TwoSided(sub, baseP - side * 0.6f, mid, baseP + side * 0.6f);
        b.TwoSided(sub, baseP - side * 0.6f, mid - side, mid);
        b.TwoSided(sub, baseP + side * 0.6f, mid, mid + side);
        b.TwoSided(sub, mid - side, tip, mid);
        b.TwoSided(sub, mid, tip, mid + side);
    }

    // Planta de fibra (tipo pita): roseta de hojas largas y rectas (0) con puntas y hebras secas beige (1).
    // Se distingue de los arbustos de decoración (bolas verdes) por la silueta de pinchos y las hebras claras.
    static Mesh FiberPlantMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x3101);
        for (var i = 0; i < 11; i++)
        {
            var a = i * Mathf.PI * 2f / 11f + rng.Range(-0.15f, 0.15f);
            var up = rng.Range(0.9f, 1.6f);
            var dir = new Vector3(Mathf.Sin(a) * 0.55f, up, Mathf.Cos(a) * 0.55f).normalized;
            var len = rng.Range(0.8f, 1.15f);
            var start = new Vector3(Mathf.Sin(a) * 0.08f, 0f, Mathf.Cos(a) * 0.08f);
            var side = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0f, dir.z)).normalized * 0.07f;
            var mid = start + dir * (len * 0.7f);
            var tip = start + dir * len;
            b.TwoSided(0, start - side, mid, start + side);
            b.TwoSided(0, start - side, mid - side * 0.7f, mid);
            b.TwoSided(0, start + side, mid, mid + side * 0.7f);
            // punta seca
            b.TwoSided(1, mid - side * 0.7f, tip, mid + side * 0.7f);
        }
        // Hebras sueltas colgando
        for (var i = 0; i < 5; i++)
        {
            var a = i * Mathf.PI * 2f / 5f + 0.4f;
            var p0 = new Vector3(Mathf.Sin(a) * 0.15f, 0.55f, Mathf.Cos(a) * 0.15f);
            var p1 = new Vector3(Mathf.Sin(a) * 0.42f, 0.12f, Mathf.Cos(a) * 0.42f);
            Prism(b, 1, p0, p1, 0.025f, 0.012f, 3, -1);
        }
        return b.ToMesh("Nodo_Fibra_Planta");
    }

    static Mesh FiberCutMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x3102);
        for (var i = 0; i < 8; i++)
        {
            var a = i * Mathf.PI * 2f / 8f + rng.Range(-0.2f, 0.2f);
            var p0 = new Vector3(Mathf.Sin(a) * 0.08f, 0f, Mathf.Cos(a) * 0.08f);
            var p1 = new Vector3(Mathf.Sin(a) * 0.14f, rng.Range(0.16f, 0.26f), Mathf.Cos(a) * 0.14f);
            Prism(b, 0, p0, p1, 0.05f, 0.035f, 3, 1);
        }
        return b.ToMesh("Nodo_Fibra_Cortada");
    }

    // Alga flotante: hojas anchas a ras de agua (0), vejigas (1) y tallos que bajan hacia el fondo (1).
    static Mesh AlgaMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x3201);
        for (var i = 0; i < 9; i++)
        {
            var a = i * Mathf.PI * 2f / 9f + rng.Range(-0.2f, 0.2f);
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Blade(b, 0, Vector3.up * 0.04f, (dir + Vector3.up * 0.04f).normalized, rng.Range(0.8f, 1.2f), 0.32f, 0.02f);
        }
        for (var i = 0; i < 4; i++)
        {
            var a = i * Mathf.PI * 0.5f + 0.5f;
            Blob(b, 1, rng, new Vector3(Mathf.Sin(a) * 0.35f, 0.07f, Mathf.Cos(a) * 0.35f), Vector3.one * 0.16f, 0.15f);
            Prism(b, 1, new Vector3(Mathf.Sin(a) * 0.12f, 0f, Mathf.Cos(a) * 0.12f),
                new Vector3(Mathf.Sin(a) * 0.3f, -1.3f, Mathf.Cos(a) * 0.3f), 0.04f, 0.025f, 3, -1);
        }
        return b.ToMesh("Nodo_Fibra_Alga");
    }

    // Cofre: caja de madera (0) con flejes y cierre (1). Frente hacia +Z, pivote en el suelo. 0,9 x 0,5 x 0,6 m.
    static Mesh ChestBodyMesh()
    {
        var b = new FlatMeshBuilder(2);
        Box(b, 0, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.6f), Quaternion.identity);
        foreach (var x in new[] { -0.3f, 0.3f })
            Box(b, 1, new Vector3(x, 0.25f, 0f), new Vector3(0.07f, 0.52f, 0.62f), Quaternion.identity);
        Box(b, 1, new Vector3(0f, 0.42f, 0.31f), new Vector3(0.12f, 0.14f, 0.04f), Quaternion.identity);
        return b.ToMesh("Cofre_Cuerpo");
    }

    // Tapa abombada; pivote en la bisagra (canto trasero superior), cerrada hacia +Z.
    static Mesh ChestLidMesh()
    {
        var b = new FlatMeshBuilder(2);
        Box(b, 0, new Vector3(0f, 0.06f, 0.3f), new Vector3(0.92f, 0.12f, 0.62f), Quaternion.identity);
        Box(b, 0, new Vector3(0f, 0.15f, 0.3f), new Vector3(0.92f, 0.08f, 0.4f), Quaternion.identity);
        foreach (var x in new[] { -0.3f, 0.3f })
            Box(b, 1, new Vector3(x, 0.1f, 0.3f), new Vector3(0.07f, 0.22f, 0.64f), Quaternion.identity);
        return b.ToMesh("Cofre_Tapa");
    }

    // Coral ramificado: tallos que se abren hacia arriba (0) con puntas del otro color (1).
    static Mesh CoralBranchMesh(IslandRandom rng)
    {
        var b = new FlatMeshBuilder(2);
        for (var i = 0; i < 6; i++)
        {
            var a = i * Mathf.PI * 2f / 6f + rng.Range(-0.3f, 0.3f);
            var lean = rng.Range(0.2f, 0.5f);
            var p0 = new Vector3(Mathf.Sin(a) * 0.1f, -0.1f, Mathf.Cos(a) * 0.1f);
            var p1 = p0 + new Vector3(Mathf.Sin(a) * lean, rng.Range(0.5f, 0.8f), Mathf.Cos(a) * lean);
            Prism(b, 0, p0, p1, 0.08f, 0.05f, 4, -1);
            var p2 = p1 + new Vector3(Mathf.Sin(a + 0.6f) * 0.18f, 0.25f, Mathf.Cos(a + 0.6f) * 0.18f);
            Prism(b, 0, p1, p2, 0.05f, 0.03f, 4, 1);
            Blob(b, 1, rng, p2, Vector3.one * 0.1f, 0.1f);
        }
        return b.ToMesh("Fija_Coral_Rama");
    }

    // Coral cerebro: cúpulas aplastadas (0) con una franja de color (1).
    static Mesh CoralBrainMesh(IslandRandom rng)
    {
        var b = new FlatMeshBuilder(2);
        Blob(b, 0, rng, new Vector3(0f, 0.18f, 0f), new Vector3(1.1f, 0.55f, 0.95f), 0.12f);
        Blob(b, 1, rng, new Vector3(0.45f, 0.12f, 0.3f), new Vector3(0.55f, 0.35f, 0.5f), 0.15f);
        Blob(b, 0, rng, new Vector3(-0.4f, 0.1f, -0.35f), new Vector3(0.5f, 0.3f, 0.45f), 0.15f);
        return b.ToMesh("Fija_Coral_Cerebro");
    }

    // Coral abanico: dos abanicos planos de dos caras (0) sobre un pie (1).
    static Mesh CoralFanMesh(IslandRandom rng)
    {
        var b = new FlatMeshBuilder(2);
        Blob(b, 1, rng, new Vector3(0f, 0.05f, 0f), new Vector3(0.4f, 0.2f, 0.4f), 0.2f);
        for (var f = 0; f < 2; f++)
        {
            var yaw = Quaternion.Euler(0f, f * 70f, 0f);
            var basePoint = new Vector3(0f, 0.1f, 0f);
            var prev = basePoint + yaw * new Vector3(-0.45f, 0.35f, 0f);
            for (var i = 1; i <= 5; i++)
            {
                var a = Mathf.Lerp(-0.45f, 0.45f, i / 5f);
                var next = basePoint + yaw * new Vector3(a, 0.65f + 0.15f * Mathf.Cos(a * 3f) + rng.Range(-0.05f, 0.05f), 0f);
                b.TwoSided(0, basePoint, prev, next);
                prev = next;
            }
        }
        return b.ToMesh("Fija_Coral_Abanico");
    }

    // Campamento del náufrago: círculo de piedras (0), dos troncos para sentarse (1) y la hoguera apagada (2).
    static Mesh CampMesh()
    {
        var b = new FlatMeshBuilder(3);
        var rng = new IslandRandom(0x3301);
        for (var i = 0; i < 7; i++)
        {
            var a = i * Mathf.PI * 2f / 7f;
            Blob(b, 0, rng, new Vector3(Mathf.Sin(a) * 0.55f, 0.06f, Mathf.Cos(a) * 0.55f), new Vector3(0.28f, 0.18f, 0.24f), 0.2f);
        }
        for (var i = 0; i < 3; i++)
        {
            var a = i * Mathf.PI * 2f / 3f + 0.3f;
            Prism(b, 2, new Vector3(Mathf.Sin(a) * 0.3f, 0.02f, Mathf.Cos(a) * 0.3f), new Vector3(0f, 0.32f, 0f), 0.05f, 0.03f, 4, -1);
        }
        Prism(b, 1, new Vector3(-0.9f, 0.18f, 1.25f), new Vector3(0.9f, 0.18f, 1.45f), 0.18f, 0.17f, 6, 1);
        Prism(b, 1, new Vector3(1.55f, 0.16f, -0.6f), new Vector3(1.35f, 0.16f, 0.9f), 0.16f, 0.16f, 6, 1);
        return b.ToMesh("Fija_Campamento");
    }

    // Bote varado: casco hundido en la arena (0), mástil roto inclinado con un jirón de vela de cuerda (1).
    static Mesh WreckMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rot = Quaternion.Euler(0f, 0f, 14f);
        for (var i = 0; i < 4; i++)
        {
            var z = (i - 1.5f) * 0.55f;
            var w = 1.2f - Mathf.Abs(i - 1.5f) * 0.3f;
            Box(b, 0, new Vector3(0f, 0.12f, z), new Vector3(w, 0.1f, 0.5f), rot);
            Box(b, 0, new Vector3(w * 0.5f, 0.3f, z), new Vector3(0.08f, 0.45f, 0.5f), rot * Quaternion.Euler(0f, 0f, -18f));
        }
        Prism(b, 0, new Vector3(-0.1f, 0f, 0.2f), new Vector3(-0.9f, 2.4f, 0.45f), 0.09f, 0.07f, 5, 0);
        Prism(b, 0, new Vector3(-0.55f, 1.4f, 0.3f), new Vector3(-0.35f, 1.6f, 1.2f), 0.04f, 0.04f, 4, 0);
        b.TwoSided(1, new Vector3(-0.6f, 2.0f, 0.4f), new Vector3(-0.42f, 1.55f, 1.15f), new Vector3(-0.75f, 1.15f, 0.5f));
        return b.ToMesh("Fija_MastilRoto");
    }

    // ---------- Utilidades ----------

    static Vector2 Bearing(float deg, float distance) =>
        new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * distance;

    static float Sq(float v) => v * v;

    static ItemData Item(string name) => AssetDatabase.LoadAssetAtPath<ItemData>(ItemsDir + "/" + name + ".asset");

    static Material Mat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    static int Tris(Mesh m)
    {
        if (m == null) return 0;
        var n = 0;
        for (var i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3;
        return n;
    }

    // Guarda la malla como asset; si ya existe, copia encima (conserva el GUID y las referencias).
    static Mesh SaveMesh(string name, Mesh mesh)
    {
        mesh.name = name;
        mesh.RecalculateBounds();
        var path = MeshDir + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static Material LoadOrCreateMaterial(string path, Shader shader, string hex)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        ColorUtility.TryParseHtmlString(hex, out var color);
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
        if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
        if (mat.HasProperty("_SpecColor")) mat.SetColor("_SpecColor", Color.black);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        mat.DisableKeyword("_SPECULAR_COLOR");
        mat.enableInstancing = false; // SRP Batcher (style.md 2.3)
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
