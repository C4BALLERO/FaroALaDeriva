// Faro a la Deriva - F2-11. Ciclo día/noche en red: datos y objeto de escena.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Cycle/DayNightConfig.asset (se conserva su tuning si existe: duraciones, fase inicial, velocidad,
//     reloj de depuración).
//   Assets/_Game/Scenes/Mar.unity: objeto raíz "CicloDiaNoche" con NetworkObject de escena + DayNightCycle (con la config)
//     + DayNightDebugClock. Si ya existe se reutiliza. Un solo ciclo por escena: si hubiera otro DayNightCycle, se borra.
// No depende de otros builders. MarBuilder rehace Mar.unity: después de él, volver a ejecutar este (como los demás).
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Cycle/CycleBuilder.cs" --entry "CycleBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.DayNight;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CycleBuilder
{
    const string DataDir = "Assets/_Game/Data/Cycle";
    const string ConfigPath = DataDir + "/DayNightConfig.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string CycleName = "CicloDiaNoche";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        var config = AssetDatabase.LoadAssetAtPath<DayNightConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<DayNightConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            log.AppendLine("DayNightConfig creado");
        }
        else
        {
            log.AppendLine("DayNightConfig ya existía: se conserva");
        }

        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        config = AssetDatabase.LoadAssetAtPath<DayNightConfig>(ConfigPath);
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == CycleName);
        if (root == null)
        {
            root = new GameObject(CycleName);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            log.AppendLine(CycleName + " creado");
        }
        else
        {
            log.AppendLine(CycleName + " ya existía: se actualiza");
        }

        // Un solo ciclo en la escena
        foreach (var other in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DayNightCycle>(true)))
        {
            if (other.gameObject == root) continue;
            log.AppendLine("Borrado DayNightCycle sobrante en " + other.gameObject.name);
            Object.DestroyImmediate(other.gameObject);
        }

        if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
        var cycle = root.GetComponent<DayNightCycle>();
        if (cycle == null) cycle = root.AddComponent<DayNightCycle>();
        if (root.GetComponent<DayNightDebugClock>() == null) root.AddComponent<DayNightDebugClock>();
        var so = new SerializedObject(cycle);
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
