// Faro a la Deriva - F1-05. Verificacion de la escena Mar: errores de los shaders, objetos de la escena,
// triangulos del agua, niebla, Build Settings y mensajes de error de la consola del Editor.
// Solo lee. Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Sea/MarVerify.cs" --entry "MarVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli

using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class MarVerify
{
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var p in new[] { "Assets/_Game/Art/Environment/Sea/Water_Stylized.shader", "Assets/_Game/Art/Environment/Sky/Skybox_Gradient.shader" })
        {
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(p);
            var msgs = ShaderUtil.GetShaderMessages(sh);
            sb.AppendLine(p + ": supported=" + sh.isSupported + " mensajes=" + msgs.Length);
            foreach (var m in msgs) sb.AppendLine("  " + m.severity + " L" + m.line + ": " + m.message);
        }

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        sb.AppendLine("escena=" + scene.path + " raices=" + string.Join(", ", scene.GetRootGameObjects().Select(g => g.name)));
        var mf = GameObject.Find("Mar_Agua")?.GetComponent<MeshFilter>();
        if (mf)
        {
            var m = mf.sharedMesh;
            sb.AppendLine("agua tris=" + m.GetIndexCount(0) / 3 + " verts=" + m.vertexCount + " isReadable=" + m.isReadable
                + " atributos=" + string.Join(",", m.GetVertexAttributes().Select(a => a.attribute.ToString())));
        }
        foreach (var mp in new[] { "Assets/_Game/Art/Environment/Sky/M_Skybox_Day.mat", "Assets/_Game/Art/Environment/Sea/M_Water_Day.mat" })
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<Material>(mp));
            var fl = so.FindProperty("m_SavedProperties.m_Floats");
            var names = Enumerable.Range(0, fl.arraySize).Select(i => fl.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue);
            sb.AppendLine(System.IO.Path.GetFileName(mp) + " floats=" + string.Join(",", names));
        }
        sb.AppendLine("niebla=" + RenderSettings.fog + " " + RenderSettings.fogMode + " " + RenderSettings.fogStartDistance + "-" + RenderSettings.fogEndDistance + " #" + ColorUtility.ToHtmlStringRGB(RenderSettings.fogColor));
        sb.AppendLine("ambiente=" + RenderSettings.ambientMode + " #" + ColorUtility.ToHtmlStringRGB(RenderSettings.ambientLight) + " skybox=" + (RenderSettings.skybox ? RenderSettings.skybox.name : "null"));
        var shadowLights = UnityEngine.Object.FindObjectsByType<Light>().Where(l => l.shadows != LightShadows.None).Select(l => l.name);
        sb.AppendLine("luces con sombra=" + string.Join(",", shadowLights));
        sb.AppendLine("build=" + string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path + (s.enabled ? "" : "(off)"))));

        // consola del Editor (API interna LogEntries)
        var t = Type.GetType("UnityEditor.LogEntries, UnityEditor");
        var entryT = Type.GetType("UnityEditor.LogEntry, UnityEditor");
        int count = (int)t.GetMethod("StartGettingEntries").Invoke(null, null);
        var entry = Activator.CreateInstance(entryT);
        var get = t.GetMethod("GetEntryInternal");
        var msgF = entryT.GetField("message");
        var modeF = entryT.GetField("mode");
        for (int i = 0; i < count; i++)
        {
            get.Invoke(null, new object[] { i, entry });
            var msg = (string)msgF.GetValue(entry);
            sb.AppendLine("consola[" + i + "] mode=" + modeF.GetValue(entry) + ": " + msg.Split('\n')[0]);
        }
        t.GetMethod("EndGettingEntries").Invoke(null, null);
        return sb.ToString();
    }
}
