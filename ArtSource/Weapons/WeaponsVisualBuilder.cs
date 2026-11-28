// Faro a la Deriva - placeholders visuales de las armas cuerpo a cuerpo del guardafaros (sin logica).
// Remo-garrote y arpon (GDD, "Armas cuerpo a cuerpo"), low-poly generados por codigo con la paleta de style.md.
// AVISO (2026-11-27): los prefabs ya llevan el modelo realista (ArtSource/Environment/Realista/HerramientasRealistaSetup.cs).
// Si se vuelve a ejecutar este builder, la malla del hijo Model vuelve al placeholder: ejecutar después HerramientasRealistaSetup.
// Genera o actualiza en su sitio (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Weapons/{Meshes,Textures,Materials}
//   Assets/_Game/Prefabs/Weapons/RemoGarrote_Visual.prefab y Arpon_Visual.prefab
// Convencion para colgarlos del Hand_R_Socket del Guardafaro_Visual: el origen del prefab es el punto de agarre
// (centro del puno), +Z apunta hacia la punta y +Y hacia arriba del arma (cara plana de la pala hacia -Y/+Y).
// Instanciar como hijo del socket con posicion y rotacion locales a cero. El hijo "Tip" marca la zona de golpe
// (para efectos; el alcance del dano lo decide la logica de red, no este transform).
// Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Weapons/WeaponsVisualBuilder.cs" --entry "WeaponsVisualBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class WeaponsVisualBuilder
{
    const string ArtRoot = "Assets/_Game/Art/Weapons";
    const string MeshDir = ArtRoot + "/Meshes";
    const string TexDir = ArtRoot + "/Textures";
    const string MatDir = ArtRoot + "/Materials";
    const string PrefabDir = "Assets/_Game/Prefabs/Weapons";

    // Celdas de la paleta (4x4 de 16 px = 64 px), colores de style.md 1.1 y 1.5
    const int CellWood = 0, CellDarkWood = 1, CellLeather = 2, CellBrass = 3, CellIron = 4, CellRope = 5;
    static readonly string[] CellHex =
    {
        "#8A5A3B", // madera (style 1.1)
        "#5B4636", // madera oscura / podrida (zona 2)
        "#4A3528", // cuero (igual que botas y cinturon del guardafaros)
        "#8F7650", // laton
        "#7A6A5E", // hierro oxidado (zona 2)
        "#E9D3A6", // cuerda (arena, poco saturada; no es amarillo)
    };

    public static string Run()
    {
        foreach (var d in new[] { ArtRoot, MeshDir, TexDir, MatDir, PrefabDir }) EnsureFolder(d);
        var log = new System.Text.StringBuilder();
        var mat = BuildMaterial(BuildPalette());

        var remo = SaveMesh(BuildRemo(), "Remo_Garrote");
        var arpon = SaveMesh(BuildArpon(), "Arpon");
        log.AppendLine("Remo-garrote: " + remo.triangles.Length / 3 + " tris");
        log.AppendLine("Arpon: " + arpon.triangles.Length / 3 + " tris");

        BuildPrefab("RemoGarrote_Visual", remo, mat, new Vector3(0, 0, 0.82f));
        BuildPrefab("Arpon_Visual", arpon, mat, new Vector3(0, 0, 1.18f));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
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

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    static Vector2 CellUV(int cell)
    {
        int cx = cell % 4, cy = cell / 4;
        return new Vector2((cx + 0.5f) / 4f, 1f - (cy + 0.5f) / 4f);
    }

    // Constructor de mallas facetadas a lo largo de +Y; ToMesh las tumba sobre +Z (eje del arma)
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
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int cell) { Tri(a, b, c, cell); Tri(a, c, d, cell); }

        // Tronco de cono de n lados; depth aplana en Z (antes de tumbar: queda aplanado en Y)
        public void Frustum(float y0, float rBot, float rTop, float h, int n, int cell, float depth = 1f, bool capTop = true, bool capBot = true)
        {
            var bot = new Vector3[n]; var top = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / n * Mathf.PI * 2f;
                float x = Mathf.Cos(a), z = Mathf.Sin(a) * depth;
                bot[i] = new Vector3(x * rBot, y0, z * rBot);
                top[i] = new Vector3(x * rTop, y0 + h, z * rTop);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Quad(bot[i], top[i], top[j], bot[j], cell);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (capTop && rTop > 0f) Tri(new Vector3(0, y0 + h, 0), top[j], top[i], cell);
                if (capBot && rBot > 0f) Tri(new Vector3(0, y0, 0), bot[i], bot[j], cell);
            }
        }

        public Mesh ToMesh(string name)
        {
            // Giro de +90 grados en X: +Y pasa a +Z (la punta del arma mira a +Z)
            var rotated = v.Select(p => new Vector3(p.x, -p.z, p.y)).ToList();
            var m = new Mesh { name = name };
            m.SetVertices(rotated); m.SetTriangles(t, 0); m.SetUVs(0, uv);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    // Remo-garrote (~1,05 m): pomo, empunadura de cuero, cana de madera, anillo de laton y pala ancha y plana
    static Mesh BuildRemo()
    {
        var b = new MB();
        b.Frustum(-0.17f, 0.030f, 0.036f, 0.05f, 6, CellDarkWood);                       // pomo
        b.Frustum(-0.12f, 0.028f, 0.028f, 0.24f, 6, CellLeather);                        // empunadura
        b.Frustum(0.12f, 0.024f, 0.024f, 0.40f, 6, CellWood, 1f, false, false);         // cana
        b.Frustum(0.50f, 0.030f, 0.030f, 0.04f, 6, CellBrass);                           // anillo de laton
        b.Frustum(0.54f, 0.030f, 0.100f, 0.10f, 8, CellWood, 0.28f, false, true);       // cuello de la pala
        b.Frustum(0.64f, 0.100f, 0.105f, 0.22f, 8, CellWood, 0.28f, false, false);      // pala
        b.Frustum(0.86f, 0.105f, 0.040f, 0.07f, 8, CellWood, 0.28f, true, false);       // punta redondeada
        return b.ToMesh("Remo_Garrote");
    }

    // Arpon (~1,75 m): regaton de laton, asta de madera oscura, empunadura de cuero, ligadura de cuerda y punta
    // de hierro en rombo con dos aletas
    static Mesh BuildArpon()
    {
        var b = new MB();
        b.Frustum(-0.60f, 0.012f, 0.026f, 0.06f, 6, CellBrass);                          // regaton
        b.Frustum(-0.54f, 0.022f, 0.022f, 0.42f, 6, CellDarkWood, 1f, false, false);    // asta trasera
        b.Frustum(-0.12f, 0.027f, 0.027f, 0.26f, 6, CellLeather);                        // empunadura
        b.Frustum(0.14f, 0.022f, 0.020f, 0.80f, 6, CellDarkWood, 1f, false, false);     // asta delantera
        b.Frustum(0.94f, 0.026f, 0.026f, 0.07f, 6, CellRope);                            // ligadura
        b.Frustum(1.01f, 0.022f, 0.016f, 0.06f, 6, CellIron, 1f, false, true);          // casquillo
        b.Frustum(1.07f, 0.016f, 0.075f, 0.07f, 4, CellIron, 0.3f, false, true);        // aletas (rombo ancho)
        b.Frustum(1.14f, 0.075f, 0.030f, 0.03f, 4, CellIron, 0.3f, false, false);       // muesca de las aletas
        b.Frustum(1.17f, 0.045f, 0.000f, 0.16f, 4, CellIron, 0.3f, false, false);       // punta
        return b.ToMesh("Arpon");
    }

    static Mesh SaveMesh(Mesh mesh, string name)
    {
        var path = MeshDir + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(mesh, existing); return existing; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ---------- paleta y material (mismos ajustes que el guardafaros: style.md 2.3) ----------
    static Texture2D BuildPalette()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var cols = new Color[16];
        for (int i = 0; i < 16; i++) cols[i] = i < CellHex.Length ? Hex(CellHex[i]) : Hex("#FF00FF"); // libres en magenta
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int cx = x / 16, cy = 3 - y / 16;
                tex.SetPixel(x, y, cols[cy * 4 + cx]);
            }
        tex.Apply();
        var path = TexDir + "/Armas_Paleta.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = true;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        var ps = ti.GetPlatformTextureSettings("Standalone");
        ps.overridden = true; ps.format = TextureImporterFormat.BC7; ps.maxTextureSize = 64;
        ti.SetPlatformTextureSettings(ps);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material BuildMaterial(Texture2D tex)
    {
        var path = MatDir + "/Armas.mat";
        var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_SpecColor", new Color(0.12f, 0.12f, 0.12f, 1f));
        mat.SetFloat("_Smoothness", 0.15f);
        mat.SetFloat("_SpecularHighlights", 1f); // 1 = sin especular (enum SpecularSource de URP)
        mat.SetTexture("_SpecGlossMap", null);
        mat.enableInstancing = false;
        var gui = System.AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.Rendering.Universal.ShaderGUI.SimpleLitShader")).FirstOrDefault(t => t != null);
        if (gui != null) ((ShaderGUI)System.Activator.CreateInstance(gui)).ValidateMaterial(mat);
        foreach (var kw in new[] { "_SPECULAR_COLOR", "_SPECGLOSSMAP", "_GLOSSINESS_FROM_BASE_ALPHA", "_SPECULARHIGHLIGHTS_OFF" })
            mat.DisableKeyword(kw);
        mat.shaderKeywords = mat.shaderKeywords.Where(k => mat.shader.keywordSpace.FindKeyword(k).isValid).ToArray();
        EditorUtility.SetDirty(mat);
        return mat;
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
