// Faro a la Deriva - F2-13. Constructor del estado en red del faro (combustible e integridad).
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Lighthouse/LighthouseConfig.asset (se conserva si existe: combustible, consumo, integridad)
//   Assets/_Game/Scenes/Mar.unity: añade LighthouseState y LighthouseDebugReadout a Faro_Placeholder (raíz, en su
//     NetworkObject de escena) si faltan, y les asigna la config. No toca nada más del faro (mesa, cofre, flotación).
// Necesita Faro_Placeholder (LighthouseBuilder). LighthouseBuilder borra y rehace Faro_Placeholder: después de él,
// volver a ejecutar CraftingBuilder, StorageBuilder y este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Lighthouse/LighthouseStateBuilder.cs" --entry "LighthouseStateBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LighthouseStateBuilder
{
    const string DataDir = "Assets/_Game/Data/Lighthouse";
    const string ConfigPath = DataDir + "/LighthouseConfig.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string FaroName = "Faro_Placeholder";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        var config = AssetDatabase.LoadAssetAtPath<LighthouseConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<LighthouseConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            log.AppendLine("LighthouseConfig creado");
        }
        else
        {
            log.AppendLine("LighthouseConfig conservado");
        }

        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + " en Mar (ejecutar LighthouseBuilder, CraftingBuilder, StorageBuilder y después este)");
        }
        else
        {
            var state = faro.GetComponent<LighthouseState>();
            if (state == null)
            {
                state = faro.AddComponent<LighthouseState>();
                log.AppendLine("LighthouseState añadido a " + FaroName);
            }
            state.EditorSetup(config);
            EditorUtility.SetDirty(state);
            if (faro.GetComponent<LighthouseDebugReadout>() == null)
            {
                faro.AddComponent<LighthouseDebugReadout>();
                log.AppendLine("LighthouseDebugReadout añadido a " + FaroName);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("Mar.unity guardada");

            // El estado [Networked] debe estar en el NetworkObject del faro (se hornea al guardar la escena)
            var networkObject = faro.GetComponent<NetworkObject>();
            var baked = networkObject != null && networkObject.NetworkedBehaviours != null
                        && networkObject.NetworkedBehaviours.Any(b => b is LighthouseState);
            log.AppendLine(baked ? "LighthouseState horneado en el NetworkObject de " + FaroName
                                 : "AVISO: LighthouseState no aparece en NetworkObject.NetworkedBehaviours de " + FaroName);
        }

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
