// Faro a la Deriva - Medusa Madre con la medusa de Tripo (RH-06): verificacion (despues de C.Run).
// Ficha: docs/design/characters/Medusa Madre.md. Rubber Hose: docs/Dirección Rubber Hose.md.
// Solo lee (simula el Animator en una escena de previsualizacion que se cierra). La ultima linea es "ERRORES: n".
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/MedusaMadre/MedusaMadreTripoVerify.cs" --entry "MedusaMadreTripoVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Comprueba: GUID y fileID del contrato (prefab visual, prefab de red, materiales, controller, mascaras), shader y los
// dos materiales (keywords Rubber Hose y traslucido, cola, tinta, colores de cada fase), clips (11, duraciones, bucles,
// sin eventos, curvas que resuelven, mascaras: Fase1/Fase2 solo en Spikes y Core), controller (parametros, capas,
// estados, arbol de Move, clips del FBX nuevo), mascaras, prefab (componentes, huesos, puntos con su ruta, LOD,
// triangulos, caras hacia fuera, ojos, limites que cubren todas las poses) y la simulacion: estados y fases, puas por
// fase, golpe en SlamTarget de 1,0 a 2,4 s y nada sobre la cubierta fuera de esa ventana.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class MedusaMadreTripoVerify
{
    const string Art = "Assets/_Game/Art/Characters/MedusaMadre/";
    const string Fbx = Art + "MedusaMadreTripo.fbx";
    const string MatPath = Art + "Materials/Eco_MedusaMadre.mat";
    const string Mat2Path = Art + "Materials/Eco_MedusaMadre_Fase2.mat";
    const string ControllerPath = Art + "Animations/MedusaMadre.controller";
    const string BaseMask = Art + "Animations/MedusaMadre_Base.mask";
    const string FaseMask = Art + "Animations/MedusaMadre_Fase.mask";
    const string ShaderPath = "Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader";
    const string Visual = "Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab";
    const string Network = "Assets/_Game/Prefabs/Enemies/MedusaMadre.prefab";
    const string JsonPath = "ArtSource/Blender/MedusaMadre_Tripo/medusa_madre_tripo.json";

    static readonly Dictionary<string, string> Guids = new Dictionary<string, string>
    {
        { Visual, "b332f453844db0542890292e5a3a7c71" },
        { Network, "9bb00a5d85865da4d8cd5f2a63ae9e34" },
        { MatPath, "7978e160ec636f846a82cdf875a9799f" },
        { Mat2Path, "3f8acf4943e6e9a4f95cb7e5e9cddc89" },
        { ControllerPath, "b4c9d84e0bf528948b64cc23065c2730" },
        { BaseMask, "2297718dcf92f5345b86b745ab5f3dc1" },
        { FaseMask, "2f059be77e668b845addfd072ba8aae4" },
    };
    // fileID del visual que referencia MedusaMadre.prefab (raiz, su Transform y su Animator)
    static readonly long[] FileIds = { 5032244640211659595, 8673277122948008300, 7641216513433228374 };
    // style.md 2.1, jefes: 15.000 / 6.000 (limite); objetivo de RH-06 13.000 / 5.200
    const int Lod0Max = 15000, Lod1Max = 6000, Lod0Goal = 13000, Lod1Goal = 5200, BonesGoal = 75;
    static readonly string[] Params = { "Speed:Float", "IsGrounded:Bool", "Attack:Trigger", "Summon:Trigger", "Hit:Trigger", "Stunned:Bool", "PhaseChange:Trigger", "Phase2:Bool", "Die:Trigger" };
    static readonly string[] BaseStates = { "Idle", "Move", "Attack", "Summon", "Hit", "Stunned", "PhaseChange", "Die", "Emerge" };
    static readonly (string name, string path)[] Points =
    {
        ("BeamTarget", "Model/Root/Bell/BeamTarget"), ("WeakPoint", "Model/Root/Core/WeakPoint"), ("SummonOrigin", "Model/Root/Core/SummonOrigin"),
        ("SlamTarget_L", "Model/SlamTarget_L"), ("SlamTarget_R", "Model/SlamTarget_R"),
    };
    const float DeckY = 1.2f, DeckR = 6.5f, TowerR = 2.6f, FaroZ = 13.5f;

    // Contrato copiado de MedusaMadreTripoSetup.cs (script run compila un solo archivo): mantener iguales.
    static class C
    {
        const string JsonPath = MedusaMadreTripoVerify.JsonPath;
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
    }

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

    public static string Run()
    {
        sb = new System.Text.StringBuilder();
        errors = 0;
        json = File.Exists(JsonPath) ? File.ReadAllText(JsonPath) : "";
        Check(json.Length > 0, "falta " + JsonPath);
        if (json.Length == 0) { sb.AppendLine("ERRORES: " + errors); return sb.ToString(); }
        foreach (var kv in Guids) Check(AssetDatabase.AssetPathToGUID(kv.Key) == kv.Value, kv.Key + ": GUID cambiado o falta");
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var ids = new List<long>();
        foreach (var o in new Object[] { go, go.transform, go.GetComponent<Animator>() })
            if (o != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string _, out long lid)) ids.Add(lid);
        Check(FileIds.All(ids.Contains), "fileID de la raiz, su Transform o su Animator cambiados (" + string.Join(",", ids) + ")");
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var meta = C.LoadMeta();
        CheckShader();
        CheckMaterial(MatPath, C.BodyHex, C.CoreHex);
        CheckMaterial(Mat2Path, C.Body2Hex, C.Core2Hex);
        CheckClips();
        CheckController(ac);
        CheckMasks();
        CheckVisualPrefab(ac, meta);
        CheckNetworkPrefab();
        Simulate(meta);
        sb.AppendLine("ERRORES: " + errors);
        return sb.ToString();
    }

    // ---------- shader y materiales ----------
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

    static void CheckMaterial(string path, string body, string core)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var n = Path.GetFileNameWithoutExtension(path);
        Check(m != null && m.shader != null && m.shader.name == "FaroALaDeriva/Eco Niebla", n + ": shader");
        if (m == null) return;
        foreach (var k in new[] { "_ECO_TRANSLUCENT", "_ECO_OUTLINE", "_ECO_TOON", "_ECO_EYE" })
            Check(m.IsKeywordEnabled(k), n + " sin " + k);
        Check(!m.IsKeywordEnabled("_ECO_NORMALMAP"), n + ": _ECO_NORMALMAP sin mapa normal");
        Check(m.renderQueue == 3000, n + ": cola " + m.renderQueue + " (traslucido = 3000)");
        var ink = ColorUtility.ToHtmlStringRGB(m.GetColor("_OutlineColor"));
        Check(ink == "211923", n + ": tinta #" + ink + " (debe ser #211923)");
        Check(m.GetFloat("_OutlineWidth") > 0.002f, n + ": contorno demasiado fino");
        Check(m.GetFloat("_ToonShade") < 1f, n + ": sombra dura sin efecto");
        var c = ColorUtility.ToHtmlStringRGB(m.GetColor("_CoreColor"));
        Check("#" + c == core, n + ": nucleo #" + c + " (debe ser " + core + ")");
        Check(m.GetFloat("_CoreIntensity") >= 1.6f && m.GetFloat("_CoreIntensity") <= 2.1f, n + ": nucleo fuera de HDR 1,6-2,1");
        Check(m.GetFloat("_Opacity") < 1f, n + ": no es traslucido");
        Check("#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_BodyColor")) == body, n + ": cuerpo distinto de " + body);
        Check(!m.enableInstancing, n + ": instancing activado (rompe el SRP Batcher con skinning)");
        // amarillo reservado a la luz del faro
        Color.RGBToHSV(m.GetColor("_CoreColor"), out float h, out _, out _);
        Check(h < 0.1f || h > 0.2f, n + ": nucleo amarillo (reservado al faro)");
        sb.AppendLine(n + ": traslucido " + m.GetFloat("_Opacity") + "/" + m.GetFloat("_EdgeOpacity") + ", cuerpo " + body + ", nucleo #" + c + " x" + m.GetFloat("_CoreIntensity") +
                      ", tinta #" + ink + " " + m.GetFloat("_OutlineWidth") + ", sombra dura N.L " + m.GetFloat("_ToonCut") + ", keywords " + string.Join(" ", m.shaderKeywords));
    }

    // ---------- clips ----------
    static void CheckClips()
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        Check(clips.Count == C.Clips.Length, "deben ser " + C.Clips.Length + " clips y hay " + clips.Count);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var info = new List<string>();
        foreach (var (name, loop, length) in C.Clips)
        {
            if (!clips.TryGetValue("MedusaMadre_" + name, out var c)) { Check(false, "falta el clip " + name); continue; }
            Check(Mathf.Abs(c.length - length) < 0.005f, name + " dura " + c.length.ToString("0.000") + " s (debe ser " + length.ToString("0.000") + ")");
            Check(c.isLooping == loop, name + ": bucle " + c.isLooping);
            Check(!c.humanMotion && !c.legacy, name + " no es Generic");
            Check(AnimationUtility.GetAnimationEvents(c).Length == 0, name + " tiene eventos (la logica no depende de la animacion)");
            var bindings = AnimationUtility.GetCurveBindings(c);
            var missing = bindings.Where(b => AnimationUtility.GetAnimatedObject(root, b) == null).Select(b => b.path).Distinct().ToArray();
            Check(missing.Length == 0, name + ": " + missing.Length + " curvas sin objeto en el prefab (" + string.Join(", ", missing.Take(4)) + ")");
            Check(bindings.All(b => b.type == typeof(Transform)), name + ": curvas que no son de Transform");
            var paths = bindings.Select(b => b.path).Distinct().ToArray();
            bool fase = name.StartsWith("Fase");
            if (fase)
            {
                Check(paths.All(p => C.FaseOnly.Contains(p)) && paths.Length == 2, name + ": anima fuera de Spikes y Core (" + string.Join(",", paths.Take(4)) + ")");
                Check(bindings.Any(b => b.path.EndsWith("Spikes") && b.propertyName.StartsWith("m_LocalScale")), name + ": no escala la corona");
            }
            else
            {
                Check(!paths.Any(p => C.FaseOnly.Contains(p)), name + ": anima Spikes o Core (son de la capa Fase2)");
                Check(paths.Length > 60, name + ": solo " + paths.Length + " huesos animados");
            }
            info.Add(name + " " + c.length.ToString("0.0") + (loop ? "L" : "") + " (" + paths.Length + ")");
        }
        sb.AppendLine("Clips (huesos animados): " + string.Join(", ", info));
    }

    // ---------- controller ----------
    static void CheckController(AnimatorController ac)
    {
        Check(ac != null, "falta " + ControllerPath);
        if (ac == null) return;
        var have = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        foreach (var w in Params) Check(have.Contains(w), "falta el parametro " + w);
        Check(have.Length == Params.Length, "parametros de mas: " + string.Join(",", have.Except(Params)));
        Check(ac.layers.Length == 2 && ac.layers[0].name == "Base Layer" && ac.layers[1].name == "Fase2", "capas: " + string.Join(",", ac.layers.Select(l => l.name)));
        if (ac.layers.Length == 2)
        {
            Check(ac.layers[1].defaultWeight == 1f && ac.layers[1].blendingMode == AnimatorLayerBlendingMode.Override, "capa Fase2: peso 1 y Override");
            var states = ac.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            foreach (var s in BaseStates) Check(states.Contains(s), "falta el estado " + s);
            Check(states.Length == BaseStates.Length, "estados: " + string.Join(",", states));
            var fs = ac.layers[1].stateMachine.states.Select(s => s.state.name).OrderBy(s => s).ToArray();
            Check(fs.SequenceEqual(new[] { "Fase1", "Fase2" }), "estados de la capa Fase2: " + string.Join(",", fs));
            Check(ac.layers[0].stateMachine.defaultState?.name == "Idle" && ac.layers[1].stateMachine.defaultState?.name == "Fase1", "estados por defecto");
        }
        foreach (var layer in ac.layers)
            foreach (var cs in layer.stateMachine.states)
            {
                var motions = cs.state.motion is BlendTree bt ? bt.children.Select(c => c.motion).ToArray() : new[] { cs.state.motion };
                var want = cs.state.motion is BlendTree ? "MedusaMadre_Move" : "MedusaMadre_" + cs.state.name;
                Check(motions.Length > 0 && motions.All(m => m != null && AssetDatabase.GetAssetPath(m) == Fbx && m.name == want), cs.state.name + ": clip que no viene de MedusaMadreTripo.fbx");
            }
        sb.AppendLine("Controller: " + string.Join(", ", have) + " | capas " + string.Join(", ", ac.layers.Select(l => l.name + "(" + string.Join(" ", l.stateMachine.states.Select(s => s.state.name)) + ")")));
    }

    static void CheckMasks()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        int n = fbx.GetComponentsInChildren<Transform>(true).Length;   // con la raiz (ruta "")
        foreach (var (path, fase) in new[] { (BaseMask, false), (FaseMask, true) })
        {
            var m = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            Check(m != null, "falta " + path);
            if (m == null) continue;
            Check(m.transformCount == n, Path.GetFileName(path) + ": " + m.transformCount + " rutas (el FBX tiene " + n + ")");
            int on = 0;
            for (int i = 0; i < m.transformCount; i++)
            {
                var p = m.GetTransformPath(i);
                bool want = C.FaseOnly.Contains(p) == fase;
                Check(m.GetTransformActive(i) == want, Path.GetFileName(path) + ": " + p + " activo=" + m.GetTransformActive(i));
                if (m.GetTransformActive(i)) on++;
            }
            sb.AppendLine(Path.GetFileName(path) + ": " + on + " de " + m.transformCount + " rutas activas");
        }
    }

    // ---------- prefab visual ----------
    static double SignedVolume(Mesh m)
    {
        var v = m.vertices; var t = m.triangles; double vol = 0;
        for (int i = 0; i < t.Length; i += 3) vol += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6.0;
        return vol;
    }

    static void CheckVisualPrefab(AnimatorController ac, C.Meta meta)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        Check(PrefabUtility.GetPrefabAssetType(go) == PrefabAssetType.Regular, "MedusaMadre_Visual no es un prefab normal");
        var anim = go.GetComponent<Animator>();
        Check(anim != null && anim.runtimeAnimatorController == ac && anim.avatar == null && !anim.applyRootMotion &&
              anim.cullingMode == AnimatorCullingMode.CullUpdateTransforms, "Animator de la raiz");
        foreach (var c in go.GetComponentsInChildren<Component>(true))
            Check(c != null && (c is Transform || c is Animator || c is SkinnedMeshRenderer || c is LODGroup),
                  "componente inesperado " + (c == null ? "(script perdido)" : c.GetType().Name + " en " + c.name));
        var ts = go.GetComponentsInChildren<Transform>(true);
        var dup = ts.GroupBy(t => t.name).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        Check(dup.Length == 0, "nombres repetidos: " + string.Join(",", dup));
        var bones = JsonStrings("bones");
        foreach (var b in bones) Check(ts.Count(t => t.name == b) == 1, "hueso " + b);
        Check(bones.Count(b => b.StartsWith("tripo_") || b.StartsWith("bone_")) == meta.tripoBones && meta.tripoBones == 94, "no estan los 94 huesos de Tripo");
        foreach (var old in new[] { "TentacleL", "TentacleR", "TentacleL_Tip", "OralArms" }) Check(ts.All(t => t.name != old), "queda la pieza del modelo anterior " + old);
        foreach (var (name, path) in Points)
        {
            var t = go.transform.Find(path);
            Check(t != null, "falta el punto " + path);
        }
        Vector3 P(string path) => go.transform.InverseTransformPoint(go.transform.Find(path).position);
        Check(Vector3.Distance(P("Model/Root/Bell/BeamTarget"), C.BeamTarget) < 0.01f, "BeamTarget fuera de (0; 7,5; 0)");
        Check(Vector3.Distance(P("Model/Root/Core/WeakPoint"), C.WeakPoint) < 0.01f, "WeakPoint fuera de (0; 5,2; 0)");
        Check(Vector3.Distance(P("Model/Root/Core/SummonOrigin"), C.SummonOrigin) < 0.01f, "SummonOrigin fuera de (0; 3,8; 1,2)");
        Check(Vector3.Distance(P("Model/SlamTarget_L"), C.SlamLeft) < 0.01f, "SlamTarget_L movido");
        var sl = C.SlamLeft;
        Check(Vector3.Distance(P("Model/SlamTarget_R"), new Vector3(-sl.x, sl.y, sl.z)) < 0.01f, "SlamTarget_R movido");
        foreach (var (side, s) in new[] { ("L", meta.L), ("R", meta.R) })
        {
            var h = ts.FirstOrDefault(t => t.name == "Hitbox_Tentacle" + side);
            Check(h != null && h.parent != null && h.parent.name == s.bone, "Hitbox_Tentacle" + side + " no cuelga de " + s.bone);
        }
        sb.AppendLine("Puntos: " + string.Join(", ", Points.Select(p => p.name + " " + P(p.path).ToString("F2"))) + "; Hitbox_TentacleL en " + meta.L.bone + ", Hitbox_TentacleR en " + meta.R.bone);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        Check(smrs.Length == 2, "renderers: " + smrs.Length);
        foreach (var r in smrs)
        {
            var mesh = r.sharedMesh;
            bool l0 = r.name.EndsWith("LOD0");
            int tris = (int)(mesh.GetIndexCount(0) / 3), max = l0 ? Lod0Max : Lod1Max, goal = l0 ? Lod0Goal : Lod1Goal;
            Check(tris <= max, r.name + ": " + tris + " tris (limite " + max + ")");
            Check(tris <= goal * 1.02f, r.name + ": " + tris + " tris (objetivo ~" + goal + ")");
            Check(tris == (l0 ? meta.lod0 : meta.lod1), r.name + ": tris distintos del json");
            Check(r.bones.Length == bones.Length && r.bones.All(b => b != null) && r.rootBone != null && r.rootBone.name == C.RootBone, r.name + ": huesos");
            Check(r.sharedMaterials.Length == 1 && r.sharedMaterial == mat, r.name + ": material");
            Check(r.shadowCastingMode == ShadowCastingMode.Off && !r.receiveShadows, r.name + ": sombras (los ecos no proyectan)");
            Check(mesh.HasVertexAttribute(VertexAttribute.Color) && mesh.HasVertexAttribute(VertexAttribute.TexCoord0), r.name + ": faltan color de vertice o UV0");
            float err = 0f;
            for (int i = 0; i < r.bones.Length; i++)
            {
                var m = r.transform.worldToLocalMatrix * r.bones[i].localToWorldMatrix * mesh.bindposes[i];
                for (int k = 0; k < 16; k++) err = Mathf.Max(err, Mathf.Abs(m[k] - Matrix4x4.identity[k]));
            }
            Check(err < 0.001f, r.name + ": reposo del prefab distinto de las bindposes (" + err + ")");
            var b = mesh.bounds;
            Check(b.size.x > 10f && b.size.x < 13f && b.max.y > 10.5f && b.max.y < 12.5f, r.name + ": limites " + b.min.ToString("F2") + " a " + b.max.ToString("F2"));
            double vol = SignedVolume(mesh);
            Check(vol > 50.0, r.name + ": malla del reves (volumen con signo " + vol.ToString("0.0") + ")");
            // ojos: R = 1 y UV0 en la esfera unidad (pupila de dibujo); nucleo y racimo: R alto con UV0 = (0,6; 0) (sin tinta)
            var cols = mesh.colors; var uvs = mesh.uv;
            var hot = Enumerable.Range(0, mesh.vertexCount).Where(i => cols[i].r >= 0.5f).ToArray();
            var eye = hot.Where(i => cols[i].r > 0.99f && uvs[i] != new Vector2(0.6f, 0f)).ToArray();
            Check(eye.Length > 0 && hot.All(i => uvs[i].magnitude <= 1.01f) && eye.Any(i => uvs[i].magnitude > 0.9f), r.name + ": UV de los ojos fuera de la esfera unidad");
            var bw = mesh.GetAllBoneWeights();
            var used = new HashSet<int>(); foreach (var w in bw) used.Add(w.boneIndex);
            sb.AppendLine(r.name + ": " + tris + " tris, " + mesh.vertexCount + " vertices, " + r.bones.Length + " huesos (" + used.Count + " con peso), ojos " + eye.Length +
                          " vertices, volumen " + vol.ToString("0.0") + " m3, limites " + b.min.ToString("F2") + " a " + b.max.ToString("F2") + ", error de bindpose " + err.ToString("0.00000"));
            if (l0 && used.Count > BonesGoal)
                sb.AppendLine("AVISO: " + used.Count + " huesos con peso en LOD0 (objetivo de style.md 2.1 para jefes: <= " + BonesGoal + "): el rig de Tripo (94, que se conserva) reparte la cortina y los latigos en muchas cadenas cortas");
        }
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
        foreach (var n in new[] { "NetworkObject", "EnemyBrain", "EnemyVisual", "MedusaMadreBehaviour", "MedusaMadreVisual", "BossPhases" }) Check(names.Contains(n), go.name + ": falta " + n);
        var nested = go.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) == visual);
        Check(nested != null, go.name + ": no anida MedusaMadre_Visual");
        if (nested != null)
        {
            var mods = PrefabUtility.GetPropertyModifications(nested.gameObject) ?? new PropertyModification[0];
            Check(mods.All(m => m.target != null), go.name + ": overrides huerfanos sobre el visual");
            Check(PrefabUtility.GetRemovedComponents(nested.gameObject).Count == 0 && PrefabUtility.GetAddedGameObjects(nested.gameObject).Count == 0,
                  go.name + ": componentes quitados u objetos anadidos en el visual");
        }
        var ev = go.GetComponent("EnemyVisual");
        var animRef = ev != null ? new SerializedObject(ev).FindProperty("animator").objectReferenceValue as Animator : null;
        Check(animRef != null && PrefabUtility.GetCorrespondingObjectFromSource(animRef) == animSrc, go.name + ": EnemyVisual.animator no apunta al Animator del visual");
        var mv = go.GetComponent("MedusaMadreVisual");
        var m2 = mv != null ? new SerializedObject(mv).FindProperty("phase2Material").objectReferenceValue : null;
        Check(m2 != null && AssetDatabase.GetAssetPath(m2) == Mat2Path, go.name + ": MedusaMadreVisual.phase2Material no es Eco_MedusaMadre_Fase2");
        sb.AppendLine(go.name + ": " + string.Join(", ", names.Where(n => n != "Transform")) + "; visual anidado " + (nested != null ? nested.name : "-"));
    }

    // ---------- simulacion ----------
    static void Simulate(C.Meta meta)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
        var scene = EditorSceneManager.NewPreviewScene();
        var baked = new Mesh();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var root = inst.transform;
            var smr = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD0"));
            Transform F(string n) => inst.GetComponentsInChildren<Transform>(true).First(t => t.name == n);
            Vector3[] Pose() { smr.BakeMesh(baked, true); var m = smr.transform.localToWorldMatrix; return baked.vertices.Select(v => root.InverseTransformPoint(m.MultiplyPoint3x4(v))).ToArray(); }
            var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name.Replace("MedusaMadre_", ""));

            // 1. Clips sueltos: limites de los renderers, torre y cubierta (fuera de la ventana del golpe)
            var bmin = C.BoundsMin; var bmax = C.BoundsMax;
            var lines = new List<string>();
            foreach (var (name, _, length) in C.Clips)
            {
                if (name.StartsWith("Fase")) continue;
                Vector3 lo = Vector3.one * 99f, hi = -Vector3.one * 99f;
                float tower = 99f; int deckHits = 0; float firstDeck = -1f;
                for (float t = 0f; t <= length + 0.001f; t += 0.1f)
                {
                    clips[name].SampleAnimation(inst, t);
                    foreach (var v in Pose())
                    {
                        lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v);
                        float r = new Vector2(v.x, v.z - FaroZ).magnitude;
                        tower = Mathf.Min(tower, r - TowerR);
                        bool inWindow = name == "Attack" && t >= meta.impact - 0.05f && t <= meta.windowEnd + 0.05f;
                        if (r < DeckR && v.y < DeckY + 1f && !inWindow) { deckHits++; if (firstDeck < 0f) firstDeck = t; }
                    }
                }
                Check(lo.x >= bmin.x && lo.y >= bmin.y && lo.z >= bmin.z && hi.x <= bmax.x && hi.y <= bmax.y && hi.z <= bmax.z,
                      name + ": se sale de la caja de los renderers (" + lo.ToString("F1") + " a " + hi.ToString("F1") + ")");
                Check(tower > 0.5f, name + ": a " + tower.ToString("F2") + " m de la torre del faro");
                Check(deckHits == 0, name + ": " + deckHits + " vertices sobre la cubierta fuera del golpe (desde " + firstDeck.ToString("0.0") + " s)");
                lines.Add(name + " y " + lo.y.ToString("F1") + ".." + hi.y.ToString("F1") + " z " + lo.z.ToString("F1") + ".." + hi.z.ToString("F1") + " torre " + tower.ToString("F1"));
            }
            sb.AppendLine("Poses (raiz, m): " + string.Join(" | ", lines));

            // 2. Golpe: la articulacion de cada latigo sobre su SlamTarget de 1,0 a 2,4 s; a 0,8 s arriba (aviso) y a 2,7 s fuera
            var atk = clips["Attack"];
            var slam = new List<string>();
            foreach (var t in new[] { 0.8f, meta.impact, 1.7f, meta.windowEnd, 2.7f })
            {
                atk.SampleAnimation(inst, t);
                var pose = Pose();
                float onDeck = pose.Count(v => new Vector2(v.x, v.z - FaroZ).magnitude < DeckR && v.y < DeckY + 0.5f);
                var part = new List<string>();
                foreach (var (side, s) in new[] { ("L", meta.L), ("R", meta.R) })
                {
                    var j = root.InverseTransformPoint(F(s.bone).position);
                    var target = root.InverseTransformPoint(F("SlamTarget_" + side).position);
                    float d = Vector3.Distance(j, target);
                    bool window = t >= meta.impact - 0.001f && t <= meta.windowEnd + 0.001f;
                    if (window) Check(d < 0.15f, "golpe " + side + " a " + t.ToString("0.0") + " s: la articulacion esta a " + d.ToString("0.00") + " m del SlamTarget");
                    else Check(j.y > DeckY + 2f, "golpe " + side + " a " + t.ToString("0.0") + " s: el latigo no esta en el aire (" + j.y.ToString("0.0") + " m)");
                    part.Add(side + " " + d.ToString("0.00") + " m");
                }
                if (Mathf.Abs(t - 1.7f) < 0.01f) Check(onDeck > 40, "golpe a 1,7 s: casi nada del latigo sobre la cubierta (" + onDeck + " vertices)");
                slam.Add(t.ToString("0.0") + " s: " + string.Join(", ", part) + ", " + onDeck + " vertices sobre la cubierta");
            }
            sb.AppendLine("Golpe (articulacion al SlamTarget): " + string.Join(" | ", slam));

            // 3. Animator: estados, capas y fases
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var ac = (AnimatorController)a.runtimeAnimatorController;
            string S(int layer = 0) => ac.layers[layer].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(layer).shortNameHash).state.name;
            void Step(float t) { for (int i = 0; i < Mathf.CeilToInt(t / 0.05f); i++) a.Update(0.05f); }
            void Expect(string want, string when, int layer = 0) => Check(S(layer) == want, when + ": estado " + S(layer) + ", se esperaba " + want);
            var spikes = root.Find("Model/Root/Bell/Spikes");
            var bell = root.Find("Model/Root/Bell/tripo_Root");
            Step(0.2f); Expect("Idle", "inicio"); Expect("Fase1", "inicio", 1);
            float s1lo = 9f, s1hi = 0f, belLo = 9f, belHi = 0f;
            for (int i = 0; i < 80; i++) { Step(0.05f); s1lo = Mathf.Min(s1lo, spikes.localScale.y); s1hi = Mathf.Max(s1hi, spikes.localScale.y); belLo = Mathf.Min(belLo, bell.localPosition.magnitude); belHi = Mathf.Max(belHi, bell.localPosition.magnitude); }
            Check(s1hi < 1.0f && s1lo > 0.5f, "Fase1: puas a escala " + s1lo.ToString("0.00") + ".." + s1hi.ToString("0.00") + " (cortas)");
            Check(belHi - belLo > 0.05f, "Idle: la campana no late (tripo_Root se mueve " + (belHi - belLo).ToString("0.00") + ")");
            a.SetFloat("Speed", 1.5f); Step(0.6f); Expect("Move", "Speed 1,5");
            a.SetTrigger("Attack"); Step(0.3f); Expect("Attack", "Attack");
            Step(3f); Expect("Move", "fin del ataque");
            a.SetFloat("Speed", 0f); Step(0.6f); Expect("Idle", "Speed 0");
            a.SetTrigger("Summon"); Step(0.3f); Expect("Summon", "Summon");
            Step(2f); Expect("Idle", "fin de invocar");
            a.SetTrigger("Hit"); Step(0.1f); Expect("Hit", "Hit");
            Step(0.8f); Expect("Idle", "fin de Hit");
            a.SetBool("Stunned", true); Step(0.4f); Expect("Stunned", "Stunned");
            a.SetBool("Stunned", false); Step(0.6f); Expect("Idle", "fin de Stunned");
            a.SetBool("Phase2", true); a.SetTrigger("PhaseChange"); Step(0.4f); Expect("PhaseChange", "PhaseChange");
            Step(2.8f); Expect("Fase2", "tras el cambio", 1); Expect("Idle", "fin del cambio");
            float s2lo = 9f, s2hi = 0f;
            for (int i = 0; i < 40; i++) { Step(0.05f); s2lo = Mathf.Min(s2lo, spikes.localScale.y); s2hi = Mathf.Max(s2hi, spikes.localScale.y); }
            Check(s2lo > 1.0f && s2hi > s1hi + 0.15f, "Fase2: puas a escala " + s2lo.ToString("0.00") + ".." + s2hi.ToString("0.00") + " (mas largas que en Fase1 y latiendo)");
            a.SetTrigger("Attack"); Step(0.3f); Expect("Attack", "Attack en fase 2"); Expect("Fase2", "Attack en fase 2", 1);
            Step(3f);
            a.Play("Emerge", 0, 0f); Step(0.3f); Expect("Emerge", "Emerge (Animator.Play)");
            Step(4.2f); Expect("Idle", "fin de Emerge");
            a.SetTrigger("Die"); Step(0.3f); Expect("Die", "Die");
            a.SetTrigger("Hit"); a.SetBool("Stunned", true); a.SetTrigger("PhaseChange"); a.SetFloat("Speed", 3f); Step(3.5f); Expect("Die", "muerta (se queda en Die)");
            sb.AppendLine("Animator: Idle/Fase1 > Move > Attack > Move > Idle > Summon > Hit > Stunned > PhaseChange/Fase2 > Attack > Emerge > Die sin salir; puas Fase1 " +
                          s1lo.ToString("0.00") + ".." + s1hi.ToString("0.00") + ", Fase2 " + s2lo.ToString("0.00") + ".." + s2hi.ToString("0.00") + "; latido de la campana " + ((belHi - belLo) * 100f).ToString("0") + " cm");
        }
        finally { Object.DestroyImmediate(baked); EditorSceneManager.ClosePreviewScene(scene); }
    }
}
