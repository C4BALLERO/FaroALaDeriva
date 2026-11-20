// Faro a la Deriva - F2-07. Datos de las herramientas de recolección (nivel madera).
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Tools/HachaMadera_Tool.asset, PicoMadera_Tool.asset y RedMadera_Tool.asset (ToolData)
//   Assets/_Game/Data/Gathering/GatheringConfig.asset: lista de herramientas y herramientas iniciales
//   (lo crea si falta; el resto de su tuning se conserva).
// Si un ToolData ya existe solo se fuerzan item, tipo, nivel y prefab visual; attackSpeed y el ajuste de la mano
// se conservan (tuning en el Inspector). En GatheringConfig solo se fuerzan tools y starterTools.
// Necesita los items 100–102 (ItemsBuilder) y los prefabs de Assets/_Game/Prefabs/Tools (ToolsVisualBuilder).
// El prefab del jugador (PlayerTools, PlayerWeaponVisual) lo monta PlayerBuilder.
// Orden: ItemsBuilder -> ToolsVisualBuilder -> CombatBuilder -> este -> PlayerBuilder.
// F3-12: nivel metal (110–112) con bonusPerHit y hitCooldownMultiplier (se fuerzan en cada ejecución: son datos de
// diseño del nivel, tabla en docs/design/Pisos del faro.md). Cristal (120–122): añadir aquí sus Defs en la Zona 3.
// No toca escenas. Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Gathering/ToolsBuilder.cs" --entry "ToolsBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 120

using System.IO;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Items;
using UnityEditor;
using UnityEngine;

public static class ToolsBuilder
{
    const string ToolsDir = "Assets/_Game/Data/Tools";
    const string GatheringDir = "Assets/_Game/Data/Gathering";
    const string ConfigPath = GatheringDir + "/GatheringConfig.asset";
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string PrefabDir = "Assets/_Game/Prefabs/Tools";

    struct ToolDef
    {
        public string Asset, Item, Prefab;
        public ToolType Type;
        public int Tier;
        public float AttackSpeed;
        public int BonusPerHit;
        public float CooldownMultiplier;
    }

    // Nivel madera (docs/design/Nodos de recursos.md). El orden es el de las ranuras iniciales (teclas 2, 3 y 4).
    static readonly ToolDef[] Defs =
    {
        new ToolDef { Asset = "HachaMadera_Tool", Item = "HachaMadera", Prefab = "Hacha_Visual", Type = ToolType.Axe, Tier = 1, AttackSpeed = 1f, BonusPerHit = 0, CooldownMultiplier = 1f },
        new ToolDef { Asset = "PicoMadera_Tool", Item = "PicoMadera", Prefab = "Pico_Visual", Type = ToolType.Pickaxe, Tier = 1, AttackSpeed = 1f, BonusPerHit = 0, CooldownMultiplier = 1f },
        new ToolDef { Asset = "RedMadera_Tool", Item = "RedMadera", Prefab = "Red_Visual", Type = ToolType.Net, Tier = 1, AttackSpeed = 1f, BonusPerHit = 0, CooldownMultiplier = 1f },
        // F3-12: nivel metal (Taller, piso 2). +1 por golpe y 20 % más rápido. Visual: el de madera (placeholder @personajes).
        new ToolDef { Asset = "HachaMetal_Tool", Item = "HachaMetal", Prefab = "Hacha_Visual", Type = ToolType.Axe, Tier = 2, AttackSpeed = 1.25f, BonusPerHit = 1, CooldownMultiplier = 0.8f },
        new ToolDef { Asset = "PicoMetal_Tool", Item = "PicoMetal", Prefab = "Pico_Visual", Type = ToolType.Pickaxe, Tier = 2, AttackSpeed = 1.25f, BonusPerHit = 1, CooldownMultiplier = 0.8f },
        new ToolDef { Asset = "RedMetal_Tool", Item = "RedMetal", Prefab = "Red_Visual", Type = ToolType.Net, Tier = 2, AttackSpeed = 1.25f, BonusPerHit = 1, CooldownMultiplier = 0.8f },
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        EnsureFolder(ToolsDir);
        EnsureFolder(GatheringDir);

        var tools = new ToolData[Defs.Length];
        for (var i = 0; i < Defs.Length; i++)
        {
            tools[i] = BuildTool(Defs[i], log);
        }

        var config = AssetDatabase.LoadAssetAtPath<GatheringConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GatheringConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("GatheringConfig creado");
        }
        config.tools = tools;
        // Iniciales (provisionales): solo las de nivel madera
        config.starterTools = System.Array.FindAll(tools, t => t != null && t.tier == ToolData.MinTier);
        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        log.AppendLine($"GatheringConfig: {tools.Length} herramientas, iniciales={config.giveStarterTools} " +
                       $"desde la ranura {config.starterToolsFirstSlot}");
        return log.ToString();
    }

    static ToolData BuildTool(ToolDef def, System.Text.StringBuilder log)
    {
        var path = $"{ToolsDir}/{def.Asset}.asset";
        var tool = AssetDatabase.LoadAssetAtPath<ToolData>(path);
        if (tool == null)
        {
            tool = ScriptableObject.CreateInstance<ToolData>();
            tool.attackSpeed = def.AttackSpeed;
            // Antes de CreateAsset: así OnValidate no ve el tipo None ni el item vacío
            Apply(tool, def);
            AssetDatabase.CreateAsset(tool, path);
            log.AppendLine($"{def.Asset} creado");
        }
        else
        {
            Apply(tool, def);
        }
        if (tool.item == null) log.AppendLine($"AVISO: falta {ItemsDir}/{def.Item}.asset (ejecutar ItemsBuilder)");
        else if (tool.item.Category != ItemCategory.Tool) log.AppendLine($"AVISO: {def.Item} no es categoría Tool");
        if (tool.visualPrefab == null) log.AppendLine($"AVISO: falta {PrefabDir}/{def.Prefab}.prefab (ToolsVisualBuilder)");
        EditorUtility.SetDirty(tool);
        log.AppendLine($"{def.Asset}: item {(tool.item != null ? tool.item.Id : 0)}, {tool.toolType}, nivel {tool.tier}, " +
                       $"clip ×{tool.attackSpeed}, +{tool.bonusPerHit}/golpe, cadencia ×{tool.hitCooldownMultiplier}");
        return tool;
    }

    static void Apply(ToolData tool, ToolDef def)
    {
        tool.item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{def.Item}.asset");
        tool.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{def.Prefab}.prefab");
        tool.toolType = def.Type;
        tool.tier = def.Tier;
        tool.bonusPerHit = def.BonusPerHit;
        tool.hitCooldownMultiplier = def.CooldownMultiplier;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
