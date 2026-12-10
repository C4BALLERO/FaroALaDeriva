using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    public enum NoticeKind : byte
    {
        Neutral = 0,
        Good = 1,
        Bad = 2
    }

    // Avisos breves (abajo a la derecha): se apilan hacia arriba y se desvanecen. Locales del jugador.
    public class HudNotices
    {
        private const float FadeSeconds = 0.4f;

        private struct Entry
        {
            public Label Label;
            public float HideAt;
            public bool Fading;
        }

        private readonly VisualElement _container;
        private readonly HudConfig _config;
        private readonly List<Entry> _entries = new List<Entry>();

        public HudNotices(VisualElement root, HudConfig config)
        {
            _container = root.Q("notices");
            _config = config;
        }

        public int Count => _entries.Count;

        public void Push(string text, NoticeKind kind, Sprite icon = null)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            // El mismo aviso seguido (p. ej. "+1 Madera" golpe a golpe) solo se renueva.
            if (_entries.Count > 0)
            {
                var last = _entries[_entries.Count - 1];
                if (!last.Fading && last.Label.text == text)
                {
                    last.HideAt = Time.unscaledTime + _config.noticeSeconds;
                    _entries[_entries.Count - 1] = last;
                    return;
                }
            }
            while (_entries.Count >= _config.maxNotices)
            {
                _entries[0].Label.RemoveFromHierarchy();
                _entries.RemoveAt(0);
            }
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("notice");
            label.AddToClassList("outlined");
            if (icon != null)
            {
                label.AddToClassList("notice--item");
                var picture = new Image { sprite = icon, pickingMode = PickingMode.Ignore };
                picture.AddToClassList("notice-item-icon");
                label.Add(picture);
            }
            if (kind == NoticeKind.Good)
            {
                label.AddToClassList("notice--good");
            }
            else if (kind == NoticeKind.Bad)
            {
                label.AddToClassList("notice--bad");
            }
            _container.Add(label);
            _entries.Add(new Entry { Label = label, HideAt = Time.unscaledTime + _config.noticeSeconds });
        }

        public void Clear()
        {
            foreach (var entry in _entries)
            {
                entry.Label.RemoveFromHierarchy();
            }
            _entries.Clear();
        }

        public void Tick()
        {
            var now = Time.unscaledTime;
            for (var i = _entries.Count - 1; i >= 0; i--)
            {
                var entry = _entries[i];
                if (!entry.Fading && now >= entry.HideAt)
                {
                    entry.Fading = true;
                    entry.HideAt = now + FadeSeconds;
                    entry.Label.AddToClassList("notice--hidden");
                    _entries[i] = entry;
                }
                else if (entry.Fading && now >= entry.HideAt)
                {
                    entry.Label.RemoveFromHierarchy();
                    _entries.RemoveAt(i);
                }
            }
        }

        // Para pruebas: textos visibles ahora, del más antiguo al más nuevo.
        public string Describe()
        {
            var parts = new List<string>();
            foreach (var entry in _entries)
            {
                parts.Add(entry.Label.text + (entry.Fading ? " (saliendo)" : string.Empty));
            }
            return string.Join(" | ", parts);
        }
    }
}
