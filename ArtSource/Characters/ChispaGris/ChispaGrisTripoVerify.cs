// Faro a la Deriva - Chispa Gris con el perro de Tripo: verificacion y capturas (despues de ChispaGrisTripoSetup.Run).
// Ficha: docs/design/characters/Chispa Gris.md. Rubber Hose (RH-06): docs/Dirección Rubber Hose.md.
//   Run: solo lee (simula el Animator en una escena de previsualizacion que se cierra). La ultima linea es "ERRORES: n".
//     unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/ChispaGris/ChispaGrisTripoVerify.cs" --entry "ChispaGrisTripoVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   Capture: capturas de la ficha en docs/adjuntos/ (escena temporal sin guardar; al terminar reabre la escena que
//     estaba abierta, que debe estar sin cambios). Misma linea con --entry "ChispaGrisTripoVerify.Capture".
//     chispa-perro-poses.png         dia: los 9 clips en fila (de derecha a izquierda: Idle, Walk, Run, Swim, Jump,
//                                    Attack, Hit, Stunned, Die)
//     chispa-perro-ataque.png        dia: el mordisco fotograma a fotograma (anticipacion, impacto en 0,26 s, rebote)
//     chispa-perro-ojo.png           primer plano de la cabeza de dia (arriba) y de noche (abajo): contorno y ojo
//     chispa-perro-estudio.png       dia: junto al guardafaros, en grupo
//     chispa-perro-noche-estudio.png noche con niebla de escena (style.md 1.11), Chispas a 5, 12, 20 y 30 m
//     chispa-perro-noche-grises.png  la misma en grises (prueba de grises, style.md 1.10)
//     chispa-perro-silueta.png       prueba de silueta (style.md 3.1): negro sin luz, fondo #33445C, 20 m, FOV 60, 1080p
// Sustituye a ChispaGrisTripoCapture.cs (sus capturas estan aqui).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ChispaGrisTripoVerify
{
    const string Art = "Assets/_Game/Art/Characters/ChispaGris/";
    const string Fbx = Art + "ChispaGrisTripo.fbx";
    const string MatPath = Art + "Materials/Eco_ChispaGris.mat";
    const string ControllerPath = Art + "Animations/ChispaGrisTripo.controller";
    const string ShaderPath = "Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader";
    const string Visual = "Assets/_Game/Prefabs/Enemies/ChispaGris_Visual.prefab";
    const string DataPath = "Assets/_Game/Data/Enemies/ChispaGris_Data.asset";
    const string Guardafaro = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";
    public static string Out = "docs/adjuntos/";

    // GUID que no deben cambiar (ChispaGris_Data.visualPrefab y los prefabs de red anidan el visual)
    static readonly Dictionary<string, string> Guids = new Dictionary<string, string>
    {
        { Visual, "64a58c83f3f23854cbf28967854d673b" },
        { "Assets/_Game/Prefabs/Enemies/ChispaGris.prefab", "d23e8f5c59e051343b5791eb58062fca" },
        { "Assets/_Game/Prefabs/Enemies/ChispaGris_Noche.prefab", "d35c9326ca87c2f4897f867a55727514" },
        { MatPath, "f9d08f2a38bdb8f448e8292f79994e93" },
        { ControllerPath, "29694e7f3dffdee44a45eec79ecb70d0" },
    };
    // style.md 2.1: ecos pequenos 1.500 / LOD1 600 triangulos, como mucho 20 huesos
    const int Lod0Max = 1500, Lod1Max = 600, BonesMax = 20;
    static readonly string[] Bones =
    {
        "Hips", "Spine", "Chest", "Neck", "Head", "Jaw", "Front_L_Upper", "Front_L_Lower", "Front_L_Paw", "Front_R_Upper",
        "Front_R_Lower", "Front_R_Paw", "Tail1", "Tail2", "Hind_L_Thigh", "Hind_L_Shin", "Hind_L_Foot", "Hind_R_Thigh",
        "Hind_R_Shin", "Hind_R_Foot",
    };
    static readonly (string name, bool loop, float length)[] Clips =
    {
        ("Idle", true, 2f), ("Walk", true, 8 / 30f), ("Run", true, 7 / 30f), ("Swim", true, 0.6f), ("Jump", false, 22 / 30f),
        ("Attack", false, 0.5f), ("Hit", false, 0.3f), ("Stunned", true, 1f), ("Die", false, 0.8f),
    };

    static System.Text.StringBuilder sb;
    static int errors;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        errors++;
        sb.AppendLine("ERROR: " + what);
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    public static string Run()
    {
        sb = new System.Text.StringBuilder();
        errors = 0;
        foreach (var kv in Guids) Check(AssetDatabase.AssetPathToGUID(kv.Key) == kv.Value, kv.Key + ": GUID cambiado o falta");
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        CheckShader();
        CheckMaterial();
        CheckClips();
        CheckController(ac);
        CheckVisualPrefab(ac);
        CheckNetworkPrefabs();
        Simulate();
        sb.AppendLine("ERRORES: " + errors);
        return sb.ToString();
    }

    // ---------- shader compartido ----------
    static void CheckShader()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        Check(shader != null && shader.isSupported, "Eco_Niebla no soportado");
        if (shader == null) return;
        var msgs = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray();
        Check(msgs.Length == 0, "Eco_Niebla con errores: " + string.Join(" | ", msgs.Select(m => m.message + " (linea " + m.line + ")")));
        var tmp = new Material(shader);
        foreach (var p in new[] { "GhostDepth", "ForwardLit", "InkOutline", "DepthOnly", "DepthNormals" })
            Check(tmp.FindPass(p) >= 0, "Eco_Niebla sin la pasada " + p);
        Object.DestroyImmediate(tmp);

        // Los demas materiales de ecos no cambian: sin las opciones de Chispa (traslucido, normal, Rubber Hose)
        var others = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Game" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader != shader || path == MatPath) continue;
            var on = new[] { "_ECO_TRANSLUCENT", "_ECO_NORMALMAP", "_ECO_OUTLINE", "_ECO_TOON", "_ECO_EYE" }.Where(m.IsKeywordEnabled).ToArray();
            Check(on.Length == 0, m.name + " tiene activadas " + string.Join(",", on) + " (solo Chispa Gris por ahora)");
            Check(m.renderQueue <= 2500, m.name + " no es opaco (cola " + m.renderQueue + ")");
            others.Add(m.name);
        }
        sb.AppendLine("Eco_Niebla: sin errores; otros materiales sin cambios de modo: " + string.Join(", ", others));
    }

    static void CheckMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        Check(m != null && m.shader != null && m.shader.name == "FaroALaDeriva/Eco Niebla", "Eco_ChispaGris: shader");
        if (m == null) return;
        foreach (var k in new[] { "_ECO_TRANSLUCENT", "_ECO_NORMALMAP", "_ECO_OUTLINE", "_ECO_TOON", "_ECO_EYE" })
            Check(m.IsKeywordEnabled(k), "Eco_ChispaGris sin " + k);
        Check(m.renderQueue == 3000, "Eco_ChispaGris: cola " + m.renderQueue + " (traslucido = 3000)");
        Check(m.GetTexture("_BumpMap") != null, "Eco_ChispaGris sin mapa normal");
        var ink = m.GetColor("_OutlineColor");
        Check(ColorUtility.ToHtmlStringRGB(ink) == "211923", "tinta #" + ColorUtility.ToHtmlStringRGB(ink) + " (debe ser #211923)");
        Check(m.GetFloat("_OutlineWidth") > 0.002f, "contorno demasiado fino");
        var core = m.GetColor("_CoreColor");
        Color.RGBToHSV(core, out var h, out var s, out var v);
        Check(!(h * 360f >= 35f && h * 360f <= 65f), "nucleo en la banda amarilla del faro");
        Check(h * 360f < 15f || h * 360f > 340f, "el ojo no es rojo (#" + ColorUtility.ToHtmlStringRGB(core) + ")");
        Check(m.GetFloat("_CoreIntensity") >= 1.6f, "nucleo poco intenso");
        Check(m.GetFloat("_Opacity") < 1f, "no es traslucido");
        Check(!m.enableInstancing, "instancing activado (rompe el SRP Batcher con skinning)");
        sb.AppendLine("Material: traslucido " + m.GetFloat("_Opacity") + "/" + m.GetFloat("_EdgeOpacity") + ", ojo #" + ColorUtility.ToHtmlStringRGB(core) +
                      " x" + m.GetFloat("_CoreIntensity") + ", borde #" + ColorUtility.ToHtmlStringRGB(m.GetColor("_RimColor")) +
                      ", tinta #" + ColorUtility.ToHtmlStringRGB(ink) + " " + m.GetFloat("_OutlineWidth") + ", sombra dura N.L " + m.GetFloat("_ToonCut"));
    }

    // ---------- clips ----------
    static void CheckClips()
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        Check(clips.Count == Clips.Length, "deben ser " + Clips.Length + " clips y hay " + clips.Count);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DataPath);
        var so = data != null ? new SerializedObject(data) : null;
        var info = new List<string>();
        foreach (var (name, loop, length) in Clips)
        {
            if (!clips.TryGetValue("ChispaGris_" + name, out var c)) { Check(false, "falta el clip " + name); continue; }
            Check(Mathf.Abs(c.length - length) < 0.01f, name + " dura " + c.length.ToString("0.000") + " s (debe ser " + length.ToString("0.000") + ")");
            Check(c.isLooping == loop, name + ": bucle " + c.isLooping);
            Check(!c.humanMotion && c.legacy == false, name + " no es Generic");
            Check(AnimationUtility.GetAnimationEvents(c).Length == 0, name + " tiene eventos (la logica no depende de la animacion)");
            var bindings = AnimationUtility.GetCurveBindings(c);
            var paths = bindings.Select(b => b.path).Distinct().ToArray();
            var missing = bindings.Where(b => AnimationUtility.GetAnimatedObject(root, b) == null).Select(b => b.path + "." + b.propertyName).Distinct().ToArray();
            Check(missing.Length == 0, name + ": " + missing.Length + " curvas sin objeto en el prefab (" + string.Join(", ", missing.Take(4)) + ")");
            var boneNames = paths.Select(p => p.Substring(p.LastIndexOf('/') + 1)).ToArray();
            Check(Bones.All(boneNames.Contains), name + ": no anima todos los huesos (" + string.Join(",", Bones.Except(boneNames)) + ")");
            Check(bindings.All(b => b.type == typeof(Transform)), name + ": curvas que no son de Transform");
            info.Add(name + " " + c.length.ToString("0.00") + (loop ? "L" : "") + " " + bindings.Length + "c");
        }
        // Mordisco: misma duracion e impacto que la logica (EnemyData)
        if (so != null)
        {
            float impact = so.FindProperty("attackImpactTime").floatValue, dur = so.FindProperty("attackDuration").floatValue;
            Check(clips.TryGetValue("ChispaGris_Attack", out var atk) && Mathf.Abs(atk.length - dur) < 0.01f, "Attack no dura attackDuration (" + dur + " s)");
            Check(Mathf.Abs(impact - 0.26f) < 0.005f, "attackImpactTime = " + impact + " (los clips cierran la mandibula en 0,26 s)");
            Check(Mathf.Abs(so.FindProperty("deathDuration").floatValue - 0.8f) < 0.01f, "deathDuration distinto de Die (0,8 s)");
            sb.AppendLine("EnemyData: ataque " + dur + " s, impacto " + impact + " s, muerte " + so.FindProperty("deathDuration").floatValue + " s");
        }
        sb.AppendLine("Clips: " + string.Join(", ", info));
    }

    // ---------- controller ----------
    static void CheckController(AnimatorController ac)
    {
        Check(ac != null, "falta " + ControllerPath);
        if (ac == null) return;
        // los que escribe EnemyVisual (Speed, Attack, Hit, Stunned, Die) + IsGrounded estandar + Swimming opcional
        var want = new[] { "Speed:Float", "IsGrounded:Bool", "Attack:Trigger", "Hit:Trigger", "Stunned:Bool", "Die:Trigger", "Swimming:Bool" };
        var have = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        foreach (var w in want) Check(have.Contains(w), "falta el parametro " + w);
        Check(have.Length == want.Length, "parametros de mas: " + string.Join(",", have.Except(want)));
        Check(ac.parameters.First(p => p.name == "IsGrounded").defaultBool, "IsGrounded no es true por defecto");
        Check(!ac.parameters.First(p => p.name == "Swimming").defaultBool, "Swimming no es false por defecto");
        Check(ac.layers.Length == 1, "capas: " + ac.layers.Length);
        var sm = ac.layers[0].stateMachine;
        var states = sm.states.Select(s => s.state.name).ToArray();
        foreach (var s in new[] { "Idle", "Move", "Swim", "Jump", "Attack", "Hit", "Stunned", "Die" }) Check(states.Contains(s), "falta el estado " + s);
        Check(sm.defaultState != null && sm.defaultState.name == "Idle", "estado por defecto (EnemyVisual hace Play(\"Idle\"))");
        foreach (var cs in sm.states)
        {
            var motions = cs.state.motion is BlendTree bt ? bt.children.Select(c => c.motion) : new[] { cs.state.motion };
            foreach (var m in motions) Check(m != null && AssetDatabase.GetAssetPath(m) == Fbx, cs.state.name + ": clip que no viene de ChispaGrisTripo.fbx");
        }
        // sub-assets huerfanos (el Setup rehace el controller en el mismo asset)
        var subs = AssetDatabase.LoadAllAssetsAtPath(ControllerPath).Where(o => o != null && o != ac).ToArray();
        int used = sm.states.Length + 1 + sm.states.Sum(s => s.state.transitions.Length) + sm.anyStateTransitions.Length + sm.entryTransitions.Length +
                   sm.states.Count(s => s.state.motion is BlendTree);
        Check(subs.Length <= used + 2, "el controller tiene " + subs.Length + " sub-assets (esperados ~" + used + ")");
        var move = (BlendTree)sm.states.First(s => s.state.name == "Move").state.motion;
        sb.AppendLine("Controller: " + string.Join(", ", have) + " | estados " + string.Join(", ", states) + " | Move: " +
                      string.Join(", ", move.children.Select(c => c.motion.name.Replace("ChispaGris_", "") + "@" + c.threshold.ToString("0.0") + "x" + c.timeScale.ToString("0.00"))));
    }

    // ---------- prefab visual ----------
    static void CheckVisualPrefab(AnimatorController ac)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        Check(PrefabUtility.GetPrefabAssetType(go) == PrefabAssetType.Regular, "ChispaGris_Visual no es un prefab normal");
        var anim = go.GetComponent<Animator>();
        Check(anim != null && anim.runtimeAnimatorController == ac && anim.avatar == null && !anim.applyRootMotion &&
              anim.cullingMode == AnimatorCullingMode.CullUpdateTransforms, "Animator de la raiz");
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            Check(c != null && (c is Transform || c is Animator || c is SkinnedMeshRenderer || c is LODGroup),
                  "componente inesperado " + (c == null ? "(script perdido)" : c.GetType().Name + " en " + c.name));
        var ts = go.GetComponentsInChildren<Transform>(true);
        foreach (var b in Bones) Check(ts.Count(t => t.name == b) == 1, "hueso " + b);
        var anchor = ts.FirstOrDefault(t => t.name == "CoreAnchor");
        Check(anchor != null && anchor.parent != null && anchor.parent.name == "Head", "CoreAnchor bajo Head");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        Check(smrs.Length == 2, "renderers: " + smrs.Length);
        foreach (var r in smrs)
        {
            var mesh = r.sharedMesh;
            int tris = (int)(mesh.GetIndexCount(0) / 3), max = r.name.EndsWith("LOD0") ? Lod0Max : Lod1Max;
            Check(tris <= max, r.name + ": " + tris + " tris (limite " + max + ")");
            Check(r.bones.Length <= BonesMax && r.bones.All(b => b != null) && r.rootBone != null && r.rootBone.name == "Hips", r.name + ": huesos");
            Check(r.sharedMaterials.Length == 1 && r.sharedMaterial == mat, r.name + ": material");
            Check(r.shadowCastingMode == ShadowCastingMode.Off && !r.receiveShadows, r.name + ": sombras (los ecos no proyectan)");
            Check(mesh.HasVertexAttribute(VertexAttribute.Color) && mesh.HasVertexAttribute(VertexAttribute.Tangent) && mesh.HasVertexAttribute(VertexAttribute.TexCoord0),
                  r.name + ": faltan color de vertice, tangentes o UV0");
            Check(Mathf.Abs(mesh.bounds.min.y) < 0.01f && mesh.bounds.max.y < 0.7f, r.name + ": altura " + mesh.bounds.min.y.ToString("F2") + ".." + mesh.bounds.max.y.ToString("F2"));
            // ojo: R = 1 y UV0 en la esfera unidad (pupila de dibujo); cuerpo: R = 0
            var cols = mesh.colors; var uvs = mesh.uv;
            var eye = Enumerable.Range(0, mesh.vertexCount).Where(i => cols[i].r > 0.5f).ToArray();
            Check(eye.Length > 0 && eye.All(i => uvs[i].magnitude <= 1.01f) && eye.Any(i => uvs[i].magnitude > 0.9f), r.name + ": UV del ojo fuera de la esfera unidad");
            sb.AppendLine(r.name + ": " + tris + " tris, " + mesh.vertexCount + " vertices, " + r.bones.Length + " huesos, ojo " + eye.Length + " vertices");
        }
        var lod = go.GetComponentInChildren<LODGroup>(true);
        Check(lod != null && lod.lodCount == 2, "LOD Group");
        Check(go.GetComponentsInChildren<Collider>(true).Length == 0, "el visual tiene colliders");
    }

    // ---------- prefabs de red ----------
    static void CheckNetworkPrefabs()
    {
        var visual = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var animSrc = visual.GetComponent<Animator>();
        foreach (var path in new[] { "Assets/_Game/Prefabs/Enemies/ChispaGris.prefab", "Assets/_Game/Prefabs/Enemies/ChispaGris_Noche.prefab" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Check(go != null, "falta " + path);
            if (go == null) continue;
            var comps = go.GetComponents<Component>();
            Check(comps.All(c => c != null), go.name + ": script perdido");
            var names = comps.Where(c => c != null).Select(c => c.GetType().Name).ToArray();
            foreach (var n in new[] { "NetworkObject", "EnemyBrain", "EnemyVisual" }) Check(names.Contains(n), go.name + ": falta " + n);
            Check(go.GetComponentsInChildren<Collider>(true).Length > 0 || names.Any(n => n.Contains("Collider") || n.Contains("Hitbox")), go.name + ": sin collider ni hitbox");
            var nested = go.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) == visual);
            Check(nested != null, go.name + ": no anida ChispaGris_Visual");
            var ev = go.GetComponent("EnemyVisual");
            var animRef = ev != null ? new SerializedObject(ev).FindProperty("animator").objectReferenceValue as Animator : null;
            Check(animRef != null && PrefabUtility.GetCorrespondingObjectFromSource(animRef) == animSrc, go.name + ": EnemyVisual.animator no apunta al Animator del visual");
            if (nested != null)
            {
                var mods = PrefabUtility.GetPropertyModifications(nested.gameObject) ?? new PropertyModification[0];
                Check(mods.All(m => m.target != null), go.name + ": overrides huerfanos sobre el visual");
                Check(PrefabUtility.GetRemovedComponents(nested.gameObject).Count == 0 && PrefabUtility.GetAddedGameObjects(nested.gameObject).Count == 0,
                      go.name + ": componentes quitados u objetos anadidos en el visual");
            }
            var hidden = names.Where(n => n != "Transform").ToArray();
            sb.AppendLine(go.name + ": " + string.Join(", ", hidden) + "; visual anidado " + (nested != null ? nested.name : "-"));
        }
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DataPath);
        Check(data != null && new SerializedObject(data).FindProperty("visualPrefab").objectReferenceValue == visual, "ChispaGris_Data.visualPrefab");
    }

    // ---------- simulacion del Animator ----------
    static void Simulate()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var scene = EditorSceneManager.NewPreviewScene();
        var baked = new Mesh();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var ac = (AnimatorController)a.runtimeAnimatorController;
            Transform F(string n) => inst.GetComponentsInChildren<Transform>(true).First(t => t.name == n);
            var head = F("Head"); var anchor = F("CoreAnchor");
            var smr = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD0"));
            string S() => ac.layers[0].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(0).shortNameHash).state.name;
            void Step(float s) { for (int i = 0; i < Mathf.RoundToInt(s / 0.02f); i++) a.Update(0.02f); }
            void Expect(string want, string when) => Check(S() == want, when + ": estado " + S() + ", se esperaba " + want);
            float Low() { smr.BakeMesh(baked, true); var m = smr.transform.localToWorldMatrix; return baked.vertices.Min(v => m.MultiplyPoint3x4(v).y); }
            (float, float) LowRange(float secs) { float mn = 9, mx = -9; for (float t = 0; t < secs; t += .04f) { Step(.04f); var l = Low(); mn = Mathf.Min(mn, l); mx = Mathf.Max(mx, l); } return (mn, mx); }

            // como EnemyVisual.Spawned: Play("Idle") en un punto al azar
            a.Play("Idle", 0, 0.37f); a.Update(0f);
            Step(0.2f); Expect("Idle", "inicio");
            var r = LowRange(2f);
            sb.AppendLine("Idle (flota): punto mas bajo " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3") + " m");
            Check(r.Item1 > -0.02f && r.Item2 < 0.08f, "Idle: fuera de rango de flotacion");
            Check((anchor.position - head.position).magnitude < 0.2f, "CoreAnchor lejos de la cabeza");
            a.SetFloat("Speed", 2f); Step(0.4f); Expect("Move", "Speed 2");
            r = LowRange(1f); sb.AppendLine("Walk 2 m/s: punto mas bajo " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3"));
            Check(r.Item1 > -0.03f && r.Item1 < 0.03f, "Walk: patas fuera del suelo");
            a.SetFloat("Speed", 6f); Step(0.4f); Expect("Move", "Speed 6");
            r = LowRange(1f); sb.AppendLine("Run 6 m/s: punto mas bajo " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3"));
            Check(r.Item1 > -0.04f && r.Item1 < 0.05f, "Run: patas fuera del suelo");

            // Mordisco parado: anticipacion (cabeza atras) antes del impacto y estirado en el impacto (cabeza adelante)
            a.SetFloat("Speed", 0f); Step(0.5f); Expect("Idle", "Speed 0");
            a.Play("Idle", 0, 0f); a.Update(0f);
            float z0 = inst.transform.InverseTransformPoint(head.position).z;
            a.SetTrigger("Attack");
            float back = 9f, fwd = -9f, tAttack = 0f;
            for (int i = 0; i < 26; i++)
            {
                a.Update(0.02f);
                var st = a.GetCurrentAnimatorStateInfo(0);
                if (!st.IsName("Attack")) continue;
                tAttack = st.normalizedTime * 0.5f;
                float z = inst.transform.InverseTransformPoint(head.position).z - z0;
                if (tAttack < 0.2f) back = Mathf.Min(back, z); else fwd = Mathf.Max(fwd, z);
            }
            Expect("Attack", "trigger Attack");
            sb.AppendLine("Attack: cabeza " + (back * 100f).ToString("0.0") + " cm en la anticipacion, +" + (fwd * 100f).ToString("0.0") + " cm en el mordisco");
            Check(back < -0.02f, "Attack sin anticipacion (la cabeza no va atras)");
            Check(fwd > 0.04f, "Attack sin estirarse hacia delante");
            Step(0.5f); Expect("Idle", "fin del mordisco");
            a.SetFloat("Speed", 3f); Step(0.3f); a.SetTrigger("Attack"); Step(0.1f); Expect("Attack", "mordisco corriendo"); Step(0.6f); Expect("Move", "fin del mordisco corriendo");
            a.SetFloat("Speed", 0f); Step(0.4f);
            a.SetTrigger("Hit"); Step(0.06f); Expect("Hit", "Hit"); Step(0.4f); Expect("Idle", "fin de Hit");
            a.SetBool("Stunned", true); Step(0.3f); Expect("Stunned", "Stunned");
            a.SetTrigger("Attack"); Step(0.2f); Expect("Stunned", "Attack aturdido (EnemyVisual lo anula)"); a.ResetTrigger("Attack");
            a.SetBool("Stunned", false); Step(0.4f); Expect("Idle", "fin de Stunned");
            a.SetBool("Swimming", true); Step(0.3f); Expect("Swim", "Swimming"); a.SetTrigger("Attack"); Step(0.1f); Expect("Jump", "Attack nadando = salto");
            a.SetBool("Swimming", false); Step(0.9f); Expect("Idle", "fin del salto");
            a.SetTrigger("Die"); Step(0.1f); Expect("Die", "Die"); Step(1.2f); Expect("Die", "muerto (se queda en Die)");
        }
        finally { Object.DestroyImmediate(baked); EditorSceneManager.ClosePreviewScene(scene); }
    }

    // ================= capturas =================
    public static string Capture()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "La escena abierta tiene cambios sin guardar: no se captura.";
        string reopen = active.path;
        var log = new System.Text.StringBuilder();
        Directory.CreateDirectory(Out);
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.fog, RenderSettings.skybox);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            Poses(); // calentamiento: compila las variantes del shader
            log.AppendLine(Poses());
            log.AppendLine(AttackStrip());
            log.AppendLine(EyeCloseUp());
            log.AppendLine(Day());
            log.AppendLine(Night());
            log.AppendLine(Silhouette());
        }
        finally
        {
            RenderSettings.ambientMode = amb.ambientMode; RenderSettings.ambientLight = amb.ambientLight;
            RenderSettings.fog = amb.fog; RenderSettings.skybox = amb.skybox;
            if (!string.IsNullOrEmpty(reopen)) EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
        }
        return log.ToString();
    }

    static void Clear()
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(go);
    }

    static AnimationClip Clip(string name) =>
        AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().First(c => c.name == "ChispaGris_" + name);

    static GameObject Spawn(string prefab, Vector3 pos, float yaw, string clip, float t)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        if (prefab == Visual) Clip(clip).SampleAnimation(inst, t);
        else
        {
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/Guardafaro/GuardafaroTripo.fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == "Guardafaro_Idle");
            if (idle != null) idle.SampleAnimation(inst, t);
        }
        return inst;
    }

    static void Lights(bool night)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = night ? Hex("#2C3E5C") : Hex("#9FC3C9");
        var lightGo = new GameObject("Sun");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = night ? Hex("#8FA8CC") : Hex("#FFE2B8");
        light.intensity = night ? 0.7f : 1.3f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(night ? 35f : 40f, night ? 150f : 200f, 0);
    }

    static void Ground(string hex, float y = 0f)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = new Vector3(10, 1, 10);
        ground.transform.position = new Vector3(0, y, 0);
        var gm = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        gm.SetColor("_BaseColor", Hex(hex));
        ground.GetComponent<Renderer>().sharedMaterial = gm;
    }

    // Bloom (umbral 1) y tonemapping Neutral como en el juego
    static void PostFx()
    {
        var go = new GameObject("PostFx");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f); bloom.intensity.Override(0.8f); bloom.scatter.Override(0.6f);
        var tm = profile.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.Neutral);
        vol.sharedProfile = profile;
    }

    static Camera Cam(Color bg, float fov, Vector3 pos, Vector3 look, bool post)
    {
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 300f;
        camGo.transform.position = pos;
        camGo.transform.LookAt(look);
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = post;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;   // SMAA, como la camara del juego
        return cam;
    }

    static Texture2D Render(Camera cam, int w, int h)
    {
        foreach (var lg in Object.FindObjectsByType<LODGroup>()) lg.ForceLOD(0);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
        cam.targetTexture = rt;
        bool prevAsync = ShaderUtil.allowAsyncCompilation;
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
        rt.Release(); Object.DestroyImmediate(rt);
        return tex;
    }

    static void Save(Texture2D tex, string file) => File.WriteAllBytes(Out + file, tex.EncodeToPNG());

    static Texture2D Stack(Texture2D top, Texture2D bottom)
    {
        var t = new Texture2D(top.width, top.height + bottom.height, TextureFormat.RGB24, false);
        t.SetPixels(0, 0, bottom.width, bottom.height, bottom.GetPixels());
        t.SetPixels(0, bottom.height, top.width, top.height, top.GetPixels());
        t.Apply();
        Object.DestroyImmediate(top); Object.DestroyImmediate(bottom);
        return t;
    }

    static string Poses()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#C9BFA6");
        PostFx();
        var row = new (string clip, float t)[]
        {
            ("Idle", 0.5f), ("Walk", 0.07f), ("Run", 0.12f), ("Swim", 0.15f), ("Jump", 0.3f), ("Attack", 0.22f), ("Hit", 0.06f),
            ("Stunned", 0.3f), ("Die", 0.55f),
        };
        for (int i = 0; i < row.Length; i++)
            Spawn(Visual, new Vector3((i - 4) * 0.95f, 0, 0), -110f, row[i].clip, row[i].t);
        var cam = Cam(Hex("#5FB4C9"), 22f, new Vector3(0, 2.2f, 11f), new Vector3(0, 0.3f, 0), true);
        var tex = Render(cam, 1800, 500);
        Save(tex, "chispa-perro-poses.png");
        Object.DestroyImmediate(tex);
        return "chispa-perro-poses.png 1800x500 (de derecha a izquierda: " + string.Join(", ", row.Select(r => r.clip)) + ")";
    }

    // Mordisco de perfil: anticipacion (0,10 y 0,17 s), mordisco (0,22), impacto (0,26), rebote (0,33 y 0,42), fin
    static string AttackStrip()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#C9BFA6");
        PostFx();
        var ts = new[] { 0f, 0.10f, 0.17f, 0.22f, 0.26f, 0.33f, 0.42f, 0.5f };
        for (int i = 0; i < ts.Length; i++)
            Spawn(Visual, new Vector3((ts.Length - 1) * 0.42f - i * 0.84f, 0, 0), -90f, "Attack", ts[i]);
        var cam = Cam(Hex("#5FB4C9"), 16f, new Vector3(0, 0.75f, 6.2f), new Vector3(0, 0.3f, 0), true);
        var tex = Render(cam, 1800, 420);
        Save(tex, "chispa-perro-ataque.png");
        Object.DestroyImmediate(tex);
        return "chispa-perro-ataque.png 1800x420 (de izquierda a derecha: Attack en " + string.Join(", ", ts.Select(t => t.ToString("0.00"))) + " s)";
    }

    // Primer plano de la cabeza: dia (arriba) y noche con niebla (abajo); Idle y anticipacion del mordisco
    static string EyeCloseUp()
    {
        Texture2D Shot(bool night)
        {
            Clear();
            Lights(night);
            Ground(night ? "#4A5566" : "#C9BFA6");
            PostFx();
            RenderSettings.fog = night;
            if (night)
            {
                RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex("#33445C");
                RenderSettings.fogStartDistance = 15f; RenderSettings.fogEndDistance = 90f;
            }
            Spawn(Visual, new Vector3(-0.32f, 0, 0), 200f, "Idle", 0.3f);
            Spawn(Visual, new Vector3(0.36f, 0, 0.05f), 145f, "Attack", 0.17f);
            var cam = Cam(night ? Hex("#33445C") : Hex("#5FB4C9"), 30f, new Vector3(0.02f, 0.62f, -1.75f), new Vector3(0.02f, 0.38f, 0), true);
            return Render(cam, 1200, 560);
        }
        var day = Shot(false);
        var nightTex = Shot(true);
        RenderSettings.fog = false;
        var t = Stack(day, nightTex);
        Save(t, "chispa-perro-ojo.png");
        Object.DestroyImmediate(t);
        return "chispa-perro-ojo.png 1200x1120 (arriba dia, abajo noche; Idle y anticipacion del mordisco)";
    }

    static string Day()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(false);
        Ground("#E9D3A6");
        PostFx();
        Spawn(Guardafaro, new Vector3(-0.7f, 0, 0.2f), -15f, "Idle", 0.5f);
        Spawn(Visual, new Vector3(0.7f, 0, 0.9f), -70f, "Idle", 0.3f);
        Spawn(Visual, new Vector3(1.6f, 0, -0.1f), -100f, "Run", 0.05f);
        Spawn(Visual, new Vector3(0.5f, 0, -0.7f), -150f, "Attack", 0.22f);
        Spawn(Visual, new Vector3(2.4f, 0, 1.2f), -120f, "Walk", 0.1f);
        var cam = Cam(Hex("#5FB4C9"), 28f, new Vector3(0.3f, 2.0f, 7.5f), new Vector3(0.6f, 0.6f, 0), true);
        var tex = Render(cam, 1600, 900);
        Save(tex, "chispa-perro-estudio.png");
        Object.DestroyImmediate(tex);
        return "chispa-perro-estudio.png 1600x900";
    }

    static string Night()
    {
        Clear();
        Lights(true);
        Ground("#4A5566");
        PostFx();
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("#33445C");
        RenderSettings.fogStartDistance = 15f;
        RenderSettings.fogEndDistance = 90f;
        Spawn(Guardafaro, new Vector3(0, 0, 0), 180f, "Idle", 0.5f);
        Spawn(Visual, new Vector3(-1.4f, 0, -5f), 10f, "Run", 0.05f);
        Spawn(Visual, new Vector3(-0.5f, 0, -5.6f), -5f, "Idle", 0.4f);
        Spawn(Visual, new Vector3(-2.1f, 0, -6.0f), 25f, "Attack", 0.22f);
        Spawn(Visual, new Vector3(1.8f, 0, -12f), 20f, "Walk", 0.1f);
        Spawn(Visual, new Vector3(-3.5f, 0, -20f), 0f, "Idle", 0.2f);
        Spawn(Visual, new Vector3(-4.5f, 0, -20.5f), 10f, "Run", 0.1f);
        Spawn(Visual, new Vector3(3.5f, 0, -30f), -10f, "Idle", 0.5f);
        var cam = Cam(Hex("#33445C"), 50f, new Vector3(0.4f, 2.6f, 4.2f), new Vector3(0, 0.7f, -10f), true);
        var tex = Render(cam, 1600, 900);
        Save(tex, "chispa-perro-noche-estudio.png");
        var px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++) { float l = px[i].grayscale; px[i] = new Color(l, l, l, 1); }
        tex.SetPixels(px); tex.Apply();
        Save(tex, "chispa-perro-noche-grises.png");
        Object.DestroyImmediate(tex);
        RenderSettings.fog = false;
        return "chispa-perro-noche-estudio.png y chispa-perro-noche-grises.png 1600x900 (niebla lineal 15-90 m #33445C)";
    }

    static string Silhouette()
    {
        Clear();
        RenderSettings.fog = false;
        Lights(true);
        var black = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        black.SetColor("_BaseColor", Color.black);
        var row = new (string prefab, float yaw, string clip, float t)[]
        {
            (Guardafaro, 0f, "Idle", 0.5f), (Visual, 0f, "Idle", 0.3f), (Visual, -90f, "Run", 0.05f), (Visual, -90f, "Attack", 0.22f),
        };
        float[] xs = { -2.6f, -1.0f, 0.4f, 2.0f };
        for (int i = 0; i < row.Length; i++)
        {
            var inst = Spawn(row[i].prefab, new Vector3(xs[i], 0, 0), row[i].yaw + 180f, row[i].clip, row[i].t);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = black;
        }
        var cam = Cam(Hex("#33445C"), 60f, new Vector3(0, 1.0f, -20f), new Vector3(0, 1.0f, 0), false);
        int w = 1920, h = 1080;
        var full = Render(cam, w, h);
        int cw = 520, ch = 200;
        var crop = new Texture2D(cw, ch, TextureFormat.RGB24, false);
        crop.SetPixels(full.GetPixels((w - cw) / 2, h / 2 - 100, cw, ch));
        crop.Apply();
        Save(crop, "chispa-perro-silueta.png");
        Object.DestroyImmediate(full); Object.DestroyImmediate(crop);
        float pxC = 0.61f / (2f * 20f * Mathf.Tan(30f * Mathf.Deg2Rad)) * h;
        return "chispa-perro-silueta.png recorte " + cw + "x" + ch + " de 1920x1080; Chispa 0,61 m ~ " + pxC.ToString("0") + " px";
    }
}
