// Faro a la Deriva - F2-05. Nodos de recurso (árbol, roca, restos flotantes) como prefabs visuales colocables.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Art/Environment/ResourceNodes/M_Nodo_*.mat        (Simple Lit, colores planos de style.md)
//   Assets/_Game/Art/Environment/ResourceNodes/Meshes/Nodo_*.asset (mallas low-poly por código, deterministas)
//   Assets/_Game/Data/ResourceNodes/Nodo_*.asset                   (ResourceNodeData: item, golpes, herramienta...)
//   Assets/_Game/Data/ResourceNodes/ResourceNodeLayout.asset       (si existe se conserva su tuning; solo prefabs)
//   Assets/_Game/Prefabs/World/ResourceNodes/Nodo_*.prefab          (ResourceNodeView + visual lleno/agotado)
//   Assets/_Game/Data/World/IslandGenConfig.asset                  (resourcesPerIsland 2-4 -> 3-6 la primera vez)
//   Assets/_Game/Scenes/Mar.unity: ResourceNodeField junto a IslandField (con el layout).
// Reutiliza los materiales de las islas (M_Isla_Tronco, M_Isla_Palmera, M_Isla_Roca).
// Orden de builders: ... -> IslandFieldBuilder -> este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/ResourceNodes/ResourceNodesBuilder.cs" --entry "ResourceNodesBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.
// AVISO (2026-11-27): los visuales de roca, restos, fibra, árboles y palmeras ahora son realistas
// (ArtSource/Environment/Realista/EntornoRealistaSetup.cs). Este builder los rehace low-poly: si se vuelve a ejecutar,
// ejecuta después ese setup.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Items;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ResourceNodesBuilder
{
    const string ArtDir = "Assets/_Game/Art/Environment/ResourceNodes";
    const string MeshDir = ArtDir + "/Meshes";
    const string IslandArtDir = "Assets/_Game/Art/Environment/Islands";
    const string DataDir = "Assets/_Game/Data/ResourceNodes";
    const string PrefabDir = "Assets/_Game/Prefabs/World/ResourceNodes";
    const string LayoutPath = DataDir + "/ResourceNodeLayout.asset";
    const string IslandConfigPath = "Assets/_Game/Data/World/IslandGenConfig.asset";
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string FieldName = "IslandField";
    const string ShaderName = "Universal Render Pipeline/Simple Lit";

    // style.md: madera #8A5A3B y roca #8C8478 (materiales de isla); derivados sin amarillo saturado.
    const string CoconutHex = "#9A6A3C"; // coco: madera tostada (se lee bajo las hojas)
    const string CutHex = "#C9A27A";     // corte del tocón: madera clara
    const string VeinHex = "#D3CBBC";    // veta de piedra: roca muy clara (se lee "picable")
    const string DriftHex = "#7A6552";   // madera vieja de los restos (más gris que la de los muebles)
    const string RopeHex = "#B5A27F";    // cuerda: beige apagado
    const string BandHex = "#5E6670";    // flejes del barril: gris de props

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(MeshDir);
        EnsureFolder(DataDir);
        EnsureFolder(PrefabDir);
        var shader = Shader.Find(ShaderName);
        if (shader == null) return "ABORT: no se encuentra el shader " + ShaderName;

        // ---------- Materiales ----------
        var trunk = AssetDatabase.LoadAssetAtPath<Material>(IslandArtDir + "/M_Isla_Tronco.mat");
        var leaves = AssetDatabase.LoadAssetAtPath<Material>(IslandArtDir + "/M_Isla_Palmera.mat");
        var rock = AssetDatabase.LoadAssetAtPath<Material>(IslandArtDir + "/M_Isla_Roca.mat");
        if (trunk == null || leaves == null || rock == null)
            return "ABORT: faltan los materiales de isla (ejecuta antes IslandFieldBuilder)";
        var coconut = LoadOrCreateMaterial("M_Nodo_Coco", shader, CoconutHex);
        var cut = LoadOrCreateMaterial("M_Nodo_Corte", shader, CutHex);
        var vein = LoadOrCreateMaterial("M_Nodo_Veta", shader, VeinHex);
        var drift = LoadOrCreateMaterial("M_Nodo_MaderaVieja", shader, DriftHex);
        var rope = LoadOrCreateMaterial("M_Nodo_Cuerda", shader, RopeHex);
        var band = LoadOrCreateMaterial("M_Nodo_Fleje", shader, BandHex);
        AssetDatabase.SaveAssets();
        log.AppendLine("Materiales en " + ArtDir);

        // ---------- Mallas ----------
        const float PalmHeight = 5.2f;
        var palm = SaveMesh("Nodo_Palmera", PalmMesh(PalmHeight));
        var tropical = SaveMesh("Nodo_ArbolTropical", TropicalTreeMesh());
        var stump = SaveMesh("Nodo_Tocon", StumpMesh());
        var rockVein = SaveMesh("Nodo_Roca_Veta", RockVeinMesh());
        var rockStack = SaveMesh("Nodo_Roca_Apilada", RockStackMesh());
        var rubble = SaveMesh("Nodo_Cascotes", RubbleMesh());
        var planks = SaveMesh("Nodo_Restos_Tablones", PlanksMesh());
        var barrel = SaveMesh("Nodo_Restos_Barril", BarrelMesh());
        AssetDatabase.SaveAssets();
        log.AppendLine("Mallas: " + string.Join(", ", new[] { palm, tropical, stump, rockVein, rockStack, rubble, planks, barrel }
            .Select(m => $"{m.name} {Tris(m)} tris")));

        // ---------- Datos ----------
        var madera = AssetDatabase.LoadAssetAtPath<ItemData>(ItemsDir + "/Madera.asset");
        var piedra = AssetDatabase.LoadAssetAtPath<ItemData>(ItemsDir + "/Piedra.asset");
        if (madera == null || piedra == null) return "ABORT: faltan Madera.asset o Piedra.asset (F2-03)";
        var treeData = LoadOrCreateData("Nodo_Arbol");
        treeData.EditorSetup(ResourceNodeType.Tree, "Árbol", madera, 2, 3, ToolType.Axe, 1, 1, 240f, 2.5f);
        var rockData = LoadOrCreateData("Nodo_Roca");
        rockData.EditorSetup(ResourceNodeType.Rock, "Roca", piedra, 2, 4, ToolType.Pickaxe, 1, 0, 300f, 2.5f);
        var debrisData = LoadOrCreateData("Nodo_RestosFlotantes");
        debrisData.EditorSetup(ResourceNodeType.FloatingDebris, "Restos flotantes", madera, 2, 2, ToolType.Net, 1, 1, 180f, 2.5f);
        foreach (var d in new[] { treeData, rockData, debrisData }) EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        log.AppendLine("Datos en " + DataDir);

        // ---------- Prefabs ----------
        var pPalm = SavePrefab("Nodo_Arbol_Palmera", treeData,
            Visual("Visual_Lleno", palm, new[] { trunk, leaves, coconut }, go => Capsule(go, 0.3f, 3f)),
            Visual("Visual_Agotado", stump, new[] { trunk, cut }, go => { go.transform.localScale = Vector3.one * 0.8f; Capsule(go, 0.32f, 0.6f); }),
            new Vector3(0f, 1.1f, 0f), false);
        var pTropical = SavePrefab("Nodo_Arbol_Tropical", treeData,
            Visual("Visual_Lleno", tropical, new[] { trunk, leaves }, go => Capsule(go, 0.32f, 2.6f)),
            Visual("Visual_Agotado", stump, new[] { trunk, cut }, go => Capsule(go, 0.36f, 0.6f)),
            new Vector3(0f, 1.1f, 0f), false);
        var pRockVein = SavePrefab("Nodo_Roca_Veta", rockData,
            Visual("Visual_Lleno", rockVein, new[] { rock, vein }, go => ConvexCollider(go, rockVein)),
            Visual("Visual_Agotado", rubble, new[] { rock, vein }, null),
            new Vector3(0f, 0.6f, 0f), false);
        var pRockStack = SavePrefab("Nodo_Roca_Apilada", rockData,
            Visual("Visual_Lleno", rockStack, new[] { rock, vein }, go => ConvexCollider(go, rockStack)),
            Visual("Visual_Agotado", rubble, new[] { rock, vein }, null),
            new Vector3(0f, 0.7f, 0f), false);
        var pPlanks = SavePrefab("Nodo_Restos_Tablones", debrisData,
            Visual("Visual_Lleno", planks, new[] { drift, rope }, null), null, new Vector3(0f, 0.12f, 0f), true);
        var pBarrel = SavePrefab("Nodo_Restos_Barril", debrisData,
            Visual("Visual_Lleno", barrel, new[] { drift, band }, null), null, new Vector3(0f, 0.2f, 0f), true);
        AssetDatabase.SaveAssets();
        log.AppendLine("Prefabs en " + PrefabDir);

        // ---------- Layout ----------
        var layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
        if (layout == null)
        {
            layout = ScriptableObject.CreateInstance<ResourceNodeLayout>();
            AssetDatabase.CreateAsset(layout, LayoutPath);
            log.AppendLine("ResourceNodeLayout creado");
        }
        layout.sandTreePrefabs = new[] { pPalm };
        layout.vegetationTreePrefabs = new[] { pTropical, pPalm };
        layout.rockPrefabs = new[] { pRockVein, pRockStack };
        layout.debrisPrefabs = new[] { pPlanks, pBarrel };
        EditorUtility.SetDirty(layout);

        var islandConfig = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(IslandConfigPath);
        if (islandConfig != null && islandConfig.resourcesPerIsland == new Vector2Int(2, 4))
        {
            islandConfig.resourcesPerIsland = new Vector2Int(3, 6);
            EditorUtility.SetDirty(islandConfig);
            log.AppendLine("IslandGenConfig.resourcesPerIsland 2-4 -> 3-6");
        }
        AssetDatabase.SaveAssets();

        // ---------- Escena ----------
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FieldName);
        if (root == null || root.GetComponent<IslandField>() == null)
        {
            EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            return log + "ABORT: no hay IslandField en Mar.unity (ejecuta IslandFieldBuilder)";
        }
        var field = root.GetComponent<ResourceNodeField>();
        if (field == null)
        {
            field = root.AddComponent<ResourceNodeField>();
            log.AppendLine("ResourceNodeField añadido a " + FieldName);
        }
        var so = new SerializedObject(field);
        so.FindProperty("layout").objectReferenceValue = layout;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    // ---------- Prefabs ----------

    // Hijo visual (malla + materiales) listo para colgar del nodo; extra añade el collider.
    static GameObject Visual(string name, Mesh mesh, Material[] materials, System.Action<GameObject> extra)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials.Take(mesh.subMeshCount).ToArray();
        extra?.Invoke(go);
        return go;
    }

    static void Capsule(GameObject go, float radius, float height)
    {
        var c = go.AddComponent<CapsuleCollider>();
        c.direction = 1;
        c.radius = radius;
        c.height = height;
        c.center = new Vector3(0f, height * 0.5f, 0f);
    }

    static void ConvexCollider(GameObject go, Mesh mesh)
    {
        var c = go.AddComponent<MeshCollider>();
        c.sharedMesh = mesh;
        c.convex = true;
    }

    static ResourceNodeView SavePrefab(string name, ResourceNodeData data, GameObject full, GameObject depleted,
        Vector3 hitPoint, bool floating)
    {
        var root = new GameObject(name);
        try
        {
            full.transform.SetParent(root.transform, false);
            if (depleted != null)
            {
                depleted.transform.SetParent(root.transform, false);
                depleted.SetActive(false);
            }
            var hit = new GameObject("PuntoGolpe").transform;
            hit.SetParent(root.transform, false);
            hit.localPosition = hitPoint;

            var view = root.AddComponent<ResourceNodeView>();
            view.EditorSetup(data, full, depleted, hit);
            if (floating) root.AddComponent<FloatingDebrisMotion>();

            // LOD: un solo nivel que se apaga cuando el nodo ocupa menos del 1,5 % de la pantalla
            var lod = root.AddComponent<LODGroup>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            lod.SetLODs(new[] { new LOD(0.015f, renderers) });
            lod.RecalculateBounds();

            var path = PrefabDir + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ResourceNodeView>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static ResourceNodeData LoadOrCreateData(string name)
    {
        var path = DataDir + "/" + name + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<ResourceNodeData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ResourceNodeData>();
            AssetDatabase.CreateAsset(data, path);
        }
        return data;
    }

    // ---------- Mallas (locales, pivote en el suelo / línea de agua) ----------

    static readonly Vector3[] Ico = BuildIco();
    static readonly int[] IcoFaces =
    {
        0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
        1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
        3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
        4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
    };

    static Vector3[] BuildIco()
    {
        var t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        var v = new[]
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        for (var i = 0; i < v.Length; i++) v[i] = v[i].normalized;
        return v;
    }

    // Icosaedro deformado (20 tris).
    static void Blob(FlatMeshBuilder b, int sub, IslandRandom rng, Vector3 center, Vector3 size, float jitter)
    {
        var pts = new Vector3[Ico.Length];
        for (var i = 0; i < pts.Length; i++)
            pts[i] = center + Vector3.Scale(Ico[i] * (1f + rng.Range(-jitter, jitter)), size * 0.5f);
        for (var f = 0; f < IcoFaces.Length; f += 3)
        {
            var a = pts[IcoFaces[f]]; var c1 = pts[IcoFaces[f + 1]]; var c2 = pts[IcoFaces[f + 2]];
            b.Tri(sub, a, c1, c2, (a + c1 + c2) / 3f - center);
        }
    }

    // Prisma entre dos anillos (eje cualquiera), con tapas opcionales en otro submesh.
    static void Prism(FlatMeshBuilder b, int sub, Vector3 p0, Vector3 p1, float r0, float r1, int sides, float twist,
        int capSub0, int capSub1)
    {
        var axis = (p1 - p0).normalized;
        var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        var up = Vector3.Cross(side, axis);
        var ring0 = new Vector3[sides];
        var ring1 = new Vector3[sides];
        for (var k = 0; k < sides; k++)
        {
            var a0 = k * Mathf.PI * 2f / sides;
            var a1 = a0 + twist;
            ring0[k] = p0 + (side * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * r0;
            ring1[k] = p1 + (side * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * r1;
        }
        var mid = (p0 + p1) * 0.5f;
        for (var k = 0; k < sides; k++)
        {
            var n = (k + 1) % sides;
            var face = (ring0[k] + ring0[n] + ring1[k] + ring1[n]) * 0.25f;
            var outward = face - (p0 + axis * Vector3.Dot(face - p0, axis));
            b.Tri(sub, ring0[k], ring0[n], ring1[n], outward);
            b.Tri(sub, ring0[k], ring1[n], ring1[k], outward);
            if (capSub0 >= 0) b.Tri(capSub0, p0, ring0[n], ring0[k], -axis);
            if (capSub1 >= 0) b.Tri(capSub1, p1, ring1[k], ring1[n], axis);
        }
    }

    // Caja orientada (12 tris).
    static void Box(FlatMeshBuilder b, int sub, Vector3 center, Vector3 size, Quaternion rot)
    {
        var h = size * 0.5f;
        Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
        var c = new[] { P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1) };
        void Q(int a, int b2, int c2, int d, Vector3 n) => b.Quad(sub, c[a], c[b2], c[c2], c[d], rot * n);
        Q(0, 1, 2, 3, Vector3.back); Q(5, 4, 7, 6, Vector3.forward);
        Q(4, 0, 3, 7, Vector3.left); Q(1, 5, 6, 2, Vector3.right);
        Q(3, 2, 6, 7, Vector3.up); Q(4, 5, 1, 0, Vector3.down);
    }

    // Palmera de recurso: la de las islas (misma silueta) con racimo de cocos (submesh 2).
    static Mesh PalmMesh(float height)
    {
        var palm = IslandMeshes.Palm(new IslandRandom(0x0501), height, out var crown);
        var b = new FlatMeshBuilder(1);
        var rng = new IslandRandom(0x0502);
        for (var i = 0; i < 4; i++)
        {
            var a = i * Mathf.PI * 0.5f + 0.4f;
            var c = crown + new Vector3(Mathf.Sin(a) * 0.3f, -0.45f - (i % 2) * 0.12f, Mathf.Cos(a) * 0.3f);
            Blob(b, 0, rng, c, Vector3.one * 0.42f, 0.12f);
        }
        var cocos = b.ToMesh("tmp");
        var result = new Mesh { name = "Nodo_Palmera" };
        result.CombineMeshes(new[]
        {
            new CombineInstance { mesh = palm, subMeshIndex = 0, transform = Matrix4x4.identity },
            new CombineInstance { mesh = palm, subMeshIndex = 1, transform = Matrix4x4.identity },
            new CombineInstance { mesh = cocos, subMeshIndex = 0, transform = Matrix4x4.identity }
        }, false, true);
        Object.DestroyImmediate(palm);
        Object.DestroyImmediate(cocos);
        return result;
    }

    // Árbol tropical de copa redonda: tronco hexagonal con un quiebro y 4 bolas de hojas.
    static Mesh TropicalTreeMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x0601);
        var knee = new Vector3(0.12f, 1.5f, 0.05f);
        var top = new Vector3(-0.05f, 2.9f, 0.1f);
        Prism(b, 0, new Vector3(0f, -0.1f, 0f), knee, 0.3f, 0.22f, 6, 0f, 0, -1);
        Prism(b, 0, knee, top, 0.22f, 0.15f, 6, 0f, -1, 0);
        // Raíces: tres cuñas cortas
        for (var i = 0; i < 3; i++)
        {
            var a = i * Mathf.PI * 2f / 3f + 0.3f;
            var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Prism(b, 0, d * 0.15f + Vector3.up * 0.35f, d * 0.5f - Vector3.up * 0.05f, 0.09f, 0.05f, 4, 0f, -1, 0);
        }
        Blob(b, 1, rng, new Vector3(0f, 3.5f, 0.05f), new Vector3(2.6f, 1.6f, 2.5f), 0.15f);
        for (var i = 0; i < 3; i++)
        {
            var a = i * Mathf.PI * 2f / 3f + 0.9f;
            var c = new Vector3(Mathf.Sin(a) * 0.95f, 3.05f + (i % 2) * 0.25f, Mathf.Cos(a) * 0.95f);
            Blob(b, 1, rng, c, new Vector3(1.5f, 1.1f, 1.5f), 0.15f);
        }
        return b.ToMesh("Nodo_ArbolTropical");
    }

    // Tocón: corte claro arriba (submesh 1) y una astilla.
    static Mesh StumpMesh()
    {
        var b = new FlatMeshBuilder(2);
        Prism(b, 0, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.45f, 0f), 0.34f, 0.28f, 7, 0f, 0, 1);
        Prism(b, 0, new Vector3(0.12f, 0.4f, 0.05f), new Vector3(0.16f, 0.72f, 0.08f), 0.08f, 0.01f, 3, 0f, -1, -1);
        return b.ToMesh("Nodo_Tocon");
    }

    // Vetas: trozos claros incrustados en la superficie de una roca (submesh 1).
    static void Veins(FlatMeshBuilder b, IslandRandom rng, Vector3 center, Vector3 size, int count, float chunk)
    {
        for (var i = 0; i < count; i++)
        {
            var a = rng.Range(0f, Mathf.PI * 2f);
            var y = rng.Range(-0.1f, 0.6f);
            var dir = new Vector3(Mathf.Sin(a), y, Mathf.Cos(a)).normalized;
            var p = center + Vector3.Scale(dir, size * 0.48f);
            var s = chunk * rng.Range(0.8f, 1.2f);
            Blob(b, 1, rng, p, new Vector3(s, s * 1.3f, s), 0.25f);
        }
    }

    static Mesh RockVeinMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x0701);
        var size = new Vector3(1.7f, 1.2f, 1.5f);
        var center = new Vector3(0f, 0.45f, 0f);
        Blob(b, 0, rng, center, size, 0.2f);
        Veins(b, rng, center, size, 5, 0.46f);
        return b.ToMesh("Nodo_Roca_Veta");
    }

    static Mesh RockStackMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x0702);
        var s0 = new Vector3(1.6f, 0.95f, 1.35f);
        var c0 = new Vector3(0f, 0.32f, 0f);
        var s1 = new Vector3(1.05f, 0.85f, 0.95f);
        var c1 = new Vector3(0.12f, 1.0f, -0.08f);
        Blob(b, 0, rng, c0, s0, 0.2f);
        Blob(b, 0, rng, c1, s1, 0.22f);
        Veins(b, rng, c0, s0, 3, 0.42f);
        Veins(b, rng, c1, s1, 2, 0.38f);
        return b.ToMesh("Nodo_Roca_Apilada");
    }

    static Mesh RubbleMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x0703);
        for (var i = 0; i < 6; i++)
        {
            var a = i * Mathf.PI * 2f / 6f + rng.Range(-0.3f, 0.3f);
            var r = i == 0 ? 0f : rng.Range(0.4f, 0.75f);
            var s = rng.Range(0.38f, 0.6f);
            Blob(b, i == 3 ? 1 : 0, rng, new Vector3(Mathf.Sin(a) * r, s * 0.25f, Mathf.Cos(a) * r),
                new Vector3(s, s * 0.6f, s), 0.25f);
        }
        return b.ToMesh("Nodo_Cascotes");
    }

    // Balsa rota de tablones atados: madera vieja (0) y cuerda (1). Pivote en la línea de agua.
    static Mesh PlanksMesh()
    {
        var b = new FlatMeshBuilder(2);
        var rng = new IslandRandom(0x0801);
        for (var i = 0; i < 4; i++)
        {
            var x = (i - 1.5f) * 0.31f;
            var length = rng.Range(1.4f, 1.8f);
            var rot = Quaternion.Euler(0f, rng.Range(-4f, 4f), rng.Range(-3f, 3f));
            Box(b, 0, new Vector3(x, 0.05f, rng.Range(-0.12f, 0.12f)), new Vector3(0.28f, 0.09f, length), rot);
        }
        for (var j = 0; j < 2; j++)
        {
            var z = j == 0 ? -0.45f : 0.5f;
            var rot = Quaternion.Euler(0f, rng.Range(-6f, 6f), 0f);
            Box(b, 0, new Vector3(0f, 0.13f, z), new Vector3(1.35f, 0.07f, 0.2f), rot);
            Box(b, 1, new Vector3(-0.55f, 0.13f, z), new Vector3(0.1f, 0.13f, 0.24f), rot);
            Box(b, 1, new Vector3(0.5f, 0.13f, z), new Vector3(0.1f, 0.13f, 0.24f), rot);
        }
        return b.ToMesh("Nodo_Restos_Tablones");
    }

    // Barril tumbado con dos flejes (1) y dos tablas sueltas. Pivote en la línea de agua.
    static Mesh BarrelMesh()
    {
        var b = new FlatMeshBuilder(2);
        var y = 0.14f;
        Prism(b, 0, new Vector3(-0.45f, y, 0f), new Vector3(0f, y, 0f), 0.27f, 0.33f, 8, 0f, 0, -1);
        Prism(b, 0, new Vector3(0f, y, 0f), new Vector3(0.45f, y, 0f), 0.33f, 0.27f, 8, 0f, -1, 0);
        Prism(b, 1, new Vector3(-0.3f, y, 0f), new Vector3(-0.22f, y, 0f), 0.325f, 0.335f, 8, 0f, 1, 1);
        Prism(b, 1, new Vector3(0.22f, y, 0f), new Vector3(0.3f, y, 0f), 0.335f, 0.325f, 8, 0f, 1, 1);
        Box(b, 0, new Vector3(0.1f, 0.05f, 0.58f), new Vector3(1.3f, 0.08f, 0.24f), Quaternion.Euler(0f, 12f, 2f));
        Box(b, 0, new Vector3(-0.15f, 0.04f, -0.58f), new Vector3(0.95f, 0.08f, 0.22f), Quaternion.Euler(0f, -20f, -2f));
        return b.ToMesh("Nodo_Restos_Barril");
    }

    // ---------- Utilidades ----------

    static int Tris(Mesh m)
    {
        var n = 0;
        for (var i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3;
        return n;
    }

    // Guarda la malla como asset; si ya existe, copia encima (conserva el GUID y las referencias).
    static Mesh SaveMesh(string name, Mesh mesh)
    {
        mesh.name = name;
        mesh.RecalculateBounds();
        var path = MeshDir + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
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
