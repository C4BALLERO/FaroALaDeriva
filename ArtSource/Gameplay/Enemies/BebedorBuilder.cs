// Faro a la Deriva - F4-07. Constructor del Bebedor de Luz (eco de la Zona 2 que roba combustible de la lámpara).
// Genera o actualiza en su sitio (conserva GUIDs; el tuning de los datos solo se escribe al crear el asset):
//   Assets/_Game/Data/Enemies/BebedorDeLuz_Data.asset   (EnemyData: vida, vuelo, tragos, botín = Aceite de Luz; en cada
//       ejecución se reasignan el prefab visual y el botín si faltan)
//   Assets/_Game/Prefabs/Enemies/BebedorDeLuz.prefab     (NetworkObject + NetworkTransform + EnemyBrain +
//       LightDrinkerBehaviour + EnemyVisual + LightDrinkerVisual + NetworkPoolable + hurtboxes trigger (cápsula vertical
//       del cuerpo y esfera de la cabeza); BebedorDeLuz_Visual (@personajes, F4-06) anidado como "Visual" sin tocarlo)
//   Assets/_Game/Data/Enemies/Waves/Oleada_Z2_N6..N10.asset: las tandas "hueco F4-07" reciben el prefab
//       (label "Bebedores de Luz"; hora, lado y cantidad se conservan). ZonesBuilder ya usa el prefab si existe.
// No abre ninguna escena ni toca otros prefabs. Orden: EnemyBuilder -> WaveBuilder -> ZonesBuilder -> este (después de
// ZonesBuilder da igual: los dos dejan el prefab en las oleadas). Después: Tools > Fusion > Rebuild Prefab Table
// (fuera de Play) y, con MPPM, MppmFusionDependencySync.Resend().
// Idempotente. Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Enemies/BebedorBuilder.cs" --entry "BebedorBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using Fusion;
using UnityEditor;
using UnityEngine;

public static class BebedorBuilder
{
    const string DataDir = "Assets/_Game/Data/Enemies";
    const string DataPath = DataDir + "/BebedorDeLuz_Data.asset";
    const string PrefabDir = "Assets/_Game/Prefabs/Enemies";
    const string VisualPath = PrefabDir + "/BebedorDeLuz_Visual.prefab";
    const string PrefabPath = PrefabDir + "/BebedorDeLuz.prefab";
    const string FullMaterialPath = "Assets/_Game/Art/Characters/BebedorDeLuz/Materials/Bebedor_Lleno.mat";
    const string OilItemPath = "Assets/_Game/Data/Items/AceiteDeLuz.asset";
    const string WaveDir = DataDir + "/Waves";
    const string MouthPath = "Model/Root/Body/Neck1/Neck2/Neck3/Head/Mouth";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var visual = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
        if (visual == null) return "ABORT: falta " + VisualPath + " (lo crea PersonajesZona2Setup de @personajes)";
        var full = AssetDatabase.LoadAssetAtPath<Material>(FullMaterialPath);
        if (full == null) log.AppendLine("AVISO: falta " + FullMaterialPath + ": la bolsa no cambiará a amarillo");

        var data = BuildData(visual, log);
        var prefab = BuildPrefab(data, visual, full, log);
        PatchWaves(prefab, log);
        AssetDatabase.SaveAssets();
        log.AppendLine("Hecho. Falta: Tools > Fusion > Rebuild Prefab Table (fuera de Play).");
        return log.ToString();
    }

    // Valores de F4-07 (ficha "Bebedor de Luz", notas para @ia). Solo se escriben al crear el asset.
    static EnemyData BuildData(GameObject visual, System.Text.StringBuilder log)
    {
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            data.displayName = "Bebedor de Luz";
            data.maxHealth = 40f;
            // Cuerpo: cápsula vertical de radio 0,3 y 1,6 m, centro a 0,9 m (ficha)
            data.bodyRadius = 0.3f;
            data.bodyCenterHeight = 0.9f;
            data.hurtboxRadius = 0.45f;
            data.chaseSpeed = 3f;
            data.patrolSpeed = 1.5f;
            data.acceleration = 10f;
            data.turnSpeed = 240f;
            // No busca jugadores (OwnsMovement): solo muerde al que se le pone delante mientras bebe
            data.detectionRadius = 0f;
            data.requireLineOfSight = false;
            data.attackRange = 1.5f;
            data.attackReach = 0.4f;
            data.attackDamage = 6f;
            data.attackImpactTime = 0.42f; // el mordisco del clip llega a 0,42 s
            data.attackDuration = 1f;
            data.attackCooldown = 2.5f;
            data.attackCooldownJitter = 0.5f;
            data.separationRadius = 0f;
            data.separationStrength = 0f;
            // Vuelo y robo (EnemyData: "Vuelo y robo de luz")
            data.flySpeed = 3f;
            data.flyHeight = 4f;
            data.orbitRadius = 8f;
            data.approachSectorDegrees = 35f;
            data.descendDistance = 3.5f;
            data.latchDistance = 0.6f;
            data.latchDuration = 0.5f;
            data.drinkMouthTarget = new Vector3(0f, 1.15f, 0.3f);
            data.drinkMouthOffset = new Vector3(0f, 1.16f, 1.23f);
            data.drinkSlots = 3;
            data.drinkSlotDegrees = 40f;
            data.sipInterval = 0.6f;
            data.fuelPerSip = 1f;
            data.fuelCapacity = 15f;
            data.stolenOilReturn = 0.75f;
            data.fleeSpeed = 2.5f;
            data.fleeDistance = 42f;
            data.detachPushSpeed = 2f;
            data.detachRecoverTime = 0.4f;
            data.stunSinkSpeed = 0.6f;
            // Golpes y muerte (Die dura 1,4 s)
            data.hitStaggerDuration = 0.25f;
            data.stunDuration = 2.5f;
            data.stunDurationScale = 1f;
            data.deathDuration = 1.4f;
            data.lootAmount = new Vector2Int(0, 1);
            data.hitFlashDuration = 0.2f;
            AssetDatabase.CreateAsset(data, DataPath);
            log.AppendLine("BebedorDeLuz_Data creado");
        }
        else
        {
            log.AppendLine("BebedorDeLuz_Data ya existía: se conserva el tuning");
        }
        data.visualPrefab = visual;
        if (data.lootItem == null) data.lootItem = AssetDatabase.LoadAssetAtPath<ItemData>(OilItemPath);
        if (data.lootItem == null) log.AppendLine("AVISO: falta " + OilItemPath + ": sin botín");
        EditorUtility.SetDirty(data);
        return data;
    }

    static NetworkObject BuildPrefab(EnemyData data, GameObject visual, Material full, System.Text.StringBuilder log)
    {
        var root = new GameObject("BebedorDeLuz");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();

            var brain = root.AddComponent<EnemyBrain>();
            SetRef(brain, "data", data);
            root.AddComponent<LightDrinkerBehaviour>();

            // Hurtboxes (trigger: no frenan a nadie; las armas usan LightDrinkerBehaviour.TryGetHurtSphere)
            var body = root.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.direction = 1;
            body.radius = 0.3f;
            body.height = 1.6f;
            body.center = new Vector3(0f, 0.9f, 0.1f);
            var head = root.AddComponent<SphereCollider>();
            head.isTrigger = true;
            head.radius = 0.25f;
            head.center = new Vector3(0f, 1.83f, 0.56f);

            root.AddComponent<NetworkPoolable>();

            var visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            visualInstance.name = "Visual";
            visualInstance.transform.SetParent(root.transform, false);

            var visualComponent = root.AddComponent<EnemyVisual>();
            SetRef(visualComponent, "animator", visualInstance.GetComponent<Animator>());

            var drinkerVisual = root.AddComponent<LightDrinkerVisual>();
            var mouth = visualInstance.transform.Find(MouthPath);
            if (mouth == null) log.AppendLine("AVISO: falta el hueso Mouth en el visual");
            drinkerVisual.EditorSetup(full, mouth);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("BebedorDeLuz.prefab guardado");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Rellena los huecos de F4-07 en las oleadas de la Zona 2 (y deja el label sin "hueco").
    static void PatchWaves(NetworkObject prefab, System.Text.StringBuilder log)
    {
        for (var night = 6; night <= 10; night++)
        {
            var path = $"{WaveDir}/Oleada_Z2_N{night}.asset";
            var wave = AssetDatabase.LoadAssetAtPath<WaveData>(path);
            if (wave == null)
            {
                log.AppendLine("AVISO: falta " + path + " (ZonesBuilder)");
                continue;
            }
            var patched = 0;
            foreach (var batch in wave.batches)
            {
                if (batch == null || batch.label == null || !batch.label.StartsWith("Bebedores de Luz")) continue;
                if (batch.groups == null) batch.groups = new List<WaveGroup>();
                if (batch.groups.Count == 0) batch.groups.Add(new WaveGroup { prefab = prefab, count = 2 });
                foreach (var group in batch.groups)
                {
                    if (group.prefab == null || group.prefab == prefab)
                    {
                        group.prefab = prefab;
                        patched += group.count;
                    }
                }
                batch.label = "Bebedores de Luz";
            }
            EditorUtility.SetDirty(wave);
            log.AppendLine($"Oleada_Z2_N{night}: {patched} Bebedores (total {wave.TotalCount} ecos)");
        }
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
