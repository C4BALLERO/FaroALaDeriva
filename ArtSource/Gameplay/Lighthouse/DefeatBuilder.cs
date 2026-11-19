// Faro a la Deriva - F3-09. Constructor de la derrota: Bruma con el faro apagado y repetir la noche al derrumbarse.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Lighthouse/DefeatConfig.asset (se conserva si existe)
//   Assets/_Game/Scenes/Mar.unity: añade BrumaFlood, BrumaFloodVisual y NightRetry a Faro_Placeholder (raíz, en su
//     NetworkObject de escena) si faltan, y les asigna la config. No toca nada más del faro.
// Necesita Faro_Placeholder con LighthouseState (LighthouseBuilder + LighthouseStateBuilder). LighthouseBuilder borra y
// rehace Faro_Placeholder: después de él, volver a ejecutar CraftingBuilder, StorageBuilder, LighthouseStateBuilder,
// LampBuilder, BeamBuilder y este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Lighthouse/DefeatBuilder.cs" --entry "DefeatBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DefeatBuilder
{
    const string DataDir = "Assets/_Game/Data/Lighthouse";
    const string ConfigPath = DataDir + "/DefeatConfig.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string FaroName = "Faro_Placeholder";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        var config = AssetDatabase.LoadAssetAtPath<DefeatConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<DefeatConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            log.AppendLine("DefeatConfig creado");
        }
        else
        {
            log.AppendLine("DefeatConfig conservado");
        }

        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null || faro.GetComponent<LighthouseState>() == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + " con LighthouseState en Mar (ejecutar LighthouseStateBuilder antes)");
        }
        else
        {
            var flood = faro.GetComponent<BrumaFlood>();
            if (flood == null)
            {
                flood = faro.AddComponent<BrumaFlood>();
                log.AppendLine("BrumaFlood añadido a " + FaroName);
            }
            flood.EditorSetup(config);
            EditorUtility.SetDirty(flood);

            if (faro.GetComponent<BrumaFloodVisual>() == null)
            {
                faro.AddComponent<BrumaFloodVisual>();
                log.AppendLine("BrumaFloodVisual añadido a " + FaroName);
            }

            var retry = faro.GetComponent<NightRetry>();
            if (retry == null)
            {
                retry = faro.AddComponent<NightRetry>();
                log.AppendLine("NightRetry añadido a " + FaroName);
            }
            retry.EditorSetup(config);
            EditorUtility.SetDirty(retry);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("Mar.unity guardada");

            // El estado [Networked] debe estar en el NetworkObject del faro (se hornea al guardar la escena)
            var networkObject = faro.GetComponent<NetworkObject>();
            var behaviours = networkObject != null ? networkObject.NetworkedBehaviours : null;
            var floodBaked = behaviours != null && behaviours.Any(b => b is BrumaFlood);
            var retryBaked = behaviours != null && behaviours.Any(b => b is NightRetry);
            log.AppendLine(floodBaked && retryBaked
                ? "BrumaFlood y NightRetry horneados en el NetworkObject de " + FaroName
                : $"AVISO: horneado BrumaFlood={floodBaked} NightRetry={retryBaked} en NetworkObject.NetworkedBehaviours de " + FaroName);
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
