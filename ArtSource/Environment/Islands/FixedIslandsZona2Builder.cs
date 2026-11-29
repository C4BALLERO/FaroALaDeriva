// Faro a la Deriva - F4-05. Islas especiales fijas de la Zona 2 (Archipiélago Hundido): Ruinas de la ciudad hundida y
// Mina del Tío. Mismo patrón que FixedIslandsBuilder (Zona 1), pero NO lo ejecuta ni toca nada de la Zona 1.
// Genera o actualiza en su sitio (conserva GUIDs):
//   1. Importación de Realista/Textures/T_Z2*.* y Realista/Meshes/Z2_*.fbx (de ArtSource/Blender/Entorno, pasos z2tex
//      y z2; legibles en CPU para el static batching de las islas).
//   2. Materiales URP en Realista/Materials: M_Real_Z2_Caliza, M_Real_Z2_Muro (sillería del faro teñida),
//      M_Real_Z2_RocaMina, M_Real_Z2_Aguayo, M_Real_Z2_Cera, M_Real_Z2_Llama (Unlit naranja de vela, sin amarillo) y los
//      del placeholder del Tío (M_Z2_TioPlaceholder, M_Z2_TioOjos) en Art/Environment/Islands/Zona2.
//   3. Assets/_Game/Data/World/Chests/CofreIsla_Zona2.asset y la variante Prefabs/World/Islands/Cofre_Isla_Zona2.prefab.
//   4. Terrenos por código (Art/Environment/Islands/Fixed/Zona2/*.asset) y los prefabs
//      Prefabs/World/Islands/Isla_Z2_Ruinas.prefab e Isla_Z2_MinaTio.prefab (FixedIsland + ProceduralIsland).
//   5. Data/World/IslandGenConfig_Zona2.asset: fixedIslands (sitio y giro de las dos islas).
// Mar.unity no cambia (IslandChestNetState ya está desde F3-11). Sin prefabs de red: no hace falta rehacer la tabla de
// Fusion. Idempotente. Vive fuera de Assets/; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Islands/FixedIslandsZona2Builder.cs" --entry "FixedIslandsZona2Builder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Antes: ArtSource/Blender/Entorno/build_entorno.py --step=z2tex y --step=z2; ZonesBuilder (crea IslandGenConfig_Zona2).
// Después: FixedIslandsZona2Verify.cs (misma carpeta).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Items;
using FaroALaDeriva.World.Chests;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class FixedIslandsZona2Builder
{
    const string RealDir = "Assets/_Game/Art/Environment/Realista";
    const string RealMesh = RealDir + "/Meshes";
    const string RealTex = RealDir + "/Textures";
    const string RealMat = RealDir + "/Materials";
    const string Z2ArtDir = "Assets/_Game/Art/Environment/Islands/Zona2";
    const string MeshDir = "Assets/_Game/Art/Environment/Islands/Fixed/Zona2";
    const string NodePrefabDir = "Assets/_Game/Prefabs/World/ResourceNodes";
    const string IslandPrefabDir = "Assets/_Game/Prefabs/World/Islands";
    const string ChestDataDir = "Assets/_Game/Data/World/Chests";
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string ConfigPath = "Assets/_Game/Data/World/IslandGenConfig_Zona2.asset";

    // Sitios (centro relativo al centro de la zona, donde está el faro al entrar). El giro es el rumbo del centro: el -Z
    // local mira al faro. Lejos del rumbo de salida (20°) y a menos de 30 m a nado desde la rampa del faro.
    static readonly Vector2 RuinasCenter = Bearing(170f, 46f);
    const float RuinasYaw = 170f;
    static readonly Vector2 MinaCenter = Bearing(75f, 48f);
    const float MinaYaw = 75f;

    static readonly Dictionary<string, Material> M = new Dictionary<string, Material>();

    // ---------- Materiales ----------

    struct MatSpec
    {
        public string Color, Normal, Mask, Hex;
        public float Smoothness;
        public bool Unlit;
    }

    static readonly Dictionary<string, MatSpec> RealMats = new Dictionary<string, MatSpec>
    {
        ["M_Real_Z2_Caliza"] = new MatSpec { Color = "T_Z2Caliza_Color.jpg", Normal = "T_Z2Caliza_Normal.png", Mask = "T_Z2Caliza_Mask.png", Hex = "#FFFFFF", Smoothness = 1f },
        // Sillería del faro (seaworn_sandstone_brick) algo agrisada hacia el verdín de la zona
        ["M_Real_Z2_Muro"] = new MatSpec { Color = "T_FaroSilleria_Color.jpg", Normal = "T_FaroSilleria_Normal.jpg", Mask = "T_FaroSilleria_Mask.png", Hex = "#D2D6CE", Smoothness = 0.7f },
        ["M_Real_Z2_RocaMina"] = new MatSpec { Color = "T_Z2RocaMina_Color.jpg", Normal = "T_Z2RocaMina_Normal.png", Mask = "T_Z2RocaMina_Mask.png", Hex = "#FFFFFF", Smoothness = 1f },
        ["M_Real_Z2_Aguayo"] = new MatSpec { Color = "T_Z2Aguayo_Color.jpg", Hex = "#FFFFFF", Smoothness = 0.12f },
        ["M_Real_Z2_Cera"] = new MatSpec { Hex = "#E3D7BF", Smoothness = 0.45f },
        // Llama de vela: naranja de style.md (#FF8A3D), sin iluminar (no proyecta luz: la pone Luz_Velas)
        ["M_Real_Z2_Llama"] = new MatSpec { Hex = "#FF8A3D", Unlit = true },
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        foreach (var dir in new[] { MeshDir, IslandPrefabDir, ChestDataDir, RealMat }) EnsureFolder(dir);
        AssetDatabase.Refresh();

        ImportTextures(log);
        ImportModels(log);
        M.Clear();
        foreach (var kv in RealMats) M[kv.Key] = BuildMaterial(kv.Key, kv.Value);
        M["Tio"] = BuildMaterial(Z2ArtDir + "/M_Z2_TioPlaceholder.mat", new MatSpec { Hex = "#6B2E24", Smoothness = 0.25f }, true);
        M["TioOjos"] = BuildMaterial(Z2ArtDir + "/M_Z2_TioOjos.mat", new MatSpec { Hex = "#E0603A", Unlit = true }, true);
        foreach (var name in new[] { "M_Real_Tablones", "M_Real_FaroHierro", "M_Real_Roca07", "M_Real_Piedra01", "M_Real_Penasco",
                                     "M_Real_PalmaTronco", "M_Real_PalmaHoja", "M_Real_Barril" })
        {
            M[name] = AssetDatabase.LoadAssetAtPath<Material>(RealMat + "/" + name + ".mat");
            if (M[name] == null) return log + "ABORT: falta " + name + " (EntornoRealistaSetup / FaroRealistaSetup)";
        }
        foreach (var name in new[] { "Arena", "Verdin", "Musgo" })
        {
            M[name] = AssetDatabase.LoadAssetAtPath<Material>(Z2ArtDir + "/M_Isla_Z2_" + name + ".mat");
            if (M[name] == null) return log + "ABORT: falta M_Isla_Z2_" + name + " (ZonesBuilder)";
        }
        AssetDatabase.SaveAssets();

        // ---------- Cofre de la Zona 2 ----------
        var loot = LoadOrCreate<IslandChestLoot>(ChestDataDir + "/CofreIsla_Zona2.asset");
        var metal = Item("Metal"); var madera = Item("Madera"); var aceite = Item("AceiteDeLuz"); var perla = Item("PerlaDeBruma");
        if (metal == null || madera == null || aceite == null || perla == null) return log + "ABORT: faltan items";
        // 4 entradas como mucho: el cofre guarda 4 pilas (IslandChestNetState.SlotsPerChest)
        loot.EditorSetEntries(new[]
        {
            new IslandChestLoot.Entry { item = metal, amount = new Vector2Int(3, 6), chance = 1f },
            new IslandChestLoot.Entry { item = madera, amount = new Vector2Int(3, 6), chance = 1f },
            new IslandChestLoot.Entry { item = aceite, amount = new Vector2Int(1, 3), chance = 0.75f },
            new IslandChestLoot.Entry { item = perla, amount = new Vector2Int(1, 1), chance = 0.25f }
        });
        EditorUtility.SetDirty(loot);
        var chest = SaveChestVariant(loot, log);
        if (chest == null) return log + "ABORT: falta Cofre_Isla.prefab (FixedIslandsBuilder, F3-11)";

        var kit = new Kit
        {
            Metal = Node("Nodo_Metal_Veta"), Stack = Node("Nodo_Roca_Apilada"), Vein = Node("Nodo_Roca_Veta"),
            Tree = Node("Nodo_Arbol_Tropical"), Plant = Node("Nodo_Fibra_Planta"),
            Planks = Node("Nodo_Restos_Tablones"), Barrel = Node("Nodo_Restos_Barril"), Chest = chest,
            Bushes = new[] { SaveMesh("Z2Fija_Musgo_A", IslandMeshes.Bush(new IslandRandom(0x5201), 1.2f)),
                             SaveMesh("Z2Fija_Musgo_B", IslandMeshes.Bush(new IslandRandom(0x5202), 0.9f)) }
        };
        if (new[] { kit.Metal, kit.Stack, kit.Vein, kit.Tree, kit.Plant, kit.Planks, kit.Barrel }.Any(n => n == null))
            return log + "ABORT: faltan prefabs de nodos (ResourceNodesBuilder, FixedIslandsBuilder, ZonesBuilder)";

        // ---------- Islas ----------
        var ruinas = BuildRuinas(kit, log);
        var mina = BuildMina(kit, log);
        AssetDatabase.SaveAssets();
        if (ruinas == null || mina == null) return log + "ABORT";

        // ---------- Config de la Zona 2 ----------
        var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        if (config == null) return log + "ABORT: falta IslandGenConfig_Zona2 (ZonesBuilder)";
        config.fixedIslands = new[]
        {
            new FixedIslandSlot { prefab = ruinas, position = RuinasCenter, yaw = RuinasYaw },
            new FixedIslandSlot { prefab = mina, position = MinaCenter, yaw = MinaYaw }
        };
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        log.AppendLine($"IslandGenConfig_Zona2.fixedIslands: Ruinas ({RuinasCenter.x:F1}, {RuinasCenter.y:F1}) giro {RuinasYaw}, " +
                       $"Mina ({MinaCenter.x:F1}, {MinaCenter.y:F1}) giro {MinaYaw}");
        return log.ToString();
    }

    class Kit
    {
        public GameObject Metal, Stack, Vein, Tree, Plant, Planks, Barrel, Chest;
        public Mesh[] Bushes;
    }

    class Draft
    {
        public GameObject Root;
        public MeshCollider Ground;
        public Transform Pieces, Nodes, Markers;
        public readonly List<IslandMarker> MarkerList = new List<IslandMarker>();
        public readonly List<ResourceNodeView> NodeList = new List<ResourceNodeView>();
        public readonly List<IslandChest> ChestList = new List<IslandChest>();
        public readonly List<Vector3> Occupied = new List<Vector3>();
        public readonly List<Renderer> Lod0 = new List<Renderer>();
        public readonly List<Renderer> Lod1 = new List<Renderer>();
        public int PieceTris;
        public string Warnings = "";
    }

    // =====================================================================================
    // Ruinas de la ciudad hundida: plaza enlosada en alto con el arco y la estela, columnata al este (dos columnas ya
    // dentro del agua), casa en ruinas al oeste con el cofre, restos de madera flotando en la orilla del faro.
    // =====================================================================================
    static FixedIsland BuildRuinas(Kit kit, System.Text.StringBuilder log)
    {
        const float A = 16f, B = 12.5f, H = 1.6f, Plateau = 0.55f;
        float Shore(float t) => Ellipse(A, B, t) * (1f + 0.05f * Mathf.Sin(3f * t + 0.4f) + 0.035f * Mathf.Sin(5f * t + 1.9f));
        var terrain = Terrain("Z2Fija_Ruinas_Base", Shore, H, Plateau, 0x5101, 1.0f, out var minR, out var maxR, out var mean, out var footprint);
        var d = NewDraft("Isla_Z2_Ruinas", terrain);
        Vector2 Out(float bearing, float extra) => Polar(bearing, Shore(bearing * Mathf.Deg2Rad) + extra);

        // --- Plaza: losas, arco (la puerta de la ciudad, de cara al faro) y estela con la historia
        Prop(d, "Losas", IslandPieceKind.Slab, "Z2_Losas", M["M_Real_Z2_Caliza"], Ground(d, new Vector2(0.3f, 0.4f)) + Vector3.up * 0.03f, 12f, 0f, Col.None);
        Reserve(d, new Vector2(0f, 6.2f), 2.4f);
        Prop(d, "Arco", IslandPieceKind.Wall, "Z2_Arco", M["M_Real_Z2_Caliza"], Ground(d, new Vector2(0f, 6.2f)), 0f, 0f, Col.Mesh);
        var estelaPos = Place(d, new Vector2(3.2f, 4.0f), 0.8f);
        Prop(d, "Estela", IslandPieceKind.Prop, "Z2_Estela", M["M_Real_Z2_Caliza"], estelaPos, 196f, 0f, Col.Box);
        var story = Story(d, Ground(d, new Vector2(3.0f, 2.9f)), 196f + 180f, "Z2_Ruinas_Historia",
            "Estela con una inscripción en la plaza de la ciudad hundida, junto al arco. F5-10: bitácora + receta clave de la " +
            "Zona 2 (propuesta: el Taller de metal o la ballesta; ver docs/design/Islas fijas de la Zona 2.md).");

        // --- Columnata del este: en pie, rota y muñón; dos más dentro del agua (la ciudad sigue bajo el mar)
        Column(d, "Columna_A", new Vector2(7.6f, 2.6f), 20f, Place(d, new Vector2(7.6f, 2.6f), 0.7f));
        Column(d, "Columna_B", new Vector2(8.2f, -1.2f), 70f, Place(d, new Vector2(8.2f, -1.2f), 0.7f));
        Column(d, "Columna_C", new Vector2(7.4f, -4.8f), 130f, Place(d, new Vector2(7.4f, -4.8f), 0.7f));
        var sunkA = Out(112f, 2.4f); var sunkB = Out(140f, 2.0f);
        Column(d, "Columna_A", sunkA, 200f, Ground(d, sunkA) + Vector3.down * 0.1f, "Columna_Agua_0");
        Column(d, "Columna_B", sunkB, 310f, Ground(d, sunkB) + Vector3.down * 0.1f, "Columna_Agua_1");
        var fallenPos = Place(d, new Vector2(-3.4f, -1.8f), 2.2f);
        Prop(d, "Columna_Caida", IslandPieceKind.Column, "Z2_Columna_Caida", M["M_Real_Z2_Caliza"], fallenPos, 32f, 0f, Col.Convex);

        // --- Casa en ruinas al oeste (muro con ventana + esquina en L) con el cofre dentro
        Reserve(d, new Vector2(-8.2f, 2.0f), 1.5f);
        Reserve(d, new Vector2(-6.0f, 5.5f), 1.4f);
        Prop(d, "Muro_A", IslandPieceKind.Wall, "Z2_Muro_A", M["M_Real_Z2_Muro"], Ground(d, new Vector2(-8.2f, 2.0f)), 90f, 0f, Col.Mesh);
        Prop(d, "Muro_B", IslandPieceKind.Wall, "Z2_Muro_B", M["M_Real_Z2_Muro"], Ground(d, new Vector2(-5.95f, 5.5f)), 0f, 0f, Col.Mesh);
        // El cofre va pegado a los muros (dentro de su radio reservado): sin aviso de solape
        Chest(d, kit, Ground(d, new Vector2(-6.6f, 3.2f)), 120f);

        // --- Nodos (orden = NodeId dentro de la isla): metal en vetas, piedra, madera (árbol y restos), fibra
        Node(d, kit.Metal, new Vector2(-9.6f, -3.6f), 40f);
        Node(d, kit.Metal, new Vector2(4.6f, 8.6f), 160f);
        Node(d, kit.Metal, new Vector2(10.8f, 3.6f), 250f);
        Node(d, kit.Stack, new Vector2(-6.2f, 8.9f), 300f);
        Node(d, kit.Vein, new Vector2(11.2f, -3.2f), 20f);
        Node(d, kit.Tree, new Vector2(-10.6f, 6.2f), 75f);
        Node(d, kit.Plant, new Vector2(-1.8f, -6.4f), 0f);
        Node(d, kit.Plant, new Vector2(3.6f, -7.0f), 140f);
        // Madera de restos: tablones y barril flotando junto a la orilla del faro (se recogen nadando, desde la orilla o
        // desde el bote)
        var floatA = Out(200f, 3.4f); var floatB = Out(158f, 3.8f);
        NodeAt(d, kit.Planks, new Vector3(floatA.x, 0f, floatA.y), 30f);
        NodeAt(d, kit.Barrel, new Vector3(floatB.x, 0f, floatB.y), 210f);

        // --- Ecos (Chispas Grises; F4-07/F4-08 pondrán los de la Zona 2)
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(3.6f, -2.8f));
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(-1.8f, 8.8f));
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(9.6f, 6.4f));

        // --- Decoración: dos palmeras supervivientes, musgo y rocas en la orilla
        DecorPalm(d, "Palmera_0", "Palmera_Deco_A", new Vector2(-12.0f, -1.6f), 0);
        DecorPalm(d, "Palmera_1", "Palmera_Deco_B", new Vector2(6.0f, -8.2f), 1);
        var moss = new[] { new Vector2(-4.4f, 3.8f), new Vector2(5.8f, 5.6f), new Vector2(-7.6f, -5.6f), new Vector2(1.4f, 9.6f),
                           new Vector2(-11.4f, 3.0f) };
        for (var i = 0; i < moss.Length; i++)
            Bush(d, $"Musgo_{i}", kit.Bushes[i % 2], moss[i], i * 53f, 0.8f + (i % 3) * 0.15f);
        Rock(d, "Roca_0", "Roca_Deco_A", "M_Real_Roca07", Out(60f, -0.8f), 20f, 1.1f);
        Rock(d, "Roca_1", "Roca_Deco_C", "M_Real_Penasco", Out(250f, -0.6f), 140f, 1.2f);
        Rock(d, "Roca_2", "Roca_Deco_B", "M_Real_Piedra01", Out(310f, -0.7f), 260f, 1f);
        Rock(d, "Roca_3", "Roca_Deco_A", "M_Real_Roca07", Out(25f, -0.5f), 300f, 0.9f);

        return SaveIsland(d, "Isla_Z2_Ruinas", "Z2_Ruinas", "Ruinas de la ciudad hundida", mean, maxR, minR, footprint, H + 0.1f,
            story, log);
    }

    // =====================================================================================
    // Mina del Tío: explanada de tierra delante de un peñasco de mineral rojo con la galería hundida; dentro, el altar
    // del Tío (sitio preparado, sin lógica). Raíles y vagonetas hasta la playa del faro, vigas y mucho metal.
    // =====================================================================================
    static FixedIsland BuildMina(Kit kit, System.Text.StringBuilder log)
    {
        const float A = 17f, B = 14f, H = 1.1f, Plateau = 0.58f;
        float Shore(float t) => Ellipse(A, B, t) * (1f + 0.045f * Mathf.Sin(3f * t + 2.2f) + 0.03f * Mathf.Sin(5f * t + 0.7f));
        var terrain = Terrain("Z2Fija_MinaTio_Base", Shore, H, Plateau, 0x5102, 0.7f, out var minR, out var maxR, out var mean, out var footprint);
        var d = NewDraft("Isla_Z2_MinaTio", terrain);
        Vector2 Out(float bearing, float extra) => Polar(bearing, Shore(bearing * Mathf.Deg2Rad) + extra);

        // --- Boca de la mina: el peñasco ocupa la parte de atrás (+Z); la galería mira al faro (-Z)
        var mouth = new Vector2(0f, 2.5f);
        var mouthPos = Ground(d, mouth) + Vector3.up * 0.03f;     // el suelo de la galería, 3 cm sobre el terreno
        d.Occupied.Add(new Vector3(0f, 7.5f, 6.2f));
        Prop(d, "BocaMina", IslandPieceKind.Rock, "Z2_Boca_Mina", new[] { M["M_Real_Z2_RocaMina"], M["M_Real_Tablones"] }, mouthPos, 0f, 0f, Col.Mesh);

        // --- Altar del Tío dentro de la galería (sitio preparado para F4-06 y F4-12)
        var altar = BuildAltar(d, mouthPos + new Vector3(0f, 0f, 3.4f));
        var story = Story(d, Ground(d, new Vector2(2.6f, 1.9f)), 180f, "Z2_MinaTio_Historia",
            "Cartel de la mina sobre la boca: aquí se sacaba mineral hasta que llegó la Bruma; los mineros dejaban ofrendas " +
            "al Tío. F5-10: bitácora + receta clave (propuesta: ofrenda o amuleto del Tío; ver la nota de diseño).");

        // --- Raíles desde la boca hasta la playa, vagoneta en la vía y otra volcada junto a la orilla
        var railA = Ground(d, new Vector2(0f, 1.8f));
        PropRot(d, "Railes_0", IslandPieceKind.Prop, "Z2_Railes", new[] { M["M_Real_Tablones"], M["M_Real_FaroHierro"] },
            railA + Vector3.down * 0.03f, Quaternion.Euler(0f, 180f, 0f), Col.None);
        var r0 = Ground(d, new Vector2(0f, -4.2f)); var r1 = Ground(d, new Vector2(0f, -10.2f));
        var pitch = Mathf.Atan2(r0.y - r1.y, 6f) * Mathf.Rad2Deg;
        PropRot(d, "Railes_1", IslandPieceKind.Prop, "Z2_Railes", new[] { M["M_Real_Tablones"], M["M_Real_FaroHierro"] },
            r0 + Vector3.down * 0.05f, Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-pitch, 0f, 0f), Col.None);
        for (var z = 1.6f; z > -4.4f; z -= 1.4f) d.Occupied.Add(new Vector3(0f, z, 0.7f));
        var cartPos = Place(d, new Vector2(0f, -1.6f), 0.1f) + Vector3.up * 0.15f;
        Prop(d, "Vagoneta_0", IslandPieceKind.Prop, "Z2_Vagoneta", new[] { M["M_Real_FaroHierro"], M["M_Real_Tablones"], M["M_Real_Z2_RocaMina"] },
            cartPos, 0f, 0f, Col.Box);
        var cart2 = Place(d, new Vector2(2.6f, -7.2f), 1.0f);
        PropRot(d, "Vagoneta_1", IslandPieceKind.Prop, "Z2_Vagoneta", new[] { M["M_Real_FaroHierro"], M["M_Real_Tablones"], M["M_Real_Z2_RocaMina"] },
            cart2 + Vector3.down * 0.05f, Quaternion.Euler(0f, 28f, 0f) * Quaternion.Euler(0f, 0f, 14f), Col.Box);
        var beams = Place(d, new Vector2(4.8f, -2.4f), 1.8f);
        Prop(d, "Vigas", IslandPieceKind.Prop, "Z2_Vigas", new[] { M["M_Real_Tablones"] }, beams, 80f, 0f, Col.Box);
        var barrel = Place(d, new Vector2(-1.6f, -2.6f), 0.5f);
        Prop(d, "Barril", IslandPieceKind.Prop, "Restos_Barril", new[] { M["M_Real_Barril"] }, barrel + Vector3.up * 0.05f, 30f, 0f, Col.None);
        // Caseta de los mineros en ruinas (esquina en L) al oeste de la explanada
        Reserve(d, new Vector2(-8.0f, -2.8f), 1.6f);
        Prop(d, "Muro_B", IslandPieceKind.Wall, "Z2_Muro_B", M["M_Real_Z2_Muro"], Ground(d, new Vector2(-8.0f, -2.8f)), 250f, 0f, Col.Mesh);
        Chest(d, kit, Place(d, new Vector2(-3.6f, -1.0f), 0.9f), 160f);

        // --- Nodos: metal abundante (6 vetas) al pie del peñasco y en la orilla; piedra, madera de restos y fibra
        Node(d, kit.Metal, new Vector2(-6.6f, 3.8f), 30f);
        Node(d, kit.Metal, new Vector2(6.6f, 4.6f), 200f);
        Node(d, kit.Metal, new Vector2(-9.4f, -0.4f), 120f);
        Node(d, kit.Metal, new Vector2(10.2f, -0.8f), 300f);
        Node(d, kit.Metal, new Vector2(-8.0f, 8.6f), 80f);
        Node(d, kit.Metal, new Vector2(7.8f, 9.0f), 250f);
        Node(d, kit.Stack, new Vector2(11.4f, 4.4f), 10f);
        Node(d, kit.Plant, new Vector2(-4.0f, -7.6f), 60f);
        var floatA = Out(195f, 3.6f);
        NodeAt(d, kit.Planks, new Vector3(floatA.x, 0f, floatA.y), 140f);

        // --- Ecos: en la explanada y los lados, nunca dentro de la galería del Tío
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(6.8f, -5.4f));
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(-7.0f, -6.8f));
        Marker(d, IslandMarkerType.EnemySpawn, new Vector2(-11.0f, 4.0f));

        // --- Decoración: rocas al pie del peñasco (tapan el encuentro con el terreno), musgo
        Rock(d, "Roca_0", "Roca_Deco_C", "M_Real_Penasco", new Vector2(-5.4f, 2.2f), 40f, 1.4f, false);
        Rock(d, "Roca_1", "Roca_Deco_A", "M_Real_Roca07", new Vector2(5.6f, 2.0f), 200f, 1.3f, false);
        Rock(d, "Roca_2", "Roca_Deco_B", "M_Real_Piedra01", new Vector2(-4.6f, 9.6f), 120f, 1.2f, false);
        Rock(d, "Roca_3", "Roca_Deco_C", "M_Real_Penasco", new Vector2(4.4f, 10.2f), 300f, 1.2f, false);
        Rock(d, "Roca_4", "Roca_Deco_A", "M_Real_Roca07", Out(130f, -0.6f), 80f, 1f);
        Rock(d, "Roca_5", "Roca_Deco_B", "M_Real_Piedra01", Out(235f, -0.6f), 10f, 1f);
        var moss = new[] { new Vector2(-10.6f, -4.6f), new Vector2(9.4f, -4.0f), new Vector2(12.4f, 1.6f) };
        for (var i = 0; i < moss.Length; i++)
            Bush(d, $"Musgo_{i}", kit.Bushes[i % 2], moss[i], i * 61f, 0.8f + (i % 2) * 0.2f);

        var island = SaveIsland(d, "Isla_Z2_MinaTio", "Z2_MinaTio", "Mina del Tío", mean, maxR, minR, footprint, H + 0.1f, story, log);
        log.AppendLine($"  altar del Tío en la galería: ancla {altar}");
        return island;
    }

    // Altar del Tío: objeto propio (no es pieza: no se combina), con su collider, el ancla del Tío, el punto de ofrenda,
    // la luz de las velas y un placeholder sencillo del Tío (F4-06 lo sustituye).
    static string BuildAltar(Draft d, Vector3 pos)
    {
        var root = new GameObject("Altar_Tio");
        root.transform.SetParent(d.Root.transform, false);
        root.transform.localPosition = pos;
        root.transform.localRotation = Quaternion.identity;
        var mats = new[] { M["M_Real_Z2_Caliza"], M["M_Real_Z2_Aguayo"], M["M_Real_Z2_Cera"], M["M_Real_Z2_Llama"], M["M_Real_Z2_RocaMina"] };
        var visual = MeshPiece(d, root.transform, "Visual", IslandPieceKind.Prop, "Z2_Altar_Tio", mats, Vector3.zero, Quaternion.identity);
        // Colliders: tarima, mesa de ofrendas y banco con respaldo
        AddBox(root, new Vector3(0f, 0.075f, 0.1f), new Vector3(2.6f, 0.15f, 1.9f));
        AddBox(root, new Vector3(0f, 0.34f, -0.45f), new Vector3(1.36f, 0.68f, 0.66f));
        AddBox(root, new Vector3(0f, 0.68f, 0.78f), new Vector3(1.62f, 1.36f, 0.9f));
        var anchor = new GameObject("Ancla_Tio").transform;
        anchor.SetParent(root.transform, false);
        anchor.localPosition = new Vector3(0f, 0.6f, 0.55f);
        anchor.localRotation = Quaternion.Euler(0f, 180f, 0f);      // mira a la boca de la mina (-Z de la isla)
        var offering = new GameObject("PuntoOfrenda").transform;
        offering.SetParent(root.transform, false);
        offering.localPosition = new Vector3(0f, 0.75f, -0.45f);
        var lightGo = new GameObject("Luz_Velas");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.15f, -0.35f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Hex("#FF8A3D");
        light.range = 7f;
        light.intensity = 2.2f;
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.Auto;
        var placeholder = TioPlaceholder(anchor);
        root.AddComponent<TioAltarSite>().EditorSetup("Z2_MinaTio_Altar", anchor, offering, light, placeholder);
        return $"({anchor.position.x:F1}, {anchor.position.y:F2}, {anchor.position.z:F1}) local, visual {Tris(visual)} tris";
    }

    // Placeholder del Tío (F4-06): figura sentada, cuadrada, con cuernos y ojos naranjas. Primitivas sin collider.
    static GameObject TioPlaceholder(Transform anchor)
    {
        var root = new GameObject("Tio_Placeholder");
        root.transform.SetParent(anchor, false);
        void Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        Part(PrimitiveType.Cube, "Cuerpo", new Vector3(0f, 0.45f, 0f), new Vector3(0.85f, 0.9f, 0.6f), Vector3.zero, M["Tio"]);
        Part(PrimitiveType.Cube, "Piernas", new Vector3(0f, 0.1f, 0.3f), new Vector3(0.8f, 0.25f, 0.55f), Vector3.zero, M["Tio"]);
        Part(PrimitiveType.Sphere, "Cabeza", new Vector3(0f, 1.12f, 0.02f), new Vector3(0.48f, 0.5f, 0.46f), Vector3.zero, M["Tio"]);
        Part(PrimitiveType.Capsule, "Cuerno_I", new Vector3(-0.2f, 1.45f, 0f), new Vector3(0.1f, 0.2f, 0.1f), new Vector3(0f, 0f, 28f), M["Tio"]);
        Part(PrimitiveType.Capsule, "Cuerno_D", new Vector3(0.2f, 1.45f, 0f), new Vector3(0.1f, 0.2f, 0.1f), new Vector3(0f, 0f, -28f), M["Tio"]);
        Part(PrimitiveType.Sphere, "Ojo_I", new Vector3(-0.1f, 1.16f, 0.22f), Vector3.one * 0.07f, Vector3.zero, M["TioOjos"]);
        Part(PrimitiveType.Sphere, "Ojo_D", new Vector3(0.1f, 1.16f, 0.22f), Vector3.one * 0.07f, Vector3.zero, M["TioOjos"]);
        return root;
    }

    static void AddBox(GameObject go, Vector3 center, Vector3 size)
    {
        var box = go.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }

    // ---------- Terreno ----------

    // Terreno polar: meseta plana (ρ < plateau) a la altura H que baja suave hasta la orilla, playa sumergida y zócalo.
    // Submalla 0 arena gris, 1 verdín (por encima de vegY).
    static Mesh Terrain(string name, Func<float, float> shore, float h, float plateau, int seed, float vegY,
        out float minR, out float maxR, out float mean, out float footprint)
    {
        const int Segments = 56;
        var inner = new List<float> { 0.12f, 0.24f, 0.36f, 0.46f, plateau, 0.64f, 0.72f, 0.8f, 0.87f, 0.93f, 0.97f, 1f };
        inner.Sort();
        var outerOffset = new[] { 1.5f, 3.5f, 6.2f, 8.2f };
        var outerHeight = new[] { -0.35f, -1.2f, -2.6f, -6f };
        var rng = new IslandRandom(seed);
        var rings = new Vector3[inner.Count + outerOffset.Length, Segments];
        minR = float.MaxValue; maxR = 0f; var sum = 0f;
        for (var s = 0; s < Segments; s++)
        {
            var t = s * Mathf.PI * 2f / Segments;
            var dir = new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t));
            var r = shore(t);
            minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r); sum += r;
            for (var k = 0; k < inner.Count; k++)
            {
                var rho = inner[k];
                var y = rho <= plateau + 1e-4f ? h : h * (1f - Mathf.SmoothStep(0f, 1f, (rho - plateau) / (1f - plateau)));
                if (rho > plateau + 0.01f && rho < 0.99f) y += rng.Range(-0.05f, 0.05f);
                rings[k, s] = dir * (rho * r) + Vector3.up * y;
            }
            for (var k = 0; k < outerOffset.Length; k++)
                rings[inner.Count + k, s] = dir * (r + outerOffset[k]) + Vector3.up * outerHeight[k];
        }
        mean = sum / Segments;
        footprint = maxR + outerOffset[outerOffset.Length - 1];
        var b = new FlatMeshBuilder(2);
        var center = new Vector3(0f, h, 0f);
        void Add(Vector3 a, Vector3 c1, Vector3 c2) => b.Tri((a.y + c1.y + c2.y) / 3f >= vegY ? 1 : 0, a, c1, c2, Vector3.up);
        var count = rings.GetLength(0);
        for (var s = 0; s < Segments; s++)
        {
            var n = (s + 1) % Segments;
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

    // ---------- Montaje ----------

    static Draft NewDraft(string name, Mesh terrain)
    {
        var d = new Draft { Root = new GameObject(name) };
        d.Root.AddComponent<ProceduralIsland>();
        var baseGo = new GameObject("Base");
        baseGo.transform.SetParent(d.Root.transform, false);
        baseGo.AddComponent<MeshFilter>().sharedMesh = terrain;
        baseGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { M["Arena"], M["Verdin"] };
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

    static Vector3 Ground(Draft d, Vector2 p)
    {
        var ray = new Ray(new Vector3(p.x, 30f, p.y), Vector3.down);
        if (d.Ground.Raycast(ray, out var hit, 60f)) return hit.point;
        d.Warnings += $" sin suelo en ({p.x:F1},{p.y:F1});";
        return new Vector3(p.x, 0f, p.y);
    }

    static void Reserve(Draft d, Vector2 p, float radius)
    {
        Place(d, p, radius);
    }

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

    enum Col { None, Box, Convex, Mesh, Capsule }

    static Mesh LoadMesh(string fbx, string lod) => AssetDatabase.LoadAllAssetsAtPath(RealMesh + "/" + fbx + ".fbx")
        .OfType<Mesh>().FirstOrDefault(m => m.name == fbx + "_" + lod);

    // Pieza con malla de FBX (LOD0 + hijo LOD1, los dos IslandPiece para el static batching) colgada de 'parent'.
    static GameObject MeshPiece(Draft d, Transform parent, string name, IslandPieceKind kind, string fbx, Material[] mats,
        Vector3 pos, Quaternion rot)
    {
        var m0 = LoadMesh(fbx, "LOD0");
        var m1 = LoadMesh(fbx, "LOD1");
        if (m0 == null) throw new Exception("falta la malla " + fbx + "_LOD0 (build_entorno.py --step=z2)");
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.AddComponent<MeshFilter>().sharedMesh = m0;
        var r0 = go.AddComponent<MeshRenderer>();
        r0.sharedMaterials = mats.Take(m0.subMeshCount).ToArray();
        go.AddComponent<IslandPiece>().Setup(kind);
        d.Lod0.Add(r0);
        d.PieceTris += Tris(m0);
        if (m1 != null)
        {
            var lod = new GameObject("LOD1");
            lod.transform.SetParent(go.transform, false);
            lod.AddComponent<MeshFilter>().sharedMesh = m1;
            var r1 = lod.AddComponent<MeshRenderer>();
            r1.sharedMaterials = r0.sharedMaterials;
            lod.AddComponent<IslandPiece>().Setup(kind);
            d.Lod1.Add(r1);
        }
        return go;
    }

    static GameObject Prop(Draft d, string name, IslandPieceKind kind, string fbx, Material mat, Vector3 pos, float yaw, float sink, Col col)
        => Prop(d, name, kind, fbx, new[] { mat }, pos, yaw, sink, col);

    static GameObject Prop(Draft d, string name, IslandPieceKind kind, string fbx, Material[] mats, Vector3 pos, float yaw, float sink, Col col)
        => PropRot(d, name, kind, fbx, mats, pos + Vector3.down * sink, Quaternion.Euler(0f, yaw, 0f), col);

    static GameObject PropRot(Draft d, string name, IslandPieceKind kind, string fbx, Material[] mats, Vector3 pos, Quaternion rot, Col col)
    {
        var go = MeshPiece(d, d.Pieces, name, kind, fbx, mats, pos, rot);
        var m0 = go.GetComponent<MeshFilter>().sharedMesh;
        var m1 = LoadMesh(fbx, "LOD1") ?? m0;
        switch (col)
        {
            case Col.Box:
                var box = go.AddComponent<BoxCollider>();
                box.center = m0.bounds.center;
                box.size = m0.bounds.size;
                break;
            case Col.Convex:
            case Col.Mesh:
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = m1;
                mc.convex = col == Col.Convex;
                break;
        }
        return go;
    }

    static void Column(Draft d, string fbx, Vector2 p, float yaw, Vector3 pos, string name = null)
    {
        var go = Prop(d, name ?? fbx, IslandPieceKind.Column, "Z2_" + fbx, M["M_Real_Z2_Caliza"], pos, yaw, 0f, Col.None);
        var m0 = go.GetComponent<MeshFilter>().sharedMesh;
        var cap = go.AddComponent<CapsuleCollider>();
        cap.direction = 1;
        cap.radius = 0.45f;
        cap.height = m0.bounds.max.y + 0.15f;
        cap.center = new Vector3(0f, (m0.bounds.max.y - 0.15f) * 0.5f, 0f);
    }

    static void Rock(Draft d, string name, string fbx, string mat, Vector2 p, float yaw, float scale, bool shore = true)
    {
        var pos = Place(d, p, 0.9f * scale) + Vector3.down * 0.3f;
        var go = Prop(d, name, IslandPieceKind.Rock, fbx, M[mat], pos, yaw, 0f, Col.Convex);
        go.transform.localScale = Vector3.one * scale;
    }

    static void DecorPalm(Draft d, string name, string fbx, Vector2 p, int i)
    {
        var pos = Place(d, p, 0.8f) + Vector3.down * 0.1f;
        var heading = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg + (i == 0 ? 15f : -20f);
        var rot = Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(8f + i * 4f, 0f, 0f);
        var m0 = LoadMesh(fbx, "LOD0");
        var go = MeshPiece(d, d.Pieces, name, IslandPieceKind.Palm, fbx, new[] { M["M_Real_PalmaTronco"], M["M_Real_PalmaHoja"] }, pos, rot);
        var capsule = go.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.radius = 0.3f;
        capsule.height = m0.bounds.size.y * 0.8f;
        capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);
    }

    static void Bush(Draft d, string name, Mesh mesh, Vector2 p, float yaw, float scale)
    {
        var pos = Place(d, p, 0.6f) + Vector3.down * 0.05f;
        var go = new GameObject(name);
        go.transform.SetParent(d.Pieces, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = new[] { M["Musgo"] };
        go.AddComponent<IslandPiece>().Setup(IslandPieceKind.Bush);
        d.Lod0.Add(r);
        d.PieceTris += Tris(mesh);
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
            fixedIsland.EditorSetup(id, displayName, 2, mean, maxR, minR, footprint, height, d.NodeList, d.ChestList, story);
            // LOD de las piezas: LOD0 hasta el 30 % de la altura de la isla en pantalla (~90 m), LOD1 hasta el 1 %.
            // El terreno no entra (lo tapa la niebla). Las piezas sin LOD1 (musgo) se apagan con el LOD0.
            var lod = d.Pieces.gameObject.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.None;
            lod.SetLODs(new[] { new LOD(0.3f, d.Lod0.ToArray()), new LOD(0.01f, d.Lod1.ToArray()) });
            lod.RecalculateBounds();
            var path = IslandPrefabDir + "/" + file + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(d.Root, path);
            var nodeTris = d.NodeList.Sum(n => n.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.transform.parent == n.transform && f.name.StartsWith("Visual_Lleno")).Sum(f => Tris(f.sharedMesh)));
            var altarTris = d.Root.GetComponentsInChildren<TioAltarSite>(true).Sum(a => a.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.name != "LOD1").Sum(f => Tris(f.sharedMesh)));
            log.AppendLine($"{file}: orilla media {mean:F1} m (min {minR:F1}, máx {maxR:F1}), huella {footprint:F1} m, " +
                           $"cima {height:F1} m, {d.PieceTris} tris de piezas LOD0 (terreno incluido) + {nodeTris} de nodos llenos, " +
                           $"{d.NodeList.Count} nodos, {d.ChestList.Count} cofre(s), {d.MarkerList.Count} marcadores" +
                           (altarTris > 0 ? $", altar con placeholder {altarTris} tris" : "") +
                           (d.Warnings.Length > 0 ? " AVISOS:" + d.Warnings : ""));
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<FixedIsland>();
        }
        catch (Exception e)
        {
            log.AppendLine($"{file}: ERROR {e.Message}");
            return null;
        }
        finally
        {
            Object.DestroyImmediate(d.Root);
        }
    }

    // ---------- Cofre ----------

    static GameObject SaveChestVariant(IslandChestLoot loot, System.Text.StringBuilder log)
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(IslandPrefabDir + "/Cofre_Isla.prefab");
        if (basePrefab == null) return null;
        var path = IslandPrefabDir + "/Cofre_Isla_Zona2.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject root;
        if (existing != null) root = PrefabUtility.LoadPrefabContents(path);
        else
        {
            root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            root.name = "Cofre_Isla_Zona2";
        }
        try
        {
            var so = new SerializedObject(root.GetComponent<IslandChest>());
            so.FindProperty("loot").objectReferenceValue = loot;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            if (existing != null) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }
        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        log.AppendLine($"Cofre_Isla_Zona2: variante de Cofre_Isla = {PrefabUtility.GetPrefabAssetType(saved)}, botín {loot.name}");
        return saved;
    }

    // ---------- Importación y materiales ----------

    static void ImportTextures(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(RealTex, "T_Z2*").Where(p => p.EndsWith(".jpg") || p.EndsWith(".png")))
        {
            var asset = path.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(asset);
            if (imp == null) { AssetDatabase.ImportAsset(asset); imp = (TextureImporter)AssetImporter.GetAtPath(asset); }
            var name = Path.GetFileNameWithoutExtension(asset);
            imp.textureType = name.EndsWith("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = name.EndsWith("_Color");
            imp.alphaSource = name.EndsWith("_Mask") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 4;
            imp.maxTextureSize = name.StartsWith("T_Z2Aguayo") ? 512 : 1024;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.crunchedCompression = false;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Texturas de la Zona 2: {n}");
    }

    static void ImportModels(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(RealMesh, "Z2_*.fbx"))
        {
            var asset = path.Replace('\\', '/');
            var imp = (ModelImporter)AssetImporter.GetAtPath(asset);
            if (imp == null) { AssetDatabase.ImportAsset(asset); imp = (ModelImporter)AssetImporter.GetAtPath(asset); }
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.importBlendShapes = false;
            imp.importVisibility = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.addCollider = false;
            imp.generateSecondaryUV = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.isReadable = true;           // static batching de las islas en tiempo de ejecución
            imp.weldVertices = true;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Modelos de la Zona 2: {n} FBX");
    }

    static Material BuildMaterial(string nameOrPath, MatSpec spec, bool isPath = false)
    {
        var path = isPath ? nameOrPath : RealMat + "/" + nameOrPath + ".mat";
        var shader = Shader.Find(spec.Unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        var color = Hex(spec.Hex);
        mat.SetColor("_BaseColor", color);
        Texture2D Tex(string f) => string.IsNullOrEmpty(f) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(RealTex + "/" + f);
        mat.SetTexture("_BaseMap", Tex(spec.Color));
        if (!spec.Unlit)
        {
            mat.SetFloat("_WorkflowMode", 1f);
            mat.SetTexture("_BumpMap", Tex(spec.Normal));
            mat.SetFloat("_BumpScale", 1f);
            var mask = Tex(spec.Mask);
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", spec.Smoothness);
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Cull", 2f);
            mat.SetFloat("_ReceiveShadows", 1f);
            mat.SetFloat("_CastShadows", 1f);
        }
        mat.SetFloat("_AlphaClip", 0f);
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        mat.enableInstancing = false;       // SRP Batcher (style.md 2.3)
        Validate(mat, spec.Unlit ? "UnlitShader" : "LitShader");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Lo mismo que hace el Editor al cargar un material de URP (palabras clave, cola, pasadas)
    static void Validate(Material mat, string gui)
    {
        var type = typeof(BaseShaderGUI).Assembly.GetType("UnityEditor.Rendering.Universal.ShaderGUI." + gui);
        if (type == null) return;
        ((ShaderGUI)Activator.CreateInstance(type, true)).ValidateMaterial(mat);
    }

    // ---------- Utilidades ----------

    static GameObject Node(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{NodePrefabDir}/{name}.prefab");
    static ItemData Item(string name) => AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{name}.asset");

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static Vector2 Bearing(float deg, float dist) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * dist;
    static Vector2 Polar(float deg, float r) => Bearing(deg, r);

    static float Ellipse(float a, float b, float t) =>
        a * b / Mathf.Sqrt(Sq(b * Mathf.Sin(t)) + Sq(a * Mathf.Cos(t)));

    static float Sq(float x) => x * x;

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    static int Tris(Mesh m)
    {
        if (m == null) return 0;
        var n = 0;
        for (var i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3;
        return n;
    }

    static int Tris(GameObject go) => go.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "LOD1").Sum(f => Tris(f.sharedMesh));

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

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
