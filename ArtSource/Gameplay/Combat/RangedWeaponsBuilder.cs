// Faro a la Deriva - F4-10. Constructor de las armas a distancia: bengala (área) y ballesta de cristal.
// Genera o actualiza en su sitio (conserva GUIDs; el tuning de FlareData/CrossbowData solo se escribe al crear el asset):
//   Assets/_Game/Data/Items/Bengala.asset (200, Consumable, pila 10) y BallestaCristal.asset (154, Weapon, pila 1).
//       Se añaden a ItemDatabase.asset si faltan (sin quitar nada).
//   Assets/_Game/Data/Recipes/Receta_Bengala.asset (100): Taller (piso 2), zona 2, 1 Aceite de Luz + 2 Fibra + 1 Madera -> 2 bengalas.
//   Assets/_Game/Data/Recipes/Receta_BallestaCristal.asset (54): Taller (piso 2), zona 3, 5 Cristal + 4 Metal.
//       Se añaden a RecipeDatabase.asset si faltan (sin quitar nada).
//   Assets/_Game/Art/RangedWeapons/: materiales placeholder (Simple Lit / Unlit / partículas).
//   Assets/_Game/Prefabs/Weapons/Bengala_Visual.prefab, BallestaCristal_Visual.prefab (en la mano; origen = empuñadura,
//       +Z = punta, hijo "Tip") y Virote_Visual.prefab (CrossbowBoltVisual + estela). Sin lógica ni colliders.
//   Assets/_Game/Prefabs/Weapons/Bengala_Lanzada.prefab: NetworkObject + ThrownFlare + ThrownFlareVisual, con el modelo
//       "Visual", la llama, la luz puntual y las chispas (sin NetworkTransform: el arco va en [Networked]).
//   Assets/_Game/Data/Weapons/Bengala_Flare.asset (FlareData) y BallestaCristal_Crossbow.asset (CrossbowData).
//   Assets/_Game/Data/Combat/CombatConfig.asset: flares y crossbows.
// No abre escenas ni toca Player.prefab ni otros prefabs. Idempotente.
// Orden: ItemsBuilder -> CraftingBuilder -> FloorsBuilder -> WaveBuilder -> CombatBuilder -> TrapsBuilder -> este.
// Después: Tools > Fusion > Rebuild Prefab Table (fuera de Play; Run lo intenta si no está en Play) y, con MPPM,
// MppmFusionDependencySync.Resend().
// Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Combat/RangedWeaponsBuilder.cs" --entry "RangedWeaponsBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using System.IO;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Items;
using Fusion;
using UnityEditor;
using UnityEngine;

public static class RangedWeaponsBuilder
{
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string ItemDatabasePath = ItemsDir + "/ItemDatabase.asset";
    const string RecipesDir = "Assets/_Game/Data/Recipes";
    const string RecipeDatabasePath = RecipesDir + "/RecipeDatabase.asset";
    const string WeaponsDataDir = "Assets/_Game/Data/Weapons";
    const string CombatConfigPath = "Assets/_Game/Data/Combat/CombatConfig.asset";
    const string ArtDir = "Assets/_Game/Art/RangedWeapons";
    const string PrefabDir = "Assets/_Game/Prefabs/Weapons";

    const ushort FlareItemId = 200;      // consumibles 200–299
    const ushort CrossbowItemId = 154;   // armas 150–199
    const ushort FlareRecipeId = 100;    // recetas de consumibles 100–149
    const ushort CrossbowRecipeId = 54;  // recetas de armas 50–99

    // Colores de style.md
    const string LightHex = "#FFD34D";      // luz de armas (linterna, bengalas, ballesta)
    const string FlareBodyHex = "#C0392B";  // papel rojo de la bengala (se lee de noche con su luz)
    const string CapHex = "#3A2E28";        // tapa y culata oscuras
    const string BandHex = "#E9D3A6";       // banda de papel y cuerda (arena; no es amarillo)
    const string WoodHex = "#8A5A3B";       // madera (style 1.1)
    const string IronHex = "#7A6A5E";       // hierro (zona 2)
    const string CrystalHex = "#A58BFF";    // cristal de la Zona 3 (lavanda, distinto del cian de los ecos)

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (itemDb == null) return "ABORT: falta " + ItemDatabasePath + " (ItemsBuilder)";
        var recipeDb = AssetDatabase.LoadAssetAtPath<RecipeDatabase>(RecipeDatabasePath);
        if (recipeDb == null) return "ABORT: falta " + RecipeDatabasePath + " (CraftingBuilder)";
        var combat = AssetDatabase.LoadAssetAtPath<CombatConfig>(CombatConfigPath);
        if (combat == null) return "ABORT: falta " + CombatConfigPath + " (CombatBuilder)";
        var oil = Item("AceiteDeLuz");
        if (oil == null) return "ABORT: falta el item AceiteDeLuz (ItemsBuilder)";

        EnsureFolder(ArtDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(WeaponsDataDir);

        var mats = BuildMaterials(log);

        // Items
        var flareItem = BuildItem("Bengala", FlareItemId, "Bengala",
            "Bengala de Aceite de Luz. Se lanza con el clic: al caer ilumina la zona unos segundos, quema y aturde a los ecos.",
            ItemCategory.Consumable, 10, FlareBodyHex, log);
        var crossbowItem = BuildItem("BallestaCristal", CrossbowItemId, "Ballesta de cristal",
            "Dispara virotes de luz a distancia. Cada Aceite de Luz carga varios virotes.",
            ItemCategory.Weapon, 1, CrystalHex, log);

        // Recetas
        var recipes = new List<RecipeData>
        {
            BuildRecipe("Receta_Bengala", FlareRecipeId, RecipeCategory.Consumable, flareItem, 2,
                new[] { ("AceiteDeLuz", 1), ("Fibra", 2), ("Madera", 1) }, 2, 2, log),
            BuildRecipe("Receta_BallestaCristal", CrossbowRecipeId, RecipeCategory.Weapon, crossbowItem, 1,
                new[] { ("Cristal", 5), ("Metal", 4) }, 2, 3, log),
        };

        // Modelos y prefab de red
        var flareVisual = BuildFlareVisual(mats, log);
        var crossbowVisual = BuildCrossbowVisual(mats, log);
        var boltVisual = BuildBoltVisual(mats, log);
        var flareData = LoadOrCreateFlare(log);
        var projectile = BuildFlareProjectile(flareData, flareVisual, mats, log);

        flareData.item = flareItem;
        flareData.visualPrefab = flareVisual;
        flareData.projectilePrefab = projectile;
        EditorUtility.SetDirty(flareData);

        var crossbowData = LoadOrCreateCrossbow(log);
        crossbowData.item = crossbowItem;
        crossbowData.visualPrefab = crossbowVisual;
        crossbowData.boltVisualPrefab = boltVisual;
        crossbowData.fuelItem = oil;
        EditorUtility.SetDirty(crossbowData);

        // Catálogos: añade lo que falte, sin quitar nada
        var allItems = new List<ItemData>(itemDb.Items);
        foreach (var item in new[] { flareItem, crossbowItem }) if (!allItems.Contains(item)) allItems.Add(item);
        itemDb.EditorSetItems(allItems);
        EditorUtility.SetDirty(itemDb);
        var allRecipes = new List<RecipeData>(recipeDb.Recipes);
        foreach (var recipe in recipes) if (!allRecipes.Contains(recipe)) allRecipes.Add(recipe);
        recipeDb.EditorSetRecipes(allRecipes);
        EditorUtility.SetDirty(recipeDb);

        combat.flares = new[] { flareData };
        combat.crossbows = new[] { crossbowData };
        EditorUtility.SetDirty(combat);

        AssetDatabase.SaveAssets();

        foreach (var error in itemDb.Validate()) log.AppendLine("ERROR ItemDatabase: " + error);
        foreach (var error in recipeDb.Validate(itemDb)) log.AppendLine("ERROR RecipeDatabase: " + error);
        log.AppendLine($"ItemDatabase: {itemDb.Count} items · RecipeDatabase: {recipeDb.Count} recetas · CombatConfig.flares/crossbows asignados");

        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            var rebuilt = EditorApplication.ExecuteMenuItem("Tools/Fusion/Rebuild Prefab Table");
            log.AppendLine(rebuilt ? "Tabla de prefabs de Fusion reconstruida" : "AVISO: no se pudo ejecutar Tools/Fusion/Rebuild Prefab Table");
        }
        else
        {
            log.AppendLine("AVISO: en Play. Falta Tools > Fusion > Rebuild Prefab Table (fuera de Play).");
        }
        log.AppendLine("Hecho.");
        return log.ToString();
    }

    // ---------- Items y recetas ----------

    static ItemData Item(string asset) => AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{asset}.asset");

    static ItemData BuildItem(string asset, ushort id, string displayName, string description, ItemCategory category,
                              int maxStack, string colorHex, System.Text.StringBuilder log)
    {
        var path = $"{ItemsDir}/{asset}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            ColorUtility.TryParseHtmlString(colorHex, out var color);
            // Antes de CreateAsset: así OnValidate no ve el id 0
            item.EditorSetup(id, displayName, description, category, maxStack, color);
            AssetDatabase.CreateAsset(item, path);
            log.AppendLine($"{asset} creado (id {id})");
        }
        else if (item.Id != id || item.Category != category)
        {
            var so = new SerializedObject(item);
            so.FindProperty("id").intValue = id;
            so.FindProperty("category").intValue = (int)category;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"{asset}: id/categoría corregidos");
        }
        EditorUtility.SetDirty(item);
        return item;
    }

    static RecipeData BuildRecipe(string asset, ushort id, RecipeCategory category, ItemData result, int amount,
                                  (string Asset, int Amount)[] ingredients, int floor, int zone, System.Text.StringBuilder log)
    {
        var path = $"{RecipesDir}/{asset}.asset";
        var recipe = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
        if (recipe == null)
        {
            var list = new List<RecipeIngredient>();
            foreach (var (name, count) in ingredients)
            {
                var data = Item(name);
                if (data == null) { log.AppendLine("ERROR: falta el item " + name); continue; }
                list.Add(new RecipeIngredient(data, count));
            }
            recipe = ScriptableObject.CreateInstance<RecipeData>();
            recipe.EditorSetup(id, category, result, amount, list, CraftingStationType.Workshop, floor, zone, 0f);
            AssetDatabase.CreateAsset(recipe, path);
            log.AppendLine($"{asset} creada (id {id}, zona {zone})");
        }
        else if (recipe.Id != id || recipe.Category != category || recipe.Result != result
                 || recipe.Station != CraftingStationType.Workshop || recipe.UnlockZone != zone)
        {
            recipe.EditorSetup(id, category, result, recipe.ResultAmount, recipe.Ingredients,
                CraftingStationType.Workshop, recipe.RequiredFloor, zone, recipe.CraftSeconds);
            log.AppendLine($"{asset}: id/categoría/resultado/mesa/zona corregidos");
        }
        EditorUtility.SetDirty(recipe);
        return recipe;
    }

    // ---------- Datos (números de F4-10; solo al crear) ----------

    static FlareData LoadOrCreateFlare(System.Text.StringBuilder log)
    {
        var path = $"{WeaponsDataDir}/Bengala_Flare.asset";
        var data = AssetDatabase.LoadAssetAtPath<FlareData>(path);
        if (data != null) return data;
        data = ScriptableObject.CreateInstance<FlareData>();
        data.attackSpeed = 1.4f; // lanzamiento rápido (clip del golpe)
        // Arco: ~12–13 m en llano; 8 s de luz en un cilindro de 4,5 m de radio y ±4 m de alto
        data.throwSpeed = 11f;
        data.throwPitch = 35f;
        data.burnSeconds = 8f;
        data.radius = 4.5f;
        data.halfHeight = 4f;
        // Encendido 12 + 4 cada 0,5 s (8/s): Chispa (30) cae en ~2,5 s, Bebedor (40) en ~3,5 s, Trepador (55) en ~5,5 s
        data.igniteDamage = 12f;
        data.burnDamage = 4f;
        data.burnPulseSeconds = 0.5f;
        data.stunSeconds = 1.5f;
        ColorUtility.TryParseHtmlString(LightHex, out data.lightColor);
        data.lightIntensity = 3.25f;
        data.lightRange = 7f;
        AssetDatabase.CreateAsset(data, path);
        log.AppendLine("Bengala_Flare creado");
        return data;
    }

    static CrossbowData LoadOrCreateCrossbow(System.Text.StringBuilder log)
    {
        var path = $"{WeaponsDataDir}/BallestaCristal_Crossbow.asset";
        var data = AssetDatabase.LoadAssetAtPath<CrossbowData>(path);
        if (data != null) return data;
        data = ScriptableObject.CreateInstance<CrossbowData>();
        data.attackSpeed = 1.6f;
        // 40 por virote (×2 en la luz): Chispa y Bebedor caen de uno; Trepador de dos; Ahogado de cuatro
        data.damage = 40f;
        data.beamDamageMultiplier = 2f;
        data.knockbackSpeed = 2f;
        data.range = 28f;
        data.aimConeDegrees = 16f;
        data.maxElevationDegrees = 65f;
        data.cooldown = 1.1f;
        data.shotsPerFuel = 3;
        data.boltVisualSpeed = 70f;
        AssetDatabase.CreateAsset(data, path);
        log.AppendLine("BallestaCristal_Crossbow creado");
        return data;
    }

    // ---------- Materiales ----------

    class Mats
    {
        public Material FlareBody, Cap, Band, Flame, Wood, Iron, Crystal, Rope, Bolt, Trail, Sparks, Impact, Area;
    }

    static Mats BuildMaterials(System.Text.StringBuilder log)
    {
        var simple = Shader.Find("Universal Render Pipeline/Simple Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        var particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var mats = new Mats
        {
            // Algo de emisión en el papel y el cristal: se leen de noche sin luz cerca
            FlareBody = LitMaterial("M_Bengala_Cuerpo", simple, FlareBodyHex, 0.25f),
            Cap = LitMaterial("M_Bengala_Tapa", simple, CapHex, 0f),
            Band = LitMaterial("M_Bengala_Banda", simple, BandHex, 0.1f),
            Wood = LitMaterial("M_Ballesta_Madera", simple, WoodHex, 0f),
            Iron = LitMaterial("M_Ballesta_Hierro", simple, IronHex, 0f),
            Crystal = LitMaterial("M_Ballesta_Cristal", simple, CrystalHex, 1.15f),
            Rope = LitMaterial("M_Ballesta_Cuerda", simple, BandHex, 0.1f),
            Flame = UnlitMaterial("M_Bengala_Llama", unlit, LightHex, 2.2f),
            Bolt = UnlitMaterial("M_Virote", unlit, LightHex, 1.8f),
            Trail = AdditiveMaterial("M_Virote_Estela", particles, LightHex, 0.9f),
            Sparks = AdditiveMaterial("M_Bengala_Chispas", particles, LightHex, 1f),
            Impact = AdditiveMaterial("M_Virote_Impacto", particles, LightHex, 0.8f),
            Area = AdditiveMaterial("M_Bengala_Area", particles, LightHex, 0.35f),
        };
        log.AppendLine("Materiales de las armas a distancia listos");
        return mats;
    }

    static Material LoadOrCreate(string name, Shader shader)
    {
        var path = $"{ArtDir}/{name}.mat";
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
        return mat;
    }

    static Material LitMaterial(string name, Shader shader, string hex, float emission)
    {
        var mat = LoadOrCreate(name, shader);
        ColorUtility.TryParseHtmlString(hex, out var color);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.2f);
        if (emission > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            mat.SetColor("_EmissionColor", color * emission);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material UnlitMaterial(string name, Shader shader, string hex, float hdr)
    {
        var mat = LoadOrCreate(name, shader);
        ColorUtility.TryParseHtmlString(hex, out var color);
        var c = color * hdr;
        c.a = 1f;
        mat.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Partículas aditivas (URP Particles/Unlit) con la textura redonda de Unity.
    static Material AdditiveMaterial(string name, Shader shader, string hex, float alpha)
    {
        var mat = LoadOrCreate(name, shader);
        ColorUtility.TryParseHtmlString(hex, out var color);
        color.a = alpha;
        mat.SetColor("_BaseColor", color);
        var dot = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        if (dot != null) mat.SetTexture("_BaseMap", dot);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f); // aditivo
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetOverrideTag("RenderType", "Transparent");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- Modelos (sin lógica ni colliders) ----------

    // Bengala en la mano: tubo rojo de 0,26 m con banda clara y tapa oscura; "Tip" en la punta (llama).
    static GameObject BuildFlareVisual(Mats mats, System.Text.StringBuilder log)
    {
        var path = $"{PrefabDir}/Bengala_Visual.prefab";
        var root = new GameObject("Bengala_Visual");
        try
        {
            Cylinder("Cuerpo", root.transform, new Vector3(0f, 0f, 0.08f), 0.045f, 0.26f, mats.FlareBody);
            Cylinder("Banda", root.transform, new Vector3(0f, 0f, 0.13f), 0.05f, 0.035f, mats.Band);
            Cylinder("Tapa", root.transform, new Vector3(0f, 0f, 0.22f), 0.04f, 0.02f, mats.Cap);
            Cylinder("Mango", root.transform, new Vector3(0f, 0f, -0.06f), 0.04f, 0.03f, mats.Cap);
            Empty("Tip", root.transform, new Vector3(0f, 0f, 0.235f));
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("Bengala_Visual.prefab guardado");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Ballesta: culata de madera, riel de hierro, arco de cristal lavanda, cuerda clara y cristal de foco; "Tip" en la boca.
    static GameObject BuildCrossbowVisual(Mats mats, System.Text.StringBuilder log)
    {
        var path = $"{PrefabDir}/BallestaCristal_Visual.prefab";
        var root = new GameObject("BallestaCristal_Visual");
        try
        {
            Box("Culata", root.transform, new Vector3(0f, -0.01f, 0.1f), new Vector3(0.06f, 0.08f, 0.52f), mats.Wood);
            Box("Riel", root.transform, new Vector3(0f, 0.04f, 0.2f), new Vector3(0.03f, 0.02f, 0.42f), mats.Iron);
            var left = Box("Pala_I", root.transform, new Vector3(-0.17f, 0.04f, 0.37f), new Vector3(0.34f, 0.03f, 0.045f), mats.Crystal);
            left.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
            var right = Box("Pala_D", root.transform, new Vector3(0.17f, 0.04f, 0.37f), new Vector3(0.34f, 0.03f, 0.045f), mats.Crystal);
            right.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
            Box("Cuerda", root.transform, new Vector3(0f, 0.04f, 0.3f), new Vector3(0.6f, 0.008f, 0.008f), mats.Rope);
            var gem = Box("Cristal", root.transform, new Vector3(0f, 0.075f, 0.36f), new Vector3(0.05f, 0.05f, 0.05f), mats.Crystal);
            gem.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            Box("Gatillo", root.transform, new Vector3(0f, -0.07f, 0.02f), new Vector3(0.015f, 0.05f, 0.02f), mats.Iron);
            Empty("Tip", root.transform, new Vector3(0f, 0.05f, 0.42f));
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("BallestaCristal_Visual.prefab guardado");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Virote de luz: varilla amarilla con estela y destello de impacto (inactivo hasta llegar).
    static GameObject BuildBoltVisual(Mats mats, System.Text.StringBuilder log)
    {
        var path = $"{PrefabDir}/Virote_Visual.prefab";
        var root = new GameObject("Virote_Visual");
        try
        {
            Box("Varilla", root.transform, new Vector3(0f, 0f, -0.2f), new Vector3(0.025f, 0.025f, 0.45f), mats.Bolt);
            var gem = Box("Punta", root.transform, new Vector3(0f, 0f, 0.03f), new Vector3(0.05f, 0.05f, 0.05f), mats.Bolt);
            gem.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.startWidth = 0.06f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.1f;
            trail.sharedMaterial = mats.Trail;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            var impact = new GameObject("Impacto");
            impact.transform.SetParent(root.transform, false);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Destello";
            quad.transform.SetParent(impact.transform, false);
            quad.transform.localScale = Vector3.one * 0.6f;
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var qr = quad.GetComponent<MeshRenderer>();
            qr.sharedMaterial = mats.Impact;
            qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            impact.SetActive(false);
            var bolt = root.AddComponent<CrossbowBoltVisual>();
            bolt.EditorSetup(impact, 0.25f);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("Virote_Visual.prefab guardado");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------- Prefab de red ----------

    static NetworkObject BuildFlareProjectile(FlareData data, GameObject visual, Mats mats, System.Text.StringBuilder log)
    {
        var path = $"{PrefabDir}/Bengala_Lanzada.prefab";
        var root = new GameObject("Bengala_Lanzada");
        try
        {
            root.AddComponent<NetworkObject>();
            var flare = root.AddComponent<ThrownFlare>();
            var flareVisual = root.AddComponent<ThrownFlareVisual>();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            instance.name = "Visual";
            instance.transform.SetParent(root.transform, false);
            // La llama solo en la bengala lanzada (en la mano está apagada)
            var tip = instance.transform.Find("Tip");
            var flame = Sphere("Llama", tip != null ? tip : instance.transform, Vector3.zero, 0.13f, mats.Flame);

            // Disco del área en el suelo/agua (lo coloca ThrownFlareVisual; plano, sin girar con la bengala)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.name = "Area";
            glow.transform.SetParent(root.transform, false);
            glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var glowRenderer = glow.GetComponent<MeshRenderer>();
            glowRenderer.sharedMaterial = mats.Area;
            glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glowRenderer.receiveShadows = false;
            glow.SetActive(false);

            var lightGo = new GameObject("Luz");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.15f, 0.24f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = data.lightColor;
            light.range = data.lightRange;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.enabled = false;

            var sparks = BuildSparks(root.transform, mats.Sparks, data.lightColor);

            flare.EditorSetup(data);
            flareVisual.EditorSetup(instance.transform, light, sparks,
                new Renderer[] { flame.GetComponent<Renderer>() }, glow.transform);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("Bengala_Lanzada.prefab guardado");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Chispas mínimas: unas 35/s, suben un poco y se apagan en 0,6 s (espacio del mundo: dejan rastro al volar).
    static ParticleSystem BuildSparks(Transform parent, Material material, Color color)
    {
        var go = new GameObject("Chispas");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, 0.24f);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, new Color(1f, 0.55f, 0.25f, 1f));
        main.gravityModifier = 0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        var emission = ps.emission;
        emission.rateOverTime = 35f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.03f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = gradient;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    // ---------- Utilidades ----------

    static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = size;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // Cilindro a lo largo de +Z (diámetro, largo).
    static GameObject Cylinder(string name, Transform parent, Vector3 localPosition, float diameter, float length, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(diameter, length * 0.5f, diameter);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static GameObject Sphere(string name, Transform parent, Vector3 localPosition, float diameter, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = Vector3.one * diameter;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static void Empty(string name, Transform parent, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
