using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using UnityEditor;
using UnityEditor.MPE;
using UnityEngine;

namespace FaroALaDeriva.Network.Editor
{
    // Solo editor (Multiplayer Play Mode). Los clones de MPPM tienen la AssetDatabase en solo lectura
    // y necesitan las mismas "custom dependencies" que el editor principal para encontrar el
    // NetworkProjectConfig.fusion importado (y los prefabs de red). Fusion se las reenvía con
    // FusionMppmRegisterCustomDependencyCommand y deja un comando persistente por dependencia en Temp/FusionMppm,
    // pero alguno puede faltar cuando arranca el clon (p. ej. tras reiniciar el editor solo se reescriben las que
    // cambian). Sin ellas el clon falla con "Failed to load NetworkProjectConfigAsset" (bug B-03).
    // El editor principal recalcula todas las FusionCustomDependency de Fusion y las reenvía
    // (lo mismo que arreglaba el bug a mano):
    //   1) una vez al abrir el editor,
    //   2) cada vez que un clon nuevo se conecta al canal de Fusion (arranque del escenario / del clon),
    //   3) al entrar en Play en el principal, antes de que el escenario lance los clones, si desde el último reenvío
    //      se conectó un clon o faltan los comandos persistentes (Temp/FusionMppm), que el clon lee al arrancar.
    // Nunca durante una importación o compilación. Coste por dependencia con hash: un AssetDatabase.Refresh() en el
    // principal y, si hay clones conectados, esperar su ack hasta 2 s (con un clon que no responde y 4 dependencias
    // con hash, el editor puede quedarse ~8 s parado). Sin clones conectados no hay espera.
    [InitializeOnLoad]
    internal static class MppmFusionDependencySync
    {
        private const string SessionKey = "FaroALaDeriva/MppmFusionDependencySync";
        // Ancla para encontrar el ensamblado de editor de Fusion (donde viven todas sus FusionCustomDependency).
        private const string ImporterTypeName = "Fusion.Editor.NetworkProjectConfigImporter, Fusion.Unity.Editor";
        private const string DependencyTypeName = "FusionCustomDependency";
        private const string FusionChannelName = "FusionMppm"; // canal MPE de FusionMppm (Fusion.Unity.cs)
        private const string PersistentCommandsFolder = "Temp/FusionMppm"; // carpeta de comandos persistentes de FusionMppm
        private const double PollIntervalSeconds = 1.0;

        private static bool _pendingResend;
        private static string _pendingReason;
        private static int _knownClients;
        private static double _nextPollTime;
        private static bool _cloneConnectedSinceResend;
        private static List<object> _dependencies;

        static MppmFusionDependencySync()
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || AssetDatabase.IsAssetImportWorkerProcess())
            {
                return;
            }

            _knownClients = CountFusionClients();
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            // Al abrir el editor (una vez por sesión; las recargas de dominio no lo repiten).
            if (!SessionState.GetBool(SessionKey, false))
            {
                SessionState.SetBool(SessionKey, true);
                Request("editor abierto");
            }
        }

        private static void Request(string reason)
        {
            _pendingResend = true;
            _pendingReason = reason;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            // Antes de que el principal entre en Play y el escenario lance o active los clones.
            if (change != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }
            var missing = PersistentFilesMissing();
            if (_pendingResend || _cloneConnectedSinceResend || missing)
            {
                Resend(missing ? "entrada en Play, faltaban comandos persistentes" : "entrada en Play");
                _pendingResend = false;
            }
        }

        private static void OnEditorUpdate()
        {
            var now = EditorApplication.timeSinceStartup;
            if (now >= _nextPollTime)
            {
                _nextPollTime = now + PollIntervalSeconds;
                var clients = CountFusionClients();
                if (clients > _knownClients)
                {
                    _cloneConnectedSinceResend = true;
                    Request("clon conectado");
                }
                _knownClients = clients;
            }

            // Espera a que la AssetDatabase no esté importando: si no, Fusion aplaza el registro y no lo envía.
            if (!_pendingResend || EditorApplication.isUpdating || EditorApplication.isCompiling)
            {
                return;
            }
            _pendingResend = false;
            Resend(_pendingReason);
        }

        // Clones conectados al canal de mensajes de Fusion (uno por clon de MPPM en marcha).
        private static int CountFusionClients()
        {
            try
            {
                return ChannelService.IsRunning()
                    ? ChannelService.GetChannelClientList().Count(client => client.name == FusionChannelName)
                    : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        // Todas las FusionCustomDependency estáticas del editor de Fusion (config, prefabs, postprocesador, weaver).
        // Se buscan una vez por recarga de dominio.
        private static List<object> FusionDependencies()
        {
            if (_dependencies != null)
            {
                return _dependencies;
            }
            _dependencies = new List<object>();
            var importerType = Type.GetType(ImporterTypeName);
            if (importerType == null)
            {
                return _dependencies;
            }
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Type[] types;
            try
            {
                types = importerType.Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                types = exception.Types.Where(type => type != null).ToArray();
            }
            foreach (var type in types)
            {
                if (type.IsGenericTypeDefinition)
                {
                    continue;
                }
                foreach (var field in type.GetFields(flags))
                {
                    if (field.FieldType.Name != DependencyTypeName)
                    {
                        continue;
                    }
                    // Asegura que el constructor estático ha creado la dependencia.
                    System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(type.TypeHandle);
                    var dependency = field.GetValue(null);
                    if (dependency != null)
                    {
                        _dependencies.Add(dependency);
                    }
                }
            }
            return _dependencies;
        }

        // Archivo del comando persistente de una dependencia (mismo nombre que le da FusionMppm).
        private static string PersistentFilePath(object dependency)
        {
            var name = dependency.GetType().GetField("Name")?.GetValue(dependency) as string;
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            var fileName = $"Dependency_{name}.json";
            foreach (var invalid in Path.GetInvalidFileNameChars())
            {
                fileName = fileName.Replace(invalid, '_');
            }
            return Path.Combine(PersistentCommandsFolder, fileName);
        }

        // Falta algún comando persistente que el clon leerá al arrancar: el de cada dependencia con hash
        // (las que devuelven null, p. ej. Addressables sin usar, nunca tienen archivo).
        private static bool PersistentFilesMissing()
        {
            try
            {
                foreach (var dependency in FusionDependencies())
                {
                    var getter = dependency.GetType().GetField("_getter", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.GetValue(dependency) as Func<Hash128?>;
                    if (getter != null && !getter().HasValue)
                    {
                        continue;
                    }
                    var path = PersistentFilePath(dependency);
                    if (path == null || !File.Exists(path))
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return true; // ante la duda, reenviar
            }
        }

        // Recalcula las dependencias de Fusion, las registra y las envía a los clones (y a Temp/FusionMppm).
        // Público para poder llamarlo a mano (script eval) si hiciera falta.
        public static void Resend(string reason = "manual")
        {
            try
            {
                var dependencies = FusionDependencies();
                if (dependencies.Count == 0)
                {
                    Debug.LogWarning("[MPPM] No se encontraron dependencias de Fusion; revisar tras actualizar Fusion.");
                    return;
                }
                foreach (var dependency in dependencies)
                {
                    // Refresh(forceImmediate) calcula el hash, lo registra, lo envía a los clones (comando persistente)
                    // y refresca la AssetDatabase (MPPM pide entonces a los clones que refresquen la suya).
                    dependency.GetType().GetMethod("Refresh")?.Invoke(dependency, new object[] { true });
                }
                _cloneConnectedSinceResend = false;
                Debug.Log($"[MPPM] Dependencias de Fusion reenviadas a los clones ({dependencies.Count}, motivo: {reason}, clones: {CountFusionClients()}).");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MPPM] No se pudieron reenviar las dependencias de Fusion a los clones: {exception.Message}");
            }
        }
    }
}
