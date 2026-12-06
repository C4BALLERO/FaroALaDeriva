// Faro a la Deriva - Medusa Madre con la medusa rosa con espinas de Tripo, rigada (topologia aquatic) y con su
// preset:aquatic:march hechos en Tripo Studio (RH-06; ficha: docs/design/characters/Medusa Madre.md; decision:
// docs/decisiones/Modelos de Tripo para personajes y ecos.md). Pasa el FBX de
// ArtSource/Blender/MedusaMadre_Tripo/build_medusa_madre_tripo.py al prefab visual SIN romper el contrato (F3-14):
//   1. Importador de MedusaMadreTripo.fbx: Generic sin Avatar (los clips animan los huesos por ruta), sin materiales,
//      normales del FBX (sin mapa normal: la decimacion es suave y las rayas de la textura de Tripo van al color de
//      vertice), 11 clips con nombre, bucle y mascara (toma ARest fuera). Mascaras MedusaMadre_Base / MedusaMadre_Fase
//      (mismos assets) rehechas con los huesos nuevos: Fase1/Fase2 solo tocan Model/Root/Bell/Spikes y Model/Root/Core;
//      el resto de clips, todo lo demas.
//   2. Eco_MedusaMadre.mat y Eco_MedusaMadre_Fase2.mat (mismos GUID; el segundo lo pone MedusaMadreVisual en la fase 2):
//      shader Eco_Niebla traslucido (_ECO_TRANSLUCENT, cola 3000) con los colores de cada fase (style.md 3.3) y Rubber
//      Hose: contorno de tinta #211923 (_ECO_OUTLINE), sombra dura de un corte (_ECO_TOON) y ojos ovalados con pupila
//      en cuna (_ECO_EYE, UV0 de los ojos que escribe build_medusa_madre_tripo.py).
//   3. MedusaMadre.controller (mismo asset): mismos parametros, estados, capas y transiciones; solo cambian los clips
//      (tambien los hijos del arbol de Move y el estado Emerge).
//   4. MedusaMadre_Visual.prefab (mismo GUID; la raiz y su Animator no cambian, el prefab de red los referencia): Model
//      con el esqueleto (Root > Bell > tripo_Root, 94 huesos de Tripo + los anadidos), MedusaMadre_LOD0/LOD1
//      (SkinnedMeshRenderer, sin sombras) y LODGroup. Puntos con el mismo nombre y ruta: Model/Root/Bell/BeamTarget,
//      Model/Root/Core/WeakPoint, Model/Root/Core/SummonOrigin, Model/SlamTarget_L y _R. Hitbox_TentacleL/R cuelgan
//      ahora de la articulacion del golpe de cada latigo (la cadena TentacleL/R del modelo anterior ya no existe).
// No toca el prefab de red, MedusaMadreData ni el codigo. MedusaMadre.fbx (modelo anterior) queda sin uso.
// Idempotente. Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/MedusaMadre/MedusaMadreTripoSetup.cs" --entry "MedusaMadreTripoSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Despues: MedusaMadreTripoVerify.cs y MedusaMadreTripoCapture.cs (misma carpeta).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class MedusaMadreTripoSetup
{
    public const string Root = "Assets/_Game/Art/Characters/MedusaMadre";
    public const string FbxPath = Root + "/MedusaMadreTripo.fbx";
    public const string ControllerPath = Root + "/Animations/MedusaMadre.controller";
    public const string BaseMaskPath = Root + "/Animations/MedusaMadre_Base.mask";
    public const string FaseMaskPath = Root + "/Animations/MedusaMadre_Fase.mask";
    public const string MatPath = Root + "/Materials/Eco_MedusaMadre.mat";
    public const string Mat2Path = Root + "/Materials/Eco_MedusaMadre_Fase2.mat";
    public const string ShaderPath = "Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader";
    public const string PrefabPath = "Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab";
    public const string NetPrefabPath = "Assets/_Game/Prefabs/Enemies/MedusaMadre.prefab";
    public const string JsonPath = "ArtSource/Blender/MedusaMadre_Tripo/medusa_madre_tripo.json";
    public const string Prefix = "MedusaMadre_";
    public const string RootBone = "Root";

    // Mismas duraciones que el modelo anterior (MedusaMadreData: impacto del golpe a 1,0 s, tentaculos en la cubierta
    // hasta 2,4 s; invocacion a 1,0 s)
    public static readonly (string name, bool loop, float length)[] Clips =
    {
        ("Idle", true, 4f), ("Move", true, 2f), ("Attack", false, 3f), ("Summon", false, 2f), ("Hit", false, 0.6f),
        ("Stunned", true, 2.4f), ("PhaseChange", false, 2.6f), ("Die", false, 3.2f), ("Emerge", false, 4f),
        ("Fase1", true, 4f), ("Fase2", true, 1.6f),
    };
    public static readonly string[] FaseOnly = { "Model/Root/Bell/Spikes", "Model/Root/Core" };

    // Contrato (MedusaMadreData y prefab anterior)
    public static readonly Vector3 BeamTarget = new Vector3(0f, 7.5f, 0f);
    public static readonly Vector3 WeakPoint = new Vector3(0f, 5.2f, 0f);
    public static readonly Vector3 SummonOrigin = new Vector3(0f, 3.8f, 1.2f);
    public static readonly Vector3 SlamLeft = new Vector3(-2.05f, 1.2f, 8.76f);

    // Material (style.md 1.5 y 3.3): fase 1 violeta, fase 2 rosa
    public const string BodyHex = "#161C28", EdgeHex = "#3A4A63", CoreHex = "#C77DFF";
    public const string Body2Hex = "#1C1626", Edge2Hex = "#4A3A63", Core2Hex = "#FF5FA2";
    public const float CoreIntensity = 1.9f, Core2Intensity = 2.0f;
    public const float Opacity = 0.8f, EdgeOpacity = 0.95f, FresnelPower = 2.0f;
    // Por fase: fresnel, deshilachado, velocidad del ruido y bamboleo (en la fase 2 la niebla hierve)
    public static readonly (float fresnel, float fray, float noiseSpeed, float wobble) Fase1Fx = (0.45f, 0.35f, 0.5f, 0.04f), Fase2Fx = (0.5f, 0.45f, 1.0f, 0.06f);
    // Rubber Hose (docs/Dirección Rubber Hose.md, Modelo visual): los valores comunes de los ecos
    public const string InkHex = "#211923";
    public const float OutlineWidth = 0.006f, OutlineMaxWidth = 0.09f, ToonCut = 0.1f, ToonShade = 0.35f, LightResponse = 0.5f;
    public static readonly Vector4 PupilSize = new Vector4(0.36f, 0.5f, -0.06f, 0f);

    // LOD: la Medusa mide ~14 m; LOD0 hasta ~80 m, LOD1 hasta ~1 km (FOV vertical de 60 grados)
    public const float LodSize = 14f, Lod0Height = 0.15f, Lod1Height = 0.01f;
    // Caja de los renderers (espacio de la raiz del prefab): cubre todas las poses (latigos alzados, golpe en la
    // cubierta, caida al morir)
    public static readonly Vector3 BoundsMin = new Vector3(-10f, -8.5f, -10f), BoundsMax = new Vector3(10f, 16f, 13f);

    public class Slam { public string bone; public Vector3 joint, hitbox; }
    public class Meta { public int lod0, lod1, bones, tripoBones, deform; public Slam L, R; public float impact, windowEnd; }

    public static Meta LoadMeta()
    {
        var j = File.ReadAllText(JsonPath);
        string Section(string s, string key) { int i = s.IndexOf("\"" + key + "\""); return i < 0 ? "" : s.Substring(i); }
        float Num(string sec, string key)
        {
            var m = System.Text.RegularExpressions.Regex.Match(sec, "\"" + key + @"""\s*:\s*(-?[0-9.eE+-]+)");
            return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        }
        string Str(string sec, string key) => System.Text.RegularExpressions.Regex.Match(sec, "\"" + key + @"""\s*:\s*""([^""]*)""").Groups[1].Value;
        Vector3 Vec(string sec, string key)
        {
            var m = System.Text.RegularExpressions.Regex.Match(sec, "\"" + key + @"""\s*:\s*\[([^\]]*)\]");
            var v = m.Groups[1].Value.Split(',').Select(x => float.Parse(x.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(v[0], v[1], v[2]);
        }
        int Count(string key)
        {
            var m = System.Text.RegularExpressions.Regex.Match(j, "\"" + key + @"""\s*:\s*\[([^\]]*)\]");
            return m.Groups[1].Value.Split(',').Count(x => x.Trim().Length > 0);
        }
        var slam = Section(j, "slam");
        Slam S(string side)
        {
            var sec = Section(slam, side);
            return new Slam { bone = Str(sec, "bone"), joint = Vec(sec, "joint"), hitbox = Vec(sec, "hitbox") };
        }
        var tr = Section(j, "tris");
        return new Meta
        {
            lod0 = (int)Num(tr, "LOD0"), lod1 = (int)Num(tr, "LOD1"),
            bones = Count("bones"), tripoBones = (int)Num(j, "tripoBones"), deform = (int)Num(j, "deformBones"),
            L = S("L"), R = S("R"),
            impact = Num(j, "attackImpact"), windowEnd = Num(j, "attackWindowEnd"),
        };
    }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorApplication.isPlaying) return "ABORT: el Editor esta en Play";
        foreach (var p in new[] { FbxPath, ShaderPath })
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(p) == null) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            if (AssetDatabase.LoadAssetAtPath<Object>(p) == null) return "ABORT: falta " + p + " (ejecuta build_medusa_madre_tripo.py en Blender)";
        }
        if (!File.Exists(JsonPath)) return "ABORT: falta " + JsonPath;
        var meta = LoadMeta();
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var msgs = ShaderUtil.GetShaderMessages(shader);
        if (msgs.Any(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error))
            return "ABORT: el shader tiene errores: " + string.Join(" | ", msgs.Select(m => m.message + " (linea " + m.line + ")"));

        var err = ConfigureImporter(log);
        if (err != null) return log + "ABORT: " + err;
        var clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        foreach (var (name, _, _) in Clips)
            if (!clips.ContainsKey(Prefix + name)) return log + "ABORT: falta el clip " + Prefix + name;
        log.AppendLine("Clips: " + string.Join(", ", Clips.Select(c => c.name + " " + clips[Prefix + c.name].length.ToString("0.000") + "s" + (c.loop ? " bucle" : ""))));

        UpdateMaterial(MatPath, BodyHex, EdgeHex, CoreHex, CoreIntensity, Fase1Fx, log);
        UpdateMaterial(Mat2Path, Body2Hex, Edge2Hex, Core2Hex, Core2Intensity, Fase2Fx, log);
        err = UpdateController(clips, log);
        if (err != null) return log + "ABORT: " + err;
        AssetDatabase.SaveAssets();
        err = UpdatePrefab(meta, log);
        if (err != null) return log + "ABORT: " + err;
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // ---------- importacion ----------
    static string ConfigureImporter(System.Text.StringBuilder log)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.bakeAxisConversion = false;
        imp.preserveHierarchy = true;          // raiz explicita: los clips quedan con rutas "Model/Root/..."
        imp.sortHierarchyByName = false;
        imp.importBlendShapes = false;
        imp.importVisibility = false;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importConstraints = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importNormals = ModelImporterNormals.Import;
        imp.importTangents = ModelImporterTangents.None;
        imp.meshCompression = ModelImporterMeshCompression.Off;
        imp.meshOptimizationFlags = MeshOptimizationFlags.Everything;
        imp.isReadable = false;
        imp.weldVertices = true;
        imp.skinWeights = ModelImporterSkinWeights.Standard;
        imp.optimizeGameObjects = false;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        imp.motionNodeName = "";
        imp.importAnimation = true;
        imp.resampleCurves = true;
        imp.animationCompression = ModelImporterAnimationCompression.Optimal;
        imp.animationRotationError = 0.3f;
        imp.animationPositionError = 0.3f;
        imp.animationScaleError = 0.3f;
        imp.clipAnimations = new ModelImporterClipAnimation[0];
        imp.SaveAndReimport();

        imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        // Mascaras como assets (CopyFromOther): mismos assets que antes, rehechos con los huesos nuevos
        var baseMask = BuildMask(model, p => !FaseOnly.Contains(p), BaseMaskPath);
        var faseMask = BuildMask(model, p => FaseOnly.Contains(p), FaseMaskPath);
        var list = new List<ModelImporterClipAnimation>();
        foreach (var take in imp.defaultClipAnimations)
        {
            var name = take.takeName.Substring(take.takeName.LastIndexOf('|') + 1);
            var def = Clips.FirstOrDefault(c => Prefix + c.name == name);
            if (def.name == null) { log.AppendLine("Toma ignorada: " + take.takeName); continue; }
            take.name = name;
            take.loopTime = def.loop;
            take.loopPose = false;
            take.lockRootRotation = false;
            take.lockRootHeightY = false;
            take.lockRootPositionXZ = false;
            take.lastFrame = take.firstFrame + def.length * 30f;
            take.events = new AnimationEvent[0];   // la logica no depende de la animacion (style.md 2.3)
            take.maskType = ClipAnimationMaskType.CopyFromOther;
            take.maskSource = def.name.StartsWith("Fase") ? faseMask : baseMask;
            list.Add(take);
        }
        imp.clipAnimations = list.ToArray();
        imp.SaveAndReimport();
        log.AppendLine("Importador: Generic sin Avatar, " + list.Count + " clips, mascaras Base/Fase con " + baseMask.transformCount + " rutas");
        return list.Count == Clips.Length ? null : "el FBX trae " + list.Count + " clips de " + Clips.Length;
    }

    static AvatarMask BuildMask(GameObject model, System.Func<string, bool> active, string path)
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, path);
        }
        mask.transformCount = 0;
        mask.AddTransformPath(model.transform, true);
        for (int i = 0; i < mask.transformCount; i++)
            mask.SetTransformActive(i, active(mask.GetTransformPath(i)));
        EditorUtility.SetDirty(mask);
        AssetDatabase.SaveAssets();
        return mask;
    }

    // ---------- material ----------
    static void UpdateMaterial(string path, string body, string edge, string core, float coreIntensity,
                               (float fresnel, float fray, float noiseSpeed, float wobble) fx, System.Text.StringBuilder log)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        m.SetColor("_BodyColor", C(body));
        m.SetColor("_EdgeColor", C(edge));
        m.SetFloat("_LightResponse", LightResponse);
        m.SetColor("_CoreColor", C(core));
        m.SetFloat("_CoreIntensity", coreIntensity);
        m.SetFloat("_FresnelStrength", fx.fresnel);
        m.SetFloat("_FresnelPower", FresnelPower);
        m.SetFloat("_FrayAmount", fx.fray);
        m.SetFloat("_NoiseScale", 3f);            // jefe de 14 m: ruido mas grande que en los ecos pequenos
        m.SetFloat("_NoiseSpeed", fx.noiseSpeed);
        m.SetFloat("_WobbleAmount", fx.wobble);
        m.SetFloat("_HitFlash", 0f); m.SetFloat("_Stunned", 0f); m.SetFloat("_Dissolve", 0f);
        m.SetColor("_HitColor", C("#C9D6DC"));
        m.SetFloat("_DissolveEdge", 0.08f);
        m.SetFloat("_FogLimitBody", 0.6f);
        m.SetFloat("_FogLimitCore", 0.3f);
        // Fantasma traslucido (cola Transparent, mezcla alfa, profundidad previa en GhostDepth): el nucleo se ve a
        // traves de la campana
        m.SetFloat("_Translucent", 1f); m.EnableKeyword("_ECO_TRANSLUCENT");
        m.SetFloat("_Opacity", Opacity);
        m.SetFloat("_EdgeOpacity", EdgeOpacity);
        var rim = C(core); rim.a = 1f;
        m.SetColor("_RimColor", rim);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWriteFwd", 0f);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetFloat("_UseNormalMap", 0f); m.DisableKeyword("_ECO_NORMALMAP");
        m.SetTexture("_BumpMap", null);
        // Rubber Hose
        var ink = C(InkHex); ink.a = 1f;
        m.SetFloat("_Outline", 1f); m.EnableKeyword("_ECO_OUTLINE");
        m.SetColor("_OutlineColor", ink);
        m.SetFloat("_OutlineWidth", OutlineWidth);
        m.SetFloat("_OutlineMaxWidth", OutlineMaxWidth);
        m.SetFloat("_Toon", 1f); m.EnableKeyword("_ECO_TOON");
        m.SetFloat("_ToonCut", ToonCut);
        m.SetFloat("_ToonShade", ToonShade);
        m.SetFloat("_Eye", 1f); m.EnableKeyword("_ECO_EYE");
        m.SetVector("_PupilSize", PupilSize);
        m.enableInstancing = false;
        EditorUtility.SetDirty(m);
        log.AppendLine("Material " + path + ": traslucido (" + Opacity + "/" + EdgeOpacity + "), cola " + m.renderQueue + ", cuerpo " + body + ", nucleo " + core + " x" + coreIntensity +
                       ", Rubber Hose: contorno " + InkHex + " " + OutlineWidth + ", sombra dura " + ToonCut + ", ojos " + PupilSize);
    }

    // ---------- controller ----------
    static string UpdateController(Dictionary<string, AnimationClip> clips, System.Text.StringBuilder log)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (ac == null) return "falta " + ControllerPath;
        var done = new List<string>();
        foreach (var layer in ac.layers)
        {
            foreach (var cs in layer.stateMachine.states)
            {
                var st = cs.state;
                if (st.motion is BlendTree bt)
                {
                    var ch = bt.children;
                    bool changed = false;
                    for (int i = 0; i < ch.Length; i++)
                        if (ch[i].motion != clips[Prefix + "Move"]) { ch[i].motion = clips[Prefix + "Move"]; changed = true; }
                    if (changed) { bt.children = ch; EditorUtility.SetDirty(bt); }
                    done.Add(st.name + "=Move x" + ch.Length);
                }
                else if (clips.TryGetValue(Prefix + st.name, out var clip))
                {
                    if (st.motion != clip) { st.motion = clip; EditorUtility.SetDirty(st); }
                    done.Add(st.name);
                }
                else return "estado sin clip: " + st.name;
            }
        }
        EditorUtility.SetDirty(ac);
        log.AppendLine("Controller (mismo asset): " + string.Join(", ", done));
        return null;
    }

    // ---------- prefab ----------
    static string UpdatePrefab(Meta meta, System.Text.StringBuilder log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var fbxModel = fbx.transform.Find("Model");
        if (fbxModel == null) return "el FBX no tiene Model";
        var src = fbx.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        if (src.Length != 2 || src[0].name != "MedusaMadre_LOD0" || src[1].name != "MedusaMadre_LOD1") return "el FBX debe tener MedusaMadre_LOD0 y MedusaMadre_LOD1";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var model = root.transform.Find("Model");
            if (model == null) return "el prefab no tiene Model";
            model.localPosition = fbxModel.localPosition; model.localRotation = fbxModel.localRotation; model.localScale = fbxModel.localScale;
            // Fuera lo del modelo anterior (se conservan los objetos con la misma ruta: Root, Root/Bell, Root/Bell/Spikes,
            // Root/Core; los puntos se rehacen abajo). Por ruta, no por nombre: el modelo anterior tenia otros Bell_Rim_k.
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(mr);
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(mf);
            var keep = new HashSet<string>(fbxModel.GetComponentsInChildren<Transform>(true).Select(t => AnimationUtility.CalculateTransformPath(t, fbxModel)));
            foreach (var s in src) keep.Add(s.name);
            foreach (var t in model.GetComponentsInChildren<Transform>(true).Reverse().ToArray())
                if (t != null && t != model && !keep.Contains(AnimationUtility.CalculateTransformPath(t, model))) Object.DestroyImmediate(t.gameObject);
            var bones = new Dictionary<string, Transform>();
            CopyBones(fbxModel, model, bones);
            log.AppendLine("Huesos: " + bones.Count + " (" + meta.tripoBones + " de Tripo)");
            var dup = root.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
            if (dup.Length > 0) return "nombres repetidos en el prefab: " + string.Join(", ", dup);
            // Reposo exacto desde las bindposes: el nodo de tres huesos de Tripo casi verticales (bone_82, 84, 85) llega
            // del FBX con otro giro (conversion a Euler del exportador); la bindpose es la buena.
            {
                var s0 = src[0];
                var fixedBones = new List<string>();
                var order = Enumerable.Range(0, s0.bones.Length).OrderBy(i => Depth(s0.bones[i])).ToArray();
                var lodT = model.Find(s0.name);
                var lodWorld = model.localToWorldMatrix * Matrix4x4.TRS(s0.transform.localPosition, s0.transform.localRotation, s0.transform.localScale);
                foreach (var i in order)
                {
                    var bone = bones[s0.bones[i].name];
                    var m = lodWorld * s0.sharedMesh.bindposes[i].inverse;
                    var before = bone.localToWorldMatrix;
                    bone.SetPositionAndRotation(m.GetColumn(3), m.rotation);
                    bone.localScale = Vector3.one;
                    float d = 0f;
                    for (int k = 0; k < 16; k++) d = Mathf.Max(d, Mathf.Abs(before[k] - bone.localToWorldMatrix[k]));
                    if (d > 0.001f) fixedBones.Add(bone.name);
                }
                log.AppendLine("Reposo desde bindposes: " + (fixedBones.Count == 0 ? "sin cambios" : string.Join(", ", fixedBones)));
            }

            var lods = new List<Renderer>();
            foreach (var s in src)
            {
                var t = model.Find(s.name);
                if (t == null) t = new GameObject(s.name).transform;
                t.SetParent(model, false);
                t.localPosition = s.transform.localPosition; t.localRotation = s.transform.localRotation; t.localScale = s.transform.localScale;
                var r = t.GetComponent<SkinnedMeshRenderer>();
                if (r == null) r = t.gameObject.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = s.sharedMesh;
                r.bones = s.bones.Select(b => bones[b.name]).ToArray();
                r.rootBone = bones[RootBone];
                var bb = new Bounds();
                bool first = true;
                foreach (var x in new[] { BoundsMin.x, BoundsMax.x })
                foreach (var y in new[] { BoundsMin.y, BoundsMax.y })
                foreach (var z in new[] { BoundsMin.z, BoundsMax.z })
                {
                    var p = r.rootBone.InverseTransformPoint(root.transform.TransformPoint(new Vector3(x, y, z)));
                    if (first) { bb = new Bounds(p, Vector3.zero); first = false; } else bb.Encapsulate(p);
                }
                r.localBounds = bb;
                r.sharedMaterials = new[] { mat };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // los ecos no proyectan sombra
                r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.updateWhenOffscreen = false;
                r.skinnedMotionVectors = false;
                r.quality = SkinQuality.Bone4;
                lods.Add(r);

                float err = 0f;
                for (int i = 0; i < r.bones.Length; i++)
                {
                    var m = t.worldToLocalMatrix * r.bones[i].localToWorldMatrix * s.sharedMesh.bindposes[i];
                    for (int k = 0; k < 16; k++) err = Mathf.Max(err, Mathf.Abs(m[k] - Matrix4x4.identity[k]));
                }
                var b0 = s.sharedMesh.bounds;
                log.AppendLine(s.name + ": " + s.sharedMesh.triangles.Length / 3 + " tris, " + s.sharedMesh.vertexCount + " vertices, " + r.bones.Length + " huesos, colores " + (s.sharedMesh.colors32.Length == s.sharedMesh.vertexCount) + ", limites " + b0.min.ToString("F2") + " a " + b0.max.ToString("F2") + ", error de bindpose " + err.ToString("0.00000"));
                if (err > 0.001f) return "los huesos del prefab no coinciden con las bindposes de " + s.name;
            }

            var group = model.GetComponent<LODGroup>();
            if (group == null) group = model.gameObject.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(Lod0Height, new[] { lods[0] }), new LOD(Lod1Height, new[] { lods[1] }) });
            group.localReferencePoint = model.InverseTransformPoint(root.transform.TransformPoint(new Vector3(0f, 6f, 0f)));
            group.size = LodSize;

            // Puntos (mismos nombres y rutas; posiciones del contrato en el espacio de la raiz)
            Transform Point(string name, Transform parent, Vector3 pos)
            {
                var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
                if (t == null) t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.SetPositionAndRotation(root.transform.TransformPoint(pos), root.transform.rotation);
                t.localScale = Vector3.one;
                return t;
            }
            Point("BeamTarget", bones["Bell"], BeamTarget);
            Point("WeakPoint", bones["Core"], WeakPoint);
            Point("SummonOrigin", bones["Core"], SummonOrigin);
            Point("SlamTarget_L", model, SlamLeft);
            Point("SlamTarget_R", model, new Vector3(-SlamLeft.x, SlamLeft.y, SlamLeft.z));
            foreach (var (side, s) in new[] { ("L", meta.L), ("R", meta.R) })
            {
                if (!bones.ContainsKey(s.bone)) return "falta el hueso del golpe " + s.bone;
                // Hitbox: centro del tramo del latigo que queda sobre la cubierta, colgado de la articulacion del golpe
                Point("Hitbox_Tentacle" + side, bones[s.bone], s.hitbox);
            }
            // Lo que quede del modelo anterior con esos nombres en otra rama ya se borro arriba; avisa si hay duplicados
            foreach (var n in new[] { "BeamTarget", "WeakPoint", "SummonOrigin", "SlamTarget_L", "SlamTarget_R", "Hitbox_TentacleL", "Hitbox_TentacleR" })
            {
                var all = root.GetComponentsInChildren<Transform>(true).Where(x => x.name == n).ToArray();
                if (all.Length != 1) return "punto duplicado o ausente: " + n + " x" + all.Length;
                log.AppendLine("  " + n + " = " + root.transform.InverseTransformPoint(all[0].position).ToString("F2") + " (" + AnimationUtility.CalculateTransformPath(all[0], root.transform) + ")");
            }

            var anim = root.GetComponent<Animator>();
            anim.avatar = null;
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;   // style.md 2.3
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("Prefab guardado: " + PrefabPath + " (" + root.GetComponentsInChildren<Transform>(true).Length + " transforms, Model " + model.localEulerAngles.ToString("F1") + ")");
            return null;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static int Depth(Transform t)
    {
        int d = 0;
        for (; t != null; t = t.parent) d++;
        return d;
    }

    static void CopyBones(Transform from, Transform to, Dictionary<string, Transform> bones)
    {
        foreach (Transform c in from)
        {
            if (c.GetComponent<SkinnedMeshRenderer>() != null) continue;
            var t = to.Find(c.name);
            if (t == null) t = new GameObject(c.name).transform;
            t.SetParent(to, false);
            t.localPosition = c.localPosition; t.localRotation = c.localRotation; t.localScale = c.localScale;
            bones[c.name] = t;
            CopyBones(c, t, bones);
        }
    }
}
