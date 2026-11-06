// Faro a la Deriva - F3-02. Capturas de las fichas de Chispa Gris y Trepador:
//   docs/adjuntos/ecos-chispa-trepador.png  dia, junto al guardafaros, con un Trepador subiendo por una pared
//   docs/adjuntos/ecos-noche.png            noche con niebla de escena (style.md 1.11), ecos a 5, 12, 20 y 30 m
//   docs/adjuntos/ecos-noche-grises.png     la misma en escala de grises (prueba de grises, style.md 1.10)
//   docs/adjuntos/ecos-silueta.png          prueba de silueta (style.md 3.1): negro sin luz, fondo #33445C, 20 m,
//                                           FOV vertical 60, 1080p; recorte central a escala real de pixeles
// Usa una escena temporal sin guardar y al terminar reabre la escena que estaba abierta (debe estar sin cambios).
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Ecos/EcosCapture.cs" --entry "EcosCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class EcosCapture
{
    const string Out = "docs/adjuntos/";
    const string Chispa = "Assets/_Game/Prefabs/Enemies/ChispaGris_Visual.prefab";
    const string Trepador = "Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab";
    const string Guardafaro = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";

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
            Day(); Night(); // calentamiento: compila las variantes del shader (si no, la primera captura sale sin ecos)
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

    static GameObject Spawn(string prefab, Vector3 pos, float yaw, string clip, float t)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        Pose(inst, prefab, clip, t);
        return inst;
    }

    static void Pose(GameObject inst, string prefab, string clip, float t)
    {
        string id = Path.GetFileNameWithoutExtension(prefab).Replace("_Visual", "").Replace("_P1_Rojo", "");
        string dir = id == "Guardafaro" ? "Assets/_Game/Art/Characters/Guardafaro/Animations/" : "Assets/_Game/Art/Characters/" + id + "/Animations/";
        var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + id + "_" + clip + ".anim");
        c.SampleAnimation(inst, t);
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

    // Pared de faro de prueba con un Trepador subiendo (la IA orienta asi la raiz: +Y = normal de la pared)
    static void WallWithClimber(Vector3 center, string wallHex, Vector3 toCam, float height, float t)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wall.transform.position = center + Vector3.up * 3f;
        wall.transform.localScale = new Vector3(2.4f, 3f, 2.4f);
        var wm = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        wm.SetColor("_BaseColor", Hex(wallHex));
        wall.GetComponent<Renderer>().sharedMaterial = wm;
        var n = new Vector3(toCam.x, 0, toCam.z).normalized;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Trepador));
        inst.transform.SetPositionAndRotation(center + n * 1.2f + Vector3.up * height, Quaternion.LookRotation(Vector3.up, n));
        Pose(inst, Trepador, "Move", t);
    }

    // Bloom (umbral 1) y tonemapping Neutral como en el juego, para ver la jerarquia de brillo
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
        data.antialiasing = AntialiasingMode.None;
        return cam;
    }

    static Texture2D Render(Camera cam, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
        cam.targetTexture = rt;
        bool prevAsync = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        cam.Render(); cam.Render(); // el primer render de una escena nueva sale vacio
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

    static void Save(Texture2D tex, string file)
    {
        File.WriteAllBytes(Out + file, tex.EncodeToPNG());
    }

    // ---------- dia ----------
    static string Day()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#E9D3A6");
        PostFx();
        Spawn(Guardafaro, new Vector3(-0.6f, 0, 0.2f), -15f, "Idle", 0.5f);
        Spawn(Chispa, new Vector3(0.9f, 0, 1.0f), -60f, "Idle", 0.3f);
        Spawn(Chispa, new Vector3(1.7f, 0, 0.0f), -100f, "Move", 0.2f);
        Spawn(Chispa, new Vector3(0.6f, 0, -0.6f), -150f, "Attack", 0.15f);
        Spawn(Trepador, new Vector3(-2.3f, 0, 1.3f), 70f, "Move", 0.15f);
        WallWithClimber(new Vector3(4.2f, 0, -2.6f), "#8C8478", new Vector3(-0.6f, 0, 1f), 1.9f, 0.45f);
        var cam = Cam(Hex("#5FB4C9"), 30f, new Vector3(0, 2.6f, 10.5f), new Vector3(0.4f, 1.0f, 0), true);
        var tex = Render(cam, 1600, 900);
        Save(tex, "ecos-chispa-trepador.png");
        Object.DestroyImmediate(tex);
        return "ecos-chispa-trepador.png 1600x900";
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
        // camara de tercera persona detras del guardafaros
        Spawn(Guardafaro, new Vector3(0, 0, 0), 180f, "Idle", 0.5f);
        Spawn(Chispa, new Vector3(-1.4f, 0, -5f), 10f, "Move", 0.2f);
        Spawn(Chispa, new Vector3(-0.6f, 0, -5.6f), -5f, "Idle", 0.4f);
        Spawn(Chispa, new Vector3(-2.0f, 0, -6.0f), 25f, "Attack", 0.15f);
        Spawn(Trepador, new Vector3(2.0f, 0, -12f), 20f, "Move", 0.3f);
        Spawn(Chispa, new Vector3(-3.5f, 0, -20f), 0f, "Idle", 0.2f);
        Spawn(Chispa, new Vector3(-4.5f, 0, -20.5f), 10f, "Move", 0.1f);
        Spawn(Trepador, new Vector3(3.5f, 0, -30f), -10f, "Idle", 0.5f);
        WallWithClimber(new Vector3(6.5f, 0, -8f), "#4A5566", new Vector3(-0.8f, 0, 1f), 2.4f, 0.1f);
        var cam = Cam(Hex("#33445C"), 50f, new Vector3(0.4f, 2.6f, 4.2f), new Vector3(0, 0.7f, -10f), true);
        var tex = Render(cam, 1600, 900);
        Save(tex, "ecos-noche.png");
        // prueba de grises
        var px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++) { float l = px[i].grayscale; px[i] = new Color(l, l, l, 1); }
        tex.SetPixels(px); tex.Apply();
        Save(tex, "ecos-noche-grises.png");
        Object.DestroyImmediate(tex);
        RenderSettings.fog = false;
        return "ecos-noche.png y ecos-noche-grises.png 1600x900 (niebla lineal 15-90 m #33445C)";
    }

    // ---------- prueba de silueta ----------
    static string Silhouette()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(true);
        var black = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        black.SetColor("_BaseColor", Color.black);
        // en fila: guardafaros, Chispa de frente y de perfil, Trepador de frente y de perfil, Chispa en salto
        var row = new (string prefab, float yaw, string clip, float t)[]
        {
            (Guardafaro, 0f, "Idle", 0.5f), (Chispa, 0f, "Idle", 0.3f), (Chispa, -90f, "Move", 0.2f),
            (Trepador, 0f, "Idle", 0.5f), (Trepador, -90f, "Move", 0.15f), (Chispa, -90f, "Attack", 0.26f),
        };
        float[] xs = { -4.2f, -2.4f, -1.0f, 0.9f, 3.0f, 5.0f };
        for (int i = 0; i < row.Length; i++)
        {
            var inst = Spawn(row[i].prefab, new Vector3(xs[i], 0, 0), row[i].yaw + 180f, row[i].clip, row[i].t);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = black;
        }
        var cam = Cam(Hex("#33445C"), 60f, new Vector3(0, 1.0f, -20f), new Vector3(0, 1.0f, 0), false);
        int w = 1920, h = 1080;
        var full = Render(cam, w, h);
        // recorte central sin escalar (los pixeles son los de 1080p)
        int cw = 760, ch = 220;
        var crop = new Texture2D(cw, ch, TextureFormat.RGB24, false);
        crop.SetPixels(full.GetPixels((w - cw) / 2, h / 2 - 110, cw, ch));
        crop.Apply();
        Save(crop, "ecos-silueta.png");
        Object.DestroyImmediate(full); Object.DestroyImmediate(crop);
        float px = 1.8f / (2f * 20f * Mathf.Tan(30f * Mathf.Deg2Rad)) * h;
        float pxC = 0.62f / (2f * 20f * Mathf.Tan(30f * Mathf.Deg2Rad)) * h;
        return "ecos-silueta.png recorte " + cw + "x" + ch + " de 1920x1080; guardafaros 1,8 m ~ " + px.ToString("0") + " px, Chispa 0,62 m ~ " + pxC.ToString("0") + " px";
    }
}
