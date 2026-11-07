using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Items
{
    // Catálogo de todos los items del juego. Resuelve id -> ItemData en O(1) (diccionario construido al primer uso).
    // Acceso: lo referencia NetworkSessionSettings.itemDatabase (asset cargado por NetworkLauncher en Bootstrap):
    //   NetworkLauncher.Instance.Settings.itemDatabase
    // o un [SerializeField] ItemDatabase propio en el componente que lo necesite (lo asigna su builder).
    // Sin Resources.Load.
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Faro a la Deriva/Items/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [Tooltip("Todos los items. Ids únicos y distintos de 0 (ver ItemData.Id).")]
        [SerializeField] private List<ItemData> items = new List<ItemData>();

        private Dictionary<ushort, ItemData> _byId;

        public IReadOnlyList<ItemData> Items => items;
        public int Count => items.Count;

        // Item por id. false si es 0 (vacío) o no existe.
        public bool TryGet(ushort id, out ItemData item)
        {
            item = null;
            if (id == ItemStack.EmptyId)
            {
                return false;
            }
            EnsureLookup();
            return _byId.TryGetValue(id, out item);
        }

        // Item por id, o null.
        public ItemData Get(ushort id) => TryGet(id, out var item) ? item : null;

        public bool Contains(ushort id) => TryGet(id, out _);

        // Pila máxima del item (0 si el id no existe: no se puede guardar).
        public int GetMaxStack(ushort id) => TryGet(id, out var item) ? item.MaxStack : 0;

        private void EnsureLookup()
        {
            if (_byId != null)
            {
                return;
            }
            _byId = new Dictionary<ushort, ItemData>(items.Count);
            foreach (var item in items)
            {
                // Nulos, id 0 y duplicados los avisa Validate(); aquí gana el primero.
                if (item != null && item.Id != ItemStack.EmptyId && !_byId.ContainsKey(item.Id))
                {
                    _byId.Add(item.Id, item);
                }
            }
        }

        private void OnEnable() => _byId = null;

        // Errores de configuración (huecos vacíos, id 0, ids duplicados). Lista vacía = correcto.
        public List<string> Validate()
        {
            var errors = new List<string>();
            var seen = new Dictionary<ushort, ItemData>();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null)
                {
                    errors.Add($"Hueco {i} vacío");
                    continue;
                }
                if (item.Id == ItemStack.EmptyId)
                {
                    errors.Add($"'{item.name}' tiene id 0 (reservado para vacío)");
                    continue;
                }
                if (seen.TryGetValue(item.Id, out var other))
                {
                    if (other != item)
                    {
                        errors.Add($"Id {item.Id} duplicado: '{other.name}' y '{item.name}'");
                    }
                    else
                    {
                        errors.Add($"'{item.name}' está dos veces en la lista");
                    }
                    continue;
                }
                seen.Add(item.Id, item);
            }
            return errors;
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Items/ItemsBuilder.cs).
        public void EditorSetItems(IEnumerable<ItemData> newItems)
        {
            items = new List<ItemData>(newItems);
            _byId = null;
        }

        private void OnValidate()
        {
            _byId = null;
            foreach (var error in Validate())
            {
                Debug.LogWarning($"[Items] ItemDatabase '{name}': {error}", this);
            }
        }
#endif
    }
}
