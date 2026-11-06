// Faro a la Deriva - F3-02. Verificacion de los ecos (Chispa Gris y Trepador): parametros y estados del Animator,
// prefabs (solo visuales: sin red, colliders ni scripts), triangulos, medidas, sombras, material Eco_Niebla,
// colores de vertice (mascara de nucleo) y simulacion del Animator. Solo lee: la simulacion usa una escena de
// previsualizacion que se cierra al terminar (no toca la escena abierta). Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Ecos/EcosVerify.cs" --entry "EcosVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EcosVerify
{
    static readonly (string id, int maxTris)[] Ecos = { ("ChispaGris", 1500), ("Trepador", 3000) };
    static readonly string[] Params = { "Speed:Float", "IsGrounded:Bool", "Attack:Trigger", "Hit:Trigger", "Stunned:Bool", "Die:Trigger" };
    static readonly string[] MatProps = { "_BodyColor", "_EdgeColor", "_CoreColor", "_CoreIntensity", "_FresnelStrength", "_FrayAmount", "_HitFlash", "_Stunned", "_Dissolve", "_FogLimitBody", "_FogLimitCore" };

    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader");
        sb.AppendLine("Shader " + shader.name + " soportado=" + shader.isSupported + " errores=" + ShaderUtil.GetShaderMessages(shader).Length + " pasadas=" + shader.passCount
            + " (" + string.Join(",", Enumerable.Range(0, shader.passCount).Select(i => shader.FindPassTagValue(i, new UnityEngine.Rendering.ShaderTagId("LightMode")).name)) + ")");

        foreach (var (id, maxTris) in Ecos)
        {
            sb.AppendLine("== " + id);
            var path = "Assets/_Game/Prefabs/Enemies/" + id + "_Visual.prefab";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var anim = go.GetComponent<Animator>();
            var ac = anim.runtimeAnimatorController as AnimatorController;

            // Parametros
            var ps = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
            var missing = Params.Where(p => !ps.Contains(p)).ToArray();
            sb.AppendLine("Params: " + string.Join(", ", ps) + (missing.Length > 0 ? "  FALTAN: " + string.Join(",", missing) : "  OK"));

            // Estados y transiciones
            var sm = ac.layers[0].stateMachine;
            sb.AppendLine("Default: " + sm.defaultState.name + " anyState=" + sm.anyStateTransitions.Length);
            foreach (var cs in sm.states)
            {
                var st = cs.state;
                string motion = st.motion is BlendTree bt ? "BlendTree(" + bt.blendParameter + ": " + string.Join(", ", bt.children.Select(c => c.motion.name + "@" + c.threshold + "x" + c.timeScale)) + ")" : st.motion.name + (((AnimationClip)st.motion).isLooping ? " loop" : "") + " " + ((AnimationClip)st.motion).length.ToString("0.00") + "s";
                sb.AppendLine("  " + st.name + " -> " + motion + " | " + string.Join("; ", st.transitions.Select(t => t.destinationState.name + "[" + string.Join(",", t.conditions.Select(c => c.parameter + " " + c.mode + (c.mode == AnimatorConditionMode.Greater || c.mode == AnimatorConditionMode.Less ? " " + c.threshold : ""))) + (t.hasExitTime ? " exit" + t.exitTime : "") + "]")));
            }

            // Prefab: componentes, triangulos, medidas, sombras, material
            var comps = go.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct().OrderBy(n => n);
            var mfs = go.GetComponentsInChildren<MeshFilter>(true);
            int tris = mfs.Sum(f => f.sharedMesh.triangles.Length / 3);
            var rends = go.GetComponentsInChildren<MeshRenderer>(true);
            var b = new Bounds(); bool first = true;
            foreach (var f in mfs)
                foreach (var v in f.sharedMesh.vertices)
                {
                    var p = f.transform.localToWorldMatrix.MultiplyPoint3x4(v);
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            sb.AppendLine("Componentes: " + string.Join(", ", comps));
            sb.AppendLine("Tris=" + tris + " (max " + maxTris + (tris <= maxTris ? ", OK" : ", EXCEDE") + ") renderers=" + rends.Length
                + " alto=" + b.max.y.ToString("0.00") + " ancho=" + b.size.x.ToString("0.00") + " largo=" + b.size.z.ToString("0.00") + " suelo=" + b.min.y.ToString("0.00")
                + " zFrente=" + b.max.z.ToString("0.00") + " zAtras=" + b.min.z.ToString("0.00"));
            sb.AppendLine("Animator: culling=" + anim.cullingMode + " rootMotion=" + anim.applyRootMotion + " controller=" + ac.name);
            sb.AppendLine("Sombras: proyecta=" + string.Join("/", rends.Select(r => r.shadowCastingMode.ToString()).Distinct()) + " recibe=" + string.Join("/", rends.Select(r => r.receiveShadows.ToString()).Distinct()));
            var mats = rends.Select(r => r.sharedMaterial).Distinct().ToArray();
            foreach (var m in mats)
            {
                var miss = MatProps.Where(p => !m.HasProperty(p)).ToArray();
                sb.AppendLine("Material " + m.name + " shader=" + m.shader.name + " instancing=" + m.enableInstancing + " queue=" + m.renderQueue
                    + " core=#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_CoreColor")) + " x" + m.GetFloat("_CoreIntensity")
                    + " cuerpo=#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_BodyColor")) + " fresnel=" + m.GetFloat("_FresnelStrength")
                    + " hit/stun/dissolve=" + m.GetFloat("_HitFlash") + "/" + m.GetFloat("_Stunned") + "/" + m.GetFloat("_Dissolve")
                    + (miss.Length > 0 ? " FALTAN " + string.Join(",", miss) : ""));
            }
            // Mascara de nucleo en color de vertice
            foreach (var f in mfs)
            {
                var cols = f.sharedMesh.colors;
                sb.AppendLine("  Malla " + f.sharedMesh.name + " tris=" + f.sharedMesh.triangles.Length / 3 + " colores=" + (cols.Length == f.sharedMesh.vertexCount) + " verticesNucleo=" + cols.Count(c => c.r > 0.99f) + " chispas=" + cols.Count(c => c.r > 0.2f && c.r < 0.99f));
            }
            var anchor = go.transform.Find("Model/Root/Body/CoreAnchor");
            sb.AppendLine("CoreAnchor=" + (anchor ? anchor.position.ToString("F2") : "FALTA"));

            Simulate(go, sm, sb);
        }
        return sb.ToString();
    }

    static void Simulate(GameObject prefab, AnimatorStateMachine sm, System.Text.StringBuilder sb)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            string S() => sm.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(0).shortNameHash).state.name;
            void Step(float t) { for (int i = 0; i < Mathf.CeilToInt(t / 0.05f); i++) a.Update(0.05f); }
            Step(0.2f); sb.Append("Sim: inicio=" + S());
            a.SetFloat("Speed", 3f); Step(0.4f); sb.Append(" | Speed3=" + S());
            a.SetTrigger("Attack"); Step(0.15f); sb.Append(" | Attack=" + S());
            Step(1f); sb.Append(" | fin ataque=" + S());
            a.SetFloat("Speed", 0f); Step(0.4f); sb.Append(" | Speed0=" + S());
            a.SetTrigger("Hit"); Step(0.1f); sb.Append(" | Hit=" + S());
            Step(0.6f); sb.Append(" | fin golpe=" + S());
            a.SetBool("Stunned", true); Step(0.3f); sb.Append(" | Stunned=" + S());
            a.SetTrigger("Attack"); Step(0.3f); sb.Append(" | Attack aturdido=" + S());
            a.ResetTrigger("Attack");
            a.SetTrigger("Hit"); Step(0.1f); sb.Append(" | Hit aturdido=" + S());
            Step(0.6f); sb.Append(" | fin golpe aturdido=" + S());
            a.SetBool("Stunned", false); Step(0.4f); sb.Append(" | fin aturdido=" + S());
            a.SetFloat("Speed", 0.1f); Step(0.4f); sb.Append(" | Speed0,1=" + S());
            a.SetTrigger("Die"); Step(0.2f); sb.Append(" | Die=" + S());
            a.SetTrigger("Hit"); a.SetBool("Stunned", true); a.SetFloat("Speed", 4f); Step(1.5f); sb.AppendLine(" | tras morir (Hit, Stunned, Speed)=" + S());
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
