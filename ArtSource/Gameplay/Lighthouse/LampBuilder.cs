// Faro a la Deriva - F2-14. Constructor de la lámpara de aceite del faro (punto de carga del Aceite de Luz).
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Lighthouse/OilLampConfig.asset (se conserva si existe; solo rellena oilItem si falta)
//   Assets/_Game/Art/Lighthouse/Placeholder/M_Lampara_Cristal.mat (mirilla, vidrio oscuro), M_Lampara_Aceite.mat
//     (aceite de la mirilla, emisivo #FFC93C) y M_Lampara_Llama.mat (llama, emisivo; OilLamp ajusta su emisión en
//     local). Reutiliza M_Mesa_Hierro (depósito, jaula), M_Cofre_Laton (aros, boca, tapas) y M_Faro_Piedra (zócalo).
//   Assets/_Game/Prefabs/Lighthouse/LamparaAceite.prefab: depósito cilíndrico de hierro con aros de latón sobre un
//     zócalo de piedra (0,9 x 0,6 m, 1,2 m de alto con la linterna), boca de carga arriba, mirilla delante con el nivel
//     de aceite (pivote Mirilla/Nivel, escala Y = combustible), linterna pequeña con la llama y un tubo que sube por
//     la pared de la torre hacia la lámpara de arriba (visual). BoxCollider sólido en la raíz, OilLamp (con
//     OilLampConfig) y PuntoInteraccion delante (+Z = frente).
//   Assets/_Game/Scenes/Mar.unity: instancia la lámpara como hijo de Faro_Placeholder/Piso1_Base (se balancea con el
//     faro; OilLamp entra en el NetworkObject del faro al guardar la escena), pegada a la cara de la torre de 45°
//     (entre P3 a 0° y P4 a 90°; mesa en 225°, cofre en 315°, rampa en 135°, puerta en 180°), mirando hacia fuera.
//     Si ya hay una lámpara (OilLamp) bajo el faro, se borra y se vuelve a poner. No toca nada más.
// Necesita los items (ItemsBuilder), Faro_Placeholder (LighthouseBuilder), los materiales de la mesa (CraftingBuilder)
// y del cofre (StorageBuilder). LighthouseBuilder borra y rehace Faro_Placeholder: después de él, volver a ejecutar
// CraftingBuilder, StorageBuilder, LighthouseStateBuilder y este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Lighthouse/LampBuilder.cs" --entry "LampBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Items;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LampBuilder
{
    const string DataDir = "Assets/_Game/Data/Lighthouse";
    const string ConfigPath = DataDir + "/OilLampConfig.asset";
    const string OilItemPath = "Assets/_Game/Data/Items/AceiteDeLuz.asset";
    const string ArtDir = "Assets/_Game/Art/Lighthouse/Placeholder";
    const string PrefabDir = "Assets/_Game/Prefabs/Lighthouse";
    const string PrefabPath = PrefabDir + "/LamparaAceite.prefab";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string ShaderSourceMaterial = "Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P1_Rojo.mat";

    const string FaroName = "Faro_Placeholder";
    const string FloorName = "Piso1_Base";
    const string LampName = "LamparaAceite";

    // Colores de style.md. El amarillo solo en el aceite y la llama (luz del faro, 1.4); el resto, hierro y latón.
    const string GlassHex = "#2E3A44"; // vidrio oscuro de la mirilla (sin cian)
    const string OilHex = "#FFC93C";   // Aceite de Luz
    const float OilEmission = 2.6f;    // HDR (style.md 1.4: 2,6–2,9)
    const float FlameEmission = 2.8f;  // valor inicial; OilLamp la ajusta con el combustible

    // Medidas (m). Origen en el suelo, centro del zócalo; +Z = frente (hacia fuera de la torre), -Z = pared.
    const float BaseWidth = 0.9f, BaseDepth = 0.6f, BaseHeight = 0.15f;
    const float TankRadius = 0.275f, TankHeight = 0.75f;
    const float GaugeHeight = 0.55f, GaugeWidth = 0.12f;
    const float InteractHeight = 0.9f, InteractForward = 0.12f;

    // Colocación: cara de la torre de 45°. La cara exterior de la torre está a 2,6 m del eje; el fondo del zócalo
    // queda a 2,62 m (0,02 m de holgura) y el frente a 3,22 m: quedan ~2,9 m de cubierta hasta la barrera (6,1 m).
    const float PlaceAngle = 45f, TowerFace = 2.6f, WallGap = 0.02f, DeckTop = 1.2f;
    // El tubo sube hasta debajo del tejado (torre de 3,6 m)
    const float PipeTop = 3.45f;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(ArtDir);

        var config = BuildConfig(log);

        var source = AssetDatabase.LoadAssetAtPath<Material>(ShaderSourceMaterial);
        var shader = source != null ? source.shader : Shader.Find("Universal Render Pipeline/Lit");
        LoadOrCreateMaterial("M_Lampara_Cristal", shader, GlassHex, 0f, 0.6f);
        LoadOrCreateMaterial("M_Lampara_Aceite", shader, OilHex, OilEmission, 0.3f);
        LoadOrCreateMaterial("M_Lampara_Llama", shader, OilHex, FlameEmission, 0f);
        AssetDatabase.SaveAssets();

        BuildPrefab(config, log);
        AssetDatabase.SaveAssets();
        PlaceInMar(log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static OilLampConfig BuildConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<OilLampConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<OilLampConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("OilLampConfig creado");
        }
        if (config.oilItem == null)
        {
            config.oilItem = AssetDatabase.LoadAssetAtPath<ItemData>(OilItemPath);
            EditorUtility.SetDirty(config);
            log.AppendLine(config.oilItem != null
                ? $"oilItem = {config.oilItem.DisplayName} (id {config.oilItem.Id})"
                : "AVISO: falta " + OilItemPath + " (ejecutar ItemsBuilder)");
        }
        AssetDatabase.SaveAssets();
        return config;
    }

    // ---------- Prefab ----------

    static void BuildPrefab(OilLampConfig config, System.Text.StringBuilder log)
    {
        var iron = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Mesa_Hierro.mat");
        var brass = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Cofre_Laton.mat");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Piedra.mat");
        var glass = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Lampara_Cristal.mat");
        var oil = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Lampara_Aceite.mat");
        var flameMat = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Lampara_Llama.mat");
        if (iron == null) log.AppendLine("AVISO: falta M_Mesa_Hierro (ejecutar CraftingBuilder)");
        if (brass == null) log.AppendLine("AVISO: falta M_Cofre_Laton (ejecutar StorageBuilder)");
        if (stone == null) log.AppendLine("AVISO: falta M_Faro_Piedra (ejecutar LighthouseBuilder)");

        var root = new GameObject(LampName);
        try
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Zócalo de piedra
            Box("Zocalo", visual, new Vector3(0f, BaseHeight * 0.5f, 0f), new Vector3(BaseWidth, BaseHeight, BaseDepth), stone);

            // Depósito: cilindro de hierro con tres aros de latón y tapa
            var tankBottom = BaseHeight;
            var tankTop = tankBottom + TankHeight;
            Cylinder("Deposito", visual, new Vector3(0f, tankBottom + TankHeight * 0.5f, 0f), TankRadius * 2f, TankHeight, iron);
            foreach (var (name, y) in new[] { ("Aro_Bajo", tankBottom + 0.06f), ("Aro_Medio", tankBottom + TankHeight * 0.5f), ("Aro_Alto", tankTop - 0.05f) })
                Cylinder(name, visual, new Vector3(0f, y, 0f), TankRadius * 2f + 0.03f, 0.04f, brass);
            Cylinder("Tapa", visual, new Vector3(0f, tankTop + 0.03f, 0f), TankRadius * 2f - 0.04f, 0.06f, brass);

            // Boca de carga (por donde se vierte el aceite), arriba y hacia el frente
            Cylinder("Boca", visual, new Vector3(0f, tankTop + 0.1f, 0.12f), 0.14f, 0.1f, brass);
            Cylinder("Boca_Embudo", visual, new Vector3(0f, tankTop + 0.17f, 0.12f), 0.22f, 0.04f, brass);

            // Mirilla delante: marco de vidrio oscuro y nivel de aceite (pivote abajo; OilLamp escala Y con el combustible)
            var gaugeCenterY = tankBottom + TankHeight * 0.5f;
            var gaugeZ = TankRadius + 0.015f;
            Box("Mirilla_Marco", visual, new Vector3(0f, gaugeCenterY, gaugeZ), new Vector3(GaugeWidth + 0.04f, GaugeHeight + 0.04f, 0.03f), brass);
            Box("Mirilla_Cristal", visual, new Vector3(0f, gaugeCenterY, gaugeZ + 0.016f), new Vector3(GaugeWidth, GaugeHeight, 0.01f), glass);
            var level = new GameObject("Mirilla_Nivel").transform;
            level.SetParent(visual, false);
            level.localPosition = new Vector3(0f, gaugeCenterY - GaugeHeight * 0.5f + 0.01f, gaugeZ + 0.024f);
            var levelHeight = GaugeHeight - 0.02f;
            Box("Aceite", level, new Vector3(0f, levelHeight * 0.5f, 0f), new Vector3(GaugeWidth - 0.04f, levelHeight, 0.008f), oil);

            // Linterna pequeña sobre el depósito (detrás de la boca): base, cuatro barrotes, sombrerete y la llama
            var lantern = new GameObject("Linterna").transform;
            lantern.SetParent(visual, false);
            lantern.localPosition = new Vector3(-0.13f, tankTop + 0.06f, -0.08f);
            Cylinder("Linterna_Base", lantern, new Vector3(0f, 0.015f, 0f), 0.18f, 0.03f, brass);
            var c = 0;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Box($"Linterna_Barrote_{c++}", lantern, new Vector3(sx * 0.06f, 0.14f, sz * 0.06f), new Vector3(0.015f, 0.22f, 0.015f), iron);
            Cylinder("Linterna_Sombrerete", lantern, new Vector3(0f, 0.265f, 0f), 0.2f, 0.03f, brass);
            var flame = Primitive(PrimitiveType.Sphere, "Llama", lantern, new Vector3(0f, 0.12f, 0f), new Vector3(0.08f, 0.14f, 0.08f), flameMat);

            // Tubo que sube por la pared de la torre (visual: lleva el aceite a la lámpara de arriba, F3-01)
            var pipeX = 0.3f;
            var pipeZ = -BaseDepth * 0.5f + 0.06f;
            var pipeBottom = tankBottom + TankHeight * 0.55f;
            Cylinder("Tubo", visual, new Vector3(pipeX, (pipeBottom + PipeTop) * 0.5f, pipeZ), 0.08f, PipeTop - pipeBottom, iron);
            Box("Tubo_Union", visual, new Vector3(pipeX - 0.07f, pipeBottom, pipeZ + 0.05f), new Vector3(0.16f, 0.07f, 0.07f), iron);
            foreach (var (name, y) in new[] { ("Tubo_Abrazadera_1", 1.6f), ("Tubo_Abrazadera_2", 2.6f) })
                Box(name, visual, new Vector3(pipeX, y, pipeZ - 0.02f), new Vector3(0.14f, 0.04f, 0.06f), brass);

            // Un solo collider sólido para el zócalo y el depósito (linterna y tubo son solo visuales)
            var box = root.AddComponent<BoxCollider>();
            var solidHeight = tankTop + 0.2f;
            box.center = new Vector3(0f, solidHeight * 0.5f, 0f);
            box.size = new Vector3(BaseWidth, solidHeight, BaseDepth);

            var point = new GameObject("PuntoInteraccion").transform;
            point.SetParent(root.transform, false);
            point.localPosition = new Vector3(0f, InteractHeight, BaseDepth * 0.5f + InteractForward);

            var lamp = root.AddComponent<OilLamp>();
            lamp.EditorSetup(config, point, flame.GetComponent<Renderer>(), level);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine($"{PrefabPath} guardado ({BaseWidth}x{BaseDepth}x{solidHeight:F2} m sólido)");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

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

    // ---------- Escena ----------

    static void PlaceInMar(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + " en Mar (ejecutar LighthouseBuilder y después este)");
            return;
        }
        foreach (var old in faro.GetComponentsInChildren<OilLamp>(true))
        {
            log.AppendLine("Lámpara anterior borrada: " + old.name);
            Object.DestroyImmediate(old.gameObject);
        }
        var floor = faro.transform.Find(FloorName);
        if (floor == null)
        {
            log.AppendLine("AVISO: falta " + FloorName + "; la lámpara va directamente bajo " + FaroName);
            floor = faro.transform;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = LampName;
        instance.transform.SetParent(floor, false);
        var outward = Quaternion.Euler(0f, PlaceAngle, 0f);
        var radius = TowerFace + WallGap + BaseDepth * 0.5f;
        instance.transform.localPosition = outward * Vector3.forward * radius + Vector3.up * DeckTop;
        // +Z de la lámpara (frente, mirilla y boca) hacia fuera de la torre
        instance.transform.localRotation = outward;
        var p = instance.transform.localPosition;
        log.AppendLine($"{LampName} en {FaroName}/{floor.name} local ({p.x:F2},{p.y:F2},{p.z:F2}), yaw {PlaceAngle:F0}°, radio {radius:F2} m");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");

        // El RPC y el estado [Networked] de la lámpara deben estar en el NetworkObject del faro (se hornea al guardar)
        var networkObject = faro.GetComponent<NetworkObject>();
        var baked = networkObject != null && networkObject.NetworkedBehaviours != null
                    && networkObject.NetworkedBehaviours.Any(b => b is OilLamp);
        log.AppendLine(baked ? "OilLamp horneada en el NetworkObject de " + FaroName
                             : "AVISO: OilLamp no aparece en NetworkObject.NetworkedBehaviours de " + FaroName);
    }

    // ---------- Utilidades ----------

    static Material LoadOrCreateMaterial(string name, Shader shader, string hex, float emission, float smoothness)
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
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (emission > 0f && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color.linear * emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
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
