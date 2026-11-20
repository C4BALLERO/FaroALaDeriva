// Faro a la Deriva - F3-07. Datos del combate cuerpo a cuerpo del guardafaros.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Weapons/RemoGarrote_Weapon.asset y Arpon_Weapon.asset (WeaponData)
//   Assets/_Game/Data/Combat/CombatConfig.asset (lista de armas, arma inicial, avisos)
// Si un WeaponData ya existe solo se fuerzan item y prefab visual; daño, alcance, arco, ritmo, etc. se conservan
// (tuning en el Inspector). Igual con CombatConfig: solo se fuerzan la lista de armas y las armas iniciales.
// F3-08: Assets/_Game/Data/Weapons/Linterna_LightWeapon.asset (LightWeaponData: item 152, Aceite de Luz, prefab
//   Linterna_Visual y material M_Linterna_Cono de ArtSource/Weapons/LinternaVisualBuilder.cs) en CombatConfig.lightWeapons
//   y CombatConfig.testFlashlight. Mismo criterio: si existe solo se fuerzan item, combustible, prefab y material.
// F3-12: EspadaFaro_Weapon.asset (item 153). Necesita EspadaFaro_Visual (FloorsBuilder).
// Necesita los items 150, 151, 152 y 153 (ejecutar antes ItemsBuilder). El prefab del jugador (PlayerCombat,
// PlayerWeaponVisual, PlayerCombatDebugView) lo monta PlayerBuilder, que también crea CombatConfig si falta.
// Orden: ItemsBuilder -> ToolsVisualBuilder -> LinternaVisualBuilder -> este -> ... -> PlayerBuilder.
// No toca escenas. Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Combat/CombatBuilder.cs" --entry "CombatBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 120

using System.IO;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Items;
using UnityEditor;
using UnityEngine;

public static class CombatBuilder
{
    const string WeaponsDir = "Assets/_Game/Data/Weapons";
    const string CombatDir = "Assets/_Game/Data/Combat";
    const string ConfigPath = CombatDir + "/CombatConfig.asset";
    const string ItemsDir = "Assets/_Game/Data/Items";
    const string PrefabDir = "Assets/_Game/Prefabs/Weapons";
    const string FlashlightAsset = "Linterna_LightWeapon";
    const string FlashlightItem = "Linterna";
    const string FlashlightPrefab = "Linterna_Visual";
    const string FuelItem = "AceiteDeLuz";
    const string FlashlightConeMaterial = "Assets/_Game/Art/Weapons/Materials/M_Linterna_Cono.mat";

    struct WeaponDef
    {
        public string Asset;
        public string Item;
        public string Prefab;
        public float Damage, Range, Arc, Cooldown, AttackSpeed, Knockback, Stun;
        public int MaxTargets;
    }

    // Valores de partida (docs/design/Combate.md). Chispa Gris: 30 de vida -> remo 3 golpes, arpón 2.
    static readonly WeaponDef[] Defs =
    {
        new WeaponDef
        {
            Asset = "RemoGarrote_Weapon", Item = "RemoGarrote", Prefab = "RemoGarrote_Visual",
            Damage = 12f, Range = 1.8f, Arc = 100f, Cooldown = 0.6f, AttackSpeed = 1.2f,
            Knockback = 4f, Stun = 0f, MaxTargets = 3
        },
        new WeaponDef
        {
            Asset = "Arpon_Weapon", Item = "Arpon", Prefab = "Arpon_Visual",
            Damage = 18f, Range = 2.8f, Arc = 35f, Cooldown = 0.9f, AttackSpeed = 0.8f,
            Knockback = 1.5f, Stun = 0f, MaxTargets = 2
        },
        // F3-12: espada de faro (Taller, Metal de la Zona 2). Chispa Gris (30): 2 golpes, más rápida y ancha que el arpón.
        // Visual placeholder EspadaFaro_Visual (lo crea ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        new WeaponDef
        {
            Asset = "EspadaFaro_Weapon", Item = "EspadaFaro", Prefab = "EspadaFaro_Visual",
            Damage = 20f, Range = 2.2f, Arc = 80f, Cooldown = 0.65f, AttackSpeed = 1.1f,
            Knockback = 2.5f, Stun = 0f, MaxTargets = 3
        },
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        EnsureFolder(WeaponsDir);
        EnsureFolder(CombatDir);

        var weapons = new WeaponData[Defs.Length];
        for (var i = 0; i < Defs.Length; i++)
        {
            weapons[i] = BuildWeapon(Defs[i], log);
        }

        var config = AssetDatabase.LoadAssetAtPath<CombatConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<CombatConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("CombatConfig creado");
        }
        config.weapons = weapons;
        config.starterWeapon = weapons[0];
        config.testHarpoon = weapons[1];
        var flashlight = BuildFlashlight(log);
        config.lightWeapons = new[] { flashlight };
        config.testFlashlight = flashlight;
        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        log.AppendLine($"CombatConfig: {weapons.Length} armas, inicial {config.starterWeapon.name} " +
                       $"(dar={config.giveStarterWeapon}, ranura {config.starterSlot}), arpón de prueba={config.giveTestHarpoon}");
        return log.ToString();
    }

    static WeaponData BuildWeapon(WeaponDef def, System.Text.StringBuilder log)
    {
        var path = $"{WeaponsDir}/{def.Asset}.asset";
        var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (weapon == null)
        {
            weapon = ScriptableObject.CreateInstance<WeaponData>();
            weapon.damage = def.Damage;
            weapon.range = def.Range;
            weapon.arcDegrees = def.Arc;
            weapon.cooldown = def.Cooldown;
            weapon.attackSpeed = def.AttackSpeed;
            weapon.knockbackSpeed = def.Knockback;
            weapon.stunSeconds = def.Stun;
            weapon.maxTargets = def.MaxTargets;
            weapon.beamDamageMultiplier = 2f;
            weapon.gathersByHand = true;
            AssetDatabase.CreateAsset(weapon, path);
            log.AppendLine($"{def.Asset} creado");
        }
        weapon.item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{def.Item}.asset");
        weapon.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{def.Prefab}.prefab");
        if (weapon.item == null) log.AppendLine($"AVISO: falta {ItemsDir}/{def.Item}.asset (ejecutar ItemsBuilder)");
        else if (weapon.item.Category != ItemCategory.Weapon) log.AppendLine($"AVISO: {def.Item} no es categoría Weapon");
        if (weapon.visualPrefab == null) log.AppendLine($"AVISO: falta {PrefabDir}/{def.Prefab}.prefab (WeaponsVisualBuilder)");
        EditorUtility.SetDirty(weapon);
        log.AppendLine($"{def.Asset}: item {(weapon.item != null ? weapon.item.Id : 0)}, daño {weapon.damage}, " +
                       $"alcance {weapon.range} m, arco {weapon.arcDegrees}°, cadencia {weapon.EffectiveCooldown:F2} s, " +
                       $"impacto {weapon.ImpactDelay:F3} s");
        return weapon;
    }

    // Linterna (F3-08). Valores de partida en docs/design/Linterna.md.
    static LightWeaponData BuildFlashlight(System.Text.StringBuilder log)
    {
        var path = $"{WeaponsDir}/{FlashlightAsset}.asset";
        var light = AssetDatabase.LoadAssetAtPath<LightWeaponData>(path);
        if (light == null)
        {
            light = ScriptableObject.CreateInstance<LightWeaponData>();
            light.fuelSeconds = 8f;
            light.range = 7f;
            light.coneAngle = 40f;
            light.originHeight = 1.2f;
            light.maxHeightDifference = 3f;
            light.pulseInterval = 0.2f;
            light.lingerSeconds = 1.5f;
            light.countsAsLight = true;
            ColorUtility.TryParseHtmlString("#FFD34D", out var color);
            light.lightColor = color;
            light.lightIntensity = 3.25f;
            light.visualPitch = 6f;
            light.visualVerticalAngle = 24f;
            light.visualCoreWidth = 0.45f;
            light.fadeSeconds = 0.08f;
            light.attackSpeed = 1f;
            AssetDatabase.CreateAsset(light, path);
            log.AppendLine($"{FlashlightAsset} creado");
        }
        light.item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{FlashlightItem}.asset");
        light.fuelItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{FuelItem}.asset");
        light.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{FlashlightPrefab}.prefab");
        light.coneMaterial = AssetDatabase.LoadAssetAtPath<Material>(FlashlightConeMaterial);
        if (light.item == null) log.AppendLine($"AVISO: falta {ItemsDir}/{FlashlightItem}.asset (ejecutar ItemsBuilder)");
        else if (light.item.Category != ItemCategory.Weapon) log.AppendLine($"AVISO: {FlashlightItem} no es categoría Weapon");
        if (light.fuelItem == null) log.AppendLine($"AVISO: falta {ItemsDir}/{FuelItem}.asset");
        if (light.visualPrefab == null) log.AppendLine($"AVISO: falta {PrefabDir}/{FlashlightPrefab}.prefab (LinternaVisualBuilder)");
        if (light.coneMaterial == null) log.AppendLine($"AVISO: falta {FlashlightConeMaterial} (LinternaVisualBuilder)");
        EditorUtility.SetDirty(light);
        log.AppendLine($"{FlashlightAsset}: item {(light.item != null ? light.item.Id : 0)}, {light.fuelSeconds} s por aceite, " +
                       $"alcance {light.range} m, cono {light.coneAngle}°, aturdido +{light.lingerSeconds} s");
        return light;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
