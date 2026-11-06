// Faro a la Deriva - F3-02. Constructor del Trepador PLACEHOLDER (ficha: docs/design/characters/Trepador.md).
// Genera o actualiza en su sitio (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Characters/Ecos/Eco_Niebla_Base.mat (plantilla del shader compartido Eco_Niebla.shader)
//   Assets/_Game/Art/Characters/Trepador/{Meshes,Materials,Animations}
//   Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab
// Vive fuera de Assets/ a proposito: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Trepador/TrepadorBuilder.cs" --entry "TrepadorBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Despues: ArtSource/Characters/Ecos/EcosVerify.cs y EcosCapture.cs, y revisar la consola.
// La seccion "Comun a los ecos" es una copia identica de la de ChispaGrisBuilder.cs: si se cambia una, cambiar la otra.
// Cuando llegue el modelo definitivo este script deja de usarse: se reemplaza el hijo Model a mano.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class TrepadorBuilder
{
    const string Id = "Trepador";
    const string ArtRoot = "Assets/_Game/Art/Characters/" + Id;
    const string MeshDir = ArtRoot + "/Meshes";
    const string MatDir = ArtRoot + "/Materials";
    const string AnimDir = ArtRoot + "/Animations";

    // Medidas (m). Raiz a los pies (vientre hacia -Y), mira hacia +Z. Para trepar, la IA gira la raiz
    // para que su +Y coincida con la normal de la pared del faro.
    static readonly Vector3 BodyPivot = new Vector3(0, 0.40f, 0.05f); // centro del torax; pivote comun de cuerpo y patas
    static readonly Vector3 EyesPos = new Vector3(0, 0.42f, 0.50f);   // entre los dos ojos (espacio de la criatura)

    // Velocidad para la que se animo la marcha (m/s) y rango del blend tree
    public const float MoveSlow = 0.5f, MoveSlowTimeScale = 0.4f, MoveFast = 3f, MoveFastTimeScale = 1.2f;

    public static string Run()
    {
        foreach (var d in new[] { EcosDir, ArtRoot, MeshDir, MatDir, AnimDir, PrefabDir })
            EnsureFolder(d);
        var log = new System.Text.StringBuilder();

        var meshes = BuildMeshes();
        int tris = meshes.Values.Sum(m => m.triangles.Length / 3);
        log.AppendLine("Triangulos Trepador: " + tris);

        var mat = BuildEcoMaterial(MatDir + "/Eco_" + Id + ".mat", m =>
        {
            m.SetFloat("_FrayAmount", 0.4f);    // menos que la Chispa: las patas finas no deben desaparecer
            m.SetFloat("_WobbleAmount", 0.01f);
            m.SetFloat("_NoiseScale", 6f);
            m.SetFloat("_CoreIntensity", 1.8f);
            m.SetFloat("_FresnelStrength", 0.32f);
        });

        var clips = BuildClips();
        var ac = BuildController(AnimDir + "/" + Id + ".controller", clips, MoveSlow, MoveSlowTimeScale, MoveFast, MoveFastTimeScale);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/" + Id + ".controller");

        BuildPrefab(meshes, mat, ac);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log.AppendLine("OK");
        return log.ToString();
    }

    // ---------- mallas ----------
    // Color de vertice: R = nucleo, G = deshilachado
    static readonly Color CHead = new Color(0, 0.2f, 0, 1), CThorax = new Color(0, 0.3f, 0, 1), CAbdomen = new Color(0, 0.45f, 0, 1),
        CSpikeBase = new Color(0, 0.5f, 0, 1), CSpikeTip = new Color(0, 0.9f, 0, 1), CEye = new Color(1, 0, 0, 1),
        CLeg = new Color(0, 0.1f, 0, 1), CClaw = new Color(0, 0.3f, 0, 1), CClawTip = new Color(0, 0.6f, 0, 1);

    // Pata: cadera, rodilla, pie y punta de la garra (lado derecho, x > 0; el izquierdo se refleja)
    struct Leg { public Vector3 hip, knee, foot, clawMid, clawTip; public bool raptorial; }
    static readonly Leg[] Legs =
    {
        // 1: delanteras, garras largas hacia delante (rasgo unico, style.md 3.3)
        new Leg { hip = new Vector3(0.12f, 0.38f, 0.22f), knee = new Vector3(0.34f, 0.64f, 0.32f), foot = new Vector3(0.42f, 0.03f, 0.48f),
                  clawMid = new Vector3(0.40f, 0.09f, 0.62f), clawTip = new Vector3(0.30f, 0.02f, 0.74f), raptorial = true },
        // 2: centrales, hacia fuera
        new Leg { hip = new Vector3(0.15f, 0.40f, 0.10f), knee = new Vector3(0.46f, 0.66f, 0.10f), foot = new Vector3(0.66f, 0.022f, 0.04f),
                  clawTip = new Vector3(0.74f, 0.0f, -0.02f) },
        // 3: traseras, hacia atras (forma de "X" vista desde arriba)
        new Leg { hip = new Vector3(0.13f, 0.41f, -0.04f), knee = new Vector3(0.42f, 0.62f, -0.18f), foot = new Vector3(0.58f, 0.022f, -0.40f),
                  clawTip = new Vector3(0.64f, 0.0f, -0.48f) },
    };

    static Vector3 Mirror(Vector3 p, float s) => new Vector3(p.x * s, p.y, p.z);

    static void AddLeg(MB mb, Leg l, float side)
    {
        var o = BodyPivot;
        mb.Limb(new[] { Mirror(l.hip, side) - o, Mirror(l.knee, side) - o, Mirror(l.foot, side) - o }, 0.036f, 0.022f, 4, CLeg, CLeg);
        if (l.raptorial)
            mb.Limb(new[] { Mirror(l.foot, side) - o, Mirror(l.clawMid, side) - o, Mirror(l.clawTip, side) - o }, 0.034f, 0.006f, 4, CClaw, CClawTip);
        else
            mb.Cone(Mirror(l.foot, side) - o, Mirror(l.clawTip, side) - o, 0.022f, 4, CClaw, CClawTip);
    }

    static Dictionary<string, Mesh> BuildMeshes()
    {
        var parts = new Dictionary<string, MB>();
        var o = BodyPivot;

        // Cuerpo: cabeza, torax y abdomen largos y bajos, puas dorsales, aguijon y dos ojos en fila
        var body = new MB();
        body.col = CHead; body.Ellipsoid(new Vector3(0, 0.38f, 0.38f) - o, new Vector3(0.12f, 0.10f, 0.13f), 5, 8, 0.05f, 11);
        body.col = CThorax; body.Ellipsoid(new Vector3(0, 0.40f, 0.12f) - o, new Vector3(0.16f, 0.12f, 0.19f), 5, 10, 0.08f, 12);
        body.col = CAbdomen; body.Ellipsoid(new Vector3(0, 0.43f, -0.24f) - o, new Vector3(0.14f, 0.11f, 0.26f), 5, 10, 0.12f, 13);
        body.Cone(new Vector3(0, 0.44f, -0.46f) - o, new Vector3(0, 0.50f, -0.68f) - o, 0.07f, 4, CSpikeBase, CSpikeTip);
        body.Cone(new Vector3(0, 0.49f, 0.16f) - o, new Vector3(0.02f, 0.61f, 0.10f) - o, 0.04f, 4, CSpikeBase, CSpikeTip);
        body.Cone(new Vector3(0, 0.51f, -0.12f) - o, new Vector3(-0.03f, 0.65f, -0.18f) - o, 0.045f, 4, CSpikeBase, CSpikeTip);
        body.Cone(new Vector3(0, 0.51f, -0.34f) - o, new Vector3(0.02f, 0.63f, -0.42f) - o, 0.04f, 4, CSpikeBase, CSpikeTip);
        body.Cone(new Vector3(0, 0.48f, -0.48f) - o, new Vector3(0, 0.57f, -0.56f) - o, 0.035f, 4, CSpikeBase, CSpikeTip);
        body.col = CEye;
        foreach (float s in new[] { -1f, 1f })
            body.Ellipsoid(new Vector3(0.05f * s, 0.42f, 0.505f) - o, new Vector3(0.036f, 0.036f, 0.026f), 3, 6, 0f, 0);
        parts["Body"] = body;

        // Patas en dos grupos de tripode (marcha alterna): A = I1, D2, I3; B = D1, I2, D3
        var legsA = new MB(); var legsB = new MB();
        AddLeg(legsA, Legs[0], -1f); AddLeg(legsA, Legs[1], 1f); AddLeg(legsA, Legs[2], -1f);
        AddLeg(legsB, Legs[0], 1f); AddLeg(legsB, Legs[1], -1f); AddLeg(legsB, Legs[2], 1f);
        parts["Legs_A"] = legsA; parts["Legs_B"] = legsB;

        var meshes = new Dictionary<string, Mesh>();
        foreach (var kv in parts)
            meshes[kv.Key] = SaveMesh(kv.Value.ToMesh(Id + "_" + kv.Key), MeshDir + "/" + Id + "_" + kv.Key + ".asset");
        return meshes;
    }

    // ---------- animaciones ----------
    const string PRoot = "Model/Root", PBody = "Model/Root/Body", PLegsA = "Model/Root/Legs_A", PLegsB = "Model/Root/Legs_B";

    static Dictionary<string, AnimationClip> BuildClips()
    {
        var clips = new Dictionary<string, AnimationClip>();
        float by = BodyPivot.y, bz = BodyPivot.z;

        // Idle: respira pegado al suelo, la cabeza tantea (1,6 s)
        {
            float L = 1.6f; var c = NewClip(Id, "Idle", true, L);
            Pos(c, PRoot, Vector3.zero, null, null, null);
            Rot(c, PRoot, null, null, null);
            Pos(c, PBody, BodyPivot, null, Loop(L, by, by - 0.015f), null);
            Rot(c, PBody, Loop(L, 0f, -2f), Loop(L, 0f, 5f, 0f, -5f), null);
            Scl(c, PBody, null, null, null);
            Pos(c, PLegsA, BodyPivot, null, null, null);
            Pos(c, PLegsB, BodyPivot, null, null, null);
            Scl(c, PLegsA, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Idle"] = SaveClip(c, AnimDir);
        }
        // Move: reptar en tripode alterno (0,6 s por ciclo a 2,5 m/s). Igual al trepar: la IA gira la raiz.
        {
            float L = 0.6f; var c = NewClip(Id, "Move", true, L);
            Pos(c, PRoot, Vector3.zero, null, null, null);
            Rot(c, PRoot, null, null, null);
            Pos(c, PBody, BodyPivot, null, Loop(L, by, by + 0.02f, by, by + 0.02f), null);
            Rot(c, PBody, null, Loop(L, 3f, 0f, -3f, 0f), Loop(L, -3f, 0f, 3f, 0f));
            Scl(c, PBody, null, null, null);
            Pos(c, PLegsA, BodyPivot, null, Keys(0f, by, 0.15f, by + 0.06f, 0.3f, by, 0.6f, by), Keys(0f, bz - 0.09f, 0.3f, bz + 0.09f, 0.6f, bz - 0.09f));
            Pos(c, PLegsB, BodyPivot, null, Keys(0f, by, 0.3f, by, 0.45f, by + 0.06f, 0.6f, by), Keys(0f, bz + 0.09f, 0.3f, bz - 0.09f, 0.6f, bz + 0.09f));
            Scl(c, PLegsA, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Move"] = SaveClip(c, AnimDir);
        }
        // Attack: se levanta sobre las patas traseras y golpea con las garras (0,6 s)
        {
            var c = NewClip(Id, "Attack", false, 0.6f);
            Pos(c, PRoot, Vector3.zero, null, Keys(0f, 0f, 0.2f, 0.12f, 0.32f, 0f, 0.6f, 0f), Keys(0f, 0f, 0.2f, -0.05f, 0.32f, 0.15f, 0.6f, 0f));
            Rot(c, PRoot, Keys(0f, 0f, 0.2f, -22f, 0.32f, 8f, 0.6f, 0f), null, null);
            Pos(c, PBody, BodyPivot, null, null, null);
            Rot(c, PBody, Keys(0f, 0f, 0.2f, -8f, 0.32f, 6f, 0.6f, 0f), null, null);
            Scl(c, PBody, null, null, null);
            Pos(c, PLegsA, BodyPivot, null, null, Keys(0f, bz, 0.2f, bz - 0.04f, 0.32f, bz + 0.10f, 0.6f, bz));
            Pos(c, PLegsB, BodyPivot, null, null, Keys(0f, bz, 0.2f, bz - 0.04f, 0.32f, bz + 0.10f, 0.6f, bz));
            Scl(c, PLegsA, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Attack"] = SaveClip(c, AnimDir);
        }
        // Hit: retrocede encogido (0,35 s)
        {
            var c = NewClip(Id, "Hit", false, 0.35f);
            Pos(c, PRoot, Vector3.zero, null, null, Keys(0f, 0f, 0.07f, -0.15f, 0.35f, 0f));
            Rot(c, PRoot, null, null, null);
            Pos(c, PBody, BodyPivot, null, null, null);
            Rot(c, PBody, Keys(0f, 0f, 0.07f, -12f, 0.35f, 0f), null, Keys(0f, 0f, 0.07f, 6f, 0.35f, 0f));
            Scl(c, PBody, Keys(0f, 1f, 0.07f, 1.1f, 0.35f, 1f), Keys(0f, 1f, 0.07f, 0.85f, 0.35f, 1f), null);
            Pos(c, PLegsA, BodyPivot, null, null, null);
            Pos(c, PLegsB, BodyPivot, null, null, null);
            Scl(c, PLegsA, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Hit"] = SaveClip(c, AnimDir);
        }
        // Stunned: cuerpo bajo que se balancea, patas con espasmos (1,2 s, bucle)
        {
            float L = 1.2f; var c = NewClip(Id, "Stunned", true, L);
            Pos(c, PRoot, Vector3.zero, null, null, null);
            Rot(c, PRoot, null, null, null);
            Pos(c, PBody, BodyPivot, null, C(by - 0.05f), null);
            Rot(c, PBody, Loop(L, 4f, -4f), null, Loop(L, -12f, 12f));
            Scl(c, PBody, null, null, null);
            Pos(c, PLegsA, BodyPivot, null, Loop(L, by, by + 0.04f, by, by), null);
            Pos(c, PLegsB, BodyPivot, null, Loop(L, by, by, by + 0.04f, by), null);
            Scl(c, PLegsA, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Stunned"] = SaveClip(c, AnimDir);
        }
        // Die: da un salto y cae panza arriba con las patas recogidas; la disolucion la hace el material (1 s)
        {
            var c = NewClip(Id, "Die", false, 1f);
            Pos(c, PRoot, Vector3.zero, null, Keys(0f, 0f, 0.25f, 0.45f, 0.5f, 0.8f, 0.7f, 0.74f, 1f, 0.76f), null);
            Rot(c, PRoot, null, null, Keys(0f, 0f, 0.5f, 170f, 0.7f, 180f, 1f, 180f));
            Pos(c, PBody, BodyPivot, null, null, null);
            Rot(c, PBody, null, null, null);
            Scl(c, PBody, null, null, null);
            Pos(c, PLegsA, BodyPivot, null, null, null);
            Pos(c, PLegsB, BodyPivot, null, null, null);
            Scl(c, PLegsA, Keys(0f, 1f, 1f, 0.7f), Keys(0f, 1f, 1f, 0.55f), null);
            Scl(c, PLegsB, Keys(0f, 1f, 1f, 0.7f), Keys(0f, 1f, 1f, 0.55f), null);
            clips["Die"] = SaveClip(c, AnimDir);
        }
        return clips;
    }

    // ---------- prefab ----------
    static void BuildPrefab(Dictionary<string, Mesh> m, Material mat, AnimatorController ac)
    {
        var path = PrefabDir + "/" + Id + "_Visual.prefab";
        var root = BeginPrefab(path, Id + "_Visual", ac);
        var model = Part("Model", root.transform, Vector3.zero, null, null);
        var r = Part("Root", model.transform, Vector3.zero, null, null);
        var body = Part("Body", r.transform, BodyPivot, m["Body"], mat);
        Part("CoreAnchor", body.transform, EyesPos - BodyPivot, null, null); // entre los ojos, para VFX y apuntado
        Part("Legs_A", r.transform, BodyPivot, m["Legs_A"], mat);
        Part("Legs_B", r.transform, BodyPivot, m["Legs_B"], mat);
        EndPrefab(root, path);
    }

    // =====================================================================================================
    // ---------- Comun a los ecos (copia identica en ChispaGrisBuilder.cs) ----------
    const string EcosDir = "Assets/_Game/Art/Characters/Ecos";
    const string ShaderPath = EcosDir + "/Eco_Niebla.shader";
    const string BaseMatPath = EcosDir + "/Eco_Niebla_Base.mat";
    const string PrefabDir = "Assets/_Game/Prefabs/Enemies";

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

    // Plantilla con los valores por defecto del shader + material del tipo de eco (style.md 2.3: uno por tipo)
    static Material BuildEcoMaterial(string path, System.Action<Material> setup)
    {
        AssetDatabase.ImportAsset(ShaderPath);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var baseMat = AssetDatabase.LoadAssetAtPath<Material>(BaseMatPath);
        if (baseMat == null) { baseMat = new Material(shader) { name = "Eco_Niebla_Base" }; AssetDatabase.CreateAsset(baseMat, BaseMatPath); }
        baseMat.shader = shader;
        baseMat.enableInstancing = false;
        EditorUtility.SetDirty(baseMat);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.CopyPropertiesFromMaterial(baseMat);
        // estados siempre en reposo en el asset (la IA los anima en una instancia temporal)
        mat.SetFloat("_HitFlash", 0f); mat.SetFloat("_Stunned", 0f); mat.SetFloat("_Dissolve", 0f);
        setup(mat);
        mat.enableInstancing = false;
        mat.renderQueue = -1;
        EditorUtility.SetDirty(mat);
        return mat;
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

    // ---------- Animator Controller comun de los ecos ----------
    // Parametros: Speed (float, m/s), IsGrounded (bool, sin uso por ahora), Attack, Hit, Die (trigger), Stunned (bool).
    // Prioridad en cada estado: Die > Hit > Stunned > Attack > locomocion. Die no tiene salida.
    // Less 0,1 / Greater 0,0999: con Speed == 0,1 siempre hay una salida.
    const float MoveEpsilon = 0.1f, MoveEpsilonHigh = 0.0999f;

    static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips, float slow, float slowTs, float fast, float fastTs)
    {
        // Reutiliza el asset si existe (conserva el GUID que referencia el prefab) y lo vacia
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ac == null) ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        else
        {
            ac.parameters = new AnimatorControllerParameter[0];
            var oldSm = ac.layers[0].stateMachine;
            foreach (var st in oldSm.states.ToArray()) oldSm.RemoveState(st.state);
            foreach (var tr in oldSm.anyStateTransitions.ToArray()) oldSm.RemoveAnyStateTransition(tr);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is BlendTree) Object.DestroyImmediate(o, true);
        }

        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter(new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Stunned", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        var idle = sm.AddState("Idle", new Vector3(300, 0, 0)); idle.motion = clips["Idle"];

        var tree = new BlendTree { name = "Move", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(tree, ac);
        tree.AddChild(clips["Move"], slow);
        tree.AddChild(clips["Move"], fast);
        var ch = tree.children;
        ch[0].timeScale = slowTs; ch[1].timeScale = fastTs;
        tree.children = ch;
        var move = sm.AddState("Move", new Vector3(300, 120, 0)); move.motion = tree;

        var attack = sm.AddState("Attack", new Vector3(600, -60, 0)); attack.motion = clips["Attack"];
        var hit = sm.AddState("Hit", new Vector3(600, 60, 0)); hit.motion = clips["Hit"];
        var stunned = sm.AddState("Stunned", new Vector3(600, 180, 0)); stunned.motion = clips["Stunned"];
        var die = sm.AddState("Die", new Vector3(900, 60, 0)); die.motion = clips["Die"];
        sm.defaultState = idle;

        AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur, bool exit = false, float exitTime = 0f)
        {
            var t = from.AddTransition(to);
            t.duration = dur; t.hasExitTime = exit; t.exitTime = exitTime; t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            return t;
        }

        // Morir: desde cualquier estado vivo (primera transicion = mas prioridad)
        foreach (var s in new[] { idle, move, attack, hit, stunned })
            T(s, die, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Die");
        // Golpe
        foreach (var s in new[] { idle, move, attack, stunned })
            T(s, hit, 0.03f).AddCondition(AnimatorConditionMode.If, 0, "Hit");
        // Aturdido
        foreach (var s in new[] { idle, move, attack })
            T(s, stunned, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
        T(stunned, idle, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
        // Ataque
        foreach (var s in new[] { idle, move })
            T(s, attack, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        // Locomocion
        T(idle, move, 0.1f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        T(move, idle, 0.15f).AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");

        // Fin de Attack y Hit: vuelve segun Stunned y Speed
        foreach (var s in new[] { attack, hit })
        {
            T(s, stunned, 0.1f, true, 0.9f).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
            var ti = T(s, idle, 0.1f, true, 0.9f);
            ti.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            ti.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
            var tm = T(s, move, 0.1f, true, 0.9f);
            tm.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            tm.AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        }

        EditorUtility.SetDirty(ac);
        return ac;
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
