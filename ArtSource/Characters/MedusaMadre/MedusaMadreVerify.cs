// Faro a la Deriva - F3-13 (modelo de Blender: 2026-11-24). Verificacion de la Medusa Madre y de Vela: parametros, estados y capas del Animator,
// prefabs (solo visuales: sin red, colliders ni scripts), triangulos, medidas, materiales, luces, puntos hijos y
// simulacion del Animator. Solo lee: la simulacion usa una escena de previsualizacion que se cierra al terminar.
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/MedusaMadre/MedusaMadreVerify.cs" --entry "MedusaMadreVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MedusaMadreVerify
{
    const string MedusaPath = "Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab";
    const string VelaPath = "Assets/_Game/Prefabs/Characters/Vela_Visual.prefab";

    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        Check(sb, MedusaPath, 15000, new[] { "Speed:Float", "IsGrounded:Bool", "Attack:Trigger", "Summon:Trigger", "Hit:Trigger", "Stunned:Bool", "PhaseChange:Trigger", "Phase2:Bool", "Die:Trigger" },
            new[] { "Model/Root/Bell/BeamTarget", "Model/Root/Core/WeakPoint", "Model/Root/Core/SummonOrigin",
                "Model/Root/TentacleL/TentacleL_1/TentacleL_2/TentacleL_Tip/Hitbox_TentacleL",
                "Model/Root/TentacleR/TentacleR_1/TentacleR_2/TentacleR_Tip/Hitbox_TentacleR", "Model/SlamTarget_L", "Model/SlamTarget_R" });
        SimMedusa(sb);
        SlamCheck(sb);
        Check(sb, VelaPath, 5000, new[] { "Speed:Float", "Talking:Bool", "Point:Trigger", "Happy:Trigger", "Scared:Bool" },
            new[] { "Model/Root/Light", "Model/Root/SpeechAnchor", "Model/Root/TrailAnchor" });
        SimVela(sb);
        var m2 = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre_Fase2.mat");
        sb.AppendLine("Fase2 mat: " + m2.shader.name + " core=#" + ColorUtility.ToHtmlStringRGB(m2.GetColor("_CoreColor")) + " x" + m2.GetFloat("_CoreIntensity")
            + " body=#" + ColorUtility.ToHtmlStringRGB(m2.GetColor("_BodyColor")) + " hit/stun/dis=" + m2.GetFloat("_HitFlash") + "/" + m2.GetFloat("_Stunned") + "/" + m2.GetFloat("_Dissolve"));
        return sb.ToString();
    }

    static void Check(System.Text.StringBuilder sb, string path, int maxTris, string[] wantParams, string[] anchors)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        sb.AppendLine("== " + go.name);
        var anim = go.GetComponent<Animator>();
        var ac = anim.runtimeAnimatorController as AnimatorController;
        var ps = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        var missing = wantParams.Where(p => !ps.Contains(p)).ToArray();
        sb.AppendLine("Params: " + string.Join(", ", ps) + (missing.Length > 0 ? "  FALTAN: " + string.Join(",", missing) : "  OK"));
        foreach (var layer in ac.layers)
        {
            var sm = layer.stateMachine;
            sb.AppendLine("Capa " + layer.name + " peso=" + layer.defaultWeight + " " + layer.blendingMode + " default=" + sm.defaultState.name);
            foreach (var cs in sm.states)
            {
                var st = cs.state;
                string motion = st.motion is BlendTree bt ? "BlendTree(" + bt.blendParameter + ": " + string.Join(", ", bt.children.Select(c => c.motion.name + "@" + c.threshold + "x" + c.timeScale)) + ")"
                    : st.motion.name + (((AnimationClip)st.motion).isLooping ? " loop" : "") + " " + ((AnimationClip)st.motion).length.ToString("0.00") + "s";
                sb.AppendLine("  " + st.name + " -> " + motion + " | " + string.Join("; ", st.transitions.Select(t => t.destinationState.name + "[" + string.Join(",", t.conditions.Select(c => c.parameter + " " + c.mode)) + (t.hasExitTime ? " exit" + t.exitTime : "") + "]")));
            }
        }
        var comps = go.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct().OrderBy(n => n);
        // Mallas fijas (MeshFilter) y con huesos (SkinnedMeshRenderer, modelo de Blender). Con LOD Group cuenta el LOD0.
        var mfs = go.GetComponentsInChildren<MeshFilter>(true).Select(f => (mesh: f.sharedMesh, t: f.transform))
            .Concat(go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => (mesh: r.sharedMesh, t: r.transform))).ToArray();
        var lodGroup = go.GetComponentInChildren<LODGroup>(true);
        var lod0 = lodGroup != null ? lodGroup.GetLODs()[0].renderers : null;
        int tris = mfs.Where(f => lod0 == null || lod0.Any(r => r != null && r.transform == f.t)).Sum(f => f.mesh.triangles.Length / 3);
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (lodGroup != null)
            sb.AppendLine("LOD Group: " + string.Join(" | ", lodGroup.GetLODs().Select((l, i) => "LOD" + i + " " + l.screenRelativeTransitionHeight.ToString("0.###") + " " + string.Join(",", l.renderers.Select(r => r.name + " " + ((r as SkinnedMeshRenderer)?.sharedMesh ?? r.GetComponent<MeshFilter>()?.sharedMesh).triangles.Length / 3 + " tris")))));
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var bw = smr.sharedMesh.GetAllBoneWeights();
            var per = smr.sharedMesh.GetBonesPerVertex();
            sb.AppendLine("  Huesos " + smr.name + ": " + smr.bones.Length + " (raiz " + (smr.rootBone ? smr.rootBone.name : "-") + "), max por vertice " + (per.Length > 0 ? per.Max() : 0) + ", nulos " + smr.bones.Count(b => b == null) + ", bindposes " + smr.sharedMesh.bindposeCount);
        }
        var b = new Bounds(); bool first = true; int nan = 0;
        foreach (var f in mfs)
            foreach (var v in f.mesh.vertices)
            {
                if (float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)) { nan++; continue; }
                var p = f.t.localToWorldMatrix.MultiplyPoint3x4(v);
                if (f.t.lossyScale.sqrMagnitude < 1e-6f) continue; // puas de la fase 2 (escala 0)
                if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
            }
        sb.AppendLine("Componentes: " + string.Join(", ", comps));
        sb.AppendLine("Tris=" + tris + " (max " + maxTris + (tris <= maxTris ? ", OK" : ", EXCEDE") + ") renderers=" + rends.Length + " NaN=" + nan
            + " min=" + b.min.ToString("F2") + " max=" + b.max.ToString("F2") + " size=" + b.size.ToString("F2"));
        sb.AppendLine("Animator: culling=" + anim.cullingMode + " rootMotion=" + anim.applyRootMotion);
        sb.AppendLine("Sombras: proyecta=" + string.Join("/", rends.Select(r => r.shadowCastingMode.ToString()).Distinct()) + " recibe=" + string.Join("/", rends.Select(r => r.receiveShadows.ToString()).Distinct()));
        foreach (var m in rends.Select(r => r.sharedMaterial).Distinct())
            sb.AppendLine("Material " + m.name + " shader=" + m.shader.name + " soportado=" + m.shader.isSupported + " errores=" + ShaderUtil.GetShaderMessages(m.shader).Length + " instancing=" + m.enableInstancing
                + (m.HasProperty("_CoreColor") ? " core=#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_CoreColor")) + " x" + m.GetFloat("_CoreIntensity") + " hit/stun/dis=" + m.GetFloat("_HitFlash") + "/" + m.GetFloat("_Stunned") + "/" + m.GetFloat("_Dissolve") : "")
                + (m.HasProperty("_Intensity") ? " color=#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_Color")) + " x" + m.GetFloat("_Intensity") : ""));
        foreach (var l in go.GetComponentsInChildren<Light>(true))
            sb.AppendLine("Luz " + l.name + " " + l.type + " #" + ColorUtility.ToHtmlStringRGB(l.color) + " int=" + l.intensity + " rango=" + l.range + " sombras=" + l.shadows);
        sb.AppendLine("Luces: " + go.GetComponentsInChildren<Light>(true).Length);
        foreach (var f in mfs)
        {
            var cols = f.mesh.colors;
            sb.AppendLine("  " + f.t.name + " tris=" + f.mesh.triangles.Length / 3 + " colores=" + (cols.Length == f.mesh.vertexCount) + " R>0.99=" + cols.Count(c => c.r > 0.99f) + " R parcial=" + cols.Count(c => c.r > 0.2f && c.r < 0.99f));
        }
        foreach (var a in anchors)
        {
            var t = go.transform.Find(a);
            sb.AppendLine("  Punto " + a + " = " + (t ? t.position.ToString("F2") : "FALTA"));
        }
    }

    static void SimMedusa(System.Text.StringBuilder sb)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MedusaPath), scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var ac = (AnimatorController)a.runtimeAnimatorController;
            string S(int layer = 0) => ac.layers[layer].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(layer).shortNameHash).state.name;
            void Step(float t) { for (int i = 0; i < Mathf.CeilToInt(t / 0.05f); i++) a.Update(0.05f); }
            var spikes = inst.transform.Find("Model/Root/Bell/Spikes");
            Step(0.2f); sb.Append("Sim: inicio=" + S() + "/" + S(1) + " puas=" + spikes.localScale.x.ToString("0.00"));
            a.SetFloat("Speed", 1.5f); Step(0.6f); sb.Append(" | Speed1,5=" + S());
            a.SetTrigger("Attack"); Step(0.3f); sb.Append(" | Attack=" + S());
            Step(3f); sb.Append(" | fin ataque=" + S());
            a.SetFloat("Speed", 0f); Step(0.6f); sb.Append(" | Speed0=" + S());
            a.SetTrigger("Summon"); Step(0.3f); sb.Append(" | Summon=" + S());
            Step(2f); sb.Append(" | fin invocar=" + S());
            a.SetTrigger("Hit"); Step(0.1f); sb.Append(" | Hit=" + S());
            Step(0.8f); sb.Append(" | fin golpe=" + S());
            a.SetBool("Stunned", true); Step(0.4f); sb.Append(" | Stunned=" + S());
            a.SetTrigger("Attack"); Step(0.4f); sb.Append(" | Attack aturdida=" + S()); a.ResetTrigger("Attack");
            a.SetBool("Stunned", false); Step(0.6f); sb.Append(" | fin aturdida=" + S());
            a.SetBool("Phase2", true); a.SetTrigger("PhaseChange"); Step(0.4f); sb.Append(" | PhaseChange=" + S() + "/" + S(1));
            Step(2.8f); sb.Append(" | fin cambio=" + S() + "/" + S(1) + " puas=" + spikes.localScale.x.ToString("0.00"));
            a.SetTrigger("Attack"); Step(0.3f); sb.Append(" | Attack F2=" + S() + "/" + S(1));
            Step(2.2f);
            a.SetTrigger("Die"); Step(0.3f); sb.Append(" | Die=" + S());
            a.SetTrigger("Hit"); a.SetBool("Stunned", true); a.SetTrigger("PhaseChange"); a.SetFloat("Speed", 3f); Step(3.5f);
            sb.AppendLine(" | tras morir=" + S() + " rootY=" + inst.transform.InverseTransformPoint(inst.transform.Find("Model/Root").position).y.ToString("0.0"));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    // Modelo de Blender: el clip Attack debe dejar la articulacion TentacleL_Tip (donde el tentaculo cruza la altura de la
    // cubierta) sobre SlamTarget a 1,0 s y mantener los tentaculos sobre la cubierta hasta 2,4 s.
    static void SlamCheck(System.Text.StringBuilder sb)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MedusaPath), scene);
            var clip = ((AnimatorController)inst.GetComponent<Animator>().runtimeAnimatorController).animationClips.First(c => c.name == "MedusaMadre_Attack");
            var root = inst.transform;
            sb.Append("Golpe (clip " + clip.length.ToString("0.00") + " s):");
            foreach (var t in new[] { 0.8f, 1.0f, 1.7f, 2.4f, 2.7f })
            {
                clip.SampleAnimation(inst, t);
                foreach (var side in new[] { "L", "R" })
                {
                    var joint = root.Find("Model/Root/Tentacle" + side + "/Tentacle" + side + "_1/Tentacle" + side + "_2/Tentacle" + side + "_Tip");
                    var target = root.Find("Model/SlamTarget_" + side).position;
                    var hit = root.Find("Model/Root/Tentacle" + side + "/Tentacle" + side + "_1/Tentacle" + side + "_2/Tentacle" + side + "_Tip/Hitbox_Tentacle" + side).position;
                    sb.Append(" | t=" + t.ToString("0.0") + " " + side + " articulacion " + joint.position.ToString("F2") + " a " + Vector3.Distance(joint.position, target).ToString("0.00") + " m del SlamTarget, maza " + hit.ToString("F2"));
                }
            }
            sb.AppendLine();
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    static void SimVela(System.Text.StringBuilder sb)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VelaPath), scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var ac = (AnimatorController)a.runtimeAnimatorController;
            var light = inst.GetComponentInChildren<Light>();
            string S() => ac.layers[0].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(0).shortNameHash).state.name;
            void Step(float t) { for (int i = 0; i < Mathf.CeilToInt(t / 0.05f); i++) a.Update(0.05f); }
            Step(0.2f); sb.Append("Sim: inicio=" + S() + " luz=" + light.intensity.ToString("0.00"));
            a.SetBool("Talking", true); Step(0.5f); sb.Append(" | Talking=" + S() + " luz=" + light.intensity.ToString("0.00"));
            a.SetTrigger("Point"); Step(0.3f); sb.Append(" | Point=" + S());
            Step(1.2f); sb.Append(" | fin senalar=" + S());
            a.SetBool("Talking", false); a.SetFloat("Speed", 3f); Step(0.4f); sb.Append(" | vuela=" + S());
            a.SetBool("Talking", true); Step(0.4f); sb.Append(" | habla volando=" + S());
            a.SetFloat("Speed", 0f); Step(0.4f); sb.Append(" | se para=" + S());
            a.SetBool("Talking", false); Step(0.4f); sb.Append(" | calla=" + S());
            a.SetTrigger("Happy"); Step(0.3f); sb.Append(" | Happy=" + S());
            Step(1.4f); sb.Append(" | fin contenta=" + S());
            a.SetBool("Scared", true); Step(0.3f); sb.Append(" | Scared=" + S() + " luz=" + light.intensity.ToString("0.00"));
            a.SetTrigger("Point"); Step(0.3f); sb.Append(" | Point asustada=" + S()); a.ResetTrigger("Point");
            a.SetBool("Scared", false); Step(0.4f); sb.AppendLine(" | fin susto=" + S());
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
