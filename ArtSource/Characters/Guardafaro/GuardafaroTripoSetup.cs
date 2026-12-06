// Faro a la Deriva - Guardafaro con el modelo de Tripo (ficha: docs/design/characters/Guardafaro.md; decision:
// docs/decisiones/Modelos de Tripo para personajes y ecos.md). Pasa el FBX de
// ArtSource/Blender/Guardafaro_Tripo/build_guardafaro_tripo.py a los prefabs visuales SIN romper el contrato:
//   1. Texturas (color 2048 sRGB, normal 1024, mascara 1024 lineal) e importador de GuardafaroTripo.fbx: Avatar Humanoid
//      creado desde el modelo (22 huesos, sin dedos), sin materiales, normales del FBX y tangentes MikkTSpace, 14 clips con
//      la raiz horneada en la pose (sin root motion) y el evento AttackImpact al 45 % de Guardafaro_Attack.
//   2. GuardafaroTripo.controller: copia de Guardafaro.controller (mismos parametros, capas y estados, tambien SeatPose,
//      Rowing, Row, Sit y Helm) con los clips del FBX nuevo, la mascara UpperBody Humanoid y dos estados nuevos que usan
//      parametros que ya existian: Hit (capa UpperBody) y Die (Base Layer). Locomotion: Walk, Run y Run a la velocidad de
//      cada clip (timeScale = umbral / velocidad propia; ver guardafaro_tripo.json).
//   3. Materiales GuardafaroTripo_P1..P4 (shader "FaroALaDeriva/Guardafaro Tinte"): misma textura, cambian el color del
//      abrigo y del sombrero (style.md 1.7) y las referencias de luminancia del json.
//   4. Guardafaro_Visual.prefab (mismo GUID): raiz con Animator (Avatar y controller nuevos) y CharacterAnimationEvents;
//      Model con el esqueleto de Tripo, Guardafaro_LOD0/LOD1 (mismos objetos) y el LOD Group; Hand_R_Socket (mismo objeto)
//      pasa a colgar de Right_Hand, en el centro del puno. Se borran los huesos del modelo de Blender.
//   5. Variantes P1..P4 (mismos GUID): solo cambian el material de los 2 renderers.
// No toca Player.prefab, PlayerConfig, Guardafaro.fbx, Guardafaro.controller ni los materiales Guardafaro_P*.mat (quedan
// obsoletos con el modelo de Blender). Idempotente. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroTripoSetup.cs" --entry "GuardafaroTripoSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Despues: GuardafaroTripoVerify.cs (misma carpeta).
// Rubber Hose (RH-06, 2026-12-06): los materiales llevan contorno de tinta y sombra dura (_GUARDAFARO_OUTLINE,
// _GUARDAFARO_TOON) y la raiz del prefab base AttackSquashStretch (aplasta y estira Model en el golpe). La normal suave del
// contorno (UV3) la escribe al importar Assets/_Game/Scripts/Player/Editor/GuardafaroOutlineNormals.cs. Para aplicar solo
// esto, sin tocar importador, controller ni esqueleto: --entry "GuardafaroTripoSetup.RunRubberHose".

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class GuardafaroTripoSetup
{
    public const string Root = "Assets/_Game/Art/Characters/Guardafaro";
    public const string FbxPath = Root + "/GuardafaroTripo.fbx";
    public const string OldController = Root + "/Animations/Guardafaro.controller";
    public const string ControllerPath = Root + "/Animations/GuardafaroTripo.controller";
    public const string MaskPath = Root + "/Animations/GuardafaroTripo_UpperBody.mask";
    public const string ShaderPath = Root + "/Shaders/GuardafaroTint.shader";
    public const string AlbedoPath = Root + "/Textures/GuardafaroTripo_Albedo.png";
    public const string NormalPath = Root + "/Textures/GuardafaroTripo_Normal.png";
    public const string MaskTexPath = Root + "/Textures/GuardafaroTripo_Mask.png";
    public const string PrefabDir = "Assets/_Game/Prefabs/Characters";
    public const string BasePrefab = PrefabDir + "/Guardafaro_Visual.prefab";
    public const string JsonPath = "ArtSource/Blender/Guardafaro_Tripo/guardafaro_tripo.json";
    public const string SocketName = "Hand_R_Socket";
    public const string HandBone = "Right_Hand";
    public const bool Humanoid = true;   // false: rig Generic (mismos clips, mascara por rutas)

    // Colores de style.md 1.7 (abrigo, sombrero)
    public static readonly (string id, string coat, string hat)[] Variants =
    {
        ("P1_Rojo", "#C0392B", "#7A2219"), ("P2_Verde", "#4FAE5A", "#2E6B37"),
        ("P3_Violeta", "#8E6AD6", "#5A3E96"), ("P4_Hueso", "#EDE6D6", "#8A7F70"),
    };

    public static readonly (string name, bool loop)[] Clips =
    {
        ("Idle", true), ("Walk", true), ("Run", true), ("Jump", false), ("Fall", true), ("Swim", true), ("SwimIdle", true),
        ("Attack", false), ("Row", true), ("RowIdle", true), ("Sit", true), ("Helm", true), ("Hit", false), ("Die", false),
    };

    const float AttackImpact = 0.45f;   // PlayerAnimator.AttackImpactNormalizedTime

    // Datos del json de Blender (JsonUtility no lee clases anidadas en un ensamblado de "script run": se lee a mano)
    public class SocketData { public string bone; public float[] position, forward, up; }
    public class TintData { public float coat, hat; }
    public class ClipSpeed { public float Walk, Run; }
    public class Meta { public float scale; public SocketData socket; public TintData tint; public ClipSpeed clipSpeed; public float attackImpact; }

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
        var so = Section("socket"); var ti = Section("tint"); var cs = Section("clipSpeed");
        return new Meta
        {
            scale = Num(j, "scale"),
            socket = new SocketData { bone = HandBone, position = Arr(so, "position"), forward = Arr(so, "forward"), up = Arr(so, "up") },
            tint = new TintData { coat = Num(ti, "coat"), hat = Num(ti, "hat") },
            clipSpeed = new ClipSpeed { Walk = Num(cs, "Walk"), Run = Num(cs, "Run") },
            attackImpact = Num(j, "attackImpact"),
        };
    }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        foreach (var p in new[] { FbxPath, AlbedoPath, NormalPath, MaskTexPath, ShaderPath })
        {
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);   // recien escritos por Blender
            if (AssetDatabase.LoadAssetAtPath<Object>(p) == null) return "ABORT: falta " + p + " (ejecuta build_guardafaro_tripo.py en Blender)";
        }
        if (!File.Exists(JsonPath)) return "ABORT: falta " + JsonPath;
        var meta = LoadMeta();
        if (Mathf.Abs(meta.attackImpact - AttackImpact) > 0.001f) return "ABORT: el impacto del golpe del json (" + meta.attackImpact + ") no es " + AttackImpact;

        ConfigureTextures(log);
        var err = ConfigureImporter(log);
        if (err != null) return log + "ABORT: " + err;
        var clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        foreach (var (name, _) in Clips)
            if (!clips.ContainsKey("Guardafaro_" + name)) return log + "ABORT: falta el clip Guardafaro_" + name;
        log.AppendLine("Clips: " + string.Join(", ", Clips.Select(c => c.name + " " + clips["Guardafaro_" + c.name].length.ToString("0.00") + "s")));

        var mats = UpdateMaterials(meta, log);
        var mask = UpdateMask(log);
        var ac = UpdateController(clips, mask, meta, log);
        AssetDatabase.SaveAssets();
        err = UpdateBasePrefab(meta, ac, mats[0], log);
        if (err != null) return log + "ABORT: " + err;
        for (int i = 0; i < Variants.Length; i++) UpdateVariant(Variants[i].id, mats[i], log);
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // Solo Rubber Hose: reimporta el FBX (normal suave en UV3), materiales P1..P4 y AttackSquashStretch en el prefab base.
    // No toca el importador, el controller, la mascara, el esqueleto ni las variantes.
    public static string RunRubberHose()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORT: el Editor esta en Play o compilando";
        var log = new System.Text.StringBuilder();
        if (!File.Exists(JsonPath)) return "ABORT: falta " + JsonPath;
        AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        UpdateMaterials(LoadMeta(), log);
        AssetDatabase.SaveAssets();
        var root = PrefabUtility.LoadPrefabContents(BasePrefab);
        try
        {
            var err = AddSquash(root, log);
            if (err != null) return log + "ABORT: " + err;
            PrefabUtility.SaveAsPrefabAsset(root, BasePrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // Rubber Hose: contorno de tinta #211923 y sombra dura (mismos valores que Chispa Gris y Trepador en Eco_Niebla)
    public static void ApplyRubberHose(Material m)
    {
        m.SetFloat("_Outline", 1f); m.EnableKeyword("_GUARDAFARO_OUTLINE");
        m.SetColor("_OutlineColor", new Color32(0x21, 0x19, 0x23, 0xFF));
        m.SetFloat("_OutlineWidth", 0.006f);
        m.SetFloat("_OutlineMaxWidth", 0.09f);
        m.SetFloat("_Toon", 1f); m.EnableKeyword("_GUARDAFARO_TOON");
        m.SetFloat("_ToonCut", 0.1f);
        m.SetFloat("_ToonShade", 0.35f);
        m.SetFloat("_ToonLit", 0.75f);   // sin el coseno de Lambert: con 1 el abrigo se satura de dia (6,7 % de pixeles frente a 1,2 %)
        m.SetFloat("_ToonDetail", 0.25f);
    }

    // Rubber Hose: AttackSquashStretch en la raiz (junto al Animator), escalando Model
    static string AddSquash(GameObject root, System.Text.StringBuilder log)
    {
        var model = root.transform.Find("Model");
        if (model == null) return "el prefab base no tiene Model";
        var type = System.Type.GetType("FaroALaDeriva.Player.AttackSquashStretch, Assembly-CSharp");
        if (type == null) return "no existe AttackSquashStretch (Assets/_Game/Scripts/Player/AttackSquashStretch.cs)";
        var c = root.GetComponent(type) ?? root.AddComponent(type);
        var so = new SerializedObject(c);
        so.FindProperty("target").objectReferenceValue = model;
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("AttackSquashStretch en " + root.name + " (Model)");
        return null;
    }

    // ---------- texturas ----------
    static void ConfigureTextures(System.Text.StringBuilder log)
    {
        void Tex(string path, TextureImporterType type, bool srgb, int max)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.mipmapEnabled = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.anisoLevel = 2;
            ti.maxTextureSize = max;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.isReadable = false;
            var ps = ti.GetPlatformTextureSettings("Standalone");
            ps.overridden = true;
            ps.maxTextureSize = max;
            ps.format = type == TextureImporterType.NormalMap ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7;
            ti.SetPlatformTextureSettings(ps);
            ti.SaveAndReimport();
        }
        Tex(AlbedoPath, TextureImporterType.Default, true, 2048);
        Tex(NormalPath, TextureImporterType.NormalMap, false, 1024);
        Tex(MaskTexPath, TextureImporterType.Default, false, 1024);
        log.AppendLine("Texturas: color 2048 BC7 sRGB, normal 1024 BC5, mascara 1024 BC7 lineal");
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
        imp.isReadable = false;
        imp.weldVertices = true;
        imp.skinWeights = ModelImporterSkinWeights.Standard;
        imp.optimizeGameObjects = false;
        if (Humanoid)
        {
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.autoGenerateAvatarMappingIfUnspecified = true;
        }
        else
        {
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        }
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
            var def = Clips.FirstOrDefault(c => "Guardafaro_" + c.name == name);
            if (def.name == null) { log.AppendLine("Toma ignorada: " + take.takeName); continue; }
            take.name = name;
            take.loopTime = def.loop;
            take.loopPose = false;
            // Sin root motion: la cadera queda tal cual en la pose (posicion y giro del clip)
            take.lockRootRotation = true; take.keepOriginalOrientation = true;
            take.lockRootHeightY = true; take.keepOriginalPositionY = true; take.heightFromFeet = false;
            take.lockRootPositionXZ = true; take.keepOriginalPositionXZ = true;
            take.events = def.name == "Attack"
                ? new[] { new AnimationEvent { time = AttackImpact, functionName = "AttackImpact" } }
                : new AnimationEvent[0];
            list.Add(take);
        }
        imp.clipAnimations = list.ToArray();
        imp.SaveAndReimport();

        var avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
        if (Humanoid)
        {
            if (avatar == null || !avatar.isValid || !avatar.isHuman) return "Avatar Humanoid no valido";
            var hd = avatar.humanDescription;
            log.AppendLine("Avatar Humanoid: " + hd.human.Length + " huesos mapeados (" + string.Join(", ", hd.human.Select(h => h.humanName + "=" + h.boneName)) + ")");
        }
        log.AppendLine("Importador: " + list.Count + " clips, " + (Humanoid ? "Humanoid" : "Generic sin Avatar"));
        return null;
    }

    // ---------- materiales ----------
    static Material[] UpdateMaterials(Meta meta, System.Text.StringBuilder log)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
        var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(MaskTexPath);
        var mats = new Material[Variants.Length];
        for (int i = 0; i < Variants.Length; i++)
        {
            var path = Root + "/Materials/GuardafaroTripo_" + Variants[i].id + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_MainTex", albedo);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_TintMask", mask);
            ColorUtility.TryParseHtmlString(Variants[i].coat, out var coat);
            ColorUtility.TryParseHtmlString(Variants[i].hat, out var hat);
            m.SetColor("_CoatColor", coat);
            m.SetColor("_HatColor", hat);
            m.SetFloat("_CoatRef", meta.tint.coat);
            m.SetFloat("_HatRef", meta.tint.hat);
            // Mate: sin especular (como los materiales del Guardafaro de Blender) y sin emision
            m.DisableKeyword("_SPECULAR_COLOR"); m.DisableKeyword("_SPECGLOSSMAP"); m.DisableKeyword("_EMISSION");
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetColor("_SpecColor", Color.black);
            m.SetColor("_EmissionColor", Color.black);
            m.SetFloat("_Surface", 0f); m.SetFloat("_Cull", 2f); m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_ReceiveShadows", 1f);
            ApplyRubberHose(m);
            m.renderQueue = -1;
            m.enableInstancing = false;
            EditorUtility.SetDirty(m);
            mats[i] = m;
        }
        log.AppendLine("Materiales: GuardafaroTripo_P1..P4 (" + shader.name + ", contorno y sombra dura), referencias de luminancia " + meta.tint.coat.ToString("0.0000") + " / " + meta.tint.hat.ToString("0.0000"));
        return mats;
    }

    // ---------- mascara UpperBody ----------
    static AvatarMask UpdateMask(System.Text.StringBuilder log)
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, MaskPath); }
        if (Humanoid)
        {
            // Tronco (columna y pecho), cabeza, brazos y manos; fuera la raiz, las piernas y el IK de los pies
            for (var p = AvatarMaskBodyPart.Root; p < AvatarMaskBodyPart.LastBodyPart; p++)
                mask.SetHumanoidBodyPartActive(p, p == AvatarMaskBodyPart.Body || p == AvatarMaskBodyPart.Head ||
                    p == AvatarMaskBodyPart.LeftArm || p == AvatarMaskBodyPart.RightArm || p == AvatarMaskBodyPart.LeftFingers ||
                    p == AvatarMaskBodyPart.RightFingers || p == AvatarMaskBodyPart.LeftHandIK || p == AvatarMaskBodyPart.RightHandIK);
            mask.transformCount = 0;
        }
        else
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath).transform;
            var paths = fbx.GetComponentsInChildren<Transform>(true).Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
                .Select(t => AnimationUtility.CalculateTransformPath(t, fbx)).ToArray();
            mask.transformCount = paths.Length;
            for (int i = 0; i < paths.Length; i++) { mask.SetTransformPath(i, paths[i]); mask.SetTransformActive(i, paths[i].StartsWith("Model/Hips/Spine")); }
        }
        EditorUtility.SetDirty(mask);
        log.AppendLine("Mascara UpperBody: " + (Humanoid ? "Body, Head, brazos y manos (Humanoid)" : "Model/Hips/Spine y lo que cuelga"));
        return mask;
    }

    // ---------- controller ----------
    static AnimatorState Find(AnimatorStateMachine sm, string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);

    static AnimatorController UpdateController(Dictionary<string, AnimationClip> clips, AvatarMask mask, Meta meta, System.Text.StringBuilder log)
    {
        // Se rehace desde el controller del Guardafaro de Blender: mismos parametros, capas, estados y transiciones
        if (AssetDatabase.LoadAssetAtPath<Object>(ControllerPath) != null) AssetDatabase.DeleteAsset(ControllerPath);
        AssetDatabase.CopyAsset(OldController, ControllerPath);
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimationClip C(string n) => clips["Guardafaro_" + n];
        var done = new List<string>();
        foreach (var layer in ac.layers)
            foreach (var cs in layer.stateMachine.states)
            {
                if (cs.state.motion is BlendTree bt)
                {
                    var ch = bt.children;
                    for (int i = 0; i < ch.Length; i++)
                        if (ch[i].motion != null && clips.TryGetValue(ch[i].motion.name, out var clip)) ch[i].motion = clip;
                    bt.children = ch;
                    EditorUtility.SetDirty(bt);
                }
                else if (cs.state.motion != null && clips.TryGetValue(cs.state.motion.name, out var clip)) cs.state.motion = clip;
                done.Add(cs.state.name);
                EditorUtility.SetDirty(cs.state);
            }

        // Locomotion: andar a su velocidad propia (el Alma va a 1,5 m/s) y correr a 4 y 7 m/s (PlayerConfig)
        var sm = ac.layers[0].stateMachine;
        var loco = (BlendTree)Find(sm, "Locomotion").motion;
        float vw = meta.clipSpeed.Walk, vr = meta.clipSpeed.Run;
        loco.useAutomaticThresholds = false;
        loco.children = new[]
        {
            new ChildMotion { motion = C("Walk"), threshold = Mathf.Round(vw * 100f) / 100f, timeScale = 1f },
            new ChildMotion { motion = C("Run"), threshold = 4f, timeScale = 4f / vr },
            new ChildMotion { motion = C("Run"), threshold = 7f, timeScale = 7f / vr },
        };
        EditorUtility.SetDirty(loco);
        log.AppendLine("Locomotion: " + string.Join(", ", loco.children.Select(c => c.motion.name.Replace("Guardafaro_", "") + "@" + c.threshold.ToString("0.00") + "x" + c.timeScale.ToString("0.00"))) + " (andar " + vw.ToString("0.00") + " m/s, correr " + vr.ToString("0.00") + " m/s)");

        // Capa UpperBody: mascara Humanoid
        var layers = ac.layers;
        layers[1].avatarMask = mask;
        ac.layers = layers;

        // Die (Base Layer): Any State con el trigger Die; vuelve a Idle al terminar (el Alma sigue con su material)
        var die = sm.AddState("Die", new Vector3(520f, 460f, 0f));
        die.motion = C("Die"); die.writeDefaultValues = true;
        var toDie = sm.AddAnyStateTransition(die);
        toDie.duration = 0.15f; toDie.hasExitTime = false; toDie.hasFixedDuration = true; toDie.canTransitionToSelf = false;
        toDie.AddCondition(AnimatorConditionMode.If, 0, "Die");
        var back = die.AddTransition(Find(sm, "Idle"));
        back.hasExitTime = true; back.exitTime = 1f; back.duration = 0.3f; back.hasFixedDuration = true;

        // Hit (capa UpperBody): Any State con el trigger Hit; vuelve a Empty
        var up = ac.layers[1].stateMachine;
        var hit = up.AddState("Hit", new Vector3(520f, 200f, 0f));
        hit.motion = C("Hit"); hit.writeDefaultValues = true;
        var toHit = up.AddAnyStateTransition(hit);
        toHit.duration = 0.08f; toHit.hasExitTime = false; toHit.hasFixedDuration = true; toHit.canTransitionToSelf = true;
        toHit.AddCondition(AnimatorConditionMode.If, 0, "Hit");
        var hitBack = hit.AddTransition(Find(up, "Empty"));
        hitBack.hasExitTime = true; hitBack.exitTime = 0.85f; hitBack.duration = 0.15f; hitBack.hasFixedDuration = true;

        EditorUtility.SetDirty(ac);
        log.AppendLine("Controller: " + ControllerPath + " (" + string.Join(", ", done) + " + Die, Hit)");
        return ac;
    }

    // ---------- prefab base ----------
    static string UpdateBasePrefab(Meta meta, AnimatorController ac, Material mat, System.Text.StringBuilder log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var src = fbx.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        if (src.Length != 2 || src[0].name != "Guardafaro_LOD0") return "el FBX debe tener Guardafaro_LOD0 y Guardafaro_LOD1";
        var fbxModel = fbx.transform.Find("Model");
        if (fbxModel == null) return "el FBX no tiene Model";
        var avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();

        var root = PrefabUtility.LoadPrefabContents(BasePrefab);
        try
        {
            var model = root.transform.Find("Model");
            model.localPosition = fbxModel.localPosition; model.localRotation = fbxModel.localRotation; model.localScale = fbxModel.localScale;
            // El socket se conserva (mismo objeto): sale del esqueleto viejo antes de borrarlo
            var socket = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == SocketName);
            if (socket == null) socket = new GameObject(SocketName).transform;
            socket.SetParent(root.transform, false);
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(mr);
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(mf);

            // Huesos: los que no existen en el FBX se borran (Torso, Arm_*, Coat_*...); Hips se reutiliza
            var keep = new HashSet<string>(fbxModel.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (var t in model.GetComponentsInChildren<Transform>(true).Reverse().ToArray())
                if (t != null && t != model && !keep.Contains(t.name)) Object.DestroyImmediate(t.gameObject);
            var bones = new Dictionary<string, Transform>();
            CopyBones(fbxModel, model, bones);
            log.AppendLine("Huesos: " + bones.Count + " (" + string.Join(", ", bones.Keys) + ")");

            // Socket: centro del puno derecho; +Z del mango hacia el indice, +Y hacia la muneca (en la pose de reposo)
            Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);
            socket.SetParent(bones[HandBone], false);
            socket.SetPositionAndRotation(model.TransformPoint(V(meta.socket.position)),
                model.rotation * Quaternion.LookRotation(V(meta.socket.forward), V(meta.socket.up)));
            socket.localScale = Vector3.one;
            log.AppendLine("Hand_R_Socket: " + socket.localPosition.ToString("F3") + " respecto a " + HandBone + " (" + (socket.localPosition.magnitude * 100f).ToString("0.0") + " cm de la muneca)");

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
                r.localBounds = new Bounds(Vector3.zero, new Vector3(2.8f, 2.8f, 2.8f));
                r.sharedMaterials = new[] { mat };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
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
                log.AppendLine(s.name + ": " + s.sharedMesh.triangles.Length / 3 + " tris, " + s.sharedMesh.vertexCount + " vertices, " + r.bones.Length + " huesos, limites " + b0.min.ToString("F2") + " a " + b0.max.ToString("F2") + ", error de bindpose " + err.ToString("0.00000"));
                if (err > 0.001f) return "los huesos del prefab no coinciden con las bindposes de " + s.name;
            }

            var group = model.GetComponent<LODGroup>();
            if (group == null) group = model.gameObject.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(0.06f, new[] { lods[0] }), new LOD(0.002f, new[] { lods[1] }) });
            group.localReferencePoint = model.InverseTransformPoint(root.transform.TransformPoint(new Vector3(0f, 0.96f, 0f)));
            group.size = 1.92f;

            var anim = root.GetComponent<Animator>();
            anim.avatar = Humanoid ? avatar : null;
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var squashErr = AddSquash(root, log);
            if (squashErr != null) return squashErr;
            PrefabUtility.SaveAsPrefabAsset(root, BasePrefab);
            log.AppendLine("Prefab base guardado (" + root.GetComponentsInChildren<Transform>(true).Length + " transforms, Model " + model.localEulerAngles.ToString("F1") + ")");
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

    // ---------- variantes ----------
    static void UpdateVariant(string id, Material mat, System.Text.StringBuilder log)
    {
        var path = PrefabDir + "/Guardafaro_Visual_" + id + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var mods = (PrefabUtility.GetPropertyModifications(root) ?? new PropertyModification[0])
                .Where(m => m.target != null && !m.propertyPath.StartsWith("m_Materials")).ToList();
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.sharedMaterials = new[] { mat };
                mods.Add(new PropertyModification
                {
                    target = PrefabUtility.GetCorrespondingObjectFromSource(r),
                    propertyPath = "m_Materials.Array.data[0]", objectReference = mat, value = ""
                });
            }
            PrefabUtility.SetPropertyModifications(root, mods.ToArray());
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        log.AppendLine("Variante " + id + " guardada (" + mat.name + ")");
    }
}
