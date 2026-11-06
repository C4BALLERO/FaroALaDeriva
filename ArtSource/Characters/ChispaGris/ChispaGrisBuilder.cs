// Faro a la Deriva - F3-02. Constructor de la Chispa Gris PLACEHOLDER (ficha: docs/design/characters/Chispa Gris.md).
// Genera o actualiza en su sitio (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Characters/Ecos/Eco_Niebla_Base.mat (plantilla del shader compartido Eco_Niebla.shader)
//   Assets/_Game/Art/Characters/ChispaGris/{Meshes,Materials,Animations}
//   Assets/_Game/Prefabs/Enemies/ChispaGris_Visual.prefab
// Vive fuera de Assets/ a proposito: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/ChispaGris/ChispaGrisBuilder.cs" --entry "ChispaGrisBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Despues: ArtSource/Characters/Ecos/EcosVerify.cs y EcosCapture.cs, y revisar la consola.
// La seccion "Comun a los ecos" es una copia identica de la de TrepadorBuilder.cs: si se cambia una, cambiar la otra.
// Cuando llegue el modelo definitivo este script deja de usarse: se reemplaza el hijo Model a mano.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ChispaGrisBuilder
{
    const string Id = "ChispaGris";
    const string ArtRoot = "Assets/_Game/Art/Characters/" + Id;
    const string MeshDir = ArtRoot + "/Meshes";
    const string MatDir = ArtRoot + "/Materials";
    const string AnimDir = ArtRoot + "/Animations";

    // Medidas (m). Raiz a los pies, mira hacia +Z.
    static readonly Vector3 BodyPivot = new Vector3(0, 0.28f, 0);          // centro de la bola
    static readonly Vector3 TailPivot = new Vector3(0, 0.06f, -0.26f);      // base de la cola (local al cuerpo)
    static readonly Vector3 LegsFrontPivot = new Vector3(0, 0.12f, 0.11f);
    static readonly Vector3 LegsBackPivot = new Vector3(0, 0.12f, -0.11f);
    static readonly Vector3 EyePos = new Vector3(0, 0.05f, 0.30f);          // local al cuerpo

    // Velocidad para la que se animo el salto (m/s) y rango del blend tree
    public const float MoveSlow = 1f, MoveSlowTimeScale = 0.5f, MoveFast = 6f, MoveFastTimeScale = 1.2f;

    public static string Run()
    {
        foreach (var d in new[] { EcosDir, ArtRoot, MeshDir, MatDir, AnimDir, PrefabDir })
            EnsureFolder(d);
        var log = new System.Text.StringBuilder();

        var meshes = BuildMeshes();
        int tris = meshes.Values.Sum(m => m.triangles.Length / 3);
        log.AppendLine("Triangulos Chispa Gris: " + tris);

        var mat = BuildEcoMaterial(MatDir + "/Eco_" + Id + ".mat", m =>
        {
            m.SetFloat("_FrayAmount", 0.55f);
            m.SetFloat("_WobbleAmount", 0.02f);
            m.SetFloat("_NoiseScale", 7f);
            m.SetFloat("_CoreIntensity", 1.8f);
            m.SetFloat("_FresnelStrength", 0.3f);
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
    static readonly Color CBody = new Color(0, 0.55f, 0, 1), CEye = new Color(1, 0, 0, 1),
        CSpikeBase = new Color(0, 0.5f, 0, 1), CSpikeTip = new Color(0, 0.9f, 0, 1),
        CTail = new Color(0, 0.8f, 0, 1), CTailTip = new Color(0, 1f, 0, 1), CSpark = new Color(0.35f, 1f, 0, 1),
        CLeg = new Color(0, 0.2f, 0, 1);

    static Dictionary<string, Mesh> BuildMeshes()
    {
        var parts = new Dictionary<string, MB>();
        var bodyR = new Vector3(0.27f, 0.21f, 0.30f);

        // Cuerpo: bola de humo baja y abultada, ojo central y puas asimetricas (local al cuerpo)
        var body = new MB();
        body.col = CBody; body.Ellipsoid(Vector3.zero, bodyR, 8, 14, 0.10f, 3);
        body.col = CEye; body.Ellipsoid(new Vector3(0, 0.05f, 0.275f), new Vector3(0.09f, 0.09f, 0.06f), 4, 8, 0f, 0);
        // puas: direccion y largo (exageradas para la distancia, style.md 3.4)
        var spikes = new (Vector3 dir, float len)[]
        {
            (new Vector3(0f, 1f, -0.1f), 0.16f), (new Vector3(0.45f, 0.9f, 0.15f), 0.14f), (new Vector3(-0.5f, 0.85f, -0.05f), 0.15f),
            (new Vector3(0.3f, 0.75f, -0.6f), 0.14f), (new Vector3(-0.35f, 0.7f, -0.55f), 0.15f), (new Vector3(0.8f, 0.45f, 0.1f), 0.12f),
            (new Vector3(-0.85f, 0.4f, 0.2f), 0.11f), (new Vector3(0.1f, 0.85f, 0.5f), 0.12f),
        };
        foreach (var s in spikes)
        {
            var d = s.dir.normalized;
            var surf = d / Mathf.Sqrt(Sq(d.x / bodyR.x) + Sq(d.y / bodyR.y) + Sq(d.z / bodyR.z));
            body.Cone(surf * 0.8f, surf + d * s.len, 0.055f, 4, CSpikeBase, CSpikeTip);
        }
        parts["Body"] = body;

        // Cola de chispas en zigzag (pivote en su base). Zigzag a los lados y hacia arriba: asoma por encima de la bola
        // vista de frente (hasta ~0,85 m) y se lee tambien de perfil.
        var tail = new MB();
        var pts = new[] { new Vector3(0, 0.06f, -0.26f), new Vector3(0.15f, 0.18f, -0.36f), new Vector3(-0.14f, 0.30f, -0.42f),
                          new Vector3(0.13f, 0.42f, -0.48f), new Vector3(-0.04f, 0.54f, -0.52f) };
        for (int i = 0; i < pts.Length - 1; i++)
        {
            float k0 = i / (float)(pts.Length - 1), k1 = (i + 1) / (float)(pts.Length - 1);
            tail.col = Color.Lerp(CTail, CTailTip, k0);
            tail.Tube(pts[i] - TailPivot, pts[i + 1] - TailPivot, Mathf.Lerp(0.065f, 0.03f, k0), Mathf.Lerp(0.065f, 0.03f, k1), 3);
        }
        tail.col = CSpark;
        for (int i = 1; i < pts.Length; i++)
            tail.Octa(pts[i] - TailPivot, Mathf.Lerp(0.055f, 0.04f, i / (float)pts.Length));
        parts["Tail"] = tail;

        // Patitas cortas (dos pares) para los saltos
        foreach (var front in new[] { true, false })
        {
            var legs = new MB();
            var pivot = front ? LegsFrontPivot : LegsBackPivot;
            float zr = front ? 0.11f : -0.11f, zf = front ? 0.16f : -0.15f;
            foreach (float s in new[] { -1f, 1f })
                legs.Cone(new Vector3(0.14f * s, 0.14f, zr) - pivot, new Vector3(0.17f * s, 0f, zf) - pivot, 0.045f, 4, CLeg, CLeg);
            parts[front ? "Legs_Front" : "Legs_Back"] = legs;
        }

        var meshes = new Dictionary<string, Mesh>();
        foreach (var kv in parts)
            meshes[kv.Key] = SaveMesh(kv.Value.ToMesh(Id + "_" + kv.Key), MeshDir + "/" + Id + "_" + kv.Key + ".asset");
        return meshes;
    }

    static float Sq(float x) => x * x;

    // ---------- animaciones ----------
    const string PRoot = "Model/Root", PBody = "Model/Root/Body", PTail = "Model/Root/Body/Tail",
        PLegsF = "Model/Root/Legs_Front", PLegsB = "Model/Root/Legs_Back";

    static Dictionary<string, AnimationClip> BuildClips()
    {
        var clips = new Dictionary<string, AnimationClip>();
        float by = BodyPivot.y;

        // Idle: la bola respira, mira a los lados y la cola chisporrotea (1,2 s)
        {
            float L = 1.2f; var c = NewClip(Id, "Idle", true, L);
            Pos(c, PRoot, Vector3.zero, null, null, null);
            Pos(c, PBody, BodyPivot, null, Loop(L, by, by + 0.015f), null);
            Scl(c, PBody, Loop(L, 1f, 0.98f), Loop(L, 1f, 1.05f), Loop(L, 1f, 0.98f));
            Rot(c, PBody, null, Loop(L, 0f, 8f, 0f, -8f), null);
            Rot(c, PTail, Loop(L, 0f, -6f), null, Loop(L, -10f, 10f));
            Rot(c, PLegsF, null, null, null);
            Rot(c, PLegsB, null, null, null);
            Scl(c, PLegsF, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Idle"] = SaveClip(c, AnimDir);
        }
        // Move: carrera a saltos (0,4 s por salto, ~2 m a 5 m/s)
        {
            float L = 0.4f; var c = NewClip(Id, "Move", true, L);
            Pos(c, PRoot, Vector3.zero, null, Keys(0f, 0f, 0.06f, 0f, 0.2f, 0.16f, 0.34f, 0f, 0.4f, 0f), null);
            Pos(c, PBody, BodyPivot, null, null, null);
            Scl(c, PBody, Keys(0f, 1.1f, 0.08f, 0.94f, 0.2f, 0.98f, 0.34f, 1.08f, 0.4f, 1.1f),
                          Keys(0f, 0.85f, 0.08f, 1.14f, 0.2f, 1.05f, 0.34f, 0.9f, 0.4f, 0.85f),
                          Keys(0f, 1.1f, 0.08f, 0.94f, 0.2f, 0.98f, 0.34f, 1.08f, 0.4f, 1.1f));
            Rot(c, PBody, Keys(0f, 8f, 0.2f, -6f, 0.4f, 8f), null, Loop(L, 0f, 3f, 0f, -3f));
            Rot(c, PTail, Keys(0f, -15f, 0.2f, 20f, 0.4f, -15f), null, Loop(L, -12f, 12f));
            Rot(c, PLegsF, Keys(0f, 10f, 0.1f, 30f, 0.22f, -35f, 0.34f, -10f, 0.4f, 10f), null, null);
            Rot(c, PLegsB, Keys(0f, 10f, 0.1f, 45f, 0.22f, 20f, 0.34f, -5f, 0.4f, 10f), null, null);
            Scl(c, PLegsF, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Move"] = SaveClip(c, AnimDir);
        }
        // Attack: se encoge, salta al frente erizado y vuelve (0,5 s). El dano lo decide la logica, no este clip.
        {
            var c = NewClip(Id, "Attack", false, 0.5f);
            Pos(c, PRoot, Vector3.zero, null, Keys(0f, 0f, 0.15f, 0f, 0.24f, 0.12f, 0.32f, 0f, 0.5f, 0f), Keys(0f, 0f, 0.15f, -0.08f, 0.26f, 0.45f, 0.5f, 0f));
            Pos(c, PBody, BodyPivot, null, null, null);
            Scl(c, PBody, Keys(0f, 1f, 0.15f, 1.12f, 0.26f, 1.05f, 0.5f, 1f),
                          Keys(0f, 1f, 0.15f, 0.82f, 0.26f, 1.15f, 0.5f, 1f),
                          Keys(0f, 1f, 0.15f, 1.0f, 0.26f, 1.25f, 0.5f, 1f));
            Rot(c, PBody, Keys(0f, 0f, 0.15f, -15f, 0.26f, 20f, 0.5f, 0f), null, null);
            Rot(c, PTail, Keys(0f, 0f, 0.15f, 25f, 0.26f, -25f, 0.5f, 0f), null, Keys(0f, 0f, 0.15f, 15f, 0.26f, -15f, 0.5f, 0f));
            Rot(c, PLegsF, Keys(0f, 0f, 0.15f, 20f, 0.26f, -50f, 0.5f, 0f), null, null);
            Rot(c, PLegsB, Keys(0f, 0f, 0.15f, -10f, 0.26f, 60f, 0.5f, 0f), null, null);
            Scl(c, PLegsF, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Attack"] = SaveClip(c, AnimDir);
        }
        // Hit: retrocede aplastada (0,3 s)
        {
            var c = NewClip(Id, "Hit", false, 0.3f);
            Pos(c, PRoot, Vector3.zero, null, null, Keys(0f, 0f, 0.06f, -0.15f, 0.3f, 0f));
            Pos(c, PBody, BodyPivot, null, null, null);
            Scl(c, PBody, Keys(0f, 1f, 0.05f, 1.15f, 0.3f, 1f), Keys(0f, 1f, 0.05f, 0.78f, 0.3f, 1f), Keys(0f, 1f, 0.05f, 1.15f, 0.3f, 1f));
            Rot(c, PBody, Keys(0f, 0f, 0.06f, -20f, 0.3f, 0f), null, Keys(0f, 0f, 0.06f, 8f, 0.3f, 0f));
            Rot(c, PTail, Keys(0f, 0f, 0.06f, 30f, 0.3f, 0f), null, null);
            Rot(c, PLegsF, null, null, null);
            Rot(c, PLegsB, null, null, null);
            Scl(c, PLegsF, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Hit"] = SaveClip(c, AnimDir);
        }
        // Stunned: tambaleo lento, cola caida (1 s, bucle)
        {
            float L = 1f; var c = NewClip(Id, "Stunned", true, L);
            Pos(c, PRoot, Vector3.zero, null, null, null);
            Pos(c, PBody, BodyPivot, null, Loop(L, by - 0.03f, by - 0.01f), null);
            Scl(c, PBody, null, Loop(L, 0.95f, 1f), null);
            Rot(c, PBody, Loop(L, 6f, 0f, 6f, 12f), Loop(L, 0f, 20f, 0f, -20f), Loop(L, -14f, 14f));
            Rot(c, PTail, Loop(L, 30f, 35f), null, Loop(L, 6f, -6f));
            Rot(c, PLegsF, null, null, Loop(L, 4f, -4f));
            Rot(c, PLegsB, null, null, Loop(L, -4f, 4f));
            Scl(c, PLegsF, null, null, null);
            Scl(c, PLegsB, null, null, null);
            clips["Stunned"] = SaveClip(c, AnimDir);
        }
        // Die: se aplasta y se ladea; la disolucion la hace el material (_Dissolve) (0,8 s, sin bucle)
        {
            var c = NewClip(Id, "Die", false, 0.8f);
            Pos(c, PRoot, Vector3.zero, null, null, null);
            Pos(c, PBody, BodyPivot, null, Keys(0f, by, 0.12f, by + 0.08f, 0.8f, 0.09f), null);
            Scl(c, PBody, Keys(0f, 1f, 0.12f, 0.9f, 0.8f, 1.3f), Keys(0f, 1f, 0.12f, 1.15f, 0.8f, 0.35f), Keys(0f, 1f, 0.12f, 0.9f, 0.8f, 1.3f));
            Rot(c, PBody, Keys(0f, 0f, 0.8f, 10f), null, Keys(0f, 0f, 0.8f, 35f));
            Rot(c, PTail, Keys(0f, 0f, 0.8f, 40f), null, null);
            Rot(c, PLegsF, null, null, null);
            Rot(c, PLegsB, null, null, null);
            Scl(c, PLegsF, null, Keys(0f, 1f, 0.8f, 0.3f), null);
            Scl(c, PLegsB, null, Keys(0f, 1f, 0.8f, 0.3f), null);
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
        Part("Tail", body.transform, TailPivot, m["Tail"], mat);
        Part("CoreAnchor", body.transform, EyePos, null, null); // punto del nucleo (ojo) para VFX y apuntado
        Part("Legs_Front", r.transform, LegsFrontPivot, m["Legs_Front"], mat);
        Part("Legs_Back", r.transform, LegsBackPivot, m["Legs_Back"], mat);
        EndPrefab(root, path);
    }

    // =====================================================================================================
    // ---------- Comun a los ecos (copia identica en TrepadorBuilder.cs) ----------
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
