// Faro a la Deriva - F3-13. Constructor de la Medusa Madre PLACEHOLDER (ficha: docs/design/characters/Medusa Madre.md).
// Jefe de la noche 5 (Zona 1). Genera o actualiza en su sitio (conserva GUIDs y fileIDs):
//   Assets/_Game/Art/Characters/MedusaMadre/{Meshes,Materials,Animations}
//     Materials/Eco_MedusaMadre.mat        fase 1 (nucleo violeta #C77DFF, style.md 1.5)
//     Materials/Eco_MedusaMadre_Fase2.mat  fase 2 (nucleo magenta #FF5FA2): lo pone F3-14 cambiando el material
//   Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab
// Usa el shader compartido FaroALaDeriva/Eco Niebla sin cambios (Eco_Niebla_Base.mat como plantilla).
// Vive fuera de Assets/ a proposito: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/MedusaMadre/MedusaMadreBuilder.cs" --entry "MedusaMadreBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Despues: MedusaMadreVerify.cs y MedusaMadreCapture.cs (misma carpeta), y revisar la consola.
// La seccion "Comun a los ecos" es una copia identica de la de ChispaGrisBuilder.cs y TrepadorBuilder.cs.
// RETIRADO: desde el modelo de Blender (MedusaMadre.fbx) Run() no hace nada salvo con ForcePlaceholder = true.
// El modelo nuevo: ArtSource/Blender/MedusaMadre/build_medusa_madre.py + MedusaMadreBlenderSetup.cs.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class MedusaMadreBuilder
{
    const string Id = "MedusaMadre";
    const string ArtRoot = "Assets/_Game/Art/Characters/" + Id;
    const string MeshDir = ArtRoot + "/Meshes";
    const string MatDir = ArtRoot + "/Materials";
    const string AnimDir = ArtRoot + "/Animations";

    // Medidas (m). Pivote a nivel del mar (y = 0), mira hacia +Z (hacia el faro).
    // Campana de 8 m de diametro con la cima a 10,6 m; tentaculos hasta -3,4 m (14 m en total, style.md 3.3).
    static readonly Vector3 BellPivot = new Vector3(0, 6.0f, 0);      // centro de la cupula: pivote de la pulsacion
    const float BellRx = 4.0f, BellRy = 4.6f, BellThetaMax = 100f;   // cupula exterior
    const float InnerRx = 3.5f, InnerRy = 3.6f, InnerDrop = 0.3f;    // subumbrela (hueco de debajo)
    static readonly Vector3 CorePivot = new Vector3(0, 5.0f, 0);      // organo luminoso bajo la campana (punto debil)
    static readonly Vector3 CoreCenter = new Vector3(0, 5.2f, 0);  // asoma bajo el borde (5,2 m): se ve desde la cubierta
    static readonly Vector3 ArmsPivot = new Vector3(0, 5.0f, 0);      // brazos orales
    static readonly Vector3 SkirtPivot = new Vector3(0, 5.15f, 0);    // tentaculos finos del borde
    // Tentaculos de ataque: tres tramos encadenados (Upper -> Mid -> Tip) que cuelgan del borde delantero
    static readonly Vector3 TentaclePivotR = new Vector3(1.6f, 5.3f, 3.1f);
    const float UpperLen = 3.6f, MidLen = 3.4f, TipLen = 3.0f;
    // Pose de reposo de los tentaculos de ataque (grados en X; negativo = hacia delante)
    public const float RestUpper = -10f, RestMid = 6f, RestTip = 6f;

    // Velocidad para la que se animo la deriva (m/s) y rango del blend tree
    public const float MoveSlow = 0.5f, MoveSlowTimeScale = 0.5f, MoveFast = 3f, MoveFastTimeScale = 1.4f;

    // Tiempos clave de los clips (los usa la IA con temporizadores propios, nunca con eventos de animacion)
    public const float AttackImpact = 1.0f, AttackLength = 2.2f, SummonRelease = 1.0f, SummonLength = 2.0f,
        PhaseLength = 2.6f, DieLength = 3.2f;

    // Modelo de Blender (2026-11-24): si existe, este constructor del placeholder no hace nada para no pisarlo
    // (prefab, clips y controller los mantiene ArtSource/Characters/MedusaMadre/MedusaMadreBlenderSetup.cs).
    // Para volver al placeholder a proposito: MedusaMadreBuilder.ForcePlaceholder = true antes de Run().
    const string BlenderFbx = "Assets/_Game/Art/Characters/MedusaMadre/MedusaMadre.fbx";
    public static bool ForcePlaceholder;

    public static string Run()
    {
        if (!ForcePlaceholder && File.Exists(BlenderFbx))
            return "SKIP: existe " + BlenderFbx + " (modelo de Blender). Usa MedusaMadreBlenderSetup.Run, o pon " +
                   "MedusaMadreBuilder.ForcePlaceholder = true para rehacer el placeholder (pisa prefab y controller).";
        foreach (var d in new[] { EcosDir, ArtRoot, MeshDir, MatDir, AnimDir, PrefabDir })
            EnsureFolder(d);
        var log = new System.Text.StringBuilder();

        var meshes = BuildMeshes();
        // Los tres tramos de tentaculo de ataque se usan dos veces (izquierda y derecha)
        int tris = meshes.Sum(kv => kv.Value.triangles.Length / 3 * (kv.Key.StartsWith("Tentacle_") ? 2 : 1));
        log.AppendLine("Triangulos Medusa Madre: " + tris);

        var mat = BuildEcoMaterial(MatDir + "/Eco_" + Id + ".mat", m =>
        {
            m.SetColor("_CoreColor", Hex("#C77DFF"));  // violeta bioluminiscente (style.md 1.5)
            m.SetFloat("_CoreIntensity", 1.9f);
            m.SetFloat("_FresnelStrength", 0.3f);
            m.SetFloat("_FrayAmount", 0.45f);
            m.SetFloat("_NoiseScale", 1.5f);          // grano de ~0,7 m: es una criatura de 14 m
            m.SetFloat("_NoiseSpeed", 0.6f);
            m.SetFloat("_WobbleAmount", 0.06f);
            m.SetFloat("_DissolveEdge", 0.06f);
        });
        var mat2 = BuildEcoMaterial(MatDir + "/Eco_" + Id + "_Fase2.mat", m =>
        {
            m.SetColor("_BodyColor", Hex("#1C1626"));  // cuerpo con un punto mas de violeta
            m.SetColor("_EdgeColor", Hex("#4A3A63"));
            m.SetColor("_CoreColor", Hex("#FF5FA2"));  // magenta: furiosa (ni amarillo, ni cian, ni rojo lava)
            m.SetFloat("_CoreIntensity", 2.0f);
            m.SetFloat("_FresnelStrength", 0.35f);
            m.SetFloat("_FrayAmount", 0.55f);
            m.SetFloat("_NoiseScale", 1.5f);
            m.SetFloat("_NoiseSpeed", 1.2f);           // la niebla hierve
            m.SetFloat("_WobbleAmount", 0.09f);
            m.SetFloat("_DissolveEdge", 0.06f);
        });
        log.AppendLine("Materiales: " + mat.name + ", " + mat2.name);

        var clips = BuildClips();
        var ac = BuildMedusaController(AnimDir + "/" + Id + ".controller", clips);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimDir + "/" + Id + ".controller");

        BuildPrefab(meshes, mat, ac);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log.AppendLine("OK");
        return log.ToString();
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    // ---------- mallas ----------
    // Color de vertice: R = nucleo (0-1, escala la emision), G = deshilachado
    static readonly Color CBell = new Color(0, 0.12f, 0, 1), CBellRim = new Color(0, 0.45f, 0, 1),
        CInner = new Color(0.3f, 0.05f, 0, 1), CRidge = new Color(0.55f, 0, 0, 1),
        CLappet = new Color(0, 0.4f, 0, 1), CLappetTip = new Color(0, 1f, 0, 1),
        CSpikeBase = new Color(0, 0.3f, 0, 1), CSpikeTip = new Color(0.5f, 0.5f, 0, 1),
        CCore = new Color(1, 0, 0, 1), CGonad = new Color(0.8f, 0, 0, 1),
        CArmTop = new Color(0.3f, 0.15f, 0, 1), CArmEnd = new Color(0, 0.85f, 0, 1),
        CTentTop = new Color(0, 0.1f, 0, 1), CTentEnd = new Color(0, 0.9f, 0, 1),
        CWhip = new Color(0, 0.1f, 0, 1), CWhipEnd = new Color(0, 0.6f, 0, 1), CBarbTip = new Color(0.45f, 0.5f, 0, 1);

    static float Hash(int i, int j, int seed)
    {
        float x = Mathf.Sin(i * 12.9898f + j * 78.233f + seed * 37.719f) * 43758.5453f;
        return x - Mathf.Floor(x);
    }

    // Triangulo con su cara hacia fuera (away) o hacia dentro de refPt, en un grupo de normales propio.
    // Igual que MB.Tri (seccion comun), pero desde fuera de la clase para superficies que no son primitivas.
    static void FaceTri(MB mb, Vector3 a, Vector3 b, Vector3 d, Color ca, Color cb, Color cd, Vector3 refPt, bool away, int g)
    {
        var n = Vector3.Cross(b - a, d - a);
        if (n.sqrMagnitude < 1e-12f) return;
        float s = Vector3.Dot(n, (a + b + d) / 3f - refPt);
        if (away ? s < 0 : s > 0) { var tmp = b; b = d; d = tmp; var tc = cb; cb = cd; cd = tc; }
        int i = mb.v.Count;
        mb.v.Add(a); mb.v.Add(b); mb.v.Add(d); mb.c.Add(ca); mb.c.Add(cb); mb.c.Add(cd);
        mb.group.Add(g); mb.group.Add(g); mb.group.Add(g);
        mb.t.Add(i); mb.t.Add(i + 1); mb.t.Add(i + 2);
    }

    // Punto de una cupula (theta desde la cima, en grados; phi alrededor) con bultos en el borde
    static Vector3 DomePoint(Vector3 c, float rx, float ry, float thetaDeg, float phiDeg, float lumpy, int i, int j)
    {
        float th = thetaDeg * Mathf.Deg2Rad, ph = phiDeg * Mathf.Deg2Rad;
        float k = 1f + (i > 0 ? lumpy * (Hash(i, j, 21) * 2f - 1f) : 0f);
        return c + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * rx * k, Mathf.Cos(th) * ry, Mathf.Sin(th) * Mathf.Sin(ph) * rx * k);
    }

    static Color Lerp3(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

    // Campana: cupula exterior, subumbrela interior y anillo del borde; 8 nervios luminosos y 16 lobulos colgantes
    static MB BuildBell()
    {
        var mb = new MB();
        const int Lat = 10, Lon = 24;
        var c0 = Vector3.zero;                                    // centro de la cupula (espacio del pivote)
        var ci = new Vector3(0, -InnerDrop, 0);                   // centro de la subumbrela
        var outer = new Vector3[Lat + 1, Lon];
        var inner = new Vector3[Lat + 1, Lon];
        for (int i = 0; i <= Lat; i++)
            for (int j = 0; j < Lon; j++)
            {
                float th = BellThetaMax * i / Lat, ph = 360f * j / Lon;
                outer[i, j] = DomePoint(c0, BellRx, BellRy, th, ph, i >= Lat - 1 ? 0.04f : 0.02f, i, j);
                inner[i, j] = DomePoint(ci, InnerRx, InnerRy, th, ph, 0f, i, j);
            }
        Color OuterCol(int i) => Lerp3(CBell, CBellRim, (i - (Lat - 3)) / 3f);
        Color InnerCol(int i) => CInner;
        for (int i = 0; i < Lat; i++)
            for (int j = 0; j < Lon; j++)
            {
                int j1 = (j + 1) % Lon;
                // exterior: caras hacia fuera del centro
                FaceTri(mb, outer[i, j], outer[i + 1, j], outer[i + 1, j1], OuterCol(i), OuterCol(i + 1), OuterCol(i + 1), c0, true, 10001);
                if (i > 0) FaceTri(mb, outer[i, j], outer[i + 1, j1], outer[i, j1], OuterCol(i), OuterCol(i + 1), OuterCol(i), c0, true, 10001);
                // subumbrela: caras hacia el centro (el hueco mira hacia abajo)
                FaceTri(mb, inner[i, j], inner[i + 1, j], inner[i + 1, j1], InnerCol(i), InnerCol(i + 1), InnerCol(i + 1), ci, false, 10002);
                if (i > 0) FaceTri(mb, inner[i, j], inner[i + 1, j1], inner[i, j1], InnerCol(i), InnerCol(i + 1), InnerCol(i), ci, false, 10002);
            }
        // anillo del borde (une las dos superficies), cara hacia abajo y fuera
        var below = new Vector3(0, 2f, 0);
        for (int j = 0; j < Lon; j++)
        {
            int j1 = (j + 1) % Lon;
            FaceTri(mb, outer[Lat, j], inner[Lat, j], inner[Lat, j1], CBellRim, CInner, CInner, below, true, 10003);
            FaceTri(mb, outer[Lat, j], inner[Lat, j1], outer[Lat, j1], CBellRim, CInner, CBellRim, below, true, 10003);
        }
        // nervios: 8 meridianos luminosos un poco por encima de la piel (las "lineas verticales" de la silueta)
        for (int k = 0; k < 8; k++)
        {
            float ph = 45f * k + 7.5f;
            var pts = new List<Vector3>();
            for (float th = 12f; th <= 96f; th += 12f)
            {
                var p = DomePoint(c0, BellRx, BellRy, th, ph, 0f, 0, 0);
                pts.Add(p + (p - c0).normalized * 0.06f);
            }
            mb.Limb(pts.ToArray(), 0.13f, 0.1f, 4, CRidge, CRidge);
        }
        // 16 lobulos colgantes en el borde (flecos que se deshilachan)
        for (int k = 0; k < 16; k++)
        {
            float ph = 22.5f * k;
            var b = DomePoint(c0, BellRx * 0.98f, BellRy, BellThetaMax - 4f, ph, 0f, 0, 0);
            var tip = DomePoint(c0, BellRx * 1.06f, BellRy, BellThetaMax, ph, 0f, 0, 0) + Vector3.down * 0.95f;
            mb.Cone(b, tip, 0.48f, 4, CLappet, CLappetTip);
        }
        return mb;
    }

    // Corona de puas de la fase 2 (en su propio renderer, escala 0 en la fase 1)
    static MB BuildSpikes()
    {
        var mb = new MB();
        var c0 = Vector3.zero;
        for (int ring = 0; ring < 2; ring++)
        {
            float th = ring == 0 ? 52f : 82f, len = ring == 0 ? 1.7f : 1.3f, r = ring == 0 ? 0.38f : 0.32f;
            for (int k = 0; k < 12; k++)
            {
                float ph = 30f * k + (ring == 0 ? 0f : 15f);
                var b = DomePoint(c0, BellRx, BellRy, th - 2f, ph, 0f, 0, 0);
                var dir = (b - c0).normalized + (ring == 0 ? Vector3.up * 0.35f : Vector3.down * 0.15f);
                mb.Cone(b, b + dir.normalized * len, r, 4, CSpikeBase, CSpikeTip);
            }
        }
        return mb;
    }

    // Organo luminoso bajo la campana: nucleo grande (punto debil) y 4 gonadas en anillo
    static MB BuildCore()
    {
        var mb = new MB();
        var o = CorePivot;
        mb.col = CCore; mb.Ellipsoid(CoreCenter - o, new Vector3(1.3f, 1.0f, 1.3f), 6, 12, 0.06f, 31);
        mb.col = CGonad;
        for (int k = 0; k < 4; k++)
        {
            float a = (45f + 90f * k) * Mathf.Deg2Rad;
            mb.Ellipsoid(new Vector3(Mathf.Cos(a) * 1.9f, 6.35f, Mathf.Sin(a) * 1.9f) - o, new Vector3(0.6f, 0.32f, 0.6f), 4, 8, 0.08f, 40 + k);
        }
        return mb;
    }

    // Cuatro brazos orales ondulados que bajan casi hasta el agua
    static MB BuildOralArms()
    {
        var mb = new MB();
        var o = ArmsPivot;
        for (int k = 0; k < 4; k++)
        {
            float a = (45f + 90f * k) * Mathf.Deg2Rad;
            var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var tang = new Vector3(-radial.z, 0, radial.x);
            var pts = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float y = 5.0f - i * 0.68f;
                float r = 0.6f + 0.35f * Mathf.Sin(i * 1.3f);
                float w = 0.4f * Mathf.Sin(i * 1.1f + k);
                pts[i] = radial * r + tang * w + Vector3.up * y - o;
            }
            mb.Limb(pts, 0.45f, 0.12f, 5, CArmTop, CArmEnd);
        }
        return mb;
    }

    // Tentaculos finos del borde (16, en dos grupos alternos para que se mezan a destiempo)
    static MB BuildSkirt(int parity)
    {
        var mb = new MB();
        var o = SkirtPivot;
        for (int k = parity; k < 16; k += 2)
        {
            float a = (22.5f * k + 11.25f) * Mathf.Deg2Rad;
            var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var tang = new Vector3(-radial.z, 0, radial.x);
            var pts = new Vector3[7];
            for (int i = 0; i < 7; i++)
            {
                float y = 5.15f - i * 1.42f;
                float r = 3.7f + 0.25f * Mathf.Sin(i * 0.9f);
                float w = 0.25f * Mathf.Sin(i * 1.7f + k);
                pts[i] = radial * r + tang * w + Vector3.up * y - o;
            }
            mb.Limb(pts, 0.13f, 0.04f, 4, CTentTop, CTentEnd);
        }
        return mb;
    }

    // Tramo de tentaculo de ataque (cuelga hacia -Y desde su pivote). El ultimo lleva puas.
    static MB BuildWhip(float len, float r0, float r1, Color c0, Color c1, bool barbs)
    {
        var mb = new MB();
        var pts = new[] { Vector3.zero, new Vector3(0, -len * 0.5f, 0.05f), new Vector3(0, -len, 0) };
        if (barbs)
        {
            mb.Limb(new[] { Vector3.zero, new Vector3(0, -len * 0.6f, 0.04f) }, r0, r0 * 0.6f, 6, c0, c1);
            mb.Cone(new Vector3(0, -len * 0.6f, 0.04f), new Vector3(0, -len, 0.1f), r0 * 0.6f, 6, c1, CLappetTip);
            for (int k = 0; k < 6; k++)
            {
                float a = 60f * k * Mathf.Deg2Rad;
                var b = new Vector3(Mathf.Cos(a) * r0 * 0.75f, -len * (0.15f + 0.1f * k), Mathf.Sin(a) * r0 * 0.75f);
                var dir = new Vector3(Mathf.Cos(a), 0.6f, Mathf.Sin(a)).normalized;
                mb.Cone(b, b + dir * 0.45f, 0.08f, 3, c1, CBarbTip);
            }
        }
        else mb.Limb(pts, r0, r1, 6, c0, c1);
        return mb;
    }

    static Dictionary<string, Mesh> BuildMeshes()
    {
        var parts = new Dictionary<string, MB>
        {
            ["Bell"] = BuildBell(),
            ["Spikes"] = BuildSpikes(),
            ["Core"] = BuildCore(),
            ["OralArms"] = BuildOralArms(),
            ["Tentacles_A"] = BuildSkirt(0),
            ["Tentacles_B"] = BuildSkirt(1),
            ["Tentacle_Upper"] = BuildWhip(UpperLen, 0.36f, 0.29f, CWhip, CWhip, false),
            ["Tentacle_Mid"] = BuildWhip(MidLen, 0.29f, 0.19f, CWhip, CWhip, false),
            ["Tentacle_Tip"] = BuildWhip(TipLen, 0.19f, 0.03f, CWhip, CWhipEnd, true),
        };
        var meshes = new Dictionary<string, Mesh>();
        foreach (var kv in parts)
            meshes[kv.Key] = SaveMesh(kv.Value.ToMesh(Id + "_" + kv.Key), MeshDir + "/" + Id + "_" + kv.Key + ".asset");
        return meshes;
    }

    // ---------- animaciones ----------
    const string PRoot = "Model/Root", PBell = "Model/Root/Bell", PSpikes = "Model/Root/Bell/Spikes", PCore = "Model/Root/Core",
        PArms = "Model/Root/OralArms", PTA = "Model/Root/Tentacles_A", PTB = "Model/Root/Tentacles_B",
        PLU = "Model/Root/TentacleL", PLM = PLU + "/Mid", PLT = PLM + "/Tip",
        PRU = "Model/Root/TentacleR", PRM = PRU + "/Mid", PRT = PRM + "/Tip";
    const string PX = "localPosition.x", PY = "localPosition.y", PZ = "localPosition.z",
        RX = "localEulerAnglesRaw.x", RY = "localEulerAnglesRaw.y", RZ = "localEulerAnglesRaw.z",
        SX = "localScale.x", SY = "localScale.y", SZ = "localScale.z";

    // Pistas de la capa base: todos los clips de la capa escriben todas (las que no anima un clip quedan en reposo)
    static readonly (string path, string prop, float rest)[] BaseTracks =
    {
        (PRoot, PX, 0), (PRoot, PY, 0), (PRoot, PZ, 0), (PRoot, RX, 0), (PRoot, RY, 0), (PRoot, RZ, 0),
        (PBell, SX, 1), (PBell, SY, 1), (PBell, SZ, 1),
        (PArms, RX, 0), (PArms, RY, 0), (PArms, RZ, 0), (PArms, SX, 1), (PArms, SY, 1), (PArms, SZ, 1),
        (PTA, RX, 0), (PTA, RY, 0), (PTA, RZ, 0), (PTA, SX, 1), (PTA, SY, 1), (PTA, SZ, 1),
        (PTB, RX, 0), (PTB, RY, 0), (PTB, RZ, 0), (PTB, SX, 1), (PTB, SY, 1), (PTB, SZ, 1),
        (PLU, RX, RestUpper), (PLU, RY, 0), (PLU, RZ, 0), (PRU, RX, RestUpper), (PRU, RY, 0), (PRU, RZ, 0),
        (PLM, RX, RestMid), (PLM, RY, 0), (PLM, RZ, 0), (PRM, RX, RestMid), (PRM, RY, 0), (PRM, RZ, 0),
        (PLT, RX, RestTip), (PLT, RY, 0), (PLT, RZ, 0), (PRT, RX, RestTip), (PRT, RY, 0), (PRT, RZ, 0),
    };
    // Pistas de la capa "Fase2" (override): solo la corona de puas y el nucleo
    static readonly (string path, string prop, float rest)[] PhaseTracks =
    {
        (PSpikes, SX, 0), (PSpikes, SY, 0), (PSpikes, SZ, 0), (PCore, SX, 1), (PCore, SY, 1), (PCore, SZ, 1),
    };

    class ClipB
    {
        public AnimationClip clip;
        public readonly Dictionary<(string, string), AnimationCurve> curves = new Dictionary<(string, string), AnimationCurve>();
        public void Set(string path, string prop, AnimationCurve c) { curves[(path, prop)] = c; }
        // Escala igual en X y Z (pulsacion de la campana, abanico de tentaculos)
        public void SetXZ(string path, AnimationCurve c) { Set(path, SX, c); Set(path, SZ, c); }
        public void SetXYZ(string path, AnimationCurve c) { Set(path, SX, c); Set(path, SY, c); Set(path, SZ, c); }
    }

    static ClipB Begin(string name, bool loop, float len) => new ClipB { clip = NewClip(Id, name, loop, len) };

    static AnimationClip Finish(ClipB b, (string path, string prop, float rest)[] tracks)
    {
        foreach (var tr in tracks)
        {
            var curve = b.curves.TryGetValue((tr.path, tr.prop), out var c) ? c : C(tr.rest);
            b.clip.SetCurve(tr.path, typeof(Transform), tr.prop, curve);
        }
        return SaveClip(b.clip, AnimDir);
    }

    // Mismo movimiento en los dos tentaculos de ataque; el giro en Z se refleja para el izquierdo
    static void Whip(ClipB b, AnimationCurve upX, AnimationCurve upZ, AnimationCurve midX, AnimationCurve tipX)
    {
        if (upX != null) { b.Set(PLU, RX, upX); b.Set(PRU, RX, upX); }
        if (upZ != null) { b.Set(PRU, RZ, upZ); b.Set(PLU, RZ, Negate(upZ)); }
        if (midX != null) { b.Set(PLM, RX, midX); b.Set(PRM, RX, midX); }
        if (tipX != null) { b.Set(PLT, RX, tipX); b.Set(PRT, RX, tipX); }
    }

    static AnimationCurve Negate(AnimationCurve c)
    {
        var keys = c.keys;
        for (int i = 0; i < keys.Length; i++) { keys[i].value = -keys[i].value; keys[i].inTangent = -keys[i].inTangent; keys[i].outTangent = -keys[i].outTangent; }
        return new AnimationCurve(keys);
    }

    static Dictionary<string, AnimationClip> BuildClips()
    {
        var clips = new Dictionary<string, AnimationClip>();
        float U = RestUpper, M = RestMid, T = RestTip;

        // Idle: flota y late despacio (una contraccion de la campana cada 4 s); los tentaculos se mecen a destiempo
        {
            float L = 4f; var b = Begin("Idle", true, L);
            b.Set(PRoot, PY, Loop(L, 0f, 0.35f));
            b.Set(PRoot, RX, Loop(L, 1f, -1f));
            b.Set(PRoot, RZ, Loop(L, 0f, 1.5f, 0f, -1.5f));
            b.SetXZ(PBell, Keys(0f, 1f, 0.6f, 0.93f, 1.6f, 1f, 4f, 1f));
            b.Set(PBell, SY, Keys(0f, 1f, 0.6f, 1.05f, 1.6f, 1f, 4f, 1f));
            b.Set(PTA, RX, Loop(L, 0f, 3f, 0f, -3f)); b.Set(PTA, RZ, Loop(L, 2f, -2f));
            b.Set(PTB, RX, Loop(L, 0f, -3f, 0f, 3f)); b.Set(PTB, RZ, Loop(L, -2f, 2f));
            b.SetXZ(PTA, Keys(0f, 1f, 0.6f, 0.95f, 1.6f, 1.03f, 4f, 1f));
            b.SetXZ(PTB, Keys(0f, 1f, 0.7f, 0.95f, 1.7f, 1.03f, 4f, 1f));
            b.Set(PArms, RY, Loop(L, -6f, 6f)); b.Set(PArms, RX, Loop(L, 0f, 2f, 0f, -2f));
            b.Set(PLU, RX, Loop(L, U, U + 4f)); b.Set(PRU, RX, Loop(L, U + 4f, U));
            b.Set(PLM, RX, Loop(L, M, M + 5f)); b.Set(PRM, RX, Loop(L, M + 5f, M));
            b.Set(PLT, RX, Loop(L, T + 4f, T)); b.Set(PRT, RX, Loop(L, T, T + 4f));
            clips["Idle"] = Finish(b, BaseTracks);
        }
        // Move: deriva hacia delante; se inclina, late mas rapido (impulso) y los tentaculos quedan atras
        {
            float L = 3f; var b = Begin("Move", true, L);
            b.Set(PRoot, PY, Loop(L, 0f, 0.25f, 0f, 0.25f));
            b.Set(PRoot, RX, Loop(L, 8f, 6f));
            b.SetXZ(PBell, Loop(L, 1f, 0.9f, 1f, 0.9f));
            b.Set(PBell, SY, Loop(L, 1f, 1.07f, 1f, 1.07f));
            b.Set(PTA, RX, Loop(L, 12f, 16f)); b.Set(PTB, RX, Loop(L, 16f, 12f));
            b.SetXZ(PTA, Loop(L, 1f, 0.92f, 1f, 0.92f)); b.SetXZ(PTB, Loop(L, 0.92f, 1f, 0.92f, 1f));
            b.Set(PArms, RX, Loop(L, 10f, 14f));
            Whip(b, Loop(L, U + 12f, U + 16f), null, Loop(L, M + 8f, M + 12f), Loop(L, T + 10f, T + 6f));
            clips["Move"] = Finish(b, BaseTracks);
        }
        // Attack: levanta los dos tentaculos de ataque por encima y los descarga hacia delante (impacto a 1,0 s)
        {
            float L = AttackLength, I = AttackImpact; var b = Begin("Attack", false, L);
            b.Set(PRoot, PY, Keys(0f, 0f, 0.8f, 0.8f, I, -0.2f, L, 0f));
            b.Set(PRoot, PZ, Keys(0f, 0f, 0.8f, -0.5f, I, 0.8f, L, 0f));
            b.Set(PRoot, RX, Keys(0f, 0f, 0.8f, -6f, I, 10f, 1.4f, 6f, L, 0f));
            b.SetXZ(PBell, Keys(0f, 1f, 0.8f, 1.06f, I, 0.9f, 1.5f, 1f, L, 1f));
            b.Set(PBell, SY, Keys(0f, 1f, 0.8f, 0.95f, I, 1.08f, 1.5f, 1f, L, 1f));
            b.Set(PTA, RX, Keys(0f, 0f, 0.8f, -6f, I, 8f, L, 0f));
            b.Set(PTB, RX, Keys(0f, 0f, 0.8f, -4f, I, 10f, L, 0f));
            b.Set(PArms, RX, Keys(0f, 0f, 0.8f, -5f, I, 8f, L, 0f));
            Whip(b, Keys(0f, U, 0.8f, -150f, I, -63f, 1.35f, -60f, L, U),
                Keys(0f, 0f, 0.8f, 15f, I, 5f, L, 0f),
                Keys(0f, M, 0.8f, 35f, I, 8f, 1.35f, 12f, L, M),
                Keys(0f, T, 0.8f, 40f, I, -5f, 1.15f, 10f, L, T));
            clips["Attack"] = Finish(b, BaseTracks);
        }
        // Summon: se encoge, echa la campana atras y escupe hacia delante por los brazos orales (suelta a 1,0 s)
        {
            float L = SummonLength, I = SummonRelease; var b = Begin("Summon", false, L);
            b.Set(PRoot, PY, Keys(0f, 0f, 0.7f, 0.6f, I, 0f, L, 0f));
            b.Set(PRoot, RX, Keys(0f, 0f, 0.7f, -10f, I, 8f, L, 0f));
            b.SetXZ(PBell, Keys(0f, 1f, 0.7f, 1.1f, I, 0.82f, 1.4f, 1f, L, 1f));
            b.Set(PBell, SY, Keys(0f, 1f, 0.7f, 0.92f, I, 1.12f, 1.4f, 1f, L, 1f));
            b.Set(PArms, RX, Keys(0f, 0f, 0.7f, -8f, I, -30f, 1.5f, -10f, L, 0f));
            b.SetXZ(PArms, Keys(0f, 1f, 0.7f, 1.2f, I, 0.9f, L, 1f));
            b.Set(PArms, SY, Keys(0f, 1f, 0.7f, 0.85f, I, 1.15f, L, 1f));
            b.SetXZ(PTA, Keys(0f, 1f, 0.7f, 1.15f, I, 0.95f, L, 1f));
            b.SetXZ(PTB, Keys(0f, 1f, 0.7f, 1.15f, I, 0.95f, L, 1f));
            Whip(b, Keys(0f, U, 0.7f, U - 15f, I, U + 5f, L, U), null, null, null);
            clips["Summon"] = Finish(b, BaseTracks);
        }
        // Hit: sacudida hacia atras y la campana se aplasta (0,6 s)
        {
            float L = 0.6f; var b = Begin("Hit", false, L);
            b.Set(PRoot, PZ, Keys(0f, 0f, 0.1f, -0.6f, L, 0f));
            b.Set(PRoot, RX, Keys(0f, 0f, 0.1f, -6f, L, 0f));
            b.SetXZ(PBell, Keys(0f, 1f, 0.1f, 1.06f, L, 1f));
            b.Set(PBell, SY, Keys(0f, 1f, 0.1f, 0.9f, L, 1f));
            b.Set(PTA, RX, Keys(0f, 0f, 0.12f, 10f, L, 0f));
            b.Set(PTB, RX, Keys(0f, 0f, 0.12f, 10f, L, 0f));
            Whip(b, Keys(0f, U, 0.12f, U + 12f, L, U), null, null, null);
            clips["Hit"] = Finish(b, BaseTracks);
        }
        // Stunned: se hunde un poco, se tambalea y los tentaculos cuelgan flojos (2,4 s, bucle)
        {
            float L = 2.4f; var b = Begin("Stunned", true, L);
            b.Set(PRoot, PY, Loop(L, -0.9f, -0.7f));
            b.Set(PRoot, RX, Loop(L, 4f, 2f));
            b.Set(PRoot, RZ, Loop(L, 0f, 6f, 0f, -6f));
            b.SetXZ(PBell, Loop(L, 1.05f, 1.08f));
            b.Set(PBell, SY, Loop(L, 0.9f, 0.86f));
            b.Set(PTA, RX, Loop(L, -2f, 2f)); b.Set(PTB, RX, Loop(L, 2f, -2f));
            b.Set(PArms, RY, Loop(L, -3f, 3f));
            Whip(b, Loop(L, U + 12f, U + 8f), Loop(L, 4f, 8f), Loop(L, 0f, 3f), Loop(L, 2f, 0f));
            clips["Stunned"] = Finish(b, BaseTracks);
        }
        // PhaseChange: se encoge, se levanta 1,6 m y se abre de golpe (tentaculos en abanico); 2,6 s
        {
            float L = PhaseLength; var b = Begin("PhaseChange", false, L);
            b.Set(PRoot, PY, Keys(0f, 0f, 0.8f, -0.5f, 1.4f, 1.6f, L, 0f));
            b.Set(PRoot, RX, Keys(0f, 0f, 0.8f, 4f, 1.4f, -6f, L, 0f));
            b.SetXZ(PBell, Keys(0f, 1f, 0.8f, 0.82f, 1.4f, 1.15f, 2.0f, 1.05f, L, 1f));
            b.Set(PBell, SY, Keys(0f, 1f, 0.8f, 1.12f, 1.4f, 0.9f, L, 1f));
            b.SetXZ(PTA, Keys(0f, 1f, 0.8f, 0.9f, 1.4f, 1.35f, L, 1f));
            b.SetXZ(PTB, Keys(0f, 1f, 0.8f, 0.9f, 1.4f, 1.35f, L, 1f));
            b.Set(PTA, RZ, Keys(0f, 0f, 1.4f, 4f, L, 0f)); b.Set(PTB, RZ, Keys(0f, 0f, 1.4f, -4f, L, 0f));
            b.SetXZ(PArms, Keys(0f, 1f, 0.8f, 0.9f, 1.4f, 1.4f, L, 1f));
            Whip(b, Keys(0f, U, 1.4f, -70f, L, U), Keys(0f, 0f, 1.4f, 45f, 2.0f, 35f, L, 0f),
                Keys(0f, M, 1.4f, -20f, L, M), Keys(0f, T, 1.4f, -25f, L, T));
            clips["PhaseChange"] = Finish(b, BaseTracks);
        }
        // Die: se infla, se desploma y se hunde 4,5 m inclinandose; la disolucion la hace el material (3,2 s)
        {
            float L = DieLength; var b = Begin("Die", false, L);
            b.Set(PRoot, PY, Keys(0f, 0f, 0.5f, 0.8f, L, -4.5f));
            b.Set(PRoot, RX, Keys(0f, 0f, 0.5f, -5f, L, 25f));
            b.Set(PRoot, RZ, Keys(0f, 0f, L, 10f));
            b.SetXZ(PBell, Keys(0f, 1f, 0.5f, 0.9f, 1.4f, 1.15f, L, 1.2f));
            b.Set(PBell, SY, Keys(0f, 1f, 0.5f, 1.1f, 1.4f, 0.7f, L, 0.6f));
            b.SetXZ(PTA, Keys(0f, 1f, 1.4f, 1.3f, L, 1.4f)); b.SetXZ(PTB, Keys(0f, 1f, 1.4f, 1.3f, L, 1.4f));
            b.Set(PTA, RX, Keys(0f, 0f, L, -10f)); b.Set(PTB, RX, Keys(0f, 0f, L, 10f));
            b.Set(PArms, SY, Keys(0f, 1f, L, 0.6f));
            Whip(b, Keys(0f, U, L, -40f), Keys(0f, 0f, 1.4f, 30f, L, 50f), Keys(0f, M, L, 40f), Keys(0f, T, L, 40f));
            clips["Die"] = Finish(b, BaseTracks);
        }
        // Capa Fase2. Fase1: sin puas, el nucleo late despacio. Fase2: corona de puas y nucleo grande que late rapido.
        {
            float L = 4f; var b = Begin("Fase1", true, L);
            b.SetXYZ(PCore, Loop(L, 1f, 1.06f));
            clips["Fase1"] = Finish(b, PhaseTracks);
        }
        {
            float L = 1.6f; var b = Begin("Fase2", true, L);
            b.SetXYZ(PSpikes, Loop(L, 1f, 1.12f));
            b.SetXYZ(PCore, Loop(L, 1.1f, 1.22f));
            clips["Fase2"] = Finish(b, PhaseTracks);
        }
        return clips;
    }

    // ---------- Animator Controller de la Medusa ----------
    // Capa base (como los ecos) + Summon y PhaseChange. Prioridad: Die > PhaseChange > Hit > Stunned > Attack/Summon > deriva.
    // Capa "Fase2" (override, peso 1): Phase2 = true hace crecer la corona de puas en 1,5 s y acelera el latido del nucleo.
    static AnimatorController BuildMedusaController(string path, Dictionary<string, AnimationClip> clips)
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
        ac.AddParameter(new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Summon", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Stunned", AnimatorControllerParameterType.Bool);
        ac.AddParameter("PhaseChange", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Phase2", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        var idle = sm.AddState("Idle", new Vector3(300, 0, 0)); idle.motion = clips["Idle"];
        var tree = new BlendTree { name = "Move", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(tree, ac);
        tree.AddChild(clips["Move"], MoveSlow);
        tree.AddChild(clips["Move"], MoveFast);
        var ch = tree.children;
        ch[0].timeScale = MoveSlowTimeScale; ch[1].timeScale = MoveFastTimeScale;
        tree.children = ch;
        var move = sm.AddState("Move", new Vector3(300, 120, 0)); move.motion = tree;
        var attack = sm.AddState("Attack", new Vector3(600, -120, 0)); attack.motion = clips["Attack"];
        var summon = sm.AddState("Summon", new Vector3(600, -40, 0)); summon.motion = clips["Summon"];
        var hit = sm.AddState("Hit", new Vector3(600, 40, 0)); hit.motion = clips["Hit"];
        var stunned = sm.AddState("Stunned", new Vector3(600, 120, 0)); stunned.motion = clips["Stunned"];
        var phase = sm.AddState("PhaseChange", new Vector3(600, 200, 0)); phase.motion = clips["PhaseChange"];
        var die = sm.AddState("Die", new Vector3(900, 40, 0)); die.motion = clips["Die"];
        sm.defaultState = idle;

        AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur, bool exit = false, float exitTime = 0f)
        {
            var t = from.AddTransition(to);
            t.duration = dur; t.hasExitTime = exit; t.exitTime = exitTime; t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            return t;
        }

        foreach (var s in new[] { idle, move, attack, summon, hit, stunned, phase })
            T(s, die, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Die");
        foreach (var s in new[] { idle, move, attack, summon, hit, stunned })
            T(s, phase, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "PhaseChange");
        foreach (var s in new[] { idle, move, attack, summon, stunned })
            T(s, hit, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Hit");
        foreach (var s in new[] { idle, move, attack, summon })
            T(s, stunned, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
        T(stunned, idle, 0.3f).AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
        foreach (var s in new[] { idle, move })
        {
            T(s, attack, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
            T(s, summon, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Summon");
        }
        T(idle, move, 0.3f).AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        T(move, idle, 0.4f).AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");

        // Fin de los clips de una vez: vuelve segun Stunned y Speed
        foreach (var s in new[] { attack, summon, hit, phase })
        {
            T(s, stunned, 0.2f, true, 0.9f).AddCondition(AnimatorConditionMode.If, 0, "Stunned");
            var ti = T(s, idle, 0.25f, true, 0.9f);
            ti.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            ti.AddCondition(AnimatorConditionMode.Less, MoveEpsilon, "Speed");
            var tm = T(s, move, 0.25f, true, 0.9f);
            tm.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            tm.AddCondition(AnimatorConditionMode.Greater, MoveEpsilonHigh, "Speed");
        }

        // Capa Fase2
        ac.AddLayer("Fase2");
        var layers = ac.layers;
        layers[1].defaultWeight = 1f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        ac.layers = layers;
        var psm = ac.layers[1].stateMachine;
        var f1 = psm.AddState("Fase1", new Vector3(300, 0, 0)); f1.motion = clips["Fase1"];
        var f2 = psm.AddState("Fase2", new Vector3(600, 0, 0)); f2.motion = clips["Fase2"];
        psm.defaultState = f1;
        T(f1, f2, 1.5f).AddCondition(AnimatorConditionMode.If, 0, "Phase2");
        T(f2, f1, 0.3f).AddCondition(AnimatorConditionMode.IfNot, 0, "Phase2");

        EditorUtility.SetDirty(ac);
        return ac;
    }

    // ---------- prefab ----------
    const float DeckHeight = 1.2f; // cubierta del faro sobre el nivel del mar (LighthouseBuilder)

    // Primer punto de la cadena Upper -> Mid -> Tip -> punta que baja hasta DeckHeight (en el espacio del prefab)
    static Vector3 DeckCrossing(Transform upper)
    {
        var mid = upper.Find("Mid"); var tip = mid.Find("Tip");
        var pts = new[] { upper.position, mid.position, tip.position, tip.TransformPoint(0, -TipLen, 0) };
        for (int i = 0; i < pts.Length - 1; i++)
            if (pts[i].y > DeckHeight && pts[i + 1].y <= DeckHeight)
                return Vector3.Lerp(pts[i], pts[i + 1], (pts[i].y - DeckHeight) / (pts[i].y - pts[i + 1].y));
        return pts[pts.Length - 1];
    }

    static void BuildPrefab(Dictionary<string, Mesh> m, Material mat, AnimatorController ac)
    {
        var path = PrefabDir + "/" + Id + "_Visual.prefab";
        var root = BeginPrefab(path, Id + "_Visual", ac);
        var model = Part("Model", root.transform, Vector3.zero, null, null);
        var r = Part("Root", model.transform, Vector3.zero, null, null);
        var bell = Part("Bell", r.transform, BellPivot, m["Bell"], mat);
        var spikes = Part("Spikes", bell.transform, Vector3.zero, m["Spikes"], mat);
        spikes.transform.localScale = Vector3.zero; // fase 1: la capa Fase2 la hace crecer
        Part("BeamTarget", bell.transform, new Vector3(0, 1.5f, 0), null, null);           // centro de la campana
        var core = Part("Core", r.transform, CorePivot, m["Core"], mat);
        Part("WeakPoint", core.transform, CoreCenter - CorePivot, null, null);             // nucleo (punto debil)
        Part("SummonOrigin", core.transform, new Vector3(0, -1.2f, 1.2f), null, null);     // de aqui salen Chispas y proyectiles
        Part("OralArms", r.transform, ArmsPivot, m["OralArms"], mat);
        Part("Tentacles_A", r.transform, SkirtPivot, m["Tentacles_A"], mat);
        Part("Tentacles_B", r.transform, SkirtPivot, m["Tentacles_B"], mat);
        foreach (var side in new[] { "L", "R" })
        {
            var piv = side == "L" ? new Vector3(-TentaclePivotR.x, TentaclePivotR.y, TentaclePivotR.z) : TentaclePivotR;
            var up = Part("Tentacle" + side, r.transform, piv, m["Tentacle_Upper"], mat);
            up.transform.localRotation = Quaternion.Euler(RestUpper, 0, 0);
            var mid = Part("Mid", up.transform, new Vector3(0, -UpperLen, 0), m["Tentacle_Mid"], mat);
            mid.transform.localRotation = Quaternion.Euler(RestMid, 0, 0);
            var tip = Part("Tip", mid.transform, new Vector3(0, -MidLen, 0), m["Tentacle_Tip"], mat);
            tip.transform.localRotation = Quaternion.Euler(RestTip, 0, 0);
            Part("Hitbox_Tentacle" + side, tip.transform, new Vector3(0, -TipLen * 0.5f, 0), null, null);
        }
        // Marcas fijas (no se animan): donde cruza cada tentaculo la altura de la cubierta del faro (1,2 m sobre el
        // mar) en el impacto del ataque, medido sobre el clip
        var attack = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/" + Id + "_Attack.anim");
        attack.SampleAnimation(root, AttackImpact);
        var tipL = DeckCrossing(r.transform.Find("TentacleL"));
        var tipR = DeckCrossing(r.transform.Find("TentacleR"));
        var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/" + Id + "_Idle.anim");
        idleClip.SampleAnimation(root, 0f);
        // vuelve a la pose de reposo del prefab (el muestreo deja la del clip)
        r.transform.localPosition = Vector3.zero; r.transform.localRotation = Quaternion.identity;
        bell.transform.localScale = Vector3.one;
        foreach (var side in new[] { "L", "R" })
        {
            var up = r.transform.Find("Tentacle" + side);
            up.localRotation = Quaternion.Euler(RestUpper, 0, 0);
            up.Find("Mid").localRotation = Quaternion.Euler(RestMid, 0, 0);
            up.Find("Mid/Tip").localRotation = Quaternion.Euler(RestTip, 0, 0);
        }
        foreach (var n in new[] { "OralArms", "Tentacles_A", "Tentacles_B" })
        {
            var t = r.transform.Find(n); t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
        }
        Part("SlamTarget_L", model.transform, root.transform.InverseTransformPoint(tipL), null, null);
        Part("SlamTarget_R", model.transform, root.transform.InverseTransformPoint(tipR), null, null);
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
