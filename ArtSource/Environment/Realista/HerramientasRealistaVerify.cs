// Faro a la Deriva - Comprobación de las herramientas y armas realistas, paso 4 (después de HerramientasRealistaSetup.cs).
//   Verify: los 7 prefabs *_Visual conservan GUID, nombre, raíz sin transformar y el hijo "Tip" en su sitio; el hijo
//           "Model" lleva la malla realista del FBX con sus materiales en orden y es el único renderer; sin colliders ni
//           rigidbodies; ≤ 2.000 tris (style.md 2.1); orientación (punta en +Z, filo y bolsa de la red en -Y, chimenea de
//           la linterna en +Y, lente en +Z: detecta el giro de 180° del exportador); puño de ≤ 3,2 cm de radio (la mano
//           en mitón del Guardafaro); los datos (ToolData, WeaponData, LightWeaponData) siguen apuntando a los prefabs.
//           Materiales URP Lit estables (volver a validarlos con el ShaderGUI de URP no cambia nada), sin emisión, red con
//           recorte y doble cara; texturas 512 BC7/BC5 con mipmaps y ninguna textura de color en la banda amarilla
//           reservada a la luz del faro (style.md 1.4).
//   Capture: capturas en modo edición en Mar.unity sin guardarla (perfil de día de DayNightLighting, como
//            FaroRealistaVerify): herramientas-realistas.png (muestrario) y herramientas-en-mano.png (un Guardafaro por
//            herramienta, arriba en reposo e abajo en el impacto del golpe). La de la linterna encendida de noche se hace en
//            modo Play (el cono y el foco los crea PlayerLightWeaponVisual en ejecución).
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Realista/HerramientasRealistaVerify.cs" --entry "HerramientasRealistaVerify.Verify" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Items;
using FaroALaDeriva.World;
using FaroALaDeriva.World.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class HerramientasRealistaVerify
{
    const string Root = "Assets/_Game/Art/Tools/Realista";
    const string MeshDir = Root + "/Meshes";
    const string TexDir = Root + "/Textures";
    const string MatDir = Root + "/Materials";
    const string GlassPath = "Assets/_Game/Art/Environment/Realista/Materials/M_Real_FaroCristal.mat";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const int MaxTris = 2000;

    // Prefab, GUID, FBX, materiales y posición local del Tip (la de los builders; no debe cambiar)
    static readonly (string prefab, string guid, string fbx, string[] mats, Vector3 tip)[] Pieces =
    {
        ("Assets/_Game/Prefabs/Tools/Hacha_Visual.prefab", "eb61561610f16c9408aff54974a8749e", "Hacha_Real", new[] { "M_Real_HerrMadera", "M_Real_HerrPiedra", "M_Real_HerrCuerda" }, new Vector3(0f, -0.13f, 0.46f)),
        ("Assets/_Game/Prefabs/Tools/Pico_Visual.prefab", "5a2424e2236294a448d4dd3a86ce304e", "Pico_Real", new[] { "M_Real_HerrMadera", "M_Real_HerrHierro", "M_Real_HerrCuerda" }, new Vector3(0f, -0.22f, 0.52f)),
        ("Assets/_Game/Prefabs/Tools/Red_Visual.prefab", "2c1b6f906a3dbeb43adb4766d326f4f1", "Red_Real", new[] { "M_Real_HerrMadera", "M_Real_HerrCuerda", "M_Real_HerrRed" }, new Vector3(0f, -0.10f, 0.72f)),
        ("Assets/_Game/Prefabs/Weapons/RemoGarrote_Visual.prefab", "163955adbfa37574e9a49b5503627ef4", "Remo_Real", new[] { "M_Real_HerrMaderaVieja", "M_Real_HerrCuerda" }, new Vector3(0f, 0f, 0.82f)),
        ("Assets/_Game/Prefabs/Weapons/Arpon_Visual.prefab", "0c977ffb9a9a45b40bcc499c8739fb97", "Arpon_Real", new[] { "M_Real_HerrMadera", "M_Real_HerrPiedra", "M_Real_HerrCuerda" }, new Vector3(0f, 0f, 1.18f)),
        ("Assets/_Game/Prefabs/Weapons/EspadaFaro_Visual.prefab", "b106247af5707114792101da16f24de8", "Espada_Real", new[] { "M_Real_HerrHierro", "M_Real_HerrLaton", "M_Real_HerrCuerda" }, new Vector3(0f, 0f, 0.92f)),
        ("Assets/_Game/Prefabs/Weapons/Linterna_Visual.prefab", "44b3f444674632a44bd0bbc9164a844f", "Linterna_Real", new[] { "M_Real_HerrLaton", "M_Real_HerrCuerda", "M_Real_FaroCristal" }, new Vector3(0f, 0f, 0.21f)),
    };

    static readonly string[] ToolMaterials = { "M_Real_HerrMadera", "M_Real_HerrMaderaVieja", "M_Real_HerrCuerda", "M_Real_HerrPiedra", "M_Real_HerrHierro", "M_Real_HerrLaton", "M_Real_HerrRed" };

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
        VerifyPrefabs(log);
        VerifyData(log);
        VerifyMaterials(log);
        VerifyTextures(log);
        log.AppendLine($"ERRORES: {_fails}");
        return log.ToString();
    }

    // ---------- Prefabs ----------

    static Bounds SubBounds(Mesh m, string[] mats, string mat) => m.GetSubMesh(Array.IndexOf(mats, mat)).bounds;

    static void VerifyPrefabs(System.Text.StringBuilder log)
    {
        foreach (var p in Pieces)
        {
            var name = Path.GetFileNameWithoutExtension(p.prefab);
            Check(log, AssetDatabase.AssetPathToGUID(p.prefab) == p.guid, name + ": GUID cambiado");
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab);
            if (go == null) { Check(log, false, name + ": no se carga"); continue; }
            var t = go.transform;
            Check(log, go.name == name && t.localPosition == Vector3.zero && t.localRotation == Quaternion.identity && t.localScale == Vector3.one,
                name + ": raíz transformada (el origen es el punto de agarre)");
            var tip = t.Find("Tip");
            Check(log, tip != null && (tip.localPosition - p.tip).sqrMagnitude < 1e-8 && tip.localRotation == Quaternion.identity,
                name + ": Tip movido o sin Tip");
            Check(log, go.GetComponentsInChildren<Collider>(true).Length == 0 && go.GetComponentsInChildren<Rigidbody>(true).Length == 0,
                name + ": tiene colliders o rigidbodies");
            var model = t.Find("Model");
            var mf = model != null ? model.GetComponent<MeshFilter>() : null;
            var mr = model != null ? model.GetComponent<MeshRenderer>() : null;
            if (mf == null || mr == null || mf.sharedMesh == null) { Check(log, false, name + ": Model sin malla"); continue; }
            var mesh = mf.sharedMesh;
            Check(log, AssetDatabase.GetAssetPath(mesh) == MeshDir + "/" + p.fbx + ".fbx" && mesh.name == p.fbx, name + ": la malla no es " + p.fbx);
            Check(log, model.localPosition == Vector3.zero && model.localRotation == Quaternion.identity && model.localScale == Vector3.one,
                name + ": Model transformado");
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            Check(log, renderers.Length == 1 && renderers[0] == mr && mr.enabled, name + $": {renderers.Length} renderers (solo Model)");
            Check(log, mr.sharedMaterials.Select(m => m != null ? m.name : "null").SequenceEqual(p.mats) && mesh.subMeshCount == p.mats.Length,
                name + ": materiales " + string.Join(", ", mr.sharedMaterials.Select(m => m != null ? m.name : "null")));
            Check(log, mr.shadowCastingMode == ShadowCastingMode.On, name + ": no proyecta sombra");
            var tris = Tris(mesh);
            Check(log, tris <= MaxTris, name + $": {tris} tris > {MaxTris}");
            var b = mesh.bounds;
            var orient = Orientation(p.fbx, mesh, p.mats);
            Check(log, orient == null, name + ": orientación: " + orient);
            var grip = GripRadius(mesh);
            Check(log, grip > 0.015f && grip <= 0.032f, name + $": radio del puño {grip * 100f:F1} cm");
            log.AppendLine($"{name}: {p.fbx} {tris} tris, {mesh.vertexCount} vért., {mesh.subMeshCount} submallas; z {b.min.z:F3}..{b.max.z:F3}, y {b.min.y:F3}..{b.max.y:F3}; puño {grip * 100f:F1} cm");
        }
    }

    // Comprueba hacia dónde mira cada pieza (con el giro de 180° del exportador la punta saldría en -Z)
    static string Orientation(string fbx, Mesh m, string[] mats)
    {
        var b = m.bounds;
        if (b.max.z < 0.18f || b.min.z > -0.05f || b.max.z < -b.min.z) return $"la punta no está en +Z (z {b.min.z:F2}..{b.max.z:F2})";
        switch (fbx)
        {
            case "Hacha_Real":
            {
                var head = SubBounds(m, mats, "M_Real_HerrPiedra");
                if (head.center.z < 0.42f || head.center.z > 0.51f || head.min.y > -0.14f || head.max.y > 0.08f) return "cabeza o filo fuera de sitio (filo a -Y en z 0,465)";
                break;
            }
            case "Pico_Real":
            {
                var head = SubBounds(m, mats, "M_Real_HerrHierro");
                if (head.min.y > -0.24f || head.max.y < 0.14f || head.center.z < 0.45f) return "punta larga a -Y y corta a +Y en z 0,52";
                break;
            }
            case "Red_Real":
            {
                var net = SubBounds(m, mats, "M_Real_HerrRed");
                if (net.min.y > -0.19f || net.max.y > 0.01f || Mathf.Abs(net.center.z - 0.73f) > 0.03f) return "la bolsa no cuelga a -Y bajo el aro";
                break;
            }
            case "Remo_Real":
                if (b.extents.x < 0.09f || b.extents.y > 0.045f) return "la pala no es ancha en X y plana en Y";
                break;
            case "Arpon_Real":
            {
                var pt = SubBounds(m, mats, "M_Real_HerrPiedra");
                if (pt.max.z < 1.3f || pt.min.z < 0.95f) return "la punta de sílex no está en z 1,0-1,33";
                break;
            }
            case "Espada_Real":
            {
                var blade = SubBounds(m, mats, "M_Real_HerrHierro");
                if (blade.max.z < 0.9f || blade.extents.x > 0.006f || blade.extents.y < 0.02f) return "la hoja no es plana en X con el filo en Y";
                break;
            }
            case "Linterna_Real":
            {
                var lens = SubBounds(m, mats, "M_Real_FaroCristal");
                var brass = SubBounds(m, mats, "M_Real_HerrLaton");
                if (lens.center.z < 0.19f || brass.max.y < 0.08f) return "lente no en +Z o chimenea no en +Y";
                break;
            }
        }
        // Filo en -Y: el hacha y el pico bajan más que suben; la espada tiene el filo (fino) abajo
        return null;
    }

    // Radio máximo de la malla en el puño (|z| < 0,04)
    static float GripRadius(Mesh m)
    {
        var verts = m.vertices;
        var r = 0f;
        foreach (var v in verts)
            if (Mathf.Abs(v.z) < 0.04f) r = Mathf.Max(r, new Vector2(v.x, v.y).magnitude);
        return r;
    }

    // ---------- Datos ----------

    static void VerifyData(System.Text.StringBuilder log)
    {
        var lines = new List<string>();
        var byPrefab = Pieces.ToDictionary(p => p.prefab, p => 0);
        foreach (var guid in AssetDatabase.FindAssets("t:EquippableData", new[] { "Assets/_Game/Data" }))
        {
            var e = AssetDatabase.LoadAssetAtPath<EquippableData>(AssetDatabase.GUIDToAssetPath(guid));
            if (e == null || e.visualPrefab == null) continue;
            var path = AssetDatabase.GetAssetPath(e.visualPrefab);
            if (byPrefab.ContainsKey(path)) byPrefab[path]++;
            lines.Add($"{e.name} -> {Path.GetFileNameWithoutExtension(path)}");
        }
        foreach (var kv in byPrefab) Check(log, kv.Value > 0, Path.GetFileNameWithoutExtension(kv.Key) + ": ningún EquippableData lo usa");
        log.AppendLine("Datos: " + string.Join("; ", lines));
    }

    // ---------- Materiales y texturas ----------

    static void VerifyMaterials(System.Text.StringBuilder log)
    {
        var type = typeof(BaseShaderGUI).Assembly.GetType("UnityEditor.Rendering.Universal.ShaderGUI.LitShader");
        var gui = type != null ? (ShaderGUI)Activator.CreateInstance(type, true) : null;
        Check(log, gui != null, "no se encuentra LitShader de URP");
        foreach (var name in ToolMaterials)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
            Check(log, mat != null && mat.shader.name == "Universal Render Pipeline/Lit", name + ": no es URP Lit");
            if (mat == null) continue;
            var cut = name == "M_Real_HerrRed";
            Check(log, !mat.enableInstancing, name + ": GPU instancing (rompe el SRP Batcher)");
            Check(log, !mat.IsKeywordEnabled("_EMISSION"), name + ": emisivo (solo la luz del faro brilla)");
            Check(log, mat.GetTexture("_BaseMap") != null && mat.GetTexture("_BumpMap") != null && mat.IsKeywordEnabled("_NORMALMAP")
                && mat.GetTexture("_MetallicGlossMap") != null && mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP")
                && mat.GetShaderPassEnabled("ShadowCaster"), name + ": texturas o sombra");
            if (cut)
                Check(log, mat.IsKeywordEnabled("_ALPHATEST_ON") && mat.renderQueue == (int)RenderQueue.AlphaTest && mat.GetFloat("_Cull") == 0f
                    && Mathf.Approximately(mat.GetFloat("_Cutoff"), 0.5f), name + ": recorte alfa y doble cara");
            else
                Check(log, mat.GetFloat("_Cull") == 2f && mat.renderQueue <= 2450 && !mat.IsKeywordEnabled("_ALPHATEST_ON"), name + ": opaco");
            if (gui != null)
            {
                var copy = new Material(mat);
                gui.ValidateMaterial(copy);
                Check(log, copy.shaderKeywords.OrderBy(k => k).SequenceEqual(mat.shaderKeywords.OrderBy(k => k)) && copy.renderQueue == mat.renderQueue
                    && copy.GetShaderPassEnabled("ShadowCaster") == mat.GetShaderPassEnabled("ShadowCaster"), name + ": la validación de URP lo cambia");
                Object.DestroyImmediate(copy);
            }
            Check(log, !InBand(mat.GetColor("_BaseColor")), name + ": tinte en la banda amarilla");
        }
        var glass = AssetDatabase.LoadAssetAtPath<Material>(GlassPath);
        Check(log, glass != null && !glass.IsKeywordEnabled("_EMISSION") && glass.renderQueue == (int)RenderQueue.Transparent, "M_Real_FaroCristal (paso 3)");
        log.AppendLine($"Materiales: {ToolMaterials.Length} + M_Real_FaroCristal del faro");
    }

    static void VerifyTextures(System.Text.StringBuilder log)
    {
        var lines = new List<string>();
        long disk = 0, vram = 0;
        foreach (var file in Directory.GetFiles(TexDir, "T_Herr*").Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")))
        {
            var asset = file.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(asset);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
            var name = Path.GetFileNameWithoutExtension(asset);
            var fmt = imp.GetAutomaticFormat("Standalone");
            var fmtOk = fmt == TextureImporterFormat.BC7 || (name.EndsWith("_Normal") && fmt == TextureImporterFormat.BC5);
            Check(log, tex.width == 512 && tex.height == 512 && imp.mipmapEnabled && fmtOk
                && (imp.textureType == TextureImporterType.NormalMap) == name.EndsWith("_Normal") && imp.sRGBTexture == name.EndsWith("_Color"),
                name + $": importación ({tex.width}, {fmt}, sRGB {imp.sRGBTexture})");
            if (name == "T_HerrRed_Color") Check(log, imp.mipMapsPreserveCoverage && imp.alphaSource == TextureImporterAlphaSource.FromInput, name + ": cobertura del alfa");
            var kb = new FileInfo(file).Length / 1024;
            disk += kb;
            vram += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex);
            if (!name.EndsWith("_Color")) continue;
            var y = Yellow(file);
            lines.Add($"{name} {kb} KB, banda {y * 100f:F2} %");
            Check(log, y < 0.005f, name + $": {y * 100f:F1} % en la banda amarilla");
        }
        log.AppendLine($"Texturas: {disk} KB en disco, {vram / 1024} KB en memoria (editor). Banda reservada (tono 35-65°, S >= 50 %, V >= 60 %): " + string.Join("; ", lines));
    }

    static bool InBand(Color c)
    {
        Color.RGBToHSV(c, out var h, out var s, out var v);
        return h * 360f >= 35f && h * 360f <= 65f && s >= 0.5f && v >= 0.6f;
    }

    // Fracción de píxeles en la banda amarilla (la red solo cuenta donde hay cuerda: alfa >= 0,5)
    static float Yellow(string file)
    {
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(file));
        var px = tex.GetPixels();
        var n = 0;
        var count = 0;
        for (var i = 0; i < px.Length; i += 2)
        {
            if (px[i].a < 0.5f) continue;
            if (InBand(px[i])) n++;
            count++;
        }
        Object.DestroyImmediate(tex);
        return count > 0 ? n / (float)count : 0f;
    }

    // ---------- Capturas en modo edición ----------

    const string Out = "docs/adjuntos/";
    static readonly Vector3 Stage = new Vector3(-60f, 0f, -60f);       // lejos del faro y de las islas fijas

    public static string Capture()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
        var previous = string.IsNullOrEmpty(active.path) ? MarPath : active.path;
        EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var log = new System.Text.StringBuilder();
        DayNightLighting lighting = null;
        var temp = new List<GameObject>();
        try
        {
            var surface = Object.FindAnyObjectByType<SeaSurface>();
            var water = surface != null ? surface.GetComponentInChildren<Renderer>() : null;
            SeaWaves.Configure(water != null ? water.sharedMaterial : null);
            SeaWaves.PublishShaderTime(14.0);
            lighting = Object.FindAnyObjectByType<DayNightLighting>();
            var cam = MakeCamera();
            temp.Add(cam.gameObject);
            // Todo se monta en un marco girado para que el sol de día entre de tres cuartos por detrás de la cámara
            var rig = new GameObject("TmpRig").transform;
            temp.Add(rig.gameObject);
            rig.position = Stage;
            rig.rotation = Quaternion.Euler(0f, SunYaw(lighting) + 35f, 0f);
            Vector3 P(Vector3 local) => rig.TransformPoint(local);

            // Muestrario: herramientas de lado (+Z a la derecha, +Y arriba), algo giradas para ver el volumen
            var layout = new (int piece, Vector3 pos, float roll)[]
            {
                (0, new Vector3(-1.55f, 3.35f, 0f), -20f), (1, new Vector3(-1.55f, 2.85f, 0f), -20f), (2, new Vector3(-1.55f, 2.32f, 0f), -55f),
                (6, new Vector3(-1.45f, 1.8f, 0f), -25f), (3, new Vector3(0.4f, 3.3f, 0f), 75f), (5, new Vector3(0.4f, 2.75f, 0f), -15f),
                (4, new Vector3(0.05f, 2.2f, 0f), 75f),
            };
            foreach (var (piece, pos, roll) in layout)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pieces[piece].prefab);
                var go = Object.Instantiate(prefab);
                go.transform.position = P(pos);
                go.transform.rotation = rig.rotation * Quaternion.LookRotation(Vector3.right, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
                temp.Add(go);
            }
            cam.fieldOfView = 40f;
            cam.transform.position = P(new Vector3(-0.1f, 2.6f, -2.75f));
            cam.transform.LookAt(P(new Vector3(-0.1f, 2.56f, 0f)));
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "herramientas-realistas.png", 1600, 900));
            foreach (var go in temp.Skip(2)) Object.DestroyImmediate(go);
            temp.RemoveRange(2, temp.Count - 2);

            // En la mano: un Guardafaro por herramienta sobre una tarima, de tres cuartos (mira a +X y hacia la cámara: se ve la mano derecha)
            var planks = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Realista/Materials/M_Real_Tablones.mat");
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(deck.GetComponent<Collider>());
            deck.transform.position = P(new Vector3(0f, 1.0f, 0f));
            deck.transform.rotation = rig.rotation;
            deck.transform.localScale = new Vector3(11.5f, 0.2f, 2.4f);
            deck.GetComponent<Renderer>().sharedMaterial = planks;
            temp.Add(deck);
            var body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab");
            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro_Idle.anim");
            var attack = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro_Attack.anim");
            var chars = new List<(Animator anim, GameObject go)>();
            var order = new[] { 0, 1, 2, 3, 4, 5, 6 };
            var xs = new[] { -4.9f, -3.45f, -2.0f, -0.45f, 1.25f, 3.05f, 4.65f };
            for (var i = 0; i < order.Length; i++)
            {
                var go = Object.Instantiate(body);
                go.transform.position = P(new Vector3(xs[i], 1.1f, 0f));
                go.transform.rotation = rig.rotation * Quaternion.Euler(0f, 100f, 0f);
                temp.Add(go);
                var socket = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Hand_R_Socket");
                if (socket == null) { log.AppendLine("FALLO: sin Hand_R_Socket"); continue; }
                var tool = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Pieces[order[i]].prefab), socket, false);
                tool.transform.localPosition = Vector3.zero;
                tool.transform.localRotation = Quaternion.identity;
                chars.Add((go.GetComponentInChildren<Animator>(true), go));
            }
            cam.fieldOfView = 21f;
            cam.transform.position = P(new Vector3(0.0f, 2.1f, -9.8f));
            cam.transform.LookAt(P(new Vector3(0.0f, 1.95f, 0f)));
            foreach (var c in chars) Pose(c.anim, idle, 0.6f, null, 0f);
            var top = Render(lighting, cam, DayNightPhase.Day, 1600, 450);
            foreach (var c in chars) Pose(c.anim, idle, 0.6f, attack, 0.225f);
            var bottom = Render(lighting, cam, DayNightPhase.Day, 1600, 450);
            log.AppendLine(Save(Stack(top, bottom), "herramientas-en-mano.png") + " (arriba reposo, abajo impacto del golpe)");
            Object.DestroyImmediate(top);
            Object.DestroyImmediate(bottom);
        }
        finally
        {
            foreach (var go in temp) if (go != null) Object.DestroyImmediate(go);
            LightingDebug.Release();
            if (lighting != null) Invoke(lighting, "OnDisable");
            SeaWaves.ReleaseShaderTime();
            SeaWaves.Clear();
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    // Rumbo horizontal hacia el que va la luz del sol en la fase de día
    static float SunYaw(DayNightLighting lighting)
    {
        if (lighting != null)
        {
            LightingDebug.Preview(DayNightPhase.Day, 0.5f);
            Invoke(lighting, "OnDisable");
            Invoke(lighting, "OnEnable");
            Invoke(lighting, "LateUpdate");
        }
        var sun = RenderSettings.sun;
        if (sun == null) sun = Object.FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional && l.enabled);
        if (sun == null) return 0f;
        var f = sun.transform.forward;
        f.y = 0f;
        return f.sqrMagnitude < 1e-4f ? 0f : Quaternion.LookRotation(f.normalized).eulerAngles.y;
    }

    // Pose de un clip (y encima otro, como la capa UpperBody del Animator) en modo edición
    static void Pose(Animator anim, AnimationClip a, float ta, AnimationClip b, float tb)
    {
        if (anim == null) return;
        if (a != null) a.SampleAnimation(anim.gameObject, ta);
        if (b != null) b.SampleAnimation(anim.gameObject, tb);
    }

    static Camera MakeCamera()
    {
        var tmp = new GameObject("TmpCaptureCam");
        var cam = tmp.AddComponent<Camera>();
        cam.fieldOfView = 45f; cam.farClipPlane = 1000f; cam.nearClipPlane = 0.05f;
        var data = tmp.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static void Invoke(Object target, string method)
    {
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }

    static string ShotWithPhase(DayNightLighting lighting, Camera cam, DayNightPhase phase, string file, int w, int h)
    {
        var tex = Render(lighting, cam, phase, w, h);
        var result = Save(tex, file);
        Object.DestroyImmediate(tex);
        return result + (lighting != null ? $" ({phase}, luz {lighting.CurrentLightIntensity:F2})" : " (sin DayNightLighting)");
    }

    // Igual que FaroRealistaVerify: perfil de la fase con DayNightLighting y su ajuste de color en un perfil temporal
    static Texture2D Render(DayNightLighting lighting, Camera cam, DayNightPhase phase, int w, int h)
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
        if (volume != null && shared != null) volume.sharedProfile = shared;
        if (tmpProfile != null) Object.DestroyImmediate(tmpProfile);
        return tex;
    }

    static Texture2D Stack(Texture2D top, Texture2D bottom)
    {
        var tex = new Texture2D(top.width, top.height + bottom.height, TextureFormat.RGB24, false);
        tex.SetPixels(0, 0, bottom.width, bottom.height, bottom.GetPixels());
        tex.SetPixels(0, bottom.height, top.width, top.height, top.GetPixels());
        tex.Apply();
        return tex;
    }

    static string Save(Texture2D tex, string file)
    {
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Out + file, tex.EncodeToPNG());
        return Out + file;
    }
}
