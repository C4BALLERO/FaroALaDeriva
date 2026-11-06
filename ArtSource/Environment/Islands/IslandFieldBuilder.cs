// Faro a la Deriva - F4-01. Montaje del generador de islas procedurales en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Art/Environment/Islands/M_Isla_*.mat   (Simple Lit, colores planos de style.md 1.1 / Zona 1)
//   Assets/_Game/Data/World/IslandGenConfig.asset        (si existe se conserva su tuning; solo se reasignan materiales)
//   Assets/_Game/Scenes/Mar.unity:
//     - IslandField (NetworkObject de escena + IslandField con la config). Si ya existe se reutiliza.
//       Las islas NO se guardan en la escena: se generan en Play a partir de la semilla [Networked].
// Orden de builders: MarBuilder -> PlayerBuilder -> LighthouseBuilder -> BootstrapBuilder -> este.
// (Si se ejecuta MarBuilder, que rehace Mar.unity, hay que volver a ejecutar los demás y este al final.)
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Islands/IslandFieldBuilder.cs" --entry "IslandFieldBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.World.Islands;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class IslandFieldBuilder
{
    const string ArtDir = "Assets/_Game/Art/Environment/Islands";
    const string DataDir = "Assets/_Game/Data/World";
    const string ConfigPath = DataDir + "/IslandGenConfig.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string FieldName = "IslandField";
    const string ShaderName = "Universal Render Pipeline/Simple Lit";

    // style.md 1.1 (día) y Zona 1. Sin amarillo.
    const string SandHex = "#E9D3A6";       // Arena
    const string VegetationHex = "#4E8A45"; // Vegetación
    const string RockHex = "#8C8478";       // Roca
    const string TrunkHex = "#8A5A3B";      // Madera (troncos)
    const string PalmHex = "#3F7F4A";       // Palmera (Zona 1): hojas y arbustos

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(ArtDir);
        EnsureFolder(DataDir);
        var shader = Shader.Find(ShaderName);
        if (shader == null) return "ABORT: no se encuentra el shader " + ShaderName;

        var sand = LoadOrCreateMaterial("M_Isla_Arena", shader, SandHex);
        var vegetation = LoadOrCreateMaterial("M_Isla_Vegetacion", shader, VegetationHex);
        var rock = LoadOrCreateMaterial("M_Isla_Roca", shader, RockHex);
        var trunk = LoadOrCreateMaterial("M_Isla_Tronco", shader, TrunkHex);
        var leaves = LoadOrCreateMaterial("M_Isla_Palmera", shader, PalmHex);
        AssetDatabase.SaveAssets();
        log.AppendLine("Materiales en " + ArtDir);

        var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<IslandGenConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("IslandGenConfig creado");
        }
        config.sand = sand;
        config.vegetation = vegetation;
        config.rock = rock;
        config.palmTrunk = trunk;
        config.palmLeaves = leaves;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FieldName);
        if (root == null)
        {
            root = new GameObject(FieldName);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.AddComponent<NetworkObject>();
            log.AppendLine(FieldName + " creado");
        }
        else
        {
            log.AppendLine(FieldName + " ya existía: se actualiza");
        }
        if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
        var field = root.GetComponent<IslandField>();
        if (field == null) field = root.AddComponent<IslandField>();
        var so = new SerializedObject(field);
        so.FindProperty("config").objectReferenceValue = config;
        so.ApplyModifiedPropertiesWithoutUndo();
        // Por si quedó algo generado en edición (no debería): la escena no guarda islas
        foreach (Transform child in root.transform.Cast<Transform>().ToList())
            Object.DestroyImmediate(child.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static Material LoadOrCreateMaterial(string name, Shader shader, string hex)
    {
        var path = ArtDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        ColorUtility.TryParseHtmlString(hex, out var color);
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
        // Sin brillo especular: colores planos
        if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
        if (mat.HasProperty("_SpecColor")) mat.SetColor("_SpecColor", Color.black);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        mat.DisableKeyword("_SPECULAR_COLOR");
        mat.enableInstancing = false; // SRP Batcher (style.md 2.3)
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
