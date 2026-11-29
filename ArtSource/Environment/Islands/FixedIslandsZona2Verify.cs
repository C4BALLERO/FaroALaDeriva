// Faro a la Deriva - F4-05. Comprobación de las islas fijas de la Zona 2 (Ruinas y Mina del Tío) con el generador.
//   Verify(seeds): semillas base 1..N -> semilla de la Zona 2 (la misma mezcla que IslandField.SeedForZone), islas y
//     nodos generados dos veces alrededor de un centro desplazado: determinismo (hash de islas y de nodos), fijas en su
//     sitio con los índices 0 y 1, procedurales a >= minShoreGap de las fijas, 4-6 procedurales, nodos (fijas primero,
//     total <= MaxNodes), restos fuera de las fijas; y, por isla fija, pendientes transitables < 40°, radio libre del
//     faro, nado desde la rampa, triángulos LOD0, materiales, nodos, cofres, historia y altar.
//   Preview(file, vista): render en edición (sin Play, sin niebla) para revisar. vista: 0 ruinas, 1 mina, 2 altar.
//   Shot(file, x, y, z, lx, ly, lz): en Play, renderiza con una cámara temporal (luz y niebla del momento) y guarda
//     docs/adjuntos/<file>.
// No guarda nada. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Islands/FixedIslandsZona2Verify.cs" --entry "FixedIslandsZona2Verify.Verify" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 600

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using FaroALaDeriva.World.Zones;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class FixedIslandsZona2Verify
{
    const string CatalogPath = "Assets/_Game/Data/World/Zones/ZoneCatalog.asset";
    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
    const string Out = "docs/adjuntos/";
    public static int ForceLod = -1;     // depuración de Preview: fuerza un LOD en las piezas (-1 = normal)

    public static string Verify(int seeds = 300)
    {
        var log = new System.Text.StringBuilder();
        var zone = AssetDatabase.LoadAssetAtPath<ZoneCatalog>(CatalogPath).Get(2);
        var config = zone.islands;
        var layout = zone.resources;
        var slots = config.fixedIslands.Where(s => s.prefab != null).ToArray();
        var origin = new Vector2(34.2f, 94f);
        var holder = new GameObject("TmpZ2F").transform;
        holder.position = new Vector3(origin.x, 0f, origin.y);
        var sea = new GameObject("TmpZ2FSea").transform;
        try
        {
            int hashFails = 0, nodeHashFails = 0, fixedFails = 0, gapFails = 0, debrisFails = 0, idFails = 0, capHits = 0;
            int minProc = int.MaxValue, maxProc = 0, maxNodes = 0, minMetal = int.MaxValue, maxMetal = 0, maxTris = 0;
            var hist = new int[10];
            var minGap = float.MaxValue;
            for (var s = 1; s <= seeds; s++)
            {
                var seed = ZoneSeed(s, 2, zone.seedSalt);
                var a = IslandGenerator.Generate(seed, config, holder, false);
                var pa = ResourceNodePlacer.Place(seed, a.Islands, config, layout, sea, origin);
                var hashA = a.Hash; var nodeHashA = pa.Hash;
                Clear(holder, sea, a);
                var b = IslandGenerator.Generate(seed, config, holder, false);
                var pb = ResourceNodePlacer.Place(seed, b.Islands, config, layout, sea, origin);
                if (b.Hash != hashA) hashFails++;
                if (pb.Hash != nodeHashA) nodeHashFails++;
                maxTris = Mathf.Max(maxTris, b.Triangles);
                for (var i = 0; i < slots.Length; i++)
                {
                    var island = b.Islands[i];
                    var f = island.GetComponent<FixedIsland>();
                    var p = island.transform.position;
                    if (f == null || island.Index != i || f.IslandId != slots[i].prefab.IslandId
                        || Vector2.Distance(new Vector2(p.x, p.z), origin + slots[i].position) > 0.001f) fixedFails++;
                }
                var proc = b.Islands.Count - slots.Length;
                minProc = Mathf.Min(minProc, proc); maxProc = Mathf.Max(maxProc, proc);
                hist[Mathf.Clamp(proc, 0, 9)]++;
                for (var i = slots.Length; i < b.Islands.Count; i++)
                {
                    var pi = b.Islands[i];
                    for (var j = 0; j < slots.Length; j++)
                    {
                        var f = b.Islands[j].GetComponent<FixedIsland>();
                        var gap = Vector3.Distance(pi.transform.position, b.Islands[j].transform.position)
                                  - pi.Radius * (1f + config.shoreIrregularity) - f.MaxShoreRadius;
                        minGap = Mathf.Min(minGap, gap);
                        if (gap < config.minShoreGap - 0.01f) gapFails++;
                    }
                }
                maxNodes = Mathf.Max(maxNodes, pb.Nodes.Count);
                minMetal = Mathf.Min(minMetal, pb.Metal); maxMetal = Mathf.Max(maxMetal, pb.Metal);
                if (pb.Nodes.Count >= ResourceNodeRegistry.MaxNodes) capHits++;
                var fixedNodes = slots.Sum(sl => sl.prefab.ResourceNodes.Count);
                for (var k = 0; k < pb.Nodes.Count; k++)
                {
                    if (pb.Nodes[k].NodeId != k) idFails++;
                    if (k < fixedNodes && pb.Nodes[k].IslandIndex >= slots.Length) idFails++;
                }
                foreach (var node in pb.Nodes.Where(n => n.NodeType == ResourceNodeType.FloatingDebris && n.IslandIndex < 0))
                {
                    for (var j = 0; j < slots.Length; j++)
                    {
                        var f = b.Islands[j].GetComponent<FixedIsland>();
                        var c = b.Islands[j].transform.position;
                        if (Vector2.Distance(new Vector2(node.RestPosition.x, node.RestPosition.z), new Vector2(c.x, c.z))
                            < f.MaxShoreRadius + layout.debrisShoreClearance - 0.01f) debrisFails++;
                    }
                }
                Clear(holder, sea, b);
            }
            log.AppendLine($"Zona 2, semillas base 1..{seeds}, centro ({origin.x}, {origin.y}): procedurales {minProc}-{maxProc} (hist {string.Join(",", hist)}), tris máx por campo {maxTris}");
            log.AppendLine($"Hash islas distinto al repetir: {hashFails}; hash nodos distinto: {nodeHashFails}; fijas fuera de sitio: {fixedFails}");
            log.AppendLine($"Separación procedural-fija: mín {minGap:F1} m (fallos < {config.minShoreGap}: {gapFails})");
            log.AppendLine($"Nodos: máx {maxNodes}/{ResourceNodeRegistry.MaxNodes} (llenos: {capHits}); NodeId mal: {idFails}; restos dentro de una fija: {debrisFails}; vetas de metal por partida {minMetal}-{maxMetal}");
            var sample = IslandGenerator.Generate(ZoneSeed(12345, 2, zone.seedSalt), config, holder, false);
            var placed = ResourceNodePlacer.Place(sample.Seed, sample.Islands, config, layout, sea, origin);
            log.AppendLine($"Semilla base 12345 -> {sample.Seed}: hash=0x{sample.Hash:X16} {sample.Summary}");
            log.AppendLine($"  nodos hash=0x{placed.Hash:X16} {placed.Summary}");
            for (var i = 0; i < slots.Length; i++) log.AppendLine(CheckFixed(sample.Islands[i], config, origin));
            Clear(holder, sea, sample);
        }
        finally
        {
            Object.DestroyImmediate(holder.gameObject);
            Object.DestroyImmediate(sea.gameObject);
        }
        return log.ToString();
    }

    static string CheckFixed(ProceduralIsland island, IslandGenConfig config, Vector2 origin)
    {
        var f = island.GetComponent<FixedIsland>();
        var t = island.transform;
        var mesh = t.Find("Base").GetComponent<MeshFilter>().sharedMesh;
        var v = mesh.vertices;
        var tris = Enumerable.Range(0, mesh.subMeshCount).SelectMany(s => mesh.GetTriangles(s)).ToArray();
        float maxSlope = 0f, minFaro = float.MaxValue, swim = float.MaxValue;
        var steep = 0;
        var ramp = origin + config.rampExit;
        for (var i = 0; i < tris.Length; i += 3)
        {
            var p0 = t.TransformPoint(v[tris[i]]); var p1 = t.TransformPoint(v[tris[i + 1]]); var p2 = t.TransformPoint(v[tris[i + 2]]);
            var c = (p0 + p1 + p2) / 3f;
            var flat = new Vector2(c.x, c.z);
            minFaro = Mathf.Min(minFaro, (flat - origin).magnitude);
            if (c.y > -0.7f)
            {
                var slope = Vector3.Angle(Vector3.Cross(p1 - p0, p2 - p0).normalized, Vector3.up);
                maxSlope = Mathf.Max(maxSlope, slope);
                if (slope >= 40f) steep++;
                var ab = flat - ramp;
                var u = Mathf.Clamp01(-Vector2.Dot(ramp - origin, ab) / ab.sqrMagnitude);
                if ((ramp - origin + ab * u).magnitude >= config.lighthouseSwimAroundRadius) swim = Mathf.Min(swim, ab.magnitude);
            }
        }
        // Triángulos LOD0 de todo lo visible (piezas sin sus LOD1, nodos llenos, cofre y altar) y materiales distintos
        var lod0 = 0;
        var materials = new HashSet<Material>();
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.name == "LOD1" || r.name.Contains("Agotado") || r.transform.parent != null && r.transform.parent.name == "LOD1") continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var inactive = !r.gameObject.activeSelf;
            if (inactive) continue;
            for (var s = 0; s < mf.sharedMesh.subMeshCount; s++) lod0 += (int)mf.sharedMesh.GetIndexCount(s) / 3;
            foreach (var m in r.sharedMaterials) if (m != null) materials.Add(m);
        }
        var altar = t.GetComponentInChildren<TioAltarSite>(true);
        var altarText = altar == null ? "sin altar" :
            $"altar '{altar.AltarId}' ancla ({altar.TioAnchor.position.x:F1},{altar.TioAnchor.position.y:F2},{altar.TioAnchor.position.z:F1}) " +
            $"mirando {altar.TioAnchor.forward.x:F2},{altar.TioAnchor.forward.z:F2}, colliders {altar.GetComponents<Collider>().Length}, luz {altar.CandleLight != null}, placeholder {altar.Placeholder != null}";
        var nodes = string.Join(",", f.ResourceNodes.GroupBy(n => n.Data != null ? n.Data.name : n.NodeType.ToString()).Select(gr => $"{gr.Key}x{gr.Count()}"));
        var markers = string.Join(",", island.Markers.GroupBy(m => m.Type).Select(gr => $"{gr.Key}x{gr.Count()}"));
        var chests = string.Join(" ", f.Chests.Where(c => c != null).Select(c => $"{c.name}({c.transform.position.x:F1},{c.transform.position.y:F2},{c.transform.position.z:F1})"));
        return $"  [{island.Index}] {f.IslandId} '{f.DisplayName}' zona {f.Zone}: centro a {(new Vector2(t.position.x, t.position.z) - origin).magnitude:F1} m del faro; " +
               $"orilla {f.MinShoreRadius:F1}-{f.MaxShoreRadius:F1} (media {f.WaterlineRadius:F1}), huella {f.FootprintRadius:F1}; " +
               $"terreno más cercano al faro {minFaro:F1} m (límite {config.lighthouseClearRadius}); pendiente transitable máx {maxSlope:F1}° (>=40°: {steep}); " +
               $"nado desde la rampa {swim:F1} m (máx {config.maxSwimDistance}); LOD0 {lod0} tris; {materials.Count} materiales ({string.Join(", ", materials.Select(m => m.name).OrderBy(n => n))}); " +
               $"nodos {nodes}; cofres {chests}; historia '{f.Story?.StoryId}'; marcadores {markers}; {altarText}";
    }

    // Igual que IslandField.SeedForZone (con la sal del ZoneProfile).
    static int ZoneSeed(int baseSeed, int zone, int salt)
    {
        if (zone <= 1) return baseSeed;
        var mixed = (int)(new IslandRandom(baseSeed).Fork(0x2A0E + zone * 7919 + salt).NextULong() & 0x7FFFFFFF);
        if (mixed == baseSeed) mixed ^= 0x5A5A5A5;
        return mixed == 0 ? 1 : mixed;
    }

    static void Clear(Transform holder, Transform sea, IslandGenerationResult result)
    {
        foreach (Transform child in holder.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
        foreach (Transform child in sea.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
        foreach (var mesh in result.Meshes) Object.DestroyImmediate(mesh);
    }

    // Render en edición de la isla fija n (0 ruinas, 1 mina; 2 = altar de la mina por dentro) en Temp/. Sin niebla.
    public static string Preview(string file, int view) => PreviewAt(file, view, float.NaN, 0f, 0f, 0f, 0f, 0f);

    // Igual, con el ojo y el punto de mira en coordenadas locales de la isla (vista 0 o 1).
    public static string PreviewLod(string file, int view, int lod)
    {
        ForceLod = lod;
        try { return PreviewAt(file, view, -14f, 11f, -24f, 0f, 1.5f, 1f); }
        finally { ForceLod = -1; }
    }

    public static string PreviewAt(string file, int view, float ex, float ey, float ez, float lx, float ly, float lz)
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: escena con cambios";
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        try
        {
            var zone = AssetDatabase.LoadAssetAtPath<ZoneCatalog>(CatalogPath).Get(2);
            var holder = new GameObject("TmpZ2FPreview").transform;
            var result = IslandGenerator.Generate(ZoneSeed(12345, 2, zone.seedSalt), zone.islands, holder, false);
            var sea = new GameObject("TmpZ2FPreviewSea").transform;
            ResourceNodePlacer.Place(result.Seed, result.Islands, zone.islands, zone.resources, sea, Vector2.zero);
            RenderSettings.fog = false;
            var island = result.Islands[Mathf.Min(view, 1)].transform;
            Vector3 eye, look;
            if (view == 2)
            {
                var altar = island.GetComponentInChildren<TioAltarSite>();
                eye = altar.transform.TransformPoint(new Vector3(0.6f, 1.6f, -3.6f));
                look = altar.transform.TransformPoint(new Vector3(0f, 0.8f, 0.3f));
            }
            else if (!float.IsNaN(ex))
            {
                eye = island.TransformPoint(new Vector3(ex, ey, ez));
                look = island.TransformPoint(new Vector3(lx, ly, lz));
            }
            else
            {
                eye = island.TransformPoint(new Vector3(-14f, 11f, -24f));
                look = island.TransformPoint(new Vector3(0f, 1.5f, 1f));
            }
            if (ForceLod >= 0) foreach (var g in island.GetComponentsInChildren<LODGroup>()) g.ForceLOD(ForceLod);
            return result.Summary + " | " + Render("Temp/" + file, eye, look);
        }
        finally
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }

    // En Play: captura con la luz, la niebla y el post del momento a docs/adjuntos/<file>.
    public static string Shot(string file, float x, float y, float z, float lx, float ly, float lz)
    {
        Directory.CreateDirectory(Out);
        return Render(Out + file, new Vector3(x, y, z), new Vector3(lx, ly, lz));
    }

    static string Render(string path, Vector3 eye, Vector3 look)
    {
        var go = new GameObject("TmpZ2FShotCam");
        try
        {
            go.transform.position = eye;
            go.transform.LookAt(look);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1000f;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            var prevAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            cam.Render();
            cam.Render();
            ShaderUtil.allowAsyncCompilation = prevAsync;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
