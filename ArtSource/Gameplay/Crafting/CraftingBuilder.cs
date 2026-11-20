// Faro a la Deriva - F2-08. Constructor del crafteo: recetas iniciales y mesa de trabajo del piso 1.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Recipes/Receta_<Item>.asset  (RecipeData: hacha, pico, red, remo-garrote, arpón y linterna)
//   Assets/_Game/Data/Recipes/RecipeDatabase.asset (catálogo id -> RecipeData)
//   Assets/_Game/Data/Crafting/CraftingConfig.asset (se conserva si existe)
//   Assets/_Game/Data/Network/NetworkSessionSettings.asset: recipeDatabase = RecipeDatabase (acceso global)
//   Assets/_Game/Art/Lighthouse/Placeholder/M_Mesa_*.mat (madera clara y hierro; el resto reutiliza M_Faro_*)
//   Assets/_Game/Prefabs/Lighthouse/MesaDeTrabajo.prefab: banco low-poly con herramientas encima, un BoxCollider
//     sólido en la raíz, CraftingStation (Workbench, piso 1) y PuntoInteraccion delante (+Z = frente).
//   Assets/_Game/Scenes/Mar.unity: instancia la mesa como hija de Faro_Placeholder/Piso1_Base (se balancea con el
//     faro) en la cara diagonal 225° (entre P1 y P2, lejos de la rampa de 135°), pegada al borde y mirando a la torre.
//     Si ya hay una mesa (CraftingStation) bajo el faro, se borra y se vuelve a poner.
// F3-12: las recetas del Taller (piso 2) las crea FloorsBuilder; este las conserva en RecipeDatabase y no borra
// la mesa del Taller. Si una receta ya existe solo se fuerzan id, categoría, resultado y mesa; ingredientes, piso, zona y tiempo se
// conservan (tuning en el Inspector). Ids fijos: 1–49 herramientas, 50–99 armas, 100–149 consumibles,
// 150–199 trampas, 200–249 piezas del faro. Tabla en docs/design/Crafteo.md.
// Necesita los items (ItemsBuilder) y Faro_Placeholder (LighthouseBuilder). El jugador (PlayerInteractor,
// PlayerCrafting y sus vistas) lo monta PlayerBuilder.
// Orden: ItemsBuilder -> ToolsVisualBuilder -> CombatBuilder -> ToolsBuilder -> este -> PlayerBuilder.
// LighthouseBuilder borra y rehace Faro_Placeholder (con la mesa dentro): después de él, volver a ejecutar este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Crafting/CraftingBuilder.cs" --entry "CraftingBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CraftingBuilder
{
    const string RecipesDir = "Assets/_Game/Data/Recipes";
    const string DatabasePath = RecipesDir + "/RecipeDatabase.asset";
    const string CraftingDir = "Assets/_Game/Data/Crafting";
    const string ConfigPath = CraftingDir + "/CraftingConfig.asset";
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string ItemDatabasePath = ItemsDir + "/ItemDatabase.asset";
    const string SessionSettingsPath = "Assets/_Game/Data/Network/NetworkSessionSettings.asset";
    const string ArtDir = "Assets/_Game/Art/Lighthouse/Placeholder";
    const string PrefabDir = "Assets/_Game/Prefabs/Lighthouse";
    const string PrefabPath = PrefabDir + "/MesaDeTrabajo.prefab";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string ShaderSourceMaterial = "Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P1_Rojo.mat";

    const string FaroName = "Faro_Placeholder";
    const string FloorName = "Piso1_Base";
    const string StationName = "MesaDeTrabajo";
    const string StationDisplayName = "Mesa de trabajo";

    // Colores de style.md 1.1 (sRGB). Sin amarillo (reservado a la luz).
    const string LightWoodHex = "#9C6244"; // tablero (madera clara rojiza: bajo la luz cálida no tira a amarillo)
    const string IronHex = "#6E7C88";      // cabezas de herramienta (hierro, como el arpón)

    // Banco (m): largo en X, fondo en Z, alto en Y. Origen en el suelo, centro del banco; +Z = frente (jugador).
    const float BenchLength = 1.8f, BenchDepth = 0.8f, BenchHeight = 0.9f, TopThickness = 0.08f;
    const float LegSize = 0.1f, ShelfHeight = 0.25f, ShelfThickness = 0.05f;
    // Punto de interacción: borde frontal, a la altura del pecho
    const float InteractHeight = 1f, InteractForward = 0.05f;

    // Colocación sobre la cubierta del faro (ver LighthouseBuilder): cara diagonal a 225° (entre P1 a 180° y P2 a
    // 270°; la rampa está a 135°). Centro a 5,4 m del eje: el fondo queda a 0,3 m de la barrera invisible (6,1 m) y
    // el frente a 2,4 m de la torre (2,6 m); los puntos de aparición quedan a ~2,9 m de la esquina más cercana.
    const float PlaceAngle = 225f, PlaceRadius = 5.4f, DeckTop = 1.2f;

    struct RecipeDef
    {
        public ushort Id;
        public string Asset, Result;
        public RecipeCategory Category;
        public (string item, int amount)[] Ingredients;
    }

    // Recetas de la mesa de trabajo del piso 1 (docs/design/Crafteo.md).
    // El pico no lleva Piedra: sin pico no sale piedra (F2-07) y, sin herramientas iniciales, sería imposible.
    static readonly RecipeDef[] Defs =
    {
        new RecipeDef { Id = 1, Asset = "Receta_HachaMadera", Result = "HachaMadera", Category = RecipeCategory.Tool,
            Ingredients = new[] { ("Madera", 4), ("Piedra", 2) } },
        new RecipeDef { Id = 2, Asset = "Receta_PicoMadera", Result = "PicoMadera", Category = RecipeCategory.Tool,
            Ingredients = new[] { ("Madera", 5) } },
        new RecipeDef { Id = 3, Asset = "Receta_RedMadera", Result = "RedMadera", Category = RecipeCategory.Tool,
            Ingredients = new[] { ("Madera", 5) } },
        new RecipeDef { Id = 50, Asset = "Receta_RemoGarrote", Result = "RemoGarrote", Category = RecipeCategory.Weapon,
            Ingredients = new[] { ("Madera", 6) } },
        new RecipeDef { Id = 51, Asset = "Receta_Arpon", Result = "Arpon", Category = RecipeCategory.Weapon,
            Ingredients = new[] { ("Madera", 5), ("Piedra", 4) } },
        // F3-08: linterna (arma de luz). F3-12 (decisión "Metal solo en la Zona 2"): sin Metal, con recursos de la
        // Zona 1 (Madera, Fibra y Aceite de Luz). FloorsBuilder corrige el asset si aún lleva Metal.
        new RecipeDef { Id = 52, Asset = "Receta_Linterna", Result = "Linterna", Category = RecipeCategory.Weapon,
            Ingredients = new[] { ("Madera", 4), ("Fibra", 3), ("AceiteDeLuz", 2) } },
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(RecipesDir);
        EnsureFolder(CraftingDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(ArtDir);

        var config = BuildConfig(log);
        var database = BuildRecipes(log);
        if (database == null) return log.ToString();

        var source = AssetDatabase.LoadAssetAtPath<Material>(ShaderSourceMaterial);
        var shader = source != null ? source.shader : Shader.Find("Universal Render Pipeline/Lit");
        LoadOrCreateMaterial("M_Mesa_MaderaClara", shader, LightWoodHex);
        LoadOrCreateMaterial("M_Mesa_Hierro", shader, IronHex);
        AssetDatabase.SaveAssets();

        BuildPrefab(config, log);
        AssetDatabase.SaveAssets();
        PlaceInMar(log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static CraftingConfig BuildConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<CraftingConfig>(ConfigPath);
        if (config != null) return config; // conserva el tuning
        config = ScriptableObject.CreateInstance<CraftingConfig>();
        AssetDatabase.CreateAsset(config, ConfigPath);
        log.AppendLine("CraftingConfig creado");
        return config;
    }

    static RecipeDatabase BuildRecipes(System.Text.StringBuilder log)
    {
        var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (items == null)
        {
            log.AppendLine("ERROR: falta " + ItemDatabasePath + " (ejecutar ItemsBuilder)");
            return null;
        }
        var recipes = new List<RecipeData>();
        foreach (var def in Defs)
        {
            var result = LoadItem(def.Result, log);
            if (result == null) continue;
            var ingredients = new List<RecipeIngredient>();
            foreach (var (item, amount) in def.Ingredients)
            {
                var data = LoadItem(item, log);
                if (data != null) ingredients.Add(new RecipeIngredient(data, amount));
            }

            var path = $"{RecipesDir}/{def.Asset}.asset";
            var recipe = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<RecipeData>();
                // Antes de CreateAsset: así OnValidate no ve el id 0
                recipe.EditorSetup(def.Id, def.Category, result, 1, ingredients, CraftingStationType.Workbench, 1, 1, 0f);
                AssetDatabase.CreateAsset(recipe, path);
                log.AppendLine($"{def.Asset} creada (id {def.Id})");
            }
            else if (recipe.Id != def.Id || recipe.Category != def.Category || recipe.Result != result
                     || recipe.Station != CraftingStationType.Workbench)
            {
                recipe.EditorSetup(def.Id, def.Category, result, recipe.ResultAmount, recipe.Ingredients,
                    CraftingStationType.Workbench, recipe.RequiredFloor, recipe.UnlockZone, recipe.CraftSeconds);
                log.AppendLine($"{def.Asset}: id/categoría/resultado/mesa corregidos");
            }
            EditorUtility.SetDirty(recipe);
            recipes.Add(recipe);
        }

        var database = AssetDatabase.LoadAssetAtPath<RecipeDatabase>(DatabasePath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<RecipeDatabase>();
            database.EditorSetRecipes(recipes);
            AssetDatabase.CreateAsset(database, DatabasePath);
            log.AppendLine("RecipeDatabase creada");
        }
        else
        {
            // F3-12: conserva las recetas que no son de este builder (Taller del piso 2, FloorsBuilder)
            foreach (var other in database.Recipes)
            {
                if (other != null && !recipes.Contains(other) && !recipes.Any(r => r.Id == other.Id)) recipes.Add(other);
            }
            database.EditorSetRecipes(recipes);
        }
        EditorUtility.SetDirty(database);
        var errors = database.Validate(items);
        foreach (var error in errors) log.AppendLine("ERROR: " + error);

        var settings = AssetDatabase.LoadAssetAtPath<NetworkSessionSettings>(SessionSettingsPath);
        if (settings == null)
        {
            log.AppendLine("AVISO: falta " + SessionSettingsPath + "; recipeDatabase sin asignar");
        }
        else
        {
            settings.recipeDatabase = database;
            EditorUtility.SetDirty(settings);
        }
        AssetDatabase.SaveAssets();
        log.AppendLine($"RecipeDatabase: {database.Count} recetas, {errors.Count} errores");
        return database;
    }

    static ItemData LoadItem(string asset, System.Text.StringBuilder log)
    {
        var item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{asset}.asset");
        if (item == null) log.AppendLine($"ERROR: falta el item {asset} (ejecutar ItemsBuilder)");
        return item;
    }

    // ---------- Prefab de la mesa ----------

    static void BuildPrefab(CraftingConfig config, System.Text.StringBuilder log)
    {
        var wood = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Madera.mat");
        var lightWood = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Mesa_MaderaClara.mat");
        var iron = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Mesa_Hierro.mat");
        var accent = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Acento.mat");
        if (wood == null || accent == null)
            log.AppendLine("AVISO: faltan M_Faro_Madera/M_Faro_Acento (ejecutar LighthouseBuilder)");

        var root = new GameObject(StationName);
        try
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Tablero y patas
            var topY = BenchHeight - TopThickness * 0.5f;
            Box("Tablero", visual, new Vector3(0f, topY, 0f), new Vector3(BenchLength, TopThickness, BenchDepth), lightWood);
            var legX = BenchLength * 0.5f - LegSize * 0.5f - 0.05f;
            var legZ = BenchDepth * 0.5f - LegSize * 0.5f - 0.05f;
            var legH = BenchHeight - TopThickness;
            var i = 0;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Box($"Pata_{i++}", visual, new Vector3(sx * legX, legH * 0.5f, sz * legZ), new Vector3(LegSize, legH, LegSize), wood);
            // Balda de abajo y travesaño trasero
            Box("Balda", visual, new Vector3(0f, ShelfHeight, 0f),
                new Vector3(BenchLength - 0.1f, ShelfThickness, BenchDepth - 0.1f), wood);
            Box("Travesano", visual, new Vector3(0f, 0.6f, -legZ), new Vector3(BenchLength - 0.2f, 0.08f, 0.04f), wood);

            // Herramientas encima (solo forma; sin colliders)
            var onTop = BenchHeight;
            var tools = new GameObject("Herramientas").transform;
            tools.SetParent(visual, false);
            // Martillo: mango y cabeza
            var hammer = new GameObject("Martillo").transform;
            hammer.SetParent(tools, false);
            hammer.localPosition = new Vector3(-0.35f, onTop, 0.12f);
            hammer.localRotation = Quaternion.Euler(0f, 25f, 0f);
            Box("Mango", hammer, new Vector3(0f, 0.02f, 0f), new Vector3(0.32f, 0.035f, 0.035f), wood);
            Box("Cabeza", hammer, new Vector3(0.16f, 0.035f, 0f), new Vector3(0.06f, 0.06f, 0.14f), iron);
            // Serrucho: hoja plana y mango
            var saw = new GameObject("Serrucho").transform;
            saw.SetParent(tools, false);
            saw.localPosition = new Vector3(0.2f, onTop, 0.15f);
            saw.localRotation = Quaternion.Euler(0f, -10f, 0f);
            Box("Hoja", saw, new Vector3(0f, 0.006f, 0f), new Vector3(0.45f, 0.012f, 0.12f), iron);
            Box("Mango", saw, new Vector3(-0.27f, 0.025f, 0f), new Vector3(0.1f, 0.05f, 0.06f), wood);
            // Tablones apilados al fondo
            var planks = new GameObject("Tablones").transform;
            planks.SetParent(tools, false);
            planks.localPosition = new Vector3(0.15f, onTop, -0.22f);
            Box("Tablon_0", planks, new Vector3(0f, 0.02f, 0f), new Vector3(0.9f, 0.04f, 0.18f), wood);
            var upper = Box("Tablon_1", planks, new Vector3(0.05f, 0.06f, 0.01f), new Vector3(0.8f, 0.04f, 0.16f), lightWood);
            upper.transform.localRotation = Quaternion.Euler(0f, 6f, 0f);
            // Tornillo de banco en el canto izquierdo (acento naranja)
            Box("TornilloDeBanco", visual, new Vector3(-BenchLength * 0.5f + 0.12f, onTop + 0.06f, BenchDepth * 0.5f - 0.08f),
                new Vector3(0.16f, 0.12f, 0.14f), accent);

            // Un solo collider sólido para todo el banco
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, BenchHeight * 0.5f, 0f);
            box.size = new Vector3(BenchLength, BenchHeight, BenchDepth);

            var point = new GameObject("PuntoInteraccion").transform;
            point.SetParent(root.transform, false);
            point.localPosition = new Vector3(0f, InteractHeight, BenchDepth * 0.5f + InteractForward);

            var station = root.AddComponent<CraftingStation>();
            station.EditorSetup(config, CraftingStationType.Workbench, 1, StationDisplayName, point);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine($"{PrefabPath} guardado ({BenchLength}x{BenchDepth}x{BenchHeight} m)");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    // ---------- Escena ----------

    static void PlaceInMar(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + " en Mar (ejecutar LighthouseBuilder y después este)");
            return;
        }
        foreach (var old in faro.GetComponentsInChildren<CraftingStation>(true))
        {
            // F3-12: la mesa del Taller (piso 2) es de FloorsBuilder
            if (old.StationType != CraftingStationType.Workbench) continue;
            log.AppendLine("Mesa anterior borrada: " + old.name);
            Object.DestroyImmediate(old.gameObject);
        }
        var floor = faro.transform.Find(FloorName);
        if (floor == null)
        {
            log.AppendLine("AVISO: falta " + FloorName + "; la mesa va directamente bajo " + FaroName);
            floor = faro.transform;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = StationName;
        instance.transform.SetParent(floor, false);
        var outward = Quaternion.Euler(0f, PlaceAngle, 0f);
        instance.transform.localPosition = outward * Vector3.forward * PlaceRadius + Vector3.up * DeckTop;
        // +Z de la mesa (frente) hacia la torre
        instance.transform.localRotation = Quaternion.Euler(0f, PlaceAngle + 180f, 0f);
        var p = instance.transform.localPosition;
        log.AppendLine($"{StationName} en {FaroName}/{floor.name} local ({p.x:F2},{p.y:F2},{p.z:F2}), yaw {PlaceAngle + 180f - 360f:F0}°");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");
    }

    // ---------- Utilidades ----------

    static Material LoadOrCreateMaterial(string name, Shader shader, string hex)
    {
        var path = ArtDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        ColorUtility.TryParseHtmlString(hex, out var color);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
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
