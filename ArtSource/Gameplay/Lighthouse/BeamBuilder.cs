// Faro a la Deriva - F3-01. Constructor del haz giratorio del faro (linterna placeholder en lo alto de la torre).
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Lighthouse/LightBeamConfig.asset (se conserva si existe: velocidad, cono, alcance, daño, fases)
//   Assets/_Game/Art/Lighthouse/Placeholder/M_Haz_Cono.mat (cono aditivo) y M_Haz_Lente.mat (lente), con el shader
//     Assets/_Game/Art/Lighthouse/Haz_Luz.shader ("FaroALaDeriva/Haz de Luz").
//   Assets/_Game/Scenes/Mar.unity: linterna "Linterna_Haz" sobre el tejado de Faro_Placeholder/Piso1_Base/Torre_Piso1
//     (zócalo de piedra, galería y postes de hierro, aros de latón, cúpula del acento, pedestal y lente) con LightBeam
//     y LightBeamVisual (entran en el NetworkObject del faro al guardar la escena), el pivote "Haz_Pivote" con el cono
//     "Haz_Cono" (malla generada en ejecución) y el foco "Haz_Foco" (sin sombras, apagado hasta que el haz se activa).
//     Si ya hay una linterna (LightBeam) bajo el faro, se borra y se vuelve a poner. No toca nada más del faro
//     (mesa, cofre, estado, lámpara de aceite, flotación).
// Necesita Faro_Placeholder (LighthouseBuilder), los materiales del faro (LighthouseBuilder), de la mesa
// (CraftingBuilder), del cofre (StorageBuilder) y de la lámpara (LampBuilder). Después de LighthouseBuilder, volver a
// ejecutar CraftingBuilder, StorageBuilder, LighthouseStateBuilder, LampBuilder y este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Lighthouse/BeamBuilder.cs" --entry "BeamBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BeamBuilder
{
    const string DataDir = "Assets/_Game/Data/Lighthouse";
    const string ConfigPath = DataDir + "/LightBeamConfig.asset";
    const string ArtDir = "Assets/_Game/Art/Lighthouse/Placeholder";
    const string ShaderPath = "Assets/_Game/Art/Lighthouse/Haz_Luz.shader";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";

    const string FaroName = "Faro_Placeholder";
    const string FloorName = "Piso1_Base";
    const string TowerName = "Torre_Piso1";
    const string RoofName = "Tejado";
    const string LanternName = "Linterna_Haz";

    // Si no se encuentra el tejado: DeckTop 1,2 + torre 3,6 + tejado 0,3 (LighthouseBuilder)
    const float FallbackRoofTop = 5.1f;

    // Medidas (m). Origen en el centro del tejado.
    const float BaseDiameter = 1.6f, BaseHeight = 0.2f;
    const float GalleryDiameter = 1.9f, GalleryHeight = 0.06f;
    const float RoomHeight = 0.9f, PostRadius = 0.6f, PostSize = 0.06f;
    const int Posts = 8;
    const float DomeDiameter = 1.4f, DomeHeight = 0.25f;
    const float PedestalDiameter = 0.45f, PedestalHeight = 0.3f;
    const float LensDiameter = 0.42f;
    // Centro de la lente (pivote del haz) sobre el tejado
    const float PivotHeight = 0.72f;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(ArtDir);

        var config = AssetDatabase.LoadAssetAtPath<LightBeamConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<LightBeamConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("LightBeamConfig creado");
        }
        else
        {
            log.AppendLine("LightBeamConfig conservado");
        }

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null) return "ABORT: falta " + ShaderPath;
        var cone = LoadOrCreateMaterial("M_Haz_Cono", shader);
        var lens = LoadOrCreateMaterial("M_Haz_Lente", shader);
        lens.SetFloat("_Opacity", 0.6f);
        lens.SetFloat("_LengthFalloff", 0f);
        lens.SetFloat("_SoftPower", 0.6f);
        lens.SetFloat("_NearFadeStart", 0f);
        lens.SetFloat("_NearFadeRange", 0.01f);
        lens.SetFloat("_FogFade", 0.2f);
        EditorUtility.SetDirty(lens);
        AssetDatabase.SaveAssets();

        PlaceInMar(config, cone, lens, log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static void PlaceInMar(LightBeamConfig config, Material coneMat, Material lensMat, System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + " en Mar (ejecutar LighthouseBuilder y después este)");
            return;
        }
        // OpenScene descarga los assets sin uso: se cargan por ruta después de abrirla
        var stone = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Piedra.mat");
        var accent = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Acento.mat");
        var iron = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Mesa_Hierro.mat");
        var brass = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Cofre_Laton.mat");
        coneMat = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Haz_Cono.mat");
        lensMat = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Haz_Lente.mat");
        config = AssetDatabase.LoadAssetAtPath<LightBeamConfig>(ConfigPath);
        if (iron == null) log.AppendLine("AVISO: falta M_Mesa_Hierro (ejecutar CraftingBuilder)");
        if (brass == null) log.AppendLine("AVISO: falta M_Cofre_Laton (ejecutar StorageBuilder)");

        foreach (var old in faro.GetComponentsInChildren<LightBeam>(true))
        {
            log.AppendLine("Linterna anterior borrada: " + old.name);
            Object.DestroyImmediate(old.gameObject);
        }
        var floor = faro.transform.Find(FloorName);
        if (floor == null)
        {
            log.AppendLine("AVISO: falta " + FloorName + "; la linterna va directamente bajo " + FaroName);
            floor = faro.transform;
        }

        // Altura del tejado en el espacio del piso (por los bounds de su malla)
        var roofTop = FallbackRoofTop;
        var roof = floor.Find(TowerName + "/" + RoofName);
        var roofFilter = roof != null ? roof.GetComponent<MeshFilter>() : null;
        if (roofFilter != null && roofFilter.sharedMesh != null)
        {
            var b = roofFilter.sharedMesh.bounds;
            roofTop = floor.InverseTransformPoint(roof.TransformPoint(new Vector3(0f, b.max.y, 0f))).y;
        }
        else
        {
            log.AppendLine($"AVISO: no se encontró {TowerName}/{RoofName}; tejado supuesto a {FallbackRoofTop} m");
        }

        var root = new GameObject(LanternName);
        root.transform.SetParent(floor, false);
        root.transform.localPosition = new Vector3(0f, roofTop, 0f);
        root.transform.localRotation = Quaternion.identity;

        var visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        Cylinder("Zocalo", visual, new Vector3(0f, BaseHeight * 0.5f, 0f), BaseDiameter, BaseHeight, stone);
        Cylinder("Galeria", visual, new Vector3(0f, BaseHeight + GalleryHeight * 0.5f, 0f), GalleryDiameter, GalleryHeight, iron);
        var roomBottom = BaseHeight + GalleryHeight;
        var roomTop = roomBottom + RoomHeight;
        for (var i = 0; i < Posts; i++)
        {
            var a = (i + 0.5f) / Posts * Mathf.PI * 2f;
            var p = new Vector3(Mathf.Sin(a) * PostRadius, roomBottom + RoomHeight * 0.5f, Mathf.Cos(a) * PostRadius);
            Box($"Poste_{i}", visual, p, new Vector3(PostSize, RoomHeight, PostSize), iron);
        }
        Cylinder("Aro_Bajo", visual, new Vector3(0f, roomBottom + 0.03f, 0f), PostRadius * 2f + 0.1f, 0.05f, brass);
        Cylinder("Aro_Alto", visual, new Vector3(0f, roomTop, 0f), PostRadius * 2f + 0.12f, 0.06f, brass);
        Cylinder("Cupula", visual, new Vector3(0f, roomTop + DomeHeight * 0.5f + 0.03f, 0f), DomeDiameter, DomeHeight, accent);
        Cylinder("Cupula_Alta", visual, new Vector3(0f, roomTop + DomeHeight + 0.1f, 0f), DomeDiameter * 0.55f, 0.15f, accent);
        Primitive(PrimitiveType.Sphere, "Remate", visual, new Vector3(0f, roomTop + DomeHeight + 0.26f, 0f), Vector3.one * 0.16f, brass);
        Cylinder("Pedestal", visual, new Vector3(0f, roomBottom + PedestalHeight * 0.5f, 0f), PedestalDiameter, PedestalHeight, brass);

        // Pivote del haz (gira en el mundo): lente, cono y foco
        var pivot = new GameObject("Haz_Pivote").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0f, PivotHeight, 0f);
        var lensGo = Primitive(PrimitiveType.Sphere, "Lente", pivot, Vector3.zero, Vector3.one * LensDiameter, lensMat);

        var coneGo = new GameObject("Haz_Cono");
        coneGo.transform.SetParent(pivot, false);
        var coneFilter = coneGo.AddComponent<MeshFilter>();
        var coneRenderer = coneGo.AddComponent<MeshRenderer>();
        coneRenderer.sharedMaterial = coneMat;
        coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        coneRenderer.receiveShadows = false;
        coneRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        coneRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        coneRenderer.enabled = false;

        var spotGo = new GameObject("Haz_Foco");
        spotGo.transform.SetParent(pivot, false);
        var spot = spotGo.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.shadows = LightShadows.None;
        spot.range = config.range;
        spot.spotAngle = config.coneAngle;
        spot.innerSpotAngle = config.coneAngle * config.coreWidth;
        spot.color = config.coreColor;
        spot.intensity = 0f;
        spot.renderMode = LightRenderMode.Auto;
        spot.lightmapBakeType = LightmapBakeType.Realtime;
        spot.enabled = false;

        var lensRenderer = lensGo.GetComponent<MeshRenderer>();
        lensRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lensRenderer.receiveShadows = false;
        lensRenderer.enabled = false;

        var beam = root.AddComponent<LightBeam>();
        beam.EditorSetup(config);
        var beamVisual = root.AddComponent<LightBeamVisual>();
        var so = new SerializedObject(beamVisual);
        so.FindProperty("pivot").objectReferenceValue = pivot;
        so.FindProperty("coneFilter").objectReferenceValue = coneFilter;
        so.FindProperty("coneRenderer").objectReferenceValue = coneRenderer;
        so.FindProperty("lensRenderer").objectReferenceValue = lensRenderer;
        so.FindProperty("spotLight").objectReferenceValue = spot;
        so.ApplyModifiedPropertiesWithoutUndo();

        var pos = root.transform.localPosition;
        log.AppendLine($"{LanternName} en {FaroName}/{floor.name} local ({pos.x:F2},{pos.y:F2},{pos.z:F2}); pivote a +{PivotHeight} m");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");

        var networkObject = faro.GetComponent<NetworkObject>();
        var baked = networkObject != null && networkObject.NetworkedBehaviours != null
                    && networkObject.NetworkedBehaviours.Any(b => b is LightBeam);
        log.AppendLine(baked ? "LightBeam horneado en el NetworkObject de " + FaroName
                             : "AVISO: LightBeam no aparece en NetworkObject.NetworkedBehaviours de " + FaroName);
    }

    // ---------- Utilidades ----------

    static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material) =>
        Primitive(PrimitiveType.Cube, name, parent, localPosition, size, material);

    // Cilindro de diámetro y alto en metros (el primitivo mide 1 x 2 x 1).
    static GameObject Cylinder(string name, Transform parent, Vector3 localPosition, float diameter, float height, Material material) =>
        Primitive(PrimitiveType.Cylinder, name, parent, localPosition, new Vector3(diameter, height * 0.5f, diameter), material);

    static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static Material LoadOrCreateMaterial(string name, Shader shader)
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
        mat.renderQueue = -1; // la del shader (Transparent)
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
