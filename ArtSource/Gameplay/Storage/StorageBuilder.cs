// Faro a la Deriva - F2-09. Constructor del cofre compartido del piso 1.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Storage/StorageConfig.asset (se conserva si existe: capacidad, alcance, panel de depuración)
//   Assets/_Game/Art/Lighthouse/Placeholder/M_Cofre_Madera.mat (madera media) y M_Cofre_Laton.mat (cerradura);
//     reutiliza M_Faro_Madera (tablas de la tapa) y M_Mesa_Hierro (herrajes).
//   Assets/_Game/Prefabs/Lighthouse/CofreCompartido.prefab: baúl low-poly de 1,1 x 0,62 x 0,68 m con flejes y
//     esquineras de hierro y cerradura de latón; tapa con bisagra atrás (Tapa, la abre SharedChest en local);
//     un BoxCollider sólido en la raíz, SharedChest (con StorageConfig e ItemDatabase) y PuntoInteraccion delante
//     (+Z = frente).
//   Assets/_Game/Scenes/Mar.unity: instancia el cofre como hijo de Faro_Placeholder/Piso1_Base (se balancea con el
//     faro; su estado [Networked] entra en el NetworkObject del faro al guardar la escena) en la cara diagonal 315°
//     (entre P2 a 270° y P3 a 0°; la mesa está en 225° y la rampa en 135°), pegado al borde y mirando a la torre.
//     Si ya hay un cofre (SharedChest) bajo el faro, se borra y se vuelve a poner.
// Necesita los items (ItemsBuilder), Faro_Placeholder (LighthouseBuilder) y los materiales de la mesa
// (CraftingBuilder). El jugador (PlayerStorage y su panel) lo monta PlayerBuilder.
// Orden: ItemsBuilder -> ToolsVisualBuilder -> CombatBuilder -> ToolsBuilder -> CraftingBuilder -> este -> PlayerBuilder.
// LighthouseBuilder borra y rehace Faro_Placeholder (con la mesa y el cofre dentro): después de él, volver a ejecutar
// CraftingBuilder y este.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Storage/StorageBuilder.cs" --entry "StorageBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.Items;
using FaroALaDeriva.Storage;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StorageBuilder
{
    const string StorageDir = "Assets/_Game/Data/Storage";
    const string ConfigPath = StorageDir + "/StorageConfig.asset";
    const string ItemDatabasePath = "Assets/_Game/Data/Items/ItemDatabase.asset";
    const string ArtDir = "Assets/_Game/Art/Lighthouse/Placeholder";
    const string PrefabDir = "Assets/_Game/Prefabs/Lighthouse";
    const string PrefabPath = PrefabDir + "/CofreCompartido.prefab";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string ShaderSourceMaterial = "Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P1_Rojo.mat";

    const string FaroName = "Faro_Placeholder";
    const string FloorName = "Piso1_Base";
    const string ChestName = "CofreCompartido";
    const string ChestDisplayName = "Cofre compartido";

    // Colores de style.md (sRGB). Sin amarillo (reservado a la luz): el latón va por debajo del 50 % de saturación.
    const string DarkWoodHex = "#5A3B26"; // cuerpo (madera media: se distingue de la cubierta #8A5A3B)
    const string BrassHex = "#8F7650";    // cerradura y remaches

    // Baúl (m): largo en X, fondo en Z, alto en Y. Origen en el suelo, centro del baúl; +Z = frente (jugador).
    const float Length = 1.1f, Depth = 0.62f, BodyHeight = 0.5f, LidHeight = 0.18f;
    const float StrapWidth = 0.07f, StrapThickness = 0.02f, CornerSize = 0.06f;
    // Punto de interacción: delante del frente, a la altura de la tapa
    const float InteractHeight = 0.7f, InteractForward = 0.1f;

    // Colocación sobre la cubierta (ver LighthouseBuilder): cara diagonal 315°. Centro a 5,55 m del eje: el fondo
    // queda a ~0,24 m de la barrera invisible (6,1 m) y el frente a ~2,6 m de la torre (2,6 m); los puntos de
    // aparición P2 y P3 quedan a ~3,9 m del centro del cofre.
    const float PlaceAngle = 315f, PlaceRadius = 5.55f, DeckTop = 1.2f;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(StorageDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(ArtDir);

        var config = BuildConfig(log);
        var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (items == null) log.AppendLine("AVISO: falta " + ItemDatabasePath + " (ejecutar ItemsBuilder)");

        var source = AssetDatabase.LoadAssetAtPath<Material>(ShaderSourceMaterial);
        var shader = source != null ? source.shader : Shader.Find("Universal Render Pipeline/Lit");
        LoadOrCreateMaterial("M_Cofre_Madera", shader, DarkWoodHex);
        LoadOrCreateMaterial("M_Cofre_Laton", shader, BrassHex);
        AssetDatabase.SaveAssets();

        BuildPrefab(config, items, log);
        AssetDatabase.SaveAssets();
        PlaceInMar(log);

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    static StorageConfig BuildConfig(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.LoadAssetAtPath<StorageConfig>(ConfigPath);
        if (config != null) return config; // conserva el tuning
        config = ScriptableObject.CreateInstance<StorageConfig>();
        AssetDatabase.CreateAsset(config, ConfigPath);
        log.AppendLine("StorageConfig creado");
        return config;
    }

    // ---------- Prefab del cofre ----------

    static void BuildPrefab(StorageConfig config, ItemDatabase items, System.Text.StringBuilder log)
    {
        var body = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Cofre_Madera.mat");
        var planks = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Faro_Madera.mat");
        var iron = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Mesa_Hierro.mat");
        var brass = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "/M_Cofre_Laton.mat");
        if (planks == null) log.AppendLine("AVISO: falta M_Faro_Madera (ejecutar LighthouseBuilder)");
        if (iron == null) log.AppendLine("AVISO: falta M_Mesa_Hierro (ejecutar CraftingBuilder)");

        var root = new GameObject(ChestName);
        try
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Cuerpo: caja de madera con un zócalo de tabla algo más ancho
            Box("Cuerpo", visual, new Vector3(0f, BodyHeight * 0.5f, 0f), new Vector3(Length, BodyHeight, Depth), body);
            Box("Zocalo", visual, new Vector3(0f, 0.04f, 0f), new Vector3(Length + 0.03f, 0.08f, Depth + 0.03f), planks);
            Box("Moldura", visual, new Vector3(0f, BodyHeight - 0.03f, 0f), new Vector3(Length + 0.02f, 0.06f, Depth + 0.02f), planks);

            // Esquineras de hierro
            var cx = Length * 0.5f - CornerSize * 0.5f + 0.01f;
            var cz = Depth * 0.5f - CornerSize * 0.5f + 0.01f;
            var c = 0;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Box($"Esquinera_{c++}", visual, new Vector3(sx * cx, BodyHeight * 0.5f, sz * cz),
                        new Vector3(CornerSize, BodyHeight, CornerSize), iron);

            // Flejes verticales del cuerpo (delante y detrás)
            foreach (var sx in new[] { -1f, 1f })
            {
                var x = sx * Length * 0.28f;
                Box($"Fleje_Frente_{(sx < 0 ? "I" : "D")}", visual, new Vector3(x, BodyHeight * 0.5f, Depth * 0.5f + StrapThickness * 0.5f),
                    new Vector3(StrapWidth, BodyHeight, StrapThickness), iron);
                Box($"Fleje_Fondo_{(sx < 0 ? "I" : "D")}", visual, new Vector3(x, BodyHeight * 0.5f, -Depth * 0.5f - StrapThickness * 0.5f),
                    new Vector3(StrapWidth, BodyHeight, StrapThickness), iron);
            }
            // Pasador de la cerradura en el cuerpo
            Box("Pasador", visual, new Vector3(0f, BodyHeight - 0.07f, Depth * 0.5f + 0.015f), new Vector3(0.08f, 0.1f, 0.03f), brass);
            // Asas laterales
            foreach (var sx in new[] { -1f, 1f })
                Box($"Asa_{(sx < 0 ? "I" : "D")}", visual, new Vector3(sx * (Length * 0.5f + 0.025f), BodyHeight * 0.62f, 0f),
                    new Vector3(0.03f, 0.04f, 0.2f), iron);

            // Tapa con bisagra en el canto trasero superior: SharedChest gira "Tapa" en -X para abrirla
            var lid = new GameObject("Tapa").transform;
            lid.SetParent(visual, false);
            lid.localPosition = new Vector3(0f, BodyHeight, -Depth * 0.5f);
            var lidCenter = new Vector3(0f, LidHeight * 0.5f, Depth * 0.5f);
            Box("Tapa_Tablas", lid, lidCenter, new Vector3(Length + 0.04f, LidHeight, Depth + 0.04f), planks);
            Box("Tapa_Remate", lid, new Vector3(0f, LidHeight + 0.02f, Depth * 0.5f), new Vector3(Length - 0.1f, 0.04f, Depth - 0.12f), body);
            foreach (var sx in new[] { -1f, 1f })
            {
                var x = sx * Length * 0.28f;
                // Fleje que abraza la tapa (encima y delante)
                Box($"Tapa_Fleje_{(sx < 0 ? "I" : "D")}", lid, new Vector3(x, LidHeight + 0.045f, Depth * 0.5f),
                    new Vector3(StrapWidth, StrapThickness, Depth + 0.08f), iron);
                Box($"Tapa_FlejeFrente_{(sx < 0 ? "I" : "D")}", lid, new Vector3(x, LidHeight * 0.5f, Depth + 0.03f),
                    new Vector3(StrapWidth, LidHeight + 0.02f, StrapThickness), iron);
                // Bisagras
                Box($"Bisagra_{(sx < 0 ? "I" : "D")}", lid, new Vector3(sx * Length * 0.36f, 0.01f, -0.03f),
                    new Vector3(0.12f, 0.05f, 0.04f), iron);
            }
            // Cerradura de latón en el frente de la tapa
            Box("Cerradura", lid, new Vector3(0f, LidHeight * 0.35f, Depth + 0.035f), new Vector3(0.14f, 0.15f, 0.03f), brass);

            // Un solo collider sólido para todo el baúl (la tapa abierta es solo visual)
            var box = root.AddComponent<BoxCollider>();
            var totalHeight = BodyHeight + LidHeight;
            box.center = new Vector3(0f, totalHeight * 0.5f, 0f);
            box.size = new Vector3(Length + 0.04f, totalHeight, Depth + 0.04f);

            var point = new GameObject("PuntoInteraccion").transform;
            point.SetParent(root.transform, false);
            point.localPosition = new Vector3(0f, InteractHeight, Depth * 0.5f + InteractForward);

            var chest = root.AddComponent<SharedChest>();
            chest.EditorSetup(config, items, 1, ChestDisplayName, point, lid);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine($"{PrefabPath} guardado ({Length}x{Depth}x{totalHeight} m)");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = size;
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
            log.AppendLine("ERROR: falta " + FaroName + " en Mar (ejecutar LighthouseBuilder, CraftingBuilder y después este)");
            return;
        }
        foreach (var old in faro.GetComponentsInChildren<SharedChest>(true))
        {
            log.AppendLine("Cofre anterior borrado: " + old.name);
            Object.DestroyImmediate(old.gameObject);
        }
        var floor = faro.transform.Find(FloorName);
        if (floor == null)
        {
            log.AppendLine("AVISO: falta " + FloorName + "; el cofre va directamente bajo " + FaroName);
            floor = faro.transform;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = ChestName;
        instance.transform.SetParent(floor, false);
        var outward = Quaternion.Euler(0f, PlaceAngle, 0f);
        instance.transform.localPosition = outward * Vector3.forward * PlaceRadius + Vector3.up * DeckTop;
        // +Z del cofre (frente) hacia la torre
        instance.transform.localRotation = Quaternion.Euler(0f, PlaceAngle + 180f, 0f);
        var p = instance.transform.localPosition;
        log.AppendLine($"{ChestName} en {FaroName}/{floor.name} local ({p.x:F2},{p.y:F2},{p.z:F2}), yaw {PlaceAngle + 180f - 360f:F0}°");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");

        // El estado [Networked] del cofre debe estar en el NetworkObject del faro (se hornea al guardar la escena)
        var networkObject = faro.GetComponent<NetworkObject>();
        var baked = networkObject != null && networkObject.NetworkedBehaviours != null
                    && networkObject.NetworkedBehaviours.Any(b => b is SharedChest);
        log.AppendLine(baked ? "SharedChest horneado en el NetworkObject de " + FaroName
                             : "AVISO: SharedChest no aparece en NetworkObject.NetworkedBehaviours de " + FaroName);
    }

    // ---------- Utilidades ----------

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

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
