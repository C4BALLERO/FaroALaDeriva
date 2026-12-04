// Faro a la Deriva - Capturas de estudio de la Chispa Gris de Tripo (ficha: docs/design/characters/Chispa Gris.md).
// OBSOLETO (2026-12-04): sustituido por ChispaGrisTripoVerify.Capture (mismas capturas y mas). Se puede borrar.
//   <Out>chispa-perro-poses.png        dia: los 9 clips en fila (Idle, Walk, Run, Swim, Jump, Attack, Hit, Stunned, Die)
//   <Out>chispa-perro-estudio.png      dia: junto al guardafaros, en grupo
//   <Out>chispa-perro-noche-estudio.png  noche con niebla de escena (style.md 1.11), Chispas a 5, 12, 20 y 30 m
//   <Out>chispa-perro-noche-grises.png  la misma en grises (prueba de grises, style.md 1.10)
//   <Out>chispa-perro-silueta.png      prueba de silueta (style.md 3.1): negro sin luz, fondo #33445C, 20 m, FOV 60, 1080p
// Usa una escena temporal sin guardar y al terminar reabre la escena que estaba abierta (debe estar sin cambios).
// Out = "docs/adjuntos/" por defecto (cambiar ChispaGrisTripoCapture.Out para probar en otra carpeta).
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/ChispaGris/ChispaGrisTripoCapture.cs" --entry "ChispaGrisTripoCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ChispaGrisTripoCapture
{
    public static string Out = "docs/adjuntos/";
    const string Chispa = "Assets/_Game/Prefabs/Enemies/ChispaGris_Visual.prefab";
    const string Fbx = "Assets/_Game/Art/Characters/ChispaGris/ChispaGrisTripo.fbx";
    const string Guardafaro = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "La escena abierta tiene cambios sin guardar: no se captura.";
        string reopen = active.path;
        var log = new System.Text.StringBuilder();
        Directory.CreateDirectory(Out);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            Poses(); // calentamiento: compila las variantes del shader
            log.AppendLine(Poses());
            log.AppendLine(Day());
            log.AppendLine(Night());
            log.AppendLine(Silhouette());
        }
        finally
        {
            RenderSettings.fog = false;
            if (!string.IsNullOrEmpty(reopen)) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    // ---------- utilidades ----------
    static void Clear()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);
    }

    static AnimationClip Clip(string name)
    {
        return AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().First(c => c.name == "ChispaGris_" + name);
    }

    static GameObject Spawn(string prefab, Vector3 pos, float yaw, string clip, float t)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        if (prefab == Chispa) Clip(clip).SampleAnimation(inst, t);
        else
        {
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/Guardafaro/GuardafaroTripo.fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == "Guardafaro_Idle");
            if (idle != null) idle.SampleAnimation(inst, t);
        }
        return inst;
    }

    static void Lights(bool night)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = night ? Hex("#2C3E5C") : Hex("#9FC3C9");
        var lightGo = new GameObject("Sun");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = night ? Hex("#8FA8CC") : Hex("#FFE2B8");
        light.intensity = night ? 0.7f : 1.3f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(night ? 35f : 40f, night ? 150f : 200f, 0);
    }

    static void Ground(string hex)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = new Vector3(10, 1, 10);
        var gm = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        gm.SetColor("_BaseColor", Hex(hex));
        ground.GetComponent<Renderer>().sharedMaterial = gm;
    }

    // Bloom (umbral 1) y tonemapping Neutral como en el juego
    static void PostFx()
    {
        var go = new GameObject("PostFx");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f); bloom.intensity.Override(0.8f); bloom.scatter.Override(0.6f);
        var tm = profile.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.Neutral);
        vol.sharedProfile = profile;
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
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;   // SMAA, como la camara del juego
        return cam;
    }

    static Texture2D Render(Camera cam, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
        cam.targetTexture = rt;
        bool prevAsync = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        cam.Render(); cam.Render();
        ShaderUtil.allowAsyncCompilation = prevAsync;
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        rt.Release(); Object.DestroyImmediate(rt);
        return tex;
    }

    static void Save(Texture2D tex, string file) => File.WriteAllBytes(Out + file, tex.EncodeToPNG());

    // ---------- poses ----------
    static string Poses()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#C9BFA6");
        PostFx();
        var row = new (string clip, float t)[]
        {
            ("Idle", 0.5f), ("Walk", 0.07f), ("Run", 0.12f), ("Swim", 0.15f), ("Jump", 0.3f), ("Attack", 0.22f), ("Hit", 0.06f),
            ("Stunned", 0.3f), ("Die", 0.55f),
        };
        for (int i = 0; i < row.Length; i++)
            Spawn(Chispa, new Vector3((i - 4) * 0.95f, 0, 0), -110f, row[i].clip, row[i].t);
        var cam = Cam(Hex("#5FB4C9"), 22f, new Vector3(0, 2.2f, 11f), new Vector3(0, 0.3f, 0), true);
        var tex = Render(cam, 1800, 500);
        Save(tex, "chispa-perro-poses.png");
        Object.DestroyImmediate(tex);
        return "chispa-perro-poses.png 1800x500 (" + string.Join(", ", row.Select(r => r.clip)) + ")";
    }

    // ---------- dia ----------
    static string Day()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#E9D3A6");
        PostFx();
        Spawn(Guardafaro, new Vector3(-0.7f, 0, 0.2f), -15f, "Idle", 0.5f);
        Spawn(Chispa, new Vector3(0.7f, 0, 0.9f), -70f, "Idle", 0.3f);
        Spawn(Chispa, new Vector3(1.6f, 0, -0.1f), -100f, "Run", 0.05f);
        Spawn(Chispa, new Vector3(0.5f, 0, -0.7f), -150f, "Attack", 0.22f);
        Spawn(Chispa, new Vector3(2.4f, 0, 1.2f), -120f, "Walk", 0.1f);
        var cam = Cam(Hex("#5FB4C9"), 28f, new Vector3(0.3f, 2.0f, 7.5f), new Vector3(0.6f, 0.6f, 0), true);
        var tex = Render(cam, 1600, 900);
        Save(tex, "chispa-perro-estudio.png");
        Object.DestroyImmediate(tex);
        return "chispa-perro-estudio.png 1600x900";
    }

    // ---------- noche ----------
    static string Night()
    {
        Clear();
        Lights(true);
        Ground("#4A5566");
        PostFx();
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("#33445C");
        RenderSettings.fogStartDistance = 15f;
        RenderSettings.fogEndDistance = 90f;
        Spawn(Guardafaro, new Vector3(0, 0, 0), 180f, "Idle", 0.5f);
        Spawn(Chispa, new Vector3(-1.4f, 0, -5f), 10f, "Run", 0.05f);
        Spawn(Chispa, new Vector3(-0.5f, 0, -5.6f), -5f, "Idle", 0.4f);
        Spawn(Chispa, new Vector3(-2.1f, 0, -6.0f), 25f, "Attack", 0.22f);
        Spawn(Chispa, new Vector3(1.8f, 0, -12f), 20f, "Walk", 0.1f);
        Spawn(Chispa, new Vector3(-3.5f, 0, -20f), 0f, "Idle", 0.2f);
        Spawn(Chispa, new Vector3(-4.5f, 0, -20.5f), 10f, "Run", 0.1f);
        Spawn(Chispa, new Vector3(3.5f, 0, -30f), -10f, "Idle", 0.5f);
        var cam = Cam(Hex("#33445C"), 50f, new Vector3(0.4f, 2.6f, 4.2f), new Vector3(0, 0.7f, -10f), true);
        var tex = Render(cam, 1600, 900);
        Save(tex, "chispa-perro-noche-estudio.png");
        var px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++) { float l = px[i].grayscale; px[i] = new Color(l, l, l, 1); }
        tex.SetPixels(px); tex.Apply();
        Save(tex, "chispa-perro-noche-grises.png");
        Object.DestroyImmediate(tex);
        RenderSettings.fog = false;
        return "chispa-perro-noche-estudio.png y chispa-perro-noche-grises.png 1600x900 (niebla lineal 15-90 m #33445C)";
    }

    // ---------- prueba de silueta ----------
    static string Silhouette()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(true);
        var black = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        black.SetColor("_BaseColor", Color.black);
        var row = new (string prefab, float yaw, string clip, float t)[]
        {
            (Guardafaro, 0f, "Idle", 0.5f), (Chispa, 0f, "Idle", 0.3f), (Chispa, -90f, "Run", 0.05f), (Chispa, -90f, "Attack", 0.22f),
        };
        float[] xs = { -2.6f, -1.0f, 0.4f, 2.0f };
        for (int i = 0; i < row.Length; i++)
        {
            var inst = Spawn(row[i].prefab, new Vector3(xs[i], 0, 0), row[i].yaw + 180f, row[i].clip, row[i].t);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = black;
        }
        var cam = Cam(Hex("#33445C"), 60f, new Vector3(0, 1.0f, -20f), new Vector3(0, 1.0f, 0), false);
        int w = 1920, h = 1080;
        var full = Render(cam, w, h);
        int cw = 520, ch = 200;
        var crop = new Texture2D(cw, ch, TextureFormat.RGB24, false);
        crop.SetPixels(full.GetPixels((w - cw) / 2, h / 2 - 100, cw, ch));
        crop.Apply();
        Save(crop, "chispa-perro-silueta.png");
        Object.DestroyImmediate(full); Object.DestroyImmediate(crop);
        float pxC = 0.61f / (2f * 20f * Mathf.Tan(30f * Mathf.Deg2Rad)) * h;
        return "chispa-perro-silueta.png recorte " + cw + "x" + ch + " de 1920x1080; Chispa 0,61 m ~ " + pxC.ToString("0") + " px";
    }
}
