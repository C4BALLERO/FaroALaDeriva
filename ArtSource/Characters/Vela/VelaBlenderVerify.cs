// Faro a la Deriva - Vela con el modelo de Blender: verificacion. Solo lee (simula en una escena de previsualizacion
// que se cierra). La ultima linea es "ERRORES: n". Ejecutar despues de VelaBlenderSetup.Run:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Vela/VelaBlenderVerify.cs" --entry "VelaBlenderVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Comprueba el contrato que usan VelaActor, VelaSpeech y VelaTutorial (F3-15): Animator en la raiz con los parametros
// Speed, Talking, Point, Happy y Scared; Light (puntual #FFD34D, 3 m, sin sombras) y SpeechAnchor dentro de Model/Root;
// material FaroALaDeriva/Vela Luz. Y el modelo: LOD0/LOD1, bindposes, clips (todas las curvas encuentran su objeto,
// luz animada) y una simulacion del Animator por todos los estados.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VelaBlenderVerify
{
    const string PrefabPath = "Assets/_Game/Prefabs/Characters/Vela_Visual.prefab";
    const string ClipDir = "Assets/_Game/Art/Characters/Vela/Animations/Blender/";
    static readonly string[] Params = { "Speed:Float", "Talking:Bool", "Point:Trigger", "Happy:Trigger", "Scared:Bool" };
    static readonly string[] Paths =
    {
        "Model/Root", "Model/Root/Body", "Model/Root/Wing_L", "Model/Root/Wing_R", "Model/Root/Light",
        "Model/Root/SpeechAnchor", "Model/Root/TrailAnchor", "Model/Root/Body/Eye_L", "Model/Root/Body/Mouth",
        "Model/Root/Body/Flame/Flame_Tip", "Model/Root/Motes", "Model/Vela_LOD0", "Model/Vela_LOD1",
    };

    static System.Text.StringBuilder sb;
    static int errors;

    static void Err(string m) { errors++; sb.AppendLine("ERROR: " + m); }
    static void Ok(bool cond, string m) { if (cond) sb.AppendLine("ok: " + m); else Err(m); }

    public static string Run()
    {
        sb = new System.Text.StringBuilder();
        errors = 0;
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var anim = go.GetComponent<Animator>();
        var ac = anim != null ? anim.runtimeAnimatorController as AnimatorController : null;
        Ok(ac != null && ac.name == "Vela", "Animator en la raiz con Vela.controller");
        if (ac == null) return sb + "ERRORES: " + errors;
        var ps = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        Ok(Params.All(ps.Contains), "parametros " + string.Join(", ", ps));
        Ok(!anim.applyRootMotion && anim.avatar == null, "sin root motion ni Avatar, culling " + anim.cullingMode);
        foreach (var p in Paths) Ok(go.transform.Find(p) != null, "existe " + p);

        var light = go.transform.Find("Model/Root/Light").GetComponent<Light>();
        Ok(light != null && light.type == LightType.Point && Mathf.Abs(light.range - 3f) < 0.001f && light.shadows == LightShadows.None
           && ColorUtility.ToHtmlStringRGB(light.color) == "FFD34D", "luz puntual #" + (light ? ColorUtility.ToHtmlStringRGB(light.color) : "-") + " " + (light ? light.range : 0) + " m sin sombras");
        Ok(go.transform.Find("Model/Root/SpeechAnchor").localPosition == new Vector3(0f, 0.2f, 0f), "SpeechAnchor en (0; 0,2; 0)");
        Ok(go.GetComponentsInChildren<MeshRenderer>(true).Length == 0 && go.GetComponentsInChildren<MeshFilter>(true).Length == 0, "sin mallas del placeholder");
        var comps = go.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct().OrderBy(n => n).ToArray();
        Ok(!comps.Any(c => c.Contains("Network") || c.Contains("Collider") || c.StartsWith("Vela")), "solo visual: " + string.Join(", ", comps));

        // Mallas
        var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        Ok(smrs.Length == 2, "2 SkinnedMeshRenderer (LOD0, LOD1)");
        foreach (var r in smrs)
        {
            var m = r.sharedMesh;
            int tris = m.triangles.Length / 3;
            float err = 0f;
            for (int i = 0; i < r.bones.Length; i++)
            {
                var k = r.transform.worldToLocalMatrix * r.bones[i].localToWorldMatrix * m.bindposes[i];
                for (int j = 0; j < 16; j++) err = Mathf.Max(err, Mathf.Abs(k[j] - Matrix4x4.identity[j]));
            }
            Ok(tris <= 5000 && err < 0.001f && r.sharedMaterial != null && r.sharedMaterial.shader.name == "FaroALaDeriva/Vela Luz"
               && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off && !r.receiveShadows
               && m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color),
               r.name + ": " + tris + " tris, " + m.vertexCount + " vertices, " + r.bones.Length + " huesos, bindpose " + err.ToString("0.00000") +
               ", " + r.sharedMaterial.name + ", sin sombras, color de vertice");
        }
        var lod = go.GetComponentInChildren<LODGroup>(true);
        Ok(lod != null && lod.lodCount == 2, "LOD Group: " + (lod ? string.Join(" / ", lod.GetLODs().Select(l => (l.screenRelativeTransitionHeight * 100f).ToString("0.00") + " %")) : "-"));

        // Controller y clips
        var preview = EditorSceneManager.NewPreviewScene();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(go, preview);
        try
        {
            foreach (var cs in ac.layers[0].stateMachine.states)
            {
                var motions = cs.state.motion is BlendTree bt ? bt.children.Select(c => c.motion).ToArray() : new[] { cs.state.motion };
                foreach (var mo in motions)
                {
                    var clip = mo as AnimationClip;
                    var path = AssetDatabase.GetAssetPath(clip);
                    var binds = AnimationUtility.GetCurveBindings(clip);
                    int missing = binds.Count(b => AnimationUtility.GetAnimatedObject(inst, b) == null);
                    bool hasLight = binds.Any(b => b.path == "Model/Root/Light" && b.type == typeof(Light) && b.propertyName == "m_Intensity");
                    Ok(path.StartsWith(ClipDir) && missing == 0 && hasLight,
                       cs.state.name + " -> " + clip.name + " " + clip.length.ToString("0.00") + " s" + (clip.isLooping ? " bucle" : "") +
                       ", " + binds.Length + " curvas, sin objeto " + missing + ", luz " + hasLight);
                }
            }
            Poses(inst);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }

        Sim(go);
        sb.AppendLine("ERRORES: " + errors);
        return sb.ToString();
    }

    // Muestras de cada clip: que el modelo hace lo que dice la ficha
    static void Poses(GameObject inst)
    {
        var t = inst.transform;
        var root = t.Find("Model/Root");
        var body = t.Find("Model/Root/Body");
        var eye = t.Find("Model/Root/Body/Eye_R");
        var mouth = t.Find("Model/Root/Body/Mouth");
        var wing = t.Find("Model/Root/Wing_R");
        var light = t.Find("Model/Root/Light").GetComponent<Light>();
        AnimationClip C(string n) => AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "Vela_" + n + ".anim");
        string W() => (wing.localEulerAngles.z > 180f ? wing.localEulerAngles.z - 360f : wing.localEulerAngles.z).ToString("0");

        C("Idle").SampleAnimation(inst, 1.98f);
        float blink = eye.localScale.y;
        C("Idle").SampleAnimation(inst, 0.5f);
        Ok(blink < 0.2f && eye.localScale.y > 0.95f, "Idle: parpadeo a 1,98 s (escala del ojo " + blink.ToString("0.00") + "), abierto a 0,5 s; luz " + light.intensity.ToString("0.00") + ", ala " + W() + " grados");
        C("Talk").SampleAnimation(inst, 0.48f);
        Ok(mouth.localScale.y > 0.9f && light.intensity > 1.9f, "Talk: boca abierta en silaba (" + mouth.localScale.y.ToString("0.00") + "), luz " + light.intensity.ToString("0.00") + ", cuerpo x" + body.localScale.y.ToString("0.00"));
        C("Point").SampleAnimation(inst, 0.6f);
        Ok(root.localPosition.z > 0.2f && light.intensity > 1.9f, "Point: lanzada " + root.localPosition.z.ToString("0.00") + " m hacia +Z, inclinada " + root.localEulerAngles.x.ToString("0") + " grados, luz " + light.intensity.ToString("0.00"));
        C("Happy").SampleAnimation(inst, 0.52f);
        Ok(root.localPosition.y > 0.1f && eye.localScale.y < 0.4f, "Happy: salto " + root.localPosition.y.ToString("0.00") + " m, ojos felices " + eye.localScale.y.ToString("0.00") + ", luz " + light.intensity.ToString("0.00"));
        C("Scared").SampleAnimation(inst, 0.2f);
        Ok(body.localScale.y < 0.85f && light.intensity < 0.6f, "Scared: encogida x" + body.localScale.y.ToString("0.00") + ", luz " + light.intensity.ToString("0.00") + ", ala " + W() + " grados");
        C("Fly").SampleAnimation(inst, 0.1f);
        Ok(root.localEulerAngles.x > 14f, "Fly: inclinada " + root.localEulerAngles.x.ToString("0") + " grados, luz " + light.intensity.ToString("0.00"));
    }

    // Simulacion del Animator real: mismas transiciones que con el placeholder
    static void Sim(GameObject go)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(go, scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var ac = (AnimatorController)a.runtimeAnimatorController;
            var light = inst.GetComponentInChildren<Light>();
            string S() => ac.layers[0].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(0).shortNameHash).state.name;
            void Step(float t) { for (int i = 0; i < Mathf.CeilToInt(t / 0.05f); i++) a.Update(0.05f); }
            var got = new List<string>();
            void Rec(string what) => got.Add(what + "=" + S());
            Step(0.2f); Rec("inicio");
            a.SetBool("Talking", true); Step(0.5f); Rec("Talking");
            float talkLight = light.intensity;
            a.SetTrigger("Point"); Step(0.3f); Rec("Point");
            Step(1.2f); Rec("finPoint");
            a.SetBool("Talking", false); a.SetFloat("Speed", 3f); Step(0.4f); Rec("vuela");
            a.SetBool("Talking", true); Step(0.4f); Rec("hablaVolando");
            a.SetFloat("Speed", 0f); Step(0.4f); Rec("separa");
            a.SetBool("Talking", false); Step(0.4f); Rec("calla");
            a.SetTrigger("Happy"); Step(0.3f); Rec("Happy");
            Step(1.4f); Rec("finHappy");
            a.SetBool("Scared", true); Step(0.3f); Rec("Scared");
            float scaredLight = light.intensity;
            a.SetTrigger("Point"); Step(0.3f); Rec("PointAsustada"); a.ResetTrigger("Point");
            a.SetBool("Scared", false); Step(0.4f); Rec("finSusto");
            var want = "inicio=Idle Talking=Talk Point=Point finPoint=Talk vuela=Fly hablaVolando=Fly separa=Talk calla=Idle Happy=Happy finHappy=Idle Scared=Scared PointAsustada=Scared finSusto=Idle";
            Ok(string.Join(" ", got) == want, "Sim: " + string.Join(" ", got) + " | luz hablando " + talkLight.ToString("0.00") + ", asustada " + scaredLight.ToString("0.00"));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
