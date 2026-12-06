// Faro a la Deriva - Medusa Madre con la medusa de Tripo (RH-06): capturas de la ficha en docs/adjuntos/. Escena
// temporal sin guardar con un faro de prueba (cubierta de 6,5 m de radio a 1,2 m, torre de 2,6 m; la Medusa a 13,5 m
// del centro, como MedusaMadreData.standDistance); al terminar reabre la escena que estaba abierta (debe estar sin
// cambios: si alguna escena abierta tiene cambios, no captura).
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/MedusaMadre/MedusaMadreTripoCapture.cs" --entry "MedusaMadreTripoCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   rh-medusa-madre-dia.png     dia desde la cubierta, junto al guardafaros (fase 1, Idle)
//   rh-medusa-madre-noche.png   noche con niebla de escena (style.md 1.11) a ~22 m; arriba en color, abajo en grises
//                               (prueba de grises, style.md 1.10)
//   rh-medusa-madre-ataque.png  Attack de perfil fotograma a fotograma (recoge, se encoge, latigazo a 1,0 s, latigos
//                               en la cubierta hasta 2,4 s, se despega y rebota)
//   rh-medusa-madre-fase2.png   fase 2 (Eco_MedusaMadre_Fase2 + clip Fase2: corona larga): de dia | de noche

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class MedusaMadreTripoCapture
{
    const string Out = "docs/adjuntos/";
    const string Fbx = "Assets/_Game/Art/Characters/MedusaMadre/MedusaMadreTripo.fbx";
    const string Visual = "Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab";
    const string Mat2 = "Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre_Fase2.mat";
    const string Guardafaro = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";
    static readonly Vector3 Faro = new Vector3(0f, 0f, 13.5f);   // centro del faro (la Medusa en el origen, mirando a +Z)

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "El Editor esta en Play: no se captura.";
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            if (EditorSceneManager.GetSceneAt(i).isDirty) return "La escena " + EditorSceneManager.GetSceneAt(i).path + " tiene cambios sin guardar: no se captura.";
        string reopen = EditorSceneManager.GetActiveScene().path;
        var log = new System.Text.StringBuilder();
        Directory.CreateDirectory(Out);
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.fog, RenderSettings.skybox);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            Object.DestroyImmediate(DayShot(false));   // calentamiento: compila las variantes del shader
            log.AppendLine(Day());
            log.AppendLine(Night());
            log.AppendLine(AttackStrip());
            log.AppendLine(Phase2());
        }
        finally
        {
            RenderSettings.ambientMode = amb.ambientMode; RenderSettings.ambientLight = amb.ambientLight;
            RenderSettings.fog = amb.fog; RenderSettings.skybox = amb.skybox;
            if (!string.IsNullOrEmpty(reopen)) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    // ---------- escena ----------
    static void Clear()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);
    }

    static AnimationClip Clip(string name) =>
        AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().First(c => c.name == "MedusaMadre_" + name);

    static GameObject Medusa(string clip, float t, bool phase2, Vector3 pos, float yaw = 0f)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Visual));
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        Clip(clip).SampleAnimation(inst, t);
        Clip(phase2 ? "Fase2" : "Fase1").SampleAnimation(inst, phase2 ? 0.4f : 1.0f);   // capa Fase2: corona y nucleo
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
        var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/Guardafaro/GuardafaroTripo.fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == "Guardafaro_Idle");
        if (idle != null) idle.SampleAnimation(inst, 0.5f);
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

    // Mar, faro de prueba, luz y postproceso (los mismos valores que las capturas de los ecos)
    static void Set(bool night, bool fog)
    {
        Clear();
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
        Prim(PrimitiveType.Cylinder, Faro + new Vector3(0, 0.6f, 0), new Vector3(13f, 0.6f, 13f), Flat(night ? "#4A5566" : "#8A5A3B"));
        Prim(PrimitiveType.Cylinder, Faro + new Vector3(0, 7.2f, 0), new Vector3(5.2f, 6f, 5.2f), Flat(night ? "#4A5566" : "#D9D2C3"));
        var post = new GameObject("PostFx").AddComponent<Volume>();
        post.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f); bloom.intensity.Override(0.8f); bloom.scatter.Override(0.6f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        post.sharedProfile = profile;
        RenderSettings.fog = fog;
        if (fog)
        {
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("#33445C");
            RenderSettings.fogStartDistance = 15f;
            RenderSettings.fogEndDistance = 90f;
        }
    }

    static Camera Cam(Color bg, float fov, Vector3 pos, Vector3 look)
    {
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 400f;
        camGo.transform.position = pos;
        camGo.transform.LookAt(look);
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static Texture2D Render(Camera cam, int w, int h)
    {
        foreach (var lg in Object.FindObjectsByType<LODGroup>()) lg.ForceLOD(0);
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

    static void Save(Texture2D tex, string file) { File.WriteAllBytes(Out + file, tex.EncodeToPNG()); Object.DestroyImmediate(tex); }

    static Texture2D Join(bool vertical, params Texture2D[] parts)
    {
        int w = vertical ? parts.Max(p => p.width) : parts.Sum(p => p.width) + 2 * (parts.Length - 1);
        int h = vertical ? parts.Sum(p => p.height) : parts.Max(p => p.height);
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        var black = Enumerable.Repeat(Color.black, w * h).ToArray();
        t.SetPixels(black);
        int off = vertical ? h : 0;
        foreach (var p in parts)
        {
            if (vertical) { off -= p.height; t.SetPixels(0, off, p.width, p.height, p.GetPixels()); }
            else { t.SetPixels(off, 0, p.width, p.height, p.GetPixels()); off += p.width + 2; }
            Object.DestroyImmediate(p);
        }
        t.Apply();
        return t;
    }

    // ---------- capturas ----------
    // Desde la cubierta, detras del guardafaros (a ~9 m del borde de la campana)
    static Texture2D DayShot(bool phase2, string clip = "Idle", float t = 0.6f)
    {
        Set(false, false);
        Medusa(clip, t, phase2, Vector3.zero);
        Guard(Faro + new Vector3(-1.6f, 1.2f, -5.2f), 175f);
        Guard(Faro + new Vector3(2.4f, 1.2f, -4.6f), 200f);
        var cam = Cam(Hex("#5FB4C9"), 52f, Faro + new Vector3(3.4f, 3.6f, -1.6f), new Vector3(-0.4f, 6.2f, 0f));
        return Render(cam, 1600, 900);
    }

    static string Day()
    {
        Save(DayShot(false), "rh-medusa-madre-dia.png");
        return "rh-medusa-madre-dia.png 1600x900 (dia, fase 1, Idle 0,6 s, desde la cubierta)";
    }

    // De noche a ~21 m, desde el lado del faro (la torre queda fuera del encuadre), con niebla de escena
    static Texture2D NightShot(bool phase2, string clip = "Idle", float t = 0.6f)
    {
        Set(true, true);
        Medusa(clip, t, phase2, Vector3.zero);
        Guard(Faro + new Vector3(-3.6f, 1.2f, -4.6f), 160f);
        var cam = Cam(Hex("#33445C"), 45f, new Vector3(-13f, 4.5f, 16.5f), new Vector3(0f, 5.8f, 0f));
        return Render(cam, 1600, 900);
    }

    static string Night()
    {
        var color = NightShot(false);
        var grey = NightShot(false);
        var px = grey.GetPixels();
        for (int i = 0; i < px.Length; i++) { float l = px[i].grayscale; px[i] = new Color(l, l, l, 1); }
        grey.SetPixels(px); grey.Apply();
        Save(Join(true, color, grey), "rh-medusa-madre-noche.png");
        RenderSettings.fog = false;
        return "rh-medusa-madre-noche.png 1600x1800 (noche a ~21 m, niebla lineal 15-90 m #33445C; arriba color, abajo grises)";
    }

    // Perfil desde fuera (la Medusa a la izquierda, el faro a la derecha): un panel por instante
    static string AttackStrip()
    {
        var ts = new[] { 0f, 0.25f, 0.55f, 0.8f, 0.9f, 1.0f, 1.7f, 2.4f, 2.6f, 2.86f };
        var panels = ts.Select(t =>
        {
            Set(false, false);
            Medusa("Attack", t, false, Vector3.zero);
            var cam = Cam(Hex("#5FB4C9"), 40f, new Vector3(-40f, 6.5f, 5f), new Vector3(0f, 5.5f, 5f));
            return Render(cam, 520, 520);
        }).ToArray();
        Save(Join(false, panels), "rh-medusa-madre-ataque.png");
        return "rh-medusa-madre-ataque.png (Attack de perfil en " + string.Join(", ", ts.Select(t => t.ToString("0.00"))) + " s; golpe a 1,0 s, en la cubierta hasta 2,4 s)";
    }

    static string Phase2()
    {
        var day = DayShot(true, "Idle", 1.2f);
        var night = NightShot(true, "Idle", 1.2f);
        RenderSettings.fog = false;
        Save(Join(false, day, night), "rh-medusa-madre-fase2.png");
        return "rh-medusa-madre-fase2.png 3202x900 (fase 2: dia | noche)";
    }
}
