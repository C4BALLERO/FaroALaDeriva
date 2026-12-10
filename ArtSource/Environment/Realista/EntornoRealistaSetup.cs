// Faro a la Deriva - Entorno realista, pasos 1 y 2 (decisión docs/decisiones/Entorno realista con texturas.md):
// rocas, restos flotantes y plantas de fibra con modelos CC0 de Poly Haven (paso 1); palmeras, árbol tropical y
// tocones procedurales con cortezas de Poly Haven y hojas generadas por script (paso 2). Cambia SOLO el visual:
//   1. Importación de Assets/_Game/Art/Environment/Realista/Textures (color sRGB, normal, máscara lineal; 1024, BC7/BC5,
//      mipmaps) y Meshes/*.fbx (sin materiales, normales del FBX, tangentes Mikk, legibles para el static batching).
//   2. Materiales URP Lit en Realista/Materials/M_Real_*.mat (máscara: R metálico, G oclusión, A suavidad).
//   3. Prefabs de nodo (mismo GUID y mismos fileID): Visual_Lleno / Visual_Agotado pasan a la malla LOD0 del FBX con
//      sus materiales; se añade un hijo "LOD1" en cada visual y el LODGroup pasa a dos niveles. El MeshCollider convexo
//      de las rocas usa la malla LOD1 nueva (encaja con el visual). Componentes, PuntoGolpe y datos sin tocar.
//   4. Islas fijas (Isla_PlayaTropical, Isla_Arrecife): las piezas Roca_* (Fija_Roca_A/B/C) cambian malla, material y
//      malla del collider; las palmeras decorativas (Fija_Palmera_A/B/C) cambian malla y materiales (su collider de
//      cápsula no cambia). Los nodos anidados se actualizan solos (solo tienen overrides de posición y nombre).
//   Hojas (M_Real_PalmaHoja, M_Real_ArbolHoja): URP Lit opaco con recorte alfa (0,5) y doble cara; la textura de color
//   conserva la cobertura del alfa en los mipmaps (no se deshacen ni parpadean de lejos ni entre la niebla).
// No ejecuta ResourceNodesBuilder ni FixedIslandsBuilder: si se vuelven a ejecutar, rehacen los prefabs con las mallas
// low-poly y hay que volver a ejecutar este script.
// Antes: ArtSource/Blender/Entorno/build_entorno.py (pasos kit, models, tex). Idempotente. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Realista/EntornoRealistaSetup.cs" --entry "EntornoRealistaSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Después: EntornoRealistaVerify.cs (misma carpeta).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.World.Islands;
using UnityEditor;
using UnityEngine;

public static class EntornoRealistaSetup
{
    public const string Root = "Assets/_Game/Art/Environment/Realista";
    public const string MeshDir = Root + "/Meshes";
    public const string TexDir = Root + "/Textures";
    public const string MatDir = Root + "/Materials";
    public const string NodeDir = "Assets/_Game/Prefabs/World/ResourceNodes";
    public const string IslandDir = "Assets/_Game/Prefabs/World/Islands";
    const string ShaderName = "Universal Render Pipeline/Lit";

    // LOD0 hasta el 12 % de la altura de pantalla (unos 15 m para un nodo de 1,9 m con FOV 60); LOD1 hasta el 1,5 %
    // (el corte que ya tenían los nodos, unos 110 m)
    public const float Lod0Height = 0.12f, Lod1Height = 0.015f;

    // Material -> (textura de color, normal, máscara, color base, suavidad, escala de la normal, doble cara)
    public struct MatSpec
    {
        public string Color, Normal, Mask, Occlusion, Hex;
        public float Smoothness, Bump;
        public bool TwoSided, AlphaClip, NoReflections;
    }

    public static readonly Dictionary<string, MatSpec> Materials = new Dictionary<string, MatSpec>
    {
        // Rocas: la suavidad de Poly Haven se reduce (de día parecían mojadas)
        ["M_Real_Roca07"] = new MatSpec { Color = "T_Roca07_Color.jpg", Normal = "T_Roca07_Normal.png", Mask = "T_Roca07_Mask.png", Hex = "#FFFFFF", Smoothness = 0.45f, Bump = 1f },
        ["M_Real_Roca09"] = new MatSpec { Color = "T_Roca09_Color.jpg", Normal = "T_Roca09_Normal.png", Mask = "T_Roca09_Mask.png", Hex = "#FFFFFF", Smoothness = 0.5f, Bump = 1f },
        ["M_Real_Piedra01"] = new MatSpec { Color = "T_Piedra01_Color.jpg", Normal = "T_Piedra01_Normal.png", Mask = "T_Piedra01_Mask.png", Hex = "#FFFFFF", Smoothness = 0.6f, Bump = 1f },
        ["M_Real_Penasco"] = new MatSpec { Color = "T_Penasco_Color.jpg", Normal = "T_Penasco_Normal.png", Mask = "T_Penasco_Mask.png", Hex = "#FFFFFF", Smoothness = 0.8f, Bump = 1f },
        // Veta de mineral: cuarzo claro y algo brillante, sin amarillo (el amarillo es del faro); relieve del peñasco
        ["M_Real_Veta"] = new MatSpec { Normal = "T_Penasco_Normal.png", Hex = "#D2D0C8", Smoothness = 0.55f, Bump = 0.6f },
        ["M_Real_Barril"] = new MatSpec { Color = "T_Barril_Color.jpg", Normal = "T_Barril_Normal.jpg", Mask = "T_Barril_Mask.png", Hex = "#FFFFFF", Smoothness = 0.8f, Bump = 1f },
        ["M_Real_Tablones"] = new MatSpec { Color = "T_Tablones_Color.jpg", Normal = "T_Tablones_Normal.jpg", Mask = "T_Tablones_Mask.png", Hex = "#FFFFFF", Smoothness = 0.6f, Bump = 1f },
        ["M_Real_Caja"] = new MatSpec { Color = "T_Caja_Color.jpg", Normal = "T_Caja_Normal.jpg", Mask = "T_Caja_Mask.png", Hex = "#FFFFFF", Smoothness = 0.7f, Bump = 1f },
        ["M_Real_Helecho"] = new MatSpec { Color = "T_Helecho_Color.jpg", Normal = "T_Helecho_Normal.jpg", Mask = "T_Helecho_Mask.png", Hex = "#FFFFFF", Smoothness = 0.6f, Bump = 1f, TwoSided = true },
        // Alga: color del helecho virado a pardo; mojada (suavidad fija, sin máscara de suavidad), AO del helecho
        ["M_Real_Alga"] = new MatSpec { Color = "T_Alga_Color.jpg", Normal = "T_Helecho_Normal.jpg", Occlusion = "T_Helecho_Mask.png", Hex = "#FFFFFF", Smoothness = 0.45f, Bump = 1f, TwoSided = true },
        // Paso 2: cortezas (Poly Haven) y atlas de hojas (ent_leaf.py: hoja, coco y corte del tocón en la misma textura)
        ["M_Real_PalmaTronco"] = new MatSpec { Color = "T_PalmaTronco_Color.jpg", Normal = "T_PalmaTronco_Normal.jpg", Mask = "T_PalmaTronco_Mask.png", Hex = "#FFFFFF", Smoothness = 0.7f, Bump = 1f },
        ["M_Real_ArbolCorteza"] = new MatSpec { Color = "T_ArbolCorteza_Color.jpg", Normal = "T_ArbolCorteza_Normal.jpg", Mask = "T_ArbolCorteza_Mask.png", Hex = "#FFFFFF", Smoothness = 1f, Bump = 1f },
        // Hojas: recorte alfa y doble cara. Suavidad de la máscara (0,38-0,42) muy rebajada y sin reflejos del cielo: con
        // las normales del follaje hacia arriba, el ángulo rasante (Fresnel) blanqueaba las hojas de noche
        ["M_Real_PalmaHoja"] = new MatSpec { Color = "T_PalmaHoja_Color.png", Normal = "T_PalmaHoja_Normal.png", Mask = "T_PalmaHoja_Mask.png", Hex = "#FFFFFF", Smoothness = 0.4f, Bump = 1f, TwoSided = true, AlphaClip = true, NoReflections = true },
        ["M_Real_ArbolHoja"] = new MatSpec { Color = "T_ArbolHoja_Color.png", Normal = "T_ArbolHoja_Normal.png", Mask = "T_ArbolHoja_Mask.png", Hex = "#FFFFFF", Smoothness = 0.5f, Bump = 1f, TwoSided = true, AlphaClip = true, NoReflections = true },
    };

    // Texturas de color con alfa de recorte (hojas): alfa del archivo y cobertura conservada en los mipmaps
    public static readonly HashSet<string> CutoutColor = new HashSet<string> { "T_PalmaHoja_Color", "T_ArbolHoja_Color" };
    public const float AlphaCutoff = 0.5f;

    // Prefab de nodo -> (FBX lleno, FBX agotado o null, materiales por submalla del lleno, del agotado)
    public struct NodeSpec
    {
        public string Prefab, Full, Depleted;
        public string[] FullMats, DepletedMats;
        public float Lod0;        // 0 = Lod0Height
    }

    static readonly string[] Cascotes = { "M_Real_Piedra01", "M_Real_Roca09" };
    // Antes de Nodes: los campos estáticos se inicializan en orden de texto
    public const float TreeLod0Height = 0.2f;
    static readonly string[] Palma = { "M_Real_PalmaTronco", "M_Real_PalmaHoja" };
    static readonly string[] Arbol = { "M_Real_ArbolCorteza", "M_Real_ArbolHoja" };

    public static readonly NodeSpec[] Nodes =
    {
        new NodeSpec { Prefab = "Nodo_Roca_Veta", Full = "Roca_Veta", FullMats = new[] { "M_Real_Penasco", "M_Real_Veta" }, Depleted = "Roca_Cascotes", DepletedMats = Cascotes },
        new NodeSpec { Prefab = "Nodo_Roca_Apilada", Full = "Roca_Apilada", FullMats = new[] { "M_Real_Roca07", "M_Real_Piedra01" }, Depleted = "Roca_Cascotes", DepletedMats = Cascotes },
        new NodeSpec { Prefab = "Nodo_Restos_Barril", Full = "Restos_Barril", FullMats = new[] { "M_Real_Barril", "M_Real_Tablones" } },
        new NodeSpec { Prefab = "Nodo_Restos_Tablones", Full = "Restos_Tablones", FullMats = new[] { "M_Real_Tablones", "M_Real_Caja" } },
        new NodeSpec { Prefab = "Nodo_Fibra_Planta", Full = "Fibra_Planta", FullMats = new[] { "M_Real_Helecho" }, Depleted = "Fibra_Cortada", DepletedMats = new[] { "M_Real_Helecho" } },
        new NodeSpec { Prefab = "Nodo_Fibra_Alga", Full = "Fibra_Alga", FullMats = new[] { "M_Real_Alga" } },
        // Paso 2. Árboles de 4-6 m: LOD0 hasta el 20 % de la pantalla (unos 25 m), el mismo corte del 1,5 %
        new NodeSpec { Prefab = "Nodo_Arbol_Palmera", Full = "Palmera", FullMats = Palma, Depleted = "Tocon_Palmera", DepletedMats = Palma, Lod0 = TreeLod0Height },
        new NodeSpec { Prefab = "Nodo_Arbol_Tropical", Full = "Arbol_Tropical", FullMats = Arbol, Depleted = "Tocon_Arbol", DepletedMats = Arbol, Lod0 = TreeLod0Height },
    };


    // Malla low-poly de las islas fijas -> (FBX decorativo, material)
    public static readonly Dictionary<string, (string fbx, string mat)> IslandRocks = new Dictionary<string, (string, string)>
    {
        ["Fija_Roca_A"] = ("Roca_Deco_A", "M_Real_Roca07"),
        ["Fija_Roca_B"] = ("Roca_Deco_B", "M_Real_Piedra01"),
        ["Fija_Roca_C"] = ("Roca_Deco_C", "M_Real_Penasco"),
    };

    // Palmeras decorativas de las islas fijas (malla low-poly -> FBX); collider de cápsula sin tocar
    public static readonly Dictionary<string, string> IslandPalms = new Dictionary<string, string>
    {
        ["Fija_Palmera_A"] = "Palmera_Deco_A",
        ["Fija_Palmera_B"] = "Palmera_Deco_B",
        ["Fija_Palmera_C"] = "Palmera_Deco_C",
    };
    public static readonly string[] IslandPalmMats = { "M_Real_PalmaTronco", "M_Real_PalmaHoja" };

    public static readonly string[] Islands = { "Isla_PlayaTropical", "Isla_Arrecife" };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var shader = Shader.Find(ShaderName);
        if (shader == null) return "ABORT: no se encuentra " + ShaderName;
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
        AssetDatabase.Refresh();

        ImportTextures(log);
        ImportModels(log);
        var mats = new Dictionary<string, Material>();
        foreach (var kv in Materials) mats[kv.Key] = BuildMaterial(kv.Key, kv.Value, shader);
        AssetDatabase.SaveAssets();
        log.AppendLine($"Materiales: {mats.Count} en {MatDir}");

        foreach (var node in Nodes)
        {
            var error = UpdateNode(node, mats, log);
            if (error != null) return log + "ABORT: " + error;
        }
        foreach (var island in Islands)
        {
            var error = UpdateIsland(island, mats, log);
            if (error != null) return log + "ABORT: " + error;
        }
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // ---------- Importación ----------

    static void ImportTextures(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(TexDir).Where(p => p.EndsWith(".jpg") || p.EndsWith(".png")))
        {
            var asset = path.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(asset);
            if (imp == null) { AssetDatabase.ImportAsset(asset); imp = (TextureImporter)AssetImporter.GetAtPath(asset); }
            var name = Path.GetFileNameWithoutExtension(asset);
            imp.textureType = name.EndsWith("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = name.EndsWith("_Color");
            var cutout = CutoutColor.Contains(name);
            imp.alphaSource = name.EndsWith("_Mask") || cutout ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = false;   // el fondo ya viene relleno con el color de alrededor (ent_leaf)
            imp.mipmapEnabled = true;
            imp.mipMapsPreserveCoverage = cutout;
            imp.alphaTestReferenceValue = AlphaCutoff;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 2;
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.CompressedHQ; // PC: BC7 (color, máscara) y BC5 (normal)
            imp.crunchedCompression = false;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Texturas: {n} (1024, mipmaps, CompressedHQ)");
    }

    static void ImportModels(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(MeshDir, "*.fbx"))
        {
            var asset = path.Replace('\\', '/');
            var imp = (ModelImporter)AssetImporter.GetAtPath(asset);
            if (imp == null) { AssetDatabase.ImportAsset(asset); imp = (ModelImporter)AssetImporter.GetAtPath(asset); }
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = true;     // nodos con rotación identidad (+Y arriba, como en Blender con W())
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;   // mismas tangentes que el horneado de Blender
            imp.importBlendShapes = false;
            imp.importVisibility = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.addCollider = false;
            imp.generateSecondaryUV = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.isReadable = true;             // las islas fijas se combinan con StaticBatchingUtility en tiempo de ejecución
            imp.weldVertices = true;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Modelos: {n} FBX");
    }

    public static Mesh LoadMesh(string fbx, string lod)
    {
        return AssetDatabase.LoadAllAssetsAtPath(MeshDir + "/" + fbx + ".fbx").OfType<Mesh>()
            .FirstOrDefault(m => m.name == fbx + "_" + lod);
    }

    // ---------- Materiales ----------

    static Texture2D Tex(string file) => string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + file);

    static Material BuildMaterial(string name, MatSpec spec, Shader shader)
    {
        var path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        ColorUtility.TryParseHtmlString(spec.Hex, out var color);
        mat.SetFloat("_WorkflowMode", 1f);   // metálico
        mat.SetColor("_BaseColor", color);
        mat.SetTexture("_BaseMap", Tex(spec.Color));
        var normal = Tex(spec.Normal);
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", spec.Bump);
        SetKeyword(mat, "_NORMALMAP", normal != null);
        var mask = Tex(spec.Mask);
        mat.SetTexture("_MetallicGlossMap", mask);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", spec.Smoothness);
        mat.SetFloat("_SmoothnessTextureChannel", 0f);   // suavidad en la A de la máscara
        SetKeyword(mat, "_METALLICSPECGLOSSMAP", mask != null);
        var occlusion = Tex(spec.Mask ?? spec.Occlusion);
        mat.SetTexture("_OcclusionMap", occlusion);
        mat.SetFloat("_OcclusionStrength", 1f);
        SetKeyword(mat, "_OCCLUSIONMAP", occlusion != null);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.SetFloat("_EnvironmentReflections", spec.NoReflections ? 0f : 1f);
        SetKeyword(mat, "_ENVIRONMENTREFLECTIONS_OFF", spec.NoReflections);
        mat.SetFloat("_Cull", spec.TwoSided ? 0f : 2f);
        mat.doubleSidedGI = spec.TwoSided;
        mat.SetFloat("_Surface", 0f);
        mat.SetFloat("_AlphaClip", spec.AlphaClip ? 1f : 0f);
        mat.SetFloat("_Cutoff", AlphaCutoff);
        SetKeyword(mat, "_ALPHATEST_ON", spec.AlphaClip);
        mat.SetOverrideTag("RenderType", spec.AlphaClip ? "TransparentCutout" : "Opaque");
        mat.renderQueue = spec.AlphaClip ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
        mat.enableInstancing = false;        // SRP Batcher / GPU Resident Drawer (style.md 2.3)
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void SetKeyword(Material mat, string keyword, bool on)
    {
        if (on) mat.EnableKeyword(keyword); else mat.DisableKeyword(keyword);
    }

    // ---------- Prefabs de nodo ----------

    static string UpdateNode(NodeSpec spec, Dictionary<string, Material> mats, System.Text.StringBuilder log)
    {
        var path = NodeDir + "/" + spec.Prefab + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var full = root.transform.Find("Visual_Lleno");
            if (full == null) return spec.Prefab + ": falta Visual_Lleno";
            var fullLod1 = SetVisual(full.gameObject, spec.Full, spec.FullMats, mats);
            if (fullLod1 == null) return spec.Prefab + ": faltan las mallas de " + spec.Full;
            var lod0 = new List<Renderer> { full.GetComponent<MeshRenderer>() };
            var lod1 = new List<Renderer> { fullLod1 };
            var depleted = root.transform.Find("Visual_Agotado");
            if (spec.Depleted != null)
            {
                if (depleted == null) return spec.Prefab + ": falta Visual_Agotado";
                var depLod1 = SetVisual(depleted.gameObject, spec.Depleted, spec.DepletedMats, mats);
                if (depLod1 == null) return spec.Prefab + ": faltan las mallas de " + spec.Depleted;
                lod0.Add(depleted.GetComponent<MeshRenderer>());
                lod1.Add(depLod1);
            }
            var group = root.GetComponent<LODGroup>();
            if (group == null) return spec.Prefab + ": falta el LODGroup";
            group.SetLODs(new[] { new LOD(spec.Lod0 > 0f ? spec.Lod0 : Lod0Height, lod0.ToArray()), new LOD(Lod1Height, lod1.ToArray()) });
            group.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine($"{spec.Prefab}: {spec.Full}{(spec.Depleted != null ? " / " + spec.Depleted : "")}");
            return null;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Pone la malla LOD0 y los materiales en el visual, crea o actualiza su hijo LOD1 y devuelve el renderer del LOD1.
    static MeshRenderer SetVisual(GameObject visual, string fbx, string[] matNames, Dictionary<string, Material> mats)
    {
        var m0 = LoadMesh(fbx, "LOD0");
        var m1 = LoadMesh(fbx, "LOD1");
        if (m0 == null || m1 == null) return null;
        var materials = matNames.Select(n => mats[n]).ToArray();
        visual.GetComponent<MeshFilter>().sharedMesh = m0;
        visual.GetComponent<MeshRenderer>().sharedMaterials = materials;
        var child = visual.transform.Find("LOD1");
        if (child == null)
        {
            child = new GameObject("LOD1").transform;
            child.SetParent(visual.transform, false);
            child.gameObject.AddComponent<MeshFilter>();
            child.gameObject.AddComponent<MeshRenderer>();
        }
        child.localPosition = Vector3.zero;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;
        child.GetComponent<MeshFilter>().sharedMesh = m1;
        var r1 = child.GetComponent<MeshRenderer>();
        r1.sharedMaterials = materials;
        // Collider de las rocas: convexo sobre el LOD1 (encaja con el visual nuevo; misma componente)
        var collider = visual.GetComponent<MeshCollider>();
        if (collider != null)
        {
            collider.sharedMesh = m1;
            collider.convex = true;
        }
        return r1;
    }

    // ---------- Islas fijas ----------

    static string UpdateIsland(string name, Dictionary<string, Material> mats, System.Text.StringBuilder log)
    {
        var path = IslandDir + "/" + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var count = 0;
            foreach (var piece in root.GetComponentsInChildren<IslandPiece>(true).Where(p => p.Kind == IslandPieceKind.Rock))
            {
                var filter = piece.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                // Las variantes redondeadas ya llevan materiales y colisión de la isla.
                if (AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith("Assets/_Game/Art/Environment/Islands/Fixed/Meshes/Fija_")) continue;
                var key = IslandRocks.Keys.FirstOrDefault(k => filter.sharedMesh.name == k
                    || filter.sharedMesh.name == IslandRocks[k].fbx + "_LOD0");
                if (key == null) return $"{name}/{piece.name}: malla desconocida {filter.sharedMesh.name}";
                var (fbx, mat) = IslandRocks[key];
                var m0 = LoadMesh(fbx, "LOD0");
                var m1 = LoadMesh(fbx, "LOD1");
                if (m0 == null || m1 == null) return "faltan las mallas de " + fbx;
                filter.sharedMesh = m0;
                piece.GetComponent<MeshRenderer>().sharedMaterials = new[] { mats[mat] };
                var collider = piece.GetComponent<MeshCollider>();
                if (collider != null)
                {
                    collider.sharedMesh = m1;
                    collider.convex = true;
                }
                count++;
            }
            var palms = 0;
            var palmMats = IslandPalmMats.Select(n => mats[n]).ToArray();
            foreach (var piece in root.GetComponentsInChildren<IslandPiece>(true).Where(p => p.Kind == IslandPieceKind.Palm))
            {
                var filter = piece.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                // Las variantes redondeadas ya llevan materiales y colisión de la isla.
                if (AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith("Assets/_Game/Art/Environment/Islands/Fixed/Meshes/Fija_")) continue;
                var key = IslandPalms.Keys.FirstOrDefault(k => filter.sharedMesh.name == k
                    || filter.sharedMesh.name == IslandPalms[k] + "_LOD0");
                if (key == null) return $"{name}/{piece.name}: malla de palmera desconocida {filter.sharedMesh.name}";
                var m0 = LoadMesh(IslandPalms[key], "LOD0");
                if (m0 == null) return "faltan las mallas de " + IslandPalms[key];
                filter.sharedMesh = m0;
                piece.GetComponent<MeshRenderer>().sharedMaterials = palmMats;
                palms++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine($"{name}: {count} rocas y {palms} palmeras decorativas");
            return null;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
