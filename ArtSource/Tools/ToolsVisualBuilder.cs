// Faro a la Deriva - F2-07. Placeholders visuales de las herramientas de nivel madera (sin logica).
// Hacha, pico y red (GDD, "Recoleccion"), low-poly generados por codigo con la paleta de style.md.
// Son provisionales: @personajes los sustituira por los modelos definitivos (mismos nombres de prefab).
// AVISO (2026-11-27): los prefabs ya llevan el modelo realista (ArtSource/Environment/Realista/HerramientasRealistaSetup.cs).
// Si se vuelve a ejecutar este builder, la malla del hijo Model vuelve al placeholder: ejecutar después HerramientasRealistaSetup.
// Genera o actualiza en su sitio (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Tools/Meshes/{Hacha_Madera,Pico_Madera,Red_Madera}.asset
//   Assets/_Game/Prefabs/Tools/{Hacha_Visual,Pico_Visual,Red_Visual}.prefab
// Reutiliza SIN modificarlo el material de las armas (Assets/_Game/Art/Weapons/Materials/Armas.mat, paleta 4x4):
// ejecutar antes ArtSource/Weapons/WeaponsVisualBuilder.cs si no existe.
// Misma convencion que las armas para colgarlos del Hand_R_Socket: el origen del prefab es el punto de agarre,
// +Z apunta hacia la punta y -Y es el lado que golpea (el filo del hacha, la punta larga del pico y la bolsa de
// la red miran a -Y: en el clip de golpe el brazo baja hacia -Y). Hijo "Tip" en la zona de golpe (solo efectos).
// Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Tools/ToolsVisualBuilder.cs" --entry "ToolsVisualBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ToolsVisualBuilder
{
    const string ArtRoot = "Assets/_Game/Art/Tools";
    const string MeshDir = ArtRoot + "/Meshes";
    const string PrefabDir = "Assets/_Game/Prefabs/Tools";
    const string MaterialPath = "Assets/_Game/Art/Weapons/Materials/Armas.mat";

    // Celdas de Armas_Paleta (WeaponsVisualBuilder): madera, madera oscura, cuero, laton, hierro oxidado, cuerda
    const int CellWood = 0, CellDarkWood = 1, CellLeather = 2, CellBrass = 3, CellIron = 4, CellRope = 5;

    public static string Run()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null) return "ABORT: falta " + MaterialPath + " (ejecutar WeaponsVisualBuilder)";
        foreach (var d in new[] { ArtRoot, MeshDir, PrefabDir }) EnsureFolder(d);
        var log = new System.Text.StringBuilder();

        var hacha = SaveMesh(BuildAxe(), "Hacha_Madera");
        var pico = SaveMesh(BuildPickaxe(), "Pico_Madera");
        var red = SaveMesh(BuildNet(), "Red_Madera");
        log.AppendLine("Hacha: " + hacha.triangles.Length / 3 + " tris");
        log.AppendLine("Pico: " + pico.triangles.Length / 3 + " tris");
        log.AppendLine("Red: " + red.triangles.Length / 3 + " tris");

        BuildPrefab("Hacha_Visual", hacha, mat, new Vector3(0f, -0.13f, 0.46f));
        BuildPrefab("Pico_Visual", pico, mat, new Vector3(0f, -0.22f, 0.52f));
        BuildPrefab("Red_Visual", red, mat, new Vector3(0f, -0.10f, 0.72f));
        AssetDatabase.SaveAssets();
        log.AppendLine("OK");
        return log.ToString();
    }

    // ---------- utilidades ----------
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Vector2 CellUV(int cell)
    {
        int cx = cell % 4, cy = cell / 4;
        return new Vector2((cx + 0.5f) / 4f, 1f - (cy + 0.5f) / 4f);
    }

    // Constructor de mallas facetadas en el espacio final (+Z = punta, -Y = lado que golpea)
    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<int> t = new List<int>();
        public List<Vector2> uv = new List<Vector2>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, int cell)
        {
            int i = v.Count; var u = CellUV(cell);
            v.Add(a); v.Add(b); v.Add(c); uv.Add(u); uv.Add(u); uv.Add(u);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        // Triangulo con la cara hacia fuera respecto a un punto interior (piezas convexas)
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int cell)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a - inside) >= 0f) Tri(a, b, c, cell);
            else Tri(a, c, b, cell);
        }

        public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, int cell)
        {
            TriOut(a, b, c, inside, cell); TriOut(a, c, d, inside, cell);
        }

        // Las dos caras (malla de la red: se ve por dentro y por fuera)
        public void TriBoth(Vector3 a, Vector3 b, Vector3 c, int cell) { Tri(a, b, c, cell); Tri(a, c, b, cell); }

        // Hexaedro convexo: p[0..3] un anillo y p[4..7] el opuesto, en el mismo orden
        public void Hexa(Vector3[] p, int cell)
        {
            var c = Vector3.zero;
            foreach (var q in p) c += q;
            c /= 8f;
            QuadOut(p[0], p[1], p[2], p[3], c, cell);
            QuadOut(p[4], p[5], p[6], p[7], c, cell);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                QuadOut(p[i], p[j], p[j + 4], p[i + 4], c, cell);
            }
        }

        // Caja que se estrecha: seccion (halfX0, z0a..z0b) en y0 y seccion (halfX1, z1a..z1b) en y1
        public void Taper(float y0, float halfX0, float z0a, float z0b, float y1, float halfX1, float z1a, float z1b, int cell)
        {
            Hexa(new[]
            {
                new Vector3(-halfX0, y0, z0a), new Vector3(halfX0, y0, z0a), new Vector3(halfX0, y0, z0b), new Vector3(-halfX0, y0, z0b),
                new Vector3(-halfX1, y1, z1a), new Vector3(halfX1, y1, z1a), new Vector3(halfX1, y1, z1b), new Vector3(-halfX1, y1, z1b),
            }, cell);
        }

        public void Box(Vector3 center, Vector3 size, int cell)
        {
            var h = size * 0.5f;
            Taper(center.y - h.y, h.x, center.z - h.z, center.z + h.z, center.y + h.y, h.x, center.z - h.z, center.z + h.z, cell);
            // Taper centra en X = 0: se desplaza si hace falta
            if (Mathf.Abs(center.x) > 1e-6f)
                for (int i = v.Count - 36; i < v.Count; i++) v[i] += new Vector3(center.x, 0f, 0f);
        }

        // Tronco de cono de n lados a lo largo de +Z (mangos)
        public void FrustumZ(float z0, float r0, float r1, float length, int n, int cell)
        {
            var a = new Vector3[n]; var b = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float ang = (i + 0.5f) / n * Mathf.PI * 2f;
                float x = Mathf.Cos(ang), y = Mathf.Sin(ang);
                a[i] = new Vector3(x * r0, y * r0, z0);
                b[i] = new Vector3(x * r1, y * r1, z0 + length);
            }
            var inside = new Vector3(0f, 0f, z0 + length * 0.5f);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                QuadOut(a[i], a[j], b[j], b[i], inside, cell);
                TriOut(new Vector3(0f, 0f, z0), a[i], a[j], inside, cell);
                TriOut(new Vector3(0f, 0f, z0 + length), b[i], b[j], inside, cell);
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    // Mango comun: pomo, empunadura de cuero y cana de madera hasta zEnd
    static void Handle(MB b, float zEnd, float radius)
    {
        b.FrustumZ(-0.13f, radius + 0.004f, radius + 0.008f, 0.03f, 6, CellDarkWood); // pomo
        b.FrustumZ(-0.10f, radius + 0.004f, radius + 0.004f, 0.20f, 6, CellLeather);  // empunadura
        b.FrustumZ(0.10f, radius, radius, zEnd - 0.10f, 6, CellWood);                 // cana
    }

    // Hacha (~0,65 m): mango de madera, cabeza atada con cuerda y hoja en cuna con el filo hacia -Y
    static Mesh BuildAxe()
    {
        var b = new MB();
        Handle(b, 0.52f, 0.020f);
        b.FrustumZ(0.37f, 0.027f, 0.027f, 0.035f, 6, CellRope);                                  // ligadura
        b.Box(new Vector3(0f, 0.005f, 0.46f), new Vector3(0.046f, 0.075f, 0.085f), CellIron);  // ojo de la cabeza
        b.Taper(-0.03f, 0.020f, 0.42f, 0.50f, -0.15f, 0.003f, 0.365f, 0.555f, CellIron);        // hoja (se abre hacia el filo)
        return b.ToMesh("Hacha_Madera");
    }

    // Pico (~0,70 m): mango de madera y cabeza con punta larga hacia -Y y punta corta hacia +Y
    static Mesh BuildPickaxe()
    {
        var b = new MB();
        Handle(b, 0.57f, 0.020f);
        b.FrustumZ(0.42f, 0.027f, 0.027f, 0.035f, 6, CellRope);                                  // ligadura
        b.Box(new Vector3(0f, 0f, 0.52f), new Vector3(0.050f, 0.080f, 0.070f), CellIron);       // ojo de la cabeza
        b.Taper(-0.04f, 0.020f, 0.490f, 0.550f, -0.25f, 0.004f, 0.470f, 0.485f, CellIron);      // punta larga (curvada hacia el mango)
        b.Taper(0.04f, 0.020f, 0.490f, 0.550f, 0.16f, 0.006f, 0.480f, 0.500f, CellIron);        // punta corta
        return b.ToMesh("Pico_Madera");
    }

    // Red (~0,90 m): mango largo, aro de madera en el plano XZ y bolsa de cuerda que cuelga hacia -Y
    static Mesh BuildNet()
    {
        var b = new MB();
        Handle(b, 0.56f, 0.017f);
        b.FrustumZ(0.52f, 0.024f, 0.024f, 0.04f, 6, CellRope);                                   // ligadura del aro
        const int n = 8;
        const float radius = 0.17f, half = 0.011f;
        var center = new Vector3(0f, 0f, 0.56f + radius);
        var rim = new Vector3[n]; var mid = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float ang = (i + 0.5f) / n * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            rim[i] = center + dir * radius;
            mid[i] = center + dir * (radius * 0.62f) + Vector3.down * 0.13f;
        }
        var apex = center + Vector3.down * 0.21f;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            // Tramo del aro: seccion cuadrada entre dos puntos del anillo
            var outI = (rim[i] - center).normalized * half; var outJ = (rim[j] - center).normalized * half;
            var up = Vector3.up * half;
            b.Hexa(new[]
            {
                rim[i] - outI - up, rim[i] + outI - up, rim[i] + outI + up, rim[i] - outI + up,
                rim[j] - outJ - up, rim[j] + outJ - up, rim[j] + outJ + up, rim[j] - outJ + up,
            }, CellDarkWood);
            // Bolsa: dos niveles hasta el fondo
            b.TriBoth(rim[i], rim[j], mid[j], CellRope);
            b.TriBoth(rim[i], mid[j], mid[i], CellRope);
            b.TriBoth(mid[i], mid[j], apex, CellRope);
        }
        return b.ToMesh("Red_Madera");
    }

    static Mesh SaveMesh(Mesh mesh, string name)
    {
        var path = MeshDir + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ---------- prefabs (raiz = agarre; hijo Model con la malla; hijo Tip en la zona de golpe) ----------
    static void BuildPrefab(string name, Mesh mesh, Material mat, Vector3 tip)
    {
        var path = PrefabDir + "/" + name + ".prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
        try
        {
            var model = Child(root.transform, "Model", Vector3.zero);
            var mf = model.GetComponent<MeshFilter>(); if (mf == null) mf = model.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = model.GetComponent<MeshRenderer>(); if (mr == null) mr = model.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            Child(root.transform, "Tip", tip);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }
    }

    static Transform Child(Transform parent, string name, Vector3 localPos)
    {
        var t = parent.Find(name);
        if (t == null) t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;
        return t;
    }
}
