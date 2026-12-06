// Faro a la Deriva - Guardafaro con el modelo de Tripo: verificacion y capturas (despues de GuardafaroTripoSetup.Run).
//   Run: solo lee (simula en una escena de previsualizacion que se cierra). La ultima linea es "ERRORES: n".
//     unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroTripoVerify.cs" --entry "GuardafaroTripoVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
//   Capture: capturas de la ficha en docs/adjuntos/ (escena de previsualizacion, no toca la escena abierta):
//     guardafaro-tripo.png (4 colores de dia, frente y espalda), guardafaro-tripo-noche.png (4 colores de noche en
//     Idle, Walk, Run y golpe), guardafaro-tripo-poses.png (nado, remo, sentado, timon, golpe, Hit, Die) y
//     guardafaro-tripo-herramientas.png (las 7 herramientas y armas en Hand_R_Socket: reposo arriba, impacto abajo).
//     Misma linea de comando con --entry "GuardafaroTripoVerify.Capture".
//   CaptureRubberHose (RH-06): rh-guardafaro-dia.png y rh-guardafaro-noche.png (4 colores con herramienta en la mano,
//     contorno de tinta y sombra dura; de noche en Idle, Walk, Run e impacto del golpe con el estirado).
// Rubber Hose (RH-06): Run comprueba tambien la pasada InkOutline, las opciones _GUARDAFARO_OUTLINE/_GUARDAFARO_TOON de
// los 4 materiales, la normal suave (UV3) de los 2 LOD, AttackSquashStretch en el prefab base y su curva en el golpe.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GuardafaroTripoVerify
{
    const string Art = "Assets/_Game/Art/Characters/Guardafaro/";
    const string Dir = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual";
    static readonly string[] Ids = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };
    // GUID de los prefabs: no deben cambiar (PlayerConfig.visualVariants y Player.prefab apuntan a ellos)
    static readonly Dictionary<string, string> Guids = new Dictionary<string, string>
    {
        { "", "520ca0c37bcfc4842819e6f5f1a67bda" }, { "P1_Rojo", "ae6c01e37a4f4dd42bc4840b331a0deb" },
        { "P2_Verde", "17de791610d896549bcf8d7c4bf5c7d2" }, { "P3_Violeta", "37e0eb21ce3f54b48b6b6b0a559d93d9" },
        { "P4_Hueso", "26cdbab3aa1410c4b85dc12cb1d1b705" },
    };
    static readonly string[] Tools =
    {
        "Assets/_Game/Prefabs/Tools/Hacha_Visual.prefab", "Assets/_Game/Prefabs/Tools/Pico_Visual.prefab",
        "Assets/_Game/Prefabs/Tools/Red_Visual.prefab", "Assets/_Game/Prefabs/Weapons/RemoGarrote_Visual.prefab",
        "Assets/_Game/Prefabs/Weapons/Arpon_Visual.prefab", "Assets/_Game/Prefabs/Weapons/EspadaFaro_Visual.prefab",
        "Assets/_Game/Prefabs/Weapons/Linterna_Visual.prefab",
    };

    // GUID del controller y del FBX: no deben cambiar
    const string ControllerGuid = "51cdae294e8e6764b98084991a5aa632";
    static readonly string[] RhTools =
    {
        "Assets/_Game/Prefabs/Tools/Hacha_Visual.prefab", "Assets/_Game/Prefabs/Tools/Pico_Visual.prefab",
        "Assets/_Game/Prefabs/Weapons/RemoGarrote_Visual.prefab", "Assets/_Game/Prefabs/Weapons/EspadaFaro_Visual.prefab",
    };

    static System.Text.StringBuilder sb;
    static int errors;

    static void Check(bool ok, string what)
    {
        if (ok) return;
        errors++;
        sb.AppendLine("ERROR: " + what);
    }

    public static string Run()
    {
        sb = new System.Text.StringBuilder();
        errors = 0;
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Art + "Animations/GuardafaroTripo.controller");
        CheckController(ac);
        CheckClips();
        CheckPrefabs();
        CheckMaterials();
        CheckRubberHose(ac);
        Simulate(ac);
        sb.AppendLine("ERRORES: " + errors);
        return sb.ToString();
    }

    static void CheckController(AnimatorController ac)
    {
        var want = new[] { "Speed:Float", "IsGrounded:Bool", "Jump:Trigger", "IsSwimming:Bool", "Attack:Trigger", "AttackSpeed:Float", "Hit:Trigger", "Die:Trigger", "Stunned:Bool", "SeatPose:Int", "Rowing:Float" };
        var have = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        foreach (var w in want) Check(have.Contains(w), "falta el parametro " + w);
        Check(have.Length == want.Length, "parametros de mas: " + string.Join(",", have.Except(want)));
        Check(ac.parameters.First(p => p.name == "IsGrounded").defaultBool, "IsGrounded no es true por defecto");
        Check(Mathf.Approximately(ac.parameters.First(p => p.name == "AttackSpeed").defaultFloat, 1f), "AttackSpeed no es 1 por defecto");
        Check(ac.parameters.First(p => p.name == "SeatPose").defaultInt == 0, "SeatPose no es 0 por defecto");
        Check(ac.layers.Length == 2 && ac.layers[1].name == "UpperBody" && ac.layers[1].defaultWeight == 1f && ac.layers[1].avatarMask != null, "capa UpperBody");
        var baseStates = ac.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
        var upStates = ac.layers[1].stateMachine.states.Select(s => s.state.name).ToArray();
        foreach (var s in new[] { "Idle", "Locomotion", "Jump", "Fall", "Swim", "Row", "Sit", "Helm", "Die" }) Check(baseStates.Contains(s), "falta el estado " + s);
        foreach (var s in new[] { "Empty", "Attack", "Hit" }) Check(upStates.Contains(s), "falta el estado UpperBody/" + s);
        Check(ac.layers[0].stateMachine.defaultState.name == "Idle" && ac.layers[1].stateMachine.defaultState.name == "Empty", "estados por defecto");
        foreach (var l in ac.layers)
            foreach (var cs in l.stateMachine.states)
            {
                var motions = cs.state.motion is BlendTree bt ? bt.children.Select(c => c.motion) : new[] { cs.state.motion };
                foreach (var m in motions)
                    Check(m == null ? cs.state.name == "Empty" : AssetDatabase.GetAssetPath(m).EndsWith("GuardafaroTripo.fbx"), "clip del estado " + cs.state.name + " no viene de GuardafaroTripo.fbx");
                Check(cs.state.writeDefaultValues, cs.state.name + " sin Write Defaults");
            }
        var loco = (BlendTree)ac.layers[0].stateMachine.states.First(s => s.state.name == "Locomotion").state.motion;
        sb.AppendLine("Locomotion: " + string.Join(", ", loco.children.Select(c => c.motion.name.Replace("Guardafaro_", "") + "@" + c.threshold.ToString("0.00") + "x" + c.timeScale.ToString("0.00"))));
        Check(loco.children.Last().threshold == 7f && loco.children.Any(c => c.threshold == 4f), "Locomotion sin umbrales de 4 y 7 m/s (PlayerConfig)");
        sb.AppendLine("Estados: " + string.Join(", ", baseStates) + " | UpperBody: " + string.Join(", ", upStates));
    }

    static void CheckClips()
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(Art + "GuardafaroTripo.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        Check(clips.Length == 14, "deben ser 14 clips y hay " + clips.Length);
        foreach (var c in clips)
        {
            Check(c.humanMotion, c.name + " no es Humanoid");
            var ev = AnimationUtility.GetAnimationEvents(c);
            if (c.name == "Guardafaro_Attack")
            {
                Check(Mathf.Abs(c.length - 0.5f) < 0.01f, "Attack dura " + c.length + " s (PlayerAnimator.AttackClipLength = 0,5)");
                Check(ev.Length == 1 && ev[0].functionName == "AttackImpact" && Mathf.Abs(ev[0].time - 0.225f) < 0.005f, "evento AttackImpact: " + string.Join(",", ev.Select(e => e.functionName + "@" + e.time)));
            }
            else Check(ev.Length == 0, c.name + " tiene eventos");
        }
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Art + "GuardafaroTripo.fbx").OfType<Avatar>().FirstOrDefault();
        Check(avatar != null && avatar.isValid && avatar.isHuman, "Avatar Humanoid");
        sb.AppendLine("Clips: " + string.Join(", ", clips.Select(c => c.name.Replace("Guardafaro_", "") + " " + c.length.ToString("0.00") + (c.isLooping ? "L" : ""))));
    }

    static void CheckPrefabs()
    {
        var cfg = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Game/Data/Player/PlayerConfig.asset")).FindProperty("visualVariants");
        Check(cfg.arraySize == 4, "PlayerConfig.visualVariants");
        for (int i = 0; i < cfg.arraySize; i++)
        {
            var o = cfg.GetArrayElementAtIndex(i).objectReferenceValue;
            Check(o != null && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(o)) == Guids[Ids[i]], "PlayerConfig.visualVariants[" + i + "] = " + (o ? o.name : "perdida"));
        }
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Art + "GuardafaroTripo.fbx").OfType<Avatar>().FirstOrDefault();
        foreach (var id in new[] { "" }.Concat(Ids))
        {
            var path = Dir + (id == "" ? "" : "_" + id) + ".prefab";
            Check(AssetDatabase.AssetPathToGUID(path) == Guids[id], path + ": GUID cambiado");
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var type = PrefabUtility.GetPrefabAssetType(go);
            Check(type == (id == "" ? PrefabAssetType.Regular : PrefabAssetType.Variant), go.name + " es " + type);
            var anim = go.GetComponent<Animator>();
            Check(anim != null && anim.runtimeAnimatorController != null && anim.runtimeAnimatorController.name == "GuardafaroTripo" && anim.avatar == avatar && !anim.applyRootMotion && anim.cullingMode == AnimatorCullingMode.CullUpdateTransforms, go.name + ": Animator");
            Check(go.GetComponent("CharacterAnimationEvents") != null, go.name + ": sin CharacterAnimationEvents");
            var squash = go.GetComponent("AttackSquashStretch");
            Check(squash != null && new SerializedObject(squash).FindProperty("target").objectReferenceValue == go.transform.Find("Model"), go.name + ": AttackSquashStretch en la raiz con target = Model");
            foreach (var c in go.GetComponentsInChildren<Component>(true))
                Check(c != null && (c is Transform || c is Animator || c is SkinnedMeshRenderer || c is LODGroup || c.GetType().Name == "CharacterAnimationEvents" || c.GetType().Name == "AttackSquashStretch"), go.name + ": componente inesperado " + (c == null ? "(script perdido)" : c.GetType().Name + " en " + c.name));
            Check(go.GetComponentsInChildren<Collider>(true).Length == 0, go.name + ": tiene colliders");
            var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Check(smrs.Length == 2, go.name + ": renderers " + smrs.Length);
            string matName = "GuardafaroTripo_" + (id == "" ? "P1_Rojo" : id);
            foreach (var r in smrs)
            {
                int tris = (int)(r.sharedMesh.GetIndexCount(0) / 3), max = r.name.EndsWith("LOD0") ? 5000 : 2000;
                Check(tris <= max, go.name + "/" + r.name + ": " + tris + " tris (limite " + max + ")");
                Check(r.sharedMaterials.Length == 1 && r.sharedMaterial != null && r.sharedMaterial.name == matName, go.name + "/" + r.name + ": material " + (r.sharedMaterial ? r.sharedMaterial.name : "-"));
                Check(r.bones.Length == 22 && r.bones.All(b => b != null) && r.rootBone != null && r.rootBone.name == "Hips", go.name + "/" + r.name + ": huesos");
                Check(Mathf.Abs(r.sharedMesh.bounds.max.y - 1.92f) < 0.02f && Mathf.Abs(r.sharedMesh.bounds.min.y) < 0.01f, go.name + ": altura " + r.sharedMesh.bounds.min.y + ".." + r.sharedMesh.bounds.max.y);
                Check(r.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent), r.name + ": sin tangentes (mapa normal)");
                if (id == "") sb.AppendLine(r.name + ": " + tris + " tris, " + r.sharedMesh.vertexCount + " vertices");
            }
            var socket = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Hand_R_Socket");
            Check(socket != null && socket.parent != null && socket.parent.name == "Right_Hand", go.name + ": Hand_R_Socket bajo Right_Hand");
            Check(go.GetComponent<Animator>().isHuman || id != "", go.name + ": Animator no Humanoid");
            var lod = go.GetComponentInChildren<LODGroup>(true);
            Check(lod != null && lod.lodCount == 2, go.name + ": LOD Group");
            if (id != "")
            {
                var mods = PrefabUtility.GetPropertyModifications(go);
                int mat = mods.Count(m => m.propertyPath.StartsWith("m_Materials") && m.target != null && m.objectReference != null && m.objectReference.name == matName);
                var other = mods.Where(m => !m.propertyPath.StartsWith("m_Materials") && !m.propertyPath.StartsWith("m_Local") && m.propertyPath != "m_Name").Select(m => m.propertyPath).ToArray();
                Check(mat == 2, go.name + ": overrides de material " + mat + "/2");
                Check(mods.All(m => m.target != null), go.name + ": overrides huerfanos");
                Check(other.Length == 0, go.name + ": otros overrides " + string.Join(",", other));
            }
        }
        var soul = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Guardafaro_Alma.mat");
        Check(soul != null && soul.renderQueue == 3000 && soul.HasProperty("_BaseMap"), "Guardafaro_Alma.mat");
        sb.AppendLine("Prefabs: base + 4 variantes (mismos GUID)");
    }

    static void CheckMaterials()
    {
        var cols = new List<Color>();
        foreach (var id in Ids)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/GuardafaroTripo_" + id + ".mat");
            Check(m != null && m.shader != null && m.shader.name == "FaroALaDeriva/Guardafaro Tinte" && m.shader.isSupported, id + ": shader");
            if (m == null) continue;
            Check(m.GetTexture("_BaseMap") != null && m.GetTexture("_BumpMap") != null && m.GetTexture("_TintMask") != null && m.IsKeywordEnabled("_NORMALMAP"), id + ": texturas");
            Check(m.GetFloat("_CoatRef") > 0.01f && m.GetFloat("_HatRef") > 0.01f, id + ": referencias de tinte");
            Check(!m.IsKeywordEnabled("_EMISSION") && !m.enableInstancing, id + ": emision o instancing");
            var c = m.GetColor("_CoatColor");
            Color.RGBToHSV(c, out var h, out var s, out var v);
            Check(!(h * 360f >= 35f && h * 360f <= 65f && s >= .5f && v >= .6f), id + ": abrigo en la banda amarilla del faro");
            cols.Add(c);
            Check(m.GetTexture("_BaseMap") == AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/GuardafaroTripo_P1_Rojo.mat").GetTexture("_BaseMap"), id + ": no comparte la textura");
        }
        Check(cols.Distinct().Count() == 4, "los 4 colores de abrigo no son distintos");
        sb.AppendLine("Materiales: " + string.Join(" ", cols.Select(c => "#" + ColorUtility.ToHtmlStringRGB(c))));
    }

    // ---------- Rubber Hose (RH-06) ----------
    static void CheckRubberHose(AnimatorController ac)
    {
        Check(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(ac)) == ControllerGuid, "GuardafaroTripo.controller: GUID cambiado");
        var shader = Shader.Find("FaroALaDeriva/Guardafaro Tinte");
        Check(shader != null && ShaderUtil.GetShaderMessageCount(shader) == 0, "shader con errores o avisos");
        if (shader == null) return;
        int ink = -1;
        for (int i = 0; i < shader.passCount; i++) if (shader.FindPassTagValue(i, new UnityEngine.Rendering.ShaderTagId("LightMode")).name == "UniversalForwardOnly") ink = i;
        Check(ink >= 0, "falta la pasada InkOutline (UniversalForwardOnly)");
        var kw = shader.keywordSpace.keywordNames;
        Check(kw.Contains("_GUARDAFARO_OUTLINE") && kw.Contains("_GUARDAFARO_TOON") && kw.Contains("_NORMALMAP"), "keywords del shader: " + string.Join(",", kw));
        foreach (var id in Ids)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/GuardafaroTripo_" + id + ".mat");
            if (m == null) continue;
            Check(m.IsKeywordEnabled("_GUARDAFARO_OUTLINE") && m.GetFloat("_Outline") == 1f, id + ": contorno apagado");
            Check(m.IsKeywordEnabled("_GUARDAFARO_TOON") && m.GetFloat("_Toon") == 1f, id + ": sombra dura apagada");
            Check(m.IsKeywordEnabled("_NORMALMAP"), id + ": sin _NORMALMAP");
            Check("#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_OutlineColor")) == "#211923", id + ": tinta " + ColorUtility.ToHtmlStringRGB(m.GetColor("_OutlineColor")));
            Check(Mathf.Abs(m.GetFloat("_OutlineWidth") - 0.006f) < 1e-4f && m.GetFloat("_OutlineMaxWidth") > 0f, id + ": grosor del contorno");
            Check(Mathf.Abs(m.GetFloat("_ToonCut") - 0.1f) < 1e-3f && Mathf.Abs(m.GetFloat("_ToonShade") - 0.35f) < 1e-3f && Mathf.Abs(m.GetFloat("_ToonLit") - 0.75f) < 1e-3f, id + ": corte, sombra o luz del toon");
            Check(m.GetShaderPassEnabled("UniversalForwardOnly") && m.renderQueue == 2000, id + ": pasada del contorno desactivada o cola " + m.renderQueue);
        }

        // Normal suave del contorno (UV3, espacio tangente): presente, unitaria e igual en todas las copias de un vertice
        foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(Art + "GuardafaroTripo.fbx").OfType<Mesh>())
        {
            Check(mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord3) == 3, mesh.name + ": sin normal suave en UV3 (GuardafaroOutlineNormals)");
            var uv = new List<Vector3>(); mesh.GetUVs(3, uv);
            if (uv.Count != mesh.vertexCount) { Check(false, mesh.name + ": UV3 con " + uv.Count + " de " + mesh.vertexCount); continue; }
            var v = mesh.vertices; var n = mesh.normals; var t = mesh.tangents;
            var os = new Vector3[v.Length];
            int bad = 0;
            for (int i = 0; i < v.Length; i++)
            {
                if (Mathf.Abs(uv[i].magnitude - 1f) > 0.01f) { bad++; os[i] = n[i]; continue; }
                var nn = n[i].normalized; var tt = (Vector3)t[i]; tt = (tt - nn * Vector3.Dot(nn, tt)).normalized;
                var bb = Vector3.Cross(nn, tt) * (t[i].w >= 0f ? 1f : -1f);
                os[i] = (tt * uv[i].x + bb * uv[i].y + nn * uv[i].z).normalized;
            }
            float worst = 0f; int hard = 0;
            foreach (var g in Enumerable.Range(0, v.Length).GroupBy(i => v[i]).Where(g => g.Count() > 1))
            {
                var f = g.First();
                if (g.Any(i => Vector3.Angle(n[i], n[f]) > 1f)) hard++;
                foreach (var i in g) worst = Mathf.Max(worst, Vector3.Angle(os[i], os[f]));
            }
            Check(bad == 0, mesh.name + ": " + bad + " normales suaves no unitarias");
            Check(worst < 1f, mesh.name + ": el contorno se abriria (copias con normales suaves a " + worst.ToString("0.0") + " grados)");
            sb.AppendLine(mesh.name + ": normal suave en UV3, " + hard + " aristas duras cerradas (max " + worst.ToString("0.00") + " grados entre copias)");
        }

        // Curva del golpe: aplasta en la anticipacion, estira en el impacto (45 %) y vuelve a 1 al final
        var type = System.Type.GetType("FaroALaDeriva.Player.AttackSquashStretch, Assembly-CSharp");
        Check(type != null, "no existe AttackSquashStretch");
        if (type != null)
        {
            var curve = type.GetMethod("Curve");
            float C(float x) => (float)curve.Invoke(null, new object[] { x });
            Check(C(0.32f) < -0.9f && C(0.45f) > 0.9f && C(0.62f) < 0f && C(0f) == 0f && C(0.9f) == 0f && C(1f) == 0f, "curva de AttackSquashStretch");
        }
    }

    // ---------- simulacion del Animator ----------
    static void Simulate(AnimatorController ac)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "_P2_Verde.prefab");
        var scene = EditorSceneManager.NewPreviewScene();
        var baked = new Mesh();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            Transform F(string n) => inst.GetComponentsInChildren<Transform>(true).First(t => t.name == n);
            var head = F("Head"); var armR = F("Right_UpperArm"); var armL = F("Left_UpperArm"); var socket = F("Hand_R_Socket");
            var handL = F("Left_Hand"); var handR = F("Right_Hand"); var hips = F("Hips");
            var smr = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD0"));
            string S(int l) => ac.layers[l].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(l).shortNameHash).state.name;
            void Step(float s) { for (int i = 0; i < Mathf.RoundToInt(s / 0.02f); i++) a.Update(0.02f); }
            void Expect(string want, string when, int layer = 0) => Check(S(layer) == want, when + ": estado " + S(layer) + ", se esperaba " + want);
            float Low() { smr.BakeMesh(baked, true); var m = smr.transform.localToWorldMatrix; return baked.vertices.Min(v => m.MultiplyPoint3x4(v).y); }
            (float, float) LowRange(float secs) { float mn = 9, mx = -9; for (float t = 0; t < secs; t += .1f) { Step(.1f); var l = Low(); mn = Mathf.Min(mn, l); mx = Mathf.Max(mx, l); } return (mn, mx); }
            // T-pose / reposo en A: las manos colgando quedan a menos de 0,5 m del eje (en reposo estan a 0,6)
            void NotRest(string when) { float x = Mathf.Max(Mathf.Abs(handL.position.x), Mathf.Abs(handR.position.x)); Check(x < 0.55f || handR.position.y > 1.25f || handL.position.y > 1.25f, when + ": brazos en la pose de reposo (mano a " + x.ToString("F2") + " m)"); }

            Step(0.3f); Expect("Idle", "inicio");
            var r = LowRange(2f); sb.AppendLine("Idle: herramienta +Z " + socket.forward.ToString("F2") + ", punto mas bajo " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3") + ", manos " + handL.position.ToString("F2") + " " + handR.position.ToString("F2"));
            Check(r.Item1 > -.03f && r.Item2 < .03f, "Idle: pies fuera del suelo"); NotRest("Idle");
            a.SetFloat("Speed", 1.2f); Step(0.6f); Expect("Locomotion", "Speed 1,2");
            r = LowRange(1.2f); sb.AppendLine("Walk: punto mas bajo " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3")); NotRest("Walk");
            Check(r.Item1 > -.04f && r.Item2 < .06f, "Walk: pies fuera del suelo");
            a.SetFloat("Speed", 4f); Step(0.5f);
            r = LowRange(1f); sb.AppendLine("Run 4 m/s: punto mas bajo " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3")); NotRest("Run");
            Check(r.Item1 > -.05f && r.Item2 < .25f, "Run: pies fuera de rango");
            a.SetFloat("Speed", 7f); Step(0.4f); Expect("Locomotion", "Speed 7");
            a.SetTrigger("Jump"); Step(0.12f); Expect("Jump", "Jump"); NotRest("Jump");
            a.SetBool("IsGrounded", false); Step(0.6f); Expect("Fall", "aire"); NotRest("Fall");
            a.SetFloat("Speed", 0f); a.SetBool("IsGrounded", true); Step(0.4f); Expect("Idle", "aterriza");
            a.SetBool("IsGrounded", false); Step(0.4f); Expect("Fall", "borde");
            a.SetBool("IsGrounded", true); a.SetFloat("Speed", 5f); Step(0.4f); Expect("Locomotion", "aterriza corriendo");
            a.SetFloat("Speed", 0.1f); a.SetBool("IsGrounded", false); Step(0.4f); a.SetBool("IsGrounded", true); Step(0.4f);
            Check(S(0) == "Locomotion" || S(0) == "Idle", "Speed 0,1 atascado en " + S(0));

            // Golpe caminando: piernas en Locomotion, mano arriba en la anticipacion
            a.SetFloat("Speed", 0f); Step(0.6f);
            a.SetTrigger("Attack"); Step(0.08f); Expect("Attack", "golpe", 1); Expect("Idle", "golpe");
            float bestUp = -9, bestUpT = 0, sqMin = 9, sqImpact = 0; string hitInfo = "";
            var squash = (MonoBehaviour)inst.GetComponent("AttackSquashStretch");
            var apply = squash != null ? squash.GetType().GetMethod("Apply") : null;
            var model = inst.transform.Find("Model");
            float baseY = model.localScale.y;
            for (int i = 0; i < 42; i++)
            {
                a.Update(0.01f);
                apply?.Invoke(squash, null);   // LateUpdate no corre en el editor
                var info = a.GetCurrentAnimatorStateInfo(1);
                float sy = model.localScale.y / baseY;
                if (info.IsName("Attack") && Mathf.Abs(info.normalizedTime - 0.45f) < 0.012f) { hitInfo = "herramienta +Z " + socket.forward.ToString("F2") + ", mano " + socket.position.ToString("F2"); sqImpact = sy; }
                if (socket.position.y > bestUp) { bestUp = socket.position.y; bestUpT = info.IsName("Attack") ? info.normalizedTime : -1; }
                sqMin = Mathf.Min(sqMin, sy);
            }
            sb.AppendLine("Golpe: mano a " + bestUp.ToString("F2") + " m en la anticipacion (" + (bestUpT * 100f).ToString("0") + " % del clip); impacto: " + hitInfo);
            sb.AppendLine("Golpe (Rubber Hose): alto de Model x" + sqMin.ToString("0.000") + " en la anticipacion, x" + sqImpact.ToString("0.000") + " en el impacto");
            Check(bestUp > 1.5f, "el golpe no sube la mano");
            Check(apply != null && sqMin < 0.96f && sqImpact > 1.04f, "AttackSquashStretch no aplasta y estira en el golpe");
            Step(0.6f); Expect("Empty", "fin del golpe", 1);
            apply?.Invoke(squash, null);
            Check(Mathf.Abs(model.localScale.y - baseY) < 1e-4f, "Model no vuelve a su escala despues del golpe");
            a.SetFloat("Speed", 4f); Step(0.3f); a.SetTrigger("Attack"); Step(0.1f); Expect("Attack", "golpe corriendo", 1); Expect("Locomotion", "golpe corriendo"); Step(0.6f);
            a.SetFloat("Speed", 0f); Step(0.4f);
            a.SetTrigger("Hit"); Step(0.1f); Expect("Hit", "Hit", 1); Step(1.8f); Expect("Empty", "fin de Hit", 1);

            // Nado (agua a 1,3 m sobre los pies: PlayerConfig.swimFloatDepth)
            a.SetBool("IsSwimming", true); Step(0.6f); Expect("Swim", "IsSwimming"); NotRest("SwimIdle");
            (float sh0, float sh1, float crown) Water(float secs)
            {
                float mn = 9, mx = -9, cr = 9;
                for (float t = 0; t < secs; t += .05f) { Step(.06f); var s = Mathf.Min(armR.position.y, armL.position.y); mn = Mathf.Min(mn, s); mx = Mathf.Max(mx, s); cr = Mathf.Min(cr, head.position.y + 0.12f); }
                return (mn, mx, cr);
            }
            var w = Water(2.2f); sb.AppendLine("SwimIdle: hombros " + w.sh0.ToString("F2") + ".." + w.sh1.ToString("F2") + " cabeza min " + w.crown.ToString("F2"));
            Check(w.sh0 > 1.3f && w.crown > 1.6f, "SwimIdle hundido");
            a.SetFloat("Speed", 2f); Step(0.4f);
            w = Water(1.1f); sb.AppendLine("Swim: hombros " + w.sh0.ToString("F2") + ".." + w.sh1.ToString("F2") + " cabeza min " + w.crown.ToString("F2"));
            Check(w.crown > 1.5f, "Swim hundido");
            a.SetBool("IsSwimming", false); a.SetFloat("Speed", 4f); Step(0.6f); Expect("Locomotion", "sale del agua");

            // Asientos y timon
            a.SetFloat("Speed", 0f); Step(0.4f);
            a.SetInteger("SeatPose", 1); Step(0.5f); Expect("Row", "SeatPose 1"); NotRest("RowIdle");
            sb.AppendLine("RowIdle: cadera " + hips.position.ToString("F2") + " mano R " + socket.position.ToString("F2") + " punto mas bajo " + Low().ToString("F3"));
            a.SetFloat("Rowing", 1f); float zmin = 9, zmax = -9;
            for (int i = 0; i < 30; i++) { Step(.04f); zmin = Mathf.Min(zmin, socket.position.z); zmax = Mathf.Max(zmax, socket.position.z); }
            sb.AppendLine("Row: recorrido de la mano en z " + zmin.ToString("F2") + ".." + zmax.ToString("F2"));
            Check(zmax - zmin > .15f, "Row no mueve las manos");
            a.SetInteger("SeatPose", 2); Step(0.5f); Expect("Sit", "SeatPose 2"); NotRest("Sit");
            sb.AppendLine("Sit: cadera " + hips.position.ToString("F2") + " punto mas bajo " + Low().ToString("F3"));
            a.SetInteger("SeatPose", 3); Step(0.5f); Expect("Helm", "SeatPose 3"); NotRest("Helm");
            sb.AppendLine("Helm: manos " + handL.position.ToString("F2") + " " + handR.position.ToString("F2"));
            a.SetInteger("SeatPose", 0); Step(0.5f); Expect("Idle", "SeatPose 0");

            // Muerte
            a.SetTrigger("Die"); Step(0.3f); Expect("Die", "Die"); Step(4.5f);
            sb.AppendLine("Die: cadera " + hips.position.ToString("F2") + " cabeza " + head.position.ToString("F2"));
            Check(head.position.y < 0.6f, "Die: no cae al suelo");
            Step(2f); Expect("Idle", "despues de Die");
        }
        finally { Object.DestroyImmediate(baked); EditorSceneManager.ClosePreviewScene(scene); }
    }

    // ---------- capturas ----------
    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    class Stage
    {
        public UnityEngine.SceneManagement.Scene scene;
        public Camera cam;
        public List<GameObject> objs = new List<GameObject>();
    }

    static Stage NewStage(bool night, bool ground = true)
    {
        var st = new Stage { scene = EditorSceneManager.NewPreviewScene() };
        var sun = new GameObject("Sol");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = night ? Hex("#8FA8CC") : Hex("#FFE9CC");
        l.intensity = night ? 0.7f : 1.4f;
        l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(night ? 35f : 42f, night ? 150f : 200f, 0f);
        Add(st, sun);
        var fill = new GameObject("Relleno");
        var f = fill.AddComponent<Light>();
        f.type = LightType.Directional; f.color = night ? Hex("#2C3E5C") : Hex("#9FC3C9"); f.intensity = night ? 0.5f : 0.6f; f.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(20f, 20f, 0f);
        Add(st, fill);
        if (ground)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.localScale = new Vector3(6, 1, 6);
            var gm = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            gm.SetColor("_BaseColor", night ? Hex("#3A4556") : Hex("#CDB48A"));
            g.GetComponent<Renderer>().sharedMaterial = gm;
            Add(st, g);
        }
        var cg = new GameObject("Cam");
        st.cam = cg.AddComponent<Camera>();
        st.cam.clearFlags = CameraClearFlags.SolidColor;
        st.cam.backgroundColor = night ? Hex("#1E2A3C") : Hex("#8DB9C9");
        st.cam.scene = st.scene;
        Add(st, cg);
        return st;
    }

    static void Add(Stage st, GameObject go) { EditorSceneManager.MoveGameObjectToScene(go, st.scene); st.objs.Add(go); }

    static Animator Guard(Stage st, string id, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "_" + id + ".prefab"), st.scene);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        st.objs.Add(go);
        var a = go.GetComponent<Animator>();
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        a.Rebind();
        return a;
    }

    static void Pose(Animator a, string state, float t, int layer = 0, System.Action set = null)
    {
        a.Rebind();
        set?.Invoke();
        if (layer == 1) a.Play("Idle", 0, 0.3f);
        a.Play(state, layer, t);
        a.Update(0f);
        a.Update(0.0001f);   // con Update(0) la capa UpperBody no llega a aplicar el estado
    }

    static Texture2D Shot(Stage st, int w, int h)
    {
        foreach (var lg in st.objs.SelectMany(o => o.GetComponentsInChildren<LODGroup>())) lg.ForceLOD(0);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        st.cam.targetTexture = rt;
        bool prevAsync = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        for (int i = 0; i < 4; i++) st.cam.Render();   // los primeros renders de una escena nueva salen sin personajes
        ShaderUtil.allowAsyncCompilation = prevAsync;
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        st.cam.targetTexture = null;
        rt.Release(); Object.DestroyImmediate(rt);
        return tex;
    }

    static string Save(Texture2D tex, string file)
    {
        File.WriteAllBytes("docs/adjuntos/" + file, tex.EncodeToPNG());
        var s = file + " " + tex.width + "x" + tex.height;
        Object.DestroyImmediate(tex);
        return s;
    }

    static Texture2D Stack(Texture2D top, Texture2D bottom)
    {
        var t = new Texture2D(top.width, top.height + bottom.height, TextureFormat.RGB24, false);
        t.SetPixels(0, 0, bottom.width, bottom.height, bottom.GetPixels());
        t.SetPixels(0, bottom.height, top.width, top.height, top.GetPixels());
        t.Apply();
        Object.DestroyImmediate(top); Object.DestroyImmediate(bottom);
        return t;
    }

    static void Close(Stage st)
    {
        foreach (var o in st.objs) if (o != null) Object.DestroyImmediate(o);
        EditorSceneManager.ClosePreviewScene(st.scene);
    }

    static void Squash(Animator a)
    {
        var c = (MonoBehaviour)a.GetComponent("AttackSquashStretch");
        if (c != null) c.GetType().GetMethod("Apply").Invoke(c, null);
    }

    static void Hold(Animator a, string toolPath)
    {
        var socket = a.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hand_R_Socket");
        var tool = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(toolPath));
        tool.transform.SetParent(socket, false);
        tool.transform.localPosition = Vector3.zero; tool.transform.localRotation = Quaternion.identity;
    }

    // Rubber Hose (RH-06): los 4 colores con herramienta, de dia (frente 3/4 y espalda) y de noche (en movimiento)
    public static string CaptureRubberHose()
    {
        var log = new System.Text.StringBuilder();
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientLight);
        try
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Hex("#9FB4BC");
            var st = NewStage(false);
            st.objs[0].transform.rotation = Quaternion.Euler(38f, 50f, 0f);   // sol de lado y por delante: se ve el corte de la sombra
            var an = new List<Animator>();
            for (int i = 0; i < 4; i++) { var a = Guard(st, Ids[i], new Vector3((i - 1.5f) * 1.4f, 0, 0), 205f - i * 12f); Hold(a, RhTools[i]); an.Add(a); }
            st.cam.fieldOfView = 30f;
            st.cam.transform.position = new Vector3(0, 1.7f, -8.4f); st.cam.transform.LookAt(new Vector3(0, 1.0f, 0));
            foreach (var a in an) Pose(a, "Idle", 0.2f);
            Object.DestroyImmediate(Shot(st, 320, 160));   // calentamiento: la primera escena sale sin las variantes nuevas del shader
            var front = Shot(st, 1600, 720);
            // primer plano de las caras (para ver que el contorno no tapa la calavera)
            st.cam.fieldOfView = 9f;
            st.cam.transform.position = new Vector3(0, 1.6f, -8.4f); st.cam.transform.LookAt(new Vector3(0, 1.5f, 0));
            var faces = Shot(st, 1600, 420);
            log.AppendLine(Save(Stack(front, faces), "rh-guardafaro-dia.png") + " (arriba cuerpo entero, abajo caras)");
            Close(st);

            RenderSettings.ambientLight = Hex("#2C3E5C");
            st = NewStage(true);
            var poses = new (string state, float t, int layer, System.Action<Animator> set)[]
            {
                ("Idle", 0.2f, 0, null), ("Locomotion", 0.3f, 0, x => x.SetFloat("Speed", 1.2f)),
                ("Attack", 0.32f, 1, null), ("Attack", 0.45f, 1, null),
            };
            for (int i = 0; i < 4; i++)
            {
                var a = Guard(st, Ids[i], new Vector3((i - 1.5f) * 1.5f, 0, 0), i % 2 == 0 ? 160f : 115f);
                Hold(a, RhTools[i]);
                var p = poses[i];
                Pose(a, p.state, p.t, p.layer, p.set == null ? (System.Action)null : () => p.set(a));
                Squash(a);
            }
            st.cam.fieldOfView = 30f;
            st.cam.transform.position = new Vector3(0, 1.8f, -9f); st.cam.transform.LookAt(new Vector3(0, 1.0f, 0));
            log.AppendLine(Save(Shot(st, 1600, 800), "rh-guardafaro-noche.png") + " (Idle, Walk, anticipacion y impacto del golpe)");
            Close(st);
        }
        finally
        {
            RenderSettings.ambientMode = amb.ambientMode; RenderSettings.ambientLight = amb.ambientLight;
        }
        return log.ToString();
    }

    public static string Capture()
    {
        var log = new System.Text.StringBuilder();
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientLight);
        try
        {
            // 4 colores de dia: frente (arriba) y espalda (abajo)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Hex("#9FB4BC");
            var st = NewStage(false);
            var an = new List<Animator>();
            for (int i = 0; i < 4; i++) an.Add(Guard(st, Ids[i], new Vector3((i - 1.5f) * 1.35f, 0, 0), 180f + (15f - i * 10f)));
            st.cam.fieldOfView = 30f;
            st.cam.transform.position = new Vector3(0, 1.7f, -8.2f); st.cam.transform.LookAt(new Vector3(0, 1.0f, 0));
            foreach (var a in an) Pose(a, "Idle", 0.2f);
            var front = Shot(st, 1600, 700);
            for (int i = 0; i < 4; i++) an[i].transform.rotation = Quaternion.Euler(0f, 15f - i * 10f, 0f);
            foreach (var a in an) Pose(a, "Idle", 0.2f);
            var back = Shot(st, 1600, 700);
            log.AppendLine(Save(Stack(front, back), "guardafaro-tripo.png"));
            Close(st);

            // De noche: Idle, Walk, Run y golpe
            RenderSettings.ambientLight = Hex("#2C3E5C");
            st = NewStage(true);
            an.Clear();
            var poses = new (string state, float t, int layer, System.Action<Animator> set)[]
            {
                ("Idle", 0.2f, 0, null), ("Locomotion", 0.3f, 0, x => x.SetFloat("Speed", 1.2f)),
                ("Locomotion", 0.25f, 0, x => x.SetFloat("Speed", 7f)), ("Attack", 0.3f, 1, null),
            };
            for (int i = 0; i < 4; i++)
            {
                var a = Guard(st, Ids[i], new Vector3((i - 1.5f) * 1.5f, 0, 0), i % 2 == 0 ? 160f : 110f);
                var p = poses[i];
                Pose(a, p.state, p.t, p.layer, p.set == null ? (System.Action)null : () => p.set(a));
            }
            st.cam.fieldOfView = 30f;
            st.cam.transform.position = new Vector3(0, 1.8f, -9f); st.cam.transform.LookAt(new Vector3(0, 1.0f, 0));
            log.AppendLine(Save(Shot(st, 1600, 800), "guardafaro-tripo-noche.png"));
            Close(st);

            // Poses: SwimIdle, Swim, Row, Sit, Helm, Hit, Die
            RenderSettings.ambientLight = Hex("#9FB4BC");
            st = NewStage(false);
            var list = new (string state, float t, int layer, System.Action<Animator> set, float y)[]   // y: sin uso
            {
                ("Swim", 0.3f, 0, x => { x.SetBool("IsSwimming", true); }, -1.3f), ("Swim", 0.3f, 0, x => { x.SetBool("IsSwimming", true); x.SetFloat("Speed", 2f); }, -1.3f),
                ("Row", 0.3f, 0, x => { x.SetInteger("SeatPose", 1); x.SetFloat("Rowing", 1f); }, 0f), ("Sit", 0.3f, 0, x => x.SetInteger("SeatPose", 2), 0f),
                ("Helm", 0.3f, 0, x => x.SetInteger("SeatPose", 3), 0f), ("Hit", 0.25f, 1, null, 0f), ("Die", 0.9f, 0, null, 0f),
            };
            for (int i = 0; i < list.Length; i++)
            {
                var a = Guard(st, Ids[i % 4], new Vector3((i - 3f) * 1.25f, 0, 0), 110f);
                var p = list[i];
                Pose(a, p.state, p.t, p.layer, p.set == null ? (System.Action)null : () => p.set(a));
            }
            st.cam.fieldOfView = 30f;
            st.cam.transform.position = new Vector3(0, 2.2f, -11f); st.cam.transform.LookAt(new Vector3(0, 0.9f, 0));
            log.AppendLine(Save(Shot(st, 1800, 700), "guardafaro-tripo-poses.png") + " (SwimIdle, Swim, Row, Sit, Helm, Hit, Die)");
            Close(st);

            // Herramientas y armas en la mano: reposo (arriba) e impacto del golpe (abajo)
            st = NewStage(false);
            an.Clear();
            for (int i = 0; i < Tools.Length; i++)
            {
                var a = Guard(st, "P1_Rojo", new Vector3((i - 3f) * 1.3f, 0, 0), 100f);
                var socket = a.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hand_R_Socket");
                var tool = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Tools[i]));
                tool.transform.SetParent(socket, false);
                tool.transform.localPosition = Vector3.zero; tool.transform.localRotation = Quaternion.identity;
                an.Add(a);
            }
            st.cam.fieldOfView = 26f;
            st.cam.transform.position = new Vector3(0, 1.9f, -10.5f); st.cam.transform.LookAt(new Vector3(0, 1.1f, 0));
            foreach (var a in an) Pose(a, "Idle", 0.2f);
            var rest = Shot(st, 1800, 520);
            foreach (var a in an) Pose(a, "Attack", 0.45f, 1);
            var hit = Shot(st, 1800, 520);
            log.AppendLine(Save(Stack(rest, hit), "guardafaro-tripo-herramientas.png") + " (arriba reposo, abajo impacto)");
            Close(st);
        }
        finally
        {
            RenderSettings.ambientMode = amb.ambientMode; RenderSettings.ambientLight = amb.ambientLight;
        }
        return log.ToString();
    }
}
