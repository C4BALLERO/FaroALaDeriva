// Faro a la Deriva - F4-04: paso entre zonas. Crea (o actualiza) los datos de la Zona 1 y la Zona 2 y engancha
// ZoneDirector en Mar.unity. Idempotente: conserva los assets que ya existan y solo rellena sus referencias y valores.
//   1. Materiales de las islas de la Zona 2 (Simple Lit, colores planos de style.md §1.6) en
//      Assets/_Game/Art/Environment/Islands/Zona2/ (copias de M_Isla_Arena con otro color).
//   2. Metal: Nodo_Metal.asset (ResourceNodeData, pico de nivel 1) y la variante de prefab
//      Assets/_Game/Prefabs/World/ResourceNodes/Nodo_Metal_Veta.prefab (variante de Nodo_Roca_Veta con M_Real_VetaMetal).
//   3. Generador y nodos de la Zona 2: IslandGenConfig_Zona2.asset (biomas Ruinas y Cementerio de barcos; las islas
//      fijas las pone FixedIslandsZona2Builder, F4-05) y ResourceNodeLayout_Zona2.asset (vetas de metal).
//   4. Luz por fase de la Zona 2: LP_Z2_*.asset y DayNightLighting_Zona2.asset (tinte verdoso, niebla de noche #30484F).
//   5. Oleadas de la Zona 2: Oleada_Z2_N6..N10.asset y WaveSchedule_Zona2.asset (Chispas, Trepadores y, si ya existe
//      BebedorDeLuz.prefab (F4-07, BebedorBuilder), Bebedores de Luz y, si ya existe Ahogado.prefab (F4-08, AhogadoBuilder),
//      Ahogados; hueco sin prefab para el Capitán de Niebla F4-11).
//   6. Zonas: Zona1_AguasTranquilas.asset, Zona2_ArchipielagoHundido.asset y ZoneCatalog.asset.
//   7. Mar.unity: ZoneDirector en el objeto IslandField (mismo NetworkObject de escena) con el catálogo.
// No ejecuta ningún otro builder. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Zones/ZonesBuilder.cs" --entry "ZonesBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300

using System.Collections.Generic;
using System.Linq;
using System.Text;
using FaroALaDeriva.Enemies.Bosses;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Items;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.Lighting;
using FaroALaDeriva.World.ResourceNodes;
using FaroALaDeriva.World.Zones;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ZonesBuilder
{
    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string ZoneDir = "Assets/_Game/Data/World/Zones";
    const string WorldData = "Assets/_Game/Data/World";
    const string LightDir = "Assets/_Game/Data/World/Lighting";
    const string WaveDir = "Assets/_Game/Data/Enemies/Waves";
    const string NodeDataDir = "Assets/_Game/Data/ResourceNodes";
    const string NodePrefabDir = "Assets/_Game/Prefabs/World/ResourceNodes";
    const string IslandMatDir = "Assets/_Game/Art/Environment/Islands";
    const string Z2MatDir = IslandMatDir + "/Zona2";
    const string RealMatDir = "Assets/_Game/Art/Environment/Realista/Materials";

    static StringBuilder s_log;

    public static string Run()
    {
        s_log = new StringBuilder();
        EnsureFolder(ZoneDir);
        EnsureFolder(Z2MatDir);

        var mats = BuildMaterials();
        var metalPrefab = BuildMetalNode();
        var genZ2 = BuildIslandConfig(mats);
        var layoutZ2 = BuildLayout(metalPrefab);
        var lightZ2 = BuildLighting();
        var wavesZ2 = BuildWaves();
        var catalog = BuildZones(genZ2, layoutZ2, lightZ2, wavesZ2);
        WireScene(catalog);
        AssetDatabase.SaveAssets();
        return s_log.ToString();
    }

    // ---------- 1. Materiales ----------

    static Dictionary<string, Material> BuildMaterials()
    {
        var template = Load<Material>(IslandMatDir + "/M_Isla_Arena.mat");
        var colors = new Dictionary<string, string>
        {
            { "Arena", "#9C9281" },      // arena gris del archipiélago
            { "Verdin", "#5E8C7A" },     // verdín de cobre (cima)
            { "Roca", "#7F7A70" },       // roca gris más fría que la de la Zona 1
            { "Musgo", "#4F6B55" },      // matas de musgo y algas secas
            { "Ladrillo", "#985C48" },   // ladrillo (#A0563F de style.md, algo apagado: con la exposición se veía naranja)
            { "Piedra", "#9A9488" },     // columnas y losas
            { "Madera", "#5B4636" },     // madera podrida
            { "Metal", "#7A6A5E" }       // metal oxidado
        };
        var result = new Dictionary<string, Material>();
        foreach (var pair in colors)
        {
            var path = $"{Z2MatDir}/M_Isla_Z2_{pair.Key}.mat";
            var mat = Load<Material>(path);
            if (mat == null)
            {
                mat = new Material(template) { name = $"M_Isla_Z2_{pair.Key}" };
                AssetDatabase.CreateAsset(mat, path);
                s_log.AppendLine("creado " + path);
            }
            ColorUtility.TryParseHtmlString(pair.Value, out var c);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            EditorUtility.SetDirty(mat);
            result[pair.Key] = mat;
        }
        return result;
    }

    // ---------- 2. Metal ----------

    static ResourceNodeView BuildMetalNode()
    {
        var metal = Load<ItemData>("Assets/_Game/Data/Items/Metal.asset");
        var rockData = Load<ResourceNodeData>(NodeDataDir + "/Nodo_Roca.asset");
        var dataPath = NodeDataDir + "/Nodo_Metal.asset";
        var data = Load<ResourceNodeData>(dataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ResourceNodeData>();
            AssetDatabase.CreateAsset(data, dataPath);
            s_log.AppendLine("creado " + dataPath);
        }
        // Pico de madera (nivel 1): el metal es lo que da las herramientas de metal
        data.EditorSetup(ResourceNodeType.Rock, "Veta de metal", metal, 1, 4,
            rockData != null ? rockData.RequiredTool : ToolType.Pickaxe, 1, 0, 360f, rockData != null ? rockData.InteractRange : 2.5f);
        EditorUtility.SetDirty(data);

        // Material de la veta: el de la veta de roca, en óxido (sin amarillo)
        var vetaSrc = Load<Material>(RealMatDir + "/M_Real_Veta.mat");
        var vetaPath = RealMatDir + "/M_Real_VetaMetal.mat";
        var veta = Load<Material>(vetaPath);
        if (veta == null)
        {
            veta = new Material(vetaSrc) { name = "M_Real_VetaMetal" };
            AssetDatabase.CreateAsset(veta, vetaPath);
            s_log.AppendLine("creado " + vetaPath);
        }
        ColorUtility.TryParseHtmlString("#9A6A52", out var rust);
        veta.SetColor("_BaseColor", rust);
        if (veta.HasProperty("_Metallic")) veta.SetFloat("_Metallic", 0.55f);
        if (veta.HasProperty("_Smoothness")) veta.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(veta);

        var basePath = NodePrefabDir + "/Nodo_Roca_Veta.prefab";
        var variantPath = NodePrefabDir + "/Nodo_Metal_Veta.prefab";
        var existing = Load<GameObject>(variantPath);
        GameObject instance;
        var editingContents = existing != null;
        if (!editingContents)
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(basePath));
            s_log.AppendLine("creada la variante " + variantPath);
        }
        else
        {
            instance = PrefabUtility.LoadPrefabContents(variantPath);
        }
        instance.name = "Nodo_Metal_Veta";
        var view = instance.GetComponent<ResourceNodeView>();
        var so = new SerializedObject(view);
        so.FindProperty("data").objectReferenceValue = data;
        so.ApplyModifiedPropertiesWithoutUndo();
        // Solo el visual lleno cambia (el agotado es roca suelta)
        var full = so.FindProperty("fullVisual").objectReferenceValue as GameObject;
        if (full != null)
        {
            foreach (var r in full.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials;
                for (var i = 0; i < m.Length; i++)
                {
                    if (m[i] == vetaSrc) m[i] = veta;
                }
                r.sharedMaterials = m;
            }
        }
        var saved = PrefabUtility.SaveAsPrefabAsset(instance, variantPath);
        if (editingContents) PrefabUtility.UnloadPrefabContents(instance);
        else Object.DestroyImmediate(instance);
        var isVariant = PrefabUtility.GetPrefabAssetType(saved) == PrefabAssetType.Variant;
        s_log.AppendLine($"Nodo_Metal_Veta: variante={isVariant}, datos {data.DisplayName} ({data.Item?.name} x{data.AmountPerHit} por golpe, {data.HitsToDeplete} golpes)");
        return saved.GetComponent<ResourceNodeView>();
    }

    // ---------- 3. Generador y nodos de la Zona 2 ----------

    static IslandGenConfig BuildIslandConfig(Dictionary<string, Material> mats)
    {
        var path = WorldData + "/IslandGenConfig_Zona2.asset";
        var config = Load<IslandGenConfig>(path);
        if (config == null)
        {
            AssetDatabase.CopyAsset(WorldData + "/IslandGenConfig.asset", path);
            config = Load<IslandGenConfig>(path);
            s_log.AppendLine("creado " + path + " (copia de la Zona 1)");
        }
        // F4-05: las islas fijas (ruinas y mina del Tío) las pone FixedIslandsZona2Builder; aquí no se tocan
        if (config.fixedIslands == null) config.fixedIslands = new FixedIslandSlot[0];
        config.biomes = new[]
        {
            new IslandBiomeWeight { biome = IslandBiome.SunkenRuins, weight = 1f },
            new IslandBiomeWeight { biome = IslandBiome.ShipGraveyard, weight = 1f }
        };
        config.islandDiameter = new Vector2(10f, 21f);
        config.landmarksPerRadius = 0.55f;
        config.biomePalmFactor = 0.15f;
        config.biomeRockFactor = 0.6f;
        config.biomeBushFactor = 0.5f;
        config.sand = mats["Arena"];
        config.vegetation = mats["Verdin"];
        config.rock = mats["Roca"];
        config.palmTrunk = mats["Madera"];
        config.palmLeaves = mats["Musgo"];
        config.ruinBrick = mats["Ladrillo"];
        config.ruinStone = mats["Piedra"];
        config.wreckWood = mats["Madera"];
        config.wreckMetal = mats["Metal"];
        EditorUtility.SetDirty(config);
        return config;
    }

    static ResourceNodeLayout BuildLayout(ResourceNodeView metalPrefab)
    {
        var path = NodeDataDir + "/ResourceNodeLayout_Zona2.asset";
        var layout = Load<ResourceNodeLayout>(path);
        if (layout == null)
        {
            AssetDatabase.CopyAsset(NodeDataDir + "/ResourceNodeLayout.asset", path);
            layout = Load<ResourceNodeLayout>(path);
            s_log.AppendLine("creado " + path + " (copia de la Zona 1)");
        }
        var tropical = LoadNode("Nodo_Arbol_Tropical");
        layout.sandTreePrefabs = new[] { tropical };
        layout.vegetationTreePrefabs = new[] { tropical };
        layout.rockPrefabs = new[] { LoadNode("Nodo_Roca_Apilada") };
        layout.metalPrefabs = new[] { metalPrefab };
        layout.debrisPrefabs = new[] { LoadNode("Nodo_Restos_Tablones"), LoadNode("Nodo_Restos_Barril") };
        layout.treeChance = 0.35f;
        layout.metalChance = 0.35f;
        layout.ensureMetal = true;
        layout.floatingDebrisCount = new Vector2Int(5, 9);
        EditorUtility.SetDirty(layout);
        return layout;
    }

    static ResourceNodeView LoadNode(string name) => Load<GameObject>($"{NodePrefabDir}/{name}.prefab").GetComponent<ResourceNodeView>();

    // ---------- 4. Luz ----------

    static DayNightLightingConfig BuildLighting()
    {
        var z1 = Load<DayNightLightingConfig>(LightDir + "/DayNightLighting.asset");
        var dawn = ZoneProfileCopy(z1.dawn, "LP_Z2_Amanecer", p =>
        {
            p.fogColor = Hex("#B6B1B8");
            p.skyHorizon = Color.Lerp(p.skyHorizon, p.fogColor, 0.25f);
            p.waterShallow = Color.Lerp(p.waterShallow, Hex("#3E6A6A"), 0.4f);
            p.saturation = -6f;
        });
        var day = ZoneProfileCopy(z1.day, "LP_Z2_Dia", p =>
        {
            p.fogColor = Hex("#B7C6C2");
            p.fogStart = 32f;
            p.fogEnd = 200f;
            p.skyZenith = Hex("#6FA6AE");
            p.skyHorizon = Color.Lerp(p.skyHorizon, p.fogColor, 0.3f);
            p.lightColor = Hex("#F6E4C8");
            p.ambientSky = Hex("#9DBDB8");
            p.ambientEquator = Hex("#9DBDB8");
            p.ambientGround = Hex("#85A39C");
            p.waterShallow = Hex("#2E8580");
            p.waterDeep = Hex("#1E5A5E");
            p.saturation = -8f;
        });
        var dusk = ZoneProfileCopy(z1.dusk, "LP_Z2_Atardecer", p =>
        {
            p.fogColor = Hex("#A89BA0");
            p.skyHorizon = Color.Lerp(p.skyHorizon, p.fogColor, 0.25f);
            p.waterShallow = Color.Lerp(p.waterShallow, Hex("#355C64"), 0.4f);
            p.saturation = -6f;
        });
        var night = ZoneProfileCopy(z1.night, "LP_Z2_Noche", p =>
        {
            // style.md §1.6: tinte de la noche azul verdoso, niebla #30484F
            p.fogColor = Hex("#30484F");
            p.ambientSky = new Color(0.38f, 0.52f, 0.55f);
            p.ambientEquator = new Color(0.30f, 0.43f, 0.45f);
            p.ambientGround = new Color(0.24f, 0.34f, 0.36f);
            p.skyZenith = new Color(0.05f, 0.10f, 0.11f);
            p.skyHorizon = new Color(0.15f, 0.25f, 0.27f);
            p.waterShallow = new Color(0.05f, 0.15f, 0.16f);
            p.waterDeep = new Color(0.035f, 0.11f, 0.12f);
            p.waterFoam = new Color(0.17f, 0.30f, 0.32f);
        });
        var path = LightDir + "/DayNightLighting_Zona2.asset";
        var config = Load<DayNightLightingConfig>(path);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<DayNightLightingConfig>();
            AssetDatabase.CreateAsset(config, path);
            s_log.AppendLine("creado " + path);
        }
        config.dawn = dawn;
        config.day = day;
        config.dusk = dusk;
        config.night = night;
        config.fallback = day;
        config.cycleConfig = z1.cycleConfig;
        config.thickFog = z1.thickFog;
        config.horizonFadeDegrees = z1.horizonFadeDegrees;
        EditorUtility.SetDirty(config);
        return config;
    }

    // Copia del perfil de la Zona 1 con los cambios de la Zona 2 (se rehace siempre desde la Zona 1: idempotente).
    static LightingProfile ZoneProfileCopy(LightingProfile source, string name, System.Action<LightingProfile> tint)
    {
        var path = $"{LightDir}/{name}.asset";
        var profile = Load<LightingProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<LightingProfile>();
            AssetDatabase.CreateAsset(profile, path);
            s_log.AppendLine("creado " + path);
        }
        EditorUtility.CopySerialized(source, profile);
        profile.name = name;
        tint(profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    // ---------- 5. Oleadas ----------

    static WaveSchedule BuildWaves()
    {
        var n5 = Load<WaveData>(WaveDir + "/Oleada_Z1_N5.asset");
        var chispa = n5.batches[1].groups[0].prefab;
        var trepador = n5.batches[1].groups[1].prefab;
        s_log.AppendLine($"oleadas Z2 con {chispa.name} y {trepador.name}");

        WaveGroup G(NetworkObject prefab, int count) => new WaveGroup { prefab = prefab, count = count };
        WaveBatch B(string label, float time, WaveSide side, params WaveGroup[] groups) =>
            new WaveBatch { label = label, time = time, side = side, spreadDegrees = 30f, memberInterval = 0.5f, announce = true,
                groups = groups.ToList() };
        // Huecos de los ecos nuevos: grupo sin prefab (el spawner lo ignora) hasta F4-07 / F4-08
        WaveBatch Hole(string label, float time, int count) =>
            new WaveBatch { label = label, time = time, side = WaveSide.Random, spreadDegrees = 30f, memberInterval = 0.6f,
                announce = true, groups = new List<WaveGroup> { G(null, count) } };
        // Bebedores de Luz (F4-07): con su prefab si ya existe (BebedorBuilder); si no, el hueco de siempre
        var bebedorAsset = Load<GameObject>("Assets/_Game/Prefabs/Enemies/BebedorDeLuz.prefab");
        var bebedor = bebedorAsset != null ? bebedorAsset.GetComponent<NetworkObject>() : null;
        WaveBatch Drinkers(float time, int count) => bebedor != null
            ? new WaveBatch { label = "Bebedores de Luz", time = time, side = WaveSide.Random, spreadDegrees = 30f,
                memberInterval = 0.6f, announce = true, groups = new List<WaveGroup> { G(bebedor, count) } }
            : Hole("Bebedores de Luz (hueco F4-07)", time, count);
        // Ahogados (F4-08): con su prefab si ya existe (AhogadoBuilder); si no, el hueco de siempre
        var ahogadoAsset = Load<GameObject>("Assets/_Game/Prefabs/Enemies/Ahogado.prefab");
        var ahogado = ahogadoAsset != null ? ahogadoAsset.GetComponent<NetworkObject>() : null;
        WaveBatch Drowned(float time, int count) => ahogado != null
            ? new WaveBatch { label = "Ahogados", time = time, side = WaveSide.Random, spreadDegrees = 30f,
                memberInterval = 0.6f, announce = true, groups = new List<WaveGroup> { G(ahogado, count) } }
            : Hole("Ahogados (hueco F4-08)", time, count);

        var nights = new List<WaveData>
        {
            Wave(6, "Restos de barcos crujen en la niebla", false,
                B("Enjambre", 15f, WaveSide.Random, G(chispa, 5)),
                B("Mezcla", 55f, WaveSide.OppositeOfPrevious, G(chispa, 5), G(trepador, 1)),
                Drinkers(75f, 2),
                B("Trepadores", 95f, WaveSide.Random, G(trepador, 2)),
                Drowned(110f, 1)),
            Wave(7, "Las campanas hundidas suenan bajo el agua", false,
                B("Enjambre", 15f, WaveSide.Random, G(chispa, 6)),
                B("Mezcla", 50f, WaveSide.OppositeOfPrevious, G(chispa, 5), G(trepador, 2)),
                Drinkers(70f, 2),
                B("Cerco", 90f, WaveSide.AllAround, G(chispa, 4)),
                Drowned(100f, 2),
                B("Trepadores", 120f, WaveSide.Random, G(trepador, 2))),
            Wave(8, "La Bruma huele a óxido", false,
                B("Enjambre", 12f, WaveSide.Random, G(chispa, 6)),
                B("Mezcla", 45f, WaveSide.OppositeOfPrevious, G(chispa, 6), G(trepador, 2)),
                Drinkers(60f, 3),
                B("Trepadores", 80f, WaveSide.Random, G(trepador, 3)),
                Drowned(95f, 2),
                B("Cerco", 110f, WaveSide.AllAround, G(chispa, 6))),
            Wave(9, "Algo arrastra cadenas por el fondo", false,
                B("Enjambre", 12f, WaveSide.Random, G(chispa, 7)),
                B("Mezcla", 40f, WaveSide.OppositeOfPrevious, G(chispa, 6), G(trepador, 2)),
                Drinkers(55f, 3),
                B("Cerco", 75f, WaveSide.AllAround, G(chispa, 5)),
                Drowned(90f, 3),
                B("Trepadores", 100f, WaveSide.Random, G(trepador, 3)),
                B("Remate", 125f, WaveSide.OppositeOfPrevious, G(chispa, 6))),
            Wave(10, "Una vela negra se acerca entre la Bruma", true,
                B("Enjambre", 15f, WaveSide.Random, G(chispa, 6)),
                B("Mezcla", 60f, WaveSide.OppositeOfPrevious, G(chispa, 5), G(trepador, 2)),
                Drinkers(80f, 2),
                B("Trepadores", 105f, WaveSide.Random, G(trepador, 2)),
                Drowned(120f, 2))
        };

        var path = WaveDir + "/WaveSchedule_Zona2.asset";
        var schedule = Load<WaveSchedule>(path);
        if (schedule == null)
        {
            AssetDatabase.CopyAsset(WaveDir + "/WaveSchedule.asset", path);
            schedule = Load<WaveSchedule>(path);
            s_log.AppendLine("creado " + path + " (copia de la Zona 1)");
        }
        schedule.nights = nights;
        EditorUtility.SetDirty(schedule);
        s_log.AppendLine("WaveSchedule_Zona2: " + string.Join(", ", nights.Select(n => $"N{n.night} {n.TotalCount} ecos")));
        return schedule;
    }

    static WaveData Wave(int night, string intro, bool boss, params WaveBatch[] batches)
    {
        var path = $"{WaveDir}/Oleada_Z2_N{night}.asset";
        var data = Load<WaveData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<WaveData>();
            AssetDatabase.CreateAsset(data, path);
            s_log.AppendLine("creado " + path);
        }
        data.zone = 2;
        data.night = night;
        data.intro = intro;
        data.batches = batches.ToList();
        // Noche 10: hueco del Capitán de Niebla (F4-11) sin prefab
        data.boss = new WaveBossSlot { enabled = boss, prefab = null, time = 150f, side = WaveSide.Random, distance = 14f };
        data.modifier = new WaveModifier();
        EditorUtility.SetDirty(data);
        return data;
    }

    // ---------- 6. Zonas ----------

    static ZoneCatalog BuildZones(IslandGenConfig genZ2, ResourceNodeLayout layoutZ2, DayNightLightingConfig lightZ2,
        WaveSchedule wavesZ2)
    {
        var z1 = LoadOrCreate<ZoneProfile>($"{ZoneDir}/Zona1_AguasTranquilas.asset");
        z1.zone = 1;
        z1.displayName = "Aguas Tranquilas";
        z1.nights = new Vector2Int(1, 5);
        z1.islands = Load<IslandGenConfig>(WorldData + "/IslandGenConfig.asset");
        z1.resources = Load<ResourceNodeLayout>(NodeDataDir + "/ResourceNodeLayout.asset");
        z1.seedSalt = 0;
        z1.islandNames = new string[0]; // los de LighthouseNavigationConfig
        z1.lighting = Load<DayNightLightingConfig>(LightDir + "/DayNightLighting.asset");
        z1.waves = Load<WaveSchedule>(WaveDir + "/WaveSchedule.asset");
        z1.gateBoss = Load<BossData>("Assets/_Game/Data/Enemies/MedusaMadre_Jefe.asset");
        z1.gateBossName = "la Medusa Madre";
        z1.repeatBossNightUntilDefeated = true;
        z1.exitBearing = 20f;
        z1.exitDistance = 70f;
        z1.enterNotice = "Entráis en las Aguas Tranquilas";
        z1.velaEnterLine = string.Empty;
        z1.unlockNotice = string.Empty;
        z1.velaUnlockLine = string.Empty;
        z1.edgeDestinationName = "Rumbo a las Aguas Tranquilas";
        EditorUtility.SetDirty(z1);

        var z2 = LoadOrCreate<ZoneProfile>($"{ZoneDir}/Zona2_ArchipielagoHundido.asset");
        z2.zone = 2;
        z2.displayName = "Archipiélago Hundido";
        z2.nights = new Vector2Int(6, 10);
        z2.islands = genZ2;
        z2.resources = layoutZ2;
        z2.seedSalt = 2;
        z2.islandNames = new[]
        {
            "Bajío del Verdín", "Escollo de las Campanas", "Cayo Oxidado", "Punta del Naufragio",
            "Islote de la Torre Rota", "Bajo de San Telmo", "Arrecife de Cobre", "Isla de los Mástiles"
        };
        z2.lighting = lightZ2;
        z2.waves = wavesZ2;
        z2.gateBoss = null; // F4-11: Capitán de Niebla
        z2.gateBossName = "el Capitán de Niebla";
        z2.repeatBossNightUntilDefeated = true;
        z2.exitBearing = 20f;
        z2.exitDistance = 70f;
        z2.enterNotice = "Entráis en el Archipiélago Hundido";
        z2.velaEnterLine = "Mira esas ruinas... aquí hubo una ciudad antes de la Bruma. En los barcos varados hay vetas de metal: llévalo al Taller.";
        z2.unlockNotice = "La Medusa Madre ha caído: el Timón ya tiene la carta del Archipiélago Hundido";
        z2.velaUnlockLine = "¡Lo logramos! Más allá de la niebla está el Archipiélago Hundido. Sube al Timón y fija rumbo al borde, de día.";
        z2.edgeDestinationName = "Rumbo al Archipiélago Hundido";
        EditorUtility.SetDirty(z2);

        var catalog = LoadOrCreate<ZoneCatalog>($"{ZoneDir}/ZoneCatalog.asset");
        catalog.zones = new[] { z1, z2 };
        catalog.fogInSeconds = 14f;
        catalog.revealSeconds = 14f;
        catalog.borderFogRange = new Vector2(1f, 16f);
        EditorUtility.SetDirty(catalog);
        s_log.AppendLine($"ZoneCatalog: {string.Join(", ", catalog.zones.Select(z => $"{z.zone} {z.displayName}"))}");
        return catalog;
    }

    // ---------- 7. Escena ----------

    static void WireScene(ZoneCatalog catalog)
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty)
        {
            s_log.AppendLine("AVISO: la escena abierta tenía cambios sin guardar; no se toca Mar.unity");
            return;
        }
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var field = Object.FindObjectsByType<IslandField>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (field == null)
        {
            s_log.AppendLine("ERROR: no hay IslandField en Mar.unity");
            return;
        }
        var director = field.GetComponent<ZoneDirector>();
        if (director == null)
        {
            director = field.gameObject.AddComponent<ZoneDirector>();
            s_log.AppendLine("ZoneDirector añadido a " + field.name);
        }
        director.EditorSetup(catalog);
        EditorUtility.SetDirty(director);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var networkObject = field.GetComponent<NetworkObject>();
        var baked = networkObject != null && networkObject.NetworkedBehaviours != null
                    && networkObject.NetworkedBehaviours.Any(b => b is ZoneDirector);
        s_log.AppendLine(baked ? "ZoneDirector horneado en el NetworkObject de IslandField"
            : "AVISO: ZoneDirector no aparece en NetworkObject.NetworkedBehaviours de IslandField");
        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
    }

    // ---------- Utilidades ----------

    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = Load<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        s_log.AppendLine("creado " + path);
        return asset;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
