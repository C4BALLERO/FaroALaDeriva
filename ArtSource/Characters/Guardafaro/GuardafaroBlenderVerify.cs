// OBSOLETO (2026-11-29): comprueba el modelo de Blender; el actual es el de Tripo (GuardafaroTripoVerify.cs).
// Faro a la Deriva - Guardafaro con el modelo de Blender: verificacion. Solo lee (simula en una escena de previsualizacion
// que se cierra). La ultima linea es "ERRORES: n". Ejecutar despues de GuardafaroBlenderSetup.Run:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroBlenderVerify.cs" --entry "GuardafaroBlenderVerify.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GuardafaroBlenderVerify
{
    const string Art = "Assets/_Game/Art/Characters/Guardafaro/";
    const string Dir = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual";
    static readonly string[] Ids = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };
    static readonly Dictionary<string, Vector3> Pivots = new Dictionary<string, Vector3>
    {
        { "Model/Hips", new Vector3(0, .92f, 0) }, { "Model/Hips/Torso", new Vector3(0, .92f, 0) },
        { "Model/Hips/Torso/Head", new Vector3(0, 1.5f, 0) }, { "Model/Hips/Torso/Head/Hat", new Vector3(0, 1.71f, 0) },
        { "Model/Hips/Torso/Arm_L", new Vector3(-.29f, 1.4f, 0) }, { "Model/Hips/Torso/Arm_R", new Vector3(.29f, 1.4f, 0) },
        { "Model/Hips/Leg_L", new Vector3(-.12f, .92f, 0) }, { "Model/Hips/Leg_R", new Vector3(.12f, .92f, 0) },
        { "Model/Hips/Torso/Arm_R/Forearm_R/Hand_R/Hand_R_Socket", new Vector3(.29f, .74f, .01f) },
    };

    const int CellsUsed = 10;   // 0 abrigo, 1 sombrero (por variante); 2-9 comunes (paleta_guardafaro.py)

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
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Art + "Animations/Guardafaro.controller");
        CheckController(ac);
        CheckClips();
        CheckPrefabs();
        CheckPalettes();
        Simulate(ac);
        CheckCrossings();
        sb.AppendLine("ERRORES: " + errors);
        return sb.ToString();
    }

    static void CheckController(AnimatorController ac)
    {
        var want = new[] { "Speed:Float", "IsGrounded:Bool", "Jump:Trigger", "IsSwimming:Bool", "Attack:Trigger", "AttackSpeed:Float", "Hit:Trigger", "Die:Trigger", "Stunned:Bool", "SeatPose:Int", "Rowing:Float" };
        var have = ac.parameters.Select(p => p.name + ":" + p.type).ToArray();
        foreach (var w in want) Check(have.Contains(w), "falta el parametro " + w);
        Check(ac.parameters.First(p => p.name == "IsGrounded").defaultBool, "IsGrounded no es true por defecto");
        Check(Mathf.Approximately(ac.parameters.First(p => p.name == "AttackSpeed").defaultFloat, 1f), "AttackSpeed no es 1 por defecto");
        Check(ac.parameters.First(p => p.name == "SeatPose").defaultInt == 0, "SeatPose no es 0 por defecto");
        Check(ac.layers.Length == 2 && ac.layers[1].name == "UpperBody" && ac.layers[1].defaultWeight == 1f && ac.layers[1].avatarMask != null, "capa UpperBody");
        foreach (var l in ac.layers)
            foreach (var cs in l.stateMachine.states)
            {
                var motions = cs.state.motion is BlendTree bt ? bt.children.Select(c => c.motion) : new[] { cs.state.motion };
                foreach (var m in motions)
                    Check(m == null ? cs.state.name == "Empty" : AssetDatabase.GetAssetPath(m).EndsWith("Guardafaro.fbx"), "clip del estado " + cs.state.name + " no viene del FBX");
                Check(cs.state.writeDefaultValues, cs.state.name + " sin Write Defaults");
            }
        var loco = (BlendTree)ac.layers[0].stateMachine.states.First(s => s.state.name == "Locomotion").state.motion;
        sb.AppendLine("Locomotion: " + string.Join(", ", loco.children.Select(c => c.motion.name + "@" + c.threshold + "x" + c.timeScale)));
        Check(loco.children[0].threshold == 4f && loco.children[1].threshold == 7f, "umbrales de Locomotion distintos de 4 y 7 m/s");
        sb.AppendLine("Parametros: " + string.Join(", ", have));
    }

    static void CheckClips()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + ".prefab").transform;
        var clips = AssetDatabase.LoadAllAssetsAtPath(Art + "Guardafaro.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        Check(clips.Length == 12, "deben ser 12 clips y hay " + clips.Length);
        foreach (var c in clips)
        {
            var binds = AnimationUtility.GetCurveBindings(c);
            var lost = binds.Select(b => b.path).Distinct().Where(p => root.Find(p) == null && p != "").ToArray();
            Check(lost.Length == 0, c.name + " anima rutas que no existen: " + string.Join(",", lost));
            var ev = AnimationUtility.GetAnimationEvents(c);
            if (c.name == "Guardafaro_Attack")
                Check(ev.Length == 1 && ev[0].functionName == "AttackImpact" && Mathf.Abs(ev[0].time - 0.225f) < 0.005f, "evento AttackImpact: " + string.Join(",", ev.Select(e => e.functionName + "@" + e.time)));
            else Check(ev.Length == 0, c.name + " tiene eventos");
        }
        sb.AppendLine("Clips: " + string.Join(", ", clips.Select(c => c.name.Replace("Guardafaro_", "") + " " + c.length.ToString("0.00") + (c.isLooping ? "L" : "") + " rutas " + AnimationUtility.GetCurveBindings(c).Select(b => b.path).Distinct().Count())));
    }

    static void CheckPrefabs()
    {
        var cfg = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Game/Data/Player/PlayerConfig.asset")).FindProperty("visualVariants");
        Check(cfg.arraySize == 4, "PlayerConfig.visualVariants");
        for (int i = 0; i < cfg.arraySize; i++)
        {
            var o = cfg.GetArrayElementAtIndex(i).objectReferenceValue;
            Check(o != null && o.name == "Guardafaro_Visual_" + Ids[i], "PlayerConfig.visualVariants[" + i + "] = " + (o ? o.name : "perdida"));
        }
        foreach (var id in new[] { "" }.Concat(Ids))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + (id == "" ? "" : "_" + id) + ".prefab");
            var type = PrefabUtility.GetPrefabAssetType(go);
            Check(type == (id == "" ? PrefabAssetType.Regular : PrefabAssetType.Variant), go.name + " es " + type);
            var anim = go.GetComponent<Animator>();
            Check(anim != null && anim.runtimeAnimatorController != null && anim.runtimeAnimatorController.name == "Guardafaro" && !anim.applyRootMotion && anim.cullingMode == AnimatorCullingMode.CullUpdateTransforms, go.name + ": Animator");
            Check(go.GetComponent("CharacterAnimationEvents") != null, go.name + ": sin CharacterAnimationEvents");
            foreach (var c in go.GetComponentsInChildren<Component>(true))
                Check(c != null && (c is Transform || c is Animator || c is SkinnedMeshRenderer || c is LODGroup || c.GetType().Name == "CharacterAnimationEvents"), go.name + ": componente inesperado " + (c == null ? "(script perdido)" : c.GetType().Name + " en " + c.name));
            var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Check(smrs.Length == 2, go.name + ": renderers " + smrs.Length);
            string matName = "Guardafaro_" + (id == "" ? "P1_Rojo" : id);
            foreach (var r in smrs)
            {
                int tris = (int)(r.sharedMesh.GetIndexCount(0) / 3), max = r.name.EndsWith("LOD0") ? 5000 : 2000;
                Check(tris <= max, go.name + "/" + r.name + ": " + tris + " tris");
                Check(r.sharedMaterials.Length == 1 && r.sharedMaterial != null && r.sharedMaterial.name == matName, go.name + "/" + r.name + ": material " + (r.sharedMaterial ? r.sharedMaterial.name : "-"));
                Check(r.bones.Length == 20 && r.bones.All(b => b != null) && r.rootBone != null, go.name + "/" + r.name + ": huesos");
                Check(Mathf.Abs(r.sharedMesh.bounds.max.y - 1.92f) < 0.015f && Mathf.Abs(r.sharedMesh.bounds.min.y) < 0.005f, go.name + ": altura " + r.sharedMesh.bounds.max.y);
                CheckUv(r.sharedMesh);
            }
            foreach (var kv in Pivots)
            {
                var t = go.transform.Find(kv.Key);
                Check(t != null, go.name + ": falta " + kv.Key);
                if (t == null) continue;
                Check((go.transform.InverseTransformPoint(t.position) - kv.Value).magnitude < 0.002f, go.name + ": " + kv.Key + " en " + t.position.ToString("F3"));
                var rot = kv.Key.EndsWith("Socket") ? Quaternion.Euler(30f, 0, 0) : Quaternion.identity;
                Check(Quaternion.Angle(Quaternion.Inverse(go.transform.rotation) * t.rotation, rot) < 0.1f, go.name + ": rotacion de " + kv.Key);
            }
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
        Check(soul != null && soul.renderQueue == 3000, "Guardafaro_Alma.mat");
        sb.AppendLine("Prefabs: base + 4 variantes revisados");
    }

    // Todas las UV en el centro de una celda usada (0-9) de la paleta 4x4
    static void CheckUv(Mesh mesh)
    {
        using (var arr = Mesh.AcquireReadOnlyMeshData(mesh))
        using (var uv = new Unity.Collections.NativeArray<Vector2>(mesh.vertexCount, Unity.Collections.Allocator.Temp))
        {
            arr[0].GetUVs(0, uv);
            int bad = 0;
            foreach (var u in uv)
            {
                int cx = Mathf.FloorToInt(u.x * 4f), cy = Mathf.FloorToInt((1f - u.y) * 4f);
                if (cy * 4 + cx > CellsUsed - 1 || Mathf.Abs(u.x * 4f - cx - .5f) > .05f || Mathf.Abs((1f - u.y) * 4f - cy - .5f) > .05f) bad++;
            }
            Check(bad == 0, mesh.name + ": " + bad + " UV fuera de celda");
        }
    }

    static void Simulate(AnimatorController ac)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "_P2_Verde.prefab");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            Transform F(string n) => inst.GetComponentsInChildren<Transform>(true).First(t => t.name == n);
            var head = F("Head"); var armR = F("Arm_R"); var armL = F("Arm_L"); var socket = F("Hand_R_Socket"); var torso = F("Torso");
            var footL = F("Foot_L"); var footR = F("Foot_R"); var hips = F("Hips");
            string S(int l) => ac.layers[l].stateMachine.states.First(s => s.state.nameHash == a.GetCurrentAnimatorStateInfo(l).shortNameHash).state.name;
            void Step(float s) { for (int i = 0; i < Mathf.RoundToInt(s / 0.02f); i++) a.Update(0.02f); }
            void Expect(string want, string when, int layer = 0) => Check(S(layer) == want, when + ": estado " + S(layer) + ", se esperaba " + want);
            float Sole(Transform f) => new[] { -.10f, .06f, .22f }.Min(z => f.TransformPoint(new Vector3(0, -.10f, z)).y);
            float Low() => Mathf.Min(Sole(footL), Sole(footR));
            (float, float) LowRange(float secs) { float mn = 9, mx = -9; for (float t = 0; t < secs; t += .02f) { a.Update(.02f); var l = Low(); mn = Mathf.Min(mn, l); mx = Mathf.Max(mx, l); } return (mn, mx); }

            Step(0.3f); Expect("Idle", "inicio");
            var r = LowRange(2f); sb.AppendLine("Idle: suela mas baja " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3") + ", mano derecha " + socket.position.ToString("F2"));
            Check(r.Item1 > -.01f && r.Item2 < .01f, "Idle: pies fuera del suelo");
            a.SetFloat("Speed", 4f); Step(0.5f); Expect("Locomotion", "Speed 4");
            r = LowRange(1f); sb.AppendLine("Walk: suela mas baja " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3"));
            Check(r.Item1 > -.02f && r.Item2 < .03f, "Walk: pies fuera del suelo");
            a.SetFloat("Speed", 7f); Step(0.4f);
            r = LowRange(1f); sb.AppendLine("Run: suela mas baja " + r.Item1.ToString("F3") + ".." + r.Item2.ToString("F3"));
            Check(r.Item1 > -.03f && r.Item2 < .16f, "Run: pies fuera de rango");
            a.SetTrigger("Jump"); Step(0.12f); Expect("Jump", "Jump");
            a.SetBool("IsGrounded", false); Step(0.6f); Expect("Fall", "aire");
            a.SetFloat("Speed", 0f); a.SetBool("IsGrounded", true); Step(0.4f); Expect("Idle", "aterriza");
            a.SetBool("IsGrounded", false); Step(0.4f); Expect("Fall", "borde");
            a.SetBool("IsGrounded", true); a.SetFloat("Speed", 5f); Step(0.4f); Expect("Locomotion", "aterriza corriendo");
            a.SetFloat("Speed", 0.1f); a.SetBool("IsGrounded", false); Step(0.4f); a.SetBool("IsGrounded", true); Step(0.4f);
            Check(S(0) == "Locomotion" || S(0) == "Idle", "Speed 0,1 atascado en " + S(0));

            // Golpe caminando: piernas en Locomotion, impacto con la herramienta horizontal
            a.SetFloat("Speed", 0f); Step(0.6f);
            a.SetTrigger("Attack"); Step(0.1f); Expect("Attack", "golpe", 1); Expect("Idle", "golpe");
            float bestUp = -9, worst = 9; string hitInfo = "";
            for (int i = 0; i < 30; i++)
            {
                a.Update(0.01f);
                var info = a.GetCurrentAnimatorStateInfo(1);
                if (info.IsName("Attack") && Mathf.Abs(info.normalizedTime - 0.45f) < 0.012f) { worst = socket.forward.y; hitInfo = "herramienta " + socket.forward.ToString("F2") + ", mano " + socket.position.ToString("F2"); }
                bestUp = Mathf.Max(bestUp, socket.position.y);
            }
            sb.AppendLine("Golpe: mano a " + bestUp.ToString("F2") + " m en la anticipacion; impacto: " + hitInfo);
            Check(bestUp > 1.5f, "el golpe no sube la mano"); Check(Mathf.Abs(worst) < 0.3f, "impacto sin herramienta horizontal (" + worst + ")");
            Step(0.6f); Expect("Empty", "fin del golpe", 1);

            // Nado (agua a 1,3 m sobre los pies)
            a.SetBool("IsSwimming", true); Step(0.6f); Expect("Swim", "IsSwimming");
            (float sh0, float sh1, float crown) Water(float secs)
            {
                float mn = 9, mx = -9, cr = 9;
                for (float t = 0; t < secs; t += .05f) { Step(.06f); var s = Mathf.Min(armR.position.y, armL.position.y); mn = Mathf.Min(mn, s); mx = Mathf.Max(mx, s); cr = Mathf.Min(cr, head.TransformPoint(new Vector3(0, .28f, 0)).y); }
                return (mn, mx, cr);
            }
            var w = Water(2.2f); sb.AppendLine("SwimIdle: hombros " + w.sh0.ToString("F2") + ".." + w.sh1.ToString("F2") + " cabeza min " + w.crown.ToString("F2"));
            Check(w.sh0 > 1.3f && w.crown > 1.6f, "SwimIdle hundido");
            a.SetFloat("Speed", 2f); Step(0.4f);
            w = Water(1.1f); sb.AppendLine("Swim: hombros " + w.sh0.ToString("F2") + ".." + w.sh1.ToString("F2") + " cabeza min " + w.crown.ToString("F2"));
            Check(w.sh0 > 1.3f && w.crown > 1.6f, "Swim hundido");
            a.SetBool("IsSwimming", false); a.SetFloat("Speed", 4f); Step(0.6f); Expect("Locomotion", "sale del agua");
            Check(Quaternion.Angle(hips.localRotation, Quaternion.identity) < 15f, "la cadera no vuelve al salir del agua");

            // Asientos y timon (nadie los usa todavia)
            a.SetFloat("Speed", 0f); Step(0.4f);
            a.SetInteger("SeatPose", 1); Step(0.5f); Expect("Row", "SeatPose 1");
            sb.AppendLine("RowIdle: cadera " + hips.position.ToString("F2") + " mano R " + socket.position.ToString("F2") + " suela " + Low().ToString("F3"));
            a.SetFloat("Rowing", 1f); float zmin = 9, zmax = -9;
            for (int i = 0; i < 30; i++) { Step(.04f); zmin = Mathf.Min(zmin, socket.position.z); zmax = Mathf.Max(zmax, socket.position.z); }
            sb.AppendLine("Row: recorrido de la mano en z " + zmin.ToString("F2") + ".." + zmax.ToString("F2"));
            Check(zmax - zmin > .15f, "Row no mueve las manos");
            a.SetInteger("SeatPose", 2); Step(0.5f); Expect("Sit", "SeatPose 2");
            sb.AppendLine("Sit: cadera " + hips.position.ToString("F2") + " suela " + Low().ToString("F3"));
            a.SetInteger("SeatPose", 3); Step(0.5f); Expect("Helm", "SeatPose 3");
            sb.AppendLine("Helm: mano R " + socket.position.ToString("F2") + " suela " + Low().ToString("F3"));
            a.SetInteger("SeatPose", 0); Step(0.5f); Expect("Idle", "SeatPose 0");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    // Paletas: solo cambian las celdas 0 y 1; 2-9 iguales en las cuatro; 10-15 libres (magenta); nada en la banda
    // amarilla reservada a la luz del faro (style.md 1.4: tono 35-65, saturacion >= 0,5, brillo >= 0,6).
    static void CheckPalettes()
    {
        var cells = new Color32[Ids.Length][];
        for (int v = 0; v < Ids.Length; v++)
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(System.IO.File.ReadAllBytes(Art + "Textures/Guardafaro_Paleta_" + Ids[v] + ".png"));
            Check(tex.width == 64 && tex.height == 64, Ids[v] + ": paleta de " + tex.width + "x" + tex.height);
            cells[v] = new Color32[16];
            for (int c = 0; c < 16; c++) cells[v][c] = tex.GetPixel((c % 4) * 16 + 8, 63 - ((c / 4) * 16 + 8));
            Object.DestroyImmediate(tex);
            for (int c = 0; c < CellsUsed; c++)
            {
                Color.RGBToHSV(cells[v][c], out var h, out var sat, out var val);
                Check(!(h * 360f >= 35f && h * 360f <= 65f && sat >= .5f && val >= .6f), Ids[v] + ": celda " + c + " en la banda amarilla del faro");
            }
            for (int c = CellsUsed; c < 16; c++)
                Check(cells[v][c].r == 255 && cells[v][c].g == 0 && cells[v][c].b == 255, Ids[v] + ": celda libre " + c + " no es magenta");
        }
        for (int v = 1; v < Ids.Length; v++)
            for (int c = 2; c < CellsUsed; c++)
                Check(cells[v][c].Equals(cells[0][c]), Ids[v] + ": la celda comun " + c + " no es igual que en P1");
        sb.AppendLine("Paletas: celdas comunes " + string.Join(" ", Enumerable.Range(2, CellsUsed - 2).Select(c => "#" + ColorUtility.ToHtmlStringRGB(cells[0][c]))));
    }

    // Bufanda (celda 8) y morral (celda 7 por encima de 0,5 m) no deben quedar dentro del cuerpo (abrigo, pantalon y
    // piel) en ningun estado: se hornea el LOD0 deformado y se mira la cara del cuerpo mas cercana a cada vertice.
    static void CheckCrossings()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + ".prefab");
        var scene = EditorSceneManager.NewPreviewScene();
        var baked = new Mesh();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var a = inst.GetComponent<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var smr = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD0"));
            var mesh = smr.sharedMesh;
            var rest = mesh.vertices; var uv = mesh.uv; var tris = mesh.triangles;
            int Cell(int i) => Mathf.FloorToInt((1f - uv[i].y) * 4f) * 4 + Mathf.FloorToInt(uv[i].x * 4f);
            var body = new List<int>();
            for (int t = 0; t < tris.Length; t += 3) { int c = Cell(tris[t]); if (c == 0 || c == 2 || c == 5) body.Add(t); }
            var parts = new Dictionary<string, int[]>
            {
                { "bufanda", Enumerable.Range(0, rest.Length).Where(i => Cell(i) == 8).ToArray() },
                { "morral", Enumerable.Range(0, rest.Length).Where(i => Cell(i) == 7 && rest[i].y > .5f).ToArray() },
            };
            foreach (var kv in parts) Check(kv.Value.Length > 0, "no se encuentran los vertices de " + kv.Key);

            var cases = new (string label, string state, int layer, System.Action set)[]
            {
                ("Idle", "Idle", 0, () => { }), ("Walk", "Locomotion", 0, () => a.SetFloat("Speed", 4f)), ("Run", "Locomotion", 0, () => a.SetFloat("Speed", 7f)),
                ("Jump", "Jump", 0, () => { }), ("Fall", "Fall", 0, () => a.SetBool("IsGrounded", false)),
                ("Attack", "Attack", 1, () => { }),
                ("Swim", "Swim", 0, () => { a.SetBool("IsSwimming", true); a.SetFloat("Speed", 2f); }), ("SwimIdle", "Swim", 0, () => a.SetBool("IsSwimming", true)),
                ("Row", "Row", 0, () => { a.SetInteger("SeatPose", 1); a.SetFloat("Rowing", 1f); }), ("RowIdle", "Row", 0, () => a.SetInteger("SeatPose", 1)),
                ("Sit", "Sit", 0, () => a.SetInteger("SeatPose", 2)), ("Helm", "Helm", 0, () => a.SetInteger("SeatPose", 3)),
            };
            var report = new List<string>();
            foreach (var cs in cases)
            {
                var worst = parts.Keys.ToDictionary(k => k, k => 0f);
                for (int k = 0; k < 10; k++)
                {
                    a.Rebind();
                    a.SetBool("IsGrounded", true); a.SetFloat("Speed", 0f); a.SetInteger("SeatPose", 0); a.SetBool("IsSwimming", false); a.SetFloat("Rowing", 0f);
                    cs.set();
                    if (cs.layer == 1) a.Play("Idle", 0, 0f);
                    a.Play(cs.state, cs.layer, k / 10f);
                    a.Update(0f);
                    smr.BakeMesh(baked);
                    var v = baked.vertices;
                    foreach (var kv in parts)
                        foreach (var i in kv.Value)
                        {
                            float best = float.MaxValue, depth = 0f;
                            foreach (var t in body)
                            {
                                Vector3 p0 = v[tris[t]], p1 = v[tris[t + 1]], p2 = v[tris[t + 2]];
                                var q = Closest(v[i], p0, p1, p2);
                                float d = (v[i] - q).sqrMagnitude;
                                if (d < best) { best = d; depth = -Vector3.Dot(v[i] - q, Vector3.Cross(p1 - p0, p2 - p0).normalized); }
                            }
                            worst[kv.Key] = Mathf.Max(worst[kv.Key], depth);
                        }
                }
                report.Add(cs.label + " " + string.Join("/", worst.Values.Select(d => (d * 1000f).ToString("0.0"))));
                foreach (var kv in worst) Check(kv.Value < 0.010f, cs.label + ": " + kv.Key + " atraviesa el cuerpo " + (kv.Value * 1000f).ToString("0.0") + " mm");
            }
            sb.AppendLine("Cruces (mm dentro del cuerpo, bufanda/morral; limite 10): " + string.Join(", ", report));
        }
        finally { Object.DestroyImmediate(baked); EditorSceneManager.ClosePreviewScene(scene); }
    }

    // Punto del triangulo mas cercano a p (Ericson, Real-Time Collision Detection 5.1.5)
    static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0 && d2 <= 0) return a;
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0 && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0 && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4;
        if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        float den = 1f / (va + vb + vc);
        return a + ab * (vb * den) + ac * (vc * den);
    }
}
