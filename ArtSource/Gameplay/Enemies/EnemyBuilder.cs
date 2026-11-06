// Faro a la Deriva - F3-03 / F3-04. Constructor de los ecos de red y de su montaje en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs y, si ya existen, el tuning de los datos):
//   Assets/_Game/Data/Enemies/ChispaGris_Data.asset          (EnemyData de la Chispa Gris; se reasigna su prefab visual)
//   Assets/_Game/Data/Enemies/IslandEnemySpawnConfig.asset   (grupos por isla, límite de 40, NavMesh; se reasigna el prefab)
//   Assets/_Game/Prefabs/Enemies/ChispaGris.prefab           (NetworkObject + NetworkTransform + EnemyBrain +
//       SwarmAttackBehaviour + EnemyVisual + NetworkPoolable + hurtbox trigger; ChispaGris_Visual anidado como hijo "Visual").
//       Fusion lo etiqueta FusionPrefab y lo añade a su tabla de prefabs.
//   Assets/_Game/Scenes/Mar.unity: EnemyDirector (NetworkObject de escena + EnemyDirector con la config).
// Orden de builders: MarBuilder -> PlayerBuilder -> LighthouseBuilder -> BootstrapBuilder -> IslandFieldBuilder -> este.
// (Si se ejecuta MarBuilder, que rehace Mar.unity, hay que volver a ejecutar los demás y este al final.)
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Enemies/EnemyBuilder.cs" --entry "EnemyBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Network;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EnemyBuilder
{
    const string DataDir = "Assets/_Game/Data/Enemies";
    const string ChispaDataPath = DataDir + "/ChispaGris_Data.asset";
    const string SpawnConfigPath = DataDir + "/IslandEnemySpawnConfig.asset";
    const string PrefabDir = "Assets/_Game/Prefabs/Enemies";
    const string ChispaVisualPath = PrefabDir + "/ChispaGris_Visual.prefab";
    const string ChispaPrefabPath = PrefabDir + "/ChispaGris.prefab";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string DirectorName = "EnemyDirector";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(PrefabDir);

        var visual = AssetDatabase.LoadAssetAtPath<GameObject>(ChispaVisualPath);
        if (visual == null) return "ABORT: falta " + ChispaVisualPath + " (lo crea ChispaGrisBuilder de @personajes)";

        var data = BuildChispaData(visual, log);
        var prefab = BuildChispaPrefab(data, visual, log);
        var config = BuildSpawnConfig(prefab, log);
        AssetDatabase.SaveAssets();

        SetupMar(log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    // Valores de la ficha "Chispa Gris" (Notas para @ia). Solo se escriben al crear el asset.
    static EnemyData BuildChispaData(GameObject visual, System.Text.StringBuilder log)
    {
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(ChispaDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            data.displayName = "Chispa Gris";
            data.maxHealth = 30f;
            data.bodyRadius = 0.3f;
            data.bodyCenterHeight = 0.3f;
            data.hurtboxRadius = 0.35f;
            data.chaseSpeed = 5.5f;
            data.patrolSpeed = 2f;
            data.attackRange = 1f;
            data.attackDamage = 8f;
            data.attackImpactTime = 0.26f;
            data.attackDuration = 0.5f;
            data.attackCooldown = 1.3f;
            data.attackCooldownJitter = 0.5f;
            data.deathDuration = 0.8f;
            data.hitFlashDuration = 0.18f;
            AssetDatabase.CreateAsset(data, ChispaDataPath);
            log.AppendLine("ChispaGris_Data creado");
        }
        data.visualPrefab = visual;
        EditorUtility.SetDirty(data);
        return data;
    }

    static IslandEnemySpawnConfig BuildSpawnConfig(NetworkObject prefab, System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<IslandEnemySpawnConfig>(SpawnConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<IslandEnemySpawnConfig>();
            AssetDatabase.CreateAsset(config, SpawnConfigPath);
            log.AppendLine("IslandEnemySpawnConfig creado");
        }
        config.enemyPrefab = prefab;
        EditorUtility.SetDirty(config);
        return config;
    }

    static NetworkObject BuildChispaPrefab(EnemyData data, GameObject visual, System.Text.StringBuilder log)
    {
        var root = new GameObject("ChispaGris");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();

            var brain = root.AddComponent<EnemyBrain>();
            SetRef(brain, "data", data);
            root.AddComponent<SwarmAttackBehaviour>();

            // Hurtbox para armas futuras (trigger: no frena a los jugadores; la línea de visión ignora triggers)
            var hurtbox = root.AddComponent<SphereCollider>();
            hurtbox.isTrigger = true;
            hurtbox.radius = data.hurtboxRadius;
            hurtbox.center = new Vector3(0f, data.bodyCenterHeight, 0f);

            root.AddComponent<NetworkPoolable>();

            var visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            visualInstance.name = "Visual";
            visualInstance.transform.SetParent(root.transform, false);

            var visualComponent = root.AddComponent<EnemyVisual>();
            SetRef(visualComponent, "animator", visualInstance.GetComponent<Animator>());

            var saved = PrefabUtility.SaveAsPrefabAsset(root, ChispaPrefabPath);
            log.AppendLine("ChispaGris.prefab guardado");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void SetupMar(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var config = AssetDatabase.LoadAssetAtPath<IslandEnemySpawnConfig>(SpawnConfigPath);
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == DirectorName);
        if (root == null)
        {
            root = new GameObject(DirectorName);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            log.AppendLine(DirectorName + " creado");
        }
        else
        {
            log.AppendLine(DirectorName + " ya existía: se actualiza");
        }
        if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
        var director = root.GetComponent<EnemyDirector>();
        if (director == null) director = root.AddComponent<EnemyDirector>();
        SetRef(director, "config", config);

        if (scene.GetRootGameObjects().All(r => r.name != "IslandField"))
            log.AppendLine("AVISO: falta IslandField en Mar: ejecutar IslandFieldBuilder");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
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
