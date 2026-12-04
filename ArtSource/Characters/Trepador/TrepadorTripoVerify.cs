// Faro a la Deriva - Trepador con la arana de Tripo (RH-06): verificacion (despues de TrepadorTripoSetup.Run).
// Ficha: docs/design/characters/Trepador.md. Rubber Hose: docs/Dirección Rubber Hose.md.
// Solo lee (simula el Animator en una escena de previsualizacion que se cierra). La ultima linea es "ERRORES: n".
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Trepador/TrepadorTripoVerify.cs" --entry "TrepadorTripoVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Comprueba: GUID y fileID del contrato (prefab visual, prefab de red, material, Trepador_Data), shader y material
// (keywords Rubber Hose, cola, tinta, nucleo cian), clips (6, duraciones, bucles, sin eventos, todas las curvas
// resuelven en el prefab), controller (parametros que usa EnemyVisual, estados, Move con multiplicador Speed),
// prefab (componentes, 40 huesos, CoreAnchor, LOD, triangulos, caras hacia fuera, limites) y la simulacion: patas en el
// suelo, sin patinar a 1,5 y 2,5 m/s (velocidad del apoyo = Speed), anticipacion e impacto del ataque en 0,32 s.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class TrepadorTripoVerify
{
    const string Art = "Assets/_Game/Art/Characters/Trepador/";
    const string Fbx = Art + "TrepadorTripo.fbx";
    const string MatPath = Art + "Materials/Eco_Trepador.mat";
    const string ControllerPath = Art + "Animations/TrepadorTripo.controller";
    const string ShaderPath = "Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader";
    const string Visual = "Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab";
    const string Network = "Assets/_Game/Prefabs/Enemies/Trepador.prefab";
    const string DataPath = "Assets/_Game/Data/Enemies/Trepador_Data.asset";
    const string JsonPath = "ArtSource/Blender/Trepador_Tripo/trepador_tripo.json";

    static readonly Dictionary<string, string> Guids = new Dictionary<string, string>
    {
        { Visual, "0212967784fa1484693b3ff783d2c87d" },
        { Network, "d7ece19ff2063c142890c55e77cb9ded" },
        { MatPath, "815219db7aeda634da4aea30feec7cfb" },
    };
    // fileID que referencian Trepador.prefab y Trepador_Data (raiz, su Transform, su Animator y Model)
    static readonly (string what, long id)[] FileIds =
    {
        ("raiz", 4491600409243230564), ("Transform de la raiz", 135325826964473255), ("Animator", 8183186395753509372),
        ("Model", 319931135674495823),
    };
    // style.md 2.1, ecos medianos: 3.000 / 1.200 (limite); objetivo de RH-06 ~1.500 / ~600; huesos <= 30 (objetivo)
    const int Lod0Max = 3000, Lod1Max = 1200, Lod0Goal = 1500, Lod1Goal = 600, BonesGoal = 30;
    static readonly (string name, bool loop, float length)[] Clips = TrepadorTripoSetup_Clips();

    static (string, bool, float)[] TrepadorTripoSetup_Clips() => new[]
    {
        ("Idle", true, 1.6f), ("Move", true, 26 / 30f), ("Attack", false, 0.6f), ("Hit", false, 0.35f),
        ("Stunned", true, 1.2f), ("Die", false, 1f),
    };

    static System.Text.StringBuilder sb;
    static int errors;
    static string json;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        errors++;
        sb.AppendLine("ERROR: " + what);
    }

    static string[] JsonStrings(string key)
    {
        var m = System.Text.RegularExpressions.Regex.Match(json, "\"" + key + @"""\s*:\s*\[([^\]]*)\]");
        return m.Groups[1].Value.Split(',').Select(s => s.Trim().Trim('"')).Where(s => s.Length > 0).ToArray();
    }

    static float[] JsonVec(string section, string key)
    {
        int i = json.IndexOf("\"" + section + "\"");
        var sec = json.Substring(i);
        var m = System.Text.RegularExpressions.Regex.Match(sec, "\"" + key + @"""\s*:\s*\[([^\]]*)\]");
        return m.Groups[1].Value.Split(',').Select(x => float.Parse(x.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    }

    static float JsonNum(string key)
    {
        var m = System.Text.RegularExpressions.Regex.Match(json, "\"" + key + @"""\s*:\s*(-?[0-9.eE+-]+)");
        return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string Run()
    {
        sb = new System.Text.StringBuilder();
        errors = 0;
        json = File.Exists(JsonPath) ? File.ReadAllText(JsonPath) : "";
        Check(json.Length > 0, "falta " + JsonPath);
        foreach (var kv in Guids) Check(AssetDatabase.AssetPathToGUID(kv.Key) == kv.Value, kv.Key + ": GUID cambiado o falta");
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var ids = new Dictionary<string, Object>
        {
            { "raiz", go }, { "Transform de la raiz", go.transform }, { "Animator", go.GetComponent<Animator>() },
            { "Model", go.transform.Find("Model") },
        };
        foreach (var (what, id) in FileIds)
        {
            var o = ids[what];
            Check(o != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string _, out long lid) && lid == id, "fileID de " + what + " cambiado");
        }
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        CheckShader();
        CheckMaterial();
        CheckClips();
        CheckController(ac);
        CheckVisualPrefab(ac);
        CheckNetworkPrefab();
        Simulate();
        sb.AppendLine("ERRORES: " + errors);
        return sb.ToString();
    }

    // ---------- shader y material ----------
    static void CheckShader()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        Check(shader != null && shader.isSupported, "Eco_Niebla no soportado");
        if (shader == null) return;
        var msgs = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray();
        Check(msgs.Length == 0, "Eco_Niebla con errores: " + string.Join(" | ", msgs.Select(m => m.message + " (linea " + m.line + ")")));
        var tmp = new Material(shader);
        foreach (var p in new[] { "GhostDepth", "ForwardLit", "InkOutline", "DepthOnly" })
            Check(tmp.FindPass(p) >= 0, "Eco_Niebla sin la pasada " + p);
        Object.DestroyImmediate(tmp);
    }

    static void CheckMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        Check(m != null && m.shader != null && m.shader.name == "FaroALaDeriva/Eco Niebla", "Eco_Trepador: shader");
        if (m == null) return;
        foreach (var k in new[] { "_ECO_TRANSLUCENT", "_ECO_NORMALMAP", "_ECO_OUTLINE", "_ECO_TOON", "_ECO_EYE" })
            Check(m.IsKeywordEnabled(k), "Eco_Trepador sin " + k);
        Check(m.renderQueue == 3000, "Eco_Trepador: cola " + m.renderQueue + " (traslucido = 3000)");
        Check(m.GetTexture("_BumpMap") != null && AssetDatabase.GetAssetPath(m.GetTexture("_BumpMap")).EndsWith("TrepadorTripo_Normal.png"), "Eco_Trepador sin su mapa normal");
        var ink = ColorUtility.ToHtmlStringRGB(m.GetColor("_OutlineColor"));
        Check(ink == "211923", "tinta #" + ink + " (debe ser #211923)");
        Check(m.GetFloat("_OutlineWidth") > 0.002f, "contorno demasiado fino");
        Check(m.GetFloat("_ToonShade") < 1f, "sombra dura sin efecto");
        var core = m.GetColor("_CoreColor");
        Check(ColorUtility.ToHtmlStringRGB(core) == "8FF0F5", "nucleo #" + ColorUtility.ToHtmlStringRGB(core) + " (cian de la Bruma #8FF0F5, style.md 1.5)");
        Check(m.GetFloat("_CoreIntensity") >= 1.6f && m.GetFloat("_CoreIntensity") <= 2f, "nucleo fuera de HDR 1,6-2,0");
        Check(m.GetFloat("_Opacity") < 1f, "no es traslucido");
        Check(m.GetColor("_BodyColor") != Color.white && ColorUtility.ToHtmlStringRGB(m.GetColor("_BodyColor")) == "161C28", "cuerpo distinto de #161C28");
        Check(!m.enableInstancing, "instancing activado (rompe el SRP Batcher con skinning)");
        sb.AppendLine("Material: traslucido " + m.GetFloat("_Opacity") + "/" + m.GetFloat("_EdgeOpacity") + ", ojos #" + ColorUtility.ToHtmlStringRGB(core) +
                      " x" + m.GetFloat("_CoreIntensity") + ", tinta #" + ink + " " + m.GetFloat("_OutlineWidth") + ", sombra dura N.L " + m.GetFloat("_ToonCut") +
                      ", keywords " + string.Join(" ", m.shaderKeywords));
    }

    // ---------- clips ----------
    static void CheckClips()
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        Check(clips.Count == Clips.Length, "deben ser " + Clips.Length + " clips y hay " + clips.Count);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var bones = JsonStrings("bones");
        var info = new List<string>();
        foreach (var (name, loop, length) in Clips)
        {
            if (!clips.TryGetValue("Trepador_" + name, out var c)) { Check(false, "falta el clip " + name); continue; }
            Check(Mathf.Abs(c.length - length) < 0.005f, name + " dura " + c.length.ToString("0.000") + " s (debe ser " + length.ToString("0.000") + ")");
            Check(c.isLooping == loop, name + ": bucle " + c.isLooping);
            Check(!c.humanMotion && !c.legacy, name + " no es Generic");
            Check(AnimationUtility.GetAnimationEvents(c).Length == 0, name + " tiene eventos (la logica no depende de la animacion)");
            var bindings = AnimationUtility.GetCurveBindings(c);
            var missing = bindings.Where(b => AnimationUtility.GetAnimatedObject(root, b) == null).Select(b => b.path + "." + b.propertyName).Distinct().ToArray();
            Check(missing.Length == 0, name + ": " + missing.Length + " curvas sin objeto en el prefab (" + string.Join(", ", missing.Take(4)) + ")");
            var animated = bindings.Select(b => b.path.Substring(b.path.LastIndexOf('/') + 1)).Distinct().ToArray();
            var notAnimated = bones.Except(animated).ToArray();
            Check(notAnimated.Length == 0, name + ": huesos sin curvas (" + string.Join(",", notAnimated.Take(5)) + ")");
            Check(bindings.All(b => b.type == typeof(Transform)), name + ": curvas que no son de Transform");
            info.Add(name + " " + c.length.ToString("0.000") + (loop ? "L" : ""));
        }
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DataPath);
        if (data != null)
        {
            var so = new SerializedObject(data);
            float impact = so.FindProperty("attackImpactTime").floatValue, dur = so.FindProperty("attackDuration").floatValue, death = so.FindProperty("deathDuration").floatValue;
            Check(Mathf.Abs(dur - 0.6f) < 0.01f, "attackDuration = " + dur + " (Attack dura 0,6 s)");
            Check(Mathf.Abs(impact - JsonNum("attackImpact")) < 0.005f, "attackImpactTime = " + impact + " (el clip golpea en " + JsonNum("attackImpact") + " s)");
            Check(Mathf.Abs(death - 1f) < 0.01f, "deathDuration = " + death + " (Die dura 1 s)");
            sb.AppendLine("Trepador_Data: ataque " + dur + " s, impacto " + impact + " s, muerte " + death + " s; patrulla " +
                          so.FindProperty("patrolSpeed").floatValue + ", persecucion " + so.FindProperty("chaseSpeed").floatValue + ", trepar " +
                          so.FindProperty("climbSpeed").floatValue + " m/s");
        }
        sb.AppendLine("Clips: " + string.Join(", ", info));
    }

    // ---------- controller ----------
    static void CheckController(AnimatorController ac)
    {
        Check(ac != null, "falta " + ControllerPath);
        if (ac == null) return;
        // los que escribe EnemyVisual (Speed, Attack, Hit, Stunned, Die) + IsGrounded estandar; los mismos que el placeholder
        var want = new[] { "Speed:Float", "IsGrounded:Bool", "Attack:Trigger", "Hit:Trigger", "Stunned:Bool", "Die:Trigger" };
        var have = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        foreach (var w in want) Check(have.Contains(w), "falta el parametro " + w);
        Check(have.Length == want.Length, "parametros de mas: " + string.Join(",", have.Except(want)));
        var old = AssetDatabase.LoadAssetAtPath<AnimatorController>(Art + "Animations/Trepador.controller");
        if (old != null) Check(old.parameters.All(p => have.Contains(p.name + ":" + p.type)), "faltan parametros del controller del placeholder");
        Check(ac.layers.Length == 1, "capas: " + ac.layers.Length);
        var sm = ac.layers[0].stateMachine;
        var states = sm.states.Select(s => s.state.name).ToArray();
        foreach (var s in new[] { "Idle", "Move", "Attack", "Hit", "Stunned", "Die" }) Check(states.Contains(s), "falta el estado " + s);
        Check(states.Length == 6, "estados de mas: " + string.Join(",", states));
        Check(sm.defaultState != null && sm.defaultState.name == "Idle", "estado por defecto (EnemyVisual hace Play(\"Idle\"))");
        foreach (var cs in sm.states)
            Check(cs.state.motion is AnimationClip && AssetDatabase.GetAssetPath(cs.state.motion) == Fbx && cs.state.motion.name == "Trepador_" + cs.state.name,
                  cs.state.name + ": clip que no viene de TrepadorTripo.fbx");
        var move = sm.states.First(s => s.state.name == "Move").state;
        float v = JsonNum("Move");
        Check(move.speedParameterActive && move.speedParameter == "Speed" && Mathf.Abs(move.speed - 1f / v) < 0.001f,
              "Move: la velocidad de reproduccion no es Speed / " + v.ToString("0.000"));
        var subs = AssetDatabase.LoadAllAssetsAtPath(ControllerPath).Where(o => o != null && o != ac).ToArray();
        int used = sm.states.Length + 1 + sm.states.Sum(s => s.state.transitions.Length) + sm.anyStateTransitions.Length + sm.entryTransitions.Length;
        Check(subs.Length <= used + 2, "el controller tiene " + subs.Length + " sub-assets (esperados ~" + used + ")");
        sb.AppendLine("Controller: " + string.Join(", ", have) + " | estados " + string.Join(", ", states) + " | Move a Speed x " + move.speed.ToString("0.000") +
                      " (clip a " + v.ToString("0.000") + " m/s)");
    }

    // ---------- prefab visual ----------
    static double SignedVolume(Mesh m)
    {
        var v = m.vertices; var t = m.triangles; double vol = 0;
        for (int i = 0; i < t.Length; i += 3) vol += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6.0;
        return vol;
    }

    static void CheckVisualPrefab(AnimatorController ac)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        Check(PrefabUtility.GetPrefabAssetType(go) == PrefabAssetType.Regular, "Trepador_Visual no es un prefab normal");
        var anim = go.GetComponent<Animator>();
        Check(anim != null && anim.runtimeAnimatorController == ac && anim.avatar == null && !anim.applyRootMotion &&
              anim.cullingMode == AnimatorCullingMode.CullUpdateTransforms, "Animator de la raiz");
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            Check(c != null && (c is Transform || c is Animator || c is SkinnedMeshRenderer || c is LODGroup),
                  "componente inesperado " + (c == null ? "(script perdido)" : c.GetType().Name + " en " + c.name));
        var ts = go.GetComponentsInChildren<Transform>(true);
        var bones = JsonStrings("bones");
        Check(bones.Length == 40, "el json dice " + bones.Length + " huesos (34 de Tripo + 6)");
        foreach (var b in bones) Check(ts.Count(t => t.name == b) == 1, "hueso " + b);
        Check(bones.Count(b => b.StartsWith("tripo_") || b.StartsWith("bone_")) == 34, "no estan los 34 huesos de Tripo");
        foreach (var old in new[] { "Root", "Body", "Legs_A", "Legs_B" }) Check(ts.All(t => t.name != old), "queda la pieza del placeholder " + old);
        var anchor = ts.FirstOrDefault(t => t.name == "CoreAnchor");
        Check(anchor != null && anchor.parent != null && anchor.parent.name == "tripo_Root", "CoreAnchor bajo tripo_Root");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        Check(smrs.Length == 2, "renderers: " + smrs.Length);
        foreach (var r in smrs)
        {
            var mesh = r.sharedMesh;
            bool l0 = r.name.EndsWith("LOD0");
            int tris = (int)(mesh.GetIndexCount(0) / 3), max = l0 ? Lod0Max : Lod1Max, goal = l0 ? Lod0Goal : Lod1Goal;
            Check(tris <= max, r.name + ": " + tris + " tris (limite " + max + ")");
            Check(tris <= goal * 1.05f, r.name + ": " + tris + " tris (objetivo ~" + goal + ")");
            Check(r.bones.Length == bones.Length && r.bones.All(b => b != null) && r.rootBone != null && r.rootBone.name == "tripo_Root", r.name + ": huesos");
            Check(r.sharedMaterials.Length == 1 && r.sharedMaterial == mat, r.name + ": material");
            Check(r.shadowCastingMode == ShadowCastingMode.Off && !r.receiveShadows, r.name + ": sombras (los ecos no proyectan)");
            Check(mesh.HasVertexAttribute(VertexAttribute.Color) && mesh.HasVertexAttribute(VertexAttribute.Tangent) && mesh.HasVertexAttribute(VertexAttribute.TexCoord0),
                  r.name + ": faltan color de vertice, tangentes o UV0");
            var b = mesh.bounds;
            Check(b.min.y > -0.01f && b.max.y < 0.8f && b.size.x < 1.5f && b.size.z < 1.45f && b.size.x > 1.2f, r.name + ": limites " + b.min.ToString("F2") + " a " + b.max.ToString("F2"));
            double vol = SignedVolume(mesh);
            Check(vol > 0.0, r.name + ": malla del reves (volumen con signo " + vol.ToString("0.0000") + ")");
            // ojos: R = 1 y UV0 en la esfera unidad (pupila de dibujo); cuerpo: R = 0
            var cols = mesh.colors; var uvs = mesh.uv;
            var eye = Enumerable.Range(0, mesh.vertexCount).Where(i => cols[i].r > 0.5f).ToArray();
            Check(eye.Length > 0 && eye.All(i => uvs[i].magnitude <= 1.01f) && eye.Any(i => uvs[i].magnitude > 0.9f), r.name + ": UV de los ojos fuera de la esfera unidad");
            var bw = mesh.GetAllBoneWeights();
            var used = new HashSet<int>(); foreach (var w in bw) used.Add(w.boneIndex);
            sb.AppendLine(r.name + ": " + tris + " tris, " + mesh.vertexCount + " vertices, " + r.bones.Length + " huesos (" + used.Count + " con peso), ojos " + eye.Length +
                          " vertices, volumen " + vol.ToString("0.000") + " m3, limites " + b.min.ToString("F2") + " a " + b.max.ToString("F2"));
        }
        if (bones.Length > BonesGoal)
            sb.AppendLine("AVISO: " + bones.Length + " huesos (objetivo de style.md 2.1 para ecos medianos: <= " + BonesGoal + "): los 34 del rig de Tripo, que hay que conservar, mas 6 de las dos patas que el auto-rig dejo sin cadena");
        var lod = go.GetComponentInChildren<LODGroup>(true);
        Check(lod != null && lod.lodCount == 2, "LOD Group");
        Check(go.GetComponentsInChildren<Collider>(true).Length == 0, "el visual tiene colliders");
    }

    // ---------- prefab de red ----------
    static void CheckNetworkPrefab()
    {
        var visual = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var animSrc = visual.GetComponent<Animator>();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Network);
        Check(go != null, "falta " + Network);
        if (go == null) return;
        var comps = go.GetComponents<Component>();
        Check(comps.All(c => c != null), go.name + ": script perdido");
        var names = comps.Where(c => c != null).Select(c => c.GetType().Name).ToArray();
        foreach (var n in new[] { "NetworkObject", "EnemyBrain", "EnemyVisual", "TrepadorBehaviour" }) Check(names.Contains(n), go.name + ": falta " + n);
        var nested = go.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) == visual);
        Check(nested != null, go.name + ": no anida Trepador_Visual");
        if (nested != null)
        {
            var mods = PrefabUtility.GetPropertyModifications(nested.gameObject) ?? new PropertyModification[0];
            Check(mods.All(m => m.target != null), go.name + ": overrides huerfanos sobre el visual");
            Check(PrefabUtility.GetRemovedComponents(nested.gameObject).Count == 0 && PrefabUtility.GetAddedGameObjects(nested.gameObject).Count == 0,
                  go.name + ": componentes quitados u objetos anadidos en el visual");
        }
        var ev = go.GetComponent("EnemyVisual");
        var animRef = ev != null ? new SerializedObject(ev).FindProperty("animator").objectReferenceValue as Animator : null;
        Check(animRef == null || PrefabUtility.GetCorrespondingObjectFromSource(animRef) == animSrc, go.name + ": EnemyVisual.animator no apunta al Animator del visual");
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DataPath);
        Check(data != null && new SerializedObject(data).FindProperty("visualPrefab").objectReferenceValue == visual, "Trepador_Data.visualPrefab");
        sb.AppendLine(go.name + ": " + string.Join(", ", names.Where(n => n != "Transform")) + "; visual anidado " + (nested != null ? nested.name : "-") +
                      (animRef == null ? " (EnemyVisual busca el Animator en los hijos)" : ""));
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
            var anchor = F("CoreAnchor");
            var smr = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD0"));
            string S() => ac.layers[0].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(0).shortNameHash).state.name;
            const float dt = 1f / 60f;
            void Step(float s) { for (int i = 0; i < Mathf.RoundToInt(s / dt); i++) a.Update(dt); }
            void Expect(string want, string when) => Check(S() == want, when + ": estado " + S() + ", se esperaba " + want);
            var mesh0 = smr.sharedMesh.vertices;
            // vertice de apoyo de cada pata (el mismo que usa Blender)
            var legs = new[] { "L1", "L2", "L3", "L4", "R1", "R2", "R3", "R4" };
            var foot = new Dictionary<string, int>();
            foreach (var k in legs)
            {
                var p = JsonVec("feet", k);
                var w = smr.transform.InverseTransformPoint(inst.transform.TransformPoint(new Vector3(p[0], p[1], p[2])));
                int best = 0; float bd = 9f;
                for (int i = 0; i < mesh0.Length; i++) { float d = (mesh0[i] - w).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
                foot[k] = best;
            }
            Vector3[] Pose() { smr.BakeMesh(baked, true); var m = smr.transform.localToWorldMatrix; return baked.vertices.Select(v => inst.transform.InverseTransformPoint(m.MultiplyPoint3x4(v))).ToArray(); }

            a.Play("Idle", 0, 0.37f); a.Update(0f);
            Step(0.2f); Expect("Idle", "inicio");
            float lo = 9, hi = -9;
            for (float t = 0; t < 1.6f; t += 0.05f)
            {
                Step(0.05f);
                var v = Pose(); float low = v.Min(x => x.y); lo = Mathf.Min(lo, low); hi = Mathf.Max(hi, low);
            }
            sb.AppendLine("Idle: punto mas bajo " + lo.ToString("F3") + ".." + hi.ToString("F3") + " m");
            Check(lo > -0.02f && hi < 0.03f, "Idle: las patas no pisan el suelo");

            // Move sin patinar: con el eco quieto, una punta apoyada debe ir hacia atras (-Z) a la velocidad Speed
            foreach (var speed in new[] { 1.5f, 2.5f })
            {
                a.SetFloat("Speed", speed); Step(0.5f); Expect("Move", "Speed " + speed);
                float lowMin = 9, lowMax = -9;
                var errs = new List<float>();
                var prev = Pose();
                for (int f = 0; f < 90; f++)
                {
                    Step(dt);
                    var cur = Pose();
                    lowMin = Mathf.Min(lowMin, cur.Min(x => x.y)); lowMax = Mathf.Max(lowMax, cur.Min(x => x.y));
                    foreach (var k in legs)
                    {
                        var p0 = prev[foot[k]]; var p1 = cur[foot[k]];
                        if (p0.y > 0.008f || p1.y > 0.008f) continue;           // solo en apoyo (el apoyo esta a 4 mm)
                        var vel = (p1 - p0) / dt;
                        errs.Add(new Vector2(vel.x, vel.z + speed).magnitude);   // deberia ser (0, 0, -speed)
                    }
                    prev = cur;
                }
                errs.Sort();
                float med = errs.Count > 0 ? errs[errs.Count / 2] : 9f, p90 = errs.Count > 0 ? errs[(int)(errs.Count * 0.9f)] : 9f;
                sb.AppendLine("Move a " + speed + " m/s: punto mas bajo " + lowMin.ToString("F3") + ".." + lowMax.ToString("F3") + " m; puntas en apoyo (" + errs.Count +
                              " muestras): error de velocidad mediana " + med.ToString("0.000") + " m/s, percentil 90 " + p90.ToString("0.000") +
                              " m/s (los picos son el despegue y el apoyo de cada pata)");
                Check(errs.Count > 50, "Move a " + speed + ": pocas muestras de apoyo (" + errs.Count + ")");
                Check(med < 0.03f * speed && p90 < 0.1f * speed, "Move a " + speed + " m/s: las puntas patinan");
                Check(lowMin > -0.02f && lowMin < 0.02f, "Move: patas fuera del suelo");
            }

            // Ataque parado: anticipacion (nucleo atras y arriba, patas delanteras alzadas) e impacto en 0,32 s (nucleo adelante y abajo)
            a.SetFloat("Speed", 0f); Step(0.5f); Expect("Idle", "Speed 0");
            a.Play("Idle", 0, 0f); a.Update(0f);
            var z0 = inst.transform.InverseTransformPoint(anchor.position).z;
            a.SetTrigger("Attack");
            float back = 9f, fwd = -9f, tFwd = 0f, lift = 0f;
            bool sawAttack = false;
            for (int i = 0; i < 45; i++)
            {
                a.Update(dt);
                var st = a.GetCurrentAnimatorStateInfo(0);
                if (!st.IsName("Attack")) continue;
                sawAttack = true;
                float t = st.normalizedTime * 0.6f;
                float z = inst.transform.InverseTransformPoint(anchor.position).z - z0;
                if (t < 0.18f) { back = Mathf.Min(back, z); lift = Mathf.Max(lift, Pose()[foot["L1"]].y); }
                else if (z > fwd) { fwd = z; tFwd = t; }
            }
            Check(sawAttack, "trigger Attack: no entra en Attack");
            sb.AppendLine("Attack: nucleo " + (back * 100f).ToString("0.0") + " cm en la anticipacion, +" + (fwd * 100f).ToString("0.0") + " cm en el golpe (maximo en " +
                          tFwd.ToString("0.00") + " s); pata delantera alzada " + (lift * 100f).ToString("0") + " cm");
            Check(back < -0.03f, "Attack sin anticipacion (no se echa atras)");
            Check(lift > 0.15f, "Attack: no levanta las patas delanteras");
            Check(fwd > 0.08f && Mathf.Abs(tFwd - 0.32f) < 0.05f, "Attack: el golpe no llega en 0,32 s");
            Step(0.5f); Expect("Idle", "fin del ataque");
            a.SetFloat("Speed", 2.5f); Step(0.3f); a.SetTrigger("Attack"); Step(0.1f); Expect("Attack", "ataque en marcha"); Step(0.7f); Expect("Move", "fin del ataque en marcha");
            a.SetFloat("Speed", 0f); Step(0.4f);
            a.SetTrigger("Hit"); Step(0.05f); Expect("Hit", "Hit"); Step(0.45f); Expect("Idle", "fin de Hit");
            a.SetBool("Stunned", true); Step(0.3f); Expect("Stunned", "Stunned");
            a.SetBool("Stunned", false); Step(0.4f); Expect("Idle", "fin de Stunned");
            a.SetTrigger("Die"); Step(0.1f); Expect("Die", "Die"); Step(1.2f); Expect("Die", "muerto (se queda en Die)");
            var dead = Pose();
            sb.AppendLine("Die: punto mas bajo " + dead.Min(x => x.y).ToString("F3") + " m, mas alto " + dead.Max(x => x.y).ToString("F3") + " m");
            Check(dead.Min(x => x.y) > -0.02f, "Die: atraviesa el suelo");
        }
        finally { Object.DestroyImmediate(baked); EditorSceneManager.ClosePreviewScene(scene); }
    }
}
