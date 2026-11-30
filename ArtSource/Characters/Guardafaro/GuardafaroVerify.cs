// OBSOLETO: comprueba el placeholder; el modelo actual es el de Tripo (GuardafaroTripoVerify.cs).
// Faro a la Deriva - F1-02. Verificacion del guardafaros: parametros y estados del Animator, prefabs y variantes,
// triangulos, keywords de materiales, overrides de material, paletas BC7 (colores exactos) y simulacion del Animator.
// Solo lee (instancia temporal que se destruye). Ejecutar con:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroVerify.cs" --entry "GuardafaroVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class GuardafaroVerify
{
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro.controller");
        sb.AppendLine("Params: " + string.Join(", ", ac.parameters.Select(p => p.name + ":" + p.type + (p.type == AnimatorControllerParameterType.Bool ? "=" + p.defaultBool : ""))));
        var sm = ac.layers[0].stateMachine;
        sb.AppendLine("Default: " + sm.defaultState.name);
        foreach (var cs in sm.states)
        {
            var st = cs.state;
            string motion = st.motion is BlendTree bt ? "BlendTree(" + bt.blendParameter + ": " + string.Join(", ", bt.children.Select(c => c.motion.name + "@" + c.threshold)) + ")" : st.motion.name;
            sb.AppendLine("State " + st.name + " -> " + motion + " | " + string.Join("; ", st.transitions.Select(t => t.destinationState.name + "[" + string.Join(",", t.conditions.Select(c => c.parameter + " " + c.mode + " " + c.threshold)) + (t.hasExitTime ? " exit" + t.exitTime : "") + "]")));
        }

        string[] ids = { "", "_P1_Rojo", "_P2_Verde", "_P3_Violeta", "_P4_Hueso" };
        foreach (var id in ids)
        {
            var path = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual" + id + ".prefab";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var type = PrefabUtility.GetPrefabAssetType(go);
            var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
            var mats = go.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sharedMaterial.name).Distinct();
            int tris = go.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3);
            var bounds = new Bounds();
            bool first = true;
            var anim = go.GetComponent<Animator>();
            foreach (var r in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var b = r.sharedMesh.bounds;
                var m = r.transform.localToWorldMatrix;
                foreach (var c in new[] { b.min, b.max, new Vector3(b.min.x, b.max.y, b.min.z), new Vector3(b.max.x, b.min.y, b.max.z) })
                {
                    var p = m.MultiplyPoint3x4(c);
                    if (first) { bounds = new Bounds(p, Vector3.zero); first = false; } else bounds.Encapsulate(p);
                }
            }
            sb.AppendLine(path.Substring(path.LastIndexOf('/') + 1) + " type=" + type + " base=" + (src ? src.name : "-") + " mats=" + string.Join("/", mats) + " tris=" + tris + " altura=" + bounds.max.y.ToString("0.00") + " min=" + bounds.min.y.ToString("0.00") + " anim=" + (anim && anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "NONE") + " rootMotion=" + (anim ? anim.applyRootMotion.ToString() : "-"));
        }

        // Materiales: keywords y estado guardado
        string[] vids = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };
        foreach (var id in vids)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_" + id + ".mat");
            sb.AppendLine("Mat " + id + " shader=" + mat.shader.name + " kw=[" + string.Join(",", mat.shaderKeywords) + "] specHighlights=" + mat.GetFloat("_SpecularHighlights") + " dirty=" + EditorUtility.IsDirty(mat) + " instancing=" + mat.enableInstancing);
        }
        // Overrides de material en las variantes
        foreach (var id in vids)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Guardafaro_Visual_" + id + ".prefab");
            var mods = PrefabUtility.GetPropertyModifications(go);
            int matMods = mods.Count(m => m.propertyPath.StartsWith("m_Materials") && m.objectReference != null && m.objectReference.name == "Guardafaro_" + id);
            int ctrlMods = mods.Count(m => m.propertyPath == "m_Controller");
            sb.AppendLine("Variante " + id + " overridesMaterial=" + matMods + "/7 overridesController=" + ctrlMods);
        }
        // Paletas: formato y colores exactos tras comprimir
        string[][] expect = {
            new[] { "#C0392B", "#7A2219" }, new[] { "#4FAE5A", "#2E6B37" }, new[] { "#8E6AD6", "#5A3E96" }, new[] { "#EDE6D6", "#8A7F70" } };
        string[] common = { "#3B3F47", "#4A3528", "#8F7650", "#C68E6A" };
        for (int vi = 0; vi < 4; vi++)
        {
            var tpath = "Assets/_Game/Art/Characters/Guardafaro/Textures/Guardafaro_Paleta_" + vids[vi] + ".png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tpath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tpath);
            var ps = ti.GetPlatformTextureSettings("Standalone");
            var rt = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var rd = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            rd.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); rd.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            string[] cells = { expect[vi][0], expect[vi][1], common[0], common[1], common[2], common[3] };
            int bad = 0; var detail = new System.Text.StringBuilder();
            for (int c = 0; c < cells.Length; c++)
            {
                int cx = c % 4, cy = c / 4;
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                {
                    var px = rd.GetPixel(cx * 16 + x, 63 - (cy * 16 + y));
                    var hex = "#" + ColorUtility.ToHtmlStringRGB(px);
                    if (hex != cells[c]) { bad++; if (detail.Length < 120) detail.Append(cells[c] + "->" + hex + " "); }
                }
            }
            Object.DestroyImmediate(rd);
            sb.AppendLine("Paleta " + vids[vi] + " format=" + tex.format + " override=" + ps.overridden + "/" + ps.format + " compresion=" + ti.textureCompression + " pixelesDistintos=" + bad + " " + detail);
        }

        // Prueba del Animator en modo edicion
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab"));
        try
        {
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            string S() => sm.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(0).shortNameHash).state.name;
            void Step(float t) { for (int i = 0; i < (int)(t / 0.05f); i++) a.Update(0.05f); }
            Step(0.2f); sb.Append("Sim: inicio=" + S());
            a.SetFloat("Speed", 3.5f); Step(0.5f); sb.Append(" | Speed3.5=" + S());
            a.SetTrigger("Jump"); Step(0.15f); sb.Append(" | Jump=" + S());
            a.SetBool("IsGrounded", false); Step(0.6f); sb.Append(" | aire=" + S());
            a.SetBool("IsGrounded", true); a.SetFloat("Speed", 0f); Step(0.4f); sb.Append(" | aterriza=" + S());
            a.SetBool("IsGrounded", false); Step(0.4f); sb.Append(" | borde=" + S());
            a.SetBool("IsGrounded", true); a.SetFloat("Speed", 5f); Step(0.4f); sb.Append(" | aterriza corriendo=" + S());
            a.SetBool("IsGrounded", false); Step(0.4f); a.SetFloat("Speed", 0.1f); a.SetBool("IsGrounded", true); Step(0.4f); sb.AppendLine(" | aterriza con Speed=0,1 -> " + S());
        }
        finally { Object.DestroyImmediate(inst); }
        return sb.ToString();
    }

    // Nado, golpe y socket (GuardafaroBuilder.RunSwimAttack). Simula en una escena de previsualizacion (no ensucia
    // la escena abierta). Ejecutar con --entry "GuardafaroVerify.RunSwimAttack".
    // Agua al flotar: PlayerConfig.swimFloatDepth (1,3 m sobre los pies).
    public static string RunSwimAttack()
    {
        var sb = new System.Text.StringBuilder();
        const float water = 1.3f;
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro.controller");
        sb.AppendLine("Params: " + string.Join(", ", ac.parameters.Select(p => p.name + ":" + p.type)));
        for (int li = 0; li < ac.layers.Length; li++)
        {
            var layer = ac.layers[li];
            sb.AppendLine("Capa " + li + " " + layer.name + " peso=" + layer.defaultWeight + " modo=" + layer.blendingMode + " mascara=" + (layer.avatarMask ? layer.avatarMask.name : "-"));
            foreach (var cs in layer.stateMachine.states)
            {
                var st = cs.state;
                string motion = st.motion is BlendTree bt ? "BlendTree(" + bt.blendParameter + ": " + string.Join(", ", bt.children.Select(c => c.motion.name + "@" + c.threshold + "x" + c.timeScale)) + ")" : st.motion ? st.motion.name : "(vacio)";
                sb.AppendLine("  " + st.name + " -> " + motion + " WD=" + st.writeDefaultValues + " | " + string.Join("; ", st.transitions.Select(t => t.destinationState.name + "[" + string.Join(",", t.conditions.Select(c => c.parameter + " " + c.mode + " " + c.threshold)) + (t.hasExitTime ? " exit" + t.exitTime : "") + "]")));
            }
        }
        var attackClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro_Attack.anim");
        sb.AppendLine("Attack: " + attackClip.length.ToString("0.000") + " s, eventos: " + string.Join(", ", AnimationUtility.GetAnimationEvents(attackClip).Select(e => e.functionName + "@" + e.time.ToString("0.000"))));

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P2_Verde.prefab");
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var socket = inst.transform.Find("Model/Hips/Torso/Arm_R/Hand_R_Socket");
            sb.AppendLine("Socket en variante: " + (socket ? "si" : "NO") + ", eventos: " + (inst.GetComponent("CharacterAnimationEvents") ? "si" : "NO"));
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var t = inst.transform;
            Transform F(string p) => t.Find(p);
            var torso = F("Model/Hips/Torso"); var head = F("Model/Hips/Torso/Head"); var armR = F("Model/Hips/Torso/Arm_R"); var armL = F("Model/Hips/Torso/Arm_L");
            string S(int layer) => ac.layers[layer].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(layer).shortNameHash).state.name;
            void Step(float s) { for (int i = 0; i < Mathf.RoundToInt(s / 0.02f); i++) a.Update(0.02f); }
            string Heights()
            {
                // hombros (pivote del brazo), coronilla (cabeza +0,28) y mano derecha, en m sobre los pies
                float sh = Mathf.Min(armR.position.y, armL.position.y);
                float crown = head.TransformPoint(new Vector3(0, 0.28f, 0)).y;
                float hand = socket.position.y;
                return "hombros " + sh.ToString("0.00") + " cabeza " + crown.ToString("0.00") + " mano " + hand.ToString("0.00");
            }

            a.SetFloat("Speed", 0f); Step(0.3f);
            sb.AppendLine("Sim inicio: " + S(0) + " / " + S(1));
            a.SetBool("IsSwimming", true); Step(0.5f);
            float minSh = 9, minCrown = 9;
            for (int i = 0; i < 22; i++) { Step(0.1f); minSh = Mathf.Min(minSh, Mathf.Min(armR.position.y, armL.position.y)); minCrown = Mathf.Min(minCrown, head.TransformPoint(new Vector3(0, 0.28f, 0)).y); }
            sb.AppendLine("SwimIdle: " + S(0) + " " + Heights() + " | min hombros " + minSh.ToString("0.00") + " min cabeza " + minCrown.ToString("0.00") + " (agua " + water + ")");
            a.SetFloat("Speed", 2f); Step(0.6f);
            minSh = 9; minCrown = 9; float maxSh = 0;
            for (int i = 0; i < 22; i++) { Step(0.05f); var sh = Mathf.Min(armR.position.y, armL.position.y); minSh = Mathf.Min(minSh, sh); maxSh = Mathf.Max(maxSh, sh); minCrown = Mathf.Min(minCrown, head.TransformPoint(new Vector3(0, 0.28f, 0)).y); }
            sb.AppendLine("Swim 2 m/s: " + Heights() + " | hombros " + minSh.ToString("0.00") + "-" + maxSh.ToString("0.00") + " min cabeza " + minCrown.ToString("0.00"));
            a.SetFloat("Speed", 1.5f); Step(0.5f);
            sb.AppendLine("Swim 1,5 m/s (Alma): " + Heights());
            a.SetBool("IsSwimming", false); a.SetFloat("Speed", 4f); Step(0.6f);
            sb.AppendLine("Sale del agua caminando: " + S(0) + " cadera rot " + F("Model/Hips").localEulerAngles.ToString("0") + " pos " + F("Model/Hips").localPosition.ToString("0.00"));

            // Capa UpperBody vacia: el torso sigue a la locomocion (Walk gira el torso en Y)
            float minY = 999, maxY = -999;
            for (int i = 0; i < 25; i++) { Step(0.04f); var y = Mathf.DeltaAngle(0, torso.localEulerAngles.y); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
            sb.AppendLine("Caminando con UpperBody=" + S(1) + ": giro del torso " + minY.ToString("0.0") + ".." + maxY.ToString("0.0") + " (debe moverse)");

            a.SetTrigger("Attack"); Step(0.06f);
            sb.AppendLine("Attack caminando: capa1=" + S(1) + " base=" + S(0));
            Step(0.12f); sb.AppendLine("  anticipacion: brazoR x " + Mathf.DeltaAngle(0, armR.localEulerAngles.x).ToString("0") + " " + Heights());
            Step(0.06f); sb.AppendLine("  impacto: brazoR x " + Mathf.DeltaAngle(0, armR.localEulerAngles.x).ToString("0") + " torso x " + Mathf.DeltaAngle(0, torso.localEulerAngles.x).ToString("0") + " " + Heights() + " tool fwd " + socket.forward.ToString("0.00"));
            Step(0.5f); sb.AppendLine("  despues: capa1=" + S(1) + " brazoR x " + Mathf.DeltaAngle(0, armR.localEulerAngles.x).ToString("0"));
            a.SetFloat("AttackSpeed", 2f); a.SetTrigger("Attack"); Step(0.1f); var n1 = a.GetCurrentAnimatorStateInfo(1).normalizedTime;
            a.SetTrigger("Attack"); Step(0.08f); var n2 = a.GetCurrentAnimatorStateInfo(1).normalizedTime;
            sb.AppendLine("  AttackSpeed 2 y reinicio: " + n1.ToString("0.00") + " -> " + n2.ToString("0.00") + " (" + S(1) + ")");
            a.SetFloat("AttackSpeed", 1f);
            Step(0.6f);
            a.SetBool("IsSwimming", true); a.SetFloat("Speed", 2f); Step(0.5f); a.SetTrigger("Attack"); Step(0.2f);
            sb.AppendLine("Attack nadando: " + S(0) + " / " + S(1) + " " + Heights());
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        return sb.ToString();
    }
}
