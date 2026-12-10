#if UNITY_EDITOR
using System.Collections.Generic;
using FaroALaDeriva.Enemies.Bosses;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Items;
using UnityEditor;
using UnityEngine;

namespace FaroALaDeriva.Editors.Builders
{
    // F4-11: ensambla el Jefe 2 Capitán de Niebla desde el Editor de Unity.
    // Menú: Faro a la Deriva / Builders / Capitán de Niebla (F4-11)
    //   - Crea BossData.asset, EnemyData.asset y CapitanNieblaData.asset (si faltan)
    //   - Ensambla Prefabs/Enemies/CapitanDeNiebla.prefab (NetworkObject + NetworkTransform +
    //     EnemyBrain + BossPhases + CapitanNieblaBehaviour + CapitanNieblaVisual)
    //   - Asigna el prefab en Oleada_Z2_N10.boss (noche 10, Zona 2)
    // Después: Tools > Fusion > Rebuild Prefab Table (fuera de Play).
    public static class CapitanNieblaBuilder
    {
        const string DataDir = "Assets/_Game/Data/Enemies";
        const string WeaponsDataDir = "Assets/_Game/Data/Weapons";
        const string PrefabDir = "Assets/_Game/Prefabs/Enemies";
        const string WavesDir = "Assets/_Game/Data/Enemies/Waves";
        const string VisualPath = PrefabDir + "/CapitanDeNiebla_Visual.prefab";
        const string BossDataPath = DataDir + "/CapitanNiebla_BossData.asset";
        const string EnemyDataPath = DataDir + "/CapitanNiebla_EnemyData.asset";
        const string CapitanDataPath = WeaponsDataDir + "/CapitanNiebla_Data.asset";
        const string NetPrefabPath = PrefabDir + "/CapitanDeNiebla.prefab";
        const string WaveN10Path = WavesDir + "/Oleada_Z2_N10.asset";

        [MenuItem("Faro a la Deriva/Builders/Capitán de Niebla (F4-11)")]
        public static void Run()
        {
            EnsureFolder(DataDir);
            EnsureFolder(WeaponsDataDir);
            EnsureFolder(PrefabDir);

            var log = new System.Text.StringBuilder();

            // 1. BossData
            var bossData = AssetDatabase.LoadAssetAtPath<BossData>(BossDataPath);
            if (bossData == null)
            {
                bossData = ScriptableObject.CreateInstance<BossData>();
                bossData.basePlayers = 2;
                bossData.extraHealthPerPlayer = 0.35f;
                bossData.phaseThresholds = new List<float> { 0.5f };
                bossData.phaseChangeDuration = 2.6f;
                // Botín configurar desde el Inspector: 3 Aceite de Luz + 1 Perla de Bruma
                bossData.emergeNotice = "El Capitán de Niebla emerge de la Bruma";
                bossData.phaseNotices = new List<string> { "El Capitán de Niebla se enfurece" };
                bossData.defeatedNotice = "¡El Capitán de Niebla se disuelve en la Bruma!";
                bossData.retreatNotice = "El Capitán de Niebla se retira con el alba";
                AssetDatabase.CreateAsset(bossData, BossDataPath);
                log.AppendLine("Creado " + BossDataPath);
            }
            else
            {
                log.AppendLine("Ya existe " + BossDataPath);
            }

            // 2. CapitanNieblaData
            var capData = AssetDatabase.LoadAssetAtPath<CapitanNieblaData>(CapitanDataPath);
            if (capData == null)
            {
                capData = ScriptableObject.CreateInstance<CapitanNieblaData>();
                AssetDatabase.CreateAsset(capData, CapitanDataPath);
                log.AppendLine("Creado " + CapitanDataPath);
            }
            else
            {
                log.AppendLine("Ya existe " + CapitanDataPath);
            }

            // 3. EnemyData
            var enemyData = AssetDatabase.LoadAssetAtPath<FaroALaDeriva.Enemies.EnemyData>(EnemyDataPath);
            if (enemyData == null)
            {
                enemyData = ScriptableObject.CreateInstance<FaroALaDeriva.Enemies.EnemyData>();
                enemyData.displayName = "Capitán de Niebla";
                enemyData.maxHealth = 900f;
                enemyData.bodyRadius = 0.6f;
                enemyData.bodyCenterHeight = 0.6f;
                enemyData.hurtboxRadius = 0.7f;
                enemyData.chaseSpeed = 2.5f;
                enemyData.patrolSpeed = 1f;
                enemyData.attackRange = 2.2f;
                enemyData.attackReach = 0.5f;
                enemyData.attackDamage = 30f;
                enemyData.attackImpactTime = 0.88f;
                enemyData.attackDuration = 1.6f;
                enemyData.attackCooldown = 3f;
                enemyData.attackCooldownJitter = 0.5f;
                enemyData.knockbackScale = 0.3f;
                enemyData.stunDuration = 2f;
                enemyData.stunDurationScale = 0f;
                enemyData.deathDuration = 1.5f;
                enemyData.lootItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Game/Data/Items/AceiteDeLuz.asset");
                enemyData.lootAmount = new Vector2Int(3, 3);
                enemyData.hitFlashDuration = 0.18f;
                enemyData.animatorSpeedDamping = 0.08f;
                enemyData.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
                AssetDatabase.CreateAsset(enemyData, EnemyDataPath);
                log.AppendLine("Creado " + EnemyDataPath);
            }
            else
            {
                log.AppendLine("Ya existe " + EnemyDataPath);
            }

            // 4. Prefab de red (construir en escena y guardar como asset)
            var visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
            if (visualPrefab == null)
            {
                Debug.LogError("[F4-11] Falta " + VisualPath);
                return;
            }

            // Limpiar prefab existente si lo hay
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(NetPrefabPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(NetPrefabPath);
            }

            var go = new GameObject("CapitanDeNiebla");
            go.AddComponent<Fusion.NetworkObject>();
            go.AddComponent<Fusion.NetworkTransform>();

            var brain = go.AddComponent<FaroALaDeriva.Enemies.EnemyBrain>();
            SetSerialized(brain, "data", enemyData);

            var phases = go.AddComponent<BossPhases>();
            SetSerialized(phases, "data", bossData);

            var behaviour = go.AddComponent<CapitanNieblaBehaviour>();
            SetSerialized(behaviour, "capitan", capData);
            SetSerialized(behaviour, "deck", AssetDatabase.LoadAssetAtPath<FaroALaDeriva.Enemies.LighthouseDeckLayout>(
                "Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset"));

            var visual = go.AddComponent<CapitanNieblaVisual>();
            SetSerialized(visual, "phase2Material", AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Game/Art/Enemies/M_CapitanNiebla_Fase2.mat"));

            // Anidar el visual como hijo "Visual"
            var visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab);
            visualInstance.name = "Visual";
            visualInstance.transform.SetParent(go.transform, false);
            PrefabUtility.UnpackPrefabInstance(visualInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var saved = PrefabUtility.SaveAsPrefabAsset(go, NetPrefabPath);
            Object.DestroyImmediate(go);
            log.AppendLine("Creado " + NetPrefabPath);

            // 5. Asignar en Oleada_Z2_N10.boss
            var wave = AssetDatabase.LoadAssetAtPath<WaveData>(WaveN10Path);
            if (wave != null)
            {
                var waveSo = new SerializedObject(wave);
                var bossProp = waveSo.FindProperty("boss");
                if (bossProp != null)
                {
                    var prefabProp = bossProp.FindPropertyRelative("prefab");
                    var enabledProp = bossProp.FindPropertyRelative("enabled");
                    var timeProp = bossProp.FindPropertyRelative("time");
                    var sideProp = bossProp.FindPropertyRelative("side");
                    var distanceProp = bossProp.FindPropertyRelative("distance");
                    if (prefabProp != null) prefabProp.objectReferenceValue = saved;
                    if (enabledProp != null) enabledProp.boolValue = true;
                    if (timeProp != null) timeProp.floatValue = 150f;
                    if (sideProp != null) sideProp.intValue = 0;
                    if (distanceProp != null) distanceProp.floatValue = 14f;
                    waveSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(wave);
                    log.AppendLine("Jefe asignado en " + WaveN10Path);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
            Debug.Log("[F4-11] Hecho. Ahora ejecuta Tools > Fusion > Rebuild Prefab Table (fuera de Play).");
        }

        static void SetSerialized(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
            }
        }
    }
}
#endif
