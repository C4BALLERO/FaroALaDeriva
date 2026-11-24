using UnityEditor;
using UnityEngine;

namespace FaroALaDeriva.UI.EditorTools
{
    // Menú del editor para probar el tutorial de Vela (F3-15).
    // "Reiniciar": borra la marca de PlayerPrefs; en Play además lo vuelve a empezar desde el saludo.
    // Ojo con MPPM: los clones comparten los PlayerPrefs del editor (mismo registro de Windows).
    public static class VelaTutorialMenu
    {
        [MenuItem("Faro a la Deriva/Tutorial/Reiniciar tutorial de Vela")]
        private static void Restart()
        {
            var result = EditorApplication.isPlaying ? VelaTutorialDebug.Restart() : ResetOutsidePlay();
            Debug.Log("[Vela] " + result);
        }

        [MenuItem("Faro a la Deriva/Tutorial/Marcar tutorial de Vela como hecho")]
        private static void MarkDone()
        {
            var config = LoadConfig();
            if (config == null)
            {
                Debug.LogWarning("[Vela] Falta VelaTutorialConfig (ejecuta ArtSource/UI/VelaTutorialBuilder.cs).");
                return;
            }
            PlayerPrefs.SetInt(config.donePrefsKey, 1);
            PlayerPrefs.Save();
            Debug.Log($"[Vela] '{config.donePrefsKey}' = 1: no habrá tutorial en la próxima partida.");
        }

        private static string ResetOutsidePlay()
        {
            var config = LoadConfig();
            if (config == null)
            {
                return "falta VelaTutorialConfig";
            }
            VelaTutorial.ResetSaved(config);
            return $"borrada la marca '{config.donePrefsKey}': la próxima partida tendrá tutorial";
        }

        private static VelaTutorialConfig LoadConfig()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:VelaTutorialConfig"))
            {
                var config = AssetDatabase.LoadAssetAtPath<VelaTutorialConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (config != null)
                {
                    return config;
                }
            }
            return null;
        }
    }
}
