// Faro a la Deriva - F4-06. Prefabs visuales de los personajes de la Zona 2 a partir de los FBX de Blender:
//   Bebedor de Luz, Ahogado y Capitan de Niebla (ecos: shader compartido FaroALaDeriva/Eco Niebla) y el Tio (Simple Lit
//   con paleta). Fichas en docs/design/characters/. Modelos: ArtSource/Blender/<Nombre>/build_*.py (kit comun en
//   ArtSource/Blender/PersonajesZona2/z2kit.py).
// Para cada personaje:
//   1. Importacion del FBX: Generic sin Avatar, sin materiales, normales del FBX, color de vertice, clips con bucle.
//   2. Materiales en Art/Characters/<Carpeta>/Materials (los ecos copian Eco_Niebla_Base.mat; NO se toca el shader):
//        Eco_BebedorDeLuz (nucleo cian) + Bebedor_Lleno (nucleo #FFC93C, style.md 1.5), Eco_Ahogado (HDR 1,6),
//        Eco_CapitanDeNiebla (#7DFFB2) y Tio_Mineral (Simple Lit, paleta 4x4 + emision solo en los ojos, HDR 1,05).
//   3. Animator Controller en Art/Characters/<Carpeta>/Animations/<Id>.controller:
//        ecos: parametros estandar Speed, IsGrounded, Attack, Hit, Die, Stunned (igual que Trepador/Chispa Gris) y
//        estados Idle, Move (blend por Speed), Attack, Hit, Stunned, Die. Extras: Bebedor -> bool Drinking (estado Drink,
//        bucle); Ahogado -> estado Emerge por defecto (sale del agua al aparecer y pasa a Idle/Move); Capitan -> trigger
//        Summon (estado Summon).
//        Tio: triggers Bless y Angry (estados Idle, Bless, Angry).
//   4. Prefab visual = variante del FBX (se actualiza solo al reexportar): Animator con el controller, LOD Group
//      (LOD0/LOD1), materiales y limites de los SkinnedMeshRenderer. Los ecos no proyectan ni reciben sombra.
//        Ecos: Assets/_Game/Prefabs/Enemies/<Id>_Visual.prefab. Tio: Assets/_Game/Prefabs/Characters/ElTio_Visual.prefab.
// Rubber Hose (RH-06, docs/Dirección Rubber Hose.md): los materiales de eco activan ademas las opciones del shader
// compartido (sin tocarlo), con los mismos valores que Eco_ChispaGris: _ECO_TRANSLUCENT (cola Transparent, interior
// 0,8 y borde 0,95), _ECO_OUTLINE (tinta #211923), _ECO_TOON (sombra dura en N.L 0,1) y _ECO_EYE (los ojos traen UV
// de ojo de dibujo desde z2kit; el resto del nucleo queda en UV 0,5 y no se pinta). Ver RubberHose().
// Idempotente (conserva GUIDs). Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs" --entry "PersonajesZona2Setup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   (o --entry PersonajesZona2Setup.RunBebedor / RunAhogado / RunCapitan / RunTio para uno solo)
// Despues: PersonajesZona2Verify.cs y PersonajesZona2Capture.cs (misma carpeta).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class PersonajesZona2Setup
{
    public enum Kind { Eco, Tio }

    public class Def
    {
        public string Id, Folder, PrefabPath;
        public Kind Kind;
        public (string name, bool loop)[] Clips;
        public float Height;                      // altura del personaje (tamano del LOD Group)
        public float Lod0, Lod1;                  // alturas relativas de pantalla del LOD Group
        public float MoveSlow, MoveSlowTs, MoveFast, MoveFastTs;
        public System.Action<Material> EcoSetup;
        public string ArtDir => "Assets/_Game/Art/Characters/" + Folder;
        public string FbxPath => ArtDir + "/" + Id + ".fbx";
        public string ControllerPath => ArtDir + "/Animations/" + Id + ".controller";
        public string MatPath => ArtDir + "/Materials/" + (Kind == Kind.Tio ? "Tio_Mineral" : "Eco_" + Id) + ".mat";
    }

    public const string EcoShaderPath = "Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader";
    public const string EcoBaseMat = "Assets/_Game/Art/Characters/Ecos/Eco_Niebla_Base.mat";
    public const string BebedorLlenoPath = "Assets/_Game/Art/Characters/BebedorDeLuz/Materials/Bebedor_Lleno.mat";
    public const string TioPalette = "Assets/_Game/Art/Characters/ElTio/Textures/Tio_Paleta.png";
    public const string TioEmission = "Assets/_Game/Art/Characters/ElTio/Textures/Tio_Emision.png";

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    // Rubber Hose (RH-06): mismos valores que ChispaGrisTripoSetup salvo la opacidad del interior (ecos mas grandes)
    public const string InkHex = "#211923";
    public const float RhOpacity = 0.8f, RhEdgeOpacity = 0.95f, RhOutlineWidth = 0.006f, RhOutlineMaxWidth = 0.09f;
    public const float RhToonCut = 0.1f, RhToonShade = 0.35f, RhLightResponse = 0.5f;
    public static readonly Vector4 RhPupilSize = new Vector4(0.36f, 0.5f, -0.06f, 0f);

    static void RubberHose(Material m)
    {
        m.SetFloat("_Translucent", 1f); m.EnableKeyword("_ECO_TRANSLUCENT");
        m.SetFloat("_Opacity", RhOpacity);
        m.SetFloat("_EdgeOpacity", RhEdgeOpacity);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWriteFwd", 0f);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetFloat("_Outline", 1f); m.EnableKeyword("_ECO_OUTLINE");
        m.SetColor("_OutlineColor", Hex(InkHex));
        m.SetFloat("_OutlineWidth", RhOutlineWidth);
        m.SetFloat("_OutlineMaxWidth", RhOutlineMaxWidth);
        m.SetFloat("_Toon", 1f); m.EnableKeyword("_ECO_TOON");
        m.SetFloat("_ToonCut", RhToonCut);
        m.SetFloat("_ToonShade", RhToonShade);
        m.SetFloat("_LightResponse", RhLightResponse);
        m.SetFloat("_Eye", 1f); m.EnableKeyword("_ECO_EYE");
        m.SetVector("_PupilSize", RhPupilSize);
        m.SetFloat("_UseNormalMap", 0f); m.DisableKeyword("_ECO_NORMALMAP");
    }

    public static readonly Def[] Defs =
    {
        new Def
        {
            Id = "BebedorDeLuz", Folder = "BebedorDeLuz", Kind = Kind.Eco,
            PrefabPath = "Assets/_Game/Prefabs/Enemies/BebedorDeLuz_Visual.prefab",
            Clips = new[] { ("Idle", true), ("Move", true), ("Attack", false), ("Drink", true), ("Hit", false), ("Stunned", true), ("Die", false) },
            Height = 2.0f, Lod0 = 0.12f, Lod1 = 0.015f,
            MoveSlow = 0.5f, MoveSlowTs = 0.5f, MoveFast = 4f, MoveFastTs = 1.25f,
            EcoSetup = m =>
            {
                m.SetColor("_CoreColor", Hex("#8FF0F5"));
                m.SetFloat("_CoreIntensity", 1.8f);
                m.SetFloat("_FrayAmount", 0.45f);
                m.SetFloat("_WobbleAmount", 0.015f);
                m.SetFloat("_NoiseScale", 6f);
                m.SetFloat("_FresnelStrength", 0.32f);
            },
        },
        new Def
        {
            Id = "Ahogado", Folder = "Ahogado", Kind = Kind.Eco,
            PrefabPath = "Assets/_Game/Prefabs/Enemies/Ahogado_Visual.prefab",
            Clips = new[] { ("Idle", true), ("Move", true), ("Attack", false), ("Emerge", false), ("Hit", false), ("Stunned", true), ("Die", false) },
            Height = 2.3f, Lod0 = 0.12f, Lod1 = 0.015f,
            MoveSlow = 0.4f, MoveSlowTs = 0.5f, MoveFast = 2f, MoveFastTs = 1.2f,
            EcoSetup = m =>
            {
                m.SetColor("_CoreColor", Hex("#8FF0F5"));
                m.SetFloat("_CoreIntensity", 1.6f);       // style.md 1.9: el Ahogado en el minimo del rango
                m.SetFloat("_FrayAmount", 0.35f);         // macizo: se deshilacha menos que los demas
                m.SetFloat("_WobbleAmount", 0.02f);
                m.SetFloat("_NoiseScale", 5f);
                m.SetFloat("_FresnelStrength", 0.3f);
            },
        },
        new Def
        {
            Id = "CapitanDeNiebla", Folder = "CapitanDeNiebla", Kind = Kind.Eco,
            PrefabPath = "Assets/_Game/Prefabs/Enemies/CapitanDeNiebla_Visual.prefab",
            Clips = new[] { ("Idle", true), ("Move", true), ("Attack", false), ("Summon", false), ("Hit", false), ("Stunned", true), ("Die", false) },
            Height = 4.0f, Lod0 = 0.2f, Lod1 = 0.003f,
            MoveSlow = 0.5f, MoveSlowTs = 0.5f, MoveFast = 5f, MoveFastTs = 1.3f,
            EcoSetup = m =>
            {
                m.SetColor("_CoreColor", Hex("#7DFFB2"));
                m.SetFloat("_CoreIntensity", 1.9f);
                m.SetFloat("_FrayAmount", 0.55f);         // la casaca se disuelve en niebla por el bajo
                m.SetFloat("_WobbleAmount", 0.025f);
                m.SetFloat("_NoiseScale", 4f);
                m.SetFloat("_FresnelStrength", 0.3f);
            },
        },
        new Def
        {
            Id = "ElTio", Folder = "ElTio", Kind = Kind.Tio,
            PrefabPath = "Assets/_Game/Prefabs/Characters/ElTio_Visual.prefab",
            Clips = new[] { ("Idle", true), ("Bless", false), ("Angry", false) },
            Height = 1.6f, Lod0 = 0.12f, Lod1 = 0.01f,
        },
    };

    public static Def Get(string id) => Defs.First(d => d.Id == id);

    public static string Run() => string.Join("\n", Defs.Select(d => d.Id + ":\n" + Build(d)));
    public static string RunBebedor() => Build(Get("BebedorDeLuz"));
    public static string RunAhogado() => Build(Get("Ahogado"));
    public static string RunCapitan() => Build(Get("CapitanDeNiebla"));
    public static string RunTio() => Build(Get("ElTio"));

    static string Build(Def d)
    {
        var log = new System.Text.StringBuilder();
        AssetDatabase.ImportAsset(d.FbxPath, ImportAssetOptions.ForceUpdate);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(d.FbxPath) == null)
            return "ABORT: falta " + d.FbxPath + " (ejecuta el build de Blender)";
        foreach (var f in new[] { d.ArtDir + "/Materials", d.ArtDir + "/Animations", Path.GetDirectoryName(d.PrefabPath).Replace('\\', '/') })
            EnsureFolder(f);

        ConfigureImporter(d, log);
        var clips = AssetDatabase.LoadAllAssetsAtPath(d.FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name.Substring(d.Id.Length + 1));
        foreach (var (name, _) in d.Clips)
            if (!clips.ContainsKey(name)) return log + "ABORT: falta el clip " + d.Id + "_" + name + " en el FBX";

        var mats = d.Kind == Kind.Eco ? EcoMaterials(d, log) : TioMaterial(d, log);
        var ac = d.Kind == Kind.Eco ? EcoController(d, clips) : TioController(d, clips);
        AssetDatabase.SaveAssets();
        ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(d.ControllerPath);
        log.AppendLine("Controller: " + string.Join(", ", ac.parameters.Select(p => p.name + ":" + p.type)) + " | estados " +
                       string.Join(", ", ac.layers[0].stateMachine.states.Select(s => s.state.name)) +
                       " | por defecto " + ac.layers[0].stateMachine.defaultState.name);
        var err = BuildPrefab(d, mats[0], ac, clips, log);
        if (err != null) return log + "ABORT: " + err;
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // ---------- importacion ----------
    static void ConfigureImporter(Def d, System.Text.StringBuilder log)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(d.FbxPath);
        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.bakeAxisConversion = false;        // el armature de Blender ya esta en los ejes del FBX
        imp.preserveHierarchy = true;          // rutas "Model/Root/..."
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
        imp.isReadable = false;
        imp.weldVertices = true;
        imp.skinWeights = ModelImporterSkinWeights.Standard;
        imp.optimizeGameObjects = false;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        imp.importAnimation = true;
        imp.resampleCurves = true;
        imp.animationCompression = ModelImporterAnimationCompression.Optimal;
        imp.animationRotationError = 0.5f;
        imp.animationPositionError = 0.5f;
        imp.animationScaleError = 0.5f;
        imp.clipAnimations = new ModelImporterClipAnimation[0];
        imp.SaveAndReimport();

        imp = (ModelImporter)AssetImporter.GetAtPath(d.FbxPath);
        var list = new List<ModelImporterClipAnimation>();
        foreach (var take in imp.defaultClipAnimations)
        {
            var name = take.takeName.Substring(take.takeName.LastIndexOf('|') + 1);
            var def = d.Clips.FirstOrDefault(c => d.Id + "_" + c.name == name);
            if (def.name == null) { log.AppendLine("Toma ignorada: " + take.takeName); continue; }
            take.name = name;
            take.loopTime = def.loop;
            take.loopPose = false;
            take.lockRootRotation = false;
            take.lockRootHeightY = false;
            take.lockRootPositionXZ = false;
            list.Add(take);
        }
        imp.clipAnimations = list.ToArray();
        imp.SaveAndReimport();
        log.AppendLine("Importador: " + list.Count + " clips (" + string.Join(", ", list.Select(c => c.name.Substring(d.Id.Length + 1) + (c.loopTime ? " bucle" : ""))) + ")");
    }

    // ---------- materiales ----------
    static Material[] EcoMaterials(Def d, System.Text.StringBuilder log)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(EcoShaderPath);
        var baseMat = AssetDatabase.LoadAssetAtPath<Material>(EcoBaseMat);
        Material Make(string path, System.Action<Material> setup)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            if (baseMat != null) mat.CopyPropertiesFromMaterial(baseMat);
            // estados siempre en reposo en el asset (la IA los anima en una instancia temporal del material)
            mat.SetFloat("_HitFlash", 0f); mat.SetFloat("_Stunned", 0f); mat.SetFloat("_Dissolve", 0f);
            setup(mat);
            mat.enableInstancing = false;
            mat.renderQueue = -1;
            RubberHose(mat);                    // cola Transparent (3000)
            EditorUtility.SetDirty(mat);
            return mat;
        }
        var m = Make(d.MatPath, d.EcoSetup);
        var list = new List<Material> { m };
        if (d.Id == "BebedorDeLuz")
        {
            // Bebedor lleno (style.md 1.5): mismo material con el nucleo amarillo de la luz robada; se cambia el
            // material del renderer al robar combustible (sin MaterialPropertyBlock)
            list.Add(Make(BebedorLlenoPath, x => { d.EcoSetup(x); x.SetColor("_CoreColor", Hex("#FFC93C")); x.SetFloat("_CoreIntensity", 1.8f); }));
        }
        log.AppendLine("Materiales: " + string.Join(", ", list.Select(x => x.name + " nucleo #" + ColorUtility.ToHtmlStringRGB(x.GetColor("_CoreColor")) + " x" + x.GetFloat("_CoreIntensity").ToString("0.0"))));
        log.AppendLine("Rubber Hose: traslucido (" + RhOpacity + "/" + RhEdgeOpacity + ", cola 3000), contorno " + InkHex + " " + RhOutlineWidth +
                       " (max " + RhOutlineMaxWidth + "), sombra dura N.L " + RhToonCut + " (" + RhToonShade + "), ojo con pupila en cuna " + RhPupilSize);
        return list.ToArray();
    }

    static Material[] TioMaterial(Def d, System.Text.StringBuilder log)
    {
        foreach (var (path, srgb) in new[] { (TioPalette, true), (TioEmission, true) })
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = srgb;
            ti.mipmapEnabled = false;            // celdas planas: sin mezclar celdas vecinas a lo lejos
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.SaveAndReimport();
        }
        var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(d.MatPath);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, d.MatPath); }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TioPalette));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.15f);
        mat.SetColor("_SpecColor", new Color(0.12f, 0.1f, 0.09f, 1f));
        mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TioEmission));
        mat.SetColor("_EmissionColor", new Color(1.05f, 1.05f, 1.05f, 1f));   // style.md 1.9: ojos del Tio 1,0-1,1
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.enableInstancing = false;
        EditorUtility.SetDirty(mat);
        log.AppendLine("Material: " + mat.name + " (Simple Lit, paleta 4x4 sin mipmaps, emision de los ojos x1,05)");
        return new[] { mat };
    }

    // ---------- controllers ----------
    const float MoveEpsilon = 0.1f, MoveEpsilonHigh = 0.0999f;

    static AnimatorController EmptyController(string path)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ac == null) return AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.parameters = new AnimatorControllerParameter[0];
        var sm = ac.layers[0].stateMachine;
        foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
        foreach (var tr in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(tr);
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is BlendTree) Object.DestroyImmediate(o, true);
        return ac;
    }

    static AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur, bool exit = false, float exitTime = 0f)
    {
        var t = from.AddTransition(to);
        t.duration = dur; t.hasExitTime = exit; t.exitTime = exitTime; t.hasFixedDuration = true;
        t.interruptionSource = TransitionInterruptionSource.None;
        return t;
    }

    // Mismo contrato que el controller comun de los ecos (TrepadorBuilder / ChispaGrisBuilder): parametros Speed,
    // IsGrounded, Attack, Hit, Die, Stunned; prioridad Die > Hit > Stunned > Attack > locomocion; Die sin salida.
    static AnimatorController EcoController(Def d, Dictionary<string, AnimationClip> clips)
    {
        var ac = EmptyController(d.ControllerPath);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter(new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Stunned", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        var idle = sm.AddState("Idle", new Vector3(300, 0, 0)); idle.motion = clips["Idle"];
        var tree = new BlendTree { name = "Move", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(tree, ac);
        tree.AddChild(clips["Move"], d.MoveSlow);
        tree.AddChild(clips["Move"], d.MoveFast);
        var ch = tree.children;
        ch[0].timeScale = d.MoveSlowTs; ch[1].timeScale = d.MoveFastTs;
        tree.children = ch;
        var move = sm.AddState("Move", new Vector3(300, 120, 0)); move.motion = tree;
        var attack = sm.AddState("Attack", new Vector3(600, -60, 0)); attack.motion = clips["Attack"];
        var hit = sm.AddState("Hit", new Vector3(600, 60, 0)); hit.motion = clips["Hit"];
        var stunned = sm.AddState("Stunned", new Vector3(600, 180, 0)); stunned.motion = clips["Stunned"];
        var die = sm.AddState("Die", new Vector3(900, 60, 0)); die.motion = clips["Die"];
        sm.defaultState = idle;

        // Estados propios de cada eco: se comportan como Attack (salen al 90 % segun Stunned y Speed)
        var extraOneShots = new List<AnimatorState>();
        AnimatorState drink = null, emerge = null;
        if (d.Id == "BebedorDeLuz")
        {
            ac.AddParameter("Drinking", AnimatorControllerParameterType.Bool);
            drink = sm.AddState("Drink", new Vector3(0, -60, 0)); drink.motion = clips["Drink"];
        }
        if (d.Id == "Ahogado")
        {
            emerge = sm.AddState("Emerge", new Vector3(0, 60, 0)); emerge.motion = clips["Emerge"];
            sm.defaultState = emerge;      // al aparecer sale del agua; para saltarlo: Animator.Play("Idle")
            extraOneShots.Add(emerge);
        }
        if (d.Id == "CapitanDeNiebla")
        {
            ac.AddParameter("Summon", AnimatorControllerParameterType.Trigger);
            var summon = sm.AddState("Summon", new Vector3(600, -180, 0)); summon.motion = clips["Summon"];
            foreach (var s in new[] { idle, move })
                T(s, summon, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Summon");
            extraOneShots.Add(summon);
        }

        var alive = new List<AnimatorState> { idle, move, attack, hit, stunned };
        alive.AddRange(extraOneShots);
        if (drink != null) alive.Add(drink);
        // Morir: desde cualquier estado vivo (primera transicion = mas prioridad)
        foreach (var s in alive)
            T(s, die, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Die");
        // Golpe
        foreach (var s in alive.Where(s => s != hit && s != emerge))   // salir del agua no se interrumpe con un golpe
            T(s, hit, 0.03f).AddCondition(AnimatorConditionMode.If, 0, "Hit");
        // Aturdido
        foreach (var s in alive.Where(s => s != hit && s != stunned && s != emerge))
            T(s, stunned, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
        T(stunned, idle, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
        // Beber (Bebedor): mientras Drinking este activo, desde reposo, marcha o al terminar el ataque
        if (drink != null)
        {
            foreach (var s in new[] { idle, move })
                T(s, drink, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Drinking");
            var td = T(attack, drink, 0.15f, true, 0.7f);
            td.AddCondition(AnimatorConditionMode.If, 0, "Drinking");
            T(drink, idle, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Drinking");
        }
        // Ataque
        foreach (var s in new[] { idle, move })
            T(s, attack, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        // Locomocion
        T(idle, move, 0.1f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        T(move, idle, 0.15f).AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");

        // Fin de Attack, Hit y estados propios: vuelve segun Stunned y Speed
        var oneShots = new List<AnimatorState> { attack, hit };
        oneShots.AddRange(extraOneShots);
        foreach (var s in oneShots)
        {
            float exitTime = s == emerge ? 0.95f : 0.9f;
            if (s != emerge)
                T(s, stunned, 0.1f, true, exitTime).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
            var ti = T(s, idle, 0.15f, true, exitTime);
            if (s != emerge) ti.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            ti.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
            var tm = T(s, move, 0.15f, true, exitTime);
            if (s != emerge) tm.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            tm.AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    // El Tio no camina ni combate: reposo sentado y dos gestos (F4-12 los dispara al recibir ofrenda o al ser robado)
    static AnimatorController TioController(Def d, Dictionary<string, AnimationClip> clips)
    {
        var ac = EmptyController(d.ControllerPath);
        ac.AddParameter("Bless", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Angry", AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        var idle = sm.AddState("Idle", new Vector3(300, 0, 0)); idle.motion = clips["Idle"];
        var bless = sm.AddState("Bless", new Vector3(600, -60, 0)); bless.motion = clips["Bless"];
        var angry = sm.AddState("Angry", new Vector3(600, 60, 0)); angry.motion = clips["Angry"];
        sm.defaultState = idle;
        T(idle, bless, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Bless");
        T(idle, angry, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Angry");
        T(bless, angry, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Angry");
        T(bless, idle, 0.3f, true, 0.95f);
        T(angry, idle, 0.3f, true, 0.95f);
        EditorUtility.SetDirty(ac);
        return ac;
    }

    // ---------- prefab (variante del FBX) ----------
    static string BuildPrefab(Def d, Material mat, AnimatorController ac, Dictionary<string, AnimationClip> clips, System.Text.StringBuilder log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(d.FbxPath);
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(d.PrefabPath) != null;
        // La variante nueva se monta en una escena de previsualizacion: no se toca la escena abierta
        var stage = exists ? default : UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        GameObject root = exists ? PrefabUtility.LoadPrefabContents(d.PrefabPath) : (GameObject)PrefabUtility.InstantiatePrefab(fbx, stage);
        try
        {
            if (exists && PrefabUtility.GetCorrespondingObjectFromSource(root) == null)
                return d.PrefabPath + " existe y no es una variante del FBX: borralo o revisalo a mano";
            root.name = Path.GetFileNameWithoutExtension(d.PrefabPath);
            root.transform.localPosition = Vector3.zero; root.transform.localRotation = Quaternion.identity; root.transform.localScale = Vector3.one;

            var anim = root.GetComponent<Animator>();
            if (anim == null) anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ac;
            anim.avatar = null;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;   // style.md 2.3: la logica no depende de la animacion

            var smrs = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
            if (smrs.Length != 2 || !smrs[0].name.EndsWith("_LOD0") || !smrs[1].name.EndsWith("_LOD1"))
                return "el FBX debe traer " + d.Id + "_LOD0 y " + d.Id + "_LOD1";
            var rootBone = root.transform.Find("Model/Root");
            if (rootBone == null) return "falta Model/Root";
            // Limites de los renderers (relativos a Root): la malla deformada de todos los clips en 21 fases + 0,25 m por
            // lado (bamboleo del shader y lo que pase entre fases). Asi no se recorta al animar (ni al salir del agua o al morir).
            var baked = new Mesh();
            Bounds acc = default;
            bool first = true;
            foreach (var clip in clips.Values)
                for (int k = 0; k <= 20; k++)
                {
                    clip.SampleAnimation(root, clip.length * k / 20f);
                    smrs[0].BakeMesh(baked, true);
                    var toRoot = rootBone.worldToLocalMatrix * smrs[0].transform.localToWorldMatrix;
                    foreach (var v in baked.vertices)
                    {
                        var q = toRoot.MultiplyPoint3x4(v);
                        if (first) { acc = new Bounds(q, Vector3.zero); first = false; } else acc.Encapsulate(q);
                    }
                }
            Object.DestroyImmediate(baked);
            acc.Expand(0.5f);
            log.AppendLine("Limites (Root): " + acc.min.ToString("F2") + " a " + acc.max.ToString("F2"));

            // Reposo de los huesos = bindposes (despues de muestrear los clips). Ademas el FBX de Blender guarda en algunos
            // nodos el valor de las curvas que nunca pasan por 0 (antebrazos del Capitan, mandibula del Tio).
            var smr0 = smrs[0];
            foreach (var i in Enumerable.Range(0, smr0.bones.Length).OrderBy(i => Depth(smr0.bones[i])))
            {
                var m = smr0.sharedMesh.bindposes[i].inverse;
                var b = smr0.bones[i];
                var pos = smr0.transform.TransformPoint(m.GetColumn(3));
                var rotq = smr0.transform.rotation * m.rotation;
                b.SetPositionAndRotation(pos, rotq);
                b.localScale = Vector3.one;
            }
            log.AppendLine("Reposo de los " + smr0.bones.Length + " huesos tomado de las bindposes");
            foreach (var r in smrs)
            {
                r.sharedMaterials = new[] { mat };
                r.rootBone = rootBone;
                r.localBounds = acc;
                r.updateWhenOffscreen = false;
                r.skinnedMotionVectors = false;
                r.quality = SkinQuality.Bone4;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                if (d.Kind == Kind.Eco)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // los ecos son niebla
                    r.receiveShadows = false;
                    r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                }
                else
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                    r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                }
                log.AppendLine(r.name + ": " + r.sharedMesh.triangles.Length / 3 + " tris, " + r.sharedMesh.vertexCount + " vertices, " +
                               r.bones.Length + " huesos, color de vertice " + r.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color));
            }
            var group = root.GetComponent<LODGroup>();
            if (group == null) group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(d.Lod0, new Renderer[] { smrs[0] }), new LOD(d.Lod1, new Renderer[] { smrs[1] }) });
            group.localReferencePoint = new Vector3(0f, d.Height * 0.5f, 0f);
            group.size = d.Height;

            PrefabUtility.SaveAsPrefabAsset(root, d.PrefabPath);
            log.AppendLine("Prefab: " + d.PrefabPath + " (variante de " + Path.GetFileName(d.FbxPath) + ", " +
                           root.GetComponentsInChildren<Transform>(true).Length + " transforms)");
            return null;
        }
        finally
        {
            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else { Object.DestroyImmediate(root); UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage); }
        }
    }

    static int Depth(Transform t) { int d = 0; for (; t != null; t = t.parent) d++; return d; }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
