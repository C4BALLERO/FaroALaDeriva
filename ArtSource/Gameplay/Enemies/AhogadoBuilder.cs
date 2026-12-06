// Faro a la Deriva - F4-08. Constructor del Ahogado (eco de la Zona 2 que sale del agua junto al faro, se iza a la
// cubierta y golpea en área a los guardafaros o, si no hay nadie, a la torre).
// Genera o actualiza en su sitio (conserva GUIDs; el tuning de los datos solo se escribe al crear el asset):
//   Assets/_Game/Data/Enemies/Ahogado_Data.asset   (EnemyData: vida, lentitud, golpe de área, salida del agua, botín =
//       Aceite de Luz; en cada ejecución se reasignan el prefab visual y el botín si faltan)
//   Assets/_Game/Prefabs/Enemies/Ahogado.prefab     (NetworkObject + NetworkTransform + EnemyBrain + AhogadoBehaviour
//       (con LighthouseDeckLayout) + EnemyVisual + AhogadoVisual + NetworkPoolable + hurtbox trigger (cápsula vertical
//       de la ficha); Ahogado_Visual (@personajes, F4-06/RH-06) anidado como "Visual" sin tocarlo)
//   Assets/_Game/Data/Enemies/Waves/Oleada_Z2_N6..N10.asset: las tandas "Ahogados (hueco F4-08)" reciben el prefab
//       (label "Ahogados"; hora, lado y cantidad se conservan). ZonesBuilder ya usa el prefab si existe.
// No abre ninguna escena ni toca otros prefabs. Orden: EnemyBuilder -> WaveBuilder -> ZonesBuilder -> BebedorBuilder ->
// este (después de ZonesBuilder da igual: los dos dejan el prefab en las oleadas). Después: Tools > Fusion > Rebuild
// Prefab Table (fuera de Play; Run lo intenta si no está en Play) y, con MPPM, MppmFusionDependencySync.Resend().
// Idempotente. Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Enemies/AhogadoBuilder.cs" --entry "AhogadoBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using Fusion;
using UnityEditor;
using UnityEngine;

public static class AhogadoBuilder
{
    const string DataDir = "Assets/_Game/Data/Enemies";
    const string DataPath = DataDir + "/Ahogado_Data.asset";
    const string DeckPath = DataDir + "/LighthouseDeckLayout.asset";
    const string PrefabDir = "Assets/_Game/Prefabs/Enemies";
    const string VisualPath = PrefabDir + "/Ahogado_Visual.prefab";
    const string PrefabPath = PrefabDir + "/Ahogado.prefab";
    const string OilItemPath = "Assets/_Game/Data/Items/AceiteDeLuz.asset";
    const string WaveDir = DataDir + "/Waves";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var visual = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
        if (visual == null) return "ABORT: falta " + VisualPath + " (lo crea PersonajesZona2Setup de @personajes)";
        var deck = AssetDatabase.LoadAssetAtPath<LighthouseDeckLayout>(DeckPath);
        if (deck == null) return "ABORT: falta " + DeckPath + " (WaveBuilder)";

        var data = BuildData(visual, log);
        var prefab = BuildPrefab(data, visual, deck, log);
        PatchWaves(prefab, log);
        AssetDatabase.SaveAssets();
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            var rebuilt = EditorApplication.ExecuteMenuItem("Tools/Fusion/Rebuild Prefab Table");
            log.AppendLine(rebuilt ? "Tabla de prefabs de Fusion reconstruida" : "AVISO: no se pudo ejecutar Tools/Fusion/Rebuild Prefab Table");
        }
        else
        {
            log.AppendLine("AVISO: en Play. Falta Tools > Fusion > Rebuild Prefab Table (fuera de Play).");
        }
        log.AppendLine("Hecho.");
        return log.ToString();
    }

    // Valores de F4-08 (ficha "Ahogado", notas para @ia). Solo se escriben al crear el asset.
    static EnemyData BuildData(GameObject visual, System.Text.StringBuilder log)
    {
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            data.displayName = "Ahogado";
            // Resistente: 8 golpes de espada (20), 14 de remo (12); la mitad dentro del haz
            data.maxHealth = 160f;
            // Cuerpo: cápsula de radio 0,5 y 2,2 m, centro a 1,1 m (ficha); en la cubierta ocupa radio 0,55
            data.bodyRadius = 0.55f;
            data.bodyCenterHeight = 1.1f;
            data.hurtboxRadius = 0.7f;
            // Lento: ~1 m/s (blend tree de 0,4 a 2 m/s)
            data.chaseSpeed = 1f;
            data.patrolSpeed = 0.9f;
            data.acceleration = 4f;
            data.turnSpeed = 120f;
            data.repathInterval = 0.25f;
            // Busca guardafaros solo sobre la cubierta (toda cabe en 12 m)
            data.detectionRadius = 12f;
            data.loseTargetRadius = 14f;
            data.requireLineOfSight = false;
            data.senseInterval = 0.25f;
            // Golpe de área: alcance 1,5 m desde el pivote, el golpe del clip llega a 0,78 s; cadencia >= 1,6 s
            data.attackRange = 1.6f;
            data.attackReach = 0.5f;
            data.attackDamage = 20f;
            data.attackImpactTime = 0.78f;
            data.attackDuration = 1.4f;
            data.attackCooldown = 2.6f;
            data.attackCooldownJitter = 0.4f;
            data.attackArcDegrees = 120f;
            data.structureDamage = 3f;
            data.structureStandoff = 0.4f;
            data.groupMaxSimultaneousAttackers = 4;
            data.separationRadius = 1.4f;
            data.separationStrength = 1.5f;
            // Salida del agua (clip Emerge de 2,4 s; collider a mitad del clip) e izado por el borde
            data.emergeDuration = 2.4f;
            data.emergeVulnerableAfter = 1.2f;
            data.emergeHullGap = 1f;
            data.emergeDepth = 0.9f;
            data.emergeSpacingDegrees = 25f;
            data.deckLeapDuration = 1.4f;
            data.deckLeapApex = 2.7f;
            // Resistente: no se frena al recibir golpes, casi no lo empujan, el aturdido le dura la mitad
            data.hitStaggerDuration = 0f;
            data.knockbackScale = 0.15f;
            data.stunDuration = 2f;
            data.stunDurationScale = 0.5f;
            data.hitReactMinDamage = 0f;
            // Die dura 2 s (la disolución la hace el material)
            data.deathDuration = 2f;
            data.lootAmount = new Vector2Int(3, 5);
            data.hitFlashDuration = 0.2f;
            data.animatorSpeedDamping = 0.15f;
            AssetDatabase.CreateAsset(data, DataPath);
            log.AppendLine("Ahogado_Data creado");
        }
        else
        {
            log.AppendLine("Ahogado_Data ya existía: se conserva el tuning");
        }
        data.visualPrefab = visual;
        if (data.lootItem == null) data.lootItem = AssetDatabase.LoadAssetAtPath<ItemData>(OilItemPath);
        if (data.lootItem == null) log.AppendLine("AVISO: falta " + OilItemPath + ": sin botín");
        EditorUtility.SetDirty(data);
        return data;
    }

    static NetworkObject BuildPrefab(EnemyData data, GameObject visual, LighthouseDeckLayout deck, System.Text.StringBuilder log)
    {
        var root = new GameObject("Ahogado");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();

            var brain = root.AddComponent<EnemyBrain>();
            SetRef(brain, "data", data);
            var behaviour = root.AddComponent<AhogadoBehaviour>();
            SetRef(behaviour, "deck", deck);

            // Hurtbox (trigger: no frena a nadie; las armas usan la esfera de EnemyData.hurtboxRadius)
            var body = root.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.direction = 1;
            body.radius = 0.5f;
            body.height = 2.2f;
            body.center = new Vector3(0f, 1.1f, 0.1f);

            root.AddComponent<NetworkPoolable>();

            var visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            visualInstance.name = "Visual";
            visualInstance.transform.SetParent(root.transform, false);

            var visualComponent = root.AddComponent<EnemyVisual>();
            SetRef(visualComponent, "animator", visualInstance.GetComponent<Animator>());
            root.AddComponent<AhogadoVisual>();

            var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("Ahogado.prefab guardado");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Rellena los huecos de F4-08 en las oleadas de la Zona 2 (y deja el label sin "hueco").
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
                if (batch == null || batch.label == null || !batch.label.StartsWith("Ahogados")) continue;
                if (batch.groups == null) batch.groups = new List<WaveGroup>();
                if (batch.groups.Count == 0) batch.groups.Add(new WaveGroup { prefab = prefab, count = 1 });
                foreach (var group in batch.groups)
                {
                    if (group.prefab == null || group.prefab == prefab)
                    {
                        group.prefab = prefab;
                        patched += group.count;
                    }
                }
                batch.label = "Ahogados";
            }
            EditorUtility.SetDirty(wave);
            log.AppendLine($"Oleada_Z2_N{night}: {patched} Ahogados (total {wave.TotalCount} ecos)");
        }
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
