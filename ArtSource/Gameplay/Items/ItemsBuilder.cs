// Faro a la Deriva - F2-03. Constructor de los datos de items.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/Items/<Nombre>.asset   (un ItemData por recurso del GDD §2)
//   Assets/_Game/Data/Items/ItemDatabase.asset (catálogo id -> ItemData: recursos, herramientas y armas)
//   F3-07: RemoGarrote.asset (150) y Arpon.asset (151), categoría Weapon, pila 1. Sus datos de combate
//          (WeaponData) los crea ArtSource/Gameplay/Combat/CombatBuilder.cs.
//   F3-08: Linterna.asset (152), categoría Weapon, pila 1. Sus datos (LightWeaponData) los crea CombatBuilder.
//   F2-07: HachaMadera.asset (100), PicoMadera.asset (101) y RedMadera.asset (102), categoría Tool, pila 1.
//          Id = 100 + (nivel - 1) * 10 + (tipo - 1): 120–122 cristal quedan reservados.
//   F3-12: HachaMetal (110), PicoMetal (111) y RedMetal (112), categoría Tool; EspadaFaro (153), categoría Weapon.
//          Su tipo y nivel (ToolData) los crea ArtSource/Gameplay/Gathering/ToolsBuilder.cs.
//   Assets/_Game/Data/Network/NetworkSessionSettings.asset: itemDatabase = ItemDatabase (acceso global en runtime).
// Si un item ya existe solo se fuerzan id y categoría; nombre, descripción, pila, color e icono se conservan (tuning).
// Ids fijos (no cambiarlos ni reutilizarlos: los guardan el inventario en red y las partidas guardadas).
// Rangos: 1–99 recursos, 100–149 herramientas, 150–199 armas, 200–299 consumibles. Tabla en docs/design/Items.md.
// No toca escenas. Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Items/ItemsBuilder.cs" --entry "ItemsBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 120

using System.Collections.Generic;
using System.IO;
using FaroALaDeriva.Items;
using FaroALaDeriva.Network;
using UnityEditor;
using UnityEngine;

public static class ItemsBuilder
{
    const string DataDir = "Assets/_Game/Data/Items";
    const string DatabasePath = DataDir + "/ItemDatabase.asset";
    const string SessionSettingsPath = "Assets/_Game/Data/Network/NetworkSessionSettings.asset";

    struct ItemDef
    {
        public ushort Id;
        public string Asset;
        public string Name;
        public string Description;
        public ItemCategory Category;
        public int MaxStack;
        public string Color; // placeholder, paleta de docs/design/style.md

        public ItemDef(ushort id, string asset, string name, string description, string color)
        {
            Id = id;
            Asset = asset;
            Name = name;
            Description = description;
            Category = ItemCategory.Resource;
            MaxStack = ItemData.DefaultResourceStack;
            Color = color;
        }

        public ItemDef(ushort id, string asset, string name, string description, string color,
                       ItemCategory category, int maxStack)
            : this(id, asset, name, description, color)
        {
            Category = category;
            MaxStack = maxStack;
        }
    }

    // GDD §2 Recolección. Amarillo reservado a la luz (style.md): solo el Aceite de Luz lo usa.
    static readonly ItemDef[] Defs =
    {
        new ItemDef(1, "Madera", "Madera",
            "Tablas y ramas de árboles y restos flotantes. Para construir lo básico y los botes.", "#8A5A3B"),
        new ItemDef(2, "Piedra", "Piedra",
            "Roca de las islas. Sostiene los pisos del faro y las trampas.", "#8C8478"),
        new ItemDef(3, "Metal", "Metal",
            "Chatarra de naufragios y ruinas. Para herramientas, armas y engranajes.", "#7D8A96"),
        new ItemDef(4, "Fibra", "Fibra",
            "Plantas y algas para trenzar. Para cuerdas y vendas.", "#4E8A45"),
        new ItemDef(5, "AceiteDeLuz", "Aceite de Luz",
            "Brilla en la oscuridad. Combustible del faro y munición de la linterna.", "#FFC93C"),
        new ItemDef(6, "Cristal", "Cristal",
            "Cristal de las islas de la Zona 3. Para herramientas y armas de nivel alto.", "#9DB8E0"),
        new ItemDef(7, "PerlaDeBruma", "Perla de Bruma",
            "Rara: la sueltan los jefes y los cofres raros. Para mejoras de alto nivel.", "#D9D2E6"),
        // F2-07: herramientas de nivel madera (GDD §2). Id = 100 + (nivel - 1) * 10 + (tipo - 1).
        new ItemDef(100, "HachaMadera", "Hacha de madera",
            "Para talar árboles: saca el doble de madera que a mano.", "#9A6A3C",
            ItemCategory.Tool, 1),
        new ItemDef(101, "PicoMadera", "Pico de madera",
            "Para picar rocas: sin pico no se saca piedra.", "#7A6A5E",
            ItemCategory.Tool, 1),
        new ItemDef(102, "RedMadera", "Red de pesca",
            "Aro de madera con malla de cuerda. Para recoger restos flotantes del agua.", "#C9B48A",
            ItemCategory.Tool, 1),
        // F3-12: herramientas de nivel metal (Taller, piso 2; Metal de la Zona 2).
        new ItemDef(110, "HachaMetal", "Hacha de metal",
            "Hoja de hierro de naufragio. Tala más rápido y saca una madera más por golpe.", "#7A8794",
            ItemCategory.Tool, 1),
        new ItemDef(111, "PicoMetal", "Pico de metal",
            "Punta de hierro. Pica más rápido, saca una piedra más por golpe y rompe la roca que pide nivel metal.", "#66727D",
            ItemCategory.Tool, 1),
        new ItemDef(112, "RedMetal", "Red de metal",
            "Aro de hierro y malla reforzada. Recoge más rápido y saca uno más por golpe.", "#8C99A6",
            ItemCategory.Tool, 1),
        // F3-07: armas cuerpo a cuerpo (GDD §5). Madera clara y hierro de los placeholders de Prefabs/Weapons.
        new ItemDef(150, "RemoGarrote", "Remo-garrote",
            "Un remo reforzado. Golpe corto, ancho y rápido que aparta a los ecos.", "#A0703F",
            ItemCategory.Weapon, 1),
        new ItemDef(151, "Arpon", "Arpón",
            "Lanza de pesca con punta de hierro. Llega lejos y pega fuerte, pero es lenta y estrecha.", "#6E7C88",
            ItemCategory.Weapon, 1),
        // F3-08: arma de luz (GDD §5). Latón del placeholder: el amarillo queda para la luz que proyecta.
        new ItemDef(152, "Linterna", "Linterna",
            "Mantén el clic para proyectar un cono de luz que aturde a los ecos. Gasta Aceite de Luz.", "#8F7650",
            ItemCategory.Weapon, 1),
        // F3-12: arma de metal del Taller (GDD §5: espada de faro).
        new ItemDef(153, "EspadaFaro", "Espada de faro",
            "Hoja de metal forjada en el Taller. Golpe rápido y fuerte, con buen alcance.", "#A9B4BE",
            ItemCategory.Weapon, 1),
    };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        EnsureFolder(DataDir);

        var items = new List<ItemData>();
        foreach (var def in Defs)
        {
            items.Add(BuildItem(def, log));
        }

        var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<ItemDatabase>();
            database.EditorSetItems(items);
            AssetDatabase.CreateAsset(database, DatabasePath);
            log.AppendLine("ItemDatabase creada");
        }
        else
        {
            // F4-09: conserva los items que no son de este builder (trampas de TrapsBuilder)
            foreach (var other in database.Items)
            {
                if (other != null && !items.Contains(other) && !items.Exists(i => i != null && i.Id == other.Id)) items.Add(other);
            }
            database.EditorSetItems(items);
        }
        EditorUtility.SetDirty(database);

        var errors = database.Validate();
        foreach (var error in errors)
        {
            log.AppendLine("ERROR: " + error);
        }

        var settings = AssetDatabase.LoadAssetAtPath<NetworkSessionSettings>(SessionSettingsPath);
        if (settings == null)
        {
            log.AppendLine("AVISO: falta " + SessionSettingsPath + "; itemDatabase sin asignar");
        }
        else
        {
            settings.itemDatabase = database;
            EditorUtility.SetDirty(settings);
        }

        AssetDatabase.SaveAssets();
        log.AppendLine($"ItemDatabase: {database.Count} items, {errors.Count} errores");
        return log.ToString();
    }

    static ItemData BuildItem(ItemDef def, System.Text.StringBuilder log)
    {
        var path = $"{DataDir}/{def.Asset}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            ColorUtility.TryParseHtmlString(def.Color, out var color);
            // Antes de CreateAsset: así OnValidate no ve el id 0
            item.EditorSetup(def.Id, def.Name, def.Description, def.Category, def.MaxStack, color);
            AssetDatabase.CreateAsset(item, path);
            log.AppendLine($"{def.Asset} creado (id {def.Id})");
        }
        else if (item.Id != def.Id || item.Category != def.Category)
        {
            item.EditorSetup(def.Id, item.DisplayName, item.Description, def.Category, item.MaxStack, item.PlaceholderColor);
            log.AppendLine($"{def.Asset}: id/categoría corregidos a {def.Id}/{def.Category}");
        }
        EditorUtility.SetDirty(item);
        return item;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
