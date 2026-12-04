// Faro a la Deriva - F4-06. Verificacion de los prefabs visuales de la Zona 2 (Bebedor de Luz, Ahogado, Capitan de
// Niebla y el Tio). Solo lee: simula en escenas de previsualizacion que se cierran. La ultima linea es "ERRORES: n".
// Ejecutar despues de PersonajesZona2Setup.Run:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/PersonajesZona2/PersonajesZona2Verify.cs" --entry "PersonajesZona2Verify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Comprueba:
//   - Prefab: variante del FBX, Animator en la raiz con su controller, sin root motion; LOD Group con LOD0 y LOD1.
//   - Presupuesto de style.md 2.1: triangulos de LOD0/LOD1 y huesos; un material (dos en el Bebedor: vacio y lleno).
//   - Materiales: ecos con FaroALaDeriva/Eco Niebla, nucleo del color de style.md 1.5, sin sombras; el Tio con Simple
//     Lit, paleta y emision.
//   - Controller: parametros (contrato comun de los ecos: Speed, IsGrounded, Attack, Hit, Die, Stunned) y estados.
//   - Clips: todos los del FBX, con su bucle; todas las curvas encuentran su objeto en el prefab.
//   - Simulacion: cada disparador lleva a su estado y vuelve; en cada estado la malla deformada (BakeMesh) queda dentro de
//     los limites del renderer y sin NaN; en reposo los pies quedan en el suelo (o el Tio en su asiento).
//   - Rubber Hose (RH-06, solo los ecos; tambien Bebedor_Lleno): keywords _ECO_TRANSLUCENT, _ECO_OUTLINE, _ECO_TOON y
//     _ECO_EYE, cola Transparent, tinta #211923 con grosor > 0,002, sombra dura; la malla trae UV de ojo de dibujo en el
//     nucleo (vertices con R = 1 y |UV| en el anillo) y el resto del nucleo en UV 0,5 (sin tinta).
//   - Orientacion de las caras: volumen con signo de la malla > 0 (caras y normales hacia fuera). Del reves, el contorno
//     de casco invertido tapa todo el eco y la pasada GhostDepth escribe la pared de atras. Error en los ecos; en el Tio
//     (no lleva contorno) solo un AVISO, porque su FBX de F4-06 sigue del reves (z2kit.build outward=False).

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PersonajesZona2Verify
{
    class Spec
    {
        public string Id, Prefab, Shader, Core;
        public int Tris0, Tris1, Bones;
        public string[] Params, States, Clips, Loops;
        public float IdleMinY, IdleMinYTol;
        public (string trigger, bool isBool, string state)[] Flows;
    }

    static readonly string[] EcoParams = { "Speed:Float", "IsGrounded:Bool", "Attack:Trigger", "Hit:Trigger", "Stunned:Bool", "Die:Trigger" };
    const string Art = "Assets/_Game/Art/Characters/";

    static readonly Spec[] Specs =
    {
        new Spec
        {
            Id = "BebedorDeLuz", Prefab = "Assets/_Game/Prefabs/Enemies/BebedorDeLuz_Visual.prefab", Shader = "FaroALaDeriva/Eco Niebla", Core = "8FF0F5",
            Tris0 = 3000, Tris1 = 1200, Bones = 30,
            Params = EcoParams.Concat(new[] { "Drinking:Bool" }).ToArray(),
            States = new[] { "Idle", "Move", "Attack", "Drink", "Hit", "Stunned", "Die" },
            Clips = new[] { "Idle", "Move", "Attack", "Drink", "Hit", "Stunned", "Die" }, Loops = new[] { "Idle", "Move", "Drink", "Stunned" },
            IdleMinY = 0f, IdleMinYTol = 0.12f,
            Flows = new[] { ("Attack", false, "Attack"), ("Drinking", true, "Drink"), ("Hit", false, "Hit"), ("Stunned", true, "Stunned"), ("Die", false, "Die") },
        },
        new Spec
        {
            Id = "Ahogado", Prefab = "Assets/_Game/Prefabs/Enemies/Ahogado_Visual.prefab", Shader = "FaroALaDeriva/Eco Niebla", Core = "8FF0F5",
            Tris0 = 5000, Tris1 = 2000, Bones = 40,
            Params = EcoParams,
            States = new[] { "Emerge", "Idle", "Move", "Attack", "Hit", "Stunned", "Die" },
            Clips = new[] { "Idle", "Move", "Attack", "Emerge", "Hit", "Stunned", "Die" }, Loops = new[] { "Idle", "Move", "Stunned" },
            IdleMinY = 0f, IdleMinYTol = 0.06f,
            Flows = new[] { ("Attack", false, "Attack"), ("Hit", false, "Hit"), ("Stunned", true, "Stunned"), ("Die", false, "Die") },
        },
        new Spec
        {
            Id = "CapitanDeNiebla", Prefab = "Assets/_Game/Prefabs/Enemies/CapitanDeNiebla_Visual.prefab", Shader = "FaroALaDeriva/Eco Niebla", Core = "7DFFB2",
            Tris0 = 15000, Tris1 = 6000, Bones = 75,
            Params = EcoParams.Concat(new[] { "Summon:Trigger" }).ToArray(),
            States = new[] { "Idle", "Move", "Attack", "Summon", "Hit", "Stunned", "Die" },
            Clips = new[] { "Idle", "Move", "Attack", "Summon", "Hit", "Stunned", "Die" }, Loops = new[] { "Idle", "Move", "Stunned" },
            IdleMinY = 0.03f, IdleMinYTol = 0.15f,
            Flows = new[] { ("Attack", false, "Attack"), ("Summon", false, "Summon"), ("Hit", false, "Hit"), ("Stunned", true, "Stunned"), ("Die", false, "Die") },
        },
        new Spec
        {
            Id = "ElTio", Prefab = "Assets/_Game/Prefabs/Characters/ElTio_Visual.prefab", Shader = "Universal Render Pipeline/Simple Lit",
            Tris0 = 5000, Tris1 = 2000, Bones = 45,
            Params = new[] { "Bless:Trigger", "Angry:Trigger" },
            States = new[] { "Idle", "Bless", "Angry" },
            Clips = new[] { "Idle", "Bless", "Angry" }, Loops = new[] { "Idle" },
            IdleMinY = -0.49f, IdleMinYTol = 0.05f,      // botas en la tarima, 0,45-0,49 m bajo el asiento
            Flows = new[] { ("Bless", false, "Bless"), ("Angry", false, "Angry") },
        },
    };

    static System.Text.StringBuilder sb;
    static int errors;

    static void Check(bool ok, string msg) { if (!ok) { errors++; sb.AppendLine("ERROR: " + msg); } }

    public static string Run()
    {
        sb = new System.Text.StringBuilder();
        errors = 0;
        foreach (var s in Specs)
        {
            sb.AppendLine("== " + s.Id);
            try { Verify(s); }
            catch (System.Exception e) { Check(false, s.Id + ": excepcion " + e.Message); }
        }
        sb.AppendLine("ERRORES: " + errors);
        return sb.ToString();
    }

    static void Verify(Spec s)
    {
        var fbxPath = Art + s.Id + "/" + s.Id + ".fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(s.Prefab);
        Check(prefab != null, "falta " + s.Prefab);
        if (prefab == null) return;
        var src = PrefabUtility.GetCorrespondingObjectFromSource(prefab);
        Check(src != null && AssetDatabase.GetAssetPath(src) == fbxPath, s.Id + ": el prefab no es una variante de " + fbxPath);

        // Animator y controller
        var anim = prefab.GetComponent<Animator>();
        Check(anim != null, s.Id + ": sin Animator en la raiz");
        var ac = anim != null ? anim.runtimeAnimatorController as AnimatorController : null;
        Check(ac != null && AssetDatabase.GetAssetPath(ac) == Art + s.Id + "/Animations/" + s.Id + ".controller", s.Id + ": controller incorrecto");
        if (anim != null) Check(!anim.applyRootMotion, s.Id + ": applyRootMotion activo");
        if (ac == null) return;
        var ps = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        Check(ps.SequenceEqual(s.Params), s.Id + ": parametros " + string.Join(", ", ps) + " (se esperaba " + string.Join(", ", s.Params) + ")");
        var states = ac.layers[0].stateMachine.states.Select(x => x.state.name).ToArray();
        Check(states.OrderBy(x => x).SequenceEqual(s.States.OrderBy(x => x)), s.Id + ": estados " + string.Join(", ", states));
        Check(ac.layers[0].stateMachine.defaultState.name == s.States[0], s.Id + ": estado por defecto " + ac.layers[0].stateMachine.defaultState.name);
        foreach (var st in ac.layers[0].stateMachine.states)
        {
            Check(st.state.motion != null, s.Id + ": el estado " + st.state.name + " no tiene clip");
            if (st.state.motion is BlendTree bt)
                Check(bt.children.All(c => c.motion != null && AssetDatabase.GetAssetPath(c.motion) == fbxPath), s.Id + ": blend tree con clips ajenos");
            else if (st.state.motion != null)
                Check(AssetDatabase.GetAssetPath(st.state.motion) == fbxPath, s.Id + ": " + st.state.name + " usa un clip que no es del FBX");
        }
        sb.AppendLine("Parametros: " + string.Join(", ", ps) + " | estados: " + string.Join(", ", states) + " (por defecto " + s.States[0] + ")");

        // Clips del FBX
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__"))
            .ToDictionary(c => c.name.Substring(s.Id.Length + 1));
        Check(clips.Keys.OrderBy(x => x).SequenceEqual(s.Clips.OrderBy(x => x)), s.Id + ": clips " + string.Join(", ", clips.Keys));
        int missing = 0, bindings = 0;
        foreach (var kv in clips)
        {
            Check(kv.Value.isLooping == s.Loops.Contains(kv.Key), s.Id + "_" + kv.Key + ": bucle " + kv.Value.isLooping);
            foreach (var b in AnimationUtility.GetCurveBindings(kv.Value))
            {
                bindings++;
                if (AnimationUtility.GetAnimatedObject(prefab, b) == null) { missing++; if (missing < 4) sb.AppendLine("  sin objeto: " + kv.Key + " " + b.path + "." + b.propertyName); }
            }
        }
        Check(missing == 0, s.Id + ": " + missing + " curvas sin objeto");
        sb.AppendLine("Clips: " + string.Join(", ", s.Clips.Select(c => c + " " + (clips.ContainsKey(c) ? clips[c].length.ToString("0.0") : "?") + " s" + (s.Loops.Contains(c) ? " bucle" : ""))) +
                      " | " + bindings + " curvas, todas con objeto: " + (missing == 0));

        // Renderers, LOD y presupuesto
        var smrs = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        Check(smrs.Length == 2, s.Id + ": " + smrs.Length + " SkinnedMeshRenderer (se esperaban LOD0 y LOD1)");
        var lg = prefab.GetComponent<LODGroup>();
        Check(lg != null && lg.lodCount == 2, s.Id + ": LOD Group");
        if (lg != null && lg.lodCount == 2 && smrs.Length == 2)
        {
            var lods = lg.GetLODs();
            Check(lods[0].renderers.Single() == smrs[0] && lods[1].renderers.Single() == smrs[1], s.Id + ": LODs con renderers equivocados");
        }
        var rest = new List<string>();
        for (int i = 0; i < smrs.Length; i++)
        {
            var r = smrs[i];
            int tris = r.sharedMesh.triangles.Length / 3;
            int budget = i == 0 ? s.Tris0 : s.Tris1;
            Check(tris <= budget, r.name + ": " + tris + " tris > " + budget);
            Check(r.bones.Length <= s.Bones, r.name + ": " + r.bones.Length + " huesos > " + s.Bones);
            Check(r.bones.All(b => b != null), r.name + ": huesos nulos");
            Check(r.sharedMaterials.Length == 1 && r.sharedMaterial != null && r.sharedMaterial.shader.name == s.Shader, r.name + ": material/shader");
            Check(r.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), r.name + ": sin color de vertice");
            if (s.Core != null)
            {
                Check(r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off && !r.receiveShadows, r.name + ": los ecos no proyectan ni reciben sombra");
                Check(ColorUtility.ToHtmlStringRGB(r.sharedMaterial.GetColor("_CoreColor")) == s.Core, r.name + ": nucleo #" + ColorUtility.ToHtmlStringRGB(r.sharedMaterial.GetColor("_CoreColor")));
                float ci = r.sharedMaterial.GetFloat("_CoreIntensity");
                Check(ci >= 1.6f && ci <= 2.0f, r.name + ": intensidad del nucleo " + ci);
                Check(r.sharedMaterial.GetFloat("_Dissolve") == 0f && r.sharedMaterial.GetFloat("_HitFlash") == 0f, r.name + ": estados del material no en reposo");
            }
            else
            {
                var m = r.sharedMaterial;
                Check(m.GetTexture("_BaseMap") != null && m.GetTexture("_EmissionMap") != null && m.IsKeywordEnabled("_EMISSION"), r.name + ": paleta o emision");
                float e = m.GetColor("_EmissionColor").maxColorComponent;
                Check(e >= 1.0f && e <= 1.1f, r.name + ": emision de los ojos " + e + " (style.md 1.9: 1,0-1,1)");
            }
            // Bindposes: huesos del prefab en reposo = bindposes (malla sin deformar)
            float err = 0f;
            for (int k = 0; k < r.bones.Length; k++)
            {
                var mm = r.transform.worldToLocalMatrix * r.bones[k].localToWorldMatrix * r.sharedMesh.bindposes[k];
                for (int q = 0; q < 16; q++) err = Mathf.Max(err, Mathf.Abs(mm[q] - Matrix4x4.identity[q]));
            }
            Check(err < 0.001f, r.name + ": error de bindpose " + err);
            if (s.Core != null) RubberHose(r.name, r.sharedMaterial, r.sharedMesh);
            double vol = SignedVolume(r.sharedMesh);
            if (s.Core != null) Check(vol > 0.0, r.name + ": malla del reves (volumen con signo " + vol.ToString("0.000") + ")");
            else if (vol <= 0.0) sb.AppendLine("AVISO: " + r.name + " del reves (volumen con signo " + vol.ToString("0.000") + "; reconstruir con outward=True)");
            rest.Add(r.name + " " + tris + " tris/" + budget + ", " + r.bones.Length + " huesos/" + s.Bones);
        }
        sb.AppendLine("Mallas: " + string.Join(" | ", rest) + " | material " + (smrs.Length > 0 ? smrs[0].sharedMaterial.name : "?"));
        if (s.Id == "BebedorDeLuz")
        {
            var lleno = AssetDatabase.LoadAssetAtPath<Material>(Art + "BebedorDeLuz/Materials/Bebedor_Lleno.mat");
            Check(lleno != null && lleno.shader.name == s.Shader && ColorUtility.ToHtmlStringRGB(lleno.GetColor("_CoreColor")) == "FFC93C", "Bebedor_Lleno: falta o nucleo distinto de #FFC93C");
            if (lleno != null) RubberHose("Bebedor_Lleno", lleno, null);
            Check(prefab.transform.Find("Model/Root/Body/Neck1/Neck2/Neck3/Head/Mouth") != null, "Bebedor: falta el hueso Mouth (punto que se pega a la lampara)");
        }

        if (smrs.Length == 2) Simulate(s, prefab);
    }

    // Volumen con signo (m3): > 0 si las caras miran hacia fuera (convencion de Unity, como la Chispa de Tripo)
    static double SignedVolume(Mesh m)
    {
        var v = m.vertices; var t = m.triangles; double vol = 0;
        for (int i = 0; i < t.Length; i += 3) vol += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6.0;
        return vol;
    }

    // Rubber Hose (RH-06): opciones del shader compartido y UV de los ojos de dibujo
    static readonly string[] RhKeywords = { "_ECO_TRANSLUCENT", "_ECO_OUTLINE", "_ECO_TOON", "_ECO_EYE" };

    static void RubberHose(string name, Material m, Mesh mesh)
    {
        var off = RhKeywords.Where(k => !m.IsKeywordEnabled(k)).ToArray();
        Check(off.Length == 0, name + ": sin " + string.Join(", ", off));
        Check(m.renderQueue == 3000, name + ": cola " + m.renderQueue + " (traslucido: 3000)");
        var ink = ColorUtility.ToHtmlStringRGB(m.GetColor("_OutlineColor"));
        Check(ink == "211923", name + ": tinta #" + ink + " (se esperaba #211923)");
        Check(m.GetFloat("_OutlineWidth") > 0.002f, name + ": contorno demasiado fino " + m.GetFloat("_OutlineWidth"));
        Check(m.GetFloat("_ToonShade") < 1f, name + ": sombra dura sin efecto");
        float op = m.GetFloat("_Opacity");
        Check(op >= 0.6f && op < 1f, name + ": opacidad del interior " + op + " (traslucido: 0,6-1)");
        string uvInfo = "";
        if (mesh != null)
        {
            var uv = mesh.uv; var col = mesh.colors;
            int eye = 0, coreFlat = 0, core = 0;
            for (int i = 0; i < uv.Length && i < col.Length; i++)
            {
                if (col[i].r < 0.5f) continue;
                core++;
                float len = uv[i].magnitude;
                if (Mathf.Abs(uv[i].x - 0.5f) < 1e-4f && Mathf.Abs(uv[i].y - 0.5f) < 1e-4f) coreFlat++;
                else if (len > 0.75f && len <= 1.001f) eye++;
            }
            Check(uv.Length == mesh.vertexCount, name + ": sin UV0");
            Check(eye >= 8, name + ": el nucleo no trae UV de ojo de dibujo (" + eye + " vertices en el anillo)");
            uvInfo = ", ojo " + eye + " vertices en el anillo, nucleo sin tinta " + coreFlat + "/" + core;
        }
        sb.AppendLine("Rubber Hose " + name + ": " + string.Join(" ", RhKeywords.Where(m.IsKeywordEnabled)) + ", cola " + m.renderQueue +
                      ", tinta #" + ink + " " + m.GetFloat("_OutlineWidth") + ", N.L " + m.GetFloat("_ToonCut") + ", opacidad " + op + uvInfo);
    }

    // Disparadores y estados, limites de la malla deformada y apoyo en reposo
    static void Simulate(Spec s, GameObject prefab)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var baked = new Mesh();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var smr = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).First();
            bool eco = s.Core != null;

            void Reset()
            {
                a.Rebind();
                foreach (var p in a.parameters)
                    if (p.type == AnimatorControllerParameterType.Bool) a.SetBool(p.name, p.name == "IsGrounded");
                    else if (p.type == AnimatorControllerParameterType.Float) a.SetFloat(p.name, 0f);
                a.Update(0f);
                if (s.Id == "Ahogado") { a.Play("Idle", 0, 0f); a.Update(0f); }
            }
            string Current() => s.States.FirstOrDefault(n => a.GetCurrentAnimatorStateInfo(0).IsName(n)) ?? "?";

            // Flujos: disparador -> estado -> vuelta a Idle (o se queda en Die / mientras el bool siga activo)
            var flows = new List<string>();
            foreach (var (param, isBool, state) in s.Flows)
            {
                Reset();
                if (isBool) a.SetBool(param, true); else a.SetTrigger(param);
                for (int i = 0; i < 6; i++) a.Update(0.05f);
                var got = Current();
                Check(got == state, s.Id + ": " + param + " lleva a " + got + " (se esperaba " + state + ")");
                if (isBool) a.SetBool(param, false);
                for (int i = 0; i < 120; i++) a.Update(0.05f);
                var after = Current();
                bool okBack = state == "Die" ? after == "Die" : after == "Idle";
                Check(okBack, s.Id + ": despues de " + state + " queda en " + after);
                flows.Add(param + "->" + got + "->" + after);
            }
            if (eco)
            {
                Reset();
                a.SetFloat("Speed", 2f);
                for (int i = 0; i < 6; i++) a.Update(0.05f);
                Check(Current() == "Move", s.Id + ": Speed 2 no lleva a Move");
                flows.Add("Speed->" + Current());
            }
            if (s.Id == "Ahogado")
            {
                a.Rebind(); a.Update(0f);
                Check(Current() == "Emerge", "Ahogado: no empieza en Emerge");
                for (int i = 0; i < 80; i++) a.Update(0.05f);
                Check(Current() == "Idle", "Ahogado: Emerge no termina en Idle (" + Current() + ")");
                flows.Add("inicio->Emerge->" + Current());
            }
            sb.AppendLine("Flujos: " + string.Join(", ", flows));

            // Limites: en cada estado y fase, la malla deformada dentro de los limites del renderer
            var lb = smr.localBounds;
            lb.Expand(0.02f);
            float worstOut = 0f, idleMin = float.MaxValue;
            string worstAt = "";
            int nan = 0;
            var toRoot = smr.rootBone;
            foreach (var st in s.States)
                for (int k = 0; k <= 8; k++)
                {
                    Reset();
                    if (st == "Move") a.SetFloat("Speed", 2f);
                    a.Play(st, 0, k / 8f);
                    a.Update(0f);
                    smr.BakeMesh(baked, true);
                    var v = baked.vertices;
                    var m = toRoot.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                    var m2 = inst.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                    foreach (var p in v)
                    {
                        if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) { nan++; continue; }
                        var q = m.MultiplyPoint3x4(p);
                        var d = Mathf.Sqrt(lb.SqrDistance(q));
                        if (d > worstOut) { worstOut = d; worstAt = st + "@" + (k / 8f).ToString("0.00"); }
                        if (st == "Idle") idleMin = Mathf.Min(idleMin, m2.MultiplyPoint3x4(p).y);
                    }
                }
            Check(nan == 0, s.Id + ": " + nan + " vertices NaN");
            Check(worstOut <= 0.001f, s.Id + ": la malla sale " + worstOut.ToString("0.000") + " m de los limites del renderer en " + worstAt);
            Check(Mathf.Abs(idleMin - s.IdleMinY) <= s.IdleMinYTol, s.Id + ": en reposo el punto mas bajo esta a " + idleMin.ToString("0.000") + " m (se esperaba " + s.IdleMinY + ")");
            sb.AppendLine("Limites: dentro en " + s.States.Length + " estados x 9 fases (peor salida " + worstOut.ToString("0.000") + " m) | reposo: punto mas bajo " + idleMin.ToString("0.000") + " m");
        }
        finally
        {
            Object.DestroyImmediate(baked);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
