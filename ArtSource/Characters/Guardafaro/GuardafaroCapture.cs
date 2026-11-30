// OBSOLETO: capturas del placeholder; las del modelo de Tripo las hace GuardafaroTripoVerify.Capture.
// Faro a la Deriva - F1-02. Capturas de la ficha: docs/adjuntos/guardafaro-variantes.png (dia),
// guardafaro-noche.png y guardafaro-silueta.png (prueba de style.md 3.1). Usa una escena temporal sin guardar
// y al terminar reabre Assets/Scenes/SampleScene.unity (debe estar sin cambios pendientes). Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroCapture.cs" --entry "GuardafaroCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GuardafaroCapture
{
    const string Out = "docs/adjuntos/";
    static readonly string[] Ids = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            log.AppendLine(Shot("guardafaro-variantes.png", false, false));
            log.AppendLine(Shot("guardafaro-noche.png", true, false));
            log.AppendLine(Shot("guardafaro-silueta.png", true, true));
        }
        finally
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        }
        return log.ToString();
    }

    static string Shot(string file, bool night, bool silhouette)
    {
        // limpiar escena temporal
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);

        RenderSettings.fog = false;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = night ? Hex("#2C3E5C") : Hex("#9FC3C9");

        var lightGo = new GameObject("Sun");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = night ? Hex("#8FA8CC") : Hex("#FFE2B8");
        light.intensity = night ? 0.7f : 1.3f;
        light.shadows = LightShadows.Soft;
        // de dia el sol viene del lado de la camara (+Z) para ver los colores reales de style.md 1.7
        lightGo.transform.rotation = Quaternion.Euler(night ? 35f : 40f, night ? 150f : 200f, 0);

        Material unlitBlack = null;
        if (silhouette)
        {
            unlitBlack = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            unlitBlack.SetColor("_BaseColor", Color.black);
        }

        if (!silhouette)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(4, 1, 4);
            var gm = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            gm.SetColor("_BaseColor", night ? Hex("#4A5566") : Hex("#E9D3A6"));
            ground.GetComponent<Renderer>().sharedMaterial = gm;
        }

        // poses: idle, caminar, correr, salto
        string[] poses = { "Idle", "Walk", "Run", "Fall" };
        float[] times = { 0.5f, 0.2f, 0.12f, 0.15f };
        float spacing = silhouette ? 1.6f : 1.25f;
        for (int i = 0; i < 4; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Guardafaro_Visual_" + Ids[i] + ".prefab");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = new Vector3((1.5f - i) * spacing, 0, 0);
            // de noche y en silueta se mezclan vistas de frente y de perfil
            float yaw = silhouette ? (i % 2 == 0 ? 0f : -90f) : -24f + i * 12f;
            inst.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro_" + (silhouette || night ? poses[i] : "Idle") + ".anim");
            clip.SampleAnimation(inst, silhouette || night ? times[i] : 0.5f);
            if (silhouette)
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = unlitBlack;
        }

        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = night ? Hex("#33445C") : Hex("#5FB4C9");
        cam.fieldOfView = silhouette ? 60f : 30f;
        int w = 1920, h = 1080;
        if (silhouette)
        {
            // prueba de silueta: 20 m, FOV vertical 60, 1080p (style.md 3.1)
            camGo.transform.position = new Vector3(0, 1.0f, 20f);
            camGo.transform.rotation = Quaternion.Euler(0, 180f, 0);
        }
        else
        {
            camGo.transform.position = new Vector3(0, 1.9f, 8.5f);
            camGo.transform.LookAt(new Vector3(0, 0.95f, 0));
            w = 1600; h = 900;
        }

        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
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
        File.WriteAllBytes(Out + file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);

        // altura en pixeles del guardafaro (para la prueba de silueta)
        string extra = "";
        if (silhouette)
        {
            float px = 1.8f / (2f * 20f * Mathf.Tan(30f * Mathf.Deg2Rad)) * h;
            extra = " altura 1,8 m a 20 m ~ " + px.ToString("0") + " px";
        }
        return file + " " + w + "x" + h + extra;
    }
}
