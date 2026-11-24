// Faro a la Deriva - F3-12 (piso 2, Taller) y F4-02 (piso 3, Timón). Constructor de los pisos del faro sin rehacer el faro.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Lighthouse/LighthouseFloorsConfig.asset (se conserva si existe: coste y textos; añade el piso 3 si
//     falta)
//   Assets/_Game/Data/Lighthouse/LighthouseNavigationConfig.asset (F4-02; se conserva si existe)
//   Assets/_Game/Art/Lighthouse/Placeholder/M_Marcador_Rumbo.mat (columna de luz del destino) y Mesh_Piso3_*.asset
//   Assets/_Game/Data/Recipes/Receta_HachaMetal/PicoMetal/RedMetal/EspadaFaro.asset (Taller, piso 2, zona 2) y
//     las añade a RecipeDatabase sin quitar las demás. Corrige Receta_Linterna si aún lleva Metal (decisión
//     "Metal solo en la Zona 2": 4 Madera + 3 Fibra + 2 Aceite de Luz).
//   Assets/_Game/Prefabs/Weapons/EspadaFaro_Visual.prefab (placeholder de cubos para @personajes)
//   Assets/_Game/Art/Lighthouse/Placeholder/Mesh_Piso2_*.asset (galería, escalera, barandillas, columna, tejado)
//   Assets/_Game/Scenes/Mar.unity, dentro de Faro_Placeholder (NetworkObject de escena):
//     - Piso2_Taller (APAGADO; lo enciende LighthouseFloors al construirlo): galería octogonal sobre el tejado del
//       piso 1 (5,1 m) con hueco para la escalera, escalera helicoidal pegada a la torre (de 210° a 345°), barandillas,
//       barrera invisible (Ignore Raycast), columna con tejado y AnclaLinterna (8,4 m), mesa del Taller (prefab
//       MesaDeTrabajo con CraftingStation Workshop, piso 2) a 135°.
//     - Piso1_Base/Obra_Piso2: punto de construcción (FloorBuildSite, E) al pie de la escalera.
//     - LighthouseFloors en la raíz (estado [Networked] de los pisos; se hornea en el NetworkObject al guardar).
//     - F4-02: Piso3_Timon (APAGADO): escalera helicoidal pegada a la columna del piso 2 (de 175° en la galería a 345°),
//       cubierta del piso 3 a 8,4 m con hueco sobre la escalera, barandillas y barrera invisible, columna con tejado y
//       AnclaLinterna (10,7 m) y el timón (LighthouseHelm + HelmWheelVisual) a 90°. Sustituye al tejado y la franja del
//       piso 2 (LighthouseFloorLevel.replaces). Piso2_Taller/Obra_Piso3: punto de construcción en la galería.
//     - LighthouseNavigation en la raíz del faro (rumbo [Networked]) y MarcadorRumbo (CourseMarker) en la raíz de la escena.
//   Assets/_Game/Prefabs/Player/Player.prefab: añade PlayerHelmsman si falta (después de PlayerBuilder, volver a ejecutar
//     BoatBuilder y este) y reconstruye la tabla de prefabs de Fusion.
//   Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset: obstáculos "Escalera_*" (minFloor 2) para los ecos de cubierta.
// No toca nada más del faro (cubierta, torre, mesa del piso 1, cofre, lámpara, linterna, amarre).
// Orden: ItemsBuilder -> ToolsBuilder -> este -> CombatBuilder (enlaza EspadaFaro_Visual).
// Tras LighthouseBuilder (rehace el faro): CraftingBuilder -> StorageBuilder -> LighthouseStateBuilder -> LampBuilder ->
// BeamBuilder -> DefeatBuilder -> BoatBuilder -> este. Tras PlayerBuilder: BoatBuilder -> este. BeamBuilder rehace Linterna_Haz: LighthouseFloors la vuelve a
// encontrar sola (primera LightBeam de los hijos), pero conviene volver a ejecutar este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs" --entry "FloorsBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Items;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Network;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class FloorsBuilder
{
    const string DataDir = "Assets/_Game/Data/Lighthouse";
    const string ConfigPath = DataDir + "/LighthouseFloorsConfig.asset";
    const string RecipesDir = "Assets/_Game/Data/Recipes";
    const string RecipeDatabasePath = RecipesDir + "/RecipeDatabase.asset";
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string ItemDatabasePath = ItemsDir + "/ItemDatabase.asset";
    const string SessionSettingsPath = "Assets/_Game/Data/Network/NetworkSessionSettings.asset";
    const string DeckLayoutPath = "Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset";
    const string ArtDir = "Assets/_Game/Art/Lighthouse/Placeholder";
    const string WeaponPrefabDir = "Assets/_Game/Prefabs/Weapons";
    const string SwordPrefabPath = WeaponPrefabDir + "/EspadaFaro_Visual.prefab";
    const string MesaPrefabPath = "Assets/_Game/Prefabs/Lighthouse/MesaDeTrabajo.prefab";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string NavConfigPath = DataDir + "/LighthouseNavigationConfig.asset";
    const string PlayerPrefabPath = "Assets/_Game/Prefabs/Player/Player.prefab";
    const string MarkerMaterialName = "M_Marcador_Rumbo";
    const string MarkerHex = "#FFC86B"; // luz cálida del faro (style.md)

    const string FaroName = "Faro_Placeholder";
    const string Floor1Name = "Piso1_Base";
    const string Floor2Name = "Piso2_Taller";
    const string SiteName = "Obra_Piso2";
    const string TallerName = "MesaDelTaller";
    const string TallerDisplayName = "Mesa del Taller";
    const string AnchorName = "AnclaLinterna";
    const string LanternName = "Linterna_Haz";
    const string ObstaclePrefix = "Escalera_";
    const string Floor3Name = "Piso3_Timon";
    const string Site3Name = "Obra_Piso3";
    const string HelmName = "Timon";
    const string MarkerName = "MarcadorRumbo";

    const int Sides = 8;
    const int BarrierLayer = 2; // Ignore Raycast: los jugadores chocan, la cámara y los rayos por defecto no

    // ---- Medidas (m, espacio local del faro; pivote en el nivel medio del mar). Ver docs/design/Pisos del faro.md ----
    // Piso 1 (LighthouseBuilder): cubierta 1,2; torre de apotema 2,6 hasta 4,8; tejado de apotema 2,9 hasta 5,1.
    const float DeckTop = 1.2f, TowerApothem = 2.6f, Floor1RoofApothem = 2.9f, Floor2Level = 5.1f, GalleryThickness = 0.3f;
    // Galería del piso 2: anillo octogonal desde el borde del tejado del piso 1 hasta 4,5 m, salvo el hueco de la escalera.
    const float GalleryApothem = 4.5f;
    // Escalera helicoidal pegada a la torre (rumbo 0 = +Z local, 90 = +X). Evita la puerta (180° ±14°), la lámpara
    // (45°), la rampa del agua (135°) y el amarre (90°). De la cubierta (1,2) a la galería (5,1) en 135°: unos 30–32°
    // de pendiente en el borde interior + 3° de balanceo < slopeLimit 45°.
    const float RampStart = 210f, RampEnd = 345f, RampInner = TowerApothem, RampOuter = 3.8f;
    // Hueco de la galería sobre la escalera: desde donde la escalera pasa de ~2,64 m (2,16 m libres bajo la galería
    // para la cápsula de 1,8 m) hasta lo alto.
    const float GapStart = 260f;
    // Barandillas (visibles, con collider) y barrera invisible del borde de la galería (como en la cubierta).
    const float RailHeight = 1f, RailThickness = 0.12f, RampRailThickness = 0.1f, RampRailStart = 222f;
    const float BarrierHeight = 2f, BarrierThickness = 0.4f;
    // Columna del piso 2 (soporta la linterna) y su tejado.
    const float ColumnApothem = 1.6f, ColumnHeight = 3f, TrimApothem = 1.7f, TrimHeight = 0.3f;
    const float Roof2Apothem = 1.9f, Roof2Thickness = 0.3f;
    // Mesa del Taller sobre la galería: a 135°, fondo a 0,3 m de la barrera, frente hacia la columna.
    const float TallerBearing = 135f, TallerRadius = 3.4f;
    // Punto de construcción al pie de la escalera.
    const float SiteBearing = 204f, SiteRadius = 3.3f, SiteInteractOut = 0.55f, SiteInteractHeight = 1f;
    // Paso de los obstáculos circulares de la escalera para los ecos de cubierta.
    const float ObstacleRadius = 0.65f, ObstacleApothem = 3.2f;

    // Coste inicial del piso 2 (GDD §2: Piedra para los pisos del faro). Se conserva si el asset ya existe.
    static readonly (string item, int amount)[] Floor2Cost = { ("Piedra", 20), ("Madera", 15), ("Fibra", 10) };

    // ---- Piso 3 (F4-02). Ver docs/design/Pisos del faro.md y Navegación del faro.md ----
    // Coste: Zona 1, sin Metal (decisión "Metal solo en la Zona 2"), algo más caro que el piso 2.
    static readonly (string item, int amount)[] Floor3Cost = { ("Piedra", 30), ("Madera", 20), ("Fibra", 15) };
    const int HelmFloor = 3;
    // Escalera helicoidal pegada a la columna del piso 2 (apotema 1,6 a 2,6), sobre el tejado del piso 1: de 175° (galería,
    // 5,1 m) a 345° (cubierta del piso 3, 8,4 m). Pendiente unos 34° en el borde interior + 3° de balanceo < 45°.
    // Evita la mesa del Taller (135°) y la salida de la escalera del piso 2 (345°, apotema 2,6 a 3,8).
    const float Stair3Start = 175f, Stair3End = 345f, Stair3Inner = ColumnApothem, Stair3Outer = 2.6f, Stair3RailStart = 190f;
    const float Floor3Level = 8.4f, Deck3Thickness = 0.3f, Deck3Apothem = 3.6f;
    // Hueco de la cubierta del piso 3 sobre la escalera: desde ~6,0 m de escalera (2,1 m libres bajo la cubierta) hasta lo alto.
    const float Hole3Start = 222f;
    // Columna del piso 3 (soporta la linterna) y su tejado: AnclaLinterna a 10,7 m.
    const float Pillar3Apothem = 1.0f, Pillar3Height = 2.0f, Trim3Apothem = 1.1f, Roof3Apothem = 1.3f;
    // Timón a 90°: pedestal a 2,95 m del eje, timonel a 2,1 m mirando hacia fuera (a la rueda).
    const float HelmBearing = 90f, HelmRadius = 2.95f, HelmStandRadius = 2.1f, WheelHeight = 1.15f, WheelRadius = 0.45f;
    // Obra del piso 3 en la galería, junto al pie de la escalera (por fuera del paso).
    const float Site3Bearing = 163f, Site3Radius = 3.55f;

    struct RecipeDef
    {
        public ushort Id;
        public string Asset, Result;
        public RecipeCategory Category;
        public (string item, int amount)[] Ingredients;
    }

    // Recetas del Taller (piso 2, zona 2: el Metal solo sale en la Zona 2). Ids de herramienta = 1 + (nivel−1)×10 +
    // (tipo−1), como los ids de item; armas en 50–99. Si existen solo se fuerzan id, categoría, resultado, mesa,
    // piso y zona (los ingredientes se conservan: tuning en el Inspector).
    static readonly RecipeDef[] Defs =
    {
        new RecipeDef { Id = 11, Asset = "Receta_HachaMetal", Result = "HachaMetal", Category = RecipeCategory.Tool,
            Ingredients = new[] { ("Metal", 4), ("Madera", 3), ("Fibra", 2) } },
        new RecipeDef { Id = 12, Asset = "Receta_PicoMetal", Result = "PicoMetal", Category = RecipeCategory.Tool,
            Ingredients = new[] { ("Metal", 4), ("Madera", 3), ("Fibra", 2) } },
        new RecipeDef { Id = 13, Asset = "Receta_RedMetal", Result = "RedMetal", Category = RecipeCategory.Tool,
            Ingredients = new[] { ("Metal", 3), ("Madera", 2), ("Fibra", 4) } },
        new RecipeDef { Id = 53, Asset = "Receta_EspadaFaro", Result = "EspadaFaro", Category = RecipeCategory.Weapon,
            Ingredients = new[] { ("Metal", 6), ("Madera", 2), ("Fibra", 2) } },
    };
    const int TallerFloor = 2, TallerZone = 2;

    // Linterna (52) sin Metal (decisión "Metal solo en la Zona 2").
    const string LanternRecipeAsset = "Receta_Linterna";
    static readonly (string item, int amount)[] LanternIngredients = { ("Madera", 4), ("Fibra", 3), ("AceiteDeLuz", 2) };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(RecipesDir);
        EnsureFolder(ArtDir);
        EnsureFolder(WeaponPrefabDir);

        var config = BuildConfig(log);
        BuildNavigationConfig(log);
        BuildRecipes(log);
        BuildSwordVisual(log);
        BuildMeshes(log);
        BuildFloor3Meshes(log);
        BuildMarkerMaterial(log);
        AssetDatabase.SaveAssets();
        AddHelmsmanToPlayer(log);
        PlaceInMar(log);
        UpdateDeckLayout(log);
        AssetDatabase.SaveAssets();
        var rebuilt = EditorApplication.ExecuteMenuItem("Tools/Fusion/Rebuild Prefab Table");
        log.AppendLine(rebuilt ? "tabla de prefabs de Fusion reconstruida" : "AVISO: no se pudo ejecutar Tools/Fusion/Rebuild Prefab Table");

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    // ---------- Datos ----------

    static LighthouseFloorsConfig BuildConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<LighthouseFloorsConfig>(ConfigPath);
        var created = config == null;
        if (created) config = ScriptableObject.CreateInstance<LighthouseFloorsConfig>();
        AddFloorIfMissing(config, TallerFloor, "Taller", Floor2Cost, log);
        AddFloorIfMissing(config, HelmFloor, "Timón", Floor3Cost, log);
        config.floors.Sort((a, b) => a.floor.CompareTo(b.floor));
        if (created) AssetDatabase.CreateAsset(config, ConfigPath);
        EditorUtility.SetDirty(config);
        return config;
    }

    static void AddFloorIfMissing(LighthouseFloorsConfig config, int floor, string displayName,
        (string item, int amount)[] cost, System.Text.StringBuilder log)
    {
        var existing = config.Get(floor);
        if (existing != null)
        {
            log.AppendLine($"LighthouseFloorsConfig: piso {floor} conservado = " +
                           string.Join(" + ", existing.cost.Select(c => $"{c.amount} {(c.item != null ? c.item.DisplayName : "?")}")));
            return;
        }
        var definition = new LighthouseFloorDefinition { floor = floor, displayName = displayName };
        foreach (var (item, amount) in cost)
        {
            var data = LoadItem(item, log);
            if (data != null) definition.cost.Add(new RecipeIngredient(data, amount));
        }
        config.floors.Add(definition);
        log.AppendLine($"LighthouseFloorsConfig: piso {floor} ({displayName}) = " +
                       string.Join(" + ", definition.cost.Select(c => $"{c.amount} {c.item.DisplayName}")));
    }

    static LighthouseNavigationConfig BuildNavigationConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<LighthouseNavigationConfig>(NavConfigPath);
        if (config != null)
        {
            log.AppendLine("LighthouseNavigationConfig conservado");
            return config;
        }
        config = ScriptableObject.CreateInstance<LighthouseNavigationConfig>();
        AssetDatabase.CreateAsset(config, NavConfigPath);
        log.AppendLine($"LighthouseNavigationConfig creado: crucero {config.cruiseSpeed} m/s, aceleración {config.acceleration} m/s²");
        return config;
    }

    static void BuildMarkerMaterial(System.Text.StringBuilder log)
    {
        var path = ArtDir + "/" + MarkerMaterialName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (material == null)
        {
            material = new Material(shader) { name = MarkerMaterialName };
            AssetDatabase.CreateAsset(material, path);
        }
        else if (shader != null)
        {
            material.shader = shader;
        }
        ColorUtility.TryParseHtmlString(MarkerHex, out var color);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        material.color = color;
        EditorUtility.SetDirty(material);
        log.AppendLine(path + " listo");
    }

    // Añade PlayerHelmsman al prefab del jugador (PlayerBuilder rehace el prefab entero).
    static void AddHelmsmanToPlayer(System.Text.StringBuilder log)
    {
        var playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (playerRoot.GetComponent<PlayerHelmsman>() == null)
            {
                playerRoot.AddComponent<PlayerHelmsman>();
                PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
                log.AppendLine("PlayerHelmsman añadido a Player.prefab");
            }
            else
            {
                log.AppendLine("Player.prefab ya tenía PlayerHelmsman");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }
    }

    static void BuildRecipes(System.Text.StringBuilder log)
    {
        var database = AssetDatabase.LoadAssetAtPath<RecipeDatabase>(RecipeDatabasePath);
        if (database == null)
        {
            log.AppendLine("ERROR: falta " + RecipeDatabasePath + " (ejecutar CraftingBuilder una vez)");
            return;
        }
        var recipes = database.Recipes.Where(r => r != null).ToList();
        foreach (var def in Defs)
        {
            var result = LoadItem(def.Result, log);
            if (result == null) continue;
            var path = $"{RecipesDir}/{def.Asset}.asset";
            var recipe = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
            if (recipe == null)
            {
                var ingredients = new List<RecipeIngredient>();
                foreach (var (item, amount) in def.Ingredients)
                {
                    var data = LoadItem(item, log);
                    if (data != null) ingredients.Add(new RecipeIngredient(data, amount));
                }
                recipe = ScriptableObject.CreateInstance<RecipeData>();
                // Antes de CreateAsset: así OnValidate no ve el id 0
                recipe.EditorSetup(def.Id, def.Category, result, 1, ingredients, CraftingStationType.Workshop,
                    TallerFloor, TallerZone, 0f);
                AssetDatabase.CreateAsset(recipe, path);
                log.AppendLine($"{def.Asset} creada (id {def.Id})");
            }
            else
            {
                recipe.EditorSetup(def.Id, def.Category, result, recipe.ResultAmount, recipe.Ingredients,
                    CraftingStationType.Workshop, TallerFloor, TallerZone, recipe.CraftSeconds);
            }
            EditorUtility.SetDirty(recipe);
            recipes.RemoveAll(r => r != recipe && r.Id == def.Id);
            if (!recipes.Contains(recipe)) recipes.Add(recipe);
            log.AppendLine($"{def.Asset}: " + string.Join(" + ", recipe.Ingredients.Select(i => $"{i.amount} {i.item.DisplayName}")) +
                           $" -> {result.DisplayName} (Taller, piso {recipe.RequiredFloor}, zona {recipe.UnlockZone})");
        }

        // Linterna sin Metal
        var lantern = AssetDatabase.LoadAssetAtPath<RecipeData>($"{RecipesDir}/{LanternRecipeAsset}.asset");
        var metal = LoadItem("Metal", log);
        if (lantern == null)
        {
            log.AppendLine("AVISO: falta " + LanternRecipeAsset + " (ejecutar CraftingBuilder)");
        }
        else if (lantern.Ingredients.Any(i => i.item == metal))
        {
            var ingredients = new List<RecipeIngredient>();
            foreach (var (item, amount) in LanternIngredients)
            {
                var data = LoadItem(item, log);
                if (data != null) ingredients.Add(new RecipeIngredient(data, amount));
            }
            lantern.EditorSetup(lantern.Id, lantern.Category, lantern.Result, lantern.ResultAmount, ingredients,
                lantern.Station, lantern.RequiredFloor, lantern.UnlockZone, lantern.CraftSeconds);
            EditorUtility.SetDirty(lantern);
            log.AppendLine($"{LanternRecipeAsset}: sin Metal -> " +
                           string.Join(" + ", ingredients.Select(i => $"{i.amount} {i.item.DisplayName}")));
        }
        else
        {
            log.AppendLine($"{LanternRecipeAsset} conservada: " +
                           string.Join(" + ", lantern.Ingredients.Select(i => $"{i.amount} {i.item.DisplayName}")));
        }

        database.EditorSetRecipes(recipes.OrderBy(r => r.Id));
        EditorUtility.SetDirty(database);
        var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        var errors = database.Validate(items);
        foreach (var error in errors) log.AppendLine("ERROR: " + error);
        var settings = AssetDatabase.LoadAssetAtPath<NetworkSessionSettings>(SessionSettingsPath);
        if (settings != null && settings.recipeDatabase != database)
        {
            settings.recipeDatabase = database;
            EditorUtility.SetDirty(settings);
        }
        log.AppendLine($"RecipeDatabase: {database.Count} recetas, {errors.Count} errores");
    }

    static ItemData LoadItem(string asset, System.Text.StringBuilder log)
    {
        var item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{asset}.asset");
        if (item == null) log.AppendLine($"ERROR: falta el item {asset} (ejecutar ItemsBuilder)");
        return item;
    }

    // ---------- Espada de faro (visual placeholder) ----------

    // Origen = empuñadura, +Z = punta, hijo "Tip" en la punta (convención de WeaponsVisualBuilder). Sin colliders.
    static void BuildSwordVisual(System.Text.StringBuilder log)
    {
        var wood = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Madera.mat");
        var accent = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Acento.mat");
        var iron = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Mesa_Hierro.mat");
        var root = new GameObject("EspadaFaro_Visual");
        try
        {
            Box("Puno", root.transform, new Vector3(0f, 0f, 0f), new Vector3(0.035f, 0.035f, 0.2f), wood, false);
            Box("Pomo", root.transform, new Vector3(0f, 0f, -0.115f), new Vector3(0.05f, 0.05f, 0.04f), accent, false);
            Box("Guarda", root.transform, new Vector3(0f, 0f, 0.115f), new Vector3(0.22f, 0.035f, 0.04f), accent, false);
            Box("Hoja", root.transform, new Vector3(0f, 0f, 0.51f), new Vector3(0.07f, 0.014f, 0.75f), iron, false);
            var tip = Box("Punta", root.transform, new Vector3(0f, 0f, 0.9f), new Vector3(0.05f, 0.014f, 0.05f), iron, false);
            tip.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var marker = new GameObject("Tip").transform;
            marker.SetParent(root.transform, false);
            marker.localPosition = new Vector3(0f, 0f, 0.92f);
            PrefabUtility.SaveAsPrefabAsset(root, SwordPrefabPath);
            log.AppendLine(SwordPrefabPath + " guardado");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------- Mallas ----------

    static void BuildMeshes(System.Text.StringBuilder log)
    {
        // Escalera: cuña maciza desde la cubierta hasta la rampa (sin cara interior: va pegada a la torre)
        SaveMesh(Sector("Mesh_Piso2_Escalera", RampInner, RampOuter, RampStart, RampEnd, b => DeckTop, RampTop, false));
        SaveMesh(Sector("Mesh_Piso2_EscaleraBarandilla", RampOuter - RampRailThickness, RampOuter, RampRailStart, RampEnd,
            RampTop, b => RampTop(b) + RailHeight, true));
        // Galería: de lo alto de la escalera, dando la vuelta, hasta el hueco (sin cara interior: toca el tejado del piso 1)
        var g0 = RampEnd;
        var g1 = GapStart + 360f;
        SaveMesh(Sector("Mesh_Piso2_Galeria", Floor1RoofApothem, GalleryApothem, g0, g1,
            b => Floor2Level - GalleryThickness, b => Floor2Level, false));
        SaveMesh(Sector("Mesh_Piso2_Barandilla", GalleryApothem - RailThickness, GalleryApothem, g0, g1,
            b => Floor2Level, b => Floor2Level + RailHeight, true));
        SaveMesh(Sector("Mesh_Piso2_Barrera", GalleryApothem - BarrierThickness, GalleryApothem, g0, g1,
            b => Floor2Level, b => Floor2Level + BarrierHeight, true));
        SaveMesh(Prism("Mesh_Piso2_Columna", ColumnApothem, 0f, ColumnHeight));
        SaveMesh(Prism("Mesh_Piso2_Franja", TrimApothem, 0f, TrimHeight));
        SaveMesh(Prism("Mesh_Piso2_Tejado", Roof2Apothem, 0f, Roof2Thickness));
        log.AppendLine($"Mallas del piso 2: escalera {RampStart}-{RampEnd} grados ({DeckTop}-{Floor2Level} m, " +
                       $"{RampInner}-{RampOuter} m), galería {g0}-{g1 - 360f} grados hasta {GalleryApothem} m");
    }

    // Piso 3 (F4-02): escalera, cubierta con hueco, barandillas, barrera y columna con tejado.
    static void BuildFloor3Meshes(System.Text.StringBuilder log)
    {
        // Escalera: cuña maciza desde la galería hasta la rampa (sin cara interior: va pegada a la columna)
        SaveMesh(Sector("Mesh_Piso3_Escalera", Stair3Inner, Stair3Outer, Stair3Start, Stair3End, b => Floor2Level, Stair3Top, false));
        // Barandilla por fuera de la escalera (de lo alto de la galería a lo alto: también borde del hueco arriba)
        SaveMesh(Sector("Mesh_Piso3_EscaleraBarandilla", Stair3Outer - RampRailThickness, Stair3Outer, Stair3RailStart,
            Stair3End, Stair3Top, b => Stair3Top(b) + RailHeight, true));
        // Cubierta: centro sobre la columna, anillo interior salvo el hueco y anillo exterior entero
        var bottom = Floor3Level - Deck3Thickness;
        SaveMesh(Prism("Mesh_Piso3_Centro", Stair3Inner, bottom, Floor3Level));
        SaveMesh(Sector("Mesh_Piso3_AnilloInterior", Stair3Inner, Stair3Outer, Stair3End, Hole3Start + 360f,
            b => bottom, b => Floor3Level, false));
        SaveMesh(Sector("Mesh_Piso3_AnilloExterior", Stair3Outer, Deck3Apothem, 0f, 360f, b => bottom, b => Floor3Level, false));
        SaveMesh(Sector("Mesh_Piso3_Barandilla", Deck3Apothem - RailThickness, Deck3Apothem, 0f, 360f,
            b => Floor3Level, b => Floor3Level + RailHeight, true));
        SaveMesh(Sector("Mesh_Piso3_Barrera", Deck3Apothem - BarrierThickness, Deck3Apothem, 0f, 360f,
            b => Floor3Level, b => Floor3Level + BarrierHeight, true));
        SaveMesh(Prism("Mesh_Piso3_Columna", Pillar3Apothem, 0f, Pillar3Height));
        SaveMesh(Prism("Mesh_Piso3_Franja", Trim3Apothem, 0f, TrimHeight));
        SaveMesh(Prism("Mesh_Piso3_Tejado", Roof3Apothem, 0f, Roof2Thickness));
        log.AppendLine($"Mallas del piso 3: escalera {Stair3Start}-{Stair3End} grados ({Floor2Level}-{Floor3Level} m, " +
                       $"{Stair3Inner}-{Stair3Outer} m), cubierta hasta {Deck3Apothem} m con hueco {Hole3Start}-{Stair3End} grados");
    }

    // Altura de la escalera del piso 3 en un rumbo (lineal de Stair3Start a Stair3End).
    static float Stair3Top(float bearing) =>
        Mathf.Lerp(Floor2Level, Floor3Level, Mathf.InverseLerp(Stair3Start, Stair3End, bearing));

    // Altura de la rampa en un rumbo (lineal de RampStart a RampEnd).
    static float RampTop(float bearing) =>
        Mathf.Lerp(DeckTop, Floor2Level, Mathf.InverseLerp(RampStart, RampEnd, bearing));

    static float OctRadius(float apothem, float bearing)
    {
        var step = 360f / Sides;
        var delta = Mathf.Repeat(bearing + step * 0.5f, step) - step * 0.5f;
        return apothem / Mathf.Cos(delta * Mathf.Deg2Rad);
    }

    // Punto del octógono de apotema 'apothem' (cara 0 hacia +Z) en el rumbo dado, a la altura y.
    static Vector3 P(float bearing, float apothem, float y)
    {
        var r = OctRadius(apothem, bearing);
        var rad = bearing * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad) * r, y, Mathf.Cos(rad) * r);
    }

    // Rumbos de muestreo de b0 a b1: incluye las esquinas del octógono (22,5 + 45k grados) y parte cada cara en
    // trozos de como mucho maxStep grados (las aristas del octógono quedan rectas).
    static List<float> Bearings(float b0, float b1, float maxStep)
    {
        var breaks = new List<float> { b0 };
        var first = Mathf.Ceil((b0 - 22.5f) / 45f) * 45f + 22.5f;
        for (var c = first; c < b1 - 0.001f; c += 45f)
            if (c > b0 + 0.001f) breaks.Add(c);
        breaks.Add(b1);
        var result = new List<float> { b0 };
        for (var i = 1; i < breaks.Count; i++)
        {
            var a = breaks[i - 1];
            var b = breaks[i];
            var pieces = Mathf.Max(1, Mathf.CeilToInt((b - a) / maxStep));
            for (var k = 1; k <= pieces; k++) result.Add(Mathf.Lerp(a, b, (float)k / pieces));
        }
        return result;
    }

    // Sector macizo de anillo octogonal entre dos apotemas y dos rumbos, con suelo y techo función del rumbo.
    // Sombreado plano (vértices sin compartir). innerWall = cara hacia el centro.
    static Mesh Sector(string name, float aIn, float aOut, float b0, float b1, Func<float, float> bottom,
        Func<float, float> top, bool innerWall)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var bearings = Bearings(b0, b1, 5f);
        for (var i = 1; i < bearings.Count; i++)
        {
            float a = bearings[i - 1], b = bearings[i];
            float ta = top(a), tb = top(b), ba = bottom(a), bb = bottom(b);
            var mid = (a + b) * 0.5f * Mathf.Deg2Rad;
            var outward = new Vector3(Mathf.Sin(mid), 0f, Mathf.Cos(mid));
            Quad(verts, tris, P(a, aIn, ta), P(b, aIn, tb), P(b, aOut, tb), P(a, aOut, ta), Vector3.up);
            Quad(verts, tris, P(a, aIn, ba), P(b, aIn, bb), P(b, aOut, bb), P(a, aOut, ba), Vector3.down);
            Quad(verts, tris, P(a, aOut, ba), P(b, aOut, bb), P(b, aOut, tb), P(a, aOut, ta), outward);
            if (innerWall) Quad(verts, tris, P(a, aIn, ba), P(b, aIn, bb), P(b, aIn, tb), P(a, aIn, ta), -outward);
        }
        // Tapas de los extremos (normal según el sentido del rumbo)
        foreach (var (bearing, sign) in new[] { (b0, -1f), (b1, 1f) })
        {
            var rad = bearing * Mathf.Deg2Rad;
            var tangent = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad)) * sign;
            Quad(verts, tris, P(bearing, aIn, bottom(bearing)), P(bearing, aOut, bottom(bearing)),
                P(bearing, aOut, top(bearing)), P(bearing, aIn, top(bearing)), tangent);
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Cuadrilátero (dos triángulos) orientado hacia 'facing'. Se salta lo que no tiene área.
    static void Quad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
    {
        Tri(verts, tris, a, b, c, facing);
        Tri(verts, tris, a, c, d, facing);
    }

    static void Tri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
    {
        var normal = Vector3.Cross(b - a, c - a);
        if (normal.sqrMagnitude < 1e-8f) return;
        // Unity: caras frontales en sentido horario; se corrige según la normal deseada
        if (Vector3.Dot(normal, facing) < 0f) { var t = b; b = c; c = t; }
        tris.Add(verts.Count); verts.Add(a);
        tris.Add(verts.Count); verts.Add(b);
        tris.Add(verts.Count); verts.Add(c);
    }

    // Prisma octogonal con tapas, sombreado plano, cara 0 hacia +Z (igual que LighthouseBuilder).
    static Mesh Prism(string name, float apothem, float y0, float y1)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var step = 360f / Sides;
        for (var i = 0; i < Sides; i++)
        {
            float a = (i - 0.5f) * step, b = (i + 0.5f) * step;
            var rad = i * step * Mathf.Deg2Rad;
            var outward = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            Quad(verts, tris, P(a, apothem, y0), P(b, apothem, y0), P(b, apothem, y1), P(a, apothem, y1), outward);
            Tri(verts, tris, new Vector3(0f, y1, 0f), P(a, apothem, y1), P(b, apothem, y1), Vector3.up);
            Tri(verts, tris, new Vector3(0f, y0, 0f), P(a, apothem, y0), P(b, apothem, y0), Vector3.down);
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Actualiza la malla en su sitio para conservar el GUID
    static void SaveMesh(Mesh mesh)
    {
        var path = ArtDir + "/" + mesh.name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return;
        }
        existing.Clear();
        existing.SetVertices(mesh.vertices);
        existing.SetTriangles(mesh.triangles, 0);
        existing.RecalculateNormals();
        existing.RecalculateBounds();
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
    }

    // ---------- Escena ----------

    static void PlaceInMar(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + " en Mar (ejecutar LighthouseBuilder y los demás antes)");
            return;
        }
        var floor1 = faro.transform.Find(Floor1Name);
        if (floor1 == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + "/" + Floor1Name);
            return;
        }
        // OpenScene descarga los assets sin uso: se cargan por ruta después de abrirla
        var wood = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Madera.mat");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Piedra.mat");
        var accent = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Acento.mat");
        var config = AssetDatabase.LoadAssetAtPath<LighthouseFloorsConfig>(ConfigPath);
        Mesh M(string n) => AssetDatabase.LoadAssetAtPath<Mesh>(ArtDir + "/" + n + ".asset");

        var old2 = faro.transform.Find(Floor2Name);
        if (old2 != null)
        {
            Object.DestroyImmediate(old2.gameObject);
            log.AppendLine(Floor2Name + " anterior borrado");
        }
        var old3 = faro.transform.Find(Floor3Name);
        if (old3 != null)
        {
            Object.DestroyImmediate(old3.gameObject);
            log.AppendLine(Floor3Name + " anterior borrado");
        }
        var oldMarker = scene.GetRootGameObjects().FirstOrDefault(r => r.name == MarkerName);
        if (oldMarker != null)
        {
            Object.DestroyImmediate(oldMarker);
            log.AppendLine(MarkerName + " anterior borrado");
        }
        var oldSite = floor1.Find(SiteName);
        if (oldSite != null)
        {
            Object.DestroyImmediate(oldSite.gameObject);
            log.AppendLine(SiteName + " anterior borrada");
        }

        // ---- Piso 2 (apagado hasta que se construya) ----
        var root = new GameObject(Floor2Name);
        root.transform.SetParent(faro.transform, false);

        Solid("Escalera", root.transform, M("Mesh_Piso2_Escalera"), stone, false);
        Solid("Escalera_Barandilla", root.transform, M("Mesh_Piso2_EscaleraBarandilla"), wood, false);
        Solid("Galeria", root.transform, M("Mesh_Piso2_Galeria"), wood, false);
        Solid("Galeria_Barandilla", root.transform, M("Mesh_Piso2_Barandilla"), wood, false);
        var barrier = Solid("Galeria_Barrera", root.transform, M("Mesh_Piso2_Barrera"), null, false);
        barrier.layer = BarrierLayer;
        // Remates de la galería: borde del hueco (lado de la galería, rumbo decreciente) y salida de la escalera
        // (solo por fuera de la barandilla de la escalera, con su barrera invisible)
        RadialRail("Hueco_Barandilla", root.transform, GapStart, Floor1RoofApothem, GalleryApothem, -1f,
            RailHeight, RailThickness, wood);
        RadialRail("Salida_Barandilla", root.transform, RampEnd, RampOuter, GalleryApothem, 1f,
            RailHeight, RailThickness, wood);
        var exitBarrier = RadialRail("Salida_Barrera", root.transform, RampEnd, RampOuter, GalleryApothem, 1f,
            BarrierHeight, BarrierThickness, null);
        exitBarrier.layer = BarrierLayer;

        // Puntales bajo la galería en las esquinas que no caen sobre la escalera (solo visual)
        var struts = new GameObject("Puntales").transform;
        struts.SetParent(root.transform, false);
        foreach (var bearing in new[] { 22.5f, 67.5f, 112.5f, 157.5f, 202.5f })
        {
            var a = P(bearing, TowerApothem, Floor2Level - GalleryThickness - 1f);
            var b = P(bearing, GalleryApothem - 0.25f, Floor2Level - GalleryThickness);
            var strut = Box($"Puntal_{bearing:0}", struts, (a + b) * 0.5f, new Vector3(0.14f, 0.14f, (b - a).magnitude), wood, false);
            strut.transform.localRotation = Quaternion.LookRotation(b - a);
        }

        // Columna con tejado: soporta la linterna del haz
        var tower = new GameObject("Torre_Piso2").transform;
        tower.SetParent(root.transform, false);
        var column = MeshObject("Columna", tower, M("Mesh_Piso2_Columna"), stone, Vector3.up * Floor2Level);
        AddMeshCollider(column, M("Mesh_Piso2_Columna"), true);
        var trim2 = MeshObject("Franja", tower, M("Mesh_Piso2_Franja"), accent, Vector3.up * (Floor2Level + ColumnHeight - TrimHeight));
        var roof = MeshObject("Tejado", tower, M("Mesh_Piso2_Tejado"), stone, Vector3.up * (Floor2Level + ColumnHeight));
        AddMeshCollider(roof, M("Mesh_Piso2_Tejado"), true);
        var anchor = new GameObject(AnchorName).transform;
        anchor.SetParent(tower, false);
        anchor.localPosition = Vector3.up * (Floor2Level + ColumnHeight + Roof2Thickness);

        // Mesa del Taller: la mesa de trabajo (prefab) con CraftingStation de tipo Workshop en el piso 2
        var mesaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MesaPrefabPath);
        if (mesaPrefab == null)
        {
            log.AppendLine("ERROR: falta " + MesaPrefabPath + " (ejecutar CraftingBuilder una vez)");
        }
        else
        {
            var mesa = (GameObject)PrefabUtility.InstantiatePrefab(mesaPrefab, scene);
            mesa.name = TallerName;
            mesa.transform.SetParent(root.transform, false);
            var outward = Quaternion.Euler(0f, TallerBearing, 0f);
            mesa.transform.localPosition = outward * Vector3.forward * TallerRadius + Vector3.up * Floor2Level;
            mesa.transform.localRotation = Quaternion.Euler(0f, TallerBearing + 180f, 0f);
            var station = mesa.GetComponent<CraftingStation>();
            var so = new SerializedObject(station);
            so.FindProperty("stationType").intValue = (int)CraftingStationType.Workshop;
            so.FindProperty("floor").intValue = TallerFloor;
            so.FindProperty("displayName").stringValue = TallerDisplayName;
            so.ApplyModifiedPropertiesWithoutUndo();
            var p = mesa.transform.localPosition;
            log.AppendLine($"{TallerName}: {station.StationType}, piso {station.Floor}, local ({p.x:F2},{p.y:F2},{p.z:F2})");
        }
        // F4-02: obra del piso 3 en la galería (solo se ve con el piso 2 y sin el 3)
        var site3 = BuildSite(Site3Name, root.transform, Site3Bearing, Site3Radius, Floor2Level, true, config, HelmFloor,
            stone, wood, accent);
        root.SetActive(false);

        // ---- Piso 3: Timón (F4-02, apagado hasta que se construya) ----
        var navConfig = AssetDatabase.LoadAssetAtPath<LighthouseNavigationConfig>(NavConfigPath);
        var floor3 = BuildFloor3(faro.transform, navConfig, stone, wood, accent, M, out var anchor3, log);

        // ---- Punto de construcción al pie de la escalera (piso 1) ----
        var site = new GameObject(SiteName);
        site.transform.SetParent(floor1, false);
        var siteDir = Quaternion.Euler(0f, SiteBearing, 0f);
        site.transform.localPosition = siteDir * Vector3.forward * SiteRadius + Vector3.up * DeckTop;
        site.transform.localRotation = siteDir; // +Z hacia fuera: el jugador construye desde el anillo de la cubierta
        var visual = new GameObject("Visual").transform;
        visual.SetParent(site.transform, false);
        Box("Bloque_0", visual, new Vector3(-0.2f, 0.15f, 0f), new Vector3(0.45f, 0.3f, 0.4f), stone, false);
        Box("Bloque_1", visual, new Vector3(0.25f, 0.13f, 0.05f), new Vector3(0.4f, 0.26f, 0.36f), stone, false);
        Box("Bloque_2", visual, new Vector3(0f, 0.42f, 0f), new Vector3(0.4f, 0.24f, 0.36f), stone, false);
        var plank0 = Box("Tablon_0", visual, new Vector3(0.05f, 0.58f, -0.05f), new Vector3(1.1f, 0.05f, 0.18f), wood, false);
        plank0.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
        var plank1 = Box("Tablon_1", visual, new Vector3(-0.05f, 0.63f, 0.08f), new Vector3(1.0f, 0.05f, 0.16f), wood, false);
        plank1.transform.localRotation = Quaternion.Euler(0f, -8f, 0f);
        Box("Cuerda", visual, new Vector3(0.05f, 0.6f, 0f), new Vector3(0.05f, 0.14f, 0.42f), accent, false);
        var sitePoint = new GameObject("PuntoInteraccion").transform;
        sitePoint.SetParent(site.transform, false);
        sitePoint.localPosition = new Vector3(0f, SiteInteractHeight, SiteInteractOut);
        var buildSite = site.AddComponent<FloorBuildSite>();
        buildSite.EditorSetup(config, TallerFloor, sitePoint);
        var sp = site.transform.localPosition;
        log.AppendLine($"{SiteName} en {Floor1Name} local ({sp.x:F2},{sp.y:F2},{sp.z:F2}), rumbo {SiteBearing}");

        // ---- Estado en red en la raíz del faro ----
        var floors = faro.GetComponent<LighthouseFloors>();
        if (floors == null)
        {
            floors = faro.AddComponent<LighthouseFloors>();
            log.AppendLine("LighthouseFloors añadido a " + FaroName);
        }
        var beam = faro.GetComponentInChildren<LightBeam>(true);
        if (beam == null) log.AppendLine("AVISO: no hay " + LanternName + " (ejecutar BeamBuilder y después este)");
        var level = new LighthouseFloorLevel
        {
            floor = TallerFloor,
            root = root,
            lanternAnchor = anchor,
            buildSite = site
        };
        var level3 = new LighthouseFloorLevel
        {
            floor = HelmFloor,
            root = floor3,
            lanternAnchor = anchor3,
            buildSite = site3,
            // La cubierta del piso 3 sustituye al tejado y la franja del piso 2 (estorbarían en lo alto de la escalera)
            replaces = new List<GameObject> { roof, trim2 }
        };
        floors.EditorSetup(config, new[] { level, level3 }, beam != null ? beam.transform : null);
        EditorUtility.SetDirty(floors);

        // ---- Navegación (F4-02): rumbo en red en la raíz del faro y marcador del destino en la escena ----
        var navigation = faro.GetComponent<LighthouseNavigation>();
        if (navigation == null)
        {
            navigation = faro.AddComponent<LighthouseNavigation>();
            log.AppendLine("LighthouseNavigation añadido a " + FaroName);
        }
        navigation.EditorSetup(navConfig);
        EditorUtility.SetDirty(navigation);
        BuildMarker(scene, navConfig, log);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");
        var networkObject = faro.GetComponent<NetworkObject>();
        var baked = networkObject != null && networkObject.NetworkedBehaviours != null
                    && networkObject.NetworkedBehaviours.Any(b => b is LighthouseFloors);
        log.AppendLine(baked ? "LighthouseFloors horneado en el NetworkObject de " + FaroName
                             : "AVISO: LighthouseFloors no aparece en NetworkObject.NetworkedBehaviours de " + FaroName);
        var bakedNav = networkObject != null && networkObject.NetworkedBehaviours != null
                       && networkObject.NetworkedBehaviours.Any(b => b is LighthouseNavigation);
        log.AppendLine(bakedNav ? "LighthouseNavigation horneado en el NetworkObject de " + FaroName
                                : "AVISO: LighthouseNavigation no aparece en NetworkObject.NetworkedBehaviours de " + FaroName);
    }

    // Obstáculos de la escalera para los ecos de cubierta (solo con el piso 2 construido).
    static void UpdateDeckLayout(System.Text.StringBuilder log)
    {
        var layout = AssetDatabase.LoadAssetAtPath<LighthouseDeckLayout>(DeckLayoutPath);
        if (layout == null)
        {
            log.AppendLine("AVISO: falta " + DeckLayoutPath + " (EnemyBuilder)");
            return;
        }
        layout.obstacles.RemoveAll(o => o.name != null && o.name.StartsWith(ObstaclePrefix));
        for (var bearing = RampStart + 10f; bearing <= RampEnd - 4f; bearing += 20f)
        {
            layout.obstacles.Add(new DeckObstacle
            {
                name = $"{ObstaclePrefix}{bearing:0}",
                bearing = bearing,
                distance = OctRadius(ObstacleApothem, bearing),
                radius = ObstacleRadius,
                minFloor = TallerFloor
            });
        }
        EditorUtility.SetDirty(layout);
        log.AppendLine($"LighthouseDeckLayout: {layout.obstacles.Count(o => o.name.StartsWith(ObstaclePrefix))} obstáculos de escalera (piso 2)");
    }

    // ---------- Piso 3: Timón (F4-02) ----------

    // Punto de construcción: montón de piedras y tablones. inward = el lado de E mira hacia el eje del faro.
    static GameObject BuildSite(string name, Transform parent, float bearing, float radius, float level, bool inward,
        LighthouseFloorsConfig config, int targetFloor, Material stone, Material wood, Material accent)
    {
        var site = new GameObject(name);
        site.transform.SetParent(parent, false);
        var siteDir = Quaternion.Euler(0f, bearing, 0f);
        site.transform.localPosition = siteDir * Vector3.forward * radius + Vector3.up * level;
        site.transform.localRotation = inward ? Quaternion.Euler(0f, bearing + 180f, 0f) : siteDir;
        var visual = new GameObject("Visual").transform;
        visual.SetParent(site.transform, false);
        Box("Bloque_0", visual, new Vector3(-0.2f, 0.15f, 0f), new Vector3(0.45f, 0.3f, 0.4f), stone, false);
        Box("Bloque_1", visual, new Vector3(0.25f, 0.13f, 0.05f), new Vector3(0.4f, 0.26f, 0.36f), stone, false);
        Box("Bloque_2", visual, new Vector3(0f, 0.42f, 0f), new Vector3(0.4f, 0.24f, 0.36f), stone, false);
        var plank0 = Box("Tablon_0", visual, new Vector3(0.05f, 0.58f, -0.05f), new Vector3(1.1f, 0.05f, 0.18f), wood, false);
        plank0.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
        var plank1 = Box("Tablon_1", visual, new Vector3(-0.05f, 0.63f, 0.08f), new Vector3(1.0f, 0.05f, 0.16f), wood, false);
        plank1.transform.localRotation = Quaternion.Euler(0f, -8f, 0f);
        Box("Cuerda", visual, new Vector3(0.05f, 0.6f, 0f), new Vector3(0.05f, 0.14f, 0.42f), accent, false);
        var point = new GameObject("PuntoInteraccion").transform;
        point.SetParent(site.transform, false);
        point.localPosition = new Vector3(0f, SiteInteractHeight, SiteInteractOut);
        site.AddComponent<FloorBuildSite>().EditorSetup(config, targetFloor, point);
        return site;
    }

    static GameObject BuildFloor3(Transform faro, LighthouseNavigationConfig navConfig, Material stone, Material wood,
        Material accent, Func<string, Mesh> M, out Transform anchor, System.Text.StringBuilder log)
    {
        var root = new GameObject(Floor3Name);
        root.transform.SetParent(faro, false);

        Solid("Escalera", root.transform, M("Mesh_Piso3_Escalera"), stone, false);
        Solid("Escalera_Barandilla", root.transform, M("Mesh_Piso3_EscaleraBarandilla"), wood, false);
        Solid("Cubierta_Centro", root.transform, M("Mesh_Piso3_Centro"), wood, false);
        Solid("Cubierta_AnilloInterior", root.transform, M("Mesh_Piso3_AnilloInterior"), wood, false);
        Solid("Cubierta_AnilloExterior", root.transform, M("Mesh_Piso3_AnilloExterior"), wood, false);
        Solid("Cubierta_Barandilla", root.transform, M("Mesh_Piso3_Barandilla"), wood, false);
        var barrier = Solid("Cubierta_Barrera", root.transform, M("Mesh_Piso3_Barrera"), null, false);
        barrier.layer = BarrierLayer;
        // Borde del hueco en la cubierta (lado del anillo interior, rumbo decreciente)
        RadialRailAt("Hueco_Barandilla", root.transform, Hole3Start, Stair3Inner, Stair3Outer, -1f, Floor3Level,
            RailHeight, RailThickness, wood);

        // Puntales bajo la cubierta, fuera de la escalera (solo visual)
        var struts = new GameObject("Puntales").transform;
        struts.SetParent(root.transform, false);
        foreach (var bearing in new[] { 22.5f, 67.5f, 112.5f, 157.5f })
        {
            var a = P(bearing, ColumnApothem, Floor3Level - Deck3Thickness - 1f);
            var b = P(bearing, Deck3Apothem - 0.25f, Floor3Level - Deck3Thickness);
            var strut = Box($"Puntal_{bearing:0}", struts, (a + b) * 0.5f, new Vector3(0.14f, 0.14f, (b - a).magnitude), wood, false);
            strut.transform.localRotation = Quaternion.LookRotation(b - a);
        }

        // Columna con tejado: soporta la linterna del haz
        var tower = new GameObject("Torre_Piso3").transform;
        tower.SetParent(root.transform, false);
        var column = MeshObject("Columna", tower, M("Mesh_Piso3_Columna"), stone, Vector3.up * Floor3Level);
        AddMeshCollider(column, M("Mesh_Piso3_Columna"), true);
        MeshObject("Franja", tower, M("Mesh_Piso3_Franja"), accent, Vector3.up * (Floor3Level + Pillar3Height - TrimHeight));
        var roof = MeshObject("Tejado", tower, M("Mesh_Piso3_Tejado"), stone, Vector3.up * (Floor3Level + Pillar3Height));
        AddMeshCollider(roof, M("Mesh_Piso3_Tejado"), true);
        anchor = new GameObject(AnchorName).transform;
        anchor.SetParent(tower, false);
        anchor.localPosition = Vector3.up * (Floor3Level + Pillar3Height + Roof2Thickness);

        // Timón: pedestal con la rueda mirando al eje; el timonel de pie entre la columna y la rueda, mirando hacia fuera
        var helm = new GameObject(HelmName);
        helm.transform.SetParent(root.transform, false);
        var outward = Quaternion.Euler(0f, HelmBearing, 0f);
        helm.transform.localPosition = outward * Vector3.forward * HelmRadius + Vector3.up * Floor3Level;
        helm.transform.localRotation = Quaternion.Euler(0f, HelmBearing + 180f, 0f); // +Z hacia el eje (hacia el timonel)
        Box("Pedestal", helm.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.28f, 1f, 0.28f), wood, true);
        Box("Pedestal_Base", helm.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.5f, 0.12f, 0.5f), stone, false);
        var wheel = new GameObject("Rueda").transform;
        wheel.SetParent(helm.transform, false);
        wheel.localPosition = new Vector3(0f, WheelHeight, 0.2f);
        Box("Eje", wheel, Vector3.zero, new Vector3(0.12f, 0.12f, 0.2f), accent, false);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * 45f;
            var rad = angle * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
            var rimLength = 2f * WheelRadius * Mathf.Tan(22.5f * Mathf.Deg2Rad) + 0.05f;
            var rimCenter = Quaternion.Euler(0f, 0f, -22.5f) * dir * (WheelRadius * Mathf.Cos(22.5f * Mathf.Deg2Rad));
            var rim = Box($"Aro_{i}", wheel, rimCenter, new Vector3(rimLength, 0.06f, 0.06f), wood, false);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, -(angle + 22.5f));
            if (i % 2 == 0)
            {
                var spoke = Box($"Radio_{i}", wheel, dir * (WheelRadius * 0.5f), new Vector3(0.04f, WheelRadius, 0.04f), wood, false);
                spoke.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            }
            var handle = Box($"Mango_{i}", wheel, dir * (WheelRadius + 0.09f), new Vector3(0.05f, 0.16f, 0.05f), accent, false);
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
        var interactPoint = new GameObject("PuntoInteraccion").transform;
        interactPoint.SetParent(wheel, false);
        var stand = new GameObject("PuntoTimonel").transform;
        stand.SetParent(root.transform, false);
        stand.localPosition = outward * Vector3.forward * HelmStandRadius + Vector3.up * Floor3Level;
        stand.localRotation = outward; // mirando a la rueda (hacia fuera)
        helm.AddComponent<LighthouseHelm>().EditorSetup(navConfig, stand, interactPoint);
        helm.AddComponent<HelmWheelVisual>().EditorSetup(navConfig, wheel);

        root.SetActive(false);
        var hp = helm.transform.localPosition;
        log.AppendLine($"{Floor3Name}: cubierta a {Floor3Level} m, linterna a {anchor.localPosition.y:F1} m, " +
                       $"timón local ({hp.x:F2},{hp.y:F2},{hp.z:F2})");
        return root;
    }

    // Columna de luz del destino (CourseMarker) en la raíz de la escena: las islas no se mueven con el faro.
    static void BuildMarker(UnityEngine.SceneManagement.Scene scene, LighthouseNavigationConfig navConfig,
        System.Text.StringBuilder log)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/" + MarkerMaterialName + ".mat");
        var marker = new GameObject(MarkerName);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(marker, scene);
        var column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        column.name = "Columna";
        Object.DestroyImmediate(column.GetComponent<Collider>());
        column.transform.SetParent(marker.transform, false);
        var renderer = column.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        marker.AddComponent<CourseMarker>().EditorSetup(navConfig, column.transform);
        log.AppendLine(MarkerName + " creado en la raíz de Mar");
    }

    // Barandilla recta a lo largo del rumbo 'bearing' a la altura 'level' (como RadialRail).
    static GameObject RadialRailAt(string name, Transform parent, float bearing, float aIn, float aOut, float side,
        float level, float height, float thickness, Material material)
    {
        var a = P(bearing, aIn, 0f);
        var b = P(bearing, aOut, 0f);
        var rad = bearing * Mathf.Deg2Rad;
        var tangent = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
        var center = (a + b) * 0.5f + tangent * (side * thickness * 0.5f) + Vector3.up * (level + height * 0.5f);
        var go = Box(name, parent, center, new Vector3(thickness, height, (b - a).magnitude), material, true);
        go.transform.localRotation = Quaternion.Euler(0f, bearing, 0f);
        return go;
    }

    // ---------- Utilidades ----------

    // Malla con su MeshCollider (no convexo: el faro es un Rigidbody cinemático). material null = invisible.
    static GameObject Solid(string name, Transform parent, Mesh mesh, Material material, bool convex)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (material != null)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
        AddMeshCollider(go, mesh, convex);
        return go;
    }

    static void AddMeshCollider(GameObject go, Mesh mesh, bool convex)
    {
        var collider = go.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh;
        collider.convex = convex;
    }

    // Barandilla recta a lo largo del rumbo 'bearing' (de la apotema aIn a aOut), sobre la galería, desplazada media
    // anchura hacia el lado 'side' (+1 = rumbo creciente). material null = barrera invisible.
    static GameObject RadialRail(string name, Transform parent, float bearing, float aIn, float aOut, float side,
        float height, float thickness, Material material)
    {
        var a = P(bearing, aIn, 0f);
        var b = P(bearing, aOut, 0f);
        var rad = bearing * Mathf.Deg2Rad;
        var tangent = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
        var center = (a + b) * 0.5f + tangent * (side * thickness * 0.5f) + Vector3.up * (Floor2Level + height * 0.5f);
        var go = Box(name, parent, center, new Vector3(thickness, height, (b - a).magnitude), material, true);
        go.transform.localRotation = Quaternion.Euler(0f, bearing, 0f);
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material,
        bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = size;
        if (material != null)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
        else
        {
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        }
        return go;
    }

    static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
