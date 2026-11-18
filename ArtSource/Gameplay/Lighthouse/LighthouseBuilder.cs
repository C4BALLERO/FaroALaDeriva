// Faro a la Deriva - F1-06. Constructor del faro placeholder (piso 1 = Base) y de su montaje en la escena Mar.
// Genera o actualiza en su sitio (conserva GUIDs de los assets):
//   Assets/_Game/Data/Lighthouse/LighthouseFloatConfig.asset   (tuning de la flotación; si existe se conserva)
//   Assets/_Game/Art/Lighthouse/Placeholder/Mesh_*.asset        (prismas octogonales low-poly con sombreado plano)
//   Assets/_Game/Art/Lighthouse/Placeholder/M_Faro_*.mat        (madera, piedra y acento naranja de style.md 1.1)
//   Assets/_Game/Data/Camera/CameraConfig.asset: collisionMask sin la capa de la barrera invisible (Ignore Raycast)
//   Assets/_Game/Scenes/Mar.unity:
//     - Faro_Placeholder (NetworkObject + Rigidbody cinemático + LighthouseFloat): cubierta octogonal de 13 m
//       entre caras, borde de 1 m (+ barrera invisible de 2 m), arranque de la torre (1 piso) con hueco de puerta hacia -Z y tejado plano.
//       Se borra y se vuelve a crear entero.
//     - Borra Plataforma_Provisional_F1-06 (F1-03) si sigue.
//     - F1-07: PuntosAparicion (hijos del faro, siguen su balanceo): 4 puntos sobre la cubierta, uno por hueco
//       (P1 delante de la puerta, el resto cada 90°), mirando hacia la torre, + LighthouseSpawnPoints en la raíz.
//       Borra el SpawnPoint_Faro de mundo (F1-03/F1-06) y asigna los puntos al PlayerSpawner si existe.
//     - Mar_Agua con SeaSurface (olas de gameplay y _SeaTime de red).
//     - F1-08: rampa placeholder para subir desde el agua (cara 3, a 135°: entre P4 y P1) con un hueco en el
//       borde y en la barrera invisible. Hija del faro: balancea con él y los jugadores se enganchan a ella.
// El modelo definitivo vendrá de @personajes/@mundo: este solo da forma, escala y colliders.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Lighthouse/LighthouseBuilder.cs" --entry "LighthouseBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// Si se ejecuta MarBuilder (reconstruye Mar.unity entera), volver a ejecutar PlayerBuilder y después este.
// F2-08: Faro_Placeholder se rehace entero y se pierde la mesa de trabajo: después de este, ejecutar
// ArtSource/Gameplay/Crafting/CraftingBuilder.cs (la vuelve a colocar en Piso1_Base).
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LighthouseBuilder
{
    const string DataDir = "Assets/_Game/Data/Lighthouse";
    const string ConfigPath = DataDir + "/LighthouseFloatConfig.asset";
    const string ArtDir = "Assets/_Game/Art/Lighthouse/Placeholder";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string CameraConfigPath = "Assets/_Game/Data/Camera/CameraConfig.asset";
    // Mismo shader que los guardafaros (URP), para que la luz sea coherente
    const string ShaderSourceMaterial = "Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P1_Rojo.mat";

    const string RootName = "Faro_Placeholder";
    const string LegacyPlatformName = "Plataforma_Provisional_F1-06";
    const string LegacySpawnPointName = "SpawnPoint_Faro"; // punto de mundo de F1-03/F1-06, sustituido en F1-07
    const string SpawnPointsName = "PuntosAparicion";
    const string SpawnerName = "PlayerSpawner";
    const string WaterName = "Mar_Agua";

    // Colores de style.md 1.1 (sRGB). Sin amarillo: es solo para la luz del faro.
    const string WoodHex = "#8A5A3B";  // Madera
    const string StoneHex = "#8C8478"; // Roca
    const string AccentHex = "#E8743B"; // Acento cálido

    const int Sides = 8;
    // Cubierta (piso 1): 13 m entre caras; el pivote del faro está en el nivel medio del mar
    const float DeckApothem = 6.5f, DeckTop = 1.2f, HullBottom = -1.8f;
    // Borde visible alrededor de la cubierta
    const float RailHeight = 1f, RailThickness = 0.2f;
    // Barrera invisible sobre el borde: el salto (PlayerConfig.jumpHeight 1,2 m) más la inclinación del faro
    // (hasta ~0,2 m en el borde) supera cualquier barandilla razonable. Va en la capa Ignore Raycast:
    // los jugadores chocan con ella, pero la cámara (CameraConfig.collisionMask) y los rayos por defecto no.
    // Más gruesa hacia dentro que el borde: la cápsula (radio 0,35 m) no llega a apoyarse en lo alto del borde.
    const float BarrierHeight = 2f, BarrierThickness = 0.4f;
    const int BarrierLayer = 2; // Ignore Raycast
    // Arranque de la torre: 1 piso
    const float TowerApothem = 2.6f, WallThickness = 0.3f, TowerHeight = 3.6f;
    const float DoorWidth = 1.3f, DoorHeight = 2.3f;
    const int DoorSide = 4; // cara hacia -Z
    const float RoofApothem = 2.9f, RoofThickness = 0.3f;
    const float TrimApothem = 2.7f, TrimHeight = 0.3f;
    // Puntos de aparición (F1-07): en el anillo libre entre la torre (cara exterior a 2,6 m) y la barrera invisible
    // (cara interior a 6,1 m). A 4,2 m del centro quedan 1,25 m hasta la torre y 1,55 m hasta la barrera
    // con la cápsula del jugador (radio 0,35 m), y 5,9 m entre puntos vecinos.
    const float SpawnDistance = 4.2f;
    // Ángulo (yaw desde +Z) de cada hueco: P1 delante de la puerta (-Z), luego -X, +Z y +X
    static readonly float[] SpawnAngles = { 180f, 270f, 0f, 90f };
    static readonly string[] SpawnSlotNames = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };
    // Rampa de subida desde el agua (F1-08). Cara diagonal (sin punto de aparición delante).
    // Pendiente 33° + inclinación máxima del faro (3°) < slopeLimit del CharacterController (45°).
    // Baja hasta -2,1 m (pivote = nivel medio del mar): el nadador flota con los pies a ~1,3 m bajo la ola
    // (±0,4 m de ola y subida del faro) y siempre la encuentra a la altura de los pies o por encima.
    const int RampSide = 3;
    const float RampGap = 1.8f, RampWidth = 1.6f, RampThickness = 0.3f;
    const float RampSlopeDegrees = 33f, RampBottom = -2.1f;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(ArtDir);

        BuildConfig(log);
        var source = AssetDatabase.LoadAssetAtPath<Material>(ShaderSourceMaterial);
        var shader = source != null ? source.shader : Shader.Find("Universal Render Pipeline/Lit");
        log.AppendLine("Shader: " + (shader != null ? shader.name : "NINGUNO"));
        LoadOrCreateMaterial("M_Faro_Madera", shader, WoodHex);
        LoadOrCreateMaterial("M_Faro_Piedra", shader, StoneHex);
        LoadOrCreateMaterial("M_Faro_Acento", shader, AccentHex);
        SaveMesh(Prism("Mesh_Faro_Cubierta", DeckApothem, HullBottom, DeckTop));
        SaveMesh(Prism("Mesh_Faro_Tejado", RoofApothem, 0f, RoofThickness));
        SaveMesh(Prism("Mesh_Faro_Franja", TrimApothem, 0f, TrimHeight));
        AssetDatabase.SaveAssets();

        ExcludeBarrierFromCamera(log);
        SetupMar(log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static void BuildConfig(System.Text.StringBuilder log)
    {
        if (AssetDatabase.LoadAssetAtPath<LighthouseFloatConfig>(ConfigPath) != null) return; // conserva el tuning
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<LighthouseFloatConfig>(), ConfigPath);
        log.AppendLine("LighthouseFloatConfig creado");
    }

    // La cámara no choca con la barrera invisible del borde (capa Ignore Raycast)
    static void ExcludeBarrierFromCamera(System.Text.StringBuilder log)
    {
        var camera = AssetDatabase.LoadAssetAtPath<FaroALaDeriva.Cameras.CameraConfig>(CameraConfigPath);
        if (camera == null)
        {
            log.AppendLine("AVISO: falta " + CameraConfigPath + " (ejecutar PlayerBuilder)");
            return;
        }
        camera.collisionMask &= ~(1 << BarrierLayer);
        EditorUtility.SetDirty(camera);
        AssetDatabase.SaveAssets();
        log.AppendLine("CameraConfig.collisionMask sin la capa " + BarrierLayer);
    }

    static void SetupMar(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        // OpenScene descarga los assets sin uso: se cargan por ruta después de abrirla
        var wood = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Madera.mat");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Piedra.mat");
        var accent = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Acento.mat");
        var deckMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtDir + "/Mesh_Faro_Cubierta.asset");
        var roofMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtDir + "/Mesh_Faro_Tejado.asset");
        var trimMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtDir + "/Mesh_Faro_Franja.asset");
        var config = AssetDatabase.LoadAssetAtPath<LighthouseFloatConfig>(ConfigPath);

        foreach (var r in scene.GetRootGameObjects().Where(r => r.name == LegacyPlatformName || r.name == RootName))
        {
            log.AppendLine(r.name + " borrado");
            Object.DestroyImmediate(r);
        }

        // Raíz: objeto de red de escena, cuerpo cinemático (se mueve por transform en la simulación)
        var root = new GameObject(RootName);
        root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        root.AddComponent<NetworkObject>();
        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.None;
        var floater = root.AddComponent<LighthouseFloat>();
        SetRef(floater, "config", config);

        var floor = new GameObject("Piso1_Base").transform;
        floor.SetParent(root.transform, false);

        // Cubierta + casco (un prisma octogonal; collider convexo para caminar)
        var deck = MeshObject("Cubierta", floor, deckMesh, wood, Vector3.zero);
        var deckCollider = deck.AddComponent<MeshCollider>();
        deckCollider.sharedMesh = deckMesh;
        deckCollider.convex = true;

        // Borde: un tablón por cara
        var rail = new GameObject("Borde").transform;
        rail.SetParent(floor, false);
        var railCenter = DeckApothem - RailThickness * 0.5f;
        var barrierCenter = DeckApothem - BarrierThickness * 0.5f;
        for (var i = 0; i < Sides; i++)
        {
            // En la cara de la rampa, borde y barrera se parten en dos con un hueco en medio
            var gap = i == RampSide ? RampGap : 0f;
            foreach (var (length, tangent, suffix) in Segments(SideLength(railCenter) + RailThickness, gap))
                Panel($"Borde_{i}{suffix}", rail, i, railCenter, length, RailHeight, RailThickness, DeckTop, tangent, wood);
            foreach (var (length, tangent, suffix) in Segments(SideLength(barrierCenter) + BarrierThickness, gap))
            {
                var barrier = Panel($"Barrera_{i}{suffix}", rail, i, barrierCenter, length, BarrierHeight,
                    BarrierThickness, DeckTop, tangent, null);
                Object.DestroyImmediate(barrier.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(barrier.GetComponent<MeshFilter>());
                barrier.layer = BarrierLayer;
            }
        }
        BuildRamp(floor, wood, log);

        // Torre (piso 1): muros con el hueco de la puerta, franja y tejado
        var tower = new GameObject("Torre_Piso1").transform;
        tower.SetParent(floor, false);
        var wallCenter = TowerApothem - WallThickness * 0.5f;
        var wallLength = SideLength(wallCenter) + WallThickness; // solapa las esquinas
        for (var i = 0; i < Sides; i++)
        {
            if (i == DoorSide)
            {
                var jamb = (wallLength - DoorWidth) * 0.5f;
                var jambOffset = (DoorWidth + jamb) * 0.5f;
                Panel("Puerta_JambaIzq", tower, i, wallCenter, jamb, DoorHeight, WallThickness, DeckTop, -jambOffset, stone);
                Panel("Puerta_JambaDer", tower, i, wallCenter, jamb, DoorHeight, WallThickness, DeckTop, jambOffset, stone);
                Panel("Puerta_Dintel", tower, i, wallCenter, wallLength, TowerHeight - DoorHeight, WallThickness,
                    DeckTop + DoorHeight, 0f, accent);
                continue;
            }
            Panel($"Muro_{i}", tower, i, wallCenter, wallLength, TowerHeight, WallThickness, DeckTop, 0f, stone);
        }
        MeshObject("Franja", tower, trimMesh, accent, Vector3.up * (DeckTop + TowerHeight - TrimHeight));
        var roof = MeshObject("Tejado", tower, roofMesh, stone, Vector3.up * (DeckTop + TowerHeight));
        var roofCollider = roof.AddComponent<MeshCollider>();
        roofCollider.sharedMesh = roofMesh;
        roofCollider.convex = true;
        log.AppendLine(RootName + " creado (cubierta " + (DeckApothem * 2f) + " m entre caras, torre de 1 piso)");

        // Puntos de aparición sobre la cubierta (hijos del faro): miran hacia la torre, así la cámara
        // (detrás del jugador) queda sobre el mar y encuadra al jugador con el faro de fondo
        var spawnRoot = new GameObject(SpawnPointsName).transform;
        spawnRoot.SetParent(root.transform, false);
        var points = new Transform[SpawnAngles.Length];
        for (var i = 0; i < SpawnAngles.Length; i++)
        {
            var point = new GameObject("SpawnPoint_" + SpawnSlotNames[i]).transform;
            point.SetParent(spawnRoot, false);
            var outward = Quaternion.Euler(0f, SpawnAngles[i], 0f);
            point.localPosition = outward * Vector3.forward * SpawnDistance + Vector3.up * DeckTop;
            point.localRotation = Quaternion.Euler(0f, SpawnAngles[i] + 180f, 0f);
            points[i] = point;
        }
        var spawnPoints = root.AddComponent<LighthouseSpawnPoints>();
        var pointsSo = new SerializedObject(spawnPoints);
        var pointsProp = pointsSo.FindProperty("points");
        pointsProp.arraySize = points.Length;
        for (var i = 0; i < points.Length; i++)
            pointsProp.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
        pointsSo.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine(SpawnPointsName + ": " + points.Length + " puntos a " + SpawnDistance + " m del centro");

        var roots = scene.GetRootGameObjects();
        foreach (var legacy in roots.Where(r => r.name == LegacySpawnPointName))
        {
            Object.DestroyImmediate(legacy);
            log.AppendLine(LegacySpawnPointName + " borrado (sustituido por " + SpawnPointsName + ")");
        }
        roots = scene.GetRootGameObjects();

        var spawner = roots.FirstOrDefault(r => r.name == SpawnerName);
        var spawnerComponent = spawner != null ? spawner.GetComponent<FaroALaDeriva.Network.PlayerSpawner>() : null;
        if (spawnerComponent == null)
        {
            log.AppendLine("AVISO: falta " + SpawnerName + " en Mar (ejecutar PlayerBuilder y después este)");
        }
        else
        {
            SetRef(spawnerComponent, "spawnPoints", spawnPoints);
            log.AppendLine(SpawnerName + " usa " + SpawnPointsName);
        }

        // Mar: olas de gameplay y reloj de red del shader
        var water = roots.FirstOrDefault(r => r.name == WaterName);
        if (water == null)
        {
            log.AppendLine("AVISO: falta " + WaterName + " en Mar");
        }
        else
        {
            var surface = water.GetComponent<SeaSurface>();
            if (surface == null) surface = water.AddComponent<SeaSurface>();
            SetRef(surface, "waterRenderer", water.GetComponentInChildren<Renderer>());
            log.AppendLine(WaterName + " con SeaSurface");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");
    }

    // Tramos de una cara: entera sin hueco, o dos mitades a los lados de un hueco centrado de 'gap' m.
    static IEnumerable<(float length, float tangent, string suffix)> Segments(float fullLength, float gap)
    {
        if (gap <= 0f)
        {
            yield return (fullLength, 0f, "");
            yield break;
        }
        var segment = (fullLength - gap) * 0.5f;
        var offset = (gap + segment) * 0.5f;
        yield return (segment, -offset, "_A");
        yield return (segment, offset, "_B");
    }

    // Rampa placeholder (caja inclinada) desde el borde de la cubierta hasta bajo el agua, en la cara RampSide.
    static void BuildRamp(Transform floor, Material material, System.Text.StringBuilder log)
    {
        var slope = RampSlopeDegrees * Mathf.Deg2Rad;
        var drop = DeckTop - RampBottom;
        var length = drop / Mathf.Sin(slope);
        var run = drop / Mathf.Tan(slope);
        // En el marco de la cara (Z hacia fuera): centro de la cara de arriba y su normal
        var topMid = new Vector3(0f, DeckTop - drop * 0.5f, DeckApothem + run * 0.5f);
        var normal = new Vector3(0f, Mathf.Cos(slope), Mathf.Sin(slope));
        var side = Quaternion.Euler(0f, RampSide * 360f / Sides, 0f);

        var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = "Rampa_Agua";
        ramp.transform.SetParent(floor, false);
        ramp.transform.localPosition = side * (topMid - normal * (RampThickness * 0.5f));
        // +X local = ancho, +Y = normal, +Z = bajando hacia fuera
        ramp.transform.localRotation = side * Quaternion.Euler(RampSlopeDegrees, 0f, 0f);
        ramp.transform.localScale = new Vector3(RampWidth, RampThickness, length);
        ramp.GetComponent<MeshRenderer>().sharedMaterial = material;
        log.AppendLine($"Rampa_Agua: cara {RampSide}, {RampSlopeDegrees}°, de {DeckTop} a {RampBottom} m, sale {run:F2} m del borde");
    }

    // Caja en la cara 'side' del octógono (cara 0 hacia +Z), a 'radial' m del centro, desplazada 'tangent' m a lo largo de la cara
    static GameObject Panel(string name, Transform parent, int side, float radial, float length, float height, float thickness,
        float baseY, float tangent, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        var rotation = Quaternion.Euler(0f, side * 360f / Sides, 0f);
        var position = rotation * new Vector3(tangent, 0f, radial);
        position.y = baseY + height * 0.5f;
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = new Vector3(length, height, thickness);
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static float SideLength(float apothem) => 2f * apothem * Mathf.Tan(Mathf.PI / Sides);

    // Prisma octogonal con tapas, sombreado plano (vértices sin compartir), cara 0 hacia +Z.
    static Mesh Prism(string name, float apothem, float y0, float y1)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var radius = apothem / Mathf.Cos(Mathf.PI / Sides);
        var step = 2f * Mathf.PI / Sides;
        Vector3 Corner(int i, float y)
        {
            var a = (i - 0.5f) * step;
            return new Vector3(radius * Mathf.Sin(a), y, radius * Mathf.Cos(a));
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            // Unity: caras frontales en sentido horario; se corrige según la normal deseada
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var t = b; b = c; c = t; }
            tris.Add(verts.Count); verts.Add(a);
            tris.Add(verts.Count); verts.Add(b);
            tris.Add(verts.Count); verts.Add(c);
        }
        for (var i = 0; i < Sides; i++)
        {
            var outward = new Vector3(Mathf.Sin(i * step), 0f, Mathf.Cos(i * step));
            Vector3 a0 = Corner(i, y0), b0 = Corner(i + 1, y0), a1 = Corner(i, y1), b1 = Corner(i + 1, y1);
            Tri(a0, b0, b1, outward);
            Tri(a0, b1, a1, outward);
            Tri(new Vector3(0f, y1, 0f), a1, b1, Vector3.up);
            Tri(new Vector3(0f, y0, 0f), a0, b0, Vector3.down);
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Actualiza la malla en su sitio para conservar el GUID
    static void SaveMesh(Mesh mesh)
    {
        var path = ArtDir + "/" + mesh.name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return;
        }
        existing.Clear();
        existing.SetVertices(mesh.vertices);
        existing.SetTriangles(mesh.triangles, 0);
        existing.RecalculateNormals();
        existing.RecalculateBounds();
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
    }

    static Material LoadOrCreateMaterial(string name, Shader shader, string hex)
    {
        var path = ArtDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        ColorUtility.TryParseHtmlString(hex, out var color);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
