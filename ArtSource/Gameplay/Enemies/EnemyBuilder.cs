// Faro a la Deriva - F3-03 / F3-04 / F3-05. Constructor de los ecos de red y de su montaje en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs y, si ya existen, el tuning de los datos):
//   Assets/_Game/Data/Enemies/ChispaGris_Data.asset          (EnemyData de la Chispa Gris; se reasigna su prefab visual)
//   Assets/_Game/Data/Enemies/Trepador_Data.asset            (EnemyData del Trepador, F3-05; se reasigna su prefab visual y botín)
//   Assets/_Game/Data/Enemies/IslandEnemySpawnConfig.asset   (grupos por isla, límite de 40, NavMesh, Trepador de
//       depuración; se reasignan los prefabs). Las oleadas nocturnas (F3-06) las monta WaveBuilder.cs, después de este.
//   Assets/_Game/Prefabs/Enemies/ChispaGris.prefab           (NetworkObject + NetworkTransform + EnemyBrain +
//       SwarmAttackBehaviour + EnemyVisual + NetworkPoolable + hurtbox trigger; ChispaGris_Visual anidado como hijo "Visual").
//       Fusion lo etiqueta FusionPrefab y lo añade a su tabla de prefabs.
//   Assets/_Game/Prefabs/Enemies/Trepador.prefab             (igual, con TrepadorBehaviour y hurtbox en cápsula horizontal;
//       Trepador_Visual anidado como "Visual").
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
    const string TrepadorDataPath = DataDir + "/Trepador_Data.asset";
    const string TrepadorVisualPath = PrefabDir + "/Trepador_Visual.prefab";
    const string TrepadorPrefabPath = PrefabDir + "/Trepador.prefab";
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

        var trepadorVisual = AssetDatabase.LoadAssetAtPath<GameObject>(TrepadorVisualPath);
        if (trepadorVisual == null) return "ABORT: falta " + TrepadorVisualPath + " (lo crea TrepadorBuilder de @personajes)";

        var data = BuildChispaData(visual, log);
        var prefab = BuildChispaPrefab(data, visual, log);
        var trepadorData = BuildTrepadorData(trepadorVisual, data, log);
        var trepadorPrefab = BuildTrepadorPrefab(trepadorData, trepadorVisual, log);
        var config = BuildSpawnConfig(prefab, trepadorPrefab, log);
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

    // Valores de la ficha "Trepador" (Notas para @ia) y de F3-05. Solo se escriben al crear el asset.
    static EnemyData BuildTrepadorData(GameObject visual, EnemyData chispa, System.Text.StringBuilder log)
    {
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(TrepadorDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            data.displayName = "Trepador";
            data.maxHealth = 55f;
            data.bodyRadius = 0.2f;
            data.bodyCenterHeight = 0.3f;
            data.hurtboxRadius = 0.4f;
            data.chaseSpeed = 2.5f;
            data.patrolSpeed = 1.5f;
            data.turnSpeed = 360f;
            // Ignora a los jugadores: sin detección
            data.detectionRadius = 0f;
            data.requireLineOfSight = false;
            data.separationRadius = 0f;
            data.separationStrength = 0f;
            // Ataque a la estructura: 2 de integridad cada 1,5 s (impacto de las garras a los 0,32 s del clip de 0,6 s)
            data.attackRange = 1.2f;
            data.attackDamage = 2f;
            data.attackImpactTime = 0.32f;
            data.attackDuration = 0.6f;
            data.attackCooldown = 1.5f;
            data.attackCooldownJitter = 0f;
            data.swimSpeed = 2f;
            data.climbSpeed = 1.5f;
            data.swimDepth = 0.3f;
            data.grabDistance = 0.5f;
            data.grabDuration = 0.35f;
            data.wallAttackHeight = 1.8f;
            data.wallProbeHeight = 0.5f;
            data.wallFallbackRadius = 6.5f;
            data.wallSpacingDegrees = 12f;
            data.fallOnStun = true;
            data.fallOutwardSpeed = 1.5f;
            data.climbNoticeCooldown = 15f;
            data.hitStaggerDuration = 0.25f;
            data.stunDuration = 2.5f;
            data.deathDuration = 1f;
            data.lootAmount = new Vector2Int(2, 3);
            data.hitFlashDuration = 0.18f;
            AssetDatabase.CreateAsset(data, TrepadorDataPath);
            log.AppendLine("Trepador_Data creado");
        }
        data.visualPrefab = visual;
        // Mismo botín que la Chispa (Aceite de Luz) si aún no tiene
        if (data.lootItem == null && chispa != null) data.lootItem = chispa.lootItem;
        EditorUtility.SetDirty(data);
        return data;
    }

    static NetworkObject BuildTrepadorPrefab(EnemyData data, GameObject visual, System.Text.StringBuilder log)
    {
        var root = new GameObject("Trepador");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();

            var brain = root.AddComponent<EnemyBrain>();
            SetRef(brain, "data", data);
            root.AddComponent<TrepadorBehaviour>();

            // Hurtbox para armas futuras: cápsula horizontal a lo largo del cuerpo (eje Z de la raíz), trigger
            var hurtbox = root.AddComponent<CapsuleCollider>();
            hurtbox.isTrigger = true;
            hurtbox.direction = 2;
            hurtbox.radius = 0.3f;
            hurtbox.height = 1.4f;
            hurtbox.center = new Vector3(0f, 0.4f, 0f);

            root.AddComponent<NetworkPoolable>();

            var visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            visualInstance.name = "Visual";
            visualInstance.transform.SetParent(root.transform, false);

            var visualComponent = root.AddComponent<EnemyVisual>();
            SetRef(visualComponent, "animator", visualInstance.GetComponent<Animator>());

            var saved = PrefabUtility.SaveAsPrefabAsset(root, TrepadorPrefabPath);
            log.AppendLine("Trepador.prefab guardado");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static IslandEnemySpawnConfig BuildSpawnConfig(NetworkObject prefab, NetworkObject climberPrefab, System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<IslandEnemySpawnConfig>(SpawnConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<IslandEnemySpawnConfig>();
            AssetDatabase.CreateAsset(config, SpawnConfigPath);
            log.AppendLine("IslandEnemySpawnConfig creado");
        }
        config.enemyPrefab = prefab;
        config.climberPrefab = climberPrefab;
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
