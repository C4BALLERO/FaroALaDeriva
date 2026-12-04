// Faro a la Deriva - F4-06. Capturas de las fichas de la Zona 2 (docs/adjuntos/<nombre>-dia.png y <nombre>-noche.png).
// Cada imagen son dos paneles de 640x720: a la izquierda el personaje de tres cuartos con un guardafaros (1,8 m) al lado
// para la escala; a la derecha su accion (ataque, beber, salir del agua, invocar, bendicion o enfado).
// Se monta en escenas de previsualizacion (no abre ni ensucia la escena del Editor). De noche: luna #8FA8CC, ambiente
// #2C3E5C y bloom; el Tio de noche esta iluminado por las velas de su altar (#FF8A3D).
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/PersonajesZona2/PersonajesZona2Capture.cs" --entry "PersonajesZona2Capture.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Rubber Hose (RH-06): --entry "PersonajesZona2Capture.RunRH" saca solo los tres ecos con el prefijo "rh-"
// (docs/adjuntos/rh-bebedor-de-luz-dia.png, ...); las capturas de F4-06 no se sobrescriben.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class PersonajesZona2Capture
{
    const string Out = "docs/adjuntos/";
    const string Guard = "Assets/_Game/Prefabs/Characters/Guardafaro_Visual_P1_Rojo.prefab";
    const string Lleno = "Assets/_Game/Art/Characters/BebedorDeLuz/Materials/Bebedor_Lleno.mat";
    const int W = 640, H = 720;
    public static int Msaa = 4;

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    class Shot
    {
        public string Prefab, File;
        public float Height;          // altura del personaje (m) para encuadrar
        public float Lift;            // el Tio va sentado sobre un banco de esta altura
        public (string state, float t, float yaw, bool lleno) DayAct, NightAct;
    }

    static readonly Shot[] Shots =
    {
        new Shot { Prefab = "Assets/_Game/Prefabs/Enemies/BebedorDeLuz_Visual.prefab", File = "bebedor-de-luz", Height = 2.0f,
                   DayAct = ("Attack", 0.55f, 120f, false), NightAct = ("Drink", 0.62f, 120f, true) },
        new Shot { Prefab = "Assets/_Game/Prefabs/Enemies/Ahogado_Visual.prefab", File = "ahogado", Height = 2.3f,
                   DayAct = ("Attack", 0.56f, 125f, false), NightAct = ("Emerge", 0.55f, 160f, false) },
        new Shot { Prefab = "Assets/_Game/Prefabs/Enemies/CapitanDeNiebla_Visual.prefab", File = "capitan-de-niebla", Height = 4.0f,
                   DayAct = ("Attack", 0.38f, 150f, false), NightAct = ("Summon", 0.5f, 180f, false) },
        new Shot { Prefab = "Assets/_Game/Prefabs/Characters/ElTio_Visual.prefab", File = "el-tio", Height = 1.6f, Lift = 0.6f,
                   DayAct = ("Bless", 0.45f, 150f, false), NightAct = ("Angry", 0.45f, 160f, false) },
    };

    class Stage { public UnityEngine.SceneManagement.Scene scene; public Camera cam; public List<GameObject> objs = new List<GameObject>(); }

    public static string Run() => Capture(Shots, "");
    public static string RunRH() => Capture(Shots.Where(s => s.File != "el-tio").ToArray(), "rh-");

    static string Capture(Shot[] shots, string prefix)
    {
        var log = new System.Text.StringBuilder();
        foreach (var s in shots)
            foreach (var night in new[] { false, true })
            {
                // cada panel se renderiza dos veces: la primera compila las variantes del shader de esa luz
                Object.DestroyImmediate(Panel(s, night, false));
                var a = Panel(s, night, false);
                var b = Panel(s, night, true);
                var strip = new Texture2D(W * 2, H, TextureFormat.RGB24, false);
                strip.SetPixels(0, 0, W, H, a.GetPixels());
                strip.SetPixels(W, 0, W, H, b.GetPixels());
                for (int y = 0; y < H; y++) { strip.SetPixel(W - 1, y, Color.black); strip.SetPixel(W, y, Color.black); }
                strip.Apply();
                var file = prefix + s.File + (night ? "-noche.png" : "-dia.png");
                File.WriteAllBytes(Out + file, strip.EncodeToPNG());
                Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(strip);
                log.AppendLine(file + " " + W * 2 + "x" + H);
            }
        return log.ToString();
    }

    static Texture2D Panel(Shot s, bool night, bool action)
    {
        var st = NewStage(night, s.File == "el-tio");
        try
        {
            var act = night ? s.NightAct : s.DayAct;
            var go = Spawn(st, s.Prefab, new Vector3(0f, s.Lift, 0f), action ? act.yaw : 200f);
            if (action && act.lleno)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(Lleno);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
            }
            Pose(go.GetComponent<Animator>(), action ? act.state : "Idle", action ? act.t : 0.2f);
            if (s.Lift > 0f)
            {
                // banco del altar
                Box(st, new Vector3(0f, s.Lift * 0.5f, 0.1f), new Vector3(1.3f, s.Lift, 0.7f), night ? "#4A3A34" : "#8C8478");
                Box(st, new Vector3(0f, s.Lift + 0.4f, 0.45f), new Vector3(1.3f, 0.8f, 0.15f), night ? "#4A3A34" : "#8C8478");
            }
            float h = s.Height + s.Lift;
            if (!action)
            {
                var g = Spawn(st, Guard, new Vector3(-(0.5f + h * 0.35f), 0f, -0.4f), 160f);
                Pose(g.GetComponent<Animator>(), "Idle", 0.2f);
                float dist = Mathf.Max(h, 1.9f) * 2.9f + 1.0f;
                st.cam.transform.position = new Vector3(h * 0.35f, h * 0.6f, -dist);
                st.cam.transform.LookAt(new Vector3(-h * 0.16f, h * 0.47f, 0f));
            }
            else
            {
                float dist = h * 2.6f + 0.8f;
                st.cam.transform.position = new Vector3(h * 0.25f, h * 0.62f, -dist);
                st.cam.transform.LookAt(new Vector3(0f, h * 0.5f, 0f));
            }
            st.cam.fieldOfView = 30f;
            return Render(st);
        }
        finally { Close(st); }
    }

    static Stage NewStage(bool night, bool tio)
    {
        var st = new Stage { scene = EditorSceneManager.NewPreviewScene() };
        var sun = new GameObject("Sol");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = night ? Hex("#8FA8CC") : Hex("#FFE2B8");
        l.intensity = night ? (tio ? 0.25f : 0.7f) : 1.3f;
        l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(night ? 35f : 42f, night ? 150f : 200f, 0f);
        Add(st, sun);
        var fill = new GameObject("Ambiente");
        var f = fill.AddComponent<Light>();
        f.type = LightType.Directional;
        f.color = night ? Hex("#2C3E5C") : Hex("#9FC3C9");
        f.intensity = night ? 0.6f : 0.55f;
        f.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(25f, 20f, 0f);
        Add(st, fill);
        if (night && tio)
        {
            // velas del altar (FixedIslandsZona2Builder: Luz_Velas #FF8A3D, 7 m, 2,2) delante del Tio
            var cg = new GameObject("Velas");
            var c = cg.AddComponent<Light>();
            c.type = LightType.Point; c.color = Hex("#FF8A3D"); c.range = 7f; c.intensity = 2.2f; c.shadows = LightShadows.None;
            cg.transform.position = new Vector3(0.2f, 1.15f, -0.9f);
            Add(st, cg);
        }
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.DestroyImmediate(ground.GetComponent<Collider>());
        ground.transform.localScale = new Vector3(4f, 1f, 4f);
        ground.GetComponent<Renderer>().sharedMaterial = Flat(night ? "#3A4556" : (tio ? "#8C8478" : "#8A5A3B"));
        Add(st, ground);
        if (night)
        {
            var vol = new GameObject("Bloom").AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f); bloom.intensity.Override(0.8f); bloom.scatter.Override(0.6f);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            vol.sharedProfile = profile;
            Add(st, vol.gameObject);
        }
        var camGo = new GameObject("Cam");
        st.cam = camGo.AddComponent<Camera>();
        st.cam.clearFlags = CameraClearFlags.SolidColor;
        st.cam.backgroundColor = night ? Hex("#0E1726") : Hex("#5FB4C9");
        st.cam.farClipPlane = 200f;
        st.cam.scene = st.scene;
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = night;
        data.antialiasing = AntialiasingMode.None;
        Add(st, camGo);
        return st;
    }

    static Material Flat(string hex)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        m.SetColor("_BaseColor", Hex(hex));
        return m;
    }

    static void Box(Stage st, Vector3 pos, Vector3 size, string hex)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(b.GetComponent<Collider>());
        b.transform.position = pos; b.transform.localScale = size;
        b.GetComponent<Renderer>().sharedMaterial = Flat(hex);
        Add(st, b);
    }

    static void Add(Stage st, GameObject go) { EditorSceneManager.MoveGameObjectToScene(go, st.scene); st.objs.Add(go); }

    static GameObject Spawn(Stage st, string path, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), st.scene);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        st.objs.Add(go);
        return go;
    }

    static void Pose(Animator a, string state, float t)
    {
        if (a == null) return;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        a.Rebind();
        a.Play(state, 0, t);
        a.Update(0f);
        a.Update(0.0001f);
    }

    static Texture2D Render(Stage st)
    {
        foreach (var lg in st.objs.SelectMany(o => o.GetComponentsInChildren<LODGroup>())) lg.ForceLOD(0);
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Msaa };
        st.cam.targetTexture = rt;
        bool prevAsync = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        for (int i = 0; i < 4; i++) st.cam.Render();   // los primeros renders de una escena nueva salen incompletos
        ShaderUtil.allowAsyncCompilation = prevAsync;
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        st.cam.targetTexture = null;
        rt.Release(); Object.DestroyImmediate(rt);
        return tex;
    }

    static void Close(Stage st)
    {
        foreach (var o in st.objs) if (o != null) Object.DestroyImmediate(o);
        EditorSceneManager.ClosePreviewScene(st.scene);
    }
}
