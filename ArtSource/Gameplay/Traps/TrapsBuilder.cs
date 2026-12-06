// Faro a la Deriva - F4-09. Constructor de las trampas de la cubierta del faro (púas y red).
// Genera o actualiza en su sitio (conserva GUIDs; el tuning solo se escribe al crear cada asset):
//   Assets/_Game/Data/Items/TrampaPuas.asset (300) y TrampaRed.asset (301): ItemData, categoría Trap, pila 5.
//       Se añaden a ItemDatabase.asset si faltan (sin quitar nada).
//   Assets/_Game/Data/Recipes/Receta_TrampaPuas.asset (150) y Receta_TrampaRed.asset (151): mesa del Taller (Workshop),
//       piso 2, zona 1, categoría Trap. Se añaden a RecipeDatabase.asset si faltan (sin quitar nada).
//   Assets/_Game/Art/Traps/: materiales (metal, madera, cuerda, piedra, anillos emisivos, previsualización translúcida)
//       y la malla de una púa (Mesh_Pua.asset).
//   Assets/_Game/Prefabs/Traps/TrampaPuas_Visual.prefab y TrampaRed_Visual.prefab: modelos placeholder sin lógica ni
//       colliders (@personajes hará el visual final, estilo Rubber Hose).
//   Assets/_Game/Prefabs/Traps/TrampaPuas.prefab y TrampaRed.prefab: NetworkObject + DeckTrap + DeckTrapVisual, con el
//       visual anidado como "Visual" (sin NetworkTransform: la casilla va en [Networked]).
//   Assets/_Game/Data/Traps/Trampa_Puas.asset, Trampa_Red.asset (TrapData) y TrapConfig.asset.
//   Assets/_Game/Data/Combat/CombatConfig.asset: traps = TrapConfig.
// No abre ninguna escena ni toca Player.prefab ni otros prefabs. Idempotente.
// Orden: ItemsBuilder -> CraftingBuilder -> FloorsBuilder -> WaveBuilder (LighthouseDeckLayout) -> CombatBuilder -> este.
// Después: Tools > Fusion > Rebuild Prefab Table (fuera de Play; Run lo intenta si no está en Play) y, con MPPM,
// MppmFusionDependencySync.Resend().
// Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Traps/TrapsBuilder.cs" --entry "TrapsBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using System.IO;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Items;
using FaroALaDeriva.Traps;
using Fusion;
using UnityEditor;
using UnityEngine;

public static class TrapsBuilder
{
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string ItemDatabasePath = ItemsDir + "/ItemDatabase.asset";
    const string RecipesDir = "Assets/_Game/Data/Recipes";
    const string RecipeDatabasePath = RecipesDir + "/RecipeDatabase.asset";
    const string TrapsDataDir = "Assets/_Game/Data/Traps";
    const string ConfigPath = TrapsDataDir + "/TrapConfig.asset";
    const string CombatConfigPath = "Assets/_Game/Data/Combat/CombatConfig.asset";
    const string DeckPath = "Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset";
    const string ArtDir = "Assets/_Game/Art/Traps";
    const string PrefabDir = "Assets/_Game/Prefabs/Traps";

    // Colores de style.md (sRGB). Sin amarillo (reservado a la luz) ni cian (núcleos de eco).
    const string MetalHex = "#B9C3CB";     // púas: acero claro, se lee de noche
    const string WoodHex = "#5A3E2B";      // tablón de las púas
    const string RopeHex = "#C9A877";      // cuerda de la red
    const string StoneHex = "#6F6A62";     // lastres de piedra de la red
    const string SpikeRingHex = "#D0583A"; // anillo de las púas: rojo óxido (peligro)
    const string NetRingHex = "#D9B78A";   // anillo de la red: cuerda clara
    const string WornHex = "#5C4030";      // óxido / cuerda vieja (desgaste)

    struct TrapDef
    {
        public ushort ItemId;
        public string ItemAsset;
        public string ItemName;
        public string ItemDescription;
        public string ItemColorHex;
        public ushort RecipeId;
        public string RecipeAsset;
        public (string Asset, int Amount)[] Ingredients;
        public string DataAsset;
        public string PrefabName;
        public TrapKind Kind;
    }

    static readonly TrapDef[] Defs =
    {
        new TrapDef
        {
            ItemId = 300, ItemAsset = "TrampaPuas", ItemName = "Trampa de púas",
            ItemDescription = "Tablón con púas de metal. Se coloca en la cubierta del faro: pincha a los ecos que la pisan.",
            ItemColorHex = "#9AA3AB",
            RecipeId = 150, RecipeAsset = "Receta_TrampaPuas",
            // Piedra (GDD: trampas) de base, metal de las púas, madera del tablón
            Ingredients = new[] { ("Piedra", 4), ("Metal", 3), ("Madera", 2) },
            DataAsset = "Trampa_Puas", PrefabName = "TrampaPuas", Kind = TrapKind.Spikes
        },
        new TrapDef
        {
            ItemId = 301, ItemAsset = "TrampaRed", ItemName = "Trampa de red",
            ItemDescription = "Red de cuerda con lastres de piedra. Se coloca en la cubierta del faro: atrapa unos segundos a los ecos que la pisan.",
            ItemColorHex = "#B89A6A",
            RecipeId = 151, RecipeAsset = "Receta_TrampaRed",
            // Fibra (GDD: cuerdas) para la malla, madera del marco, piedra de los lastres
            Ingredients = new[] { ("Fibra", 6), ("Madera", 2), ("Piedra", 2) },
            DataAsset = "Trampa_Red", PrefabName = "TrampaRed", Kind = TrapKind.Net
        },
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var deck = AssetDatabase.LoadAssetAtPath<LighthouseDeckLayout>(DeckPath);
        if (deck == null) return "ABORT: falta " + DeckPath + " (WaveBuilder)";
        var itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (itemDb == null) return "ABORT: falta " + ItemDatabasePath + " (ItemsBuilder)";
        var recipeDb = AssetDatabase.LoadAssetAtPath<RecipeDatabase>(RecipeDatabasePath);
        if (recipeDb == null) return "ABORT: falta " + RecipeDatabasePath + " (CraftingBuilder)";
        var combat = AssetDatabase.LoadAssetAtPath<CombatConfig>(CombatConfigPath);
        if (combat == null) return "ABORT: falta " + CombatConfigPath + " (CombatBuilder)";

        EnsureFolder(TrapsDataDir);
        EnsureFolder(ArtDir);
        EnsureFolder(PrefabDir);

        var mats = BuildMaterials(log);
        var spikeMesh = BuildSpikeMesh(log);
        var config = LoadOrCreateConfig(deck, mats, log);

        var items = new List<ItemData>();
        var recipes = new List<RecipeData>();
        var traps = new List<TrapData>();
        foreach (var def in Defs)
        {
            var item = BuildItem(def, log);
            items.Add(item);
            recipes.Add(BuildRecipe(def, item, log));
            var data = LoadOrCreateTrapData(def, item, log);
            var visual = def.Kind == TrapKind.Spikes ? BuildSpikesVisual(mats, spikeMesh, log) : BuildNetVisual(mats, log);
            var prefab = BuildNetworkPrefab(def, data, config, visual, mats, log);
            data.item = item;
            data.prefab = prefab;
            data.visualPrefab = visual;
            EditorUtility.SetDirty(data);
            traps.Add(data);
        }

        // Catálogos: añade lo que falte, sin quitar nada
        var allItems = new List<ItemData>(itemDb.Items);
        foreach (var item in items) if (!allItems.Contains(item)) allItems.Add(item);
        itemDb.EditorSetItems(allItems);
        EditorUtility.SetDirty(itemDb);
        var allRecipes = new List<RecipeData>(recipeDb.Recipes);
        foreach (var recipe in recipes) if (!allRecipes.Contains(recipe)) allRecipes.Add(recipe);
        recipeDb.EditorSetRecipes(allRecipes);
        EditorUtility.SetDirty(recipeDb);

        // Cabrestante del amarre del bote (Amarre_Bote_Cubierta, local (4,5; -1,8), ~1,2 × 1,4 m): no está en el layout
        if (!config.extraObstacles.Exists(o => o.name == "Cabrestante"))
        {
            config.extraObstacles.Add(new DeckObstacle { name = "Cabrestante", bearing = 111.8f, distance = 4.85f, radius = 0.75f });
            log.AppendLine("TrapConfig: obstáculo Cabrestante añadido");
        }
        config.traps = traps.ToArray();
        config.deck = deck;
        config.previewValid = mats.PreviewOk;
        config.previewInvalid = mats.PreviewBad;
        EditorUtility.SetDirty(config);

        combat.traps = config;
        EditorUtility.SetDirty(combat);

        AssetDatabase.SaveAssets();

        foreach (var error in itemDb.Validate()) log.AppendLine("ERROR ItemDatabase: " + error);
        foreach (var error in recipeDb.Validate(itemDb)) log.AppendLine("ERROR RecipeDatabase: " + error);
        log.AppendLine($"ItemDatabase: {itemDb.Count} items · RecipeDatabase: {recipeDb.Count} recetas · CombatConfig.traps asignado");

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

    static ItemData BuildItem(TrapDef def, System.Text.StringBuilder log)
    {
        var path = $"{ItemsDir}/{def.ItemAsset}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            ColorUtility.TryParseHtmlString(def.ItemColorHex, out var color);
            // Antes de CreateAsset: así OnValidate no ve el id 0
            item.EditorSetup(def.ItemId, def.ItemName, def.ItemDescription, ItemCategory.Trap, 5, color);
            AssetDatabase.CreateAsset(item, path);
            log.AppendLine($"{def.ItemAsset} creado (id {def.ItemId})");
        }
        else if (item.Id != def.ItemId || item.Category != ItemCategory.Trap)
        {
            var so = new SerializedObject(item);
            so.FindProperty("id").intValue = def.ItemId;
            so.FindProperty("category").intValue = (int)ItemCategory.Trap;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"{def.ItemAsset}: id/categoría corregidos");
        }
        EditorUtility.SetDirty(item);
        return item;
    }

    static RecipeData BuildRecipe(TrapDef def, ItemData result, System.Text.StringBuilder log)
    {
        var path = $"{RecipesDir}/{def.RecipeAsset}.asset";
        var recipe = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
        if (recipe == null)
        {
            var ingredients = new List<RecipeIngredient>();
            foreach (var (asset, amount) in def.Ingredients)
            {
                var data = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{asset}.asset");
                if (data == null) { log.AppendLine("ERROR: falta el item " + asset); continue; }
                ingredients.Add(new RecipeIngredient(data, amount));
            }
            recipe = ScriptableObject.CreateInstance<RecipeData>();
            // Taller (piso 2), zona 1: las trampas se pueden hacer ya en la Zona 1 con el Taller construido
            recipe.EditorSetup(def.RecipeId, RecipeCategory.Trap, result, 1, ingredients, CraftingStationType.Workshop, 2, 1, 0f);
            AssetDatabase.CreateAsset(recipe, path);
            log.AppendLine($"{def.RecipeAsset} creada (id {def.RecipeId})");
        }
        else if (recipe.Id != def.RecipeId || recipe.Category != RecipeCategory.Trap || recipe.Result != result
                 || recipe.Station != CraftingStationType.Workshop)
        {
            recipe.EditorSetup(def.RecipeId, RecipeCategory.Trap, result, recipe.ResultAmount, recipe.Ingredients,
                CraftingStationType.Workshop, recipe.RequiredFloor, recipe.UnlockZone, recipe.CraftSeconds);
            log.AppendLine($"{def.RecipeAsset}: id/categoría/resultado/mesa corregidos");
        }
        EditorUtility.SetDirty(recipe);
        return recipe;
    }

    // ---------- Datos ----------

    static TrapConfig LoadOrCreateConfig(LighthouseDeckLayout deck, Mats mats, System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<TrapConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<TrapConfig>();
            config.deck = deck;
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("TrapConfig creado");
        }
        return config;
    }

    // Números de F4-09 (docs/design/Trampas.md). Solo se escriben al crear el asset.
    static TrapData LoadOrCreateTrapData(TrapDef def, ItemData item, System.Text.StringBuilder log)
    {
        var path = $"{TrapsDataDir}/{def.DataAsset}.asset";
        var data = AssetDatabase.LoadAssetAtPath<TrapData>(path);
        if (data != null)
        {
            data.kind = def.Kind;
            return data;
        }
        data = ScriptableObject.CreateInstance<TrapData>();
        data.item = item;
        data.kind = def.Kind;
        if (def.Kind == TrapKind.Spikes)
        {
            // 30 pinchazos de 10 (una Chispa de 30 cae en 3; dentro del haz, ×2)
            data.uses = 30;
            data.triggerRadius = 0.5f;
            data.damage = 10f;
            data.pulseSeconds = 0.75f;
            data.beamDamageMultiplier = 2f;
            data.hitsClimbers = true;
            ColorUtility.TryParseHtmlString(SpikeRingHex, out data.ringColor);
        }
        else
        {
            // 5 capturas de 3,5 s (Ahogado: 1,75 s); vuelve a atrapar a los 5 s
            data.uses = 5;
            data.triggerRadius = 0.55f;
            data.stunSeconds = 3.5f;
            data.rearmSeconds = 5f;
            data.hitsClimbers = false;
            ColorUtility.TryParseHtmlString(NetRingHex, out data.ringColor);
        }
        data.breakSeconds = 0.6f;
        AssetDatabase.CreateAsset(data, path);
        log.AppendLine($"{def.DataAsset} creado");
        return data;
    }

    // ---------- Materiales y mallas ----------

    class Mats
    {
        public Material Metal, Wood, Rope, Stone, SpikeRing, NetRing, PreviewOk, PreviewBad;
    }

    static Mats BuildMaterials(System.Text.StringBuilder log)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        var mats = new Mats
        {
            // Algo de emisión en metal y cuerda: se leen de noche sin luz cerca
            Metal = LitMaterial("M_Trampa_Metal", lit, MetalHex, 0.55f, 0.6f, 0.12f),
            Wood = LitMaterial("M_Trampa_Madera", lit, WoodHex, 0f, 0.15f, 0f),
            Rope = LitMaterial("M_Trampa_Cuerda", lit, RopeHex, 0f, 0.1f, 0.1f),
            Stone = LitMaterial("M_Trampa_Piedra", lit, StoneHex, 0f, 0.15f, 0f),
            SpikeRing = LitMaterial("M_Trampa_AnilloPuas", lit, SpikeRingHex, 0f, 0.2f, 1.2f),
            NetRing = LitMaterial("M_Trampa_AnilloRed", lit, NetRingHex, 0f, 0.2f, 1.0f),
            PreviewOk = TransparentMaterial("M_Trampa_PreviewValida", unlit, new Color(0.36f, 0.82f, 0.42f, 0.45f)),
            PreviewBad = TransparentMaterial("M_Trampa_PreviewInvalida", unlit, new Color(0.88f, 0.28f, 0.24f, 0.45f)),
        };
        log.AppendLine("Materiales de las trampas listos");
        return mats;
    }

    static Material LitMaterial(string name, Shader shader, string hex, float metallic, float smoothness, float emission)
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
        ColorUtility.TryParseHtmlString(hex, out var color);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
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

    static Material TransparentMaterial(string name, Shader shader, Color color)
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
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetOverrideTag("RenderType", "Transparent");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Púa: pirámide de base cuadrada (0,1 m) y 0,32 m de alto, caras planas. Origen en el centro de la base.
    static Mesh BuildSpikeMesh(System.Text.StringBuilder log)
    {
        var path = $"{ArtDir}/Mesh_Pua.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var created = mesh == null;
        if (created) mesh = new Mesh { name = "Mesh_Pua" };
        const float h = 0.05f, height = 0.32f;
        var apex = new Vector3(0f, height, 0f);
        var corners = new[] { new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h), new Vector3(h, 0f, h), new Vector3(-h, 0f, h) };
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            var a = corners[i];
            var b = corners[(i + 1) % 4];
            var start = vertices.Count;
            vertices.Add(a);
            vertices.Add(apex);
            vertices.Add(b);
            triangles.AddRange(new[] { start, start + 1, start + 2 });
        }
        var baseStart = vertices.Count;
        vertices.AddRange(corners);
        triangles.AddRange(new[] { baseStart, baseStart + 2, baseStart + 1, baseStart, baseStart + 3, baseStart + 2 });
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (created)
        {
            AssetDatabase.CreateAsset(mesh, path);
            log.AppendLine("Mesh_Pua creada");
        }
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // ---------- Modelos (sin lógica ni colliders) ----------

    // Púas: tablón de 0,9 m, marco emisivo rojo óxido y 9 púas (3×3) en el grupo "Puas" (se animan y se pierden).
    static GameObject BuildSpikesVisual(Mats mats, Mesh spikeMesh, System.Text.StringBuilder log)
    {
        var path = $"{PrefabDir}/TrampaPuas_Visual.prefab";
        var root = new GameObject("TrampaPuas_Visual");
        try
        {
            Box("Tablon", root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.86f, 0.06f, 0.86f), mats.Wood);
            BuildFrame(root.transform, mats.SpikeRing, 0.94f, 0.07f);
            var group = new GameObject("Puas").transform;
            group.SetParent(root.transform, false);
            group.localPosition = new Vector3(0f, 0.06f, 0f);
            // Orden fijo de rotura: de fuera hacia dentro, en espiral (la del centro aguanta la última)
            var order = new[] { (-1, -1), (1, 1), (1, -1), (-1, 1), (0, -1), (0, 1), (-1, 0), (1, 0), (0, 0) };
            var index = 0;
            foreach (var (x, z) in order)
            {
                var go = new GameObject($"Pua_{index}");
                go.transform.SetParent(group, false);
                go.transform.localPosition = new Vector3(x * 0.27f, 0f, z * 0.27f);
                // Pequeña inclinación fija para que no parezca un peine
                go.transform.localRotation = Quaternion.Euler((index % 3 - 1) * 6f, index * 37f, ((index + 1) % 3 - 1) * 6f);
                go.transform.localScale = Vector3.one * (x == 0 && z == 0 ? 1.15f : 1f);
                go.AddComponent<MeshFilter>().sharedMesh = spikeMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mats.Metal;
                index++;
            }
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("TrampaPuas_Visual.prefab guardado");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Red: 4 lastres de piedra en las esquinas, marco emisivo de cuerda clara y una malla de 5 + 5 cuerdas en el grupo
    // "Malla" (se anima y se pierde cuerda a cuerda).
    static GameObject BuildNetVisual(Mats mats, System.Text.StringBuilder log)
    {
        var path = $"{PrefabDir}/TrampaRed_Visual.prefab";
        var root = new GameObject("TrampaRed_Visual");
        try
        {
            BuildFrame(root.transform, mats.NetRing, 0.96f, 0.06f);
            var weights = new GameObject("Lastres").transform;
            weights.SetParent(root.transform, false);
            var k = 0;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    var stone = Box($"Lastre_{k}", weights, new Vector3(sx * 0.4f, 0.06f, sz * 0.4f), new Vector3(0.14f, 0.12f, 0.14f), mats.Stone);
                    stone.transform.localRotation = Quaternion.Euler(0f, 20f + k * 33f, 0f);
                    k++;
                }
            var group = new GameObject("Malla").transform;
            group.SetParent(root.transform, false);
            group.localPosition = new Vector3(0f, 0.05f, 0f);
            // Orden fijo de rotura: alterna direcciones y bordes antes que el centro
            var order = new[] { (0, 2), (1, -2), (0, -2), (1, 2), (0, 1), (1, -1), (0, -1), (1, 1), (0, 0), (1, 0) };
            var index = 0;
            foreach (var (axis, i) in order)
            {
                var offset = i * 0.18f;
                var position = axis == 0 ? new Vector3(0f, 0.012f, offset) : new Vector3(offset, 0.024f, 0f);
                var size = axis == 0 ? new Vector3(0.86f, 0.025f, 0.035f) : new Vector3(0.035f, 0.025f, 0.86f);
                Box($"Cuerda_{index}", group, position, size, mats.Rope);
                index++;
            }
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("TrampaRed_Visual.prefab guardado");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Marco cuadrado plano (4 listones) emisivo: se ve de noche y marca la casilla.
    static void BuildFrame(Transform parent, Material material, float size, float width)
    {
        var frame = new GameObject("Anillo").transform;
        frame.SetParent(parent, false);
        var half = size * 0.5f - width * 0.5f;
        Box("Lado_N", frame, new Vector3(0f, 0.012f, half), new Vector3(size, 0.024f, width), material);
        Box("Lado_S", frame, new Vector3(0f, 0.012f, -half), new Vector3(size, 0.024f, width), material);
        Box("Lado_E", frame, new Vector3(half, 0.012f, 0f), new Vector3(width, 0.024f, size - width * 2f), material);
        Box("Lado_O", frame, new Vector3(-half, 0.012f, 0f), new Vector3(width, 0.024f, size - width * 2f), material);
    }

    // ---------- Prefab de red ----------

    static NetworkObject BuildNetworkPrefab(TrapDef def, TrapData data, TrapConfig config, GameObject visual, Mats mats,
                                            System.Text.StringBuilder log)
    {
        var path = $"{PrefabDir}/{def.PrefabName}.prefab";
        var root = new GameObject(def.PrefabName);
        try
        {
            root.AddComponent<NetworkObject>();
            var trap = root.AddComponent<DeckTrap>();
            var trapVisual = root.AddComponent<DeckTrapVisual>();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            instance.name = "Visual";
            instance.transform.SetParent(root.transform, false);

            var groupName = def.Kind == TrapKind.Spikes ? "Puas" : "Malla";
            var group = instance.transform.Find(groupName);
            var pieces = new List<Transform>();
            if (group != null) foreach (Transform child in group) pieces.Add(child);
            var tinted = new List<Renderer>();
            if (group != null) tinted.AddRange(group.GetComponentsInChildren<Renderer>(true));
            var frame = instance.transform.Find("Anillo");
            var rings = frame != null ? frame.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (group == null || rings.Length == 0) log.AppendLine($"AVISO: {def.PrefabName}: falta {groupName} o Anillo en el visual");

            ColorUtility.TryParseHtmlString(WornHex, out var worn);
            trapVisual.EditorSetup(pieces.ToArray(), tinted.ToArray(), rings, group, def.Kind == TrapKind.Spikes,
                data.ringColor, worn);
            trap.EditorSetup(data, config, instance.transform);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine($"{def.PrefabName}.prefab guardado ({pieces.Count} piezas de desgaste)");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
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
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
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
