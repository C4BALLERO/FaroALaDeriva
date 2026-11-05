// Faro a la Deriva - F1-05. Capturas de la escena Mar para docs/adjuntos/:
//   mar-dia.png          desde Camara_Previsualizacion (altura de jugador, ~2 m)
//   mar-dia-general.png  vista general desde 16 m (camara temporal, no se guarda)
// Abre Assets/_Game/Scenes/Mar.unity, renderiza y la vuelve a abrir sin guardar (la escena queda intacta).
// Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Sea/MarCapture.cs" --entry "MarCapture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class MarCapture
{
    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
    const string Out = "docs/adjuntos/";

    public static string Run()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        var log = new System.Text.StringBuilder();
        try
        {
            var cam = GameObject.Find("Camara_Previsualizacion").GetComponent<Camera>();
            log.AppendLine(Shot(cam, "mar-dia.png"));

            var tmp = new GameObject("TmpCaptureCam");
            tmp.transform.position = new Vector3(-25f, 16f, -45f);
            tmp.transform.LookAt(new Vector3(5f, 0f, 35f));
            var c2 = tmp.AddComponent<Camera>();
            c2.fieldOfView = 55f; c2.farClipPlane = 1000f; c2.nearClipPlane = 0.3f;
            var d2 = tmp.AddComponent<UniversalAdditionalCameraData>();
            d2.renderPostProcessing = true;
            d2.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            log.AppendLine(Shot(c2, "mar-dia-general.png"));
            Object.DestroyImmediate(tmp);
        }
        finally
        {
            // descarta cualquier cambio temporal
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    static string Shot(Camera cam, string file)
    {
        int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prevTarget = cam.targetTexture;
        cam.targetTexture = rt;
        bool prevAsync = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        cam.Render(); cam.Render(); // el primer render puede salir vacio
        ShaderUtil.allowAsyncCompilation = prevAsync;
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = prevTarget;
        Object.DestroyImmediate(rt);
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Out + file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return Out + file;
    }
}
