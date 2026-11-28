// Faro a la Deriva - Comprobación del faro realista, paso 3 (después de FaroRealistaSetup.cs).
//   Verify: en Mar.unity (sin guardar), Faro_Placeholder conserva sus componentes, sus colliders (número, tipo, capa,
//           malla o tamaño) y sus puntos (aparición, amarre, anclas de la linterna, haz, timón, obras); ningún Real_*
//           lleva collider; las piezas low-poly sustituidas tienen el MeshRenderer apagado y los Real_* encendido, con
//           LODGroup de dos niveles, mallas del FBX dentro del presupuesto (style.md 2.1) y materiales en orden.
//           Materiales URP Lit estables (volver a validarlos con el ShaderGUI de URP no cambia palabras clave, cola ni
//           pasadas), cristal transparente sin sombra, texturas 1024 BC7/BC5 con mipmaps y ninguna textura de color del
//           faro en la banda amarilla reservada a la luz (style.md 1.4), contando el tinte del material (la pintura).
//           La luz de la lámpara y del haz (M_Lampara_*, M_Haz_*) no entra: es la única que puede ser amarilla.
//   Capture: capturas en modo edición, sin guardar la escena (copias del faro con 1, 2 y 3 pisos; perfiles de luz con
//            DayNightLighting como EntornoRealistaVerify): faro-realista-dia.png, faro-realista-pisos.png y
//            faro-realista-detalle.png. Las de noche (haz, lámpara, ecos) se hacen en modo Play: el cono del haz se
//            genera en ejecución. Ver docs/design/Pisos del faro.md, "Faro realista".
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Realista/FaroRealistaVerify.cs" --entry "FaroRealistaVerify.Verify" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.World;
using FaroALaDeriva.World.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class FaroRealistaVerify
{
    const string Root = "Assets/_Game/Art/Environment/Realista";
    const string MeshDir = Root + "/Meshes";
    const string TexDir = Root + "/Textures";
    const string MatDir = Root + "/Materials";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string FaroName = "Faro_Placeholder";

    // Componentes de la raíz del faro (en orden)
    static readonly string[] RootComponents = { "Transform", "NetworkObject", "Rigidbody", "LighthouseFloat", "LighthouseSpawnPoints",
        "LighthouseState", "LighthouseDebugReadout", "BrumaFlood", "BrumaFloodVisual", "NightRetry", "BoatDock", "LighthouseFloors", "LighthouseNavigation" };

    // Puntos que no deben moverse (posición local)
    static readonly (string path, Vector3 pos)[] Points =
    {
        ("PuntosAparicion/SpawnPoint_P1_Rojo", new Vector3(0f, 1.2f, -4.2f)),
        ("PuntosAparicion/SpawnPoint_P2_Verde", new Vector3(-4.2f, 1.2f, 0f)),
        ("PuntosAparicion/SpawnPoint_P3_Violeta", new Vector3(0f, 1.2f, 4.2f)),
        ("PuntosAparicion/SpawnPoint_P4_Hueso", new Vector3(4.2f, 1.2f, 0f)),
        ("Amarre_Bote", new Vector3(7.55f, 0f, 0f)),
        ("Amarre_Bote_Cubierta", new Vector3(5.5f, 2.2f, 0f)),
        ("Piso1_Base/Linterna_Haz", new Vector3(0f, 5.1f, 0f)),
        ("Piso1_Base/Linterna_Haz/Haz_Pivote", new Vector3(0f, 0.72f, 0f)),
        ("Piso1_Base/Obra_Piso2", new Vector3(-1.342f, 1.2f, -3.015f)),
        ("Piso1_Base/Obra_Piso2/PuntoInteraccion", new Vector3(0f, 1f, 0.55f)),
        ("Piso2_Taller/Torre_Piso2/AnclaLinterna", new Vector3(0f, 8.4f, 0f)),
        ("Piso2_Taller/Obra_Piso3", new Vector3(1.038f, 5.1f, -3.395f)),
        ("Piso3_Timon/Torre_Piso3/AnclaLinterna", new Vector3(0f, 10.7f, 0f)),
        ("Piso3_Timon/Timon", new Vector3(2.95f, 8.4f, 0f)),
        ("Piso3_Timon/Timon/Rueda", new Vector3(0f, 1.15f, 0.2f)),
        ("Piso3_Timon/PuntoTimonel", new Vector3(2.1f, 8.4f, 0f)),
    };

    // Colliders del faro (medidos antes del paso 3): número por tipo
    const int ExpectedBox = 38, ExpectedMesh = 18, ExpectedOther = 0;

    // Presupuesto propuesto en style.md 2.1 para el faro realista: piso LOD0 10.000 / LOD1 3.000 (el piso 2 cuenta su
    // remate), linterna 4.000 / 2.000, timón y obra como props (1.500 / 500 y 800 / 250)
    static readonly Dictionary<string, (int lod0, int lod1)> Budget = new Dictionary<string, (int, int)>
    {
        ["Faro_Base"] = (10000, 3000), ["Faro_Piso2"] = (8000, 2400), ["Faro_Piso2_Remate"] = (2000, 600),
        ["Faro_Piso3"] = (10000, 3000), ["Faro_Linterna"] = (4000, 2000), ["Faro_Obra"] = (800, 250),
        ["Faro_Timon_Rueda"] = (1000, 350), ["Faro_Timon_Pedestal"] = (500, 150),
    };

    // Copia de la tabla de FaroRealistaSetup ("script run" compila un solo archivo): Real_* -> (FBX, materiales, piezas apagadas)
    static readonly (string child, string[] parents, string fbx, string[] mats, string[] hide)[] Pieces =
    {
        ("Real_Base", new[] { "Piso1_Base" }, "Faro_Base", new[] { "M_Real_FaroSilleria", "M_Real_FaroEncalado", "M_Real_FaroPintura", "M_Real_Tablones", "M_Real_FaroHierro" },
            new[] { "Piso1_Base/Cubierta", "Piso1_Base/Borde", "Piso1_Base/Rampa_Agua", "Piso1_Base/Torre_Piso1" }),
        ("Real_Obra", new[] { "Piso1_Base/Obra_Piso2/Visual", "Piso2_Taller/Obra_Piso3/Visual" }, "Faro_Obra", new[] { "M_Real_FaroSilleria", "M_Real_Tablones" },
            new[] { "Piso1_Base/Obra_Piso2/Visual", "Piso2_Taller/Obra_Piso3/Visual" }),
        ("Real_Linterna", new[] { "Piso1_Base/Linterna_Haz/Visual" }, "Faro_Linterna", new[] { "M_Real_FaroHierro", "M_Real_FaroCristal", "M_Real_FaroPintura" },
            new[] { "Piso1_Base/Linterna_Haz/Visual" }),
        ("Real_Piso2", new[] { "Piso2_Taller" }, "Faro_Piso2", new[] { "M_Real_FaroSilleria", "M_Real_FaroEncalado", "M_Real_Tablones", "M_Real_FaroHierro" },
            new[] { "Piso2_Taller/Escalera", "Piso2_Taller/Escalera_Barandilla", "Piso2_Taller/Galeria", "Piso2_Taller/Galeria_Barandilla", "Piso2_Taller/Hueco_Barandilla",
                "Piso2_Taller/Salida_Barandilla", "Piso2_Taller/Puntales", "Piso2_Taller/Torre_Piso2/Columna" }),
        ("Real_Remate", new[] { "Piso2_Taller/Torre_Piso2/Tejado" }, "Faro_Piso2_Remate", new[] { "M_Real_FaroSilleria", "M_Real_FaroPintura" },
            new[] { "Piso2_Taller/Torre_Piso2/Franja", "Piso2_Taller/Torre_Piso2/Tejado" }),
        ("Real_Piso3", new[] { "Piso3_Timon" }, "Faro_Piso3", new[] { "M_Real_FaroSilleria", "M_Real_FaroEncalado", "M_Real_FaroPintura", "M_Real_Tablones", "M_Real_FaroHierro" },
            new[] { "Piso3_Timon/Escalera", "Piso3_Timon/Escalera_Barandilla", "Piso3_Timon/Cubierta_Centro", "Piso3_Timon/Cubierta_AnilloInterior", "Piso3_Timon/Cubierta_AnilloExterior",
                "Piso3_Timon/Cubierta_Barandilla", "Piso3_Timon/Hueco_Barandilla", "Piso3_Timon/Puntales", "Piso3_Timon/Torre_Piso3" }),
        ("Real_Pedestal", new[] { "Piso3_Timon/Timon" }, "Faro_Timon_Pedestal", new[] { "M_Real_FaroSilleria", "M_Real_Tablones", "M_Real_FaroHierro" },
            new[] { "Piso3_Timon/Timon/Pedestal", "Piso3_Timon/Timon/Pedestal_Base" }),
        ("Real_Rueda", new[] { "Piso3_Timon/Timon/Rueda" }, "Faro_Timon_Rueda", new[] { "M_Real_Tablones", "M_Real_FaroHierro" },
            new[] { "Piso3_Timon/Timon/Rueda" }),
    };

    static readonly string[] FaroMaterials = { "M_Real_FaroSilleria", "M_Real_FaroEncalado", "M_Real_FaroPintura", "M_Real_FaroHierro", "M_Real_FaroCristal" };

    static int _fails;

    static void Check(System.Text.StringBuilder log, bool ok, string what)
    {
        if (!ok) { _fails++; log.AppendLine("  FALLO: " + what); }
    }

    static int Tris(Mesh m)
    {
        var n = 0;
        for (var i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3;
        return n;
    }

    public static string Verify()
    {
        _fails = 0;
        var log = new System.Text.StringBuilder();
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
        var previous = string.IsNullOrEmpty(active.path) ? MarPath : active.path;
        try
        {
            VerifyScene(log);
        }
        finally
        {
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
        VerifyMaterials(log);
        VerifyTextures(log);
        log.AppendLine(_fails == 0 ? "OK" : $"FALLOS: {_fails}");
        return log.ToString();
    }

    static void VerifyScene(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        Check(log, faro != null, "falta " + FaroName);
        if (faro == null) return;
        var comps = faro.GetComponents<Component>().Select(c => c.GetType().Name).ToArray();
        Check(log, comps.SequenceEqual(RootComponents), "componentes de la raíz cambiados: " + string.Join(",", comps));
        var t = faro.transform;
        Check(log, t.Find("Piso2_Taller") != null && !t.Find("Piso2_Taller").gameObject.activeSelf
            && t.Find("Piso3_Timon") != null && !t.Find("Piso3_Timon").gameObject.activeSelf, "Piso2_Taller y Piso3_Timon deben seguir apagados");
        foreach (var (path, pos) in Points)
        {
            var p = t.Find(path);
            Check(log, p != null && (p.localPosition - pos).magnitude < 0.01f, $"punto {path} movido o ausente ({(p != null ? p.localPosition.ToString("F3") : "-")})");
        }
        // Colliders: mismos que antes, ninguno en un Real_*
        var colliders = faro.GetComponentsInChildren<Collider>(true);
        var box = colliders.Count(c => c is BoxCollider);
        var mesh = colliders.Count(c => c is MeshCollider);
        var other = colliders.Length - box - mesh;
        Check(log, box == ExpectedBox && mesh == ExpectedMesh && other == ExpectedOther, $"colliders: {box} caja, {mesh} malla, {other} otros");
        Check(log, colliders.All(c => !InReal(c.transform)), "hay colliders dentro de un Real_*");
        Check(log, colliders.OfType<MeshCollider>().All(c => c.sharedMesh != null && AssetDatabase.GetAssetPath(c.sharedMesh).StartsWith("Assets/_Game/Art/Lighthouse/Placeholder/")),
            "un MeshCollider ya no usa su malla low-poly");
        log.AppendLine($"Colliders del faro: {box} de caja y {mesh} de malla, sin cambios; {Points.Length} puntos en su sitio");

        // Piezas
        foreach (var piece in Pieces)
        {
            var m0 = LoadMesh(piece.fbx, "LOD0");
            var m1 = LoadMesh(piece.fbx, "LOD1");
            var (b0, b1) = Budget[piece.fbx];
            Check(log, m0 != null && m1 != null && Tris(m0) <= b0 && Tris(m1) <= b1, $"{piece.fbx}: presupuesto {b0}/{b1}");
            Check(log, m0 != null && m0.subMeshCount == piece.mats.Length && m1 != null && m1.subMeshCount == piece.mats.Length
                && m0.HasVertexAttribute(VertexAttribute.Tangent) && m0.HasVertexAttribute(VertexAttribute.TexCoord0), $"{piece.fbx}: submallas, tangentes o UV");
            foreach (var parentPath in piece.parents)
            {
                var real = t.Find(parentPath + "/" + piece.child);
                Check(log, real != null, $"falta {parentPath}/{piece.child}");
                if (real == null) continue;
                var r0 = real.GetComponent<MeshRenderer>();
                var lod1 = real.Find("LOD1");
                var r1 = lod1 != null ? lod1.GetComponent<MeshRenderer>() : null;
                Check(log, real.GetComponent<MeshFilter>().sharedMesh == m0 && lod1 != null && lod1.GetComponent<MeshFilter>().sharedMesh == m1,
                    $"{piece.child}: mallas");
                Check(log, r0 != null && r0.enabled && r1 != null && r1.enabled
                    && r0.sharedMaterials.Select(x => x != null ? x.name : "-").SequenceEqual(piece.mats)
                    && r1.sharedMaterials.Select(x => x != null ? x.name : "-").SequenceEqual(piece.mats), $"{parentPath}/{piece.child}: renderers o materiales");
                var lods = real.GetComponent<LODGroup>()?.GetLODs();
                Check(log, lods != null && lods.Length == 2 && lods[0].renderers.SequenceEqual(new Renderer[] { r0 }) && lods[1].renderers.SequenceEqual(new Renderer[] { r1 }),
                    $"{parentPath}/{piece.child}: LODGroup");
            }
            var stillOn = 0;
            foreach (var path in piece.hide)
            {
                var h = t.Find(path);
                Check(log, h != null, "falta " + path);
                if (h == null) continue;
                stillOn += h.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.enabled && !InReal(r.transform));
            }
            Check(log, stillOn == 0, $"{piece.child}: {stillOn} MeshRenderer low-poly encendidos");
            if (m0 != null && m1 != null)
                log.AppendLine($"{piece.child} ({piece.fbx}): {Tris(m0)} / {Tris(m1)} tris, {piece.mats.Length} materiales, tamaño {m0.bounds.size.x:F2} x {m0.bounds.size.y:F2} x {m0.bounds.size.z:F2}");
        }
        // Orientación: la rampa de Faro_Base sale por +X/-Z (cara 3, 135°) como el collider Rampa_Agua
        var baseMesh = LoadMesh("Faro_Base", "LOD0");
        Check(log, baseMesh != null && Mathf.Abs(baseMesh.bounds.max.x - 8.83f) < 0.05f && Mathf.Abs(baseMesh.bounds.min.z + 8.83f) < 0.05f,
            "Faro_Base girada: la rampa no sale por +X/-Z");
        // El haz (lente, cono y foco) y la lámpara de aceite no se tocan
        var lens = t.Find("Piso1_Base/Linterna_Haz/Haz_Pivote/Lente");
        var cone = t.Find("Piso1_Base/Linterna_Haz/Haz_Pivote/Haz_Cono");
        Check(log, lens != null && cone != null && lens.GetComponent<MeshRenderer>().sharedMaterial.name == "M_Haz_Lente"
            && cone.GetComponent<MeshRenderer>().sharedMaterial.name == "M_Haz_Cono", "lente o cono del haz cambiados");
        var lamp = t.Find("Piso1_Base/LamparaAceite");
        Check(log, lamp != null && lamp.GetComponentsInChildren<MeshRenderer>(true).All(r => !InReal(r.transform)), "lámpara de aceite cambiada");
    }

    static bool InReal(Transform t)
    {
        for (var p = t; p != null; p = p.parent)
            if (p.name.StartsWith("Real_")) return true;
        return false;
    }

    static Mesh LoadMesh(string fbx, string lod) =>
        AssetDatabase.LoadAllAssetsAtPath(MeshDir + "/" + fbx + ".fbx").OfType<Mesh>().FirstOrDefault(m => m.name == fbx + "_" + lod);

    static void VerifyMaterials(System.Text.StringBuilder log)
    {
        var type = typeof(BaseShaderGUI).Assembly.GetType("UnityEditor.Rendering.Universal.ShaderGUI.LitShader");
        var gui = type != null ? (ShaderGUI)Activator.CreateInstance(type, true) : null;
        Check(log, gui != null, "no se encuentra LitShader de URP");
        foreach (var name in FaroMaterials)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
            Check(log, mat != null && mat.shader.name == "Universal Render Pipeline/Lit", name + ": no es URP Lit");
            if (mat == null) continue;
            var glass = name == "M_Real_FaroCristal";
            Check(log, !mat.enableInstancing, name + ": GPU instancing (rompe el SRP Batcher)");
            Check(log, !mat.IsKeywordEnabled("_EMISSION"), name + ": emisivo (solo la luz del faro brilla)");
            if (glass)
                Check(log, mat.renderQueue == (int)RenderQueue.Transparent && mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")
                    && !mat.GetShaderPassEnabled("ShadowCaster") && mat.GetFloat("_Cull") == 0f && mat.GetTexture("_BaseMap") == null
                    && mat.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF"), name + ": cristal");
            else
                Check(log, mat.GetTexture("_BaseMap") != null && mat.GetTexture("_BumpMap") != null && mat.IsKeywordEnabled("_NORMALMAP")
                    && mat.GetTexture("_MetallicGlossMap") != null && mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP")
                    && mat.GetShaderPassEnabled("ShadowCaster") && mat.GetFloat("_Cull") == 2f && mat.renderQueue <= 2450, name + ": texturas o modo opaco");
            // Estable: lo que haría el Editor al cargarlo no cambia nada (el problema de M_Lampara_*)
            if (gui != null)
            {
                var copy = new Material(mat);
                gui.ValidateMaterial(copy);
                Check(log, copy.shaderKeywords.OrderBy(k => k).SequenceEqual(mat.shaderKeywords.OrderBy(k => k)) && copy.renderQueue == mat.renderQueue
                    && copy.GetShaderPassEnabled("ShadowCaster") == mat.GetShaderPassEnabled("ShadowCaster"), name + ": la validación de URP lo cambia");
                Object.DestroyImmediate(copy);
            }
            var c = mat.GetColor("_BaseColor");
            if (glass) Check(log, !InBand(c), name + ": color en la banda amarilla");
        }
        var wood = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Real_Tablones.mat");
        Check(log, wood != null, "falta M_Real_Tablones (paso 1)");
        log.AppendLine($"Materiales del faro: {FaroMaterials.Length} + M_Real_Tablones");
    }

    static void VerifyTextures(System.Text.StringBuilder log)
    {
        var lines = new List<string>();
        foreach (var file in Directory.GetFiles(TexDir, "T_Faro*").Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")))
        {
            var asset = file.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(asset);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
            var name = Path.GetFileNameWithoutExtension(asset);
            var fmt = imp.GetAutomaticFormat("Standalone");
            var fmtOk = fmt == TextureImporterFormat.BC7 || (name.EndsWith("_Normal") && fmt == TextureImporterFormat.BC5);
            Check(log, tex.width <= 1024 && tex.height <= 1024 && imp.mipmapEnabled && fmtOk
                && (imp.textureType == TextureImporterType.NormalMap) == name.EndsWith("_Normal") && imp.sRGBTexture == name.EndsWith("_Color"),
                name + $": importación ({tex.width}, {fmt}, sRGB {imp.sRGBTexture})");
            var kb = new FileInfo(file).Length / 1024;
            if (!name.EndsWith("_Color")) { lines.Add($"{name} {kb} KB"); continue; }
            var y = Yellow(file, Color.white);
            lines.Add($"{name} {kb} KB, banda {y * 100f:F2} %");
            Check(log, y < 0.005f, name + $": {y * 100f:F1} % en la banda amarilla");
        }
        // La pintura es el encalado teñido: se comprueba el color final
        var paint = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Real_FaroPintura.mat");
        if (paint != null)
        {
            var y = Yellow(TexDir + "/T_FaroEncalado_Color.jpg", paint.GetColor("_BaseColor"));
            lines.Add($"M_Real_FaroPintura (encalado x {ColorUtility.ToHtmlStringRGB(paint.GetColor("_BaseColor"))}) banda {y * 100f:F2} %");
            Check(log, y < 0.005f, $"M_Real_FaroPintura: {y * 100f:F1} % en la banda amarilla");
        }
        log.AppendLine("Texturas (banda reservada: tono 35-65°, S >= 50 %, V >= 60 %): " + string.Join("; ", lines));
    }

    static bool InBand(Color c)
    {
        Color.RGBToHSV(c, out var h, out var s, out var v);
        return h * 360f >= 35f && h * 360f <= 65f && s >= 0.5f && v >= 0.6f;
    }

    // Fracción de píxeles en la banda amarilla; 'tint' (sRGB) se multiplica en lineal como hace URP
    static float Yellow(string file, Color tint)
    {
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(file));
        var px = tex.GetPixels();
        var lin = tint.linear;
        var n = 0;
        var count = 0;
        for (var i = 0; i < px.Length; i += 4)
        {
            var c = px[i].linear;
            var o = new Color(c.r * lin.r, c.g * lin.g, c.b * lin.b).gamma;
            if (InBand(o)) n++;
            count++;
        }
        Object.DestroyImmediate(tex);
        return n / (float)count;
    }

    // ---------- Capturas en modo edición ----------

    const string Out = "docs/adjuntos/";

    public static string Capture()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
        var previous = string.IsNullOrEmpty(active.path) ? MarPath : active.path;
        EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var log = new System.Text.StringBuilder();
        DayNightLighting lighting = null;
        try
        {
            var surface = Object.FindAnyObjectByType<SeaSurface>();
            var water = surface != null ? surface.GetComponentInChildren<Renderer>() : null;
            SeaWaves.Configure(water != null ? water.sharedMaterial : null);
            SeaWaves.PublishShaderTime(14.0);
            lighting = Object.FindAnyObjectByType<DayNightLighting>();
            var faro = GameObject.Find(FaroName);
            var cam = MakeCamera();

            // Faro completo (3 pisos) de día, desde la puerta (-Z) y algo de lado
            SetFloors(faro, 3);
            cam.transform.position = new Vector3(-13f, 7.5f, -17f);
            cam.transform.LookAt(new Vector3(0f, 4.6f, 0f));
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "faro-realista-dia.png"));

            // Detalle: puerta, ventanas y cubierta a la altura de los ojos
            cam.fieldOfView = 50f;
            cam.transform.position = new Vector3(4.6f, 2.7f, -5.6f);
            cam.transform.LookAt(new Vector3(0.2f, 2.7f, -2.3f));
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "faro-realista-detalle.png"));

            // Pisos: copias del faro con 1, 2 y 3 pisos, una al lado de otra
            cam.fieldOfView = 45f;
            var copies = new List<GameObject>();
            for (var floors = 1; floors <= 3; floors++)
            {
                var copy = floors == 3 ? faro : Object.Instantiate(faro);
                copy.transform.position = new Vector3((floors - 2) * 19f, 0f, 0f);
                SetFloors(copy, floors);
                if (copy != faro) copies.Add(copy);
            }
            cam.transform.position = new Vector3(0f, 9f, -40f);
            cam.transform.LookAt(new Vector3(0f, 4f, 0f));
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "faro-realista-pisos.png"));
            foreach (var c in copies) Object.DestroyImmediate(c);
            faro.transform.position = Vector3.zero;

        }
        finally
        {
            LightingDebug.Release();
            if (lighting != null) Invoke(lighting, "OnDisable");
            SeaWaves.ReleaseShaderTime();
            SeaWaves.Clear();
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    // Enciende los pisos como LighthouseFloors (sin red): raíces, obras, remate del piso 2 y ancla de la linterna
    static void SetFloors(GameObject faro, int floors)
    {
        var t = faro.transform;
        t.Find("Piso2_Taller").gameObject.SetActive(floors >= 2);
        t.Find("Piso3_Timon").gameObject.SetActive(floors >= 3);
        t.Find("Piso1_Base/Obra_Piso2").gameObject.SetActive(floors < 2);
        t.Find("Piso2_Taller/Obra_Piso3").gameObject.SetActive(floors < 3);
        t.Find("Piso2_Taller/Torre_Piso2/Tejado").gameObject.SetActive(floors < 3);
        t.Find("Piso2_Taller/Torre_Piso2/Franja").gameObject.SetActive(floors < 3);
        var y = floors == 1 ? 5.1f : floors == 2 ? 8.4f : 10.7f;
        t.Find("Piso1_Base/Linterna_Haz").localPosition = new Vector3(0f, y, 0f);
    }

    static Camera MakeCamera()
    {
        var tmp = new GameObject("TmpCaptureCam");
        var cam = tmp.AddComponent<Camera>();
        cam.fieldOfView = 45f; cam.farClipPlane = 1000f; cam.nearClipPlane = 0.1f;
        var data = tmp.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static void Invoke(Object target, string method)
    {
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }

    static string ShotWithPhase(DayNightLighting lighting, Camera cam, DayNightPhase phase, string file)
    {
        VolumeProfile tmpProfile = null;
        Volume volume = null;
        VolumeProfile shared = null;
        if (lighting != null)
        {
            LightingDebug.Preview(phase, 0.5f);
            Invoke(lighting, "OnDisable");
            Invoke(lighting, "OnEnable");
            Invoke(lighting, "LateUpdate");
            volume = Object.FindAnyObjectByType<Volume>();
            if (volume != null && volume.sharedProfile != null)
            {
                shared = volume.sharedProfile;
                tmpProfile = Object.Instantiate(shared);
                if (!tmpProfile.TryGet(out ColorAdjustments ca)) ca = tmpProfile.Add<ColorAdjustments>();
                var s = lighting.Current;
                ca.postExposure.Override(s.PostExposure);
                ca.colorFilter.Override(s.ColorFilter);
                ca.saturation.Override(s.Saturation);
                volume.sharedProfile = tmpProfile;
            }
        }
        var warm = new RenderTexture(64, 64, 24);
        cam.targetTexture = warm;
        for (var i = 0; i < 3; i++) cam.Render();
        cam.targetTexture = null;
        Object.DestroyImmediate(warm);
        var result = Shot(cam, file);
        if (volume != null && shared != null) volume.sharedProfile = shared;
        if (tmpProfile != null) Object.DestroyImmediate(tmpProfile);
        return result + (lighting != null ? $" ({phase}, luz {lighting.CurrentLightIntensity:F2})" : " (sin DayNightLighting)");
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
