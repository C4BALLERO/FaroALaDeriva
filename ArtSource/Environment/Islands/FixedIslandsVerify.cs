// Faro a la Deriva - F3-11. Comprobación de las islas fijas de la Zona 1 junto al generador procedural (en edición, sin red).
//   Verify: N semillas -> determinismo (hash repetido), islas fijas en su sitio con los índices 0..1, procedurales sin
//           solaparse con ellas, nodos (fijas primero, total <= MaxNodes), restos fuera de las fijas, pendientes
//           transitables < 40°, distancia al faro, alcance a nado desde la rampa, cofres e historia.
//   Preview: render en edición de cada isla fija (para revisar; la captura de la doc es en Play).
// No guarda nada. Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Islands/FixedIslandsVerify.cs" --entry "FixedIslandsVerify.Verify" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300

using System.IO;
using System.Linq;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class FixedIslandsVerify
{
    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
    const string ConfigPath = "Assets/_Game/Data/World/IslandGenConfig.asset";
    const string LayoutPath = "Assets/_Game/Data/ResourceNodes/ResourceNodeLayout.asset";
    public static int Seeds = 100;
    public static string PreviewDir = "Temp/FixedIslandsPreview";

    public static string Verify()
    {
        var log = new System.Text.StringBuilder();
        var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        var layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
        var fixedSlots = config.fixedIslands.Where(s => s.prefab != null).ToArray();
        var holder = new GameObject("TmpIslands").transform;
        var sea = new GameObject("TmpSea").transform;
        try
        {
            int hashFails = 0, nodeHashFails = 0, fixedFails = 0, gapFails = 0, debrisFails = 0, idFails = 0, capHits = 0;
            int minProc = int.MaxValue, maxProc = 0, maxNodes = 0, maxTris = 0;
            var hist = new int[10];
            float minGap = float.MaxValue;
            for (var seed = 1; seed <= Seeds; seed++)
            {
                var a = IslandGenerator.Generate(seed, config, holder, false);
                var pa = ResourceNodePlacer.Place(seed, a.Islands, config, layout, sea);
                var hashA = a.Hash; var nodeHashA = pa.Hash;
                Clear(holder, sea, a);
                var b = IslandGenerator.Generate(seed, config, holder, false);
                var pb = ResourceNodePlacer.Place(seed, b.Islands, config, layout, sea);
                if (b.Hash != hashA) hashFails++;
                if (pb.Hash != nodeHashA) nodeHashFails++;
                maxTris = Mathf.Max(maxTris, b.Triangles);
                // Fijas: primeras, en su sitio
                for (var i = 0; i < fixedSlots.Length; i++)
                {
                    var island = b.Islands[i];
                    var f = island.GetComponent<FixedIsland>();
                    var p = island.transform.position;
                    if (f == null || island.Index != i || f.IslandId != fixedSlots[i].prefab.IslandId
                        || Vector2.Distance(new Vector2(p.x, p.z), fixedSlots[i].position) > 0.001f) fixedFails++;
                }
                var proc = b.Islands.Count - fixedSlots.Length;
                minProc = Mathf.Min(minProc, proc); maxProc = Mathf.Max(maxProc, proc);
                hist[Mathf.Clamp(proc, 0, 9)]++;
                // Procedurales lejos de las fijas
                for (var i = fixedSlots.Length; i < b.Islands.Count; i++)
                {
                    var pi = b.Islands[i];
                    for (var j = 0; j < fixedSlots.Length; j++)
                    {
                        var f = b.Islands[j].GetComponent<FixedIsland>();
                        var gap = Vector3.Distance(pi.transform.position, b.Islands[j].transform.position)
                                  - pi.Radius * (1f + config.shoreIrregularity) - f.MaxShoreRadius;
                        minGap = Mathf.Min(minGap, gap);
                        if (gap < config.minShoreGap - 0.01f) gapFails++;
                    }
                }
                // Nodos: los de las fijas primero, NodeId seguidos
                maxNodes = Mathf.Max(maxNodes, pb.Nodes.Count);
                if (pb.Nodes.Count >= ResourceNodeRegistry.MaxNodes) capHits++;
                var fixedNodes = fixedSlots.Sum(s => s.prefab.ResourceNodes.Count);
                for (var k = 0; k < pb.Nodes.Count; k++)
                {
                    if (pb.Nodes[k].NodeId != k) idFails++;
                    if (k < fixedNodes && pb.Nodes[k].IslandIndex >= fixedSlots.Length) idFails++;
                }
                foreach (var node in pb.Nodes.Where(n => n.NodeType == ResourceNodeType.FloatingDebris))
                {
                    for (var j = 0; j < fixedSlots.Length; j++)
                    {
                        var f = b.Islands[j].GetComponent<FixedIsland>();
                        var c = b.Islands[j].transform.position;
                        if (Vector2.Distance(new Vector2(node.RestPosition.x, node.RestPosition.z), new Vector2(c.x, c.z))
                            < f.MaxShoreRadius + layout.debrisShoreClearance - 0.01f) debrisFails++;
                    }
                }
                Clear(holder, sea, b);
            }
            log.AppendLine($"Semillas 1..{Seeds}: procedurales {minProc}-{maxProc} (hist {string.Join(",", hist)}), tris máx {maxTris}");
            log.AppendLine($"Hash islas distinto al repetir: {hashFails}; hash nodos distinto: {nodeHashFails}; fijas fuera de sitio: {fixedFails}");
            log.AppendLine($"Separación procedural-fija: mín {minGap:F1} m (fallos < {config.minShoreGap}: {gapFails})");
            log.AppendLine($"Nodos: máx {maxNodes}/{ResourceNodeRegistry.MaxNodes} (llenos: {capHits}); NodeId mal: {idFails}; restos dentro de una fija: {debrisFails}");

            // Geometría de cada fija (con la semilla de la config)
            var sample = IslandGenerator.Generate(config.fixedSeed, config, holder, false);
            var placed = ResourceNodePlacer.Place(config.fixedSeed, sample.Islands, config, layout, sea);
            log.AppendLine($"Semilla {config.fixedSeed}: hash=0x{sample.Hash:X16} {sample.Summary}");
            log.AppendLine($"  nodos hash=0x{placed.Hash:X16} {placed.Summary}");
            for (var i = 0; i < fixedSlots.Length; i++) log.AppendLine(CheckFixed(sample.Islands[i], config));
            Clear(holder, sea, sample);
        }
        finally
        {
            Object.DestroyImmediate(holder.gameObject);
            Object.DestroyImmediate(sea.gameObject);
        }
        return log.ToString();
    }

    static string CheckFixed(ProceduralIsland island, IslandGenConfig config)
    {
        var f = island.GetComponent<FixedIsland>();
        var t = island.transform;
        var mesh = t.Find("Base").GetComponent<MeshFilter>().sharedMesh;
        var v = mesh.vertices;
        var tris = Enumerable.Range(0, mesh.subMeshCount).SelectMany(s => mesh.GetTriangles(s)).ToArray();
        float maxSlope = 0f, minFaro = float.MaxValue, swim = float.MaxValue;
        var steep = 0; var steepAt = "";
        var hull = config.lighthouseSwimAroundRadius;
        for (var i = 0; i < tris.Length; i += 3)
        {
            var p0 = t.TransformPoint(v[tris[i]]); var p1 = t.TransformPoint(v[tris[i + 1]]); var p2 = t.TransformPoint(v[tris[i + 2]]);
            var c = (p0 + p1 + p2) / 3f;
            minFaro = Mathf.Min(minFaro, new Vector2(c.x, c.z).magnitude);
            // Transitable: por encima de 0,7 m de profundidad (el nadador sale del agua ahí)
            if (c.y > -0.7f)
            {
                var slope = Vector3.Angle(Vector3.Cross(p1 - p0, p2 - p0).normalized, Vector3.up);
                maxSlope = Mathf.Max(maxSlope, slope);
                if (slope >= 40f) { steep++; if (steep <= 3) steepAt += $" ({c.x:F1},{c.y:F2},{c.z:F1}){slope:F0}°"; }
                // Nado desde la rampa hasta donde ya se hace pie (línea recta que no cruce el casco)
                var a = config.rampExit; var bb = new Vector2(c.x, c.z);
                var ab = bb - a;
                var u = Mathf.Clamp01(-Vector2.Dot(a, ab) / ab.sqrMagnitude);
                if ((a + ab * u).magnitude >= hull) swim = Mathf.Min(swim, ab.magnitude);
            }
        }
        var chests = f.Chests.Count(c => c != null);
        var story = f.Story != null ? f.Story.transform.position : Vector3.zero;
        var chestText = string.Join(" ", f.Chests.Where(c => c != null).Select(c => $"({c.transform.position.x:F1},{c.transform.position.y:F2},{c.transform.position.z:F1})"));
        var markers = string.Join(",", island.Markers.GroupBy(m => m.Type).Select(g => $"{g.Key}x{g.Count()}"));
        var nodes = string.Join(",", f.ResourceNodes.GroupBy(n => n.NodeType).Select(g => $"{g.Key}x{g.Count()}"));
        return $"  [{island.Index}] {f.IslandId}: centro ({t.position.x:F1},{t.position.z:F1}) a {new Vector2(t.position.x, t.position.z).magnitude:F1} m del faro; " +
               $"orilla {f.MinShoreRadius:F1}-{f.MaxShoreRadius:F1} (media {f.WaterlineRadius:F1}), huella {f.FootprintRadius:F1}; " +
               $"terreno más cercano al faro {minFaro:F1} m (límite {config.lighthouseClearRadius}); pendiente transitable máx {maxSlope:F1}° (>=40°: {steep}{steepAt}); " +
               $"nado desde la rampa {swim:F1} m (máx {config.maxSwimDistance}); nodos {nodes}; cofres {chests} {chestText}; " +
               $"historia ({story.x:F1},{story.y:F2},{story.z:F1}) '{f.Story?.StoryId}'; marcadores {markers}";
    }

    static void Clear(Transform holder, Transform sea, IslandGenerationResult result)
    {
        foreach (Transform child in holder.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
        foreach (Transform child in sea.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
        foreach (var mesh in result.Meshes) Object.DestroyImmediate(mesh);
    }

    // Render en edición (Mar.unity, semilla de la config) de cada isla fija desde varios puntos. Solo para revisar.
    public static string Preview()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var log = new System.Text.StringBuilder();
        try
        {
            var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
            var layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
            var holder = new GameObject("TmpIslands").transform;
            var sea = new GameObject("TmpSea").transform;
            var result = IslandGenerator.Generate(config.fixedSeed, config, holder, false);
            ResourceNodePlacer.Place(config.fixedSeed, result.Islands, config, layout, sea);
            log.AppendLine(result.Summary);
            var tmp = new GameObject("TmpCaptureCam");
            var cam = tmp.AddComponent<Camera>();
            cam.fieldOfView = 55f; cam.farClipPlane = 1000f; cam.nearClipPlane = 0.3f;
            var data = tmp.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            // Vista general desde encima del faro
            tmp.transform.position = new Vector3(-30f, 55f, -20f);
            tmp.transform.LookAt(new Vector3(20f, 0f, -5f));
            log.AppendLine(Shot(cam, "preview-general.png"));
            for (var i = 0; i < config.fixedIslands.Length; i++)
            {
                var island = result.Islands[i];
                var c = island.transform.position;
                var toFaro = (-c).normalized;
                tmp.transform.position = c + toFaro * 30f + Vector3.up * 16f;
                tmp.transform.LookAt(c + Vector3.up * 0.5f);
                log.AppendLine(Shot(cam, $"preview-{i}-desde-faro.png"));
                tmp.transform.position = c + Vector3.up * 42f + toFaro * 6f;
                tmp.transform.LookAt(c);
                log.AppendLine(Shot(cam, $"preview-{i}-cenital.png"));
            }
        }
        finally
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Bootstrap.unity", OpenSceneMode.Single);
        }
        return log.ToString();
    }

    static string Shot(Camera cam, string file)
    {
        int w = 1280, h = 720;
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
        Directory.CreateDirectory(PreviewDir);
        var path = Path.Combine(PreviewDir, file);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return path;
    }
}
