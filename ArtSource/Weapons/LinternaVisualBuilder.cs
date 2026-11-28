// Faro a la Deriva - F3-08. Placeholder visual de la linterna del guardafaros (sin logica) y material de su cono.
// Linterna de mano (GDD §5 "Armas de luz"), low-poly generada por codigo con la paleta de las armas (style.md).
// Es provisional: @personajes la sustituira por el modelo definitivo (mismo nombre de prefab y mismo hijo "Tip").
// AVISO (2026-11-27): los prefabs ya llevan el modelo realista (ArtSource/Environment/Realista/HerramientasRealistaSetup.cs).
// Si se vuelve a ejecutar este builder, la malla del hijo Model vuelve al placeholder: ejecutar después HerramientasRealistaSetup.
// Genera o actualiza en su sitio (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Weapons/Meshes/Linterna.asset
//   Assets/_Game/Art/Weapons/Materials/M_Linterna_Cono.mat (shader "FaroALaDeriva/Haz de Luz", banda de armas de luz
//     de style.md: nucleo #FFD34D a 3,25, borde #FFB830 a 2,4). Si ya existe se conserva (tuning en el Inspector).
//   Assets/_Game/Prefabs/Weapons/Linterna_Visual.prefab
// Reutiliza SIN modificarlo el material de las armas (Assets/_Game/Art/Weapons/Materials/Armas.mat, paleta 4x4):
// ejecutar antes ArtSource/Weapons/WeaponsVisualBuilder.cs si no existe.
// Misma convencion que las armas para colgarla del Hand_R_Socket: el origen del prefab es el punto de agarre y +Z
// apunta hacia la lente. El hijo "Tip" esta en el centro de la lente: de ahi sale la luz (PlayerLightWeaponVisual).
// Orden: ItemsBuilder -> ToolsVisualBuilder -> este -> CombatBuilder (enlaza el prefab y el material).
// Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Weapons/LinternaVisualBuilder.cs" --entry "LinternaVisualBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class LinternaVisualBuilder
{
    const string ArtRoot = "Assets/_Game/Art/Weapons";
    const string MeshDir = ArtRoot + "/Meshes";
    const string MatDir = ArtRoot + "/Materials";
    const string PrefabDir = "Assets/_Game/Prefabs/Weapons";
    const string MaterialPath = MatDir + "/Armas.mat";
    const string ConeMaterialPath = MatDir + "/M_Linterna_Cono.mat";
    const string ShaderPath = "Assets/_Game/Art/Lighthouse/Haz_Luz.shader";

    // Celdas de Armas_Paleta (WeaponsVisualBuilder): madera, madera oscura, cuero, laton, hierro oxidado, cuerda
    const int CellWood = 0, CellDarkWood = 1, CellLeather = 2, CellBrass = 3, CellIron = 4, CellRope = 5;

    // Medidas (m) a lo largo de +Z desde el agarre
    const float LensZ = 0.205f;

    public static string Run()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null) return "ABORT: falta " + MaterialPath + " (ejecutar WeaponsVisualBuilder)";
        foreach (var d in new[] { ArtRoot, MeshDir, MatDir, PrefabDir }) EnsureFolder(d);
        var log = new System.Text.StringBuilder();

        var mesh = SaveMesh(BuildFlashlight(), "Linterna");
        log.AppendLine("Linterna: " + mesh.triangles.Length / 3 + " tris");
        BuildPrefab("Linterna_Visual", mesh, mat, new Vector3(0f, 0f, LensZ + 0.005f));
        log.AppendLine(BuildConeMaterial());
        AssetDatabase.SaveAssets();
        log.AppendLine("OK");
        return log.ToString();
    }

    // Material del cono: se crea una vez con los valores de la banda de armas de luz (style.md 1.4).
    static string BuildConeMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(ConeMaterialPath);
        if (existing != null) return "M_Linterna_Cono: se conserva";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null) return "AVISO: falta " + ShaderPath + " (BeamBuilder, F3-01)";
        var cone = new Material(shader) { name = "M_Linterna_Cono" };
        cone.SetColor("_CoreColor", Hex("#FFD34D"));
        cone.SetFloat("_CoreIntensity", 3.25f);
        cone.SetColor("_EdgeColor", Hex("#FFB830"));
        cone.SetFloat("_EdgeIntensity", 2.4f);
        cone.SetFloat("_Opacity", 0.16f);
        cone.SetFloat("_Fade", 1f);
        cone.SetFloat("_SoftPower", 1.5f);
        cone.SetFloat("_LengthFalloff", 1f);
        cone.SetFloat("_LengthPower", 1.4f);
        cone.SetFloat("_ApexFade", 0.04f);
        cone.SetFloat("_NearFadeStart", 0.3f);
        cone.SetFloat("_NearFadeRange", 1.5f);
        cone.SetFloat("_FogFade", 0.4f);
        AssetDatabase.CreateAsset(cone, ConeMaterialPath);
        return "M_Linterna_Cono: creado";
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    // Linterna (~0,26 m): mango de cuero y hierro, cabeza de laton que se abre hacia la lente, aro y lente clara.
    static Mesh BuildFlashlight()
    {
        var b = new MB();
        b.FrustumZ(-0.06f, 0.020f, 0.022f, 0.015f, 8, CellIron);     // tapa trasera
        b.FrustumZ(-0.045f, 0.022f, 0.022f, 0.11f, 8, CellLeather);  // empunadura
        b.FrustumZ(0.065f, 0.023f, 0.023f, 0.012f, 8, CellBrass);    // anillo
        b.FrustumZ(0.077f, 0.022f, 0.022f, 0.05f, 8, CellIron);      // cuello
        b.FrustumZ(0.127f, 0.022f, 0.042f, 0.06f, 8, CellBrass);     // cabeza (se abre)
        b.FrustumZ(0.187f, 0.046f, 0.046f, 0.016f, 8, CellBrass);    // aro de la lente
        b.FrustumZ(0.199f, 0.038f, 0.038f, 0.006f, 8, CellRope);     // lente (clara; el brillo lo pone la luz)
        b.Box(new Vector3(0f, 0.026f, 0.02f), new Vector3(0.012f, 0.008f, 0.025f), CellBrass); // boton
        return b.ToMesh("Linterna");
    }

    // ---------- utilidades (como ToolsVisualBuilder) ----------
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

        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int cell)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a - inside) >= 0f) Tri(a, b, c, cell);
            else Tri(a, c, b, cell);
        }

        public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, int cell)
        {
            TriOut(a, b, c, inside, cell); TriOut(a, c, d, inside, cell);
        }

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

        public void Box(Vector3 center, Vector3 size, int cell)
        {
            var h = size * 0.5f;
            Hexa(new[]
            {
                center + new Vector3(-h.x, -h.y, -h.z), center + new Vector3(h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, h.z), center + new Vector3(-h.x, -h.y, h.z),
                center + new Vector3(-h.x, h.y, -h.z), center + new Vector3(h.x, h.y, -h.z),
                center + new Vector3(h.x, h.y, h.z), center + new Vector3(-h.x, h.y, h.z),
            }, cell);
        }

        // Tronco de cono de n lados a lo largo de +Z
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

    static Mesh SaveMesh(Mesh mesh, string name)
    {
        var path = MeshDir + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Prefab: raiz = agarre; hijo Model con la malla; hijo Tip en el centro de la lente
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
