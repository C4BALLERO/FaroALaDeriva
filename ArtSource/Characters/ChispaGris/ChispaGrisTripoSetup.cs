// Faro a la Deriva - Chispa Gris con el perro fantasma ciclope de Tripo (ficha: docs/design/characters/Chispa Gris.md;
// decision: docs/decisiones/Modelos de Tripo para personajes y ecos.md). Pasa el FBX de
// ArtSource/Blender/ChispaGris_Tripo/build_chispa_tripo.py al prefab visual SIN romper el contrato:
//   1. ChispaGrisTripo_Normal.png (normal 512 BC5) e importador de ChispaGrisTripo.fbx: Generic sin Avatar (los clips
//      animan los huesos por ruta), sin materiales, normales del FBX y tangentes MikkTSpace, 9 clips (toma ARest fuera).
//   2. Eco_ChispaGris.mat (mismo GUID): shader Eco_Niebla en modo traslucido (_ECO_TRANSLUCENT, cola 3000) con mapa
//      normal (_ECO_NORMALMAP), cuerpo #161C28 casi transparente, borde fresnel cian #8FF0F5 y ojo rojo #FF2E45 x1,8.
//      Rubber Hose (RH-06): contorno de tinta #211923 (_ECO_OUTLINE), sombra dura de un corte (_ECO_TOON) y ojo de
//      dibujo con anillo de tinta y pupila en cuna (_ECO_EYE, UV0 del ojo que escribe build_chispa_tripo.py).
//   3. ChispaGrisTripo.controller: mismos parametros y estados que ChispaGris.controller (Speed, IsGrounded, Attack, Hit,
//      Stunned, Die; prioridad Die > Hit > Stunned > Attack > locomocion) + Swimming (bool, por defecto false) con los
//      estados Swim y Jump (Attack mientras nada = salto a la cubierta). Move: Walk y Run a su velocidad propia
//      (timeScale = umbral / velocidad del clip: sin patinar).
//   4. ChispaGris_Visual.prefab (mismo GUID y mismos fileID de la raiz, su Animator y Model, que referencian
//      ChispaGris.prefab, ChispaGris_Noche.prefab y ChispaGris_Data): Model con el esqueleto de 20 huesos,
//      ChispaGris_LOD0/LOD1 (SkinnedMeshRenderer, sin sombras) y LODGroup; CoreAnchor (mismo objeto) pasa a colgar de
//      Head, en el centro del ojo. Se borran las piezas del placeholder (Root, Body, Tail, Legs_*).
// No toca los prefabs de red ni ChispaGris_Data. El placeholder (mallas, clips y ChispaGris.controller) queda obsoleto
// en Assets/_Game/Art/Characters/ChispaGris/{Meshes,Animations}. Idempotente. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/ChispaGris/ChispaGrisTripoSetup.cs" --entry "ChispaGrisTripoSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Despues: ChispaGrisTripoVerify.cs (misma carpeta).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ChispaGrisTripoSetup
{
    public const string Root = "Assets/_Game/Art/Characters/ChispaGris";
    public const string FbxPath = Root + "/ChispaGrisTripo.fbx";
    public const string NormalPath = Root + "/Textures/ChispaGrisTripo_Normal.png";
    public const string MatPath = Root + "/Materials/Eco_ChispaGris.mat";
    public const string ControllerPath = Root + "/Animations/ChispaGrisTripo.controller";
    public const string ShaderPath = "Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader";
    public const string PrefabPath = "Assets/_Game/Prefabs/Enemies/ChispaGris_Visual.prefab";
    public const string JsonPath = "ArtSource/Blender/ChispaGris_Tripo/chispa_tripo.json";
    public const string Prefix = "ChispaGris_";

    public static readonly (string name, bool loop)[] Clips =
    {
        ("Idle", true), ("Walk", true), ("Run", true), ("Swim", true), ("Jump", false), ("Attack", false), ("Hit", false),
        ("Stunned", true), ("Die", false),
    };

    // Move (Speed en m/s): Walk a 1, 2 y 3 m/s y Run a 3,8, 5,5 y 7 m/s (timeScale = umbral / velocidad propia del clip)
    public static readonly (string clip, float threshold)[] MoveChildren =
    {
        ("Walk", 1f), ("Walk", 2f), ("Walk", 3f), ("Run", 3.8f), ("Run", 5.5f), ("Run", 7f),
    };

    // Material (style.md 1.5 y 1.10; ojo rojo pedido por el usuario, fuera de la banda amarilla)
    public const string BodyHex = "#161C28", EdgeHex = "#3A4A63", CoreHex = "#FF2E45", RimHex = "#8FF0F5";
    public const float CoreIntensity = 1.8f, Opacity = 0.75f, EdgeOpacity = 0.95f, FresnelStrength = 0.4f, FresnelPower = 2.2f;
    // Rubber Hose (docs/Dirección Rubber Hose.md, Modelo visual): tinta berenjena casi negra
    public const string InkHex = "#211923";
    public const float OutlineWidth = 0.006f, OutlineMaxWidth = 0.09f, ToonCut = 0.1f, ToonShade = 0.35f, LightResponse = 0.5f;
    public static readonly Vector4 PupilSize = new Vector4(0.36f, 0.5f, -0.06f, 0f);

    // LOD: LOD0 hasta ~15 m, LOD1 hasta ~40 m, fuera a ~80 m (style.md 2.3), para 0,7 m con FOV vertical de 60 grados
    public const float LodSize = 0.7f, Lod0Height = 0.04f, Lod1Height = 0.0076f;

    public class Meta { public float[] core; public float walk, run, attackImpact; public int lod0, lod1; }

    public static Meta LoadMeta()
    {
        var j = File.ReadAllText(JsonPath);
        string Section(string key) { int i = j.IndexOf("\"" + key + "\""); return i < 0 ? "" : j.Substring(i); }
        float Num(string sec, string key)
        {
            var m = System.Text.RegularExpressions.Regex.Match(sec, "\"" + key + @"""\s*:\s*(-?[0-9.eE+-]+)");
            return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        }
        float[] Arr(string sec, string key)
        {
            var m = System.Text.RegularExpressions.Regex.Match(sec, "\"" + key + @"""\s*:\s*\[([^\]]*)\]");
            return m.Groups[1].Value.Split(',').Select(x => float.Parse(x.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        }
        var cs = Section("clipSpeed"); var tr = Section("tris");
        return new Meta
        {
            core = Arr(Section("core"), "position"),
            walk = Num(cs, "Walk"), run = Num(cs, "Run"),
            attackImpact = Num(j, "attackImpact"),
            lod0 = (int)Num(tr, "LOD0"), lod1 = (int)Num(tr, "LOD1"),
        };
    }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        foreach (var p in new[] { FbxPath, NormalPath, ShaderPath })
        {
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            if (AssetDatabase.LoadAssetAtPath<Object>(p) == null) return "ABORT: falta " + p + " (ejecuta build_chispa_tripo.py en Blender)";
        }
        if (!File.Exists(JsonPath)) return "ABORT: falta " + JsonPath;
        var meta = LoadMeta();
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var msgs = ShaderUtil.GetShaderMessages(shader);
        if (msgs.Any(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error))
            return "ABORT: el shader tiene errores: " + string.Join(" | ", msgs.Select(m => m.message + " (linea " + m.line + ")"));

        ConfigureNormal(log);
        var err = ConfigureImporter(log);
        if (err != null) return log + "ABORT: " + err;
        var clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        foreach (var (name, _) in Clips)
            if (!clips.ContainsKey(Prefix + name)) return log + "ABORT: falta el clip " + Prefix + name;
        log.AppendLine("Clips: " + string.Join(", ", Clips.Select(c => c.name + " " + clips[Prefix + c.name].length.ToString("0.000") + "s" + (c.loop ? " bucle" : ""))));

        var mat = UpdateMaterial(log);
        var ac = UpdateController(clips, meta, log);
        AssetDatabase.SaveAssets();
        err = UpdatePrefab(meta, ac, mat, log);
        if (err != null) return log + "ABORT: " + err;
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // ---------- textura ----------
    static void ConfigureNormal(System.Text.StringBuilder log)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(NormalPath);
        ti.textureType = TextureImporterType.NormalMap;
        ti.sRGBTexture = false;
        ti.mipmapEnabled = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.anisoLevel = 1;
        ti.maxTextureSize = 512;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.isReadable = false;
        var ps = ti.GetPlatformTextureSettings("Standalone");
        ps.overridden = true;
        ps.maxTextureSize = 512;
        ps.format = TextureImporterFormat.BC5;
        ti.SetPlatformTextureSettings(ps);
        ti.SaveAndReimport();
        log.AppendLine("Normal: 512 BC5 (lineal, mipmaps)");
    }

    // ---------- importacion ----------
    static string ConfigureImporter(System.Text.StringBuilder log)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.bakeAxisConversion = false;
        imp.preserveHierarchy = true;
        imp.sortHierarchyByName = false;
        imp.importBlendShapes = false;
        imp.importVisibility = false;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importConstraints = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importNormals = ModelImporterNormals.Import;
        imp.importTangents = ModelImporterTangents.CalculateMikk;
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
        imp.animationRotationError = 0.25f;
        imp.animationPositionError = 0.25f;
        imp.animationScaleError = 0.5f;
        imp.clipAnimations = new ModelImporterClipAnimation[0];
        imp.SaveAndReimport();

        imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        var list = new List<ModelImporterClipAnimation>();
        foreach (var take in imp.defaultClipAnimations)
        {
            var name = take.takeName.Substring(take.takeName.LastIndexOf('|') + 1);
            var def = Clips.FirstOrDefault(c => Prefix + c.name == name);
            if (def.name == null) { log.AppendLine("Toma ignorada: " + take.takeName); continue; }
            take.name = name;
            take.loopTime = def.loop;
            take.loopPose = false;
            take.events = new AnimationEvent[0];   // la logica no depende de la animacion (style.md 2.3)
            list.Add(take);
        }
        imp.clipAnimations = list.ToArray();
        imp.SaveAndReimport();
        log.AppendLine("Importador: Generic sin Avatar, " + list.Count + " clips");
        return list.Count == Clips.Length ? null : "el FBX trae " + list.Count + " clips de " + Clips.Length;
    }

    // ---------- material ----------
    static Material UpdateMaterial(System.Text.StringBuilder log)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, MatPath); }
        m.shader = shader;
        Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        m.SetColor("_BodyColor", C(BodyHex));
        m.SetColor("_EdgeColor", C(EdgeHex));
        m.SetFloat("_LightResponse", LightResponse);   // algo mas que el resto de ecos: que se lea la sombra dura
        m.SetColor("_CoreColor", C(CoreHex));
        m.SetFloat("_CoreIntensity", CoreIntensity);
        m.SetFloat("_FresnelStrength", FresnelStrength);
        m.SetFloat("_FresnelPower", FresnelPower);
        m.SetFloat("_FrayAmount", 0.3f);
        m.SetFloat("_NoiseScale", 9f);
        m.SetFloat("_NoiseSpeed", 0.8f);
        m.SetFloat("_WobbleAmount", 0.008f);      // malla con piel: bamboleo pequeno
        m.SetFloat("_HitFlash", 0f); m.SetFloat("_Stunned", 0f); m.SetFloat("_Dissolve", 0f);
        m.SetColor("_HitColor", C("#C9D6DC"));
        m.SetFloat("_DissolveEdge", 0.08f);
        m.SetFloat("_FogLimitBody", 0.6f);
        m.SetFloat("_FogLimitCore", 0.3f);
        // Fantasma traslucido (cola Transparent, mezcla alfa, profundidad previa en GhostDepth)
        m.SetFloat("_Translucent", 1f); m.EnableKeyword("_ECO_TRANSLUCENT");
        m.SetFloat("_Opacity", Opacity);
        m.SetFloat("_EdgeOpacity", EdgeOpacity);
        var rim = C(RimHex); rim.a = 1f;
        m.SetColor("_RimColor", rim);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWriteFwd", 0f);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        // Mapa normal horneado de Tripo (solo LOD0: color de vertice B = 1)
        m.SetFloat("_UseNormalMap", 1f); m.EnableKeyword("_ECO_NORMALMAP");
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
        m.SetFloat("_BumpScale", 1f);
        // Rubber Hose (RH-06)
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
        log.AppendLine("Rubber Hose: contorno " + InkHex + " " + OutlineWidth + " (max " + OutlineMaxWidth + "), sombra dura en N.L " + ToonCut + " (sombra " + ToonShade + "), ojo con pupila en cuna " + PupilSize);
        log.AppendLine("Material " + MatPath + ": traslucido (interior " + Opacity + ", borde " + EdgeOpacity + "), cola " + m.renderQueue + ", nucleo " + CoreHex + " x" + CoreIntensity + ", borde " + RimHex + " x" + FresnelStrength + ", normal");
        return m;
    }

    // ---------- controller ----------
    const float MoveEpsilon = 0.1f, MoveEpsilonHigh = 0.0999f;

    static AnimatorController UpdateController(Dictionary<string, AnimationClip> clips, Meta meta, System.Text.StringBuilder log)
    {
        // Se vacia y se rehace en el mismo asset: conserva el GUID (el prefab visual lo referencia)
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        else
        {
            ac.layers = new AnimatorControllerLayer[0];
            ac.parameters = new AnimatorControllerParameter[0];
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
                if (sub != null && sub != ac) Object.DestroyImmediate(sub, true);
            ac.AddLayer("Base Layer");
        }
        AnimationClip Clip(string n) => clips[Prefix + n];

        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter(new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Stunned", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        // Nuevo y opcional: nadando hacia el faro (lo escribe EnemyVisual cuando @ia lo anada; sin el, nunca se activa)
        ac.AddParameter(new AnimatorControllerParameter { name = "Swimming", type = AnimatorControllerParameterType.Bool, defaultBool = false });

        var sm = ac.layers[0].stateMachine;
        var idle = sm.AddState("Idle", new Vector3(300, 0, 0)); idle.motion = Clip("Idle");
        var tree = new BlendTree { name = "Move", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(tree, ac);
        tree.children = MoveChildren.Select(c => new ChildMotion
        {
            motion = Clip(c.clip), threshold = c.threshold,
            timeScale = c.threshold / (c.clip == "Walk" ? meta.walk : meta.run),
        }).ToArray();
        var move = sm.AddState("Move", new Vector3(300, 120, 0)); move.motion = tree;
        var swim = sm.AddState("Swim", new Vector3(300, 260, 0)); swim.motion = Clip("Swim");
        var jump = sm.AddState("Jump", new Vector3(600, 300, 0)); jump.motion = Clip("Jump");
        var attack = sm.AddState("Attack", new Vector3(600, -60, 0)); attack.motion = Clip("Attack");
        var hit = sm.AddState("Hit", new Vector3(600, 60, 0)); hit.motion = Clip("Hit");
        var stunned = sm.AddState("Stunned", new Vector3(600, 180, 0)); stunned.motion = Clip("Stunned");
        var die = sm.AddState("Die", new Vector3(900, 60, 0)); die.motion = Clip("Die");
        sm.defaultState = idle;

        AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur, bool exit = false, float exitTime = 0f)
        {
            var t = from.AddTransition(to);
            t.duration = dur; t.hasExitTime = exit; t.exitTime = exitTime; t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            return t;
        }
        void Loco(AnimatorState from, float dur, bool exit, float exitTime, bool needNotStunned)
        {
            // fin de un estado: Swim si nada; si no, Idle o Move segun Speed
            var ts = T(from, swim, dur, exit, exitTime); ts.AddCondition(AnimatorConditionMode.If, 0, "Swimming");
            if (needNotStunned) ts.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            var ti = T(from, idle, dur, exit, exitTime);
            ti.AddCondition(AnimatorConditionMode.IfNot, 0, "Swimming"); ti.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
            if (needNotStunned) ti.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            var tm = T(from, move, dur, exit, exitTime);
            tm.AddCondition(AnimatorConditionMode.IfNot, 0, "Swimming"); tm.AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
            if (needNotStunned) tm.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
        }

        // Morir: desde cualquier estado vivo (primera transicion = mas prioridad)
        foreach (var s in new[] { idle, move, swim, jump, attack, hit, stunned })
            T(s, die, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Die");
        // Golpe
        foreach (var s in new[] { idle, move, swim, jump, attack, stunned })
            T(s, hit, 0.03f).AddCondition(AnimatorConditionMode.If, 0, "Hit");
        // Aturdido (tambien nadando: flota aturdida)
        foreach (var s in new[] { idle, move, swim, jump, attack })
            T(s, stunned, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
        // Ataque: nadando es el salto a la cubierta (DeckRaiderBehaviour cuenta un ataque al saltar)
        T(swim, jump, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        foreach (var s in new[] { idle, move })
            T(s, attack, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        // Nado
        foreach (var s in new[] { idle, move })
            T(s, swim, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Swimming");
        var swimIdle = T(swim, idle, 0.15f); swimIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "Swimming"); swimIdle.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
        var swimMove = T(swim, move, 0.15f); swimMove.AddCondition(AnimatorConditionMode.IfNot, 0, "Swimming"); swimMove.AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        // Locomocion
        T(idle, move, 0.1f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        T(move, idle, 0.15f).AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
        // Fin de aturdido
        Loco(stunned, 0.15f, false, 0f, true);
        // Fin de Attack, Hit y Jump: Stunned si sigue aturdido; si no, segun Swimming y Speed
        foreach (var s in new[] { attack, hit, jump })
        {
            T(s, stunned, 0.1f, true, 0.9f).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
            Loco(s, 0.1f, true, 0.9f, true);
        }

        EditorUtility.SetDirty(ac);
        log.AppendLine("Controller: " + ControllerPath + " (Idle, Move, Swim, Jump, Attack, Hit, Stunned, Die); Move: " +
            string.Join(", ", tree.children.Select(c => c.motion.name.Replace(Prefix, "") + "@" + c.threshold.ToString("0.0") + "x" + c.timeScale.ToString("0.00"))));
        return ac;
    }

    // ---------- prefab ----------
    static string UpdatePrefab(Meta meta, AnimatorController ac, Material mat, System.Text.StringBuilder log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var fbxModel = fbx.transform.Find("Model");
        if (fbxModel == null) return "el FBX no tiene Model";
        var src = fbx.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        if (src.Length != 2 || src[0].name != "ChispaGris_LOD0" || src[1].name != "ChispaGris_LOD1") return "el FBX debe tener ChispaGris_LOD0 y ChispaGris_LOD1";

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var model = root.transform.Find("Model");
            if (model == null) return "el prefab no tiene Model";
            model.localPosition = fbxModel.localPosition; model.localRotation = fbxModel.localRotation; model.localScale = fbxModel.localScale;
            // CoreAnchor se conserva (mismo objeto): sale de las piezas viejas antes de borrarlas
            var anchor = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CoreAnchor");
            if (anchor == null) anchor = new GameObject("CoreAnchor").transform;
            anchor.SetParent(root.transform, false);
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(mr);
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(mf);
            var keep = new HashSet<string>(fbxModel.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (var t in model.GetComponentsInChildren<Transform>(true).Reverse().ToArray())
                if (t != null && t != model && !keep.Contains(t.name)) Object.DestroyImmediate(t.gameObject);
            var bones = new Dictionary<string, Transform>();
            CopyBones(fbxModel, model, bones);
            log.AppendLine("Huesos: " + bones.Count + " (" + string.Join(", ", bones.Keys) + ")");

            // Nucleo: centro del ojo, colgado de Head
            var core = new Vector3(meta.core[0], meta.core[1], meta.core[2]);
            anchor.SetParent(bones["Head"], false);
            anchor.position = root.transform.TransformPoint(core);
            anchor.rotation = root.transform.rotation;
            anchor.localScale = Vector3.one;
            log.AppendLine("CoreAnchor: " + root.transform.InverseTransformPoint(anchor.position).ToString("F3") + " (raiz), hijo de Head");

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
                r.rootBone = bones["Hips"];
                r.localBounds = new Bounds(Vector3.zero, new Vector3(1.4f, 1.4f, 1.4f));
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
            group.localReferencePoint = model.InverseTransformPoint(root.transform.TransformPoint(new Vector3(0f, 0.3f, 0f)));
            group.size = LodSize;

            var anim = root.GetComponent<Animator>();
            anim.avatar = null;
            anim.runtimeAnimatorController = ac;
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
