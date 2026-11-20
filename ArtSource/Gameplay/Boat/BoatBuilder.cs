// Faro a la Deriva - F3-10. Constructor del bote de remos (placeholder de primitivas) y de su amarre en el faro.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Boat/BoatConfig.asset (se conserva si existe; si no tiene coste, pone 10 Madera)
//   Assets/_Game/Art/Boat/Placeholder/M_Bote_*.mat (madera, madera oscura y acento naranja de style.md 1.1)
//   Assets/_Game/Prefabs/Boat/BoteRemos.prefab (NetworkObject + Rigidbody cinemático + cápsula del casco en la capa
//     Ignore Raycast + RowBoat + RowBoatVisual). Casco, bancos y remos de primitivas, sin colliders. Puntos
//     Asiento_Remero y Asiento_Pasajero (pies del jugador, eje Z = hacia dónde mira) para el modelo de @personajes.
//   Assets/_Game/Prefabs/Player/Player.prefab: añade PlayerBoatPassenger si falta (PlayerBuilder rehace el prefab
//     entero: después de PlayerBuilder, volver a ejecutar este).
//   Assets/_Game/Scenes/Mar.unity: añade BoatDock a Faro_Placeholder (raíz, en su NetworkObject de escena) con los
//     hijos Amarre_Bote (en el agua junto a la cara +X del casco) y Amarre_Bote_Cubierta (punto de E en la cubierta).
//   Reconstruye la tabla de prefabs de Fusion (Tools > Fusion > Rebuild Prefab Table).
// Orden: después de LighthouseBuilder -> CraftingBuilder -> StorageBuilder -> LighthouseStateBuilder -> LampBuilder ->
// BeamBuilder -> DefeatBuilder, y después de PlayerBuilder.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Boat/BoatBuilder.cs" --entry "BoatBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FaroALaDeriva.Boat;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Items;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BoatBuilder
{
    const string DataDir = "Assets/_Game/Data/Boat";
    const string ConfigPath = DataDir + "/BoatConfig.asset";
    const string ArtDir = "Assets/_Game/Art/Boat/Placeholder";
    const string PrefabDir = "Assets/_Game/Prefabs/Boat";
    const string PrefabPath = PrefabDir + "/BoteRemos.prefab";
    const string PlayerPrefabPath = "Assets/_Game/Prefabs/Player/Player.prefab";
    const string WoodItemPath = "Assets/_Game/Data/Items/Madera.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string FaroName = "Faro_Placeholder";
    const string MooringName = "Amarre_Bote";
    const string DockInteractName = "Amarre_Bote_Cubierta";
    // Mismo shader que el faro y los guardafaros (URP)
    const string ShaderSourceMaterial = "Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P1_Rojo.mat";

    // Colores de style.md 1.1 (Madera: "faro, botes, muelles"; acento cálido). La madera oscura es la misma Madera
    // más apagada para los bancos y la borda.
    const string WoodHex = "#8A5A3B";
    const string DarkWoodHex = "#6B4630";
    const string AccentHex = "#E8743B";

    const int IgnoreRaycastLayer = 2;
    const int DefaultCostWood = 10;

    // Amarre: cara +X del casco del faro (apotema 6,5 m), lejos de la puerta (-Z) y de la rampa (135°).
    const float DeckApothem = 6.5f, DeckTop = 1.2f;
    const float MooringGap = 0.35f; // entre el casco del faro y la cápsula del bote
    const float DockInteractInset = 1.0f, ChestHeight = 1.0f;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        EnsureFolder(ArtDir);
        EnsureFolder(PrefabDir);

        // ---------- Datos ----------
        var config = AssetDatabase.LoadAssetAtPath<BoatConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<BoatConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("BoatConfig creado");
        }
        else
        {
            log.AppendLine("BoatConfig conservado");
        }
        if (config.buildCost == null || config.buildCost.Count == 0)
        {
            var woodItem = AssetDatabase.LoadAssetAtPath<ItemData>(WoodItemPath);
            config.buildCost = new List<RecipeIngredient>();
            if (woodItem != null) config.buildCost.Add(new RecipeIngredient(woodItem, DefaultCostWood));
            EditorUtility.SetDirty(config);
            log.AppendLine(woodItem != null ? $"coste del bote: {DefaultCostWood} Madera" : "AVISO: falta Madera.asset (coste vacío)");
        }
        AssetDatabase.SaveAssets();

        // ---------- Materiales ----------
        var source = AssetDatabase.LoadAssetAtPath<Material>(ShaderSourceMaterial);
        var shader = source != null ? source.shader : Shader.Find("Universal Render Pipeline/Lit");
        var wood = LoadOrCreateMaterial("M_Bote_Madera", shader, WoodHex);
        var darkWood = LoadOrCreateMaterial("M_Bote_MaderaOscura", shader, DarkWoodHex);
        var accent = LoadOrCreateMaterial("M_Bote_Acento", shader, AccentHex);
        AssetDatabase.SaveAssets();

        // ---------- Prefab del bote ----------
        var boatPrefab = BuildBoatPrefab(config, wood, darkWood, accent, log);

        // ---------- Jugador ----------
        var playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            if (playerRoot.GetComponent<PlayerBoatPassenger>() == null)
            {
                playerRoot.AddComponent<PlayerBoatPassenger>();
                PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
                log.AppendLine("PlayerBoatPassenger añadido a Player.prefab");
            }
            else
            {
                log.AppendLine("Player.prefab ya tenía PlayerBoatPassenger");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        // ---------- Amarre en el faro ----------
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        var faro = scene.GetRootGameObjects().FirstOrDefault(r => r.name == FaroName);
        if (faro == null || faro.GetComponent<LighthouseFloat>() == null)
        {
            log.AppendLine("ERROR: falta " + FaroName + " con LighthouseFloat en Mar (ejecutar LighthouseBuilder antes)");
        }
        else
        {
            var faroT = faro.transform;
            // Bote atado paralelo a la cara +X, proa hacia +Z; el pivote del bote está en la línea de flotación.
            var mooring = EnsureChild(faroT, MooringName);
            mooring.localPosition = new Vector3(DeckApothem + config.hullRadius + MooringGap, 0f, 0f);
            mooring.localRotation = Quaternion.identity;
            var dockPoint = EnsureChild(faroT, DockInteractName);
            dockPoint.localPosition = new Vector3(DeckApothem - DockInteractInset, DeckTop + ChestHeight, 0f);
            dockPoint.localRotation = Quaternion.Euler(0f, 90f, 0f);

            var dock = faro.GetComponent<BoatDock>();
            if (dock == null)
            {
                dock = faro.AddComponent<BoatDock>();
                log.AppendLine("BoatDock añadido a " + FaroName);
            }
            dock.EditorSetup(config, boatPrefab, mooring, dockPoint);
            EditorUtility.SetDirty(dock);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"Mar.unity guardada (amarre en {mooring.localPosition}, punto de E en {dockPoint.localPosition})");

            var networkObject = faro.GetComponent<NetworkObject>();
            var baked = networkObject != null && networkObject.NetworkedBehaviours != null
                        && networkObject.NetworkedBehaviours.Any(b => b is BoatDock);
            log.AppendLine(baked
                ? "BoatDock horneado en el NetworkObject de " + FaroName
                : "AVISO: BoatDock no aparece en NetworkObject.NetworkedBehaviours de " + FaroName);
        }

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");

        // Prefab de red nuevo: Fusion debe conocerlo para Runner.Spawn.
        var rebuilt = EditorApplication.ExecuteMenuItem("Tools/Fusion/Rebuild Prefab Table");
        log.AppendLine(rebuilt ? "tabla de prefabs de Fusion reconstruida" : "AVISO: no se pudo ejecutar Tools/Fusion/Rebuild Prefab Table");
        return log.ToString();
    }

    // ---------- Bote ----------

    static NetworkObject BuildBoatPrefab(BoatConfig config, Material wood, Material darkWood, Material accent,
                                         System.Text.StringBuilder log)
    {
        var root = new GameObject("BoteRemos");
        try
        {
            root.layer = IgnoreRaycastLayer; // la cámara y los rayos por defecto no chocan con el casco
            root.AddComponent<NetworkObject>();
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;

            var hull = root.AddComponent<CapsuleCollider>();
            hull.direction = 2; // Z
            hull.radius = config.hullRadius;
            hull.height = config.hullHalfLength * 2f;
            hull.center = new Vector3(0f, config.hullCenterHeight, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Casco: fondo, costados abiertos hacia fuera, espejo de popa y proa en punta.
            Box(visual, "Fondo", new Vector3(0f, -0.15f, 0f), new Vector3(1.1f, 0.12f, 2.6f), Vector3.zero, wood);
            Box(visual, "Costado_Babor", new Vector3(-0.6f, 0.1f, -0.1f), new Vector3(0.1f, 0.55f, 2.8f), new Vector3(0f, 0f, -10f), wood);
            Box(visual, "Costado_Estribor", new Vector3(0.6f, 0.1f, -0.1f), new Vector3(0.1f, 0.55f, 2.8f), new Vector3(0f, 0f, 10f), wood);
            Box(visual, "Popa", new Vector3(0f, 0.1f, -1.5f), new Vector3(1.32f, 0.55f, 0.1f), Vector3.zero, wood);
            Box(visual, "Proa_Babor", new Vector3(-0.3f, 0.1f, 1.55f), new Vector3(0.1f, 0.55f, 0.85f), new Vector3(0f, 38f, -8f), wood);
            Box(visual, "Proa_Estribor", new Vector3(0.3f, 0.1f, 1.55f), new Vector3(0.1f, 0.55f, 0.85f), new Vector3(0f, -38f, 8f), wood);
            Box(visual, "Fondo_Proa", new Vector3(0f, -0.13f, 1.45f), new Vector3(0.6f, 0.1f, 0.6f), new Vector3(0f, 45f, 0f), wood);
            // Borda con franja de acento (se ve desde la cubierta del faro y de noche entre la niebla).
            Box(visual, "Borda_Babor", new Vector3(-0.66f, 0.39f, -0.1f), new Vector3(0.14f, 0.06f, 2.8f), Vector3.zero, accent);
            Box(visual, "Borda_Estribor", new Vector3(0.66f, 0.39f, -0.1f), new Vector3(0.14f, 0.06f, 2.8f), Vector3.zero, accent);
            Box(visual, "Borda_Popa", new Vector3(0f, 0.39f, -1.5f), new Vector3(1.4f, 0.06f, 0.14f), Vector3.zero, accent);
            // Bancos
            Box(visual, "Banco_Remero", new Vector3(0f, 0.12f, -0.45f), new Vector3(1.15f, 0.06f, 0.32f), Vector3.zero, darkWood);
            Box(visual, "Banco_Pasajero", new Vector3(0f, 0.12f, 0.85f), new Vector3(0.95f, 0.06f, 0.32f), Vector3.zero, darkWood);
            Box(visual, "Banco_Popa", new Vector3(0f, 0.12f, -1.25f), new Vector3(1.2f, 0.06f, 0.4f), Vector3.zero, darkWood);

            // Remos: pivote en la chumacera (gira en Y local al remar) y pala hacia fuera.
            var leftOar = Oar(visual, "Remo_Babor", -1f, darkWood, wood);
            var rightOar = Oar(visual, "Remo_Estribor", 1f, darkWood, wood);

            // Asientos: pies del jugador sobre el fondo, mirando a proa. El modelo final (sentado) es de @personajes.
            var rowerSeat = Point(root.transform, "Asiento_Remero", new Vector3(0f, -0.09f, -0.45f));
            var passengerSeat = Point(root.transform, "Asiento_Pasajero", new Vector3(0f, -0.09f, 0.85f));

            var boat = root.AddComponent<RowBoat>();
            boat.EditorSetup(config, rowerSeat, passengerSeat, hull);
            var boatVisual = root.AddComponent<RowBoatVisual>();
            boatVisual.EditorSetup(leftOar, rightOar);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("BoteRemos.prefab guardado");
            return prefab != null ? prefab.GetComponent<NetworkObject>() : null;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static Transform Oar(Transform parent, string name, float side, Material shaftMat, Material bladeMat)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = new Vector3(0.68f * side, 0.42f, -0.45f);
        // La caña sale hacia fuera y hacia abajo hasta el agua.
        var shaft = Primitive(PrimitiveType.Cylinder, pivot, "Cana", shaftMat);
        shaft.localScale = new Vector3(0.05f, 0.85f, 0.05f);
        shaft.localRotation = Quaternion.Euler(0f, 0f, side > 0f ? 65f : -65f);
        shaft.localPosition = new Vector3(0.75f * side, -0.35f, 0f);
        var blade = Primitive(PrimitiveType.Cube, pivot, "Pala", bladeMat);
        blade.localScale = new Vector3(0.45f, 0.03f, 0.16f);
        blade.localRotation = Quaternion.Euler(0f, 0f, side > 0f ? -25f : 25f);
        blade.localPosition = new Vector3(1.55f * side, -0.72f, 0f);
        return pivot;
    }

    static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale, Vector3 euler, Material mat)
    {
        var t = Primitive(PrimitiveType.Cube, parent, name, mat);
        t.localPosition = position;
        t.localScale = scale;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    static Transform Primitive(PrimitiveType type, Transform parent, string name, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go.transform;
    }

    static Transform Point(Transform parent, string name, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        t.localRotation = Quaternion.identity;
        return t;
    }

    static Transform EnsureChild(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
        }
        return child;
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

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
