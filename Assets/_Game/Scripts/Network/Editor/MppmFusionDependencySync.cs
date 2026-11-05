using System;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEngine;

namespace FaroALaDeriva.Network.Editor
{
    // Solo editor (Multiplayer Play Mode). Los clones de MPPM tienen la AssetDatabase en solo lectura
    // y necesitan las mismas "custom dependencies" que el editor principal para encontrar el
    // NetworkProjectConfig.fusion importado. Fusion se las reenvía con FusionMppmRegisterCustomDependencyCommand,
    // pero las del importador del config (ScriptOrder/Prefabs) pueden faltar si Fusion se importó con el
    // editor ya abierto. Sin ellas el clon falla con "Failed to load NetworkProjectConfigAsset".
    // Aquí, una vez por sesión, el editor principal vuelve a calcularlas y reenviarlas a los clones.
    [InitializeOnLoad]
    internal static class MppmFusionDependencySync
    {
        private const string SessionKey = "FaroALaDeriva/MppmFusionDependencySync";
        private const string ImporterTypeName = "Fusion.Editor.NetworkProjectConfigImporter, Fusion.Unity.Editor";
        private const string DependencyTypeName = "FusionCustomDependency";

        static MppmFusionDependencySync()
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || AssetDatabase.IsAssetImportWorkerProcess())
            {
                return;
            }
            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }
            SessionState.SetBool(SessionKey, true);
            EditorApplication.update += WaitAndResend;
        }

        // Espera a que la AssetDatabase no esté importando: si no, Fusion aplaza el registro y no lo envía.
        private static void WaitAndResend()
        {
            if (EditorApplication.isUpdating || EditorApplication.isCompiling)
            {
                return;
            }
            EditorApplication.update -= WaitAndResend;
            Resend();
        }

        private static void Resend()
        {
            try
            {
                var importerType = Type.GetType(ImporterTypeName);
                if (importerType == null)
                {
                    Debug.LogWarning("[MPPM] No se encontró NetworkProjectConfigImporter; no se reenvían dependencias de Fusion a los clones.");
                    return;
                }

                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var count = 0;
                foreach (var field in importerType.GetFields(flags))
                {
                    if (field.FieldType.Name != DependencyTypeName)
                    {
                        continue;
                    }
                    var dependency = field.GetValue(null);
                    // Refresh(forceImmediate) calcula el hash, lo registra y lo envía a los clones (comando persistente).
                    dependency?.GetType().GetMethod("Refresh")?.Invoke(dependency, new object[] { true });
                    count++;
                }

                if (count == 0)
                {
                    Debug.LogWarning("[MPPM] NetworkProjectConfigImporter no expone dependencias; revisar tras actualizar Fusion.");
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MPPM] No se pudieron reenviar las dependencias de Fusion a los clones: {exception.Message}");
            }
        }
    }
}
