// Faro a la Deriva - F1-03. Constructor del jugador en red y de su montaje en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Player/PlayerConfig.asset        (tuning y variantes visuales P1–P4)
//   Assets/_Game/Prefabs/Player/Player.prefab            (NetworkObject + NetworkCharacterController + scripts de Player/)
//   Guardafaro.controller: umbrales del blend tree a las velocidades reales (caminar/correr) y timeScale
//                          para que los pies no patinen (los clips se hicieron para 2 y 5 m/s).
//   Assets/_Game/Scenes/Mar.unity: PlayerSpawner (objeto de red de escena).
//   F1-06: la plataforma provisional ya no se crea (si queda una de antes, se borra); el suelo es Faro_Placeholder
//          (ArtSource/Gameplay/Lighthouse/LighthouseBuilder.cs). El prefab lleva PlayerPlatformRider.
//   F1-04: Assets/_Game/Data/Camera/CameraConfig.asset; en Mar, Camara_Previsualizacion pasa a Camara_Jugador
//          (ThirdPersonCamera, conserva la vista previa hasta el spawn) y Mar_Agua sigue a la cámara (WaterFollowCamera).
//   F1-07: Assets/_Game/Data/Player/NameLabelConfig.asset; el prefab lleva PlayerIdentity (hueco y nombre en red) y
//          PlayerNameLabel con la etiqueta "NameLabel" (Canvas World Space + Text + Outline) dentro de Visual
//          (ZTest Always por material de instancia en PlayerNameLabel: UI/Default no deja guardarlo en un .mat).
//          El PlayerSpawner usa los LighthouseSpawnPoints de Faro_Placeholder (los crea LighthouseBuilder).
//   F1-08: el prefab lleva PlayerStamina (estamina en red; PlayerMovement nada y la gasta).
//   F2-01: el prefab lleva PlayerHealth (vida en red, IDamageable) y PlayerStats (fachada de vida + estamina).
//   F2-02: el prefab lleva PlayerLife (muerte -> Alma -> reaparición), PlayerSoulVisual (cuerpo translúcido) y
//          PlayerRespawnCountdown (texto provisional). Crea Guardafaro_Alma.mat (Simple Lit transparente, plantilla
//          que se instancia en runtime) y la asigna a PlayerConfig.soulMaterialTemplate.
//   F2-04: Assets/_Game/Data/Inventory/InventoryConfig.asset (se conserva si existe); el prefab lleva PlayerInventory
//          (22 ranuras en red, con ItemDatabase e InventoryConfig) y PlayerInventoryDebugView (vista OnGUI provisional).
//   F2-06: Assets/_Game/Data/Gathering/GatheringConfig.asset (se conserva si existe); el prefab lleva PlayerGatherer
//          (golpe de recolección en red) y PlayerGatherDebugView (aviso OnGUI provisional). El estado de los nodos
//          (ResourceNodeNetState en IslandField) lo monta ArtSource/Gameplay/Gathering/GatheringBuilder.cs.
//   F3-07: Assets/_Game/Data/Combat/CombatConfig.asset (se conserva si existe; las armas las pone
//          ArtSource/Gameplay/Combat/CombatBuilder.cs, que hay que ejecutar antes). El prefab lleva PlayerCombat
//          (decide el clic: ataque o recolección), PlayerWeaponVisual (arma en Hand_R_Socket) y PlayerCombatDebugView.
//   F2-07: el prefab lleva PlayerTools (herramienta de la ranura seleccionada; herramientas iniciales) y
//          PlayerWeaponVisual recibe también GatheringConfig para ver las herramientas en la mano. Las herramientas
//          las pone ArtSource/Gameplay/Gathering/ToolsBuilder.cs (ejecutar antes).
//          Orden: ItemsBuilder -> ToolsVisualBuilder -> CombatBuilder -> ToolsBuilder -> este.
//   F2-08: Assets/_Game/Data/Interaction/InteractionConfig.asset (se conserva si existe). El prefab lleva PlayerInteractor
//          (acción Interactuar en red, IInteractable más cercano), PlayerInteractPromptDebugView (aviso "[E] ..."),
//          PlayerCrafting (crafteo validado por el host, con RecipeDatabase y CraftingConfig) y PlayerCraftingDebugView
//          (panel OnGUI provisional). Recetas, CraftingConfig y la mesa del faro los crea
//          ArtSource/Gameplay/Crafting/CraftingBuilder.cs (ejecutarlo antes; si falta, CraftingConfig se crea vacío).
//          Orden: ItemsBuilder -> ToolsVisualBuilder -> CombatBuilder -> ToolsBuilder -> CraftingBuilder -> este.
//   F2-09: el prefab lleva PlayerStorage (depositar y sacar del cofre compartido, validado por el host) y
//          PlayerStorageDebugView (panel OnGUI provisional), con StorageConfig. StorageConfig y el cofre del faro los
//          crea ArtSource/Gameplay/Storage/StorageBuilder.cs (ejecutarlo antes; si falta, StorageConfig se crea vacío).
//          Orden: ... -> CraftingBuilder -> StorageBuilder -> este.
//   F3-08: el prefab lleva PlayerLightWeapon (linterna en red: encendido, aceite y aturdido, decidido por el host) y
//          PlayerLightWeaponVisual (cono y foco locales). La linterna la pone CombatBuilder en CombatConfig.lightWeapons.
// Idempotente: se puede volver a ejecutar tras MarBuilder (que reconstruye Mar.unity entera).
// Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Player/PlayerBuilder.cs" --entry "PlayerBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Cameras;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using FaroALaDeriva.World;
using FaroALaDeriva.Player;
using FaroALaDeriva.Storage;
using Fusion;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static class PlayerBuilder
{
    const string DataDir = "Assets/_Game/Data/Player";
    const string SettingsPath = DataDir + "/PlayerConfig.asset";
    const string NameLabelConfigPath = DataDir + "/NameLabelConfig.asset";
    const string InventoryDataDir = "Assets/_Game/Data/Inventory";
    const string InventoryConfigPath = InventoryDataDir + "/InventoryConfig.asset";
    const string GatheringDataDir = "Assets/_Game/Data/Gathering";
    const string GatheringConfigPath = GatheringDataDir + "/GatheringConfig.asset";
    const string CombatDataDir = "Assets/_Game/Data/Combat";
    const string CombatConfigPath = CombatDataDir + "/CombatConfig.asset";
    const string ItemDatabasePath = "Assets/_Game/Data/Items/ItemDatabase.asset"; // la crea ItemsBuilder (F2-03)
    const string InteractionDataDir = "Assets/_Game/Data/Interaction";
    const string InteractionConfigPath = InteractionDataDir + "/InteractionConfig.asset";
    const string CraftingDataDir = "Assets/_Game/Data/Crafting";
    const string CraftingConfigPath = CraftingDataDir + "/CraftingConfig.asset"; // la crea CraftingBuilder (F2-08)
    const string StorageDataDir = "Assets/_Game/Data/Storage";
    const string StorageConfigPath = StorageDataDir + "/StorageConfig.asset"; // la crea StorageBuilder (F2-09)
    const string RecipeDatabasePath = "Assets/_Game/Data/Recipes/RecipeDatabase.asset"; // la crea CraftingBuilder
    const string PrefabDir = "Assets/_Game/Prefabs/Player";
    const string PrefabPath = PrefabDir + "/Player.prefab";
    const string CharactersDir = "Assets/_Game/Prefabs/Characters";
    const string ControllerPath = "Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro.controller";
    const string GuardafaroMaterialPath = "Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P1_Rojo.mat";
    const string SoulMaterialPath = "Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_Alma.mat";
    const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string CameraDataDir = "Assets/_Game/Data/Camera";
    const string CameraConfigPath = CameraDataDir + "/CameraConfig.asset";
    const string PreviewCameraName = "Camara_Previsualizacion"; // la crea MarBuilder
    const string PlayerCameraName = "Camara_Jugador";
    const string WaterName = "Mar_Agua";
    // 2 quads centrales de Mesh_WaterGrid (2,5 m): conserva la paridad del damero de diagonales
    const float WaterSnapStep = 5f;

    static readonly string[] Variants = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };

    // Cápsula del guardafaros (modelo ~1,85 m con sombrero)
    const float CapsuleHeight = 1.8f, CapsuleRadius = 0.35f, StepOffset = 0.3f, SkinWidth = 0.05f;

    // Etiqueta de nombre: rectángulo del Canvas en píxeles de la fuente (la escala la pone PlayerNameLabel)
    const float LabelWidth = 600f, LabelHeight = 80f;

    // Velocidad para la que se animaron los clips (GuardafaroBuilder: Walk 0,9 s, Run 0,55 s)
    const float WalkClipSpeed = 2f, RunClipSpeed = 5f;

    // Plataforma provisional de F1-03, sustituida por el faro en F1-06: se borra si sigue en la escena
    const string LegacyPlatformName = "Plataforma_Provisional_F1-06";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(CameraDataDir);
        EnsureFolder(InventoryDataDir);
        EnsureFolder(GatheringDataDir);
        EnsureFolder(CombatDataDir);
        EnsureFolder(InteractionDataDir);
        EnsureFolder(CraftingDataDir);
        EnsureFolder(StorageDataDir);

        var settings = BuildSettings(log);
        var labelConfig = BuildNameLabelConfig(log);
        var inventoryConfig = BuildInventoryConfig(log);
        var gatheringConfig = BuildGatheringConfig(log);
        var combatConfig = BuildCombatConfig(log);
        var interactionConfig = BuildInteractionConfig(log);
        var craftingConfig = BuildCraftingConfig(log);
        var storageConfig = BuildStorageConfig(log);
        BuildCameraConfig(log);
        TuneController(settings, log);
        var prefab = BuildPrefab(settings, labelConfig, inventoryConfig, gatheringConfig, combatConfig,
            interactionConfig, craftingConfig, storageConfig, log);
        AssetDatabase.SaveAssets();
        SetupMar(prefab, settings, log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static PlayerConfig BuildSettings(System.Text.StringBuilder log)
    {
        var settings = AssetDatabase.LoadAssetAtPath<PlayerConfig>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<PlayerConfig>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            log.AppendLine("PlayerConfig creado");
        }
        settings.visualVariants = Variants
            .Select(v => AssetDatabase.LoadAssetAtPath<GameObject>($"{CharactersDir}/Guardafaro_Visual_{v}.prefab"))
            .ToArray();
        if (settings.visualVariants.Any(v => v == null))
            log.AppendLine("AVISO: falta alguna variante visual en " + CharactersDir);
        settings.soulMaterialTemplate = BuildSoulMaterial(settings, log);
        EditorUtility.SetDirty(settings);
        return settings;
    }

    // F2-02: plantilla del Alma, mismo shader que el guardafaros (Simple Lit) pero transparente y con emisión.
    // Al ser un asset, la variante transparente del shader entra en la build.
    static Material BuildSoulMaterial(PlayerConfig settings, System.Text.StringBuilder log)
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>(GuardafaroMaterialPath);
        if (source == null)
        {
            log.AppendLine("AVISO: falta " + GuardafaroMaterialPath + "; el Alma se hará transparente en runtime");
            return null;
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>(SoulMaterialPath);
        if (material == null)
        {
            material = new Material(source.shader);
            AssetDatabase.CreateAsset(material, SoulMaterialPath);
            log.AppendLine("Guardafaro_Alma.mat creado");
        }
        else if (SoulMaterialUpToDate(material, source, settings))
        {
            // Idempotente: si ya está bien no se toca ni se marca sucio (antes se reescribía en cada ejecución).
            return material;
        }
        else
        {
            log.AppendLine("Guardafaro_Alma.mat actualizado (textura, tinte o emisión distintos de PlayerConfig)");
        }
        material.shader = source.shader;
        material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
        PlayerSoulVisual.ConfigureTransparent(material);
        material.SetColor("_BaseColor", settings.soulTint);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        material.SetColor("_EmissionColor", settings.soulEmission);
        EditorUtility.SetDirty(material);
        return material;
    }

    // La plantilla del Alma ya tiene lo que este builder le pondría (shader, textura, transparente, tinte y emisión).
    // Se lee con SerializedObject y no con Material.GetTexture/GetFloat: en el editor esos getters hacen que URP
    // valide el material en memoria (_ALPHAPREMULTIPLY_ON, _MainTex, _Color), lo marcan sucio y SaveAssets lo reescribe.
    static bool SoulMaterialUpToDate(Material material, Material source, PlayerConfig settings)
    {
        var so = new SerializedObject(material);
        var from = new SerializedObject(source);
        if (so.FindProperty("m_Shader").objectReferenceValue != from.FindProperty("m_Shader").objectReferenceValue)
            return false;
        var baseMap = SavedProperty(so, "m_TexEnvs", "_BaseMap");
        var sourceMap = SavedProperty(from, "m_TexEnvs", "_BaseMap");
        var surface = SavedProperty(so, "m_Floats", "_Surface");
        var zWrite = SavedProperty(so, "m_Floats", "_ZWrite");
        var tint = SavedProperty(so, "m_Colors", "_BaseColor");
        var emission = SavedProperty(so, "m_Colors", "_EmissionColor");
        if (baseMap == null || sourceMap == null || surface == null || zWrite == null || tint == null || emission == null)
            return false;
        return baseMap.FindPropertyRelative("m_Texture").objectReferenceValue
               == sourceMap.FindPropertyRelative("m_Texture").objectReferenceValue
               && Mathf.Approximately(surface.floatValue, 1f)
               && Mathf.Approximately(zWrite.floatValue, 0f)
               && so.FindProperty("m_CustomRenderQueue").intValue == (int)UnityEngine.Rendering.RenderQueue.Transparent
               && SameColor(tint.colorValue, settings.soulTint)
               && SameColor(emission.colorValue, settings.soulEmission);
    }

    // Valor guardado de una propiedad del material (m_SavedProperties.<list>: pares nombre/valor). null si no está.
    static SerializedProperty SavedProperty(SerializedObject material, string list, string name)
    {
        var entries = material.FindProperty("m_SavedProperties." + list);
        for (var i = 0; entries != null && i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("first").stringValue == name)
                return entry.FindPropertyRelative("second");
        }
        return null;
    }

    static bool SameColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f
               && Mathf.Abs(a.b - b.b) < 0.002f && Mathf.Abs(a.a - b.a) < 0.002f;
    }

    // Blend tree de Locomotion: umbrales = velocidades reales y timeScale = real / clip.
    static void TuneController(PlayerConfig settings, System.Text.StringBuilder log)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var tree = AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>().FirstOrDefault(t => t.name == "Locomotion");
        if (ac == null || tree == null || tree.children.Length != 2)
        {
            log.AppendLine("AVISO: no se encontró el blend tree Locomotion; Speed sin ajustar");
            return;
        }
        var children = tree.children;
        children[0].threshold = settings.walkSpeed;
        children[0].timeScale = settings.walkSpeed / WalkClipSpeed;
        children[1].threshold = settings.runSpeed;
        children[1].timeScale = settings.runSpeed / RunClipSpeed;
        tree.useAutomaticThresholds = false;
        tree.children = children;
        EditorUtility.SetDirty(tree);
        EditorUtility.SetDirty(ac);
        log.AppendLine($"Locomotion: Walk {children[0].threshold} m/s x{children[0].timeScale:F2}, Run {children[1].threshold} m/s x{children[1].timeScale:F2}");
    }

    // F2-04: tuning del inventario y de su vista de depuración (se conserva si ya existe)
    static InventoryConfig BuildInventoryConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<InventoryConfig>(InventoryConfigPath);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<InventoryConfig>();
        AssetDatabase.CreateAsset(config, InventoryConfigPath);
        log.AppendLine("InventoryConfig creado");
        return config;
    }

    // F2-06: tuning de la recolección y de su aviso de depuración (se conserva si ya existe)
    static GatheringConfig BuildGatheringConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<GatheringConfig>(GatheringConfigPath);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<GatheringConfig>();
        AssetDatabase.CreateAsset(config, GatheringConfigPath);
        log.AppendLine("GatheringConfig creado");
        return config;
    }

    // F2-08: tuning de la interacción genérica (E) y de su aviso de depuración (se conserva si ya existe)
    static InteractionConfig BuildInteractionConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<InteractionConfig>(InteractionConfigPath);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<InteractionConfig>();
        AssetDatabase.CreateAsset(config, InteractionConfigPath);
        log.AppendLine("InteractionConfig creado");
        return config;
    }

    // F2-08: tuning del crafteo (lo crea CraftingBuilder; si falta, uno por defecto)
    static CraftingConfig BuildCraftingConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<CraftingConfig>(CraftingConfigPath);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<CraftingConfig>();
        AssetDatabase.CreateAsset(config, CraftingConfigPath);
        log.AppendLine("CraftingConfig creado (ejecutar CraftingBuilder para las recetas y la mesa)");
        return config;
    }

    // F2-09: tuning del cofre (lo crea StorageBuilder; si falta, uno por defecto)
    static StorageConfig BuildStorageConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<StorageConfig>(StorageConfigPath);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<StorageConfig>();
        AssetDatabase.CreateAsset(config, StorageConfigPath);
        log.AppendLine("StorageConfig creado (ejecutar StorageBuilder para el cofre)");
        return config;
    }

    static NameLabelConfig BuildNameLabelConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<NameLabelConfig>(NameLabelConfigPath);
        if (config != null) return config; // conserva el tuning
        config = ScriptableObject.CreateInstance<NameLabelConfig>();
        AssetDatabase.CreateAsset(config, NameLabelConfigPath);
        log.AppendLine("NameLabelConfig creado");
        return config;
    }

    // Canvas en World Space con el nombre (hijo de Visual: sigue la corrección de plataforma del modelo)
    static (Transform root, Text text, Outline outline) BuildNameLabel(Transform visualRoot, NameLabelConfig config)
    {
        var labelGo = new GameObject("NameLabel", typeof(RectTransform), typeof(Canvas));
        labelGo.layer = LayerMask.NameToLayer("UI");
        var rect = (RectTransform)labelGo.transform;
        rect.SetParent(visualRoot, false);
        rect.sizeDelta = new Vector2(LabelWidth, LabelHeight);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.localPosition = Vector3.up * config.heightAboveFeet;
        rect.localScale = Vector3.one * 0.01f;
        labelGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
        textGo.layer = labelGo.layer;
        var textRect = (RectTransform)textGo.transform;
        textRect.SetParent(rect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var text = textGo.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = config.fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.LowerCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = false;
        text.raycastTarget = false;
        text.text = string.Empty;
        var outline = textGo.GetComponent<Outline>();
        outline.effectColor = config.outlineColor;
        outline.effectDistance = new Vector2(config.outlineDistance, -config.outlineDistance);
        return (rect, text, outline);
    }

    // F3-07: config del combate (se conserva si existe; las armas las asigna CombatBuilder)
    static CombatConfig BuildCombatConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<CombatConfig>(CombatConfigPath);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<CombatConfig>();
        AssetDatabase.CreateAsset(config, CombatConfigPath);
        log.AppendLine("CombatConfig creado (sin armas: ejecutar CombatBuilder)");
        return config;
    }

    static NetworkObject BuildPrefab(PlayerConfig settings, NameLabelConfig labelConfig, InventoryConfig inventoryConfig,
                                     GatheringConfig gatheringConfig, CombatConfig combatConfig,
                                     InteractionConfig interactionConfig, CraftingConfig craftingConfig,
                                     StorageConfig storageConfig,
                                     System.Text.StringBuilder log)
    {
        var root = new GameObject("Player");
        try
        {
            root.AddComponent<NetworkObject>();

            var cc = root.AddComponent<CharacterController>();
            cc.height = CapsuleHeight;
            cc.radius = CapsuleRadius;
            cc.center = new Vector3(0f, CapsuleHeight * 0.5f, 0f);
            cc.stepOffset = StepOffset;
            cc.skinWidth = SkinWidth;

            var ncc = root.AddComponent<NetworkCharacterController>();
            ncc.maxSpeed = settings.walkSpeed;
            ncc.acceleration = settings.acceleration;
            ncc.braking = settings.braking;
            ncc.rotationSpeed = settings.rotationSpeed;
            ncc.gravity = settings.gravity;

            var visualRoot = new GameObject("Visual").transform;
            visualRoot.SetParent(root.transform, false);

            // F1-07: hueco y nombre en red (antes del resto: PlayerVisual y PlayerNameLabel lo requieren)
            var identity = root.AddComponent<PlayerIdentity>();
            SetRef(identity, "settings", settings);

            // F1-08: estamina en red (antes de PlayerMovement, que la requiere y la simula en su tick)
            var stamina = root.AddComponent<PlayerStamina>();
            SetRef(stamina, "settings", settings);

            var movement = root.AddComponent<PlayerMovement>();
            SetRef(movement, "settings", settings);

            // F2-01: vida en red (requiere PlayerMovement para volver al faro a 0) y fachada de estadísticas
            var health = root.AddComponent<PlayerHealth>();
            SetRef(health, "settings", settings);
            root.AddComponent<PlayerStats>();

            // F2-02: muerte -> Alma -> reaparición en el faro (requiere vida, estamina y movimiento)
            var life = root.AddComponent<PlayerLife>();
            SetRef(life, "settings", settings);

            // F2-04: inventario en red (22 ranuras) y su vista de depuración del jugador local
            var itemDatabase = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
            if (itemDatabase == null) log.AppendLine("AVISO: falta " + ItemDatabasePath + " (ejecutar ItemsBuilder)");
            var inventory = root.AddComponent<PlayerInventory>();
            SetRef(inventory, "itemDatabase", itemDatabase);
            SetRef(inventory, "config", inventoryConfig);
            var inventoryView = root.AddComponent<PlayerInventoryDebugView>();
            SetRef(inventoryView, "config", inventoryConfig);

            // F2-06: golpe de recolección (host valida y mete el item en el inventario) y su aviso de depuración
            var gatherer = root.AddComponent<PlayerGatherer>();
            SetRef(gatherer, "config", gatheringConfig);
            var gatherView = root.AddComponent<PlayerGatherDebugView>();
            SetRef(gatherView, "config", gatheringConfig);

            // F2-07: herramienta equipada (ranura seleccionada) para PlayerGatherer y herramientas iniciales
            var tools = root.AddComponent<PlayerTools>();
            SetRef(tools, "config", gatheringConfig);

            // F3-07: combate cuerpo a cuerpo (único lector del clic: ataca con arma o pide recolectar) y su aviso
            var combat = root.AddComponent<PlayerCombat>();
            SetRef(combat, "config", combatConfig);
            var combatView = root.AddComponent<PlayerCombatDebugView>();
            SetRef(combatView, "config", combatConfig);

            // F3-08: arma de luz (linterna): la enciende PlayerCombat con el clic mantenido; gasta aceite y aturde
            var lightWeapon = root.AddComponent<PlayerLightWeapon>();
            SetRef(lightWeapon, "config", combatConfig);

            // F2-08: interacción genérica (E) con su aviso, y crafteo en las mesas del faro con su panel provisional
            var interactor = root.AddComponent<PlayerInteractor>();
            SetRef(interactor, "config", interactionConfig);
            var promptView = root.AddComponent<PlayerInteractPromptDebugView>();
            SetRef(promptView, "config", interactionConfig);
            var recipeDatabase = AssetDatabase.LoadAssetAtPath<RecipeDatabase>(RecipeDatabasePath);
            if (recipeDatabase == null) log.AppendLine("AVISO: falta " + RecipeDatabasePath + " (ejecutar CraftingBuilder)");
            var crafting = root.AddComponent<PlayerCrafting>();
            SetRef(crafting, "recipeDatabase", recipeDatabase);
            SetRef(crafting, "config", craftingConfig);
            var craftingView = root.AddComponent<PlayerCraftingDebugView>();
            SetRef(craftingView, "config", craftingConfig);

            // F2-09: cofre compartido (peticiones validadas por el host) y su panel provisional
            var storage = root.AddComponent<PlayerStorage>();
            SetRef(storage, "config", storageConfig);
            var storageView = root.AddComponent<PlayerStorageDebugView>();
            SetRef(storageView, "config", storageConfig);

            var input = root.AddComponent<PlayerInputProvider>();
            SetRef(input, "actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath));
            SetRef(input, "settings", settings);

            var visual = root.AddComponent<PlayerVisual>();
            SetRef(visual, "settings", settings);
            SetRef(visual, "visualRoot", visualRoot);

            var anim = root.AddComponent<PlayerAnimator>();
            SetRef(anim, "settings", settings);

            // F3-07/F2-07: arma o herramienta de la ranura seleccionada colgada del Hand_R_Socket (visual local,
            // todas las instancias)
            var weaponVisual = root.AddComponent<PlayerWeaponVisual>();
            SetRef(weaponVisual, "config", combatConfig);
            SetRef(weaponVisual, "gathering", gatheringConfig);
            // F3-08: cono y foco de la linterna encendida (visual local, todas las instancias; crea sus objetos al arrancar)
            root.AddComponent<PlayerLightWeaponVisual>();

            // F2-02: cuerpo de Alma (visual local) y cuenta atrás provisional del jugador local
            var soulVisual = root.AddComponent<PlayerSoulVisual>();
            SetRef(soulVisual, "settings", settings);
            var countdown = root.AddComponent<PlayerRespawnCountdown>();
            SetRef(countdown, "settings", settings);

            root.AddComponent<PlayerCameraTarget>();

            var rider = root.AddComponent<PlayerPlatformRider>();
            SetRef(rider, "settings", settings);
            SetRef(rider, "visualRoot", visualRoot);

            var label = BuildNameLabel(visualRoot, labelConfig);
            var nameLabel = root.AddComponent<PlayerNameLabel>();
            SetRef(nameLabel, "config", labelConfig);
            SetRef(nameLabel, "labelRoot", label.root);
            SetRef(nameLabel, "label", label.text);
            SetRef(nameLabel, "outline", label.outline);

            var debug = root.AddComponent<PlayerDebugLog>();
            SetRef(debug, "settings", settings);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("Player.prefab guardado");
            return prefab.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void SetupMar(NetworkObject playerPrefab, PlayerConfig settings, System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        // OpenScene descarga los assets sin uso: se vuelven a cargar por ruta.
        playerPrefab = AssetDatabase.LoadAssetAtPath<NetworkObject>(PrefabPath);
        settings = AssetDatabase.LoadAssetAtPath<PlayerConfig>(SettingsPath);
        var roots = scene.GetRootGameObjects();

        // F1-06: el suelo es el faro (LighthouseBuilder); la plataforma provisional ya no se crea
        var legacyPlatform = roots.FirstOrDefault(r => r.name == LegacyPlatformName);
        if (legacyPlatform != null)
        {
            Object.DestroyImmediate(legacyPlatform);
            roots = scene.GetRootGameObjects();
            log.AppendLine(LegacyPlatformName + " borrada");
        }
        // F1-07: puntos de aparición del faro (LighthouseBuilder los crea y también los asigna al spawner)
        var faro = roots.FirstOrDefault(r => r.name == "Faro_Placeholder");
        var spawnPoints = faro != null ? faro.GetComponent<FaroALaDeriva.Lighthouse.LighthouseSpawnPoints>() : null;
        if (spawnPoints == null)
            log.AppendLine("AVISO: falta Faro_Placeholder con LighthouseSpawnPoints en Mar: ejecutar LighthouseBuilder");

        // Spawner de jugadores (objeto de red de escena; solo actúa en el host)
        var spawnerGo = roots.FirstOrDefault(r => r.name == "PlayerSpawner");
        if (spawnerGo == null)
        {
            spawnerGo = new GameObject("PlayerSpawner");
            spawnerGo.AddComponent<NetworkObject>();
            spawnerGo.AddComponent<PlayerSpawner>();
            log.AppendLine("PlayerSpawner creado");
        }
        var spawner = spawnerGo.GetComponent<PlayerSpawner>();
        SetRef(spawner, "playerPrefab", playerPrefab);
        SetRef(spawner, "spawnPoints", spawnPoints);
        SetRef(spawner, "settings", settings);

        SetupCamera(roots, log);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");
    }

    static void BuildCameraConfig(System.Text.StringBuilder log)
    {
        if (AssetDatabase.LoadAssetAtPath<CameraConfig>(CameraConfigPath) != null) return; // conserva el tuning
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CameraConfig>(), CameraConfigPath);
        log.AppendLine("CameraConfig creado");
    }

    // Una sola cámara en Mar: la de previsualización se convierte en la del jugador (misma vista inicial).
    static void SetupCamera(GameObject[] roots, System.Text.StringBuilder log)
    {
        var camGo = roots.FirstOrDefault(r => r.name == PlayerCameraName)
                    ?? roots.FirstOrDefault(r => r.name == PreviewCameraName);
        if (camGo == null || camGo.GetComponent<Camera>() == null)
        {
            log.AppendLine("AVISO: no hay cámara en Mar (¿falta ejecutar MarBuilder?)");
            return;
        }
        camGo.name = PlayerCameraName;
        camGo.tag = "MainCamera";
        var follow = camGo.GetComponent<ThirdPersonCamera>();
        if (follow == null) follow = camGo.AddComponent<ThirdPersonCamera>(); // sin ??: null falso de Unity
        SetRef(follow, "config", AssetDatabase.LoadAssetAtPath<CameraConfig>(CameraConfigPath));
        SetRef(follow, "actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath));
        log.AppendLine(PlayerCameraName + " con ThirdPersonCamera");

        var extraCams = roots.Where(r => r != camGo).SelectMany(r => r.GetComponentsInChildren<Camera>(true)).ToArray();
        if (extraCams.Length > 0)
            log.AppendLine("AVISO: otras cámaras en Mar: " + string.Join(", ", extraCams.Select(c => c.name)));

        var water = roots.FirstOrDefault(r => r.name == WaterName);
        if (water == null)
        {
            log.AppendLine("AVISO: falta " + WaterName + " en Mar");
            return;
        }
        water.isStatic = false; // se mueve con la cámara
        var waterFollow = water.GetComponent<WaterFollowCamera>();
        if (waterFollow == null) waterFollow = water.AddComponent<WaterFollowCamera>();
        SetRef(waterFollow, "followTarget", camGo.transform);
        var waterSo = new SerializedObject(waterFollow);
        waterSo.FindProperty("snapStep").floatValue = WaterSnapStep;
        waterSo.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine(WaterName + " con WaterFollowCamera (paso " + WaterSnapStep + " m)");
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
