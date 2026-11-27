// Faro a la Deriva - F3-13. Constructor de Vela PLACEHOLDER (ficha: docs/design/characters/Vela.md).
// Espiritu-luciernaga que vive en la lampara del faro: tutorial y narradora (GDD). Genera o actualiza en su sitio
// (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Characters/Vela/Vela_Luz.shader (lo escribe a mano este repo; aqui solo se usa)
//   Assets/_Game/Art/Characters/Vela/{Meshes,Materials,Animations}
//   Assets/_Game/Prefabs/Characters/Vela_Visual.prefab (con su luz puntual: cuenta en el limite de 8 luces, style.md 2.2)
// Vive fuera de Assets/ a proposito: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Vela/VelaBuilder.cs" --entry "VelaBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Despues: VelaCapture.cs (misma carpeta) y MedusaMadre/MedusaMadreVerify.cs (verifica los dos personajes).
// Las utilidades del final (mallas, curvas, clips, prefab) son copia de la seccion "Comun a los ecos" de TrepadorBuilder.cs.
// RETIRADO: desde el modelo de Blender (Vela.fbx) Run() no hace nada salvo con ForcePlaceholder = true.
// El modelo nuevo: ArtSource/Blender/Vela/build_vela.py + VelaBlenderSetup.cs (misma carpeta que este archivo).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class VelaBuilder
{
    const string Id = "Vela";
    const string ArtRoot = "Assets/_Game/Art/Characters/" + Id;
    const string MeshDir = ArtRoot + "/Meshes";
    const string MatDir = ArtRoot + "/Materials";
    const string AnimDir = ArtRoot + "/Animations";
    const string ShaderPath = ArtRoot + "/Vela_Luz.shader";
    const string PrefabDir = "Assets/_Game/Prefabs/Characters";

    // Medidas (m). Pivote en el centro del cuerpo (style.md 2.3: voladores y Vela), mira hacia +Z.
    // Gota de 0,19 m de alto y 0,11 m de ancho con la punta hacia arriba (como la llama de una vela) y dos alas ovaladas.
    const float BodyBottom = -0.08f, BodyTop = 0.11f, BodyRadius = 0.075f;
    static readonly Vector3 ShoulderR = new Vector3(0.03f, 0.015f, -0.035f);
    const float WingLen = 0.13f, WingWidth = 0.042f, WingLift = 12f, WingSweep = 35f;

    // Luz propia (style.md 3.3: 3 m de radio; color del faro). Intensidades por estado en los clips.
    public const float LightRange = 3f, LightIdle = 1.2f, LightTalk = 2.0f, LightScared = 0.5f;

    // Velocidad para la que se animo el vuelo (m/s) y rango del blend tree
    public const float FlySlow = 0.5f, FlySlowTimeScale = 0.7f, FlyFast = 5f, FlyFastTimeScale = 1.3f;

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    // Modelo de Blender (2026-11-27): si existe, este constructor del placeholder no hace nada para no pisarlo
    // (prefab, clips y controller los mantiene ArtSource/Characters/Vela/VelaBlenderSetup.cs).
    // Para volver al placeholder a proposito: VelaBuilder.ForcePlaceholder = true antes de Run().
    const string BlenderFbx = ArtRoot + "/Vela.fbx";
    public static bool ForcePlaceholder;

    public static string Run()
    {
        if (!ForcePlaceholder && File.Exists(BlenderFbx))
            return "SKIP: existe " + BlenderFbx + " (modelo de Blender). Usa VelaBlenderSetup.Run, o pon " +
                   "VelaBuilder.ForcePlaceholder = true para rehacer el placeholder (pisa prefab, clips y controller).";
        AssetDatabase.Refresh(); // importa la carpeta y el shader si se acaban de crear fuera del Editor
        foreach (var d in new[] { ArtRoot, MeshDir, MatDir, AnimDir, PrefabDir })
            EnsureFolder(d);
        var log = new System.Text.StringBuilder();

        var meshes = BuildMeshes();
        int tris = meshes.Sum(kv => kv.Value.triangles.Length / 3);
        log.AppendLine("Triangulos Vela: " + tris);

        var mat = BuildMaterial(MatDir + "/Vela.mat");
        var clips = BuildClips();
        var ac = BuildController(AnimDir + "/" + Id + ".controller", clips);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/" + Id + ".controller");

        BuildPrefab(meshes, mat, ac);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log.AppendLine("OK");
        return log.ToString();
    }

    static Material BuildMaterial(string path)
    {
        AssetDatabase.ImportAsset(ShaderPath);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_Color", Hex("#FFF1B0"));   // style.md 1.4: Vela, cuerpo
        mat.SetFloat("_Intensity", 2.4f);          // escalon 3 de la jerarquia de brillo (2,2-2,5)
        mat.SetColor("_RimColor", Hex("#FFD34D")); // estela / borde
        mat.SetFloat("_RimPower", 1.6f);
        mat.SetFloat("_RimStrength", 0.85f);
        mat.SetFloat("_FogLimit", 0.3f);
        mat.enableInstancing = false;
        mat.renderQueue = -1;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- mallas ----------
    // Color de vertice RGB = cuanto brilla cada zona (multiplica el color HDR del material)
    static readonly Color CBody = new Color(1f, 1f, 1f, 1), CWing = new Color(0.62f, 0.52f, 0.2f, 1), CEye = new Color(0.1f, 0.07f, 0.05f, 1);

    static void FaceTri(MB mb, Vector3 a, Vector3 b, Vector3 d, Color col, Vector3 refPt, int g)
    {
        var n = Vector3.Cross(b - a, d - a);
        if (n.sqrMagnitude < 1e-14f) return;
        if (Vector3.Dot(n, (a + b + d) / 3f - refPt) < 0) { var tmp = b; b = d; d = tmp; }
        int i = mb.v.Count;
        mb.v.Add(a); mb.v.Add(b); mb.v.Add(d); mb.c.Add(col); mb.c.Add(col); mb.c.Add(col);
        mb.group.Add(g); mb.group.Add(g); mb.group.Add(g);
        mb.t.Add(i); mb.t.Add(i + 1); mb.t.Add(i + 2);
    }

    // Perfil de la gota: redonda abajo, en punta arriba, con la punta un poco hacia atras
    static Vector3 BodyPoint(float t, float phiDeg)
    {
        float y = Mathf.Lerp(BodyBottom, BodyTop, t);
        float r = BodyRadius * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.6f) * (1f - 0.6f * t); // Max: sin(pi) < 0 daria NaN
        float ph = phiDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(ph) * r, y, Mathf.Sin(ph) * r - 0.025f * t * t);
    }

    static MB BuildBody()
    {
        var mb = new MB();
        const int Rings = 10, Seg = 12;
        for (int i = 0; i < Rings; i++)
            for (int j = 0; j < Seg; j++)
            {
                float t0 = (float)i / Rings, t1 = (float)(i + 1) / Rings, p0 = 360f * j / Seg, p1 = 360f * (j + 1) / Seg;
                var a = BodyPoint(t0, p0); var b = BodyPoint(t1, p0); var c = BodyPoint(t1, p1); var d = BodyPoint(t0, p1);
                var center = new Vector3(0, Mathf.Lerp(BodyBottom, BodyTop, (t0 + t1) * 0.5f), -0.01f);
                FaceTri(mb, a, b, c, CBody, center, 20001);
                FaceTri(mb, a, c, d, CBody, center, 20001);
            }
        // ojos: dos puntos oscuros y amables en la parte alta del frente
        mb.col = CEye;
        foreach (float s in new[] { -1f, 1f })
            mb.Ellipsoid(new Vector3(0.021f * s, 0.004f, 0.05f), new Vector3(0.010f, 0.014f, 0.008f), 3, 6, 0f, 0);
        return mb;
    }

    // Ala ovalada de dos caras en el espacio de su hombro (s = -1 izquierda, 1 derecha)
    static MB BuildWing(float s)
    {
        var mb = new MB();
        float lift = WingLift * Mathf.Deg2Rad;
        var dirA = new Vector3(s * Mathf.Cos(lift), Mathf.Sin(lift), 0);
        var dirB = new Vector3(-s * Mathf.Sin(lift), Mathf.Cos(lift), 0);
        var sweep = Quaternion.Euler(0, s * WingSweep, 0);
        var c = dirA * (WingLen * 0.5f);
        const int N = 12;
        var ring = new Vector3[N];
        for (int k = 0; k < N; k++)
        {
            float u = Mathf.PI * 2f * k / N;
            ring[k] = sweep * (c + dirA * (WingLen * 0.5f * Mathf.Cos(u)) + dirB * (WingWidth * Mathf.Sin(u)));
        }
        var cc = sweep * c;
        var n = sweep * Vector3.forward;
        for (int face = 0; face < 2; face++)
        {
            var off = n * (face == 0 ? 0.0015f : -0.0015f);
            var refPt = cc - off * 20f; // cara hacia +off
            for (int k = 0; k < N; k++)
                FaceTri(mb, cc + off, ring[k] + off, ring[(k + 1) % N] + off, CWing, refPt, 20010 + face);
        }
        return mb;
    }

    static Dictionary<string, Mesh> BuildMeshes()
    {
        var parts = new Dictionary<string, MB> { ["Body"] = BuildBody(), ["Wing_L"] = BuildWing(-1f), ["Wing_R"] = BuildWing(1f) };
        var meshes = new Dictionary<string, Mesh>();
        foreach (var kv in parts)
            meshes[kv.Key] = SaveMesh(kv.Value.ToMesh(Id + "_" + kv.Key), MeshDir + "/" + Id + "_" + kv.Key + ".asset");
        return meshes;
    }

    // ---------- animaciones ----------
    const string PRoot = "Model/Root", PBody = "Model/Root/Body", PWL = "Model/Root/Wing_L", PWR = "Model/Root/Wing_R", PLight = "Model/Root/Light";
    const string PX = "localPosition.x", PY = "localPosition.y", PZ = "localPosition.z",
        RX = "localEulerAnglesRaw.x", RY = "localEulerAnglesRaw.y", RZ = "localEulerAnglesRaw.z",
        SX = "localScale.x", SY = "localScale.y", SZ = "localScale.z";

    // Todos los clips escriben todas las pistas (las que no anima un clip quedan en reposo)
    static readonly (string path, System.Type type, string prop, float rest)[] Tracks =
    {
        (PRoot, typeof(Transform), PX, 0), (PRoot, typeof(Transform), PY, 0), (PRoot, typeof(Transform), PZ, 0),
        (PRoot, typeof(Transform), RX, 0), (PRoot, typeof(Transform), RY, 0), (PRoot, typeof(Transform), RZ, 0),
        (PBody, typeof(Transform), SX, 1), (PBody, typeof(Transform), SY, 1), (PBody, typeof(Transform), SZ, 1),
        (PWL, typeof(Transform), RX, 0), (PWL, typeof(Transform), RY, 0), (PWL, typeof(Transform), RZ, 0),
        (PWR, typeof(Transform), RX, 0), (PWR, typeof(Transform), RY, 0), (PWR, typeof(Transform), RZ, 0),
        (PLight, typeof(Light), "m_Intensity", LightIdle),
    };

    class ClipB
    {
        public AnimationClip clip;
        public readonly Dictionary<(string, string), AnimationCurve> curves = new Dictionary<(string, string), AnimationCurve>();
        public void Set(string path, string prop, AnimationCurve c) { curves[(path, prop)] = c; }
        public void SetXYZ(string path, AnimationCurve c) { Set(path, SX, c); Set(path, SY, c); Set(path, SZ, c); }
        public void Light(AnimationCurve c) { Set(PLight, "m_Intensity", c); }
        // Aleteo: la derecha sube con Z positivo, la izquierda con Z negativo
        public void Flap(AnimationCurve right, AnimationCurve sweep)
        {
            Set(PWR, RZ, right); Set(PWL, RZ, Negate(right));
            if (sweep != null) { Set(PWR, RY, sweep); Set(PWL, RY, Negate(sweep)); }
        }
    }

    static AnimationCurve Negate(AnimationCurve c)
    {
        var keys = c.keys;
        for (int i = 0; i < keys.Length; i++) { keys[i].value = -keys[i].value; keys[i].inTangent = -keys[i].inTangent; keys[i].outTangent = -keys[i].outTangent; }
        return new AnimationCurve(keys);
    }

    // n aleteos entre up y down en un ciclo de len segundos
    static AnimationCurve Flaps(float len, int n, float up, float down)
    {
        var vals = new float[n * 2];
        for (int i = 0; i < n; i++) { vals[i * 2] = up; vals[i * 2 + 1] = down; }
        return Loop(len, vals);
    }

    static ClipB Begin(string name, bool loop, float len) => new ClipB { clip = NewClip(Id, name, loop, len) };

    static AnimationClip Finish(ClipB b)
    {
        foreach (var tr in Tracks)
        {
            var curve = b.curves.TryGetValue((tr.path, tr.prop), out var c) ? c : C(tr.rest);
            b.clip.SetCurve(tr.path, tr.type, tr.prop, curve);
        }
        return SaveClip(b.clip, AnimDir);
    }

    static Dictionary<string, AnimationClip> BuildClips()
    {
        var clips = new Dictionary<string, AnimationClip>();
        // Idle: revolotea en el sitio (6 aleteos en 1,2 s), sube y baja 2,5 cm y su luz titila un poco
        {
            float L = 1.2f; var b = Begin("Idle", true, L);
            b.Set(PRoot, PY, Loop(L, 0f, 0.025f));
            b.Set(PRoot, RZ, Loop(L, 4f, -4f));
            b.SetXYZ(PBody, Loop(L, 1f, 1.04f));
            b.Flap(Flaps(L, 6, 35f, -25f), null);
            b.Light(Loop(L, 1.1f, 1.3f));
            clips["Idle"] = Finish(b);
        }
        // Fly: vuela hacia delante inclinada, aleteo mas amplio; la estela la pondra el VFX en TrailAnchor
        {
            float L = 0.6f; var b = Begin("Fly", true, L);
            b.Set(PRoot, PY, Loop(L, 0f, 0.02f));
            b.Set(PRoot, RX, C(18f));
            b.Flap(Flaps(L, 6, 45f, -35f), Loop(L, -10f, 10f));
            b.Light(C(1.3f));
            clips["Fly"] = Finish(b);
        }
        // Talk: habla/brilla. El cuerpo late como silabas y la luz sube (2,0)
        {
            float L = 0.8f; var b = Begin("Talk", true, L);
            b.Set(PRoot, PY, Loop(L, 0f, 0.015f));
            b.Set(PRoot, RZ, Loop(L, 6f, -6f));
            b.SetXYZ(PBody, Loop(L, 1f, 1.12f, 1f, 1.06f));
            b.Flap(Flaps(L, 4, 30f, -20f), null);
            b.Light(Loop(L, 1.4f, LightTalk, 1.5f, 1.8f));
            clips["Talk"] = Finish(b);
        }
        // Point: se lanza 25 cm hacia lo que senala con la punta por delante, destella y vuelve (1,2 s)
        {
            float L = 1.2f; var b = Begin("Point", false, L);
            b.Set(PRoot, PZ, Keys(0f, 0f, 0.25f, -0.05f, 0.45f, 0.25f, 0.8f, 0.25f, L, 0f));
            b.Set(PRoot, RX, Keys(0f, 0f, 0.25f, -10f, 0.45f, 35f, 0.8f, 30f, L, 0f));
            b.SetXYZ(PBody, Keys(0f, 1f, 0.45f, 1.15f, L, 1f));
            b.Flap(Flaps(L, 10, 45f, -30f), null);
            b.Light(Keys(0f, LightIdle, 0.45f, 2.2f, 0.8f, 1.8f, L, LightIdle));
            clips["Point"] = Finish(b);
        }
        // Happy: salto con una vuelta completa y un destello (1,4 s)
        {
            float L = 1.4f; var b = Begin("Happy", false, L);
            b.Set(PRoot, PY, Keys(0f, 0f, 0.5f, 0.12f, 1.0f, 0.05f, L, 0f));
            b.Set(PRoot, RY, Keys(0f, 0f, 1.0f, 360f, L, 360f));
            b.SetXYZ(PBody, Keys(0f, 1f, 0.3f, 1.2f, 0.6f, 0.95f, 1.0f, 1.1f, L, 1f));
            b.Flap(Flaps(L, 14, 50f, -30f), null);
            b.Light(Keys(0f, LightIdle, 0.5f, 2.3f, 1.0f, 1.6f, L, LightIdle));
            clips["Happy"] = Finish(b);
        }
        // Scared: se encoge, se echa atras, tiembla y su luz baja (bucle mientras Scared)
        {
            float L = 0.5f; var b = Begin("Scared", true, L);
            b.Set(PRoot, PX, Loop(L, 0.006f, -0.006f, 0.006f, -0.006f));
            b.Set(PRoot, PY, C(-0.03f));
            b.Set(PRoot, RX, C(-12f));
            b.SetXYZ(PBody, Loop(L, 0.8f, 0.77f));
            b.Flap(Flaps(L, 5, -38f, -48f), C(-25f));
            b.Light(Loop(L, 0.55f, 0.45f));
            clips["Scared"] = Finish(b);
        }
        return clips;
    }

    // ---------- Animator Controller de Vela ----------
    // Parametros: Speed (float, m/s), Talking (bool), Point (trigger), Happy (trigger), Scared (bool).
    // Prioridad: Scared > Point/Happy > Talk > vuelo. Sin parametros de combate: Vela no pelea.
    const float MoveEpsilon = 0.1f, MoveEpsilonHigh = 0.0999f;

    static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        else
        {
            ac.parameters = new AnimatorControllerParameter[0];
            while (ac.layers.Length > 1) ac.RemoveLayer(ac.layers.Length - 1);
            var oldSm = ac.layers[0].stateMachine;
            foreach (var st in oldSm.states.ToArray()) oldSm.RemoveState(st.state);
            foreach (var tr in oldSm.anyStateTransitions.ToArray()) oldSm.RemoveAnyStateTransition(tr);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is BlendTree) Object.DestroyImmediate(o, true);
        }

        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Talking", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Point", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Happy", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Scared", AnimatorControllerParameterType.Bool);

        var sm = ac.layers[0].stateMachine;
        var idle = sm.AddState("Idle", new Vector3(300, 0, 0)); idle.motion = clips["Idle"];
        var tree = new BlendTree { name = "Fly", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(tree, ac);
        tree.AddChild(clips["Fly"], FlySlow);
        tree.AddChild(clips["Fly"], FlyFast);
        var ch = tree.children;
        ch[0].timeScale = FlySlowTimeScale; ch[1].timeScale = FlyFastTimeScale;
        tree.children = ch;
        var fly = sm.AddState("Fly", new Vector3(300, 120, 0)); fly.motion = tree;
        var talk = sm.AddState("Talk", new Vector3(300, -120, 0)); talk.motion = clips["Talk"];
        var point = sm.AddState("Point", new Vector3(600, -60, 0)); point.motion = clips["Point"];
        var happy = sm.AddState("Happy", new Vector3(600, 40, 0)); happy.motion = clips["Happy"];
        var scared = sm.AddState("Scared", new Vector3(600, 140, 0)); scared.motion = clips["Scared"];
        sm.defaultState = idle;

        AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur, bool exit = false, float exitTime = 0f)
        {
            var t = from.AddTransition(to);
            t.duration = dur; t.hasExitTime = exit; t.exitTime = exitTime; t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            return t;
        }

        foreach (var s in new[] { idle, fly, talk, point, happy })
            T(s, scared, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Scared");
        T(scared, idle, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0, "Scared");
        foreach (var s in new[] { idle, fly, talk })
        {
            T(s, point, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Point");
            T(s, happy, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Happy");
        }
        // Hablar: parada (en vuelo sigue volando y habla al pararse)
        T(idle, talk, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Talking");
        var ft = T(fly, talk, 0.2f); ft.AddCondition(AnimatorConditionMode.If, 0, "Talking"); ft.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
        T(talk, fly, 0.2f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        T(talk, idle, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
        // Vuelo
        T(idle, fly, 0.15f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        var fi = T(fly, idle, 0.2f); fi.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed"); fi.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
        // Fin de Point y Happy
        foreach (var s in new[] { point, happy })
        {
            var tt = T(s, talk, 0.2f, true, 0.9f); tt.AddCondition(AnimatorConditionMode.If, 0, "Talking"); tt.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
            var ti = T(s, idle, 0.2f, true, 0.9f); ti.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking"); ti.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
            T(s, fly, 0.2f, true, 0.9f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    // ---------- prefab ----------
    static void BuildPrefab(Dictionary<string, Mesh> m, Material mat, AnimatorController ac)
    {
        var path = PrefabDir + "/" + Id + "_Visual.prefab";
        var root = BeginPrefab(path, Id + "_Visual", ac);
        var model = Part("Model", root.transform, Vector3.zero, null, null);
        var r = Part("Root", model.transform, Vector3.zero, null, null);
        Part("Body", r.transform, Vector3.zero, m["Body"], mat);
        Part("Wing_L", r.transform, new Vector3(-ShoulderR.x, ShoulderR.y, ShoulderR.z), m["Wing_L"], mat);
        Part("Wing_R", r.transform, ShoulderR, m["Wing_R"], mat);
        var lightGo = Part("Light", r.transform, Vector3.zero, null, null);
        var light = lightGo.GetComponent<Light>(); if (light == null) light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Hex("#FFD34D");
        light.range = LightRange;
        light.intensity = LightIdle;
        light.shadows = LightShadows.None;   // solo el sol o la luna proyectan sombra (style.md 2.2)
        light.bounceIntensity = 0f;
        light.renderMode = LightRenderMode.ForcePixel;
        light.lightmapBakeType = LightmapBakeType.Realtime;
        Part("SpeechAnchor", r.transform, new Vector3(0, 0.2f, 0), null, null);   // bocadillo de texto (F3-15)
        Part("TrailAnchor", r.transform, new Vector3(0, -0.07f, -0.03f), null, null); // estela de chispas (VFX)
        EndPrefab(root, path);
    }

    // =====================================================================================================
    // ---------- Utilidades (copia de la seccion "Comun a los ecos" de TrepadorBuilder.cs) ----------
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // Constructor de mallas: cada primitiva orienta sus caras hacia fuera de su centro y suaviza sus normales
    // por separado (borde fresnel suave sin unir piezas distintas). Color de vertice: R nucleo, G deshilachado.
    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Color> c = new List<Color>();
        public List<int> t = new List<int>();
        public List<int> group = new List<int>();
        public Color col = new Color(0, 0, 0, 1);
        int g = 0;

        void Begin() { g++; }

        void Tri(Vector3 a, Vector3 b, Vector3 d, Color ca, Color cb, Color cd, Vector3 center)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, (a + b + d) / 3f - center) < 0) { var tmp = b; b = d; d = tmp; var tc = cb; cb = cd; cd = tc; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(d); c.Add(ca); c.Add(cb); c.Add(cd);
            group.Add(g); group.Add(g); group.Add(g);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        static float Hash(int i, int j, int seed)
        {
            float x = Mathf.Sin(i * 12.9898f + j * 78.233f + seed * 37.719f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        // Elipsoide low-poly con bultos (lumpy = variacion relativa del radio)
        public void Ellipsoid(Vector3 center, Vector3 r, int lat, int lon, float lumpy, int seed)
        {
            Begin();
            Vector3 P(int i, int j)
            {
                j %= lon;
                float th = Mathf.PI * i / lat, ph = Mathf.PI * 2f * j / lon;
                float k = 1f;
                if (lumpy > 0f && i > 0 && i < lat) k += lumpy * (Hash(i, j, seed) * 2f - 1f);
                return center + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r.x, Mathf.Cos(th) * r.y, Mathf.Sin(th) * Mathf.Sin(ph) * r.z) * k;
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    var a = P(i, j); var b = P(i + 1, j); var d = P(i, j + 1); var e = P(i + 1, j + 1);
                    if (i == 0) Tri(a, e, b, col, col, col, center);
                    else if (i == lat - 1) Tri(a, d, b, col, col, col, center);
                    else { Tri(a, d, e, col, col, col, center); Tri(a, e, b, col, col, col, center); }
                }
        }

        static void Basis(Vector3 axis, out Vector3 u, out Vector3 w)
        {
            var refv = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            u = Vector3.Cross(axis, refv).normalized;
            w = Vector3.Cross(axis, u).normalized;
        }

        // Cono / piramide de n lados de la base al pico (con tapa)
        public void Cone(Vector3 baseCenter, Vector3 tip, float r, int n, Color cBase, Color cTip)
        {
            Begin();
            var axis = (tip - baseCenter).normalized;
            Basis(axis, out var u, out var w);
            var center = baseCenter + (tip - baseCenter) * 0.3f;
            var ring = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / n * Mathf.PI * 2f;
                ring[i] = baseCenter + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * r;
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Tri(ring[i], ring[j], tip, cBase, cBase, cTip, center);
                Tri(baseCenter, ring[j], ring[i], cBase, cBase, cBase, center);
            }
        }

        // Tubo (prisma de n lados) entre dos puntos, con tapas
        public void Tube(Vector3 a, Vector3 b, float ra, float rb, int n)
        {
            Begin();
            var axis = (b - a).normalized;
            Basis(axis, out var u, out var w);
            var center = (a + b) * 0.5f;
            var ra2 = new Vector3[n]; var rb2 = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float ang = (i + 0.5f) / n * Mathf.PI * 2f;
                var dir = u * Mathf.Cos(ang) + w * Mathf.Sin(ang);
                ra2[i] = a + dir * ra; rb2[i] = b + dir * rb;
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Tri(ra2[i], rb2[i], rb2[j], col, col, col, center);
                Tri(ra2[i], rb2[j], ra2[j], col, col, col, center);
                Tri(a, ra2[i], ra2[j], col, col, col, center);
                Tri(b, rb2[j], rb2[i], col, col, col, center);
            }
        }

        // Tubo por una polilinea (una primitiva por tramo) con radio de inicio a fin
        public void Limb(Vector3[] pts, float r0, float r1, int n, Color c0, Color c1)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float k0 = i / (float)(pts.Length - 1), k1 = (i + 1) / (float)(pts.Length - 1);
                col = Color.Lerp(c0, c1, k0);
                Tube(pts[i], pts[i + 1], Mathf.Lerp(r0, r1, k0), Mathf.Lerp(r0, r1, k1), n);
            }
        }

        // Octaedro (chispa)
        public void Octa(Vector3 center, float r)
        {
            Begin();
            var px = center + Vector3.right * r; var nx = center - Vector3.right * r;
            var py = center + Vector3.up * r; var ny = center - Vector3.up * r;
            var pz = center + Vector3.forward * r; var nz = center - Vector3.forward * r;
            var ring = new[] { px, pz, nx, nz };
            for (int i = 0; i < 4; i++)
            {
                var a = ring[i]; var b = ring[(i + 1) % 4];
                Tri(a, b, py, col, col, col, center);
                Tri(a, b, ny, col, col, col, center);
            }
        }

        public Mesh ToMesh(string name)
        {
            // normales suavizadas por primitiva (agrupa vertices iguales del mismo grupo)
            var faceN = new Vector3[t.Count / 3];
            for (int f = 0; f < faceN.Length; f++)
                faceN[f] = Vector3.Cross(v[t[f * 3 + 1]] - v[t[f * 3]], v[t[f * 3 + 2]] - v[t[f * 3]]);
            var acc = new Dictionary<(int, Vector3Int), Vector3>();
            (int, Vector3Int) Key(int i) => (group[i], Vector3Int.RoundToInt(v[i] * 10000f));
            for (int f = 0; f < faceN.Length; f++)
                for (int k = 0; k < 3; k++)
                {
                    var key = Key(t[f * 3 + k]);
                    acc[key] = (acc.TryGetValue(key, out var s) ? s : Vector3.zero) + faceN[f];
                }
            var normals = new Vector3[v.Count];
            for (int i = 0; i < v.Count; i++) normals[i] = acc[Key(i)].normalized;

            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.SetNormals(normals);
            m.RecalculateBounds();
            return m;
        }
    }

    static Mesh SaveMesh(Mesh mesh, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ---------- curvas y clips (animacion por transform) ----------
    static float CurLen = 1f; // duracion del clip en construccion (las curvas constantes no deben alargarlo)

    static void SmoothKeys(AnimationCurve c)
    {
        for (int i = 0; i < c.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
        }
    }

    // valores repartidos en el ciclo; el ultimo repite el primero
    static AnimationCurve Loop(float len, params float[] vals)
    {
        var keys = new Keyframe[vals.Length + 1];
        for (int i = 0; i < vals.Length; i++) keys[i] = new Keyframe(len * i / vals.Length, vals[i]);
        keys[vals.Length] = new Keyframe(len, vals[0]);
        var c = new AnimationCurve(keys); SmoothKeys(c); return c;
    }

    // pares tiempo, valor
    static AnimationCurve Keys(params float[] tv)
    {
        var keys = new Keyframe[tv.Length / 2];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
        var c = new AnimationCurve(keys); SmoothKeys(c); return c;
    }

    static AnimationCurve C(float v) => AnimationCurve.Constant(0, CurLen, v);

    static void Pos(AnimationClip clip, string path, Vector3 rest, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        clip.SetCurve(path, typeof(Transform), "localPosition.x", x ?? C(rest.x));
        clip.SetCurve(path, typeof(Transform), "localPosition.y", y ?? C(rest.y));
        clip.SetCurve(path, typeof(Transform), "localPosition.z", z ?? C(rest.z));
    }

    static void Rot(AnimationClip clip, string path, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.x", x ?? C(0));
        clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.y", y ?? C(0));
        clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", z ?? C(0));
    }

    static void Scl(AnimationClip clip, string path, AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        clip.SetCurve(path, typeof(Transform), "localScale.x", x ?? C(1));
        clip.SetCurve(path, typeof(Transform), "localScale.y", y ?? C(1));
        clip.SetCurve(path, typeof(Transform), "localScale.z", z ?? C(1));
    }

    static AnimationClip NewClip(string id, string name, bool loop, float len)
    {
        CurLen = len;
        var clip = new AnimationClip { name = id + "_" + name, frameRate = 30 };
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        return clip;
    }

    static AnimationClip SaveClip(AnimationClip clip, string dir)
    {
        var path = dir + "/" + clip.name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null) { EditorUtility.CopySerialized(clip, existing); Object.DestroyImmediate(clip); return existing; }
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // ---------- prefabs ----------
    static GameObject BeginPrefab(string path, string name, AnimatorController ac)
    {
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
        root.name = name;
        var anim = root.GetComponent<Animator>(); if (anim == null) anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = ac;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms; // style.md 2.3 (la logica no depende de la animacion)
        return root;
    }

    static void EndPrefab(GameObject root, string path)
    {
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        if (exists) PrefabUtility.UnloadPrefabContents(root);
        else Object.DestroyImmediate(root);
    }

    // Busca o crea una pieza (asi el prefab conserva sus fileID entre ejecuciones)
    static GameObject Part(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat)
    {
        var t = parent.Find(name);
        var go = t != null ? t.gameObject : new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        if (mesh != null)
        {
            var mf = go.GetComponent<MeshFilter>(); if (mf == null) mf = go.AddComponent<MeshFilter>(); // en el Editor GetComponent devuelve un null falso: no usar ??
            mf.sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>(); if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // los ecos no proyectan sombra
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
        return go;
    }
}
