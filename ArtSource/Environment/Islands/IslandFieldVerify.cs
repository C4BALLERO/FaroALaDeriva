// Faro a la Deriva - F4-01. Comprobación y captura del generador de islas (en edición, sin red).
//   Verify: genera N semillas y comprueba determinismo (hash repetido), número de islas, pendientes de la
//           playa/terreno transitable (< 40°), distancia al faro, separación entre islas y presupuesto de tris.
//   Capture: genera la semilla de la config (o CaptureSeed) y guarda docs/adjuntos/islas-procedurales.png.
// Abre Mar.unity y la vuelve a abrir sin guardar (la escena queda intacta). Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Islands/IslandFieldVerify.cs" --entry "IslandFieldVerify.Verify" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   (--entry "IslandFieldVerify.Capture" para la captura)

using System.IO;
using System.Linq;
using FaroALaDeriva.World.Islands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class IslandFieldVerify
{
    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
    const string ConfigPath = "Assets/_Game/Data/World/IslandGenConfig.asset";
    const string Out = "docs/adjuntos/";
    const int Seeds = 300;
    public static int CaptureSeed = 0; // 0 = fixedSeed de la config

    public static string Verify()
    {
        var log = new System.Text.StringBuilder();
        var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        var holder = new GameObject("TmpIslands").transform;
        try
        {
            int minCount = int.MaxValue, maxCount = 0, maxTris = 0, slopeFails = 0, clearFails = 0, gapFails = 0, hashFails = 0;
            int minMarkers = int.MaxValue, minEnemy = int.MaxValue;
            float maxSlope = 0f, minFaroDist = float.MaxValue, maxShoreDist = 0f, minShoreDist = float.MaxValue;
            var countHist = new int[10];
            for (var seed = 1; seed <= Seeds; seed++)
            {
                var a = IslandGenerator.Generate(seed, config, holder, false);
                var hashA = a.Hash;
                Clear(holder, a);
                var b = IslandGenerator.Generate(seed, config, holder, false);
                if (b.Hash != hashA) hashFails++;
                var n = b.Islands.Count;
                countHist[Mathf.Min(n, 9)]++;
                minCount = Mathf.Min(minCount, n);
                maxCount = Mathf.Max(maxCount, n);
                maxTris = Mathf.Max(maxTris, b.Triangles);
                foreach (var island in b.Islands)
                {
                    var baseMesh = island.transform.Find("Base").GetComponent<MeshFilter>().sharedMesh;
                    var v = baseMesh.vertices;
                    var tris = Enumerable.Range(0, baseMesh.subMeshCount).SelectMany(s => baseMesh.GetTriangles(s)).ToArray();
                    var localMin = float.MaxValue;
                    for (var i = 0; i < tris.Length; i += 3)
                    {
                        var p0 = island.transform.TransformPoint(v[tris[i]]);
                        var p1 = island.transform.TransformPoint(v[tris[i + 1]]);
                        var p2 = island.transform.TransformPoint(v[tris[i + 2]]);
                        var centroid = (p0 + p1 + p2) / 3f;
                        // Zona transitable: desde el fondo de la playa sumergida hacia arriba
                        if (centroid.y > -config.underwaterBeachDepth + 0.05f)
                        {
                            var normal = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                            var slope = Vector3.Angle(normal, Vector3.up);
                            maxSlope = Mathf.Max(maxSlope, slope);
                            if (slope >= 40f) slopeFails++;
                            var flat = new Vector2(centroid.x, centroid.z).magnitude;
                            localMin = Mathf.Min(localMin, flat);
                        }
                    }
                    minFaroDist = Mathf.Min(minFaroDist, localMin);
                    if (localMin < config.lighthouseClearRadius) clearFails++;
                    // Orilla (anillo a y=0) más cercana al faro
                    var shore = float.MaxValue;
                    foreach (var vert in v)
                    {
                        if (Mathf.Abs(vert.y) > 0.001f) continue;
                        var w = island.transform.TransformPoint(vert);
                        shore = Mathf.Min(shore, new Vector2(w.x, w.z).magnitude - config.lighthouseRadius);
                    }
                    minShoreDist = Mathf.Min(minShoreDist, shore);
                    maxShoreDist = Mathf.Max(maxShoreDist, shore);
                    minMarkers = Mathf.Min(minMarkers, island.Markers.Count);
                    minEnemy = Mathf.Min(minEnemy, island.Markers.Count(m => m.Type == IslandMarkerType.EnemySpawn));
                }
                for (var i = 0; i < n; i++)
                for (var j = i + 1; j < n; j++)
                {
                    var d = Vector3.Distance(b.Islands[i].transform.position, b.Islands[j].transform.position);
                    if (d < b.Islands[i].Radius + b.Islands[j].Radius + 2f) gapFails++;
                }
                Clear(holder, b);
            }
            log.AppendLine($"Semillas 1..{Seeds}: islas {minCount}-{maxCount} (hist {string.Join(",", countHist)}), tris máx {maxTris}");
            log.AppendLine($"Hash distinto al repetir: {hashFails}");
            log.AppendLine($"Pendiente máx transitable {maxSlope:F1}° (>=40°: {slopeFails} tris)");
            log.AppendLine($"Terreno transitable más cercano al faro {minFaroDist:F1} m (fallos < clear: {clearFails})");
            log.AppendLine($"Orilla más cercana al borde del faro: min {minShoreDist:F1} m, máx {maxShoreDist:F1} m");
            log.AppendLine($"Solapes entre islas: {gapFails}; marcadores mín por isla {minMarkers}, EnemySpawn mín {minEnemy}");

            var sample = IslandGenerator.Generate(config.fixedSeed, config, holder, false);
            log.AppendLine($"Semilla {config.fixedSeed}: hash=0x{sample.Hash:X16} {sample.Summary}");
            Clear(holder, sample);
        }
        finally
        {
            Object.DestroyImmediate(holder.gameObject);
        }
        return log.ToString();
    }

    static void Clear(Transform holder, IslandGenerationResult result)
    {
        foreach (Transform child in holder.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
        foreach (var mesh in result.Meshes) Object.DestroyImmediate(mesh);
    }

    public static string Capture()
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
            var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
            var seed = CaptureSeed != 0 ? CaptureSeed : config.fixedSeed;
            var holder = new GameObject("TmpIslands").transform;
            var result = IslandGenerator.Generate(seed, config, holder, false);
            log.AppendLine($"seed={seed} hash=0x{result.Hash:X16} {result.Summary}");

            var tmp = new GameObject("TmpCaptureCam");
            tmp.transform.position = new Vector3(-38f, 30f, -52f);
            tmp.transform.LookAt(new Vector3(4f, -2f, 6f));
            var cam = tmp.AddComponent<Camera>();
            cam.fieldOfView = 60f; cam.farClipPlane = 1000f; cam.nearClipPlane = 0.3f;
            var data = tmp.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            log.AppendLine(Shot(cam, "islas-procedurales.png"));
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // descarta lo temporal
        }
        return log.ToString();
    }

    static string Shot(Camera cam, string file)
    {
        int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        var prevAsync = ShaderUtil.allowAsyncCompilation;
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
        Object.DestroyImmediate(rt);
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Out + file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return Out + file;
    }
}
