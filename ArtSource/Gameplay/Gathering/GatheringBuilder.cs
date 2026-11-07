// Faro a la Deriva - F2-06. Recolección en red: estado de los nodos de recurso en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Gathering/GatheringConfig.asset  (se conserva su tuning si existe; también lo crea PlayerBuilder)
//   Assets/_Game/Scenes/Mar.unity: ResourceNodeNetState en el NetworkObject de IslandField (con la config).
// El prefab del jugador (PlayerGatherer + PlayerGatherDebugView) lo monta PlayerBuilder.
// Orden de builders: ... -> IslandFieldBuilder -> ResourceNodesBuilder -> este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Gathering/GatheringBuilder.cs" --entry "GatheringBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.World.Islands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GatheringBuilder
{
    const string DataDir = "Assets/_Game/Data/Gathering";
    const string ConfigPath = DataDir + "/GatheringConfig.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string FieldName = "IslandField";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        var config = AssetDatabase.LoadAssetAtPath<GatheringConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GatheringConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            log.AppendLine("GatheringConfig creado");
        }

        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FieldName);
        if (root == null || root.GetComponent<IslandField>() == null)
        {
            EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            return log + "ABORT: no hay IslandField en Mar.unity (ejecuta IslandFieldBuilder)";
        }
        var state = root.GetComponent<ResourceNodeNetState>();
        if (state == null)
        {
            state = root.AddComponent<ResourceNodeNetState>();
            log.AppendLine("ResourceNodeNetState añadido a " + FieldName);
        }
        else
        {
            log.AppendLine("ResourceNodeNetState ya existía: se actualiza");
        }
        var so = new SerializedObject(state);
        so.FindProperty("config").objectReferenceValue = config;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
