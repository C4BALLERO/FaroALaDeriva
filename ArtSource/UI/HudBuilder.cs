// Faro a la Deriva - F2-10. Constructor de la HUD provisional y las ventanas (UI Toolkit).
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/UI/UiTexts.asset y HudConfig.asset (se conservan si existen: textos y tiempos se editan en el
//     Inspector).
//   Assets/_Game/UI/PanelSettings_Hud.asset: escala con la pantalla (referencia 1920x1080, mezcla ancho/alto 0,5),
//     tema Assets/_Game/UI/HudTheme.tss (tema por defecto de Unity, solo para la fuente y los controles base).
//   Assets/_Game/Scenes/Bootstrap.unity: objeto "GameHud" hijo de NetworkLauncher (DontDestroyOnLoad) con UIDocument
//     (Hud.uxml + PanelSettings_Hud) y GameHud (textos, config, InputSystem_Actions). Si ya existe, se actualiza.
//   Apaga las vistas de depuración OnGUI que sustituye la HUD (los flags se pueden volver a encender en el Inspector):
//     InventoryConfig.showDebugView, GatheringConfig.showDebugNotice, CombatConfig.showDebugNotice,
//     CraftingConfig.showDebugPanel, InteractionConfig.showDebugPrompt, StorageConfig.showDebugPanel,
//     PlayerConfig.showRespawnCountdown, PlayerConfig.editorShowHealthBar y editorShowStaminaBar.
// No toca el prefab Player ni Mar.unity. Se puede ejecutar en cualquier orden respecto a los demás builders.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/UI/HudBuilder.cs" --entry "HudBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir la escena que estaba abierta.

using FaroALaDeriva.Combat;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Network;
using FaroALaDeriva.Player;
using FaroALaDeriva.Storage;
using FaroALaDeriva.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public static class HudBuilder
{
    const string DataDir = "Assets/_Game/Data/UI";
    const string TextsPath = DataDir + "/UiTexts.asset";
    const string ConfigPath = DataDir + "/HudConfig.asset";
    const string UiDir = "Assets/_Game/UI";
    const string PanelSettingsPath = UiDir + "/PanelSettings_Hud.asset";
    const string ThemePath = UiDir + "/HudTheme.tss";
    const string UxmlPath = UiDir + "/Hud.uxml";
    const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string HudObjectName = "GameHud";
    // Por encima del menú uGUI y de cualquier otro panel.
    const int SortingOrder = 10;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";
        var previousScene = active.path;

        EnsureFolder(DataDir);
        var texts = LoadOrCreate<UiTexts>(TextsPath, log);
        var config = LoadOrCreate<HudConfig>(ConfigPath, log);
        var panelSettings = BuildPanelSettings(log);
        var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (uxml == null) return "ABORT: falta " + UxmlPath;
        if (actions == null) return "ABORT: falta " + InputActionsPath;
        if (actions.FindAction("Player/Inventory") == null) log.AppendLine("AVISO: falta la acción Player/Inventory");

        // Escena Bootstrap
        var scene = active.path == BootstrapPath ? active : EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        var launcher = Object.FindAnyObjectByType<NetworkLauncher>(FindObjectsInactive.Include);
        if (launcher == null)
            return "ABORT: no hay NetworkLauncher en Bootstrap";
        var existing = launcher.transform.Find(HudObjectName);
        var hudGo = existing != null ? existing.gameObject : new GameObject(HudObjectName);
        if (existing == null)
        {
            hudGo.transform.SetParent(launcher.transform, false);
            log.AppendLine(HudObjectName + " creado bajo NetworkLauncher");
        }
        else
        {
            log.AppendLine(HudObjectName + " ya existía: se actualiza");
        }
        var document = hudGo.GetComponent<UIDocument>();
        if (document == null) document = hudGo.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;
        document.visualTreeAsset = uxml;
        document.sortingOrder = 0;
        var hud = hudGo.GetComponent<GameHud>();
        if (hud == null) hud = hudGo.AddComponent<GameHud>();
        var so = new SerializedObject(hud);
        so.FindProperty("texts").objectReferenceValue = texts;
        so.FindProperty("config").objectReferenceValue = config;
        so.FindProperty("inputActions").objectReferenceValue = actions;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Bootstrap.unity guardada (UIDocument + GameHud)");

        TurnOffDebugViews(log);
        AssetDatabase.SaveAssets();

        if (!string.IsNullOrEmpty(previousScene) && previousScene != BootstrapPath)
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
        return log.ToString();
    }

    static PanelSettings BuildPanelSettings(System.Text.StringBuilder log)
    {
        var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            log.AppendLine("Creado " + PanelSettingsPath);
        }
        var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
        if (theme == null) log.AppendLine("AVISO: falta " + ThemePath);
        settings.themeStyleSheet = theme;
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1920, 1080);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = 0.5f;
        settings.sortingOrder = SortingOrder;
        settings.clearColor = false;
        EditorUtility.SetDirty(settings);
        return settings;
    }

    static void TurnOffDebugViews(System.Text.StringBuilder log)
    {
        SetFlag<InventoryConfig>("Assets/_Game/Data/Inventory/InventoryConfig.asset", c => c.showDebugView = false, log, "showDebugView");
        SetFlag<GatheringConfig>("Assets/_Game/Data/Gathering/GatheringConfig.asset", c => c.showDebugNotice = false, log, "showDebugNotice");
        SetFlag<CombatConfig>("Assets/_Game/Data/Combat/CombatConfig.asset", c => c.showDebugNotice = false, log, "showDebugNotice");
        SetFlag<CraftingConfig>("Assets/_Game/Data/Crafting/CraftingConfig.asset", c => c.showDebugPanel = false, log, "showDebugPanel");
        SetFlag<InteractionConfig>("Assets/_Game/Data/Interaction/InteractionConfig.asset", c => c.showDebugPrompt = false, log, "showDebugPrompt");
        SetFlag<StorageConfig>("Assets/_Game/Data/Storage/StorageConfig.asset", c => c.showDebugPanel = false, log, "showDebugPanel");
        SetFlag<PlayerConfig>("Assets/_Game/Data/Player/PlayerConfig.asset", c =>
        {
            c.showRespawnCountdown = false;
            c.editorShowHealthBar = false;
            c.editorShowStaminaBar = false;
        }, log, "showRespawnCountdown, editorShowHealthBar, editorShowStaminaBar");
    }

    static void SetFlag<T>(string path, System.Action<T> apply, System.Text.StringBuilder log, string what) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            log.AppendLine("AVISO: falta " + path);
            return;
        }
        apply(asset);
        EditorUtility.SetDirty(asset);
        log.AppendLine("Apagado " + typeof(T).Name + "." + what);
    }

    static T LoadOrCreate<T>(string path, System.Text.StringBuilder log) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null)
            return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        log.AppendLine("Creado " + path);
        return asset;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
