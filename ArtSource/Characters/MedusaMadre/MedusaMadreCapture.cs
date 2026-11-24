// Faro a la Deriva - F3-13. Capturas de la ficha de la Medusa Madre (tres paneles de 640x900 en una tira de 1920x900):
//   docs/adjuntos/medusa-madre.png        fase 1: dia desde la cubierta | noche con el haz | prueba de silueta a 20 m
//   docs/adjuntos/medusa-madre-fase2.png  fase 2 (Eco_MedusaMadre_Fase2 + capa Fase2): igual, con el ataque en alto
// Escena temporal sin guardar (faro de prueba: cubierta de 6,5 m de radio a 1,2 m y torre de 2,6 m); al terminar
// reabre la escena que estaba abierta (debe estar sin cambios). Render a RenderTexture: sin esperas.
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/MedusaMadre/MedusaMadreCapture.cs" --entry "MedusaMadreCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class MedusaMadreCapture
{
    const string Out = "docs/adjuntos/";
    const string Medusa = "Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab";
    const string Guardafaro = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";
    const string Fbx = "Assets/_Game/Art/Characters/MedusaMadre/MedusaMadre.fbx"; // clips del modelo de Blender (2026-11-24)
    const string Mat2 = "Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre_Fase2.mat";
    const int W = 640, H = 900;
    static readonly Vector3 MedusaPos = new Vector3(0, 0, 16f); // a 16 m del centro del faro, mirando hacia el

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "La escena abierta tiene cambios sin guardar: no se captura.";
        string reopen = active.path;
        var log = new System.Text.StringBuilder();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            Panel(false, false, "Idle", 0.6f); Panel(true, false, "Idle", 0.6f); // calentamiento de variantes del shader
            Strip("medusa-madre.png", false, ("Idle", 0.6f), ("Idle", 0.6f), ("Idle", 0.6f));
            Strip("medusa-madre-fase2.png", true, ("Idle", 0.6f), ("Attack", 0.8f), ("Attack", 0.8f));
            log.AppendLine("medusa-madre.png y medusa-madre-fase2.png 1920x900 (dia | noche con haz | silueta a 20 m)");
        }
        finally
        {
            RenderSettings.fog = false;
            if (!string.IsNullOrEmpty(reopen)) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    static void Strip(string file, bool phase2, (string clip, float t) day, (string clip, float t) night, (string clip, float t) sil)
    {
        var a = Panel(false, phase2, day.clip, day.t);
        var b = Panel(true, phase2, night.clip, night.t);
        var c = Silhouette(phase2, sil.clip, sil.t);
        var strip = new Texture2D(W * 3, H, TextureFormat.RGB24, false);
        strip.SetPixels(0, 0, W, H, a.GetPixels());
        strip.SetPixels(W, 0, W, H, b.GetPixels());
        strip.SetPixels(W * 2, 0, W, H, c.GetPixels());
        // separadores de 2 px
        for (int y = 0; y < H; y++) for (int x = 0; x < 2; x++) { strip.SetPixel(W - 1 + x, y, Color.black); strip.SetPixel(W * 2 - 1 + x, y, Color.black); }
        strip.Apply();
        File.WriteAllBytes(Out + file, strip.EncodeToPNG());
        Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(c); Object.DestroyImmediate(strip);
    }

    // ---------- utilidades ----------
    static void Clear()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);
    }

    static AnimationClip Clip(string id)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Fbx))
            if (o is AnimationClip c && c.name == "MedusaMadre_" + id) return c;
        throw new System.Exception("falta el clip MedusaMadre_" + id);
    }

    static GameObject SpawnMedusa(bool phase2, string clip, float t)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Medusa));
        inst.transform.SetPositionAndRotation(MedusaPos, Quaternion.Euler(0, 180f, 0));
        Clip(clip).SampleAnimation(inst, t);
        Clip(phase2 ? "Fase2" : "Fase1").SampleAnimation(inst, 0.4f);
        if (phase2)
        {
            var m2 = AssetDatabase.LoadAssetAtPath<Material>(Mat2);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m2;
        }
        return inst;
    }

    static void Guard(Vector3 pos, float yaw)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Guardafaro));
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        var c = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro_Idle.anim");
        if (c != null) c.SampleAnimation(inst, 0.5f);
    }

    static Material Flat(string hex)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        m.SetColor("_BaseColor", Hex(hex));
        return m;
    }

    static void Prim(PrimitiveType type, Vector3 pos, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.position = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
    }

    // Faro de prueba y mar
    static void Set(bool night)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = night ? Hex("#2C3E5C") : Hex("#9FC3C9");
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = night ? Hex("#8FA8CC") : Hex("#FFE2B8");
        sun.intensity = night ? 0.7f : 1.3f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(night ? 35f : 40f, night ? 150f : 200f, 0);
        Prim(PrimitiveType.Plane, Vector3.zero, new Vector3(30, 1, 30), Flat(night ? "#0F2233" : "#2A9D9A"));
        Prim(PrimitiveType.Cylinder, new Vector3(0, 0.6f, 0), new Vector3(13f, 0.6f, 13f), Flat(night ? "#4A5566" : "#8A5A3B"));
        Prim(PrimitiveType.Cylinder, new Vector3(0, 3.0f, 0), new Vector3(5.2f, 1.8f, 5.2f), Flat(night ? "#4A5566" : "#8C8478"));
        var post = new GameObject("PostFx").AddComponent<Volume>();
        post.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f); bloom.intensity.Override(0.8f); bloom.scatter.Override(0.6f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        post.sharedProfile = profile;
        RenderSettings.fog = night;
        if (night)
        {
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("#33445C");
            RenderSettings.fogStartDistance = 15f;
            RenderSettings.fogEndDistance = 90f;
        }
    }

    static Camera Cam(Color bg, float fov, Vector3 pos, Vector3 look, bool post)
    {
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        cam.fieldOfView = fov;
        cam.farClipPlane = 300f;
        camGo.transform.position = pos;
        camGo.transform.LookAt(look);
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = post;
        data.antialiasing = AntialiasingMode.None;
        return cam;
    }

    static Texture2D Render(Camera cam)
    {
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
        cam.targetTexture = rt;
        bool prevAsync = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        cam.Render(); cam.Render();
        ShaderUtil.allowAsyncCompilation = prevAsync;
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        rt.Release(); Object.DestroyImmediate(rt);
        return tex;
    }

    // Vista desde la cubierta, detras de un guardafaros que la mira (de noche, el haz la ilumina)
    static Texture2D Panel(bool night, bool phase2, string clip, float t)
    {
        Clear();
        Set(night);
        SpawnMedusa(phase2, clip, t);
        Guard(new Vector3(0.6f, 1.2f, 5.9f), 10f);
        if (night)
        {
            // haz del faro (style.md 1.4: #FFD34D, spotIntensity 6 de LightBeamConfig) barriendo la campana
            var beamGo = new GameObject("Haz");
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot; beam.color = Hex("#FFD34D"); beam.intensity = 6f; beam.range = 40f; beam.spotAngle = 18f;
            beam.shadows = LightShadows.None;
            beamGo.transform.position = new Vector3(0, 6.5f, 0);
            beamGo.transform.LookAt(MedusaPos + new Vector3(-3f, 7.5f, 0));
        }
        var cam = Cam(night ? Hex("#0E1726") : Hex("#5FB4C9"), 62f, new Vector3(2.4f, 3.1f, 1.6f), MedusaPos + new Vector3(0, 4.4f, 0), true);
        return Render(cam);
    }

    // Prueba de silueta (style.md 3.1): negro sin luz, fondo #33445C, a 20 m, FOV vertical 60; guardafaros a escala
    static Texture2D Silhouette(bool phase2, string clip, float t)
    {
        Clear();
        RenderSettings.fog = false;
        var black = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        black.SetColor("_BaseColor", Color.black);
        var med = SpawnMedusa(phase2, clip, t);
        med.transform.rotation = Quaternion.Euler(0, 210f, 0); // tres cuartos: se ven los dos tentaculos de ataque
        foreach (var r in med.GetComponentsInChildren<Renderer>()) r.sharedMaterial = black;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Guardafaro));
        g.transform.position = MedusaPos + new Vector3(-6.5f, 0, -1f);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = black;
        var cam = Cam(Hex("#33445C"), 60f, MedusaPos + new Vector3(0, 4.5f, -20f), MedusaPos + new Vector3(0, 4.5f, 0), false);
        return Render(cam);
    }
}
