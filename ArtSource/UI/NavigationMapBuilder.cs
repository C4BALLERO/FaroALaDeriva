// Faro a la Deriva - F4-03. Constructor del mapa del timón (UI Toolkit, dentro de la HUD de F2-10).
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/UI/NavigationMapConfig.asset (se conserva si existe: escala y colores se editan en el Inspector).
//   Assets/_Game/Data/UI/HudConfig.asset: enlaza navigationMap.
// La maquetación va en Assets/_Game/UI/Hud.uxml (mapWindow, topCenter/voyageStrip) y NavigationMap.uss; la acción
// Player/Map (tecla M) en Assets/InputSystem_Actions.inputactions. No toca escenas, el prefab Player ni Mar.unity
// (GameHud ya está en Bootstrap con HudConfig). Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en
// memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/UI/NavigationMapBuilder.cs" --entry "NavigationMapBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 120

using FaroALaDeriva.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public static class NavigationMapBuilder
{
    const string ConfigPath = "Assets/_Game/Data/UI/NavigationMapConfig.asset";
    const string HudConfigPath = "Assets/_Game/Data/UI/HudConfig.asset";
    const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    const string UssPath = "Assets/_Game/UI/NavigationMap.uss";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var hudConfig = AssetDatabase.LoadAssetAtPath<HudConfig>(HudConfigPath);
        if (hudConfig == null)
            return "ABORT: falta " + HudConfigPath + " (ejecuta ArtSource/UI/HudBuilder.cs)";

        var config = AssetDatabase.LoadAssetAtPath<NavigationMapConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<NavigationMapConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("Creado " + ConfigPath);
        }
        else
        {
            log.AppendLine(ConfigPath + " ya existía: se conserva");
        }

        if (hudConfig.navigationMap != config)
        {
            hudConfig.navigationMap = config;
            EditorUtility.SetDirty(hudConfig);
            log.AppendLine("HudConfig.navigationMap enlazado");
        }

        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (actions == null || actions.FindAction("Player/Map") == null)
            log.AppendLine("AVISO: falta la acción Player/Map en " + InputActionsPath);
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.StyleSheet>(UssPath) == null)
            log.AppendLine("AVISO: falta " + UssPath);

        AssetDatabase.SaveAssets();
        log.AppendLine("Listo");
        return log.ToString();
    }
}
