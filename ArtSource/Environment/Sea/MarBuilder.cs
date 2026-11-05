// Faro a la Deriva - F1-05. Constructor de la escena Mar (style.md 1.1, 1.11, 1.9, 2.1, 2.3).
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Art/Environment/Sea/{Mesh_WaterGrid.asset, M_Water_Day.mat}   (shader Water_Stylized.shader)
//   Assets/_Game/Art/Environment/Sky/{M_Skybox_Day.mat, VP_Mar_Dia.asset}      (shader Skybox_Gradient.shader)
//   Assets/_Game/Prefabs/World/Mar_Agua.prefab
//   Assets/_Game/Scenes/Mar.unity (se reconstruye entera) y la anade a Build Settings.
// Vive fuera de Assets/ a proposito: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Sea/MarBuilder.cs" --entry "MarBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Requiere el paquete Unity Pipeline (com.unity.pipeline, 0.9.1-exp.1 en Packages/manifest.json), que da los
// comandos "unity command". La escena abierta no debe tener cambios sin guardar.
// Despues: MarCapture.cs para las capturas de docs/adjuntos/.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class MarBuilder
{
    const string SeaDir = "Assets/_Game/Art/Environment/Sea";
    const string SkyDir = "Assets/_Game/Art/Environment/Sky";
    const string PrefabDir = "Assets/_Game/Prefabs/World";
    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";

    // Paleta de dia (style.md 1.1) y niebla (1.11)
    const string Sea = "#2A9D9A", SeaDeep = "#1F6F7A", Foam = "#E8F4F0";
    const string SkyZenith = "#5FB4C9", SkyHorizon = "#F2C9A0", Sun = "#FFE2B8", Ambient = "#9FC3C9";
    const string FogDay = "#C9D6DC";
    const float FogStart = 40f, FogEnd = 250f;
    const float SunIntensity = 1.0f, ExposureComp = 0.4f;
    // Cielo: franja calida a la altura de los ojos; banda de niebla pegada al horizonte (~1 grado)
    const float HorizonFalloff = 3.5f, FogBandSoftness = 0.02f;
    // Color de horizonte que se pone en el material. Neutral + 0,4 EV desatura el melocoton y lo amarillea:
    // con #FFAF7E en pantalla se mide ~#CBA585 (tono 28, sat 0,35), el tono y la saturacion de SkyHorizon (#F2C9A0).
    const string SkyHorizonComp = "#FFAF7E";
    // Espuma: altura interpolada con corte en el fragmento (sigue las crestas)
    const float FoamHeight = 0.55f, FoamAmount = 0.35f;

    // Malla de agua: rejilla de N x N quads, mas densa en el centro (x = a*u + b*u^3, u en -1..1)
    const int N = 90;                 // 90*90*2 = 16.200 tris (presupuesto 20.000)
    const float A = 112.5f, B = 287.5f; // medio lado 400 m; 2,5 m por quad en el centro, ~21,7 m en el borde

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        AssetDatabase.Refresh(); // importa los .shader recien escritos
        EnsureFolder(SeaDir); EnsureFolder(SkyDir); EnsureFolder(PrefabDir);

        var mesh = BuildMesh(log);
        var waterMat = BuildWaterMaterial();
        var skyMat = BuildSkyMaterial();
        var profile = BuildVolumeProfile();
        var prefab = BuildPrefab(mesh, waterMat);
        AssetDatabase.SaveAssets();

        BuildScene(prefab, skyMat, profile);
        AddToBuildSettings(log);
        log.AppendLine("OK: " + ScenePath);
        return log.ToString();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static float Warp(float u) => A * u + B * u * u * u;

    static Mesh BuildMesh(System.Text.StringBuilder log)
    {
        string path = SeaDir + "/Mesh_WaterGrid.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        else SetReadable(mesh, true); // el asset se guarda no legible: se abre para reescribirlo
        mesh.Clear(false); // false: descarta tambien el formato de vertice anterior (normales viejas)
        mesh.name = "Mesh_WaterGrid";

        var verts = new Vector3[(N + 1) * (N + 1)];
        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                float u = -1f + 2f * i / N, v = -1f + 2f * j / N;
                verts[j * (N + 1) + i] = new Vector3(Warp(u), 0f, Warp(v));
            }

        var tris = new List<int>(N * N * 6);
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                int v00 = j * (N + 1) + i, v10 = v00 + 1, v01 = v00 + N + 1, v11 = v01 + 1;
                // diagonal alternada en damero: facetas menos repetitivas
                if (((i + j) & 1) == 0) { tris.AddRange(new[] { v00, v01, v10, v10, v01, v11 }); }
                else { tris.AddRange(new[] { v00, v01, v11, v00, v11, v10 }); }
            }

        mesh.indexFormat = verts.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = verts;
        mesh.SetTriangles(tris, 0);
        // sin normales ni UV: el shader solo lee POSITION (la normal sale de ddx/ddy)
        // las olas suben y bajan en el shader: margen vertical para el culling
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(2 * Warp(1f), 4f, 2 * Warp(1f)));
        mesh.UploadMeshData(false);

        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        SetReadable(mesh, false); // el juego no necesita copia en CPU
        EditorUtility.SetDirty(mesh);
        log.AppendLine("Mesh_WaterGrid: " + verts.Length + " verts, " + tris.Count / 3 + " tris, centro " + (A / (N / 2f)).ToString("0.0") + " m, borde " + ((A + 3 * B) / (N / 2f)).ToString("0.0") + " m");
        return mesh;
    }

    static void SetReadable(Mesh mesh, bool readable)
    {
        var so = new SerializedObject(mesh);
        so.FindProperty("m_IsReadable").boolValue = readable;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Quita del .mat las propiedades guardadas que el shader ya no declara (p. ej. _GradientPower)
    static void CleanSavedProperties(Material mat)
    {
        var so = new SerializedObject(mat);
        foreach (var list in new[] { "m_SavedProperties.m_TexEnvs", "m_SavedProperties.m_Floats", "m_SavedProperties.m_Ints", "m_SavedProperties.m_Colors" })
        {
            var arr = so.FindProperty(list);
            if (arr == null) continue;
            for (int i = arr.arraySize - 1; i >= 0; i--)
            {
                var name = arr.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue;
                if (!mat.HasProperty(name)) arr.DeleteArrayElementAtIndex(i);
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material LoadOrCreateMaterial(string path, Shader shader)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        else mat.shader = shader;
        return mat;
    }

    static Material BuildWaterMaterial()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(SeaDir + "/Water_Stylized.shader");
        var mat = LoadOrCreateMaterial(SeaDir + "/M_Water_Day.mat", shader);
        mat.SetColor("_ShallowColor", Hex(Sea));
        mat.SetColor("_DeepColor", Hex(SeaDeep));
        mat.SetColor("_FoamColor", Hex(Foam));
        mat.SetFloat("_FoamHeight", FoamHeight);
        mat.SetFloat("_FoamAmount", FoamAmount);
        mat.SetFloat("_SpecStrength", 0.25f);
        mat.SetFloat("_FacetBoost", 3f);
        mat.enableInstancing = false; // SRP Batcher (style.md 2.3)
        CleanSavedProperties(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material BuildSkyMaterial()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(SkyDir + "/Skybox_Gradient.shader");
        var mat = LoadOrCreateMaterial(SkyDir + "/M_Skybox_Day.mat", shader);
        mat.SetColor("_ZenithColor", Hex(SkyZenith));
        mat.SetColor("_HorizonColor", Hex(SkyHorizonComp));
        mat.SetColor("_FogColor", Hex(FogDay));
        mat.SetColor("_SunColor", Hex(Sun));
        mat.SetFloat("_HorizonFalloff", HorizonFalloff);
        mat.SetFloat("_FogBandHeight", 0f);
        mat.SetFloat("_FogBandSoftness", FogBandSoftness);
        CleanSavedProperties(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet<T>(out var c)) return c;
        c = profile.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }

    static VolumeProfile BuildVolumeProfile()
    {
        string path = SkyDir + "/VP_Mar_Dia.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }
        // post-procesado minimo: tonemapping neutro (respeta la paleta) y bloom con umbral 1 (style.md 1.9)
        var tm = GetOrAdd<Tonemapping>(profile);
        tm.active = true;
        tm.mode.Override(TonemappingMode.Neutral);
        var bloom = GetOrAdd<Bloom>(profile);
        bloom.active = true;
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.6f);
        bloom.highQualityFiltering.Override(false);
        // el tonemapping neutro oscurece los medios ~25 %: +0,4 EV devuelve el cielo y la niebla cerca de sus HEX.
        // La exposicion se aplica despues del bloom, asi que el umbral 1 sigue valiendo sobre el color HDR original.
        var ca = GetOrAdd<ColorAdjustments>(profile);
        ca.active = true;
        ca.postExposure.Override(ExposureComp);
        ca.saturation.overrideState = false;
        EditorUtility.SetDirty(ca);
        EditorUtility.SetDirty(tm); EditorUtility.SetDirty(bloom); EditorUtility.SetDirty(profile);
        return profile;
    }

    static GameObject BuildPrefab(Mesh mesh, Material mat)
    {
        string path = PrefabDir + "/Mar_Agua.prefab";
        var go = new GameObject("Mar_Agua");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;      // el agua no proyecta sombra
        mr.receiveShadows = true;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void BuildScene(GameObject waterPrefab, Material skyMat, VolumeProfile profile)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Entorno (Lighting > Environment) ---
        RenderSettings.skybox = skyMat;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex(Ambient);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex(FogDay);
        RenderSettings.fogStartDistance = FogStart;
        RenderSettings.fogEndDistance = FogEnd;

        // --- Sol: unica luz con sombra (style.md 2.2) ---
        var sunGo = new GameObject("Sol");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Hex(Sun);
        sun.intensity = SunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sun.lightmapBakeType = LightmapBakeType.Realtime;
        sunGo.transform.rotation = Quaternion.Euler(38f, 215f, 0f);
        RenderSettings.sun = sun;

        // --- Post-procesado ---
        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 0;
        vol.sharedProfile = profile;

        // --- Mar ---
        var water = (GameObject)PrefabUtility.InstantiatePrefab(waterPrefab);
        water.transform.position = Vector3.zero;

        // --- Referencia para F1-06 (sin logica) ---
        new GameObject("SpawnPoint_Faro").transform.position = Vector3.zero;

        // --- Camara de previsualizacion: altura de jugador (~2 m) mirando al mar abierto ---
        // Se quita cuando exista la camara del jugador (F1-03).
        var camGo = new GameObject("Camara_Previsualizacion");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(1.3f, 2f, -8f); // fuera del eje de la rejilla del agua
        camGo.transform.rotation = Quaternion.Euler(4f, 10f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 1000f;
        cam.clearFlags = CameraClearFlags.Skybox;
        var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camData.antialiasingQuality = AntialiasingQuality.Medium;
        camGo.AddComponent<AudioListener>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static void AddToBuildSettings(System.Text.StringBuilder log)
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == ScenePath)) { log.AppendLine("Build Settings: ya estaba"); return; }
        list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        log.AppendLine("Build Settings: " + string.Join(", ", list.Select(s => s.path)));
    }
}
