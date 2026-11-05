// Faro a la Deriva - F1-03. Constructor del jugador en red y de su montaje en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Player/PlayerConfig.asset        (tuning y variantes visuales P1–P4)
//   Assets/_Game/Prefabs/Player/Player.prefab            (NetworkObject + NetworkCharacterController + scripts de Player/)
//   Guardafaro.controller: umbrales del blend tree a las velocidades reales (caminar/correr) y timeScale
//                          para que los pies no patinen (los clips se hicieron para 2 y 5 m/s).
//   Assets/_Game/Scenes/Mar.unity: Plataforma_Provisional_F1-06 + PlayerSpawner (objeto de red de escena).
// Idempotente: se puede volver a ejecutar tras MarBuilder (que reconstruye Mar.unity entera).
// Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Player/PlayerBuilder.cs" --entry "PlayerBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Network;
using FaroALaDeriva.Player;
using Fusion;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class PlayerBuilder
{
    const string DataDir = "Assets/_Game/Data/Player";
    const string SettingsPath = DataDir + "/PlayerConfig.asset";
    const string PrefabDir = "Assets/_Game/Prefabs/Player";
    const string PrefabPath = PrefabDir + "/Player.prefab";
    const string CharactersDir = "Assets/_Game/Prefabs/Characters";
    const string ControllerPath = "Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro.controller";
    const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";

    static readonly string[] Variants = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };

    // Cápsula del guardafaros (modelo ~1,85 m con sombrero)
    const float CapsuleHeight = 1.8f, CapsuleRadius = 0.35f, StepOffset = 0.3f, SkinWidth = 0.05f;

    // Velocidad para la que se animaron los clips (GuardafaroBuilder: Walk 0,9 s, Run 0,55 s)
    const float WalkClipSpeed = 2f, RunClipSpeed = 5f;

    // Plataforma provisional hasta el faro (F1-06): cara de arriba a 1 m sobre el nivel del mar
    const string PlatformName = "Plataforma_Provisional_F1-06";
    const float PlatformSize = 14f, PlatformThickness = 1f, PlatformTop = 1f;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(PrefabDir);

        var settings = BuildSettings(log);
        TuneController(settings, log);
        var prefab = BuildPrefab(settings, log);
        AssetDatabase.SaveAssets();
        SetupMar(prefab, settings, log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static PlayerConfig BuildSettings(System.Text.StringBuilder log)
    {
        var settings = AssetDatabase.LoadAssetAtPath<PlayerConfig>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<PlayerConfig>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            log.AppendLine("PlayerConfig creado");
        }
        settings.visualVariants = Variants
            .Select(v => AssetDatabase.LoadAssetAtPath<GameObject>($"{CharactersDir}/Guardafaro_Visual_{v}.prefab"))
            .ToArray();
        if (settings.visualVariants.Any(v => v == null))
            log.AppendLine("AVISO: falta alguna variante visual en " + CharactersDir);
        EditorUtility.SetDirty(settings);
        return settings;
    }

    // Blend tree de Locomotion: umbrales = velocidades reales y timeScale = real / clip.
    static void TuneController(PlayerConfig settings, System.Text.StringBuilder log)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var tree = AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>().FirstOrDefault(t => t.name == "Locomotion");
        if (ac == null || tree == null || tree.children.Length != 2)
        {
            log.AppendLine("AVISO: no se encontró el blend tree Locomotion; Speed sin ajustar");
            return;
        }
        var children = tree.children;
        children[0].threshold = settings.walkSpeed;
        children[0].timeScale = settings.walkSpeed / WalkClipSpeed;
        children[1].threshold = settings.runSpeed;
        children[1].timeScale = settings.runSpeed / RunClipSpeed;
        tree.useAutomaticThresholds = false;
        tree.children = children;
        EditorUtility.SetDirty(tree);
        EditorUtility.SetDirty(ac);
        log.AppendLine($"Locomotion: Walk {children[0].threshold} m/s x{children[0].timeScale:F2}, Run {children[1].threshold} m/s x{children[1].timeScale:F2}");
    }

    static NetworkObject BuildPrefab(PlayerConfig settings, System.Text.StringBuilder log)
    {
        var root = new GameObject("Player");
        try
        {
            root.AddComponent<NetworkObject>();

            var cc = root.AddComponent<CharacterController>();
            cc.height = CapsuleHeight;
            cc.radius = CapsuleRadius;
            cc.center = new Vector3(0f, CapsuleHeight * 0.5f, 0f);
            cc.stepOffset = StepOffset;
            cc.skinWidth = SkinWidth;

            var ncc = root.AddComponent<NetworkCharacterController>();
            ncc.maxSpeed = settings.walkSpeed;
            ncc.acceleration = settings.acceleration;
            ncc.braking = settings.braking;
            ncc.rotationSpeed = settings.rotationSpeed;
            ncc.gravity = settings.gravity;

            var visualRoot = new GameObject("Visual").transform;
            visualRoot.SetParent(root.transform, false);

            var movement = root.AddComponent<PlayerMovement>();
            SetRef(movement, "settings", settings);

            var input = root.AddComponent<PlayerInputProvider>();
            SetRef(input, "actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath));
            SetRef(input, "settings", settings);

            var visual = root.AddComponent<PlayerVisual>();
            SetRef(visual, "settings", settings);
            SetRef(visual, "visualRoot", visualRoot);

            var anim = root.AddComponent<PlayerAnimator>();
            SetRef(anim, "settings", settings);

            var debug = root.AddComponent<PlayerDebugLog>();
            SetRef(debug, "settings", settings);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("Player.prefab guardado");
            return prefab.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void SetupMar(NetworkObject playerPrefab, PlayerConfig settings, System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        // OpenScene descarga los assets sin uso: se vuelven a cargar por ruta.
        playerPrefab = AssetDatabase.LoadAssetAtPath<NetworkObject>(PrefabPath);
        settings = AssetDatabase.LoadAssetAtPath<PlayerConfig>(SettingsPath);
        var roots = scene.GetRootGameObjects();
        var spawnPoint = roots.FirstOrDefault(r => r.name == "SpawnPoint_Faro");
        if (spawnPoint == null)
        {
            log.AppendLine("AVISO: falta SpawnPoint_Faro en Mar; se crea en el origen");
            spawnPoint = new GameObject("SpawnPoint_Faro");
        }

        // Plataforma provisional (F1-06 la sustituye por el faro)
        var platform = roots.FirstOrDefault(r => r.name == PlatformName);
        if (platform == null)
        {
            platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = PlatformName;
            log.AppendLine("Plataforma creada");
        }
        var sp = spawnPoint.transform.position;
        platform.transform.position = new Vector3(sp.x, PlatformTop - PlatformThickness * 0.5f, sp.z);
        platform.transform.rotation = Quaternion.identity;
        platform.transform.localScale = new Vector3(PlatformSize, PlatformThickness, PlatformSize);
        platform.isStatic = true;

        // Spawner de jugadores (objeto de red de escena; solo actúa en el host)
        var spawnerGo = roots.FirstOrDefault(r => r.name == "PlayerSpawner");
        if (spawnerGo == null)
        {
            spawnerGo = new GameObject("PlayerSpawner");
            spawnerGo.AddComponent<NetworkObject>();
            spawnerGo.AddComponent<PlayerSpawner>();
            log.AppendLine("PlayerSpawner creado");
        }
        var spawner = spawnerGo.GetComponent<PlayerSpawner>();
        SetRef(spawner, "playerPrefab", playerPrefab);
        SetRef(spawner, "spawnPoint", spawnPoint.transform);
        SetRef(spawner, "settings", settings);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
