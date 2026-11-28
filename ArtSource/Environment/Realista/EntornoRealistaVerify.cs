// Faro a la Deriva - Comprobación del entorno realista, pasos 1 y 2 (después de EntornoRealistaSetup.cs).
//   Verify: GUID y fileID de los prefabs de nodo e islas sin cambiar; componentes (ResourceNodeView, LODGroup,
//           FloatingDebrisMotion, colliders) y PuntoGolpe iguales; mallas del FBX con LOD0/LOD1 dentro del
//           presupuesto (style.md 2.1) y tamaño parecido al de la malla low-poly sustituida; materiales URP Lit con sus
//           texturas (1024, mipmaps, BC7/BC5); sin amarillo de la banda reservada del faro en las texturas de color
//           (todas las de Realista/Textures, también las T_Faro* del paso 3; la pintura teñida la mira FaroRealistaVerify);
//           rocas y palmeras de las islas fijas sustituidas. Paso 2: árboles con sus cápsulas intactas (fileID, radio,
//           altura, centro, escala del agotado), hojas con recorte alfa, doble cara y cobertura del alfa en los mipmaps.
//   Capture: muestrario de los nodos (lleno y agotado) en Mar.unity, de día y de noche (perfiles LP_Dia / LP_Noche con
//            DayNightLighting y un foco del color del haz), y la isla fija de la playa de día. Guarda en docs/adjuntos/:
//            entorno-recursos-dia.png, entorno-recursos-noche.png y entorno-rocas-dia.png. Abre Mar.unity y vuelve a
//            la escena anterior sin guardar.
//   CaptureTrees (paso 2): palmera y árbol tropical (llenos y tocones) de día y de noche con el foco del haz, y la isla
//            de la playa con sus palmeras. Guarda entorno-palmera-dia.png, entorno-arboles-noche.png y
//            entorno-isla-playa-dia.png.
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Realista/EntornoRealistaVerify.cs" --entry "EntornoRealistaVerify.Verify" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   (--entry "EntornoRealistaVerify.Capture" o "EntornoRealistaVerify.CaptureTrees" para las capturas)

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.World;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.Lighting;
using FaroALaDeriva.World.ResourceNodes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class EntornoRealistaVerify
{
    // Prefab -> GUID, fileID del ResourceNodeView, del LODGroup, de Visual_Lleno, de PuntoGolpe, y PuntoGolpe.y
    struct Expect
    {
        public string Guid;
        public long View, Lod, Full, Hit, Collider;
        public float HitY;
        public bool Floating;
        public int MaxTris0, MaxTris1;
        public string OldMesh;
        // Árboles (paso 2): cápsulas del lleno y del agotado (fileID y forma) y escala del agotado
        public long CapFull, CapDep;
        public Vector3 CapFullShape, CapDepShape;    // (radio, altura, centro.y)
        public float DepScale;
    }

    const string OldNodeMeshes = "Assets/_Game/Art/Environment/ResourceNodes/Meshes/";
    const string OldFixedMeshes = "Assets/_Game/Art/Environment/Islands/Fixed/Meshes/";

    // Presupuesto (style.md 2.1): nodo de recurso 2.500 / 800; roca 1.500 / 450
    static readonly Dictionary<string, Expect> Nodes = new Dictionary<string, Expect>
    {
        ["Nodo_Roca_Veta"] = new Expect { Guid = "d00629f7ce94b1c4aab0173771c0a280", View = 147485535091502737, Lod = 6939413768606813558, Full = 1071644741910745051, Hit = 8658454025925974034, Collider = 6533796092925888297, HitY = 0.6f, MaxTris0 = 2500, MaxTris1 = 800, OldMesh = OldNodeMeshes + "Nodo_Roca_Veta.asset" },
        ["Nodo_Roca_Apilada"] = new Expect { Guid = "9e82c5c9455e5d243b3aa1fc7aa66a66", View = 4728640059836688499, Lod = 632621051649414481, Full = 1861666680005949506, Hit = 7227382743601284563, Collider = 2867882095827670065, HitY = 0.7f, MaxTris0 = 2500, MaxTris1 = 800, OldMesh = OldNodeMeshes + "Nodo_Roca_Apilada.asset" },
        ["Nodo_Restos_Barril"] = new Expect { Guid = "e56e6147b48fc9d4abfdcbee2cc88ab3", View = 5473305591144674843, Lod = 704388956118071179, Full = 1471932802800087872, Hit = 6163859369657190163, HitY = 0.2f, Floating = true, MaxTris0 = 2500, MaxTris1 = 800, OldMesh = OldNodeMeshes + "Nodo_Restos_Barril.asset" },
        ["Nodo_Restos_Tablones"] = new Expect { Guid = "b99dcf1410e90f14cbb501caf2a44308", View = 2251972119943962522, Lod = 5551774401696063571, Full = 8850226568923619147, Hit = 23805933365617021, HitY = 0.12f, Floating = true, MaxTris0 = 2500, MaxTris1 = 800, OldMesh = OldNodeMeshes + "Nodo_Restos_Tablones.asset" },
        ["Nodo_Fibra_Planta"] = new Expect { Guid = "1ded2ac12e043884d9efcab4ac5c8509", View = 3983427364996536548, Lod = 6067807574530811146, Full = 3263602194047844050, Hit = 6916202388474615510, HitY = 0.5f, MaxTris0 = 2500, MaxTris1 = 800, OldMesh = OldFixedMeshes + "Nodo_Fibra_Planta.asset" },
        ["Nodo_Fibra_Alga"] = new Expect { Guid = "0738bb627483be549ae598c7da7ebd49", View = 6658277907614130756, Lod = 648837237156141217, Full = 1366253028662713753, Hit = 6195817337956567185, HitY = 0.1f, Floating = true, MaxTris0 = 2500, MaxTris1 = 800, OldMesh = OldFixedMeshes + "Nodo_Fibra_Alga.asset" },
        // Paso 2 (style.md 2.1): palmera 3.000 / 800, árbol 4.000 / 1.000, tocón 500 / 150
        ["Nodo_Arbol_Palmera"] = new Expect { Guid = "312ff2f7b703a6342b5ed854d259a51e", View = 3805898372849293564, Lod = 9213599289301014775, Full = 6582162993175987569, Hit = 3349044392902833932, HitY = 1.1f, MaxTris0 = 3000, MaxTris1 = 800, OldMesh = OldNodeMeshes + "Nodo_Palmera.asset",
            CapFull = 1229173328739569005, CapFullShape = new Vector3(0.3f, 3f, 1.5f), CapDep = 5558414010218504876, CapDepShape = new Vector3(0.32f, 0.6f, 0.3f), DepScale = 0.8f },
        ["Nodo_Arbol_Tropical"] = new Expect { Guid = "b9953d8ea9b77e742988c1a9207e79e4", View = 2723574102642315423, Lod = 1561631413439871349, Full = 6990849323479052028, Hit = 3890906959404498170, HitY = 1.1f, MaxTris0 = 4000, MaxTris1 = 1000, OldMesh = OldNodeMeshes + "Nodo_ArbolTropical.asset",
            CapFull = 5834787341869419173, CapFullShape = new Vector3(0.32f, 2.6f, 1.3f), CapDep = 5260912179385639876, CapDepShape = new Vector3(0.36f, 0.6f, 0.3f), DepScale = 1f },
    };
    const int StumpTris0 = 500, StumpTris1 = 150;
    const int PalmDecoTris0 = 3000, PalmDecoTris1 = 800;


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

    static long FileId(Object o)
    {
        return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out _, out long id) ? id : 0;
    }

    public static string Verify()
    {
        _fails = 0;
        var log = new System.Text.StringBuilder();

        // ---------- Nodos ----------
        foreach (var spec in S.Nodes)
        {
            var e = Nodes[spec.Prefab];
            var path = S.NodeDir + "/" + spec.Prefab + ".prefab";
            Check(log, AssetDatabase.AssetPathToGUID(path) == e.Guid, spec.Prefab + ": GUID cambiado");
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var view = root.GetComponent<ResourceNodeView>();
            var group = root.GetComponent<LODGroup>();
            var full = root.transform.Find("Visual_Lleno");
            var hit = root.transform.Find("PuntoGolpe");
            Check(log, view != null && FileId(view) == e.View, spec.Prefab + ": ResourceNodeView distinto");
            Check(log, group != null && FileId(group) == e.Lod, spec.Prefab + ": LODGroup distinto");
            Check(log, full != null && FileId(full.gameObject) == e.Full, spec.Prefab + ": Visual_Lleno distinto");
            Check(log, hit != null && FileId(hit.gameObject) == e.Hit && Mathf.Abs(hit.localPosition.y - e.HitY) < 1e-4f
                && Mathf.Abs(hit.localPosition.x) < 1e-4f && Mathf.Abs(hit.localPosition.z) < 1e-4f, spec.Prefab + ": PuntoGolpe distinto");
            Check(log, view != null && view.Data != null && view.FullVisual == full?.gameObject && view.HitPoint == hit,
                spec.Prefab + ": referencias del ResourceNodeView");
            Check(log, (root.GetComponent<FloatingDebrisMotion>() != null) == e.Floating, spec.Prefab + ": FloatingDebrisMotion");
            var collider = full != null ? full.GetComponent<MeshCollider>() : null;
            if (e.CapFull != 0)
            {
                Check(log, Capsule(full, e.CapFull, e.CapFullShape), spec.Prefab + ": cápsula de Visual_Lleno cambiada");
                var dep = root.transform.Find("Visual_Agotado");
                Check(log, dep != null && Capsule(dep, e.CapDep, e.CapDepShape) && Mathf.Abs(dep.localScale.x - e.DepScale) < 1e-4f
                    && Mathf.Abs(dep.localScale.y - e.DepScale) < 1e-4f, spec.Prefab + ": cápsula o escala de Visual_Agotado cambiada");
                Check(log, collider == null && root.GetComponentsInChildren<Collider>(true).Length == 2, spec.Prefab + ": colliders de más");
            }
            else if (e.Collider != 0)
                Check(log, collider != null && collider.convex && FileId(collider) == e.Collider && collider.sharedMesh != null
                    && collider.sharedMesh.name == spec.Full + "_LOD1", spec.Prefab + ": MeshCollider");
            else
                Check(log, collider == null && root.GetComponentsInChildren<Collider>(true).Length == 0, spec.Prefab + ": collider inesperado");

            var line = $"{spec.Prefab}:";
            line += Visual(log, spec.Prefab, full, spec.Full, spec.FullMats, e);
            var depleted = root.transform.Find("Visual_Agotado");
            Check(log, (depleted != null) == (spec.Depleted != null), spec.Prefab + ": Visual_Agotado");
            if (spec.Depleted != null && depleted != null)
            {
                Check(log, !depleted.gameObject.activeSelf, spec.Prefab + ": Visual_Agotado activo en el prefab");
                var depExpect = e;
                if (e.CapFull != 0) { depExpect.MaxTris0 = StumpTris0; depExpect.MaxTris1 = StumpTris1; }
                line += " | agotado" + Visual(log, spec.Prefab, depleted, spec.Depleted, spec.DepletedMats, depExpect);
            }
            var lods = group != null ? group.GetLODs() : new LOD[0];
            Check(log, lods.Length == 2 && lods[0].renderers.Length == (spec.Depleted != null ? 2 : 1)
                && lods[1].renderers.Length == lods[0].renderers.Length && lods.All(l => l.renderers.All(r => r != null)),
                spec.Prefab + ": LODGroup sin dos niveles completos");
            // Tamaño parecido al de la malla sustituida (collider, alcance y colocación siguen valiendo)
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(e.OldMesh);
            var now = full.GetComponent<MeshFilter>().sharedMesh;
            if (old != null && now != null)
            {
                var r = new Vector3(now.bounds.size.x / old.bounds.size.x, now.bounds.size.y / old.bounds.size.y, now.bounds.size.z / old.bounds.size.z);
                line += $" | tamaño x{r.x:F2}/{r.y:F2}/{r.z:F2} del low-poly";
                // Planta en X/Z; altura solo en tierra (el alga ya no lleva tallos bajo el agua y los tablones llevan una caja)
                Check(log, r.x > 0.75f && r.x < 1.4f && r.z > 0.75f && r.z < 1.4f && (e.Floating || (r.y > 0.6f && r.y < 1.4f)),
                    spec.Prefab + ": tamaño muy distinto del anterior");
            }
            log.AppendLine(line);
        }

        // ---------- Islas fijas ----------
        foreach (var island in S.Islands)
        {
            var path = S.IslandDir + "/" + island + ".prefab";
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var rocks = root.GetComponentsInChildren<IslandPiece>(true).Where(p => p.Kind == IslandPieceKind.Rock).ToList();
            var ok = 0;
            foreach (var piece in rocks)
            {
                var mesh = piece.GetComponent<MeshFilter>().sharedMesh;
                var entry = S.IslandRocks.Values.FirstOrDefault(v => mesh != null && mesh.name == v.fbx + "_LOD0");
                var mat = piece.GetComponent<MeshRenderer>().sharedMaterial;
                var col = piece.GetComponent<MeshCollider>();
                if (entry.fbx != null && mat != null && mat.name == entry.mat && col != null && col.convex
                    && col.sharedMesh != null && col.sharedMesh.name == entry.fbx + "_LOD1") ok++;
            }
            Check(log, rocks.Count > 0 && ok == rocks.Count, $"{island}: rocas sin sustituir ({ok}/{rocks.Count})");
            var palms = root.GetComponentsInChildren<IslandPiece>(true).Where(p => p.Kind == IslandPieceKind.Palm).ToList();
            var palmsOk = 0;
            foreach (var piece in palms)
            {
                var mesh = piece.GetComponent<MeshFilter>().sharedMesh;
                var mats = piece.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m != null ? m.name : "-");
                var cap = piece.GetComponent<CapsuleCollider>();
                if (mesh != null && S.IslandPalms.Values.Any(v => mesh.name == v + "_LOD0") && mats.SequenceEqual(S.PalmMats)
                    && cap != null && Mathf.Abs(cap.radius - 0.3f) < 1e-4f && piece.GetComponents<Collider>().Length == 1) palmsOk++;
            }
            Check(log, palms.Count > 0 && palmsOk == palms.Count, $"{island}: palmeras sin sustituir ({palmsOk}/{palms.Count})");
            var nodes = root.GetComponentsInChildren<ResourceNodeView>(true).Length;
            var fixedIsland = root.GetComponent<FixedIsland>();
            Check(log, fixedIsland != null && fixedIsland.ResourceNodes.Count == nodes && fixedIsland.ResourceNodes.All(n => n != null),
                $"{island}: lista de nodos de FixedIsland");
            log.AppendLine($"{island}: {ok}/{rocks.Count} rocas y {palmsOk}/{palms.Count} palmeras realistas, {nodes} nodos anidados");
        }

        // ---------- Mallas decorativas ----------
        foreach (var kv in S.IslandRocks)
        {
            var m0 = S.LoadMesh(kv.Value.fbx, "LOD0");
            var m1 = S.LoadMesh(kv.Value.fbx, "LOD1");
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(OldFixedMeshes + kv.Key + ".asset");
            Check(log, m0 != null && m1 != null && Tris(m0) <= 1500 && Tris(m1) <= 450, kv.Value.fbx + ": presupuesto de roca 1.500/450");
            if (m0 != null && m1 != null)
                log.AppendLine($"{kv.Value.fbx}: {Tris(m0)} / {Tris(m1)} tris, tamaño {Fmt(m0.bounds.size)} (antes {Fmt(old.bounds.size)})");
        }

        foreach (var kv in S.IslandPalms)
        {
            var m0 = S.LoadMesh(kv.Value, "LOD0");
            var m1 = S.LoadMesh(kv.Value, "LOD1");
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(OldFixedMeshes + kv.Key + ".asset");
            Check(log, m0 != null && m1 != null && Tris(m0) <= PalmDecoTris0 && Tris(m1) <= PalmDecoTris1 && m0.subMeshCount == 2,
                kv.Value + ": presupuesto de palmera 3.000/800 o submallas");
            if (m0 != null && m1 != null && old != null)
                log.AppendLine($"{kv.Value}: {Tris(m0)} / {Tris(m1)} tris, tamaño {Fmt(m0.bounds.size)} (antes {Fmt(old.bounds.size)})");
        }

        // ---------- Materiales y texturas ----------
        foreach (var kv in S.Materials)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(S.MatDir + "/" + kv.Key + ".mat");
            Check(log, mat != null && mat.shader.name == "Universal Render Pipeline/Lit", kv.Key + ": no es URP Lit");
            if (mat == null) continue;
            Check(log, mat.GetTexture("_BumpMap") != null && mat.IsKeywordEnabled("_NORMALMAP"), kv.Key + ": sin normal");
            Check(log, (mat.GetTexture("_BaseMap") != null) == (kv.Value.Color != null), kv.Key + ": color base");
            Check(log, (mat.GetTexture("_MetallicGlossMap") != null) == (kv.Value.Mask != null)
                && mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP") == (kv.Value.Mask != null), kv.Key + ": máscara");
            Check(log, mat.GetFloat("_Cull") == (kv.Value.TwoSided ? 0f : 2f), kv.Key + ": cara doble");
            Check(log, (mat.GetFloat("_AlphaClip") == 1f) == kv.Value.AlphaClip && mat.IsKeywordEnabled("_ALPHATEST_ON") == kv.Value.AlphaClip
                && (!kv.Value.AlphaClip || (mat.renderQueue == (int)RenderQueue.AlphaTest && Mathf.Approximately(mat.GetFloat("_Cutoff"), 0.5f)
                    && mat.GetFloat("_Surface") == 0f)), kv.Key + ": recorte alfa");
            Check(log, !mat.enableInstancing, kv.Key + ": GPU instancing activado (rompe el SRP Batcher)");
        }
        var texLines = new List<string>();
        foreach (var file in Directory.GetFiles(S.TexDir).Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")))
        {
            var asset = file.Replace('\\', '/');
            var imp = (TextureImporter)AssetImporter.GetAtPath(asset);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
            var name = Path.GetFileNameWithoutExtension(asset);
            var fmt = imp.GetAutomaticFormat("Standalone");
            // Calidad alta en PC: BC7 (color y máscara); las normales, BC7 o BC5 según la versión de Unity
            var fmtOk = fmt == TextureImporterFormat.BC7 || (name.EndsWith("_Normal") && fmt == TextureImporterFormat.BC5);
            Check(log, tex.width <= 1024 && tex.height <= 1024 && imp.mipmapEnabled && fmtOk
                && (imp.textureType == TextureImporterType.NormalMap) == name.EndsWith("_Normal")
                && imp.sRGBTexture == name.EndsWith("_Color"), name + $": importación ({tex.width}, {fmt}, sRGB {imp.sRGBTexture})");
            if (S.CutoutColor.Contains(name))
                Check(log, imp.alphaSource == TextureImporterAlphaSource.FromInput && imp.mipMapsPreserveCoverage
                    && Mathf.Approximately(imp.alphaTestReferenceValue, 0.5f) && tex.format == TextureFormat.BC7,
                    name + ": alfa de recorte (fuente, cobertura en mipmaps, BC7)");
            if (name.EndsWith("_Color"))
            {
                var yellow = ReservedYellow(file);
                texLines.Add($"{name} {yellow * 100f:F2} %");
                Check(log, yellow < 0.005f, name + $": {yellow * 100f:F1} % de píxeles en la banda amarilla del faro");
            }
        }
        log.AppendLine("Píxeles en la banda reservada (tono 35-65°, S >= 50 %, V >= 60 %): " + string.Join(", ", texLines));
        log.AppendLine(_fails == 0 ? "OK" : $"FALLOS: {_fails}");
        return log.ToString();
    }

    static string Visual(System.Text.StringBuilder log, string prefab, Transform visual, string fbx, string[] mats, Expect e)
    {
        var m0 = visual.GetComponent<MeshFilter>().sharedMesh;
        var r0 = visual.GetComponent<MeshRenderer>();
        var lod1 = visual.Find("LOD1");
        var m1 = lod1 != null ? lod1.GetComponent<MeshFilter>().sharedMesh : null;
        var r1 = lod1 != null ? lod1.GetComponent<MeshRenderer>() : null;
        Check(log, m0 != null && m0.name == fbx + "_LOD0" && AssetDatabase.GetAssetPath(m0) == S.MeshDir + "/" + fbx + ".fbx",
            $"{prefab}/{visual.name}: malla LOD0");
        Check(log, m1 != null && m1.name == fbx + "_LOD1", $"{prefab}/{visual.name}: malla LOD1");
        var names = mats.ToList();
        Check(log, r0.sharedMaterials.Select(m => m != null ? m.name : "-").SequenceEqual(names)
            && r1 != null && r1.sharedMaterials.Select(m => m != null ? m.name : "-").SequenceEqual(names),
            $"{prefab}/{visual.name}: materiales");
        Check(log, m0 != null && m0.subMeshCount == mats.Length && m1 != null && m1.subMeshCount == mats.Length,
            $"{prefab}/{visual.name}: submallas");
        if (m0 == null || m1 == null) return " ?";
        Check(log, Tris(m0) <= e.MaxTris0 && Tris(m1) <= e.MaxTris1, $"{prefab}/{visual.name}: presupuesto {e.MaxTris0}/{e.MaxTris1}");
        Check(log, m0.isReadable && m0.HasVertexAttribute(VertexAttribute.Tangent) && m0.HasVertexAttribute(VertexAttribute.TexCoord0),
            $"{prefab}/{visual.name}: legible, tangentes y UV");
        return $" {fbx} {Tris(m0)} / {Tris(m1)} tris";
    }

    static string Fmt(Vector3 v) => $"{v.x:F2} x {v.y:F2} x {v.z:F2}";

    static bool Capsule(Transform t, long fileId, Vector3 shape)
    {
        var c = t != null ? t.GetComponent<CapsuleCollider>() : null;
        return c != null && FileId(c) == fileId && c.direction == 1 && !c.isTrigger && Mathf.Abs(c.radius - shape.x) < 1e-4f
            && Mathf.Abs(c.height - shape.y) < 1e-4f && Mathf.Abs(c.center.y - shape.z) < 1e-4f
            && Mathf.Abs(c.center.x) < 1e-4f && Mathf.Abs(c.center.z) < 1e-4f;
    }

    // Fracción de píxeles dentro de la banda amarilla reservada al faro (style.md 1.4)
    static float ReservedYellow(string file)
    {
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(file));
        var px = tex.GetPixels32();
        var n = 0;
        for (var i = 0; i < px.Length; i += 4)
        {
            Color.RGBToHSV(px[i], out var h, out var s, out var v);
            if (h * 360f >= 35f && h * 360f <= 65f && s >= 0.5f && v >= 0.6f) n++;
        }
        Object.DestroyImmediate(tex);
        return n / (px.Length / 4f);
    }

    // ---------- Capturas ----------

    const string ScenePath = "Assets/_Game/Scenes/Mar.unity";
    const string Out = "docs/adjuntos/";

    public static string Capture()
    {
        var active = EditorSceneManager.GetActiveScene();
        var previous = string.IsNullOrEmpty(active.path) ? ScenePath : active.path;
        if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var log = new System.Text.StringBuilder();
        DayNightLighting lighting = null;
        try
        {
            var surface = Object.FindAnyObjectByType<SeaSurface>();
            var water = surface != null ? surface.GetComponentInChildren<Renderer>() : null;
            SeaWaves.Configure(water != null ? water.sharedMaterial : null);
            SeaWaves.PublishShaderTime(14.0);
            lighting = Object.FindAnyObjectByType<DayNightLighting>();

            var cam = MakeCamera();
            // Muestrario: los nodos de tierra (lleno arriba, agotado debajo) sobre arena; los flotantes en el agua
            var origin = new Vector3(0f, 0.4f, -150f);
            var sand = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Islands/M_Isla_Arena.mat");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = origin + new Vector3(0f, -0.3f, 2.6f);
            ground.transform.localScale = new Vector3(13f, 0.6f, 6.2f);
            ground.GetComponent<Renderer>().sharedMaterial = sand;
            var land = new[] { "Nodo_Roca_Veta", "Nodo_Roca_Apilada", "Nodo_Fibra_Planta" };
            for (var i = 0; i < land.Length; i++)
            {
                var x = (i - 1) * 3.4f;
                Place(land[i], origin + new Vector3(x, 0f, 4.2f), 160f, false);
                Place(land[i], origin + new Vector3(x, 0f, 1.4f), 160f, true);
            }
            // Roca decorativa de las islas fijas y un guardafaros de referencia de tamaño
            var deco = new GameObject("Roca_Deco_C");
            deco.AddComponent<MeshFilter>().sharedMesh = S.LoadMesh("Roca_Deco_C", "LOD0");
            deco.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(S.MatDir + "/M_Real_Penasco.mat");
            deco.transform.position = origin + new Vector3(5.6f, -0.1f, 4.6f);
            var keeper = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab");
            if (keeper != null)
            {
                var k = (GameObject)PrefabUtility.InstantiatePrefab(keeper);
                k.transform.position = origin + new Vector3(-5.4f, 0f, 3.2f);
                k.transform.rotation = Quaternion.Euler(0f, 150f, 0f);
            }
            var floating = new[] { "Nodo_Restos_Barril", "Nodo_Restos_Tablones", "Nodo_Fibra_Alga" };
            for (var i = 0; i < floating.Length; i++)
                Place(floating[i], new Vector3(origin.x + (i - 1) * 3.4f, 0.02f, origin.z - 2.2f), 160f + i * 25f, false);

            cam.transform.position = origin + new Vector3(0f, 4.6f, -9.5f);
            cam.transform.LookAt(origin + new Vector3(0f, 0.6f, 1.8f));
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "entorno-recursos-dia.png", null));

            // Noche: perfil LP_Noche y un foco como el del haz (color #FFD34D e intensidad 6 de LightBeamConfig) a unos
            // 6 m de la roca de la izquierda, como cuando el haz pasa cerca del faro
            var beamGo = new GameObject("TmpHaz");
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            ColorUtility.TryParseHtmlString("#FFD34D", out var beamColor);
            beam.color = beamColor;
            beam.intensity = 6f;
            beam.range = 30f;
            beam.spotAngle = 40f;
            beam.innerSpotAngle = 18f;
            beam.shadows = LightShadows.None;   // el haz no proyecta sombra (style.md 2.2)
            beamGo.transform.position = origin + new Vector3(-6.5f, 3.5f, 1.0f);
            beamGo.transform.LookAt(origin + new Vector3(-2.2f, 0.5f, 3.4f));
            var eco = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab");
            if (eco != null)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(eco);
                t.transform.position = origin + new Vector3(5.0f, 0f, 2.2f);
                t.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            }
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Night, "entorno-recursos-noche.png", null));
            Object.DestroyImmediate(beamGo);

            // Isla fija de la playa con sus rocas y nodos, de día
            var islandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(S.IslandDir + "/Isla_PlayaTropical.prefab");
            var island = (GameObject)PrefabUtility.InstantiatePrefab(islandPrefab);
            island.transform.position = new Vector3(0f, 0f, 150f);
            var rock = island.GetComponentsInChildren<IslandPiece>().Where(p => p.Kind == IslandPieceKind.Rock)
                .OrderBy(p => Vector3.Distance(p.transform.position, island.transform.position)).First();
            var focus = rock.transform.position;
            var outDir = (focus - island.transform.position); outDir.y = 0f; outDir.Normalize();
            cam.transform.position = focus + outDir * 6.5f + Vector3.Cross(Vector3.up, outDir) * 2.5f + Vector3.up * 3.2f;
            cam.transform.LookAt(focus + Vector3.up * 0.4f - outDir * 2f);
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "entorno-rocas-dia.png", null));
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

    // Paso 2: palmera y árbol tropical (llenos y tocones) de día y de noche, y la isla de la playa
    public static string CaptureTrees()
    {
        var active = EditorSceneManager.GetActiveScene();
        var previous = string.IsNullOrEmpty(active.path) ? ScenePath : active.path;
        if (active.isDirty) return "ABORT: la escena abierta tiene cambios sin guardar";
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var log = new System.Text.StringBuilder();
        DayNightLighting lighting = null;
        try
        {
            var surface = Object.FindAnyObjectByType<SeaSurface>();
            var water = surface != null ? surface.GetComponentInChildren<Renderer>() : null;
            SeaWaves.Configure(water != null ? water.sharedMaterial : null);
            SeaWaves.PublishShaderTime(14.0);
            lighting = Object.FindAnyObjectByType<DayNightLighting>();
            var cam = MakeCamera();

            var origin = new Vector3(0f, 0.4f, -150f);
            var sand = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Environment/Islands/M_Isla_Arena.mat");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = origin + new Vector3(0f, -0.3f, 3f);
            ground.transform.localScale = new Vector3(18f, 0.6f, 9f);
            ground.GetComponent<Renderer>().sharedMaterial = sand;
            // Llenos detrás, tocones delante; guardafaros de escala entre los dos árboles
            Place("Nodo_Arbol_Palmera", origin + new Vector3(-3.2f, 0f, 4.5f), 200f, false);
            Place("Nodo_Arbol_Tropical", origin + new Vector3(3.4f, 0f, 4.8f), 30f, false);
            Place("Nodo_Arbol_Palmera", origin + new Vector3(-1.6f, 0f, 0.6f), 200f, true);
            Place("Nodo_Arbol_Tropical", origin + new Vector3(1.6f, 0f, 0.6f), 30f, true);
            var keeper = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab");
            if (keeper != null)
            {
                var k = (GameObject)PrefabUtility.InstantiatePrefab(keeper);
                k.transform.position = origin + new Vector3(0.2f, 0f, 2.6f);
                k.transform.rotation = Quaternion.Euler(0f, 170f, 0f);
            }
            cam.transform.position = origin + new Vector3(0f, 2.6f, -9.5f);
            cam.transform.LookAt(origin + new Vector3(0f, 2.3f, 2.8f));
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "entorno-palmera-dia.png", null));

            // Noche: perfil LP_Noche y un foco como el del haz (#FFD34D, intensidad 6) que barre la palmera
            var beamGo = new GameObject("TmpHaz");
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            ColorUtility.TryParseHtmlString("#FFD34D", out var beamColor);
            beam.color = beamColor;
            beam.intensity = 6f;
            beam.range = 30f;
            beam.spotAngle = 40f;
            beam.innerSpotAngle = 18f;
            beam.shadows = LightShadows.None;
            beamGo.transform.position = origin + new Vector3(-9f, 4.5f, 0.5f);
            beamGo.transform.LookAt(origin + new Vector3(-3.2f, 2.5f, 4.5f));
            var eco = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab");
            if (eco != null)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(eco);
                t.transform.position = origin + new Vector3(5.2f, 0f, 2.0f);
                t.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            }
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Night, "entorno-arboles-noche.png", null));
            Object.DestroyImmediate(beamGo);

            // Isla de la playa vista desde el agua, de día
            var islandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(S.IslandDir + "/Isla_PlayaTropical.prefab");
            var island = (GameObject)PrefabUtility.InstantiatePrefab(islandPrefab);
            island.transform.position = new Vector3(0f, 0f, 150f);
            var focus = island.transform.position;
            cam.transform.position = focus + new Vector3(-6f, 6.5f, -27f);
            cam.transform.LookAt(focus + new Vector3(-2f, 2.2f, 0f));
            log.AppendLine(ShotWithPhase(lighting, cam, DayNightPhase.Day, "entorno-isla-playa-dia.png", null));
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

    static void Place(string prefab, Vector3 pos, float yaw, bool depleted)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(S.NodeDir + "/" + prefab + ".prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (depleted) go.GetComponent<ResourceNodeView>().SetDepleted(true);
    }

    static Camera MakeCamera()
    {
        var tmp = new GameObject("TmpCaptureCam");
        var cam = tmp.AddComponent<Camera>();
        cam.fieldOfView = 45f; cam.farClipPlane = 1000f; cam.nearClipPlane = 0.2f;
        var data = tmp.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static void Invoke(Object target, string method)
    {
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }

    // Aplica la fase con DayNightLighting (luz, ambiente, niebla, cielo, agua) en edición; el post-procesado (exposición,
    // filtro, saturación) solo lo aplica en Play, así que aquí se copia a un perfil temporal del Volume.
    static string ShotWithPhase(DayNightLighting lighting, Camera cam, DayNightPhase phase, string file, System.Action before)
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
        before?.Invoke();
        // Calentamiento: los objetos recién instanciados (GPU Resident Drawer) y las variantes de shader nuevas
        // pueden faltar en el primer render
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

// Datos esperados (copia independiente de las tablas de EntornoRealistaSetup.cs: "script run" compila un solo archivo,
// y así la comprobación no da por buenas las tablas del propio setup)
static class S
{
    public const string Root = "Assets/_Game/Art/Environment/Realista";
    public const string MeshDir = Root + "/Meshes";
    public const string TexDir = Root + "/Textures";
    public const string MatDir = Root + "/Materials";
    public const string NodeDir = "Assets/_Game/Prefabs/World/ResourceNodes";
    public const string IslandDir = "Assets/_Game/Prefabs/World/Islands";

    public struct MatSpec { public string Color, Mask; public bool TwoSided, AlphaClip; }

    public static readonly Dictionary<string, MatSpec> Materials = new Dictionary<string, MatSpec>
    {
        ["M_Real_Roca07"] = new MatSpec { Color = "T_Roca07_Color.jpg", Mask = "T_Roca07_Mask.png" },
        ["M_Real_Roca09"] = new MatSpec { Color = "T_Roca09_Color.jpg", Mask = "T_Roca09_Mask.png" },
        ["M_Real_Piedra01"] = new MatSpec { Color = "T_Piedra01_Color.jpg", Mask = "T_Piedra01_Mask.png" },
        ["M_Real_Penasco"] = new MatSpec { Color = "T_Penasco_Color.jpg", Mask = "T_Penasco_Mask.png" },
        ["M_Real_Veta"] = new MatSpec(),
        ["M_Real_Barril"] = new MatSpec { Color = "T_Barril_Color.jpg", Mask = "T_Barril_Mask.png" },
        ["M_Real_Tablones"] = new MatSpec { Color = "T_Tablones_Color.jpg", Mask = "T_Tablones_Mask.png" },
        ["M_Real_Caja"] = new MatSpec { Color = "T_Caja_Color.jpg", Mask = "T_Caja_Mask.png" },
        ["M_Real_Helecho"] = new MatSpec { Color = "T_Helecho_Color.jpg", Mask = "T_Helecho_Mask.png", TwoSided = true },
        ["M_Real_Alga"] = new MatSpec { Color = "T_Alga_Color.jpg", TwoSided = true },
        ["M_Real_PalmaTronco"] = new MatSpec { Color = "T_PalmaTronco_Color.jpg", Mask = "T_PalmaTronco_Mask.png" },
        ["M_Real_ArbolCorteza"] = new MatSpec { Color = "T_ArbolCorteza_Color.jpg", Mask = "T_ArbolCorteza_Mask.png" },
        ["M_Real_PalmaHoja"] = new MatSpec { Color = "T_PalmaHoja_Color.png", Mask = "T_PalmaHoja_Mask.png", TwoSided = true, AlphaClip = true },
        ["M_Real_ArbolHoja"] = new MatSpec { Color = "T_ArbolHoja_Color.png", Mask = "T_ArbolHoja_Mask.png", TwoSided = true, AlphaClip = true },
    };

    public static readonly HashSet<string> CutoutColor = new HashSet<string> { "T_PalmaHoja_Color", "T_ArbolHoja_Color" };

    public struct NodeSpec { public string Prefab, Full, Depleted; public string[] FullMats, DepletedMats; }

    static readonly string[] Cascotes = { "M_Real_Piedra01", "M_Real_Roca09" };
    public static readonly string[] PalmMats = { "M_Real_PalmaTronco", "M_Real_PalmaHoja" };
    static readonly string[] TreeMats = { "M_Real_ArbolCorteza", "M_Real_ArbolHoja" };

    public static readonly NodeSpec[] Nodes =
    {
        new NodeSpec { Prefab = "Nodo_Roca_Veta", Full = "Roca_Veta", FullMats = new[] { "M_Real_Penasco", "M_Real_Veta" }, Depleted = "Roca_Cascotes", DepletedMats = Cascotes },
        new NodeSpec { Prefab = "Nodo_Roca_Apilada", Full = "Roca_Apilada", FullMats = new[] { "M_Real_Roca07", "M_Real_Piedra01" }, Depleted = "Roca_Cascotes", DepletedMats = Cascotes },
        new NodeSpec { Prefab = "Nodo_Restos_Barril", Full = "Restos_Barril", FullMats = new[] { "M_Real_Barril", "M_Real_Tablones" } },
        new NodeSpec { Prefab = "Nodo_Restos_Tablones", Full = "Restos_Tablones", FullMats = new[] { "M_Real_Tablones", "M_Real_Caja" } },
        new NodeSpec { Prefab = "Nodo_Fibra_Planta", Full = "Fibra_Planta", FullMats = new[] { "M_Real_Helecho" }, Depleted = "Fibra_Cortada", DepletedMats = new[] { "M_Real_Helecho" } },
        new NodeSpec { Prefab = "Nodo_Fibra_Alga", Full = "Fibra_Alga", FullMats = new[] { "M_Real_Alga" } },
        new NodeSpec { Prefab = "Nodo_Arbol_Palmera", Full = "Palmera", FullMats = PalmMats, Depleted = "Tocon_Palmera", DepletedMats = PalmMats },
        new NodeSpec { Prefab = "Nodo_Arbol_Tropical", Full = "Arbol_Tropical", FullMats = TreeMats, Depleted = "Tocon_Arbol", DepletedMats = TreeMats },
    };

    public static readonly Dictionary<string, string> IslandPalms = new Dictionary<string, string>
    {
        ["Fija_Palmera_A"] = "Palmera_Deco_A",
        ["Fija_Palmera_B"] = "Palmera_Deco_B",
        ["Fija_Palmera_C"] = "Palmera_Deco_C",
    };

    public static readonly Dictionary<string, (string fbx, string mat)> IslandRocks = new Dictionary<string, (string, string)>
    {
        ["Fija_Roca_A"] = ("Roca_Deco_A", "M_Real_Roca07"),
        ["Fija_Roca_B"] = ("Roca_Deco_B", "M_Real_Piedra01"),
        ["Fija_Roca_C"] = ("Roca_Deco_C", "M_Real_Penasco"),
    };

    public static readonly string[] Islands = { "Isla_PlayaTropical", "Isla_Arrecife" };

    public static Mesh LoadMesh(string fbx, string lod)
    {
        return AssetDatabase.LoadAllAssetsAtPath(MeshDir + "/" + fbx + ".fbx").OfType<Mesh>()
            .FirstOrDefault(m => m.name == fbx + "_" + lod);
    }
}
