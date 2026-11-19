// Faro a la Deriva - F3-06. Constructor de las oleadas nocturnas y de su montaje en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs; los datos de diseño solo se escriben al crear el asset):
//   Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset      (geometría de la cubierta para las Chispas de noche)
//   Assets/_Game/Prefabs/Enemies/ChispaGris_Noche.prefab      (NetworkObject + NetworkTransform + EnemyBrain con
//       ChispaGris_Data + DeckRaiderBehaviour + EnemyVisual + NetworkPoolable + hurtbox; ChispaGris_Visual como "Visual")
//   Assets/_Game/Data/Enemies/Waves/Oleada_Z1_N1..N5.asset    (WaveData de la Zona 1)
//   Assets/_Game/Data/Enemies/Waves/WaveSchedule.asset        (calendario y reglas del spawner)
//   ChispaGris_Data.swimSpeed: 2 -> 3,5 (solo si sigue en el valor por defecto; las Chispas de isla no nadan)
//   Assets/_Game/Scenes/Mar.unity: NightWaveDirector en el objeto EnemyDirector, con el WaveSchedule.
// Requiere haber ejecutado antes EnemyBuilder (ChispaGris.prefab, Trepador.prefab, EnemyDirector en Mar).
// Idempotente. Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Enemies/WaveBuilder.cs" --entry "WaveBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.
// Efecto secundario conocido al abrir Mar: los materiales M_Lampara_*.mat pierden _EMISSION (descartar con git checkout).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Network;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WaveBuilder
{
    const string DataDir = "Assets/_Game/Data/Enemies";
    const string WavesDir = DataDir + "/Waves";
    const string DeckPath = DataDir + "/LighthouseDeckLayout.asset";
    const string ChispaDataPath = DataDir + "/ChispaGris_Data.asset";
    const string PrefabDir = "Assets/_Game/Prefabs/Enemies";
    const string ChispaVisualPath = PrefabDir + "/ChispaGris_Visual.prefab";
    const string NightChispaPath = PrefabDir + "/ChispaGris_Noche.prefab";
    const string TrepadorPrefabPath = PrefabDir + "/Trepador.prefab";
    const string SchedulePath = WavesDir + "/WaveSchedule.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string DirectorName = "EnemyDirector";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";
        EnsureFolder(WavesDir);

        var chispaData = AssetDatabase.LoadAssetAtPath<EnemyData>(ChispaDataPath);
        var visual = AssetDatabase.LoadAssetAtPath<GameObject>(ChispaVisualPath);
        var trepador = AssetDatabase.LoadAssetAtPath<NetworkObject>(TrepadorPrefabPath);
        if (chispaData == null || visual == null || trepador == null)
            return "ABORT: faltan ChispaGris_Data, ChispaGris_Visual o Trepador.prefab (ejecuta EnemyBuilder)";

        if (Mathf.Approximately(chispaData.swimSpeed, 2f))
        {
            chispaData.swimSpeed = 3.5f;
            EditorUtility.SetDirty(chispaData);
            log.AppendLine("ChispaGris_Data.swimSpeed = 3,5");
        }

        var deck = BuildDeckLayout(log);
        var chispa = BuildNightChispa(chispaData, visual, deck, log);
        var schedule = BuildWaves(chispa, trepador, log);
        AssetDatabase.SaveAssets();

        SetupMar(schedule, log);
        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    // Valores de LighthouseBuilder (cubierta, borde, barrera, torre, rampa), LampBuilder, CraftingBuilder y StorageBuilder.
    static LighthouseDeckLayout BuildDeckLayout(System.Text.StringBuilder log)
    {
        var deck = AssetDatabase.LoadAssetAtPath<LighthouseDeckLayout>(DeckPath);
        if (deck != null) return deck;
        deck = ScriptableObject.CreateInstance<LighthouseDeckLayout>();
        deck.deckHeight = 1.2f;
        deck.hullApothem = 6.5f;
        deck.walkApothem = 5.75f;   // barrera interior a 6,1 m menos 0,35
        deck.railTop = 2.2f;
        deck.rampBearing = 135f;
        deck.rampHalfAngle = 14f;
        deck.obstacles = new List<DeckObstacle>
        {
            // Torre octogonal de apotema 2,6: círculo circunscrito 2,81
            new DeckObstacle { name = "Torre", bearing = 0f, distance = 0f, radius = 2.82f },
            // Lámpara pegada a la torre a 45°: base 0,9 x 0,6, centro a 2,6 + 0,02 + 0,3
            new DeckObstacle { name = "Lampara", bearing = 45f, distance = 2.92f, radius = 0.55f },
            // Mesa de trabajo a 225°, 5,4 m: 1,8 x 0,8
            new DeckObstacle { name = "Mesa", bearing = 225f, distance = 5.4f, radius = 1f },
            // Cofre a 315°, 5,55 m: 1,1 x 0,62
            new DeckObstacle { name = "Cofre", bearing = 315f, distance = 5.55f, radius = 0.65f },
        };
        AssetDatabase.CreateAsset(deck, DeckPath);
        log.AppendLine("LighthouseDeckLayout creado");
        return deck;
    }

    static NetworkObject BuildNightChispa(EnemyData data, GameObject visual, LighthouseDeckLayout deck, System.Text.StringBuilder log)
    {
        var root = new GameObject("ChispaGris_Noche");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            var brain = root.AddComponent<EnemyBrain>();
            SetRef(brain, "data", data);
            var raider = root.AddComponent<DeckRaiderBehaviour>();
            SetRef(raider, "deck", deck);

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

            var saved = PrefabUtility.SaveAsPrefabAsset(root, NightChispaPath);
            log.AppendLine("ChispaGris_Noche.prefab guardado");
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------- Oleadas de la Zona 1 (propuesta F3-06; balance final en F5-11) ----------

    static WaveSchedule BuildWaves(NetworkObject chispa, NetworkObject trepador, System.Text.StringBuilder log)
    {
        var nights = new List<WaveData>
        {
            Night(1, "La Bruma tantea el faro", log,
                Batch("Primeras chispas", 15f, WaveSide.Random, G(chispa, 3)),
                Batch("Por el otro lado", 75f, WaveSide.OppositeOfPrevious, G(chispa, 3)),
                Batch("Primer Trepador", 135f, WaveSide.Random, G(trepador, 1))),
            Night(2, "Los ecos vuelven, y son más", log,
                Batch("Enjambre", 15f, WaveSide.Random, G(chispa, 4)),
                Batch("Trepador", 70f, WaveSide.Random, G(trepador, 1)),
                Batch("Contraataque", 110f, WaveSide.OppositeOfPrevious, G(chispa, 4)),
                Batch("Trepador", 170f, WaveSide.Random, G(trepador, 1))),
            Night(3, "La Bruma rodea el faro", log,
                Batch("Enjambre", 15f, WaveSide.Random, G(chispa, 4)),
                Batch("Trepador", 55f, WaveSide.OppositeOfPrevious, G(trepador, 1)),
                Batch("Cerco", 95f, WaveSide.AllAround, G(chispa, 4)),
                Batch("Mezcla", 145f, WaveSide.Random, G(chispa, 3), G(trepador, 1)),
                Batch("Trepador", 195f, WaveSide.OppositeOfPrevious, G(trepador, 1))),
            Night(4, "Una marea de ecos sube del mar", log,
                Batch("Enjambre", 15f, WaveSide.Random, G(chispa, 5)),
                Batch("Trepadores", 45f, WaveSide.AllAround, G(trepador, 2)),
                Batch("Contraataque", 85f, WaveSide.OppositeOfPrevious, G(chispa, 5)),
                Batch("Mezcla", 135f, WaveSide.Random, G(chispa, 4), G(trepador, 1)),
                Batch("Trepador", 185f, WaveSide.OppositeOfPrevious, G(trepador, 1))),
            Night(5, "Algo grande se mueve bajo la Bruma", log,
                Batch("Enjambre", 15f, WaveSide.Random, G(chispa, 4)),
                Batch("Mezcla", 60f, WaveSide.OppositeOfPrevious, G(chispa, 4), G(trepador, 1)),
                Batch("Trepador", 105f, WaveSide.Random, G(trepador, 1))),
        };
        // Noche 5: hueco del jefe (Medusa Madre, F3-14), sin prefab
        var n5 = nights[4];
        if (!n5.boss.enabled && n5.boss.prefab == null)
        {
            n5.boss.enabled = true;
            n5.boss.time = 150f;
            EditorUtility.SetDirty(n5);
        }

        var schedule = AssetDatabase.LoadAssetAtPath<WaveSchedule>(SchedulePath);
        if (schedule == null)
        {
            schedule = ScriptableObject.CreateInstance<WaveSchedule>();
            AssetDatabase.CreateAsset(schedule, SchedulePath);
            log.AppendLine("WaveSchedule creado");
        }
        foreach (var data in nights)
        {
            if (!schedule.nights.Contains(data)) schedule.nights.Add(data);
        }
        EditorUtility.SetDirty(schedule);
        return schedule;
    }

    static WaveData Night(int night, string intro, System.Text.StringBuilder log, params WaveBatch[] batches)
    {
        var path = $"{WavesDir}/Oleada_Z1_N{night}.asset";
        var data = AssetDatabase.LoadAssetAtPath<WaveData>(path);
        if (data != null) return data;
        data = ScriptableObject.CreateInstance<WaveData>();
        data.zone = 1;
        data.night = night;
        data.intro = intro;
        data.batches = batches.ToList();
        AssetDatabase.CreateAsset(data, path);
        log.AppendLine($"Oleada_Z1_N{night} creada ({data.TotalCount} ecos)");
        return data;
    }

    static WaveBatch Batch(string label, float time, WaveSide side, params WaveGroup[] groups)
    {
        return new WaveBatch
        {
            label = label, time = time, side = side, spreadDegrees = 30f, distance = 0f,
            memberInterval = 0.5f, announce = true, groups = groups.ToList()
        };
    }

    static WaveGroup G(NetworkObject prefab, int count) => new WaveGroup { prefab = prefab, count = count };

    static void SetupMar(WaveSchedule schedule, System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == DirectorName);
        if (root == null)
        {
            log.AppendLine("AVISO: falta " + DirectorName + " en Mar (ejecuta EnemyBuilder y después este)");
            return;
        }
        var director = root.GetComponent<NightWaveDirector>();
        if (director == null)
        {
            director = root.AddComponent<NightWaveDirector>();
            log.AppendLine("NightWaveDirector añadido a " + DirectorName);
        }
        // SerializedObject rechaza aquí la referencia (el asset recién cargado no cuenta como persistente para él):
        // se asigna el campo directamente y se marca sucio.
        typeof(NightWaveDirector).GetField("schedule", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .SetValue(director, AssetDatabase.LoadAssetAtPath<WaveSchedule>(SchedulePath));
        EditorUtility.SetDirty(director);
        log.AppendLine("NightWaveDirector.schedule = " + (director.Schedule != null ? director.Schedule.name : "NULL"));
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
