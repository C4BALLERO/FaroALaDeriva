// Faro a la Deriva - F2-05. Comprobación y capturas de los nodos de recurso (en edición, sin red).
//   Verify: para N semillas genera islas + nodos dos veces y comprueba hash repetido, NodeId secuenciales,
//           nodos por isla, restos (número, distancia a orillas y al faro, alcance a nado), que no tapen
//           la subida desde la playa y la distancia a los marcadores de enemigos.
//   Capture: semilla de la config (o CaptureSeed); guarda en docs/adjuntos/ nodos-recursos.png,
//            nodos-agotados.png y restos-flotantes.png.
// Abre Mar.unity y la vuelve a abrir sin guardar (la escena queda intacta). Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/ResourceNodes/ResourceNodesVerify.cs" --entry "ResourceNodesVerify.Verify" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   (--entry "ResourceNodesVerify.Capture" para las capturas; "ResourceNodesVerify.CapturePrefabs" para el muestrario)

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.World;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class ResourceNodesVerify
{
    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
    const string ConfigPath = "Assets/_Game/Data/World/IslandGenConfig.asset";
    const string LayoutPath = "Assets/_Game/Data/ResourceNodes/ResourceNodeLayout.asset";
    const string Out = "docs/adjuntos/";
    const int Seeds = 200;
    public static int CaptureSeed = 0; // 0 = fixedSeed de la config

    public static string Verify()
    {
        var log = new System.Text.StringBuilder();
        var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        var layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
        var holder = new GameObject("TmpIslands").transform;
        var sea = new GameObject("TmpSea").transform;
        try
        {
            int hashFails = 0, idFails = 0, minPerIsland = int.MaxValue, maxPerIsland = 0, maxTotal = 0, islandsBelow3 = 0;
            int minDebris = int.MaxValue, maxDebris = 0, unreachable = 0, trees = 0, rocks = 0, islandsTotal = 0, noTreeOrRock = 0;
            float minDebrisShore = float.MaxValue, minDebrisFaro = float.MaxValue, maxDebrisFaro = 0f, minDebrisGap = float.MaxValue;
            float maxBlocked = 0f, sumBlocked = 0f, minEnemyGap = float.MaxValue, maxRho = 0f;
            var perIslandHist = new int[8];
            var irr = config.shoreIrregularity;
            for (var seed = 1; seed <= Seeds; seed++)
            {
                var islands = IslandGenerator.Generate(seed, config, holder, false);
                var a = ResourceNodePlacer.Place(seed, islands.Islands, config, layout, sea);
                var hashA = a.Hash;
                ClearNodes(holder, sea);
                var b = ResourceNodePlacer.Place(seed, islands.Islands, config, layout, sea);
                if (b.Hash != hashA) hashFails++;
                for (var i = 0; i < b.Nodes.Count; i++) if (b.Nodes[i].NodeId != i) idFails++;
                maxTotal = Mathf.Max(maxTotal, b.Nodes.Count);
                trees += b.Trees; rocks += b.Rocks;
                minDebris = Mathf.Min(minDebris, b.Debris); maxDebris = Mathf.Max(maxDebris, b.Debris);

                foreach (var island in islands.Islands)
                {
                    islandsTotal++;
                    var nodes = b.Nodes.Where(n => n.IslandIndex == island.Index).ToList();
                    perIslandHist[Mathf.Min(nodes.Count, 7)]++;
                    minPerIsland = Mathf.Min(minPerIsland, nodes.Count);
                    maxPerIsland = Mathf.Max(maxPerIsland, nodes.Count);
                    if (nodes.Count < 3) islandsBelow3++;
                    if (nodes.Count >= 2 && (!nodes.Any(n => n.NodeType == ResourceNodeType.Tree) || !nodes.Any(n => n.NodeType == ResourceNodeType.Rock))) noTreeOrRock++;
                    var c = new Vector2(island.transform.position.x, island.transform.position.z);
                    // Subida: de 24 rumbos desde el agua (1,3 r) hasta media isla (0,6 r), cuántos tapa un nodo
                    // (radio del nodo + 0,4 m del jugador). Los rumbos libres son playas por las que se entra.
                    var blocked = 0;
                    for (var k = 0; k < 24; k++)
                    {
                        var ang = k * Mathf.PI * 2f / 24f;
                        var outside = c + new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * island.Radius * 1.3f;
                        foreach (var n in nodes)
                        {
                            var p = new Vector2(n.RestPosition.x, n.RestPosition.z);
                            var r = (n.NodeType == ResourceNodeType.Tree ? 0.35f : 0.85f) + 0.4f;
                            var inner = c + (outside - c) * (0.6f / 1.3f);
                            if (DistanceToSegment(p, inner, outside) < r) { blocked++; break; }
                        }
                    }
                    var frac = blocked / 24f;
                    maxBlocked = Mathf.Max(maxBlocked, frac);
                    sumBlocked += frac;
                    var markers = new List<IslandMarker>();
                    island.GetMarkers(IslandMarkerType.EnemySpawn, markers);
                    foreach (var n in nodes)
                    {
                        var p = new Vector2(n.RestPosition.x, n.RestPosition.z);
                        maxRho = Mathf.Max(maxRho, Vector2.Distance(p, c) / island.Radius);
                        foreach (var m in markers)
                            minEnemyGap = Mathf.Min(minEnemyGap, Vector2.Distance(p, new Vector2(m.transform.position.x, m.transform.position.z)));
                    }
                }

                var debris = b.Nodes.Where(n => n.NodeType == ResourceNodeType.FloatingDebris).ToList();
                foreach (var d in debris)
                {
                    var p = new Vector2(d.RestPosition.x, d.RestPosition.z);
                    minDebrisFaro = Mathf.Min(minDebrisFaro, p.magnitude);
                    maxDebrisFaro = Mathf.Max(maxDebrisFaro, p.magnitude);
                    var swim = Vector2.Distance(p, config.rampExit);
                    foreach (var island in islands.Islands)
                    {
                        var c = new Vector2(island.transform.position.x, island.transform.position.z);
                        var gap = Vector2.Distance(p, c);
                        minDebrisShore = Mathf.Min(minDebrisShore, gap - island.Radius * (1f + irr));
                        swim = Mathf.Min(swim, gap - island.Radius * (1f - irr));
                    }
                    if (swim > layout.debrisMaxSwim + 0.01f) unreachable++;
                    foreach (var o in debris)
                        if (o != d) minDebrisGap = Mathf.Min(minDebrisGap, Vector2.Distance(p, new Vector2(o.RestPosition.x, o.RestPosition.z)));
                }
                ClearNodes(holder, sea);
                foreach (Transform child in holder.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
                foreach (var mesh in islands.Meshes) Object.DestroyImmediate(mesh);
            }
            log.AppendLine($"Semillas 1..{Seeds}: hash distinto al repetir {hashFails}, NodeId fuera de orden {idFails}, máx nodos {maxTotal}/{ResourceNodeRegistry.MaxNodes}");
            log.AppendLine($"Islas {islandsTotal}: nodos por isla {minPerIsland}-{maxPerIsland} (hist 0..7: {string.Join(",", perIslandHist)}), con < 3: {islandsBelow3}, sin árbol o sin roca: {noTreeOrRock}");
            log.AppendLine($"Árboles {trees}, rocas {rocks}; rho máx (distancia al centro / radio medio) {maxRho:F2}; dist. mín a marcador EnemySpawn {minEnemyGap:F2} m");
            log.AppendLine($"Rumbos de subida tapados por nodos: medio {sumBlocked / Mathf.Max(1, islandsTotal) * 100f:F0} %, peor isla {maxBlocked * 100f:F0} %");
            log.AppendLine($"Restos: {minDebris}-{maxDebris} por semilla; al faro {minDebrisFaro:F1}-{maxDebrisFaro:F1} m; a la orilla más cercana mín {minDebrisShore:F1} m; entre restos mín {minDebrisGap:F1} m; fuera de alcance a nado {unreachable}");

            var sample = IslandGenerator.Generate(config.fixedSeed, config, holder, false);
            var placed = ResourceNodePlacer.Place(config.fixedSeed, sample.Islands, config, layout, sea);
            log.AppendLine($"Semilla {config.fixedSeed}: islas hash=0x{sample.Hash:X16}; nodos hash=0x{placed.Hash:X16} {placed.Summary}");
            ClearNodes(holder, sea);
            foreach (var mesh in sample.Meshes) Object.DestroyImmediate(mesh);
        }
        finally
        {
            Object.DestroyImmediate(holder.gameObject);
            Object.DestroyImmediate(sea.gameObject);
        }
        return log.ToString();
    }

    static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    static void ClearNodes(Transform islands, Transform sea)
    {
        foreach (var view in islands.GetComponentsInChildren<ResourceNodeView>(true).Select(v => v.transform.parent).Distinct().ToList())
            Object.DestroyImmediate(view.gameObject);
        foreach (Transform child in sea.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
    }

    public static string Capture()
    {
        var active = EditorSceneManager.GetActiveScene();
        var previous = string.IsNullOrEmpty(active.path) ? ScenePath : active.path;
        if (active.path != ScenePath)
        {
            if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        var log = new System.Text.StringBuilder();
        try
        {
            var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
            var layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
            var seed = CaptureSeed != 0 ? CaptureSeed : config.fixedSeed;

            // Olas como en Play (mismo material del agua) para que los restos floten en la superficie dibujada
            var surface = Object.FindAnyObjectByType<SeaSurface>();
            var water = surface != null ? surface.GetComponentInChildren<Renderer>() : null;
            SeaWaves.Configure(water != null ? water.sharedMaterial : null);
            SeaWaves.PublishShaderTime(14.0);

            var holder = new GameObject("TmpIslands").transform;
            var sea = new GameObject("TmpSea").transform;
            var islands = IslandGenerator.Generate(seed, config, holder, false);
            var placed = ResourceNodePlacer.Place(seed, islands.Islands, config, layout, sea);
            log.AppendLine($"seed={seed} nodos hash=0x{placed.Hash:X16} {placed.Summary}");

            var tmp = new GameObject("TmpCaptureCam");
            var cam = tmp.AddComponent<Camera>();
            cam.fieldOfView = 50f; cam.farClipPlane = 1000f; cam.nearClipPlane = 0.2f;
            var data = tmp.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // Isla con más nodos, vista desde el lado del faro
            var island = islands.Islands.OrderByDescending(i => placed.Nodes.Count(n => n.IslandIndex == i.Index)).First();
            var center = island.transform.position;
            var toFaro = (-new Vector3(center.x, 0f, center.z)).normalized;
            var side = Vector3.Cross(Vector3.up, toFaro);
            tmp.transform.position = center + toFaro * (island.Radius + 7f) + side * 3f + Vector3.up * (island.HillHeight + 4.5f);
            tmp.transform.LookAt(center + Vector3.up * (island.HillHeight * 0.5f + 0.5f));
            log.AppendLine(Shot(cam, "nodos-recursos.png"));

            // Mismo encuadre con la mitad de los nodos agotados (tocón / cascotes)
            var k = 0;
            foreach (var n in placed.Nodes.Where(n => n.IslandIndex == island.Index))
                if (k++ % 2 == 0) n.SetDepleted(true);
            log.AppendLine(Shot(cam, "nodos-agotados.png"));

            // Restos flotantes: el más cercano al faro, con el faro o una isla detrás
            var debris = placed.Nodes.Where(n => n.NodeType == ResourceNodeType.FloatingDebris)
                .OrderBy(n => n.RestPosition.magnitude).ToList();
            if (debris.Count > 0)
            {
                var d = debris[0].RestPosition;
                var outDir = new Vector3(d.x, 0f, d.z).normalized;
                var lateral = Vector3.Cross(Vector3.up, outDir);
                tmp.transform.position = d + outDir * 3.2f + lateral * 1.4f + Vector3.up * 1.9f;
                tmp.transform.LookAt(d - outDir * 1.2f);
                log.AppendLine(Shot(cam, "restos-flotantes.png"));
            }
        }
        finally
        {
            SeaWaves.ReleaseShaderTime();
            SeaWaves.Clear();
            // Descarta lo temporal y vuelve a la escena que estaba abierta (normalmente Bootstrap)
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    // Muestrario de los 6 prefabs (arriba) y su estado agotado (abajo) sobre una plataforma de arena,
    // lejos de las islas. Guarda docs/adjuntos/nodos-prefabs.png.
    public static string CapturePrefabs()
    {
        var active = EditorSceneManager.GetActiveScene();
        var previous = string.IsNullOrEmpty(active.path) ? ScenePath : active.path;
        if (active.path != ScenePath)
        {
            if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        try
        {
            var layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
            var sand = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Islands/M_Isla_Arena.mat");
            var origin = new Vector3(0f, 0.4f, -150f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = origin + new Vector3(0f, -0.25f, 1.5f);
            ground.transform.localScale = new Vector3(20f, 0.5f, 9f);
            ground.GetComponent<Renderer>().sharedMaterial = sand;
            var prefabs = layout.vegetationTreePrefabs.Concat(layout.rockPrefabs).Concat(layout.debrisPrefabs).Distinct().ToList();
            for (var i = 0; i < prefabs.Count; i++)
            {
                var x = (i - (prefabs.Count - 1) * 0.5f) * 3.1f;
                var full = (ResourceNodeView)PrefabUtility.InstantiatePrefab(prefabs[i]);
                full.transform.position = origin + new Vector3(x, 0f, 3f);
                full.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
                var empty = (ResourceNodeView)PrefabUtility.InstantiatePrefab(prefabs[i]);
                empty.transform.position = origin + new Vector3(x, 0f, -0.5f);
                empty.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
                empty.SetDepleted(true);
            }
            var tmp = new GameObject("TmpCaptureCam");
            var cam = tmp.AddComponent<Camera>();
            cam.fieldOfView = 45f; cam.farClipPlane = 1000f; cam.nearClipPlane = 0.2f;
            var data = tmp.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            tmp.transform.position = origin + new Vector3(0f, 6.5f, -14f);
            tmp.transform.LookAt(origin + new Vector3(0f, 1.3f, 1.5f));
            return Shot(cam, "nodos-prefabs.png");
        }
        finally
        {
            // Descarta lo temporal y vuelve a la escena que estaba abierta (normalmente Bootstrap)
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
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
