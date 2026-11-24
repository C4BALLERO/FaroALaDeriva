// Faro a la Deriva - F3-15. Constructor del tutorial de Vela.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/UI/VelaTutorialConfig.asset: prefab Vela_Visual y los items que cuentan para "recolectar"
//     (Madera y Fibra). El resto de valores (umbrales, teclas, tiempos) se conserva si el asset ya existe.
//   Assets/_Game/Data/UI/HudConfig.asset: enlaza velaTutorial.
//   Assets/_Game/Data/UI/UiTexts.asset: lo marca sucio para que se guarden los textos nuevos de Vela con sus
//     valores por defecto (los que ya estén escritos no se tocan).
// No toca escenas ni prefabs: Vela se instancia desde código en cada cliente (VelaTutorial). Orden: después de
// HudBuilder (necesita HudConfig.asset) y de VelaBuilder (necesita el prefab). Idempotente.
// Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/UI/VelaTutorialBuilder.cs" --entry "VelaTutorialBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 120

using FaroALaDeriva.Items;
using FaroALaDeriva.UI;
using UnityEditor;
using UnityEngine;

public static class VelaTutorialBuilder
{
    const string DataDir = "Assets/_Game/Data/UI";
    const string ConfigPath = DataDir + "/VelaTutorialConfig.asset";
    const string HudConfigPath = DataDir + "/HudConfig.asset";
    const string TextsPath = DataDir + "/UiTexts.asset";
    const string VelaPrefabPath = "Assets/_Game/Prefabs/Characters/Vela_Visual.prefab";
    static readonly string[] GatherItemPaths =
    {
        "Assets/_Game/Data/Items/Madera.asset",
        "Assets/_Game/Data/Items/Fibra.asset"
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var hudConfig = AssetDatabase.LoadAssetAtPath<HudConfig>(HudConfigPath);
        if (hudConfig == null) return "ABORT: falta " + HudConfigPath + " (ejecuta antes HudBuilder)";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VelaPrefabPath);
        if (prefab == null) return "ABORT: falta " + VelaPrefabPath + " (ejecuta antes VelaBuilder)";

        var config = AssetDatabase.LoadAssetAtPath<VelaTutorialConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<VelaTutorialConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("Creado " + ConfigPath);
        }
        else
        {
            log.AppendLine(ConfigPath + " ya existía: se actualizan prefab e items");
        }
        config.velaPrefab = prefab;
        var items = new System.Collections.Generic.List<ItemData>();
        foreach (var path in GatherItemPaths)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item != null) items.Add(item);
            else log.AppendLine("AVISO: falta " + path);
        }
        config.gatherItems = items.ToArray();
        EditorUtility.SetDirty(config);

        hudConfig.velaTutorial = config;
        EditorUtility.SetDirty(hudConfig);
        log.AppendLine("HudConfig.velaTutorial enlazado");

        var texts = AssetDatabase.LoadAssetAtPath<UiTexts>(TextsPath);
        if (texts != null)
        {
            EditorUtility.SetDirty(texts);
            log.AppendLine("UiTexts marcado para guardar los textos de Vela");
        }
        else log.AppendLine("AVISO: falta " + TextsPath);

        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
