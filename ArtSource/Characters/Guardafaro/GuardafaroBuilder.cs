// OBSOLETO (2026-11-29): el Guardafaro usa el modelo de Tripo (GuardafaroTripoSetup.cs). Sigue respondiendo SKIP; con
// ForcePlaceholder = true pisaria el prefab del modelo de Tripo: despues habria que volver a pasar GuardafaroTripoSetup.Run.
// SUSTITUIDO (2026-11-24) por el modelo de Blender: ArtSource/Blender/Guardafaro y GuardafaroBlenderSetup.cs. Run y
// RunSwimAttack responden SKIP si existe Guardafaro.fbx, para no pisar el prefab, el controller y la mascara.
// Faro a la Deriva - F1-02. Constructor del guardafaros PLACEHOLDER (ficha: docs/design/characters/Guardafaro.md).
// Genera o actualiza en su sitio (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Characters/Guardafaro/{Meshes,Textures,Materials,Animations}
//   Assets/_Game/Prefabs/Characters/Guardafaro_Visual.prefab y sus 4 prefab variants P1..P4
// Vive fuera de Assets/ a proposito: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroBuilder.cs" --entry "GuardafaroBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Requiere el paquete com.unity.pipeline. Usar "script run", no "script eval": el archivo tiene clases y metodos auxiliares.
// Despues: ejecutar GuardafaroVerify.cs y GuardafaroCapture.cs, y revisar la consola.
// Run rehace todo y tambien llama a RunSwimAttack (nado, golpe, Hand_R_Socket). Despues de Run hay que ejecutar
// PlayerBuilder (reajusta Locomotion). Para anadir solo nado/golpe/socket sin rehacer nada: --entry "GuardafaroBuilder.RunSwimAttack".
// Cuando llegue el modelo del pack (F0-07) este script deja de usarse: se reemplaza el hijo Model a mano.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class GuardafaroBuilder
{
    const string ArtRoot = "Assets/_Game/Art/Characters/Guardafaro";
    const string MeshDir = ArtRoot + "/Meshes";
    const string TexDir = ArtRoot + "/Textures";
    const string MatDir = ArtRoot + "/Materials";
    const string AnimDir = ArtRoot + "/Animations";
    const string PrefabDir = "Assets/_Game/Prefabs/Characters";

    // Celdas de la paleta (4x4 de 16 px = 64 px)
    const int CellCoat = 0, CellHat = 1, CellPants = 2, CellLeather = 3, CellBrass = 4, CellSkin = 5;

    struct Variant { public string id; public string coat; public string hat; }
    static readonly Variant[] Variants =
    {
        new Variant { id = "P1_Rojo",    coat = "#C0392B", hat = "#7A2219" },
        new Variant { id = "P2_Verde",   coat = "#4FAE5A", hat = "#2E6B37" },
        new Variant { id = "P3_Violeta", coat = "#8E6AD6", hat = "#5A3E96" },
        new Variant { id = "P4_Hueso",   coat = "#EDE6D6", hat = "#8A7F70" },
    };
    const string Pants = "#3B3F47", Leather = "#4A3528", Brass = "#8F7650", Skin = "#C68E6A";

    const string BlenderFbx = ArtRoot + "/Guardafaro.fbx";
    // Solo para volver al placeholder a proposito (pisa prefab, controller y mascara).
    public static bool ForcePlaceholder;
    static string SkipMessage => "SKIP: existe " + BlenderFbx + " (modelo de Blender). Usa GuardafaroBlenderSetup.Run, o pon " +
                                 "GuardafaroBuilder.ForcePlaceholder = true para rehacer el placeholder.";

    public static string Run()
    {
        if (!ForcePlaceholder && File.Exists(BlenderFbx)) return SkipMessage;
        foreach (var d in new[] { ArtRoot, MeshDir, TexDir, MatDir, AnimDir, PrefabDir })
            EnsureFolder(d);

        var log = new System.Text.StringBuilder();
        var meshes = BuildMeshes();
        int tris = 0;
        foreach (var kv in meshes) tris += kv.Value.triangles.Length / 3;
        log.AppendLine("Triangulos placeholder: " + tris);

        var mats = new Dictionary<string, Material>();
        foreach (var v in Variants)
        {
            var tex = BuildPalette(v);
            mats[v.id] = BuildMaterial(v, tex);
        }

        var clips = BuildClips();
        var controller = BuildController(clips);
        AssetDatabase.SaveAssets(); // el controller debe estar en disco antes de referenciarlo en los prefabs
        AssetDatabase.Refresh();
        controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Guardafaro.controller");

        var basePath = BuildBasePrefab(meshes, mats["P1_Rojo"], controller);
        foreach (var v in Variants)
            BuildVariant(basePath, v, mats[v.id]);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        // Nado, golpe y anclaje de la mano: Run vacia el controller, asi que se vuelven a anadir
        log.Append(RunSwimAttack());
        log.AppendLine("OK");
        return log.ToString();
    }

    // ---------- Nado, golpe y anclaje de la mano (anadido tras F2-06; ver ficha, "Animaciones") ----------
    // Paso idempotente que NO rehace el resto (no toca mallas, materiales, Locomotion ni Player.prefab):
    //   clips Guardafaro_Swim / SwimIdle / Attack, mascara Guardafaro_UpperBody.mask,
    //   parametros IsSwimming / AttackSpeed, estado Swim (blend tree por Speed) en Base Layer,
    //   capa UpperBody (Empty <-> Attack), Hand_R_Socket y CharacterAnimationEvents en Guardafaro_Visual.
    // Se ejecuta solo, sin necesidad de PlayerBuilder despues:
    //   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroBuilder.cs" --entry "GuardafaroBuilder.RunSwimAttack" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
    public const string HandSocketName = "Hand_R_Socket";
    // Mano derecha: centro del puno. +Z del socket = hacia donde apunta la herramienta (agarre en el origen),
    // inclinada 30 grados hacia la mano para que el golpe llegue horizontal al impacto.
    static readonly Vector3 HandSocketPos = new Vector3(0f, -0.66f, 0.01f);
    static readonly Vector3 HandSocketEuler = new Vector3(30f, 0f, 0f);
    // Velocidad para la que se animo Swim (el blend tree escala el timeScale a PlayerConfig.swimSpeed)
    const float SwimClipSpeed = 2f;
    const string PlayerConfigPath = "Assets/_Game/Data/Player/PlayerConfig.asset";
    const string UpperBodyLayer = "UpperBody";

    public static string RunSwimAttack()
    {
        if (!ForcePlaceholder && File.Exists(BlenderFbx)) return SkipMessage;
        var log = new System.Text.StringBuilder();
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/Guardafaro.controller");
        if (ac == null) return "ABORT: falta Guardafaro.controller (ejecutar GuardafaroBuilder.Run)";
        var config = AssetDatabase.LoadAssetAtPath<FaroALaDeriva.Player.PlayerConfig>(PlayerConfigPath);
        float swimSpeed = config != null && config.swimSpeed > 0.1f ? config.swimSpeed : SwimClipSpeed;
        if (config == null) log.AppendLine("AVISO: falta PlayerConfig; Swim en " + SwimClipSpeed + " m/s");

        var clips = BuildSwimAttackClips();
        var mask = BuildUpperBodyMask();
        AddSwimState(ac, clips, swimSpeed, log);
        AddUpperBodyLayer(ac, clips["Attack"], mask, log);
        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        AddHandSocket(log);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log.AppendLine("Nado y golpe OK");
        return log.ToString();
    }

    // Curva con tangentes lineales (giros continuos de los brazos al nadar)
    static AnimationCurve Lin(params float[] tv)
    {
        var keys = new Keyframe[tv.Length / 2];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
        var c = new AnimationCurve(keys);
        for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear); }
        return c;
    }

    static void HipsPose(AnimationClip clip, AnimationCurve y, float z, AnimationCurve pitch)
    {
        clip.SetCurve(PHips, typeof(Transform), "localPosition.x", AnimationCurve.Constant(0, CurLen, 0));
        clip.SetCurve(PHips, typeof(Transform), "localPosition.y", y);
        clip.SetCurve(PHips, typeof(Transform), "localPosition.z", AnimationCurve.Constant(0, CurLen, z));
        Rot(clip, PHips, pitch, null, null);
    }

    // Altura del agua respecto a los pies al flotar: PlayerConfig.swimFloatDepth (1,3 m). Los clips colocan
    // la cadera para que hombros (pivote de los brazos) y cabeza queden por encima de esa linea.
    static Dictionary<string, AnimationClip> BuildSwimAttackClips()
    {
        var clips = new Dictionary<string, AnimationClip>();
        AnimationCurve C(float v) => AnimationCurve.Constant(0, CurLen, v);

        // Swim: crol con la cabeza fuera (estilo socorrista). Ciclo 1,1 s a 2 m/s. Cuerpo inclinado 55 grados,
        // cadera 1,11-1,14 m (hombros ~1,40 m, coronilla ~1,78 m), brazos en molinete alterno, patada de 6 tiempos.
        {
            float L = 1.1f; var c = NewClip("Swim", true, L);
            HipsPose(c, Loop(L, 1.14f, 1.11f, 1.14f, 1.11f), -0.2f, Loop(L, 55f, 52f, 55f, 52f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.x", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.y", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.z", C(1));
            // giro del cuerpo hacia el brazo que tira; la cabeza lo compensa y mira al frente
            Rot(c, PTorso, C(-5f), Loop(L, 0f, 12f, 0f, -12f), C(0));
            Rot(c, PHead, C(-45f), Loop(L, 0f, -10f, 0f, 10f), C(0));
            // brazo derecho: entra delante (-145), tira por debajo (-55), sale atras (35) y recobra por arriba (125 -> 215)
            Rot(c, PArmR, Lin(0f, -145f, 0.3f * L, -55f, 0.55f * L, 35f, 0.78f * L, 125f, L, 215f), C(0),
                Keys(0f, 10f, 0.3f * L, 6f, 0.55f * L, 12f, 0.78f * L, 35f, L, 10f));
            // brazo izquierdo: medio ciclo de desfase (mismos angulos +360 tras la vuelta)
            Rot(c, PArmL, Lin(0f, 17f, 0.05f * L, 35f, 0.28f * L, 125f, 0.5f * L, 215f, 0.8f * L, 305f, L, 377f), C(0),
                Keys(0f, -8f, 0.05f * L, -12f, 0.28f * L, -35f, 0.5f * L, -10f, 0.8f * L, -6f, L, -8f));
            Rot(c, PLegL, Loop(L, 30f, -6f, 30f, -6f, 30f, -6f), C(0), C(-4f));
            Rot(c, PLegR, Loop(L, -6f, 30f, -6f, 30f, -6f, 30f), C(0), C(4f));
            clips["Swim"] = SaveClip(c);
        }
        // SwimIdle: flotar en vertical (pedaleo). Ciclo 2,2 s. Cuerpo inclinado 15 grados, cadera 0,92-0,96 m (hombros ~1,40 m),
        // manos remando a los lados bajo la superficie, piernas en bicicleta lenta.
        {
            float L = 2.2f; var c = NewClip("SwimIdle", true, L);
            HipsPose(c, Loop(L, 0.96f, 0.92f), -0.05f, Loop(L, 15f, 12f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.x", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.y", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.z", C(1));
            Rot(c, PTorso, C(0f), Loop(L, 0f, 5f, 0f, -5f), C(0));
            Rot(c, PHead, C(-12f), Loop(L, 0f, 15f, 0f, -15f), C(0));
            Rot(c, PArmR, Loop(L, -35f, -45f, -35f, -45f), Loop(L, 20f, -20f, 20f, -20f), Loop(L, 55f, 30f, 55f, 30f));
            Rot(c, PArmL, Loop(L, -35f, -45f, -35f, -45f), Loop(L, -20f, 20f, -20f, 20f), Loop(L, -55f, -30f, -55f, -30f));
            Rot(c, PLegL, Loop(L, 30f, -5f, 30f, -5f), C(0), C(-6f));
            Rot(c, PLegR, Loop(L, -5f, 30f, -5f, 30f), C(0), C(6f));
            clips["SwimIdle"] = SaveClip(c);
        }
        // Attack: golpe de arriba abajo con la mano derecha (herramienta en Hand_R_Socket). 0,5 s, sin bucle.
        // Anticipacion 0-0,16 s (brazo arriba a la derecha, torso atras y girado), impacto en 0,225 s (45 %),
        // seguimiento hasta 0,30 s y recuperacion a la pose de reposo en 0,5 s. Solo torso, cabeza y brazos
        // (capa UpperBody con mascara): las piernas siguen con la locomocion.
        {
            float L = FaroALaDeriva.Player.PlayerAnimator.AttackClipLength;
            float hit = L * FaroALaDeriva.Player.PlayerAnimator.AttackImpactNormalizedTime;
            var c = NewClip("Attack", false, L);
            float a = 0.16f, f = 0.30f;
            Rot(c, PTorso, Keys(0f, 0f, a, -10f, hit, 20f, f, 24f, L, 0f), Keys(0f, 0f, a, 22f, hit, -15f, f, -20f, L, 0f), C(0));
            Rot(c, PHead, Keys(0f, 0f, a, 5f, hit, -10f, f, -12f, L, 0f), Keys(0f, 0f, a, -15f, hit, 10f, f, 14f, L, 0f), C(0));
            Rot(c, PArmR, Keys(0f, 0f, a, -160f, hit, -50f, f, -25f, L, 0f), C(0), Keys(0f, 6f, a, 30f, hit, -10f, f, -12f, L, 6f));
            Rot(c, PArmL, Keys(0f, 0f, a, -50f, hit, 15f, f, 20f, L, 0f), C(0), Keys(0f, -6f, a, -30f, hit, -15f, f, -12f, L, -6f));
            AnimationUtility.SetAnimationEvents(c, new[] { new AnimationEvent { time = hit, functionName = "AttackImpact" } });
            clips["Attack"] = SaveClip(c);
        }
        return clips;
    }

    // Mascara de la capa UpperBody: Torso y todo lo que cuelga de el (cabeza, sombrero, brazos, socket)
    static AvatarMask BuildUpperBodyMask()
    {
        var path = AnimDir + "/Guardafaro_UpperBody.mask";
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        if (mask == null) { mask = new AvatarMask { name = "Guardafaro_UpperBody" }; AssetDatabase.CreateAsset(mask, path); }
        string[] paths = { "", "Model", PHips, PTorso, PHead, PHead + "/Hat", PArmL, PArmR, PArmR + "/" + HandSocketName, PLegL, PLegR };
        mask.transformCount = paths.Length;
        for (int i = 0; i < paths.Length; i++)
        {
            mask.SetTransformPath(i, paths[i]);
            mask.SetTransformActive(i, paths[i].StartsWith(PTorso));
        }
        EditorUtility.SetDirty(mask);
        return mask;
    }

    static void EnsureParam(AnimatorController ac, string name, AnimatorControllerParameterType type, float defaultFloat = 0f)
    {
        var existing = ac.parameters.FirstOrDefault(p => p.name == name);
        if (existing != null && existing.type == type) return;
        if (existing != null) ac.RemoveParameter(existing);
        ac.AddParameter(new AnimatorControllerParameter { name = name, type = type, defaultFloat = defaultFloat });
    }

    static AnimatorStateTransition Trans(AnimatorState from, AnimatorState to, float dur, bool exit = false, float exitTime = 0f)
    {
        var t = from.AddTransition(to);
        t.duration = dur; t.hasExitTime = exit; t.exitTime = exitTime; t.hasFixedDuration = true;
        t.interruptionSource = TransitionInterruptionSource.None;
        return t;
    }

    // Base Layer: estado Swim (blend tree 1D por Speed: SwimIdle en 0, Swim en swimSpeed)
    static void AddSwimState(AnimatorController ac, Dictionary<string, AnimationClip> clips, float swimSpeed, System.Text.StringBuilder log)
    {
        EnsureParam(ac, "IsSwimming", AnimatorControllerParameterType.Bool);
        var sm = ac.layers[0].stateMachine;
        var old = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Swim");
        if (old != null)
        {
            foreach (var cs in sm.states)
                foreach (var t in cs.state.transitions.Where(t => t.destinationState == old).ToArray())
                    cs.state.RemoveTransition(t);
            sm.RemoveState(old);
        }
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AnimDir + "/Guardafaro.controller"))
            if (o is BlendTree bt && bt.name == "Swim") Object.DestroyImmediate(bt, true);

        var tree = new BlendTree { name = "Swim", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(tree, ac);
        tree.AddChild(clips["SwimIdle"], 0f);
        tree.AddChild(clips["Swim"], swimSpeed);
        var children = tree.children;
        children[1].timeScale = swimSpeed / SwimClipSpeed;
        tree.children = children;

        var swim = sm.AddState("Swim", new Vector3(0, 240, 0));
        swim.motion = tree;

        // Entrar al agua desde cualquier estado del suelo o del aire: la transicion va primero
        foreach (var name in new[] { "Idle", "Locomotion", "Jump", "Fall" })
        {
            var st = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
            if (st == null) { log.AppendLine("AVISO: falta el estado " + name); continue; }
            var t = Trans(st, swim, 0.3f);
            t.AddCondition(AnimatorConditionMode.If, 0, "IsSwimming");
            st.transitions = new[] { t }.Concat(st.transitions.Where(x => x != t)).ToArray();
        }
        // Salir del agua (rampa o vuelta al faro): al suelo segun la velocidad; si no hay suelo, Idle pasa a Fall
        var idle = sm.states.Select(s => s.state).First(s => s.name == "Idle");
        var loco = sm.states.Select(s => s.state).First(s => s.name == "Locomotion");
        var outIdle = Trans(swim, idle, 0.3f);
        outIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSwimming");
        outIdle.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
        var outLoco = Trans(swim, loco, 0.3f);
        outLoco.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSwimming");
        outLoco.AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        log.AppendLine($"Swim: SwimIdle@0, Swim@{swimSpeed} m/s x{children[1].timeScale:F2}");
    }

    // Capa UpperBody (Override, peso 1, mascara de torso y brazos): Empty <-> Attack
    static void AddUpperBodyLayer(AnimatorController ac, AnimationClip attackClip, AvatarMask mask, System.Text.StringBuilder log)
    {
        EnsureParam(ac, "Attack", AnimatorControllerParameterType.Trigger);
        EnsureParam(ac, "AttackSpeed", AnimatorControllerParameterType.Float, 1f);

        int idx = System.Array.FindIndex(ac.layers, l => l.name == UpperBodyLayer);
        if (idx < 0) { ac.AddLayer(UpperBodyLayer); idx = ac.layers.Length - 1; }
        var layers = ac.layers;
        layers[idx].defaultWeight = 1f;
        layers[idx].blendingMode = AnimatorLayerBlendingMode.Override;
        layers[idx].avatarMask = mask;
        layers[idx].iKPass = false;
        ac.layers = layers;

        var sm = ac.layers[idx].stateMachine;
        foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
        foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);

        // Empty: sin motion, deja pasar la Base Layer
        var empty = sm.AddState("Empty", new Vector3(300, 0, 0));
        var attack = sm.AddState("Attack", new Vector3(300, 120, 0));
        attack.motion = attackClip;
        attack.speedParameterActive = true;
        attack.speedParameter = "AttackSpeed";
        sm.defaultState = empty;

        Trans(empty, attack, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        // Otro golpe antes de terminar: reinicia el clip
        Trans(attack, attack, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        var back = Trans(attack, empty, 0.1f, true, 0.85f);
        back.interruptionSource = TransitionInterruptionSource.Source;
        log.AppendLine("Capa " + UpperBodyLayer + " (indice " + idx + "): Empty <-> Attack, impacto en " +
                       FaroALaDeriva.Player.PlayerAnimator.AttackImpactSeconds.ToString("0.000") + " s");
    }

    // Anclaje de herramientas/armas en la mano derecha y receptor de eventos en la raiz del prefab base
    // (las 4 variantes lo heredan)
    static void AddHandSocket(System.Text.StringBuilder log)
    {
        var path = PrefabDir + "/Guardafaro_Visual.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<FaroALaDeriva.Player.CharacterAnimationEvents>() == null)
                root.AddComponent<FaroALaDeriva.Player.CharacterAnimationEvents>();
            var arm = root.transform.Find("Model/Hips/Torso/Arm_R");
            if (arm == null) { log.AppendLine("AVISO: falta Arm_R en " + path); return; }
            var socket = arm.Find(HandSocketName);
            if (socket == null) socket = new GameObject(HandSocketName).transform;
            socket.SetParent(arm, false);
            socket.localPosition = HandSocketPos;
            socket.localRotation = Quaternion.Euler(HandSocketEuler);
            socket.localScale = Vector3.one;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine(HandSocketName + " en Arm_R " + HandSocketPos + " rot " + HandSocketEuler);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ---------- utilidades ----------
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    static Vector2 CellUV(int cell)
    {
        int cx = cell % 4, cy = cell / 4;
        return new Vector2((cx + 0.5f) / 4f, 1f - (cy + 0.5f) / 4f);
    }

    // ---------- mallas (sombreado plano: vertices por cara) ----------
    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<int> t = new List<int>();
        public List<Vector2> uv = new List<Vector2>();
        public void Tri(Vector3 a, Vector3 b, Vector3 c, int cell)
        {
            int i = v.Count; var u = CellUV(cell);
            v.Add(a); v.Add(b); v.Add(c); uv.Add(u); uv.Add(u); uv.Add(u);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int cell) { Tri(a, b, c, cell); Tri(a, c, d, cell); }

        // Tronco de cono (prisma de n lados), elipse con escala de profundidad
        public void Frustum(Vector3 center, float rBot, float rTop, float h, int n, int cell, float depth = 1f, bool capTop = true, bool capBot = true, float tiltZ = 0f)
        {
            var bot = new Vector3[n]; var top = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / n * Mathf.PI * 2f;
                float x = Mathf.Cos(a), z = Mathf.Sin(a) * depth;
                bot[i] = center + new Vector3(x * rBot, 0, z * rBot);
                top[i] = center + new Vector3(x * rTop + tiltZ, h, z * rTop);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Quad(bot[i], top[i], top[j], bot[j], cell);
            }
            var cTop = center + new Vector3(tiltZ, h, 0);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (capTop) Tri(cTop, top[j], top[i], cell);
                if (capBot) Tri(center, bot[i], bot[j], cell);
            }
        }

        public void Box(Vector3 c, Vector3 s, int cell)
        {
            var h = s * 0.5f;
            Vector3 p(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(p(-1, -1, 1), p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), cell);     // +Z
            Quad(p(1, -1, -1), p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), cell); // -Z
            Quad(p(1, -1, 1), p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), cell);     // +X
            Quad(p(-1, -1, -1), p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), cell); // -X
            Quad(p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), p(-1, 1, -1), cell);     // +Y
            Quad(p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), p(-1, -1, 1), cell); // -Y
        }

        // Esfera low-poly (lat x lon)
        public void Sphere(Vector3 c, float r, int lat, int lon, int cell, float sy = 1f)
        {
            Vector3 P(int i, int j)
            {
                float th = Mathf.PI * i / lat, ph = Mathf.PI * 2f * j / lon;
                return c + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r, Mathf.Cos(th) * r * sy, Mathf.Sin(th) * Mathf.Sin(ph) * r);
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    var a = P(i, j); var b = P(i + 1, j); var d = P(i, j + 1); var e = P(i + 1, j + 1);
                    if (i == 0) Tri(a, e, b, cell);
                    else if (i == lat - 1) Tri(a, d, b, cell);
                    else { Tri(a, d, e, cell); Tri(a, e, b, cell); }
                }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    // Medidas (m). Pivote de cada pieza = su articulacion.
    // Raiz a los pies. Hips en y=0.92. Torso cuelga de Hips. Hombros y=1.42, cuello y=1.48.
    const float HipY = 0.92f;

    static Dictionary<string, Mesh> BuildMeshes()
    {
        var list = new Dictionary<string, MB>();

        // Torso: abrigo largo en trapecio (local respecto a Hips)
        var torso = new MB();
        torso.Frustum(new Vector3(0, -0.60f, 0), 0.40f, 0.30f, 0.62f, 8, CellCoat, 0.85f, false, true);  // faldon (0.32 a 0.94 m)
        torso.Frustum(new Vector3(0, 0.02f, 0), 0.30f, 0.23f, 0.50f, 8, CellCoat, 0.72f, true, false);   // pecho hasta hombros (1.44 m)
        torso.Frustum(new Vector3(0, -0.02f, 0), 0.315f, 0.315f, 0.07f, 8, CellLeather, 0.84f, false, false); // cinturon
        torso.Box(new Vector3(0, 0.015f, 0.235f), new Vector3(0.08f, 0.06f, 0.03f), CellBrass);         // hebilla
        torso.Frustum(new Vector3(0, 0.50f, 0), 0.20f, 0.11f, 0.06f, 8, CellCoat, 0.8f, true, false);    // cuello del abrigo
        list["Torso"] = torso;

        // Cabeza (pivote en el cuello, y=1.52 mundo)
        var head = new MB();
        head.Frustum(new Vector3(0, 0f, 0), 0.06f, 0.06f, 0.06f, 6, CellSkin, 1f, false, false);         // cuello
        head.Sphere(new Vector3(0, 0.15f, 0), 0.13f, 5, 8, CellSkin, 1.1f);                               // cabeza
        head.Box(new Vector3(0, 0.13f, 0.125f), new Vector3(0.045f, 0.05f, 0.05f), CellSkin);            // nariz
        list["Head"] = head;

        // Sombrero de ala ancha redonda (pivote en la base de la copa)
        var hat = new MB();
        hat.Frustum(new Vector3(0, 0f, 0), 0.38f, 0.34f, 0.035f, 12, CellHat, 1f, true, true);          // ala ancha (exagerada ~25 %)
        hat.Frustum(new Vector3(0, 0.035f, 0), 0.17f, 0.16f, 0.05f, 10, CellLeather, 1f, false, false);  // cinta
        hat.Frustum(new Vector3(0, 0.085f, 0), 0.16f, 0.13f, 0.12f, 10, CellHat, 1f, true, false);       // copa redondeada
        list["Hat"] = hat;

        // Brazos (pivote en el hombro). Manga del color del abrigo, mano de piel.
        foreach (var side in new[] { "L", "R" })
        {
            var arm = new MB();
            float s = side == "L" ? -1f : 1f;
            arm.Frustum(new Vector3(0, -0.61f, 0), 0.08f, 0.095f, 0.63f, 6, CellCoat, 1f, true, true); // manga cerrada hasta el puno
            arm.Box(new Vector3(0, -0.66f, 0.01f), new Vector3(0.08f, 0.10f, 0.06f), CellSkin);         // mano
            list["Arm_" + side] = arm;
        }

        // Piernas (pivote en la cadera). Pantalon + bota.
        foreach (var side in new[] { "L", "R" })
        {
            var leg = new MB();
            leg.Frustum(new Vector3(0, -0.74f, 0), 0.075f, 0.10f, 0.74f, 6, CellPants, 1f, true, false);
            leg.Frustum(new Vector3(0, -HipY, 0.02f), 0.10f, 0.085f, 0.24f, 6, CellLeather, 1.2f, true, true); // cana de la bota
            leg.Box(new Vector3(0, -HipY + 0.045f, 0.10f), new Vector3(0.13f, 0.09f, 0.14f), CellLeather);       // puntera
            list["Leg_" + side] = leg;
        }

        var meshes = new Dictionary<string, Mesh>();
        foreach (var kv in list)
        {
            var path = MeshDir + "/Guardafaro_" + kv.Key + ".asset";
            var mesh = kv.Value.ToMesh("Guardafaro_" + kv.Key);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, path);
            meshes[kv.Key] = mesh;
        }
        return meshes;
    }

    // ---------- paleta y materiales ----------
    static Texture2D BuildPalette(Variant v)
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var cols = new Color[16];
        for (int i = 0; i < 16; i++) cols[i] = Hex("#FF00FF"); // celdas libres en magenta (detecta UV fuera de sitio)
        cols[CellCoat] = Hex(v.coat); cols[CellHat] = Hex(v.hat); cols[CellPants] = Hex(Pants);
        cols[CellLeather] = Hex(Leather); cols[CellBrass] = Hex(Brass); cols[CellSkin] = Hex(Skin);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int cx = x / 16, cy = 3 - y / 16; // fila 0 arriba
                tex.SetPixel(x, y, cols[cy * 4 + cx]);
            }
        tex.Apply();
        var path = TexDir + "/Guardafaro_Paleta_" + v.id + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = true;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.CompressedHQ; // style.md 2.3: BC7
        var ps = ti.GetPlatformTextureSettings("Standalone");
        ps.overridden = true; ps.format = TextureImporterFormat.BC7; ps.maxTextureSize = 64;
        ti.SetPlatformTextureSettings(ps);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material BuildMaterial(Variant v, Texture2D tex)
    {
        var path = MatDir + "/Guardafaro_" + v.id + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_SpecColor", new Color(0.12f, 0.12f, 0.12f, 1f));
        mat.SetFloat("_Smoothness", 0.15f);
        mat.SetFloat("_SpecularHighlights", 1f); // enum SpecularSource de URP: 0 = con especular, 1 = NoSpecular
        mat.SetTexture("_SpecGlossMap", null);
        mat.enableInstancing = false;
        // Que la GUI de URP recalcule los keywords (igual que al abrir el inspector)
        var gui = System.AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.Rendering.Universal.ShaderGUI.SimpleLitShader")).FirstOrDefault(t => t != null);
        if (gui != null) ((ShaderGUI)System.Activator.CreateInstance(gui)).ValidateMaterial(mat);
        foreach (var kw in new[] { "_SPECULAR_COLOR", "_SPECGLOSSMAP", "_GLOSSINESS_FROM_BASE_ALPHA", "_SPECULARHIGHLIGHTS_OFF" })
            mat.DisableKeyword(kw);
        // quitar keywords que el shader no declara (p. ej. _SPECULARHIGHLIGHTS_OFF)
        mat.shaderKeywords = mat.shaderKeywords.Where(k => mat.shader.keywordSpace.FindKeyword(k).isValid).ToArray();
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- animaciones (por transform) ----------
    static AnimationCurve Loop(float len, params float[] vals)
    {
        // valores repartidos en el ciclo; el ultimo repite el primero
        var keys = new Keyframe[vals.Length + 1];
        for (int i = 0; i < vals.Length; i++) keys[i] = new Keyframe(len * i / vals.Length, vals[i]);
        keys[vals.Length] = new Keyframe(len, vals[0]);
        var c = new AnimationCurve(keys);
        for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); }
        return c;
    }

    static AnimationCurve Keys(params float[] tv)
    {
        var keys = new Keyframe[tv.Length / 2];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
        var c = new AnimationCurve(keys);
        for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); }
        return c;
    }

    const string PHips = "Model/Hips", PTorso = "Model/Hips/Torso", PHead = "Model/Hips/Torso/Head",
        PArmL = "Model/Hips/Torso/Arm_L", PArmR = "Model/Hips/Torso/Arm_R", PLegL = "Model/Hips/Leg_L", PLegR = "Model/Hips/Leg_R";

    static void Rot(AnimationClip clip, string path, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.x", x ?? AnimationCurve.Constant(0, CurLen, 0));
        clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.y", y ?? AnimationCurve.Constant(0, CurLen, 0));
        clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", z ?? AnimationCurve.Constant(0, CurLen, 0));
    }

    static void HipsPos(AnimationClip clip, AnimationCurve y)
    {
        clip.SetCurve(PHips, typeof(Transform), "localPosition.x", AnimationCurve.Constant(0, CurLen, 0));
        clip.SetCurve(PHips, typeof(Transform), "localPosition.y", y);
        clip.SetCurve(PHips, typeof(Transform), "localPosition.z", AnimationCurve.Constant(0, CurLen, 0));
    }

    static float CurLen = 1f; // duracion del clip en construccion (las curvas constantes no deben alargarlo)

    static AnimationClip NewClip(string name, bool loop, float len)
    {
        CurLen = len;
        var clip = new AnimationClip { name = "Guardafaro_" + name, frameRate = 30 };
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        return clip;
    }

    static AnimationClip SaveClip(AnimationClip clip)
    {
        var path = AnimDir + "/" + clip.name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null) { EditorUtility.CopySerialized(clip, existing); return existing; }
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static Dictionary<string, AnimationClip> BuildClips()
    {
        var clips = new Dictionary<string, AnimationClip>();
        AnimationCurve C(float v) => AnimationCurve.Constant(0, CurLen, v);

        // Idle: respiracion lenta (2 s)
        {
            float L = 2f; var c = NewClip("Idle", true, L);
            HipsPos(c, Loop(L, HipY, HipY - 0.012f));
            Rot(c, PTorso, Loop(L, 0f, 2f), C(0), C(0));
            c.SetCurve(PTorso, typeof(Transform), "localScale.x", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.y", Loop(L, 1f, 1.015f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.z", C(1));
            Rot(c, PHead, Loop(L, 0f, -3f), Loop(L, 0f, 4f, 0f, -4f), C(0));
            Rot(c, PArmL, Loop(L, 0f, 3f), C(0), Loop(L, -6f, -8f));
            Rot(c, PArmR, Loop(L, 0f, 3f), C(0), Loop(L, 6f, 8f));
            Rot(c, PLegL, C(0), C(0), C(-2f));
            Rot(c, PLegR, C(0), C(0), C(2f));
            clips["Idle"] = SaveClip(c);
        }
        // Walk: ciclo 0.9 s
        {
            float L = 0.9f; var c = NewClip("Walk", true, L);
            HipsPos(c, Loop(L, HipY, HipY + 0.03f, HipY, HipY + 0.03f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.x", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.y", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.z", C(1));
            Rot(c, PTorso, C(4f), Loop(L, 5f, 0f, -5f, 0f), Loop(L, 0f, 2f, 0f, -2f));
            Rot(c, PHead, C(-3f), Loop(L, -4f, 0f, 4f, 0f), C(0));
            Rot(c, PLegL, Loop(L, 20f, 0f, -20f, 0f), C(0), C(-2f));
            Rot(c, PLegR, Loop(L, -20f, 0f, 20f, 0f), C(0), C(2f));
            Rot(c, PArmL, Loop(L, -24f, 0f, 24f, 0f), C(0), C(-6f));
            Rot(c, PArmR, Loop(L, 24f, 0f, -24f, 0f), C(0), C(6f));
            clips["Walk"] = SaveClip(c);
        }
        // Run: ciclo 0.55 s, inclinado hacia delante
        {
            float L = 0.55f; var c = NewClip("Run", true, L);
            HipsPos(c, Loop(L, HipY - 0.04f, HipY + 0.04f, HipY - 0.04f, HipY + 0.04f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.x", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.y", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.z", C(1));
            Rot(c, PTorso, C(14f), Loop(L, 9f, 0f, -9f, 0f), C(0));
            Rot(c, PHead, C(-10f), Loop(L, -6f, 0f, 6f, 0f), C(0));
            Rot(c, PLegL, Loop(L, 50f, 0f, -45f, 0f), C(0), C(-2f));
            Rot(c, PLegR, Loop(L, -45f, 0f, 50f, 0f), C(0), C(2f));
            Rot(c, PArmL, Loop(L, -50f, 0f, 45f, 0f), C(0), C(-10f));
            Rot(c, PArmR, Loop(L, 45f, 0f, -50f, 0f), C(0), C(10f));
            clips["Run"] = SaveClip(c);
        }
        // Jump: impulso y estiramiento (0.35 s, sin loop)
        {
            var c = NewClip("Jump", false, 0.35f);
            HipsPos(c, Keys(0f, HipY - 0.08f, 0.12f, HipY + 0.04f, 0.35f, HipY + 0.02f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.x", Keys(0f, 1.04f, 0.12f, 0.96f, 0.35f, 1f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.y", Keys(0f, 0.93f, 0.12f, 1.08f, 0.35f, 1.03f));
            c.SetCurve(PTorso, typeof(Transform), "localScale.z", Keys(0f, 1.04f, 0.12f, 0.96f, 0.35f, 1f));
            Rot(c, PTorso, Keys(0f, 12f, 0.12f, -4f, 0.35f, 0f), C(0), C(0));
            Rot(c, PHead, Keys(0f, 5f, 0.12f, -10f, 0.35f, -6f), C(0), C(0));
            Rot(c, PArmL, Keys(0f, 30f, 0.12f, -150f, 0.35f, -135f), C(0), Keys(0f, -8f, 0.35f, -20f));
            Rot(c, PArmR, Keys(0f, 30f, 0.12f, -150f, 0.35f, -135f), C(0), Keys(0f, 8f, 0.35f, 20f));
            Rot(c, PLegL, Keys(0f, -10f, 0.12f, 10f, 0.35f, -20f), C(0), C(-2f));
            Rot(c, PLegR, Keys(0f, -10f, 0.12f, -15f, 0.35f, 15f), C(0), C(2f));
            clips["Jump"] = SaveClip(c);
        }
        // Fall: brazos abiertos con aleteo (0.6 s, loop)
        {
            float L = 0.6f; var c = NewClip("Fall", true, L);
            HipsPos(c, C(HipY));
            c.SetCurve(PTorso, typeof(Transform), "localScale.x", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.y", C(1));
            c.SetCurve(PTorso, typeof(Transform), "localScale.z", C(1));
            Rot(c, PTorso, C(-4f), C(0), C(0));
            Rot(c, PHead, C(8f), C(0), C(0));
            Rot(c, PArmL, Loop(L, -20f, -30f), C(0), Loop(L, -70f, -85f));
            Rot(c, PArmR, Loop(L, -20f, -30f), C(0), Loop(L, 70f, 85f));
            Rot(c, PLegL, Loop(L, -25f, -15f), C(0), C(-6f));
            Rot(c, PLegR, Loop(L, 10f, 20f), C(0), C(6f));
            clips["Fall"] = SaveClip(c);
        }
        return clips;
    }

    // ---------- Animator Controller ----------
    // Velocidad para la que se animaron los clips. F1-03: ArtSource/Gameplay/Player/PlayerBuilder.cs pone los
    // umbrales a las velocidades reales (PlayerConfig: 4 y 7 m/s) y escala el timeScale; reejecútalo tras este.
    public const float WalkSpeed = 2f, RunSpeed = 5f;
    // Less 0,1 / Greater 0,0999: con Speed == 0,1 siempre hay una salida
    const float MoveEpsilon = 0.1f, MoveEpsilonHigh = 0.0999f;

    static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
    {
        var path = AnimDir + "/Guardafaro.controller";
        // Reutiliza el asset si existe (conserva el GUID que referencian los prefabs) y lo vacia
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        else
        {
            ac.parameters = new AnimatorControllerParameter[0];
            var oldSm = ac.layers[0].stateMachine;
            foreach (var st in oldSm.states.ToArray()) oldSm.RemoveState(st.state);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is BlendTree) Object.DestroyImmediate(o, true);
        }

        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter(new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        // Parametros estandar del proyecto (Attack lo usa la capa UpperBody de RunSwimAttack; Hit, Die y Stunned aun sin estados)
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Stunned", AnimatorControllerParameterType.Bool);

        var sm = ac.layers[0].stateMachine;

        var idle = sm.AddState("Idle", new Vector3(300, 0, 0));
        idle.motion = clips["Idle"];

        var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(tree, ac);
        tree.AddChild(clips["Walk"], WalkSpeed);
        tree.AddChild(clips["Run"], RunSpeed);
        var loco = sm.AddState("Locomotion", new Vector3(300, 120, 0));
        loco.motion = tree;

        var jump = sm.AddState("Jump", new Vector3(600, 0, 0));
        jump.motion = clips["Jump"];
        var fall = sm.AddState("Fall", new Vector3(600, 120, 0));
        fall.motion = clips["Fall"];

        sm.defaultState = idle;

        AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur, bool exit = false, float exitTime = 0f)
        {
            var t = from.AddTransition(to);
            t.duration = dur; t.hasExitTime = exit; t.exitTime = exitTime; t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            return t;
        }

        // Idle <-> Locomocion
        T(idle, loco, 0.15f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        T(loco, idle, 0.2f).AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");

        // Salto desde el suelo
        foreach (var s in new[] { idle, loco })
        {
            var tj = T(s, jump, 0.05f);
            tj.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            // Caer sin saltar (bordes)
            var tf = T(s, fall, 0.2f);
            tf.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        }

        // Salto -> Caida al terminar el impulso
        T(jump, fall, 0.15f, true, 0.9f);

        // Aterrizar
        var land1 = T(fall, idle, 0.1f);
        land1.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        land1.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
        var land2 = T(fall, loco, 0.1f);
        land2.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        land2.AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");

        EditorUtility.SetDirty(ac);
        return ac;
    }

    // ---------- prefabs ----------
    // Busca o crea una pieza (asi el prefab conserva sus fileID entre ejecuciones)
    static GameObject Part(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat)
    {
        var t = parent.Find(name);
        var go = t != null ? t.gameObject : new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        if (mesh != null)
        {
            var mf = go.GetComponent<MeshFilter>(); if (mf == null) mf = go.AddComponent<MeshFilter>(); // en el Editor GetComponent devuelve un null falso: no usar ??
            mf.sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>(); if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
        }
        return go;
    }

    static string BuildBasePrefab(Dictionary<string, Mesh> m, Material mat, AnimatorController ac)
    {
        var path = PrefabDir + "/Guardafaro_Visual.prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject("Guardafaro_Visual");
        var anim = root.GetComponent<Animator>(); if (anim == null) anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = ac;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        var model = Part("Model", root.transform, Vector3.zero, null, null);
        var hips = Part("Hips", model.transform, new Vector3(0, HipY, 0), null, null);
        var torso = Part("Torso", hips.transform, Vector3.zero, m["Torso"], mat);
        var head = Part("Head", torso.transform, new Vector3(0, 0.58f, 0), m["Head"], mat);
        Part("Hat", head.transform, new Vector3(0, 0.21f, 0), m["Hat"], mat);
        Part("Arm_L", torso.transform, new Vector3(-0.29f, 0.48f, 0), m["Arm_L"], mat);
        Part("Arm_R", torso.transform, new Vector3(0.29f, 0.48f, 0), m["Arm_R"], mat);
        Part("Leg_L", hips.transform, new Vector3(-0.12f, 0, 0), m["Leg_L"], mat);
        Part("Leg_R", hips.transform, new Vector3(0.12f, 0, 0), m["Leg_R"], mat);

        PrefabUtility.SaveAsPrefabAsset(root, path);
        if (exists) PrefabUtility.UnloadPrefabContents(root);
        else Object.DestroyImmediate(root);
        return path;
    }

    static void BuildVariant(string basePath, Variant v, Material mat)
    {
        var path = PrefabDir + "/Guardafaro_Visual_" + v.id + ".prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        // Si ya existe se edita en su sitio (conserva el GUID); si no, se crea desde la base
        var root = exists ? PrefabUtility.LoadPrefabContents(path)
                          : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
        root.name = "Guardafaro_Visual_" + v.id;

        // la variante solo cambia materiales: el Animator se hereda de la base
        var anim = root.GetComponent<Animator>();
        if (PrefabUtility.IsPartOfPrefabInstance(anim)) PrefabUtility.RevertObjectOverride(anim, InteractionMode.AutomatedAction);

        // Override explicito del material en cada renderer, aunque coincida con la base (P1)
        var mods = (PrefabUtility.GetPropertyModifications(root) ?? new PropertyModification[0])
            .Where(m => !m.propertyPath.StartsWith("m_Materials")).ToList();
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.sharedMaterial = mat;
            mods.Add(new PropertyModification
            {
                target = PrefabUtility.GetCorrespondingObjectFromSource(r),
                propertyPath = "m_Materials.Array.data[0]",
                objectReference = mat,
                value = ""
            });
        }
        PrefabUtility.SetPropertyModifications(root, mods.ToArray());

        PrefabUtility.SaveAsPrefabAsset(root, path);
        if (exists) PrefabUtility.UnloadPrefabContents(root);
        else Object.DestroyImmediate(root);
    }
}
