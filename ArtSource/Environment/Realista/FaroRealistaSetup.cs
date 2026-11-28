// Faro a la Deriva - Entorno realista, paso 3: el faro (decisión docs/decisiones/Entorno realista con texturas.md).
// Cambia SOLO el visual del faro de Mar.unity. No ejecuta LighthouseBuilder, FloorsBuilder ni ningún otro builder:
//   1. Importación de Realista/Textures/T_Faro*.* (como EntornoRealistaSetup: 1024, mipmaps, BC7/BC5) y de
//      Realista/Meshes/Faro_*.fbx (sin materiales, normales del FBX, tangentes Mikk).
//   2. Materiales URP Lit en Realista/Materials: M_Real_FaroSilleria, M_Real_FaroEncalado, M_Real_FaroPintura (el
//      encalado teñido con el acento #E8743B: franjas y cúpula), M_Real_FaroHierro y M_Real_FaroCristal (transparente,
//      doble cara, sin sombra). La madera es M_Real_Tablones del paso 1 (no se toca). Se validan con el ShaderGUI de URP
//      (LitShader.ValidateMaterial), como hace el Editor al cargarlos: así no cambian solos al abrir la escena.
//   3. Mar.unity, dentro de Faro_Placeholder: añade hijos "Real_*" (MeshFilter + MeshRenderer con la malla LOD0, hijo
//      "LOD1" y LODGroup) y APAGA los MeshRenderer (enabled = false) de las piezas low-poly que sustituyen. Los
//      GameObject, colliders, puntos, componentes de red, nombres, capas y escalas no cambian. Si un Real_* ya existe
//      se reutiliza (mismos fileID en la escena al volver a ejecutarlo).
//      Real_Base        Piso1_Base (casco, cubierta, borde, rampa, Torre_Piso1)
//      Real_Obra        Piso1_Base/Obra_Piso2/Visual y Piso2_Taller/Obra_Piso3/Visual (se ven mientras falta el piso)
//      Real_Linterna    Piso1_Base/Linterna_Haz/Visual (sube con la linterna; lente, cono y foco del haz sin tocar)
//      Real_Piso2       Piso2_Taller (escalera, galería, barandillas, puntales, columna)
//      Real_Remate      Piso2_Taller/Torre_Piso2/Tejado (franja y tejado: se apagan con el piso 3, LighthouseFloorLevel.replaces)
//      Real_Piso3       Piso3_Timon (escalera, cubierta, barandillas, puntales, columna, franja y tejado)
//      Real_Pedestal    Piso3_Timon/Timon;  Real_Rueda  Piso3_Timon/Timon/Rueda (gira con HelmWheelVisual)
// Si se vuelve a ejecutar LighthouseBuilder, FloorsBuilder o BeamBuilder (rehacen piezas con renderers encendidos y sin
// los Real_*), hay que volver a ejecutar este script después de toda la cadena de builders.
// Antes: ArtSource/Blender/Entorno/build_entorno.py (pasos farotex y faro). Idempotente. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Realista/FaroRealistaSetup.cs" --entry "FaroRealistaSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir la escena que estaba abierta.
// Después: FaroRealistaVerify.cs (misma carpeta).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class FaroRealistaSetup
{
    public const string Root = "Assets/_Game/Art/Environment/Realista";
    public const string MeshDir = Root + "/Meshes";
    public const string TexDir = Root + "/Textures";
    public const string MatDir = Root + "/Materials";
    public const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    public const string FaroName = "Faro_Placeholder";
    public const string RealPrefix = "Real_";
    const string ShaderName = "Universal Render Pipeline/Lit";

    public struct MatSpec
    {
        public string Color, Normal, Mask, Hex;
        public float Smoothness, Alpha;
        public bool Glass;
    }

    public static readonly Dictionary<string, MatSpec> Materials = new Dictionary<string, MatSpec>
    {
        ["M_Real_FaroSilleria"] = new MatSpec { Color = "T_FaroSilleria_Color.jpg", Normal = "T_FaroSilleria_Normal.jpg", Mask = "T_FaroSilleria_Mask.png", Hex = "#FFFFFF", Smoothness = 0.7f },
        ["M_Real_FaroEncalado"] = new MatSpec { Color = "T_FaroEncalado_Color.jpg", Normal = "T_FaroEncalado_Normal.jpg", Mask = "T_FaroEncalado_Mask.png", Hex = "#FFFFFF", Smoothness = 0.8f },
        // Acento de style.md sobre el encalado: rojo anaranjado desvaído (tono ~20°, fuera de la banda amarilla)
        ["M_Real_FaroPintura"] = new MatSpec { Color = "T_FaroEncalado_Color.jpg", Normal = "T_FaroEncalado_Normal.jpg", Mask = "T_FaroEncalado_Mask.png", Hex = "#E8743B", Smoothness = 1.2f },
        ["M_Real_FaroHierro"] = new MatSpec { Color = "T_FaroHierro_Color.jpg", Normal = "T_FaroHierro_Normal.png", Mask = "T_FaroHierro_Mask.png", Hex = "#FFFFFF", Smoothness = 1f },
        // Cristal de la linterna: casi transparente, gris azulado (nada de amarillo: la luz la pone el haz). Sin reflejos del
        // entorno: con la sonda de reflexión del cielo de día, de noche y con el faro apagado brillaba más que la lámpara
        ["M_Real_FaroCristal"] = new MatSpec { Hex = "#7F9499", Alpha = 0.2f, Smoothness = 0.9f, Glass = true },
    };
    public const string WoodMaterial = "M_Real_Tablones";   // paso 1 (weathered_planks); solo se usa

    // Pieza visual: FBX, rutas de los padres (bajo Faro_Placeholder), materiales por submalla, piezas low-poly cuyo
    // MeshRenderer se apaga (rutas bajo el faro; se apagan todos los renderers de su subárbol salvo los Real_*),
    // alturas de LOD (LOD1 0 = no se recorta nunca) y si el hijo copia la transformación del faro (true) o va en el
    // origen del padre (false).
    public struct Piece
    {
        public string Fbx, Child;
        public string[] Parents, Mats, Hide;
        public float Lod0, Lod1;
        public bool FaroSpace;
    }

    const string SIL = "M_Real_FaroSilleria", ENC = "M_Real_FaroEncalado", PIN = "M_Real_FaroPintura";
    const string MAD = WoodMaterial, HIE = "M_Real_FaroHierro", CRI = "M_Real_FaroCristal";

    public static readonly Piece[] Pieces =
    {
        new Piece { Fbx = "Faro_Base", Child = "Real_Base", Parents = new[] { "Piso1_Base" }, Mats = new[] { SIL, ENC, PIN, MAD, HIE },
            Hide = new[] { "Piso1_Base/Cubierta", "Piso1_Base/Borde", "Piso1_Base/Rampa_Agua", "Piso1_Base/Torre_Piso1" }, Lod0 = 0.08f, Lod1 = 0f, FaroSpace = true },
        new Piece { Fbx = "Faro_Obra", Child = "Real_Obra", Parents = new[] { "Piso1_Base/Obra_Piso2/Visual", "Piso2_Taller/Obra_Piso3/Visual" }, Mats = new[] { SIL, MAD },
            Hide = new[] { "Piso1_Base/Obra_Piso2/Visual", "Piso2_Taller/Obra_Piso3/Visual" }, Lod0 = 0.1f, Lod1 = 0.01f },
        new Piece { Fbx = "Faro_Linterna", Child = "Real_Linterna", Parents = new[] { "Piso1_Base/Linterna_Haz/Visual" }, Mats = new[] { HIE, CRI, PIN },
            Hide = new[] { "Piso1_Base/Linterna_Haz/Visual" }, Lod0 = 0.05f, Lod1 = 0f },
        new Piece { Fbx = "Faro_Piso2", Child = "Real_Piso2", Parents = new[] { "Piso2_Taller" }, Mats = new[] { SIL, ENC, MAD, HIE },
            Hide = new[] { "Piso2_Taller/Escalera", "Piso2_Taller/Escalera_Barandilla", "Piso2_Taller/Galeria", "Piso2_Taller/Galeria_Barandilla",
                "Piso2_Taller/Hueco_Barandilla", "Piso2_Taller/Salida_Barandilla", "Piso2_Taller/Puntales", "Piso2_Taller/Torre_Piso2/Columna" },
            Lod0 = 0.08f, Lod1 = 0f, FaroSpace = true },
        new Piece { Fbx = "Faro_Piso2_Remate", Child = "Real_Remate", Parents = new[] { "Piso2_Taller/Torre_Piso2/Tejado" }, Mats = new[] { SIL, PIN },
            Hide = new[] { "Piso2_Taller/Torre_Piso2/Franja", "Piso2_Taller/Torre_Piso2/Tejado" }, Lod0 = 0.06f, Lod1 = 0f, FaroSpace = true },
        new Piece { Fbx = "Faro_Piso3", Child = "Real_Piso3", Parents = new[] { "Piso3_Timon" }, Mats = new[] { SIL, ENC, PIN, MAD, HIE },
            Hide = new[] { "Piso3_Timon/Escalera", "Piso3_Timon/Escalera_Barandilla", "Piso3_Timon/Cubierta_Centro", "Piso3_Timon/Cubierta_AnilloInterior",
                "Piso3_Timon/Cubierta_AnilloExterior", "Piso3_Timon/Cubierta_Barandilla", "Piso3_Timon/Hueco_Barandilla", "Piso3_Timon/Puntales",
                "Piso3_Timon/Torre_Piso3" }, Lod0 = 0.08f, Lod1 = 0f, FaroSpace = true },
        new Piece { Fbx = "Faro_Timon_Pedestal", Child = "Real_Pedestal", Parents = new[] { "Piso3_Timon/Timon" }, Mats = new[] { SIL, MAD, HIE },
            Hide = new[] { "Piso3_Timon/Timon/Pedestal", "Piso3_Timon/Timon/Pedestal_Base" }, Lod0 = 0.1f, Lod1 = 0.01f },
        new Piece { Fbx = "Faro_Timon_Rueda", Child = "Real_Rueda", Parents = new[] { "Piso3_Timon/Timon/Rueda" }, Mats = new[] { MAD, HIE },
            Hide = new[] { "Piso3_Timon/Timon/Rueda" }, Lod0 = 0.1f, Lod1 = 0.01f },
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
        var previous = string.IsNullOrEmpty(active.path) ? MarPath : active.path;
        var shader = Shader.Find(ShaderName);
        if (shader == null) return "ABORT: no se encuentra " + ShaderName;
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
        AssetDatabase.Refresh();

        ImportTextures(log);
        ImportModels(log);
        var mats = new Dictionary<string, Material>();
        foreach (var kv in Materials) mats[kv.Key] = BuildMaterial(kv.Key, kv.Value, shader, log);
        var wood = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + WoodMaterial + ".mat");
        if (wood == null) return log + "ABORT: falta " + WoodMaterial + " (EntornoRealistaSetup, paso 1)";
        mats[WoodMaterial] = wood;
        AssetDatabase.SaveAssets();

        try
        {
            var error = SetupScene(mats, log);
            if (error != null) return log + "ABORT: " + error;
        }
        finally
        {
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
        return log + "OK";
    }

    // ---------- Importación ----------

    static void ImportTextures(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(TexDir, "T_Faro*").Where(p => p.EndsWith(".jpg") || p.EndsWith(".png")))
        {
            var asset = path.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(asset);
            if (imp == null) { AssetDatabase.ImportAsset(asset); imp = (TextureImporter)AssetImporter.GetAtPath(asset); }
            var name = Path.GetFileNameWithoutExtension(asset);
            imp.textureType = name.EndsWith("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = name.EndsWith("_Color");
            imp.alphaSource = name.EndsWith("_Mask") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = true;
            imp.mipMapsPreserveCoverage = false;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 4;              // muros y suelos vistos de lado
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.crunchedCompression = false;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Texturas del faro: {n} (1024, mipmaps, CompressedHQ, aniso 4)");
    }

    static void ImportModels(System.Text.StringBuilder log)
    {
        var n = 0;
        foreach (var path in Directory.GetFiles(MeshDir, "Faro_*.fbx"))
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
            imp.isReadable = false;          // el faro se mueve: sin static batching, no hace falta leerla en CPU
            imp.weldVertices = true;
            imp.SaveAndReimport();
            n++;
        }
        log.AppendLine($"Modelos del faro: {n} FBX");
    }

    public static Mesh LoadMesh(string fbx, string lod)
    {
        return AssetDatabase.LoadAllAssetsAtPath(MeshDir + "/" + fbx + ".fbx").OfType<Mesh>()
            .FirstOrDefault(m => m.name == fbx + "_" + lod);
    }

    // ---------- Materiales ----------

    static Texture2D Tex(string file) => string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + file);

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
        ColorUtility.TryParseHtmlString(spec.Hex, out var color);
        if (spec.Glass) color.a = spec.Alpha;
        mat.SetFloat("_WorkflowMode", 1f);
        mat.SetColor("_BaseColor", color);
        mat.SetTexture("_BaseMap", Tex(spec.Color));
        var normal = Tex(spec.Normal);
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", 1f);
        var mask = Tex(spec.Mask);
        mat.SetTexture("_MetallicGlossMap", mask);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", spec.Smoothness);
        mat.SetFloat("_SmoothnessTextureChannel", 0f);
        mat.SetTexture("_OcclusionMap", mask);
        mat.SetFloat("_OcclusionStrength", 1f);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.SetFloat("_EnvironmentReflections", spec.Glass ? 0f : 1f);
        mat.SetFloat("_AlphaClip", 0f);
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        if (spec.Glass)
        {
            mat.SetFloat("_Surface", 1f);       // transparente
            mat.SetFloat("_Blend", 0f);         // alfa
            mat.SetFloat("_Cull", 0f);          // doble cara: se ven los cristales del otro lado
            mat.SetFloat("_CastShadows", 0f);   // no oscurece la luz de la lente ni la cubierta
            mat.SetFloat("_ReceiveShadows", 0f);
        }
        else
        {
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Cull", 2f);
            mat.SetFloat("_CastShadows", 1f);
            mat.SetFloat("_ReceiveShadows", 1f);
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

    // ---------- Escena ----------

    static string SetupScene(Dictionary<string, Material> mats, System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null) return "falta " + FaroName + " en Mar";
        // OpenScene descarga los assets sin uso: los materiales se vuelven a cargar por ruta
        var loaded = mats.Keys.ToDictionary(k => k, k => AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + k + ".mat"));

        foreach (var piece in Pieces)
        {
            var m0 = LoadMesh(piece.Fbx, "LOD0");
            var m1 = LoadMesh(piece.Fbx, "LOD1");
            if (m0 == null || m1 == null) return "faltan las mallas de " + piece.Fbx + " (build_entorno.py --step=faro)";
            if (m0.subMeshCount != piece.Mats.Length || m1.subMeshCount != piece.Mats.Length)
                return $"{piece.Fbx}: {m0.subMeshCount}/{m1.subMeshCount} submallas para {piece.Mats.Length} materiales";
            var materials = piece.Mats.Select(n => loaded[n]).ToArray();

            var hidden = 0;
            foreach (var path in piece.Hide)
            {
                var t = faro.transform.Find(path);
                if (t == null) return "falta " + FaroName + "/" + path;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (IsReal(r.transform, t)) continue;
                    if (r.enabled) { r.enabled = false; hidden++; }
                }
            }

            foreach (var parentPath in piece.Parents)
            {
                var parent = faro.transform.Find(parentPath);
                if (parent == null) return "falta " + FaroName + "/" + parentPath;
                var real = parent.Find(piece.Child);
                if (real == null)
                {
                    real = new GameObject(piece.Child).transform;
                    real.SetParent(parent, false);
                    real.gameObject.AddComponent<MeshFilter>();
                    real.gameObject.AddComponent<MeshRenderer>();
                    real.gameObject.AddComponent<LODGroup>();
                }
                real.gameObject.layer = parent.gameObject.layer;
                if (piece.FaroSpace)
                {
                    // Mismo espacio que la raíz del faro (los padres solo están trasladados)
                    real.localPosition = parent.InverseTransformPoint(faro.transform.position);
                    real.localRotation = Quaternion.Inverse(parent.rotation) * faro.transform.rotation;
                }
                else
                {
                    real.localPosition = Vector3.zero;
                    real.localRotation = Quaternion.identity;
                }
                real.localScale = Vector3.one;
                real.GetComponent<MeshFilter>().sharedMesh = m0;
                var r0 = real.GetComponent<MeshRenderer>();
                r0.sharedMaterials = materials;
                r0.enabled = true;
                var lod1 = real.Find("LOD1");
                if (lod1 == null)
                {
                    lod1 = new GameObject("LOD1").transform;
                    lod1.SetParent(real, false);
                    lod1.gameObject.AddComponent<MeshFilter>();
                    lod1.gameObject.AddComponent<MeshRenderer>();
                }
                lod1.gameObject.layer = real.gameObject.layer;
                lod1.localPosition = Vector3.zero;
                lod1.localRotation = Quaternion.identity;
                lod1.localScale = Vector3.one;
                lod1.GetComponent<MeshFilter>().sharedMesh = m1;
                var r1 = lod1.GetComponent<MeshRenderer>();
                r1.sharedMaterials = materials;
                r1.enabled = true;
                var group = real.GetComponent<LODGroup>();
                group.fadeMode = LODFadeMode.None;
                group.SetLODs(new[] { new LOD(piece.Lod0, new Renderer[] { r0 }), new LOD(piece.Lod1, new Renderer[] { r1 }) });
                group.RecalculateBounds();
                log.AppendLine($"{FaroName}/{parentPath}/{piece.Child}: {piece.Fbx} {Tris(m0)} / {Tris(m1)} tris");
            }
            log.AppendLine($"  {hidden} MeshRenderer low-poly apagados");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");
        return null;
    }

    // El renderer está dentro de un Real_* (por debajo de 'stop')
    static bool IsReal(Transform t, Transform stop)
    {
        for (var p = t; p != null && p != stop.parent; p = p.parent)
            if (p.name.StartsWith(RealPrefix)) return true;
        return false;
    }

    public static int Tris(Mesh m)
    {
        var n = 0;
        for (var i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3;
        return n;
    }
}
