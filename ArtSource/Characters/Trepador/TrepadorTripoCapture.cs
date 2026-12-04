// Faro a la Deriva - Trepador con la arana de Tripo (RH-06): capturas de la ficha en docs/adjuntos/ (escena temporal
// sin guardar; al terminar reabre la escena que estaba abierta, que debe estar sin cambios).
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Trepador/TrepadorTripoCapture.cs" --entry "TrepadorTripoCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   rh-trepador-dia.png     dia: junto al guardafaros, varios Trepadores (reposo, andando, atacando, aturdido)
//   rh-trepador-noche.png   noche con niebla de escena (style.md 1.11): Trepadores a 4, 9, 15 y 22 m; arriba en color,
//                           abajo en grises (prueba de grises, style.md 1.10)
//   rh-trepador-andar.png   Move de perfil, 6 fotogramas del ciclo (tetrapodo alterno: se ve la zancada)
//   rh-trepador-ataque.png  Attack de perfil fotograma a fotograma (anticipacion, golpe en 0,32 s, rebote)

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class TrepadorTripoCapture
{
    const string Fbx = "Assets/_Game/Art/Characters/Trepador/TrepadorTripo.fbx";
    const string Visual = "Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab";
    const string Guardafaro = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";
    public static string Out = "docs/adjuntos/";
    const float MoveSpeed = 0.9231f;   // velocidad propia del Move (trepador_tripo.json)

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "La escena abierta tiene cambios sin guardar: no se captura.";
        string reopen = active.path;
        var log = new System.Text.StringBuilder();
        Directory.CreateDirectory(Out);
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.fog, RenderSettings.skybox);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            Walk(); // calentamiento: compila las variantes del shader
            log.AppendLine(Walk());
            log.AppendLine(AttackStrip());
            log.AppendLine(Day());
            log.AppendLine(Night());
        }
        finally
        {
            RenderSettings.ambientMode = amb.ambientMode; RenderSettings.ambientLight = amb.ambientLight;
            RenderSettings.fog = amb.fog; RenderSettings.skybox = amb.skybox;
            if (!string.IsNullOrEmpty(reopen)) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    static void Clear()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);
    }

    static AnimationClip Clip(string name) =>
        AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().First(c => c.name == "Trepador_" + name);

    static GameObject Spawn(string prefab, Vector3 pos, float yaw, string clip, float t)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        if (prefab == Visual) Clip(clip).SampleAnimation(inst, t);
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

    static Camera Cam(Color bg, float fov, Vector3 pos, Vector3 look)
    {
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 300f;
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

    static void Save(Texture2D tex, string file) => File.WriteAllBytes(Out + file, tex.EncodeToPNG());

    static Texture2D Stack(Texture2D top, Texture2D bottom)
    {
        var t = new Texture2D(top.width, top.height + bottom.height, TextureFormat.RGB24, false);
        t.SetPixels(0, 0, bottom.width, bottom.height, bottom.GetPixels());
        t.SetPixels(0, bottom.height, top.width, top.height, top.GetPixels());
        t.Apply();
        Object.DestroyImmediate(top); Object.DestroyImmediate(bottom);
        return t;
    }

    // Andar de perfil: 6 fotogramas del ciclo, separados para que no se solapen las patas
    static string Walk()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#C9BFA6");
        PostFx();
        float L = 26 / 30f;
        var ts = Enumerable.Range(0, 6).Select(i => i * L / 6f).ToArray();
        for (int i = 0; i < ts.Length; i++)
            Spawn(Visual, new Vector3(-4.375f + i * 1.75f, 0, 0), 90f, "Move", ts[i]);
        var cam = Cam(Hex("#5FB4C9"), 14f, new Vector3(0, 0.9f, -10.6f), new Vector3(0, 0.35f, 0));
        var tex = Render(cam, 1800, 420);
        Save(tex, "rh-trepador-andar.png");
        Object.DestroyImmediate(tex);
        return "rh-trepador-andar.png 1800x420 (Move a " + string.Join(", ", ts.Select(t => t.ToString("0.00"))) + " s; clip a " + MoveSpeed + " m/s)";
    }

    static string AttackStrip()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#C9BFA6");
        PostFx();
        var ts = new[] { 0f, 0.10f, 0.18f, 0.26f, 0.32f, 0.42f, 0.52f, 0.6f };
        for (int i = 0; i < ts.Length; i++)
            Spawn(Visual, new Vector3(-5.6f + i * 1.6f, 0, 0), 90f, "Attack", ts[i]);
        var cam = Cam(Hex("#5FB4C9"), 15f, new Vector3(0, 1.0f, -11.2f), new Vector3(0, 0.4f, 0));
        var tex = Render(cam, 1800, 400);
        Save(tex, "rh-trepador-ataque.png");
        Object.DestroyImmediate(tex);
        return "rh-trepador-ataque.png 1800x400 (Attack en " + string.Join(", ", ts.Select(t => t.ToString("0.00"))) + " s; golpe en 0,32)";
    }

    static string Day()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#E9D3A6");
        PostFx();
        Spawn(Guardafaro, new Vector3(-1.1f, 0, 0.6f), 20f, "Idle", 0.5f);
        Spawn(Visual, new Vector3(0.6f, 0, -0.4f), -150f, "Idle", 0.3f);
        Spawn(Visual, new Vector3(2.3f, 0, 0.9f), -110f, "Move", 0.2f);
        Spawn(Visual, new Vector3(-0.2f, 0, 2.2f), 160f, "Attack", 0.18f);
        Spawn(Visual, new Vector3(2.9f, 0, -1.2f), -60f, "Stunned", 0.3f);
        var cam = Cam(Hex("#5FB4C9"), 30f, new Vector3(0.6f, 2.6f, -6.5f), new Vector3(0.9f, 0.35f, 0.4f));
        var tex = Render(cam, 1600, 900);
        Save(tex, "rh-trepador-dia.png");
        Object.DestroyImmediate(tex);
        return "rh-trepador-dia.png 1600x900";
    }

    static string Night()
    {
        Texture2D Shot()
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
            Spawn(Visual, new Vector3(-1.3f, 0, -4f), 15f, "Move", 0.1f);
            Spawn(Visual, new Vector3(1.0f, 0, -4.5f), -20f, "Attack", 0.18f);
            Spawn(Visual, new Vector3(2.2f, 0, -9f), -10f, "Idle", 0.4f);
            Spawn(Visual, new Vector3(-2.8f, 0, -15f), 25f, "Move", 0.4f);
            Spawn(Visual, new Vector3(1.5f, 0, -22f), 0f, "Idle", 0.2f);
            var cam = Cam(Hex("#33445C"), 50f, new Vector3(0.4f, 2.4f, 4.2f), new Vector3(0, 0.6f, -10f));
            return Render(cam, 1600, 900);
        }
        var color = Shot();
        var grey = Shot();
        var px = grey.GetPixels();
        for (int i = 0; i < px.Length; i++) { float l = px[i].grayscale; px[i] = new Color(l, l, l, 1); }
        grey.SetPixels(px); grey.Apply();
        var t = Stack(color, grey);
        Save(t, "rh-trepador-noche.png");
        Object.DestroyImmediate(t);
        RenderSettings.fog = false;
        return "rh-trepador-noche.png 1600x1800 (arriba color, abajo grises; niebla lineal 15-90 m #33445C; Trepadores a 4, 9, 15 y 22 m)";
    }
}
