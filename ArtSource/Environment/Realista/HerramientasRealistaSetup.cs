// Faro a la Deriva - Entorno realista, paso 4: herramientas y armas en mano (decisión docs/decisiones/Entorno realista
// con texturas.md). Cambia SOLO el visual de los prefabs *_Visual. No ejecuta ToolsVisualBuilder, WeaponsVisualBuilder,
// LinternaVisualBuilder, FloorsBuilder ni CombatBuilder:
//   1. Importación de Assets/_Game/Art/Tools/Realista/Textures/T_Herr*.* (512, mipmaps, BC7/BC5; la red con alfa de
//      recorte que conserva la cobertura en los mipmaps) y de Realista/Meshes/*_Real.fbx (sin materiales, normales del
//      FBX, tangentes Mikk).
//   2. Materiales URP Lit en Realista/Materials: M_Real_HerrMadera, M_Real_HerrMaderaVieja, M_Real_HerrCuerda,
//      M_Real_HerrPiedra, M_Real_HerrHierro, M_Real_HerrLaton y M_Real_HerrRed (recorte alfa 0,5, doble cara, sin reflejos
//      del entorno). La lente de la linterna usa M_Real_FaroCristal del faro (paso 3; solo se usa). Sin emisión: la luz
//      y el cono de la linterna los pone PlayerLightWeaponVisual en ejecución, como antes.
//   3. Prefabs (mismos GUID, nombres, raíz = punto de agarre y orientación; el hijo "Tip" NO se toca):
//      Prefabs/Tools/Hacha_Visual, Pico_Visual, Red_Visual y Prefabs/Weapons/RemoGarrote_Visual, Arpon_Visual,
//      EspadaFaro_Visual, Linterna_Visual. El hijo "Model" recibe la malla realista y sus materiales (en EspadaFaro_Visual
//      se crea "Model" y se borran los cubos del placeholder: Puno, Pomo, Guarda, Hoja y Punta; ningún script los usa).
// Si se vuelve a ejecutar alguno de esos builders (rehacen el placeholder), hay que volver a ejecutar este script.
// Antes: ArtSource/Blender/Entorno/build_entorno.py (pasos herrtex y herr). Idempotente. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Realista/HerramientasRealistaSetup.cs" --entry "HerramientasRealistaSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Después: HerramientasRealistaVerify.cs (misma carpeta).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class HerramientasRealistaSetup
{
    public const string Root = "Assets/_Game/Art/Tools/Realista";
    public const string MeshDir = Root + "/Meshes";
    public const string TexDir = Root + "/Textures";
    public const string MatDir = Root + "/Materials";
    public const string GlassPath = "Assets/_Game/Art/Environment/Realista/Materials/M_Real_FaroCristal.mat";
    public const int TexSize = 512;
    const string ShaderName = "Universal Render Pipeline/Lit";

    public struct MatSpec
    {
        public string Tex;          // T_<Tex>_Color/_Normal/_Mask
        public float Smoothness;    // multiplicador de la suavidad de la máscara (canal A)
        public float Bump;
        public bool Cutout;         // red: recorte alfa, doble cara
    }

    public static readonly Dictionary<string, MatSpec> Materials = new Dictionary<string, MatSpec>
    {
        ["M_Real_HerrMadera"] = new MatSpec { Tex = "HerrMadera", Smoothness = 1f, Bump = 1f },
        ["M_Real_HerrMaderaVieja"] = new MatSpec { Tex = "HerrMaderaVieja", Smoothness = 1f, Bump = 1f },
        ["M_Real_HerrCuerda"] = new MatSpec { Tex = "HerrCuerda", Smoothness = 1f, Bump = 1f },
        ["M_Real_HerrPiedra"] = new MatSpec { Tex = "HerrPiedra", Smoothness = 1f, Bump = 1f },
        ["M_Real_HerrHierro"] = new MatSpec { Tex = "HerrHierro", Smoothness = 1f, Bump = 1f },
        ["M_Real_HerrLaton"] = new MatSpec { Tex = "HerrLaton", Smoothness = 1f, Bump = 0.8f },
        ["M_Real_HerrRed"] = new MatSpec { Tex = "HerrRed", Smoothness = 1f, Bump = 0.8f, Cutout = true },
    };

    public const string MAD = "M_Real_HerrMadera", VIE = "M_Real_HerrMaderaVieja", CUE = "M_Real_HerrCuerda";
    public const string PIE = "M_Real_HerrPiedra", HIE = "M_Real_HerrHierro", LAT = "M_Real_HerrLaton";
    public const string RED = "M_Real_HerrRed", CRI = "M_Real_FaroCristal";

    // Prefab, GUID que debe conservar, FBX (malla del mismo nombre) y materiales por submalla (orden de ent_herr.py)
    public struct Piece
    {
        public string Prefab, Guid, Fbx;
        public string[] Mats;
    }

    public static readonly Piece[] Pieces =
    {
        new Piece { Prefab = "Assets/_Game/Prefabs/Tools/Hacha_Visual.prefab", Guid = "eb61561610f16c9408aff54974a8749e", Fbx = "Hacha_Real", Mats = new[] { MAD, PIE, CUE } },
        new Piece { Prefab = "Assets/_Game/Prefabs/Tools/Pico_Visual.prefab", Guid = "5a2424e2236294a448d4dd3a86ce304e", Fbx = "Pico_Real", Mats = new[] { MAD, HIE, CUE } },
        new Piece { Prefab = "Assets/_Game/Prefabs/Tools/Red_Visual.prefab", Guid = "2c1b6f906a3dbeb43adb4766d326f4f1", Fbx = "Red_Real", Mats = new[] { MAD, CUE, RED } },
        new Piece { Prefab = "Assets/_Game/Prefabs/Weapons/RemoGarrote_Visual.prefab", Guid = "163955adbfa37574e9a49b5503627ef4", Fbx = "Remo_Real", Mats = new[] { VIE, CUE } },
        new Piece { Prefab = "Assets/_Game/Prefabs/Weapons/Arpon_Visual.prefab", Guid = "0c977ffb9a9a45b40bcc499c8739fb97", Fbx = "Arpon_Real", Mats = new[] { MAD, PIE, CUE } },
        new Piece { Prefab = "Assets/_Game/Prefabs/Weapons/EspadaFaro_Visual.prefab", Guid = "b106247af5707114792101da16f24de8", Fbx = "Espada_Real", Mats = new[] { HIE, LAT, CUE } },
        new Piece { Prefab = "Assets/_Game/Prefabs/Weapons/Linterna_Visual.prefab", Guid = "44b3f444674632a44bd0bbc9164a844f", Fbx = "Linterna_Real", Mats = new[] { LAT, CUE, CRI } },
    };

    // Cubos del placeholder de la espada (FloorsBuilder): se borran
    public static readonly string[] SwordPlaceholder = { "Puno", "Pomo", "Guarda", "Hoja", "Punta" };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var shader = Shader.Find(ShaderName);
        if (shader == null) return "ABORT: no se encuentra " + ShaderName;
        AssetDatabase.Refresh();         // las carpetas y archivos de Blender aún no están importados
        if (!AssetDatabase.IsValidFolder(Root)) return "ABORT: falta " + Root + " (build_entorno.py, pasos herrtex y herr)";
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");

        ImportTextures(log);
        ImportModels(log);
        var mats = new Dictionary<string, Material>();
        foreach (var kv in Materials) mats[kv.Key] = BuildMaterial(kv.Key, kv.Value, shader, log);
        var glass = AssetDatabase.LoadAssetAtPath<Material>(GlassPath);
        if (glass == null) return log + "ABORT: falta " + GlassPath + " (FaroRealistaSetup, paso 3)";
        mats[CRI] = glass;
        AssetDatabase.SaveAssets();

        foreach (var piece in Pieces)
        {
            var error = SetupPrefab(piece, mats, log);
            if (error != null) return log + "ABORT: " + error;
        }
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // ---------- Importación ----------

    static void ImportTextures(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(TexDir, "T_Herr*").Where(p => p.EndsWith(".jpg") || p.EndsWith(".png")))
        {
            var asset = path.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(asset);
            if (imp == null) { AssetDatabase.ImportAsset(asset); imp = (TextureImporter)AssetImporter.GetAtPath(asset); }
            var name = Path.GetFileNameWithoutExtension(asset);
            var cutout = name == "T_HerrRed_Color";
            imp.textureType = name.EndsWith("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = name.EndsWith("_Color");
            imp.alphaSource = name.EndsWith("_Mask") || cutout ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = cutout;
            imp.mipmapEnabled = true;
            imp.mipMapsPreserveCoverage = cutout;          // la red no se deshace de lejos
            imp.alphaTestReferenceValue = 0.5f;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 2;
            imp.maxTextureSize = TexSize;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.crunchedCompression = false;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Texturas de herramientas: {n} ({TexSize}, mipmaps, CompressedHQ, aniso 2)");
    }

    static void ImportModels(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(MeshDir, "*_Real.fbx"))
        {
            var asset = path.Replace('\\', '/');
            var imp = (ModelImporter)AssetImporter.GetAtPath(asset);
            if (imp == null) { AssetDatabase.ImportAsset(asset); imp = (ModelImporter)AssetImporter.GetAtPath(asset); }
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.importBlendShapes = false;
            imp.importVisibility = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.addCollider = false;
            imp.generateSecondaryUV = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.isReadable = false;          // van en la mano: sin static batching, no hace falta leerlas en CPU
            imp.weldVertices = true;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Modelos de herramientas: {n} FBX");
    }

    public static Mesh LoadMesh(string fbx)
    {
        return AssetDatabase.LoadAllAssetsAtPath(MeshDir + "/" + fbx + ".fbx").OfType<Mesh>().FirstOrDefault(m => m.name == fbx);
    }

    // ---------- Materiales ----------

    static Texture2D Tex(string tex, string kind)
    {
        foreach (var ext in new[] { ".png", ".jpg" })
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_" + tex + "_" + kind + ext);
            if (t != null) return t;
        }
        return null;
    }

    static Material BuildMaterial(string name, MatSpec spec, Shader shader, System.Text.StringBuilder log)
    {
        var path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetFloat("_WorkflowMode", 1f);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", Tex(spec.Tex, "Color"));
        mat.SetTexture("_BumpMap", Tex(spec.Tex, "Normal"));
        mat.SetFloat("_BumpScale", spec.Bump);
        var mask = Tex(spec.Tex, "Mask");
        mat.SetTexture("_MetallicGlossMap", mask);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", spec.Smoothness);
        mat.SetFloat("_SmoothnessTextureChannel", 0f);
        mat.SetTexture("_OcclusionMap", mask);
        mat.SetFloat("_OcclusionStrength", 1f);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        mat.SetFloat("_Surface", 0f);
        mat.SetFloat("_CastShadows", 1f);
        mat.SetFloat("_ReceiveShadows", 1f);
        if (spec.Cutout)
        {
            // Como las hojas del paso 2: recorte (cola AlphaTest, sin transparencia), doble cara, sin reflejos del entorno
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_EnvironmentReflections", 0f);
        }
        else
        {
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_Cull", 2f);
            mat.SetFloat("_EnvironmentReflections", 1f);
        }
        mat.enableInstancing = false;           // SRP Batcher (style.md 2.3)
        Validate(mat, log);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Lo mismo que hace el Editor al cargar un material de URP Lit (palabras clave, cola, pasadas, blend)
    static void Validate(Material mat, System.Text.StringBuilder log)
    {
        var type = typeof(BaseShaderGUI).Assembly.GetType("UnityEditor.Rendering.Universal.ShaderGUI.LitShader");
        if (type == null)
        {
            log.AppendLine("AVISO: no se encuentra LitShader de URP; " + mat.name + " sin validar");
            return;
        }
        var gui = (ShaderGUI)Activator.CreateInstance(type, true);
        gui.ValidateMaterial(mat);
    }

    // ---------- Prefabs ----------

    static string SetupPrefab(Piece piece, Dictionary<string, Material> mats, System.Text.StringBuilder log)
    {
        var guid = AssetDatabase.AssetPathToGUID(piece.Prefab);
        if (guid != piece.Guid) return $"{piece.Prefab}: GUID {guid}, se esperaba {piece.Guid}";
        var mesh = LoadMesh(piece.Fbx);
        if (mesh == null) return "falta la malla " + piece.Fbx + " (build_entorno.py --step=herr)";
        if (mesh.subMeshCount != piece.Mats.Length) return $"{piece.Fbx}: {mesh.subMeshCount} submallas para {piece.Mats.Length} materiales";
        var materials = piece.Mats.Select(n => mats[n]).ToArray();

        var root = PrefabUtility.LoadPrefabContents(piece.Prefab);
        try
        {
            if (root.transform.Find("Tip") == null) return piece.Prefab + ": falta el hijo Tip";
            var removed = 0;
            foreach (var n in SwordPlaceholder)
            {
                var t = root.transform.Find(n);
                if (t == null) continue;
                Object.DestroyImmediate(t.gameObject);
                removed++;
            }
            var model = root.transform.Find("Model");
            if (model == null)
            {
                model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
                model.SetSiblingIndex(0);
            }
            model.gameObject.layer = root.layer;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            var mf = model.GetComponent<MeshFilter>();
            if (mf == null) mf = model.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = model.GetComponent<MeshRenderer>();
            if (mr == null) mr = model.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.enabled = true;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            PrefabUtility.SaveAsPrefabAsset(root, piece.Prefab);
            log.AppendLine($"{Path.GetFileNameWithoutExtension(piece.Prefab)}: {piece.Fbx} {Tris(mesh)} tris, {string.Join(", ", piece.Mats)}"
                + (removed > 0 ? $"; {removed} cubos del placeholder borrados" : ""));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return null;
    }

    public static int Tris(Mesh m)
    {
        var n = 0;
        for (var i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3;
        return n;
    }
}
