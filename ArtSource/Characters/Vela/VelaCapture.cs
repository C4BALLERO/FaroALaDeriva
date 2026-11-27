// Faro a la Deriva - F3-13. Captura de la ficha de Vela (tres paneles de 640x900 en una tira de 1920x900):
//   docs/adjuntos/vela-unity.png  dia junto a la lampara y un guardafaros | noche (su luz ilumina al guardafaros) |
//                                 de cerca, de noche: Talk, Point, Happy y Scared
// Desde el modelo de Blender (2026-11-27) usa los clips de Animations/Blender/ (VelaBlenderSetup.cs). La captura del
// placeholder (docs/adjuntos/vela.png) queda como historico.
// Escena temporal sin guardar; al terminar reabre la escena que estaba abierta (debe estar sin cambios).
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Vela/VelaCapture.cs" --entry "VelaCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class VelaCapture
{
    const string Out = "docs/adjuntos/";
    const string Vela = "Assets/_Game/Prefabs/Characters/Vela_Visual.prefab";
    const string Lamp = "Assets/_Game/Prefabs/Lighthouse/LamparaAceite.prefab";
    const string Guardafaro = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";
    const string Anim = "Assets/_Game/Art/Characters/Vela/Animations/Blender/Vela_";
    const int W = 640, H = 900;

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "La escena abierta tiene cambios sin guardar: no se captura.";
        string reopen = active.path;
        string info;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            Scene(false); Scene(true); // calentamiento
            var a = Scene(false);
            var b = Scene(true);
            var c = Poses();
            var strip = new Texture2D(W * 3, H, TextureFormat.RGB24, false);
            strip.SetPixels(0, 0, W, H, a.GetPixels());
            strip.SetPixels(W, 0, W, H, b.GetPixels());
            strip.SetPixels(W * 2, 0, W, H, c.GetPixels());
            for (int y = 0; y < H; y++) for (int x = 0; x < 2; x++) { strip.SetPixel(W - 1 + x, y, Color.black); strip.SetPixel(W * 2 - 1 + x, y, Color.black); }
            strip.Apply();
            File.WriteAllBytes(Out + "vela-unity.png", strip.EncodeToPNG());
            info = "vela-unity.png 1920x900 (dia | noche | poses)";
        }
        finally
        {
            RenderSettings.fog = false;
            if (!string.IsNullOrEmpty(reopen)) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
        }
        return info;
    }

    static void Clear()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);
    }

    static GameObject Spawn(string prefab, Vector3 pos, float yaw)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        return inst;
    }

    static GameObject SpawnVela(Vector3 pos, float yaw, string clip, float t)
    {
        var inst = Spawn(Vela, pos, yaw);
        AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + clip + ".anim").SampleAnimation(inst, t);
        return inst;
    }

    static void Env(bool night)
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
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.localScale = new Vector3(3, 1, 3);
        var fm = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        fm.SetColor("_BaseColor", Hex(night ? "#4A5566" : "#8A5A3B"));
        floor.GetComponent<Renderer>().sharedMaterial = fm;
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

    static Camera Cam(Color bg, float fov, Vector3 pos, Vector3 look)
    {
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        camGo.transform.position = pos;
        camGo.transform.LookAt(look);
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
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

    // Vela sobre la lampara, hablando a un guardafaros (a escala: 1,8 m)
    static Texture2D Scene(bool night)
    {
        Clear();
        Env(night);
        var lamp = Spawn(Lamp, new Vector3(-0.5f, 0, 0.4f), 0f);


        Spawn(Guardafaro, new Vector3(0.75f, 0, 0.1f), -70f);
        SpawnVela(lamp.transform.position + new Vector3(-0.05f, 1.55f, 0.05f), 30f, "Talk", 0.48f); // sobre el farolillo de la lampara
        var cam = Cam(night ? Hex("#0E1726") : Hex("#5FB4C9"), 45f, new Vector3(0.1f, 1.6f, 3.3f), new Vector3(0.1f, 1.25f, 0.3f));
        return Render(cam);
    }

    // Cuatro poses de cerca (de noche): Talk, Point, Happy y Scared
    static Texture2D Poses()
    {
        Clear();
        Env(true);
        float y = 1.5f;
        SpawnVela(new Vector3(0.22f, y + 0.22f, 0), 0f, "Talk", 0.48f);
        SpawnVela(new Vector3(0.0f, y + 0.22f, 0), -90f, "Point", 0.6f);      // se lanza 0,25 m hacia la izquierda
        SpawnVela(new Vector3(-0.2f, y - 0.2f, 0), 0f, "Happy", 0.88f);
        SpawnVela(new Vector3(0.2f, y - 0.2f, 0), 0f, "Scared", 0.2f);
        var cam = Cam(Hex("#0E1726"), 40f, new Vector3(0, y + 0.03f, 2.0f), new Vector3(0, y + 0.03f, 0));
        return Render(cam);
    }
}
