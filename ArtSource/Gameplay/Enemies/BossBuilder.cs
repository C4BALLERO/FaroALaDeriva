// Faro a la Deriva - F3-14. Constructor del Jefe 1, la Medusa Madre (prefab de red, datos y hueco de la noche 5).
// Genera o actualiza en su sitio (conserva GUIDs; el tuning de los datos solo se escribe al crear el asset):
//   Assets/_Game/Data/Enemies/MedusaMadre_Data.asset      (EnemyData: vida base, cuerpo, inmune al aturdido, muerte 3,2 s)
//   Assets/_Game/Data/Enemies/MedusaMadre_Jefe.asset      (BossData: fase 2 al 50 %, vida por jugador, botín, avisos)
//   Assets/_Game/Data/Enemies/MedusaMadre_Ataques.asset   (MedusaMadreData: ataques y fases; en cada ejecución se copian
//       los puntos del prefab visual (SlamTarget_{L,R}, BeamTarget, WeakPoint, SummonOrigin) y el prefab de las Chispas)
//   Assets/_Game/Prefabs/Enemies/MedusaMadre.prefab       (NetworkObject + NetworkTransform + EnemyBrain + BossPhases +
//       MedusaMadreBehaviour + EnemyVisual + MedusaMadreVisual + BossHud + NetworkPoolable + hurtboxes en la campana y el
//       núcleo; MedusaMadre_Visual anidado como "Visual")
//   Assets/_Game/Data/Enemies/Waves/Oleada_Z1_N5.asset: boss.prefab = MedusaMadre, boss.distance = 13,5 (hora: la que tenga).
// No abre ninguna escena. Orden: EnemyBuilder -> WaveBuilder -> este. Después: Tools > Fusion > Rebuild Prefab Table
// (fuera de Play) y, con MPPM, MppmFusionDependencySync.Resend().
// Idempotente. Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Enemies/BossBuilder.cs" --entry "BossBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using System.Linq;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Enemies.Bosses;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using Fusion;
using UnityEditor;
using UnityEngine;

public static class BossBuilder
{
    const string DataDir = "Assets/_Game/Data/Enemies";
    const string EnemyDataPath = DataDir + "/MedusaMadre_Data.asset";
    const string BossDataPath = DataDir + "/MedusaMadre_Jefe.asset";
    const string AttackDataPath = DataDir + "/MedusaMadre_Ataques.asset";
    const string DeckPath = DataDir + "/LighthouseDeckLayout.asset";
    const string Night5Path = DataDir + "/Waves/Oleada_Z1_N5.asset";
    const string PrefabDir = "Assets/_Game/Prefabs/Enemies";
    const string VisualPath = PrefabDir + "/MedusaMadre_Visual.prefab";
    const string PrefabPath = PrefabDir + "/MedusaMadre.prefab";
    const string NightChispaPath = PrefabDir + "/ChispaGris_Noche.prefab";
    const string Phase2MaterialPath = "Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre_Fase2.mat";
    const string OilPath = "Assets/_Game/Data/Items/AceiteDeLuz.asset";
    const string PearlPath = "Assets/_Game/Data/Items/PerlaDeBruma.asset";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var visual = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
        if (visual == null) return "ABORT: falta " + VisualPath + " (lo crea MedusaMadreBuilder de @personajes)";
        var chispa = AssetDatabase.LoadAssetAtPath<NetworkObject>(NightChispaPath);
        var deck = AssetDatabase.LoadAssetAtPath<LighthouseDeckLayout>(DeckPath);
        if (chispa == null || deck == null) return "ABORT: faltan ChispaGris_Noche o LighthouseDeckLayout (ejecuta WaveBuilder)";
        var phase2 = AssetDatabase.LoadAssetAtPath<Material>(Phase2MaterialPath);
        if (phase2 == null) return "ABORT: falta " + Phase2MaterialPath;

        var enemyData = BuildEnemyData(visual, log);
        var bossData = BuildBossData(log);
        var attacks = BuildAttackData(visual, chispa, log);
        AssetDatabase.SaveAssets();
        var prefab = BuildPrefab(enemyData, bossData, attacks, deck, visual, phase2, log);
        AssignNight5(prefab, log);
        AssetDatabase.SaveAssets();
        log.AppendLine("Hecho. Falta: Tools > Fusion > Rebuild Prefab Table (fuera de Play).");
        return log.ToString();
    }

    // Valores de la ficha "Medusa Madre" (Notas para @ia) y de F3-14. Solo se escriben al crear el asset.
    static EnemyData BuildEnemyData(GameObject visual, System.Text.StringBuilder log)
    {
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            data.displayName = "Medusa Madre";
            data.maxHealth = 1200f;
            data.bodyRadius = 4.2f;
            data.bodyCenterHeight = 7.5f;
            data.hurtboxRadius = 4.2f;
            data.chaseSpeed = 1.2f;
            data.patrolSpeed = 1.2f;
            data.turnSpeed = 90f;
            data.detectionRadius = 0f;
            data.requireLineOfSight = false;
            data.separationRadius = 0f;
            data.separationStrength = 0f;
            data.attackDamage = 25f;
            data.attackImpactTime = 1f;
            data.attackDuration = 2.2f;
            data.attackCooldown = 2.2f;
            data.attackCooldownJitter = 0f;
            data.hitStaggerDuration = 0f;
            data.stunDuration = 0f;
            data.stunDurationScale = 0f;     // inmune al aturdido (linterna, haz, armas)
            data.hitReactMinDamage = 10f;    // los pulsos del haz y del núcleo no animan Hit
            data.deathDuration = 3.2f;       // clip Die
            data.hitFlashDuration = 0.2f;
            data.animatorSpeedDamping = 0.25f;
            data.lootItem = null;            // botín propio: BossData.loot a todos los jugadores
            AssetDatabase.CreateAsset(data, EnemyDataPath);
            log.AppendLine("MedusaMadre_Data creado");
        }
        data.visualPrefab = visual;
        EditorUtility.SetDirty(data);
        return data;
    }

    static BossData BuildBossData(System.Text.StringBuilder log)
    {
        var data = AssetDatabase.LoadAssetAtPath<BossData>(BossDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BossData>();
            data.basePlayers = 2;
            data.extraHealthPerPlayer = 0.35f;
            data.phaseThresholds = new List<float> { 0.5f };
            data.phaseChangeDuration = 2.6f;   // clip PhaseChange
            data.loot = new List<BossLoot>
            {
                new BossLoot { item = AssetDatabase.LoadAssetAtPath<ItemData>(OilPath), amount = 3 },
                new BossLoot { item = AssetDatabase.LoadAssetAtPath<ItemData>(PearlPath), amount = 1 },
            };
            AssetDatabase.CreateAsset(data, BossDataPath);
            log.AppendLine("MedusaMadre_Jefe creado");
        }
        return data;
    }

    static MedusaMadreData BuildAttackData(GameObject visual, NetworkObject chispa, System.Text.StringBuilder log)
    {
        var data = AssetDatabase.LoadAssetAtPath<MedusaMadreData>(AttackDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<MedusaMadreData>();
            AssetDatabase.CreateAsset(data, AttackDataPath);
            log.AppendLine("MedusaMadre_Ataques creado");
        }
        // Puntos en reposo del prefab visual (espacio de su raíz)
        var root = visual.transform;
        data.slamOffsetLeft = Point(root, "SlamTarget_L", data.slamOffsetLeft, log);
        data.slamOffsetRight = Point(root, "SlamTarget_R", data.slamOffsetRight, log);
        data.bellOffset = Point(root, "BeamTarget", data.bellOffset, log);
        data.weakPointOffset = Point(root, "WeakPoint", data.weakPointOffset, log);
        data.summonOffset = Point(root, "SummonOrigin", data.summonOffset, log);
        data.summonPrefab = chispa;
        EditorUtility.SetDirty(data);
        return data;
    }

    static Vector3 Point(Transform root, string name, Vector3 fallback, System.Text.StringBuilder log)
    {
        var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
        if (t == null)
        {
            log.AppendLine("AVISO: no encuentro " + name + " en el prefab visual");
            return fallback;
        }
        var p = root.InverseTransformPoint(t.position);
        log.AppendLine($"{name} = ({p.x:F2}, {p.y:F2}, {p.z:F2})");
        return p;
    }

    static NetworkObject BuildPrefab(EnemyData data, BossData bossData, MedusaMadreData attacks, LighthouseDeckLayout deck,
        GameObject visual, Material phase2, System.Text.StringBuilder log)
    {
        var root = new GameObject("MedusaMadre");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            var brain = root.AddComponent<EnemyBrain>();
            SetRef(brain, "data", data);
            var phases = root.AddComponent<BossPhases>();
            SetRef(phases, "data", bossData);
            var behaviour = root.AddComponent<MedusaMadreBehaviour>();
            SetRef(behaviour, "medusa", attacks);
            SetRef(behaviour, "deck", deck);
            root.AddComponent<NetworkPoolable>();

            // Hurtboxes (triggers, para armas futuras con raycast): campana y núcleo. La lógica usa MedusaMadreData.
            AddHurtbox(root.transform, "Hurtbox_Bell", attacks.bellOffset, attacks.bellRadius);
            AddHurtbox(root.transform, "Hurtbox_Core", attacks.weakPointOffset, attacks.weakPointRadius);

            var visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            visualInstance.name = "Visual";
            visualInstance.transform.SetParent(root.transform, false);
            var enemyVisual = root.AddComponent<EnemyVisual>();
            SetRef(enemyVisual, "animator", visualInstance.GetComponent<Animator>());
            var medusaVisual = root.AddComponent<MedusaMadreVisual>();
            SetRef(medusaVisual, "phase2Material", phase2);
            root.AddComponent<BossHud>();

            var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("MedusaMadre.prefab guardado");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void AddHurtbox(Transform parent, string name, Vector3 center, float radius)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        var sphere = go.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = radius;
    }

    static void AssignNight5(NetworkObject prefab, System.Text.StringBuilder log)
    {
        var night5 = AssetDatabase.LoadAssetAtPath<WaveData>(Night5Path);
        if (night5 == null)
        {
            log.AppendLine("AVISO: falta " + Night5Path + " (ejecuta WaveBuilder)");
            return;
        }
        night5.boss.enabled = true;
        night5.boss.prefab = prefab;
        if (night5.boss.distance <= 0f) night5.boss.distance = 13.5f;
        EditorUtility.SetDirty(night5);
        log.AppendLine($"Oleada_Z1_N5.boss = {prefab.name} a los {night5.boss.time:0} s, {night5.boss.distance:0.0} m");
    }

    // SerializedObject puede rechazar un asset recién creado: si no queda puesto, se asigna por reflexión.
    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var property = so.FindProperty(field);
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (value != null && new SerializedObject(target).FindProperty(field).objectReferenceValue == null)
        {
            var info = target.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public
                                                         | System.Reflection.BindingFlags.Instance);
            info?.SetValue(target, value);
            EditorUtility.SetDirty(target);
        }
    }
}
