// Faro a la Deriva - F4-04: comprobación de las islas de la Zona 2 y capturas del paso de zona.
//   Verify(): 300 semillas base → semilla de la Zona 2 (la misma mezcla que IslandField.SeedForZone), islas generadas
//     dos veces alrededor de un centro desplazado: determinismo, número de islas, biomas, piezas, triángulos, pendientes,
//     radio libre del faro y vetas de metal por semilla. Sin Play.
//   Shot(file, x, y, z, lx, ly, lz): en Play, renderiza con una cámara temporal (niebla, luz y post del momento) y guarda
//     docs/adjuntos/<file>.
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Zones/ZonesVerify.cs" --entry "ZonesVerify.Verify" ...
// Vive fuera de Assets/.

using System.IO;
using System.Linq;
using System.Text;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using FaroALaDeriva.World.Zones;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class ZonesVerify
{
    const string CatalogPath = "Assets/_Game/Data/World/Zones/ZoneCatalog.asset";
    const string Out = "docs/adjuntos/";

    public static string Verify(int seeds = 300)
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ZoneCatalog>(CatalogPath);
        var zone = catalog.Get(2);
        var config = zone.islands;
        var layout = zone.resources;
        var origin = new Vector2(34.2f, 94f); // borde típico de la Zona 1 (rumbo 20°, 100 m)
        var holder = new GameObject("TmpZ2").transform;
        holder.position = new Vector3(origin.x, 0f, origin.y);
        var sea = new GameObject("TmpZ2Sea").transform;
        var sb = new StringBuilder();
        try
        {
            int hashFails = 0, minCount = int.MaxValue, maxCount = 0, maxTris = 0, slopeFails = 0, clearFails = 0;
            int ruins = 0, wrecks = 0, tropical = 0, minMetal = int.MaxValue, maxMetal = 0, totalMetal = 0, minNodes = int.MaxValue;
            int metalZeroSeeds = 0, maxNodes = 0;
            float maxSlope = 0f, minFaro = float.MaxValue;
            var kinds = new int[16];
            for (var s = 1; s <= seeds; s++)
            {
                var seed = ZoneSeed(s, 2, zone.seedSalt);
                var a = IslandGenerator.Generate(seed, config, holder, false);
                var hashA = a.Hash;
                Clear(holder, sea, a);
                var b = IslandGenerator.Generate(seed, config, holder, false);
                if (b.Hash != hashA) hashFails++;
                minCount = Mathf.Min(minCount, b.Islands.Count);
                maxCount = Mathf.Max(maxCount, b.Islands.Count);
                maxTris = Mathf.Max(maxTris, b.Triangles);
                foreach (var island in b.Islands)
                {
                    if (island.Biome == IslandBiome.SunkenRuins) ruins++;
                    else if (island.Biome == IslandBiome.ShipGraveyard) wrecks++;
                    else tropical++;
                    foreach (var piece in island.GetComponentsInChildren<IslandPiece>()) kinds[(int)piece.Kind]++;
                    var baseMesh = island.transform.Find("Base").GetComponent<MeshFilter>().sharedMesh;
                    var v = baseMesh.vertices;
                    var tris = Enumerable.Range(0, baseMesh.subMeshCount).SelectMany(m => baseMesh.GetTriangles(m)).ToArray();
                    for (var i = 0; i < tris.Length; i += 3)
                    {
                        var p0 = island.transform.TransformPoint(v[tris[i]]);
                        var p1 = island.transform.TransformPoint(v[tris[i + 1]]);
                        var p2 = island.transform.TransformPoint(v[tris[i + 2]]);
                        var c = (p0 + p1 + p2) / 3f;
                        if (c.y <= -config.underwaterBeachDepth + 0.05f) continue;
                        var slope = Vector3.Angle(Vector3.Cross(p1 - p0, p2 - p0).normalized, Vector3.up);
                        maxSlope = Mathf.Max(maxSlope, slope);
                        if (slope >= 40f) slopeFails++;
                        var flat = (new Vector2(c.x, c.z) - origin).magnitude;
                        minFaro = Mathf.Min(minFaro, flat);
                        if (flat < config.lighthouseClearRadius) clearFails++;
                    }
                }
                var nodes = ResourceNodePlacer.Place(seed, b.Islands, config, layout, sea, origin);
                minMetal = Mathf.Min(minMetal, nodes.Metal);
                maxMetal = Mathf.Max(maxMetal, nodes.Metal);
                totalMetal += nodes.Metal;
                if (nodes.Metal == 0) metalZeroSeeds++;
                minNodes = Mathf.Min(minNodes, nodes.Nodes.Count);
                maxNodes = Mathf.Max(maxNodes, nodes.Nodes.Count);
                Clear(holder, sea, b);
            }
            sb.AppendLine($"Zona 2, semillas base 1..{seeds}, centro ({origin.x}, {origin.y}): islas {minCount}-{maxCount}, tris máx {maxTris}");
            sb.AppendLine($"Hash distinto al repetir: {hashFails}");
            sb.AppendLine($"Biomas: ruinas {ruins}, cementerio {wrecks}, tropical {tropical}");
            sb.AppendLine("Piezas: " + string.Join(", ", System.Enum.GetValues(typeof(IslandPieceKind)).Cast<IslandPieceKind>()
                .Where(k => kinds[(int)k] > 0).Select(k => $"{k} {kinds[(int)k]}")));
            sb.AppendLine($"Pendiente máx transitable {maxSlope:F1}° (>=40°: {slopeFails}); terreno más cercano al faro {minFaro:F1} m (fallos {clearFails})");
            sb.AppendLine($"Nodos por semilla {minNodes}-{maxNodes} (máx {ResourceNodeRegistry.MaxNodes}); vetas de metal {minMetal}-{maxMetal}, media {totalMetal / (float)seeds:F1}, semillas sin metal {metalZeroSeeds}");
            var sample = IslandGenerator.Generate(ZoneSeed(12345, 2, zone.seedSalt), config, holder, false);
            sb.AppendLine($"Semilla base 12345 → {ZoneSeed(12345, 2, zone.seedSalt)}: hash=0x{sample.Hash:X16} {sample.Summary}");
            Clear(holder, sea, sample);
        }
        finally
        {
            Object.DestroyImmediate(holder.gameObject);
            Object.DestroyImmediate(sea.gameObject);
        }
        return sb.ToString();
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

    // Sin Play: abre Mar.unity, genera las islas de la Zona 2 de una semilla base alrededor del origen y hace una captura
    // de las piezas (sin la luz de la zona). Vuelve a abrir la escena sin guardar.
    public static string Preview(int baseSeed, string file, float x, float y, float z, float lx, float ly, float lz,
        bool hideWater = true)
    {
        const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
        var active = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: escena con cambios";
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
        try
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ZoneCatalog>(CatalogPath);
            var zone = catalog.Get(2);
            var holder = new GameObject("TmpZ2Preview").transform;
            var seed = ZoneSeed(baseSeed, 2, zone.seedSalt);
            var result = IslandGenerator.Generate(seed, zone.islands, holder, false);
            var sea = new GameObject("TmpZ2PreviewSea").transform;
            var nodes = ResourceNodePlacer.Place(seed, result.Islands, zone.islands, zone.resources, sea, Vector2.zero);
            RenderSettings.fog = false;
            var hidden = 0;
            if (hideWater)
            {
                foreach (var sea2 in Object.FindObjectsByType<FaroALaDeriva.World.SeaSurface>(FindObjectsInactive.Exclude))
                {
                    foreach (var r in sea2.GetComponentsInChildren<Renderer>()) { r.enabled = false; hidden++; }
                }
            }
            return $"agua oculta {hidden} | " + result.Summary + " | " + nodes.Summary + " | " + Shot(file, x, y, z, lx, ly, lz);
        }
        finally
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
        }
    }

    // Captura con una cámara temporal (en Play: luz, niebla y post del momento).
    public static string Shot(string file, float x, float y, float z, float lx, float ly, float lz)
    {
        var go = new GameObject("TmpZoneShotCam");
        try
        {
            go.transform.position = new Vector3(x, y, z);
            go.transform.LookAt(new Vector3(lx, ly, lz));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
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
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
