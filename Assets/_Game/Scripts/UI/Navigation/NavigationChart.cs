using System;
using System.Collections.Generic;
using FaroALaDeriva.Lighthouse;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Carta del mapa del timón (F4-03): islas, faro, anillos de distancia y rumbo, vistos desde arriba con el norte
    // (+Z de mundo) hacia arriba. Islas y faro son elementos (clic, hover y foco del mando más adelante); la cuadrícula,
    // los anillos y las líneas del rumbo se pintan con Painter2D. Solo lee LighthouseNavigation: no cambia nada.
    public class NavigationChart
    {
        private class Marker
        {
            public int Index;
            public NavDestination Data;
            public VisualElement Shape;
            public Label Name;
        }

        private readonly VisualElement _chart;
        private readonly NavigationMapConfig _config;
        private readonly UiTexts _texts;
        private readonly List<Marker> _markers = new List<Marker>();
        private readonly VisualElement _lighthouse;
        private readonly Label _lighthouseLabel;
        private readonly Label _scale;

        private int _signature;
        private bool _interactive;
        private int _selected = LighthouseNavigation.NoDestination;
        private int _course = LighthouseNavigation.NoDestination;

        // Escala actual: centro de la carta (m) y metros de medio lado.
        private Vector2 _center;
        private float _halfExtent = 45f;

        // Lo que pinta generateVisualContent (se rellena en Tick).
        private Vector2 _lighthousePos;
        private bool _hasCourse;
        private Vector2 _courseFrom;
        private Vector2 _courseTo;
        private bool _hasPreview;
        private Vector2 _previewTo;

        public event Action<int> OnIslandClicked;
        public event Action<int> OnIslandDoubleClicked;

        public NavigationChart(VisualElement chart, UiTexts texts, NavigationMapConfig config)
        {
            _chart = chart;
            _texts = texts;
            _config = config;
            _chart.generateVisualContent += Paint;

            _lighthouse = new VisualElement { pickingMode = PickingMode.Ignore, name = "mapLighthouse" };
            _lighthouse.AddToClassList("map-lighthouse");
            _lighthouseLabel = new Label(texts.mapLighthouseLabel) { pickingMode = PickingMode.Ignore };
            _lighthouseLabel.AddToClassList("map-lighthouse-label");
            var compass = new Label(texts.mapNorth) { pickingMode = PickingMode.Ignore };
            compass.AddToClassList("map-compass");
            _scale = new Label { pickingMode = PickingMode.Ignore };
            _scale.AddToClassList("map-scale");
            _chart.Add(_lighthouse);
            _chart.Add(_lighthouseLabel);
            _chart.Add(compass);
            _chart.Add(_scale);
        }

        public int MarkerCount => _markers.Count;
        public float HalfExtent => _halfExtent;

        // Islas en la carta, en el orden en que se dibujan (depuración).
        public IEnumerable<int> MarkerIndices
        {
            get
            {
                foreach (var marker in _markers)
                {
                    yield return marker.Index;
                }
            }
        }

        public void Clear()
        {
            foreach (var marker in _markers)
            {
                marker.Shape.RemoveFromHierarchy();
                marker.Name.RemoveFromHierarchy();
            }
            _markers.Clear();
            _signature = 0;
        }

        // Cada frame con la ventana abierta.
        public void Tick(LighthouseNavigation navigation, int selected, bool interactive)
        {
            if (navigation == null || !navigation.IsReady)
            {
                Clear();
                _hasCourse = false;
                _hasPreview = false;
                _chart.MarkDirtyRepaint();
                return;
            }
            var destinations = navigation.Destinations;
            var signature = Signature(destinations);
            if (signature != _signature)
            {
                Rebuild(destinations);
                _signature = signature;
            }

            // Faro tal como se dibuja en esta instancia (pose de render, no la del tick).
            var p = navigation.transform.position;
            _lighthousePos = new Vector2(p.x, p.z);
            _selected = selected;
            _course = navigation.IsSailing ? navigation.Destination : LighthouseNavigation.NoDestination;
            _hasCourse = navigation.IsSailing && navigation.VoyageDistance > 0.05f;
            _courseFrom = navigation.VoyageFrom;
            _courseTo = navigation.VoyageTo;
            _hasPreview = false;
            if (interactive && selected != _course && navigation.TryGetDestination(selected, out var target))
            {
                _previewTo = AnchorEstimate(navigation, target);
                _hasPreview = true;
            }
            if (interactive != _interactive)
            {
                _interactive = interactive;
                foreach (var marker in _markers)
                {
                    marker.Shape.EnableInClassList("map-island--interactive", interactive);
                }
            }
            UpdateScale(destinations);
            Layout();
            _chart.MarkDirtyRepaint();
        }

        // ---------- Islas ----------

        private void Rebuild(IReadOnlyList<NavDestination> destinations)
        {
            Clear();
            foreach (var d in destinations)
            {
                var marker = new Marker { Index = d.Index, Data = d };
                marker.Shape = new VisualElement { name = $"mapIsland{d.Index}" };
                marker.Shape.AddToClassList("map-island");
                marker.Shape.EnableInClassList("map-island--fixed", d.IsFixed);
                marker.Shape.EnableInClassList("map-island--edge", d.Kind == NavDestinationKind.ZoneEdge);
                marker.Shape.EnableInClassList("map-island--interactive", _interactive);
                marker.Shape.tooltip = d.Name;
                var index = d.Index;
                marker.Shape.RegisterCallback<ClickEvent>(e =>
                {
                    if (e.clickCount >= 2)
                    {
                        OnIslandDoubleClicked?.Invoke(index);
                    }
                    else
                    {
                        OnIslandClicked?.Invoke(index);
                    }
                    e.StopPropagation();
                });
                marker.Name = new Label(d.Name) { pickingMode = PickingMode.Ignore };
                marker.Name.AddToClassList("map-island-name");
                marker.Name.style.translate = new Translate(Length.Percent(-50f), 0f);
                // Debajo del faro y sus etiquetas
                _chart.Insert(0, marker.Name);
                _chart.Insert(0, marker.Shape);
                _markers.Add(marker);
            }
        }

        private static int Signature(IReadOnlyList<NavDestination> destinations)
        {
            unchecked
            {
                var hash = 17 + destinations.Count;
                foreach (var d in destinations)
                {
                    hash = hash * 31 + d.Index;
                    hash = hash * 31 + Mathf.RoundToInt(d.Center.x * 10f);
                    hash = hash * 31 + Mathf.RoundToInt(d.Center.y * 10f);
                }
                return hash == 0 ? 1 : hash;
            }
        }

        // Punto de anclaje directo (igual que LighthouseNavigation.EstimateTrip; el host puede elegir otro lado).
        private static Vector2 AnchorEstimate(LighthouseNavigation navigation, NavDestination d)
        {
            var away = navigation.CurrentPlanar - d.Center;
            var direction = away.sqrMagnitude > 1e-6f ? away.normalized : Vector2.up;
            var margin = navigation.Config != null ? navigation.Config.anchorMargin : 1f;
            return d.Center + direction * (d.ClearRadius + margin);
        }

        // ---------- Escala y colocación ----------

        private void UpdateScale(IReadOnlyList<NavDestination> destinations)
        {
            var min = _lighthousePos;
            var max = _lighthousePos;
            foreach (var d in destinations)
            {
                if (!IsVisible(d))
                {
                    continue;
                }
                min = Vector2.Min(min, d.Center - Vector2.one * d.MaxShore);
                max = Vector2.Max(max, d.Center + Vector2.one * d.MaxShore);
            }
            if (_hasCourse)
            {
                min = Vector2.Min(min, Vector2.Min(_courseFrom, _courseTo));
                max = Vector2.Max(max, Vector2.Max(_courseFrom, _courseTo));
            }
            _center = (min + max) * 0.5f;
            var size = max - min;
            _halfExtent = Mathf.Max(_config.minHalfExtent, Mathf.Max(size.x, size.y) * 0.5f + _config.padding);
        }

        // El borde de la zona (F4-04) se ve siempre: es hacia donde se va.
        private bool IsVisible(NavDestination d) =>
            d.Kind == NavDestinationKind.ZoneEdge || _config.visibleRange <= 0f || (d.Center - _lighthousePos).magnitude - d.MaxShore <= _config.visibleRange;

        private Rect ChartRect => _chart.contentRect;

        private float PixelsPerMeter
        {
            get
            {
                var r = ChartRect;
                var side = Mathf.Min(r.width, r.height);
                return float.IsNaN(side) || side <= 1f ? 0f : side * 0.5f / _halfExtent;
            }
        }

        private Vector2 ToPixels(Vector2 world, float ppm)
        {
            var r = ChartRect;
            return new Vector2(r.width * 0.5f + (world.x - _center.x) * ppm, r.height * 0.5f - (world.y - _center.y) * ppm);
        }

        private void Layout()
        {
            var ppm = PixelsPerMeter;
            if (ppm <= 0f)
            {
                return;
            }
            foreach (var marker in _markers)
            {
                var visible = IsVisible(marker.Data);
                marker.Shape.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                marker.Name.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible)
                {
                    continue;
                }
                var px = ToPixels(marker.Data.Center, ppm);
                var diameter = Mathf.Max(_config.minIslandPixels, marker.Data.MaxShore * 2f * ppm);
                var s = marker.Shape.style;
                s.left = px.x - diameter * 0.5f;
                s.top = px.y - diameter * 0.5f;
                s.width = diameter;
                s.height = diameter;
                s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = diameter * 0.5f;
                var selected = marker.Index == _selected;
                marker.Shape.EnableInClassList("map-island--selected", selected);
                marker.Shape.EnableInClassList("map-island--course", marker.Index == _course);
                marker.Name.EnableInClassList("map-island-name--selected", selected || marker.Index == _course);
                marker.Name.style.left = px.x;
                marker.Name.style.top = px.y + diameter * 0.5f + 4f;
            }
            var lh = ToPixels(_lighthousePos, ppm);
            _lighthouse.style.left = lh.x - 13f;
            _lighthouse.style.top = lh.y - 13f;
            _lighthouseLabel.style.left = lh.x + 16f;
            _lighthouseLabel.style.top = lh.y - 10f;
            _scale.text = UiTexts.Format(_texts.mapScaleFormat, Mathf.RoundToInt(_config.ringSpacing));
        }

        // ---------- Pintado ----------

        private void Paint(MeshGenerationContext context)
        {
            var ppm = PixelsPerMeter;
            if (ppm <= 0f)
            {
                return;
            }
            var painter = context.painter2D;
            var r = ChartRect;

            // Cuadrícula alineada con el mundo
            painter.strokeColor = _config.gridColor;
            painter.lineWidth = 1f;
            var step = _config.gridSpacing;
            var minX = _center.x - _halfExtent * r.width / Mathf.Max(1f, Mathf.Min(r.width, r.height));
            var maxX = _center.x + _halfExtent * r.width / Mathf.Max(1f, Mathf.Min(r.width, r.height));
            var minZ = _center.y - _halfExtent * r.height / Mathf.Max(1f, Mathf.Min(r.width, r.height));
            var maxZ = _center.y + _halfExtent * r.height / Mathf.Max(1f, Mathf.Min(r.width, r.height));
            painter.BeginPath();
            for (var x = Mathf.Ceil(minX / step) * step; x <= maxX; x += step)
            {
                var a = ToPixels(new Vector2(x, minZ), ppm);
                painter.MoveTo(new Vector2(a.x, 0f));
                painter.LineTo(new Vector2(a.x, r.height));
            }
            for (var z = Mathf.Ceil(minZ / step) * step; z <= maxZ; z += step)
            {
                var a = ToPixels(new Vector2(minX, z), ppm);
                painter.MoveTo(new Vector2(0f, a.y));
                painter.LineTo(new Vector2(r.width, a.y));
            }
            painter.Stroke();

            // Anillos de distancia alrededor del faro
            var lh = ToPixels(_lighthousePos, ppm);
            painter.strokeColor = _config.ringColor;
            painter.lineWidth = 1.5f;
            for (var k = 1; k <= _config.ringCount; k++)
            {
                painter.BeginPath();
                painter.Arc(lh, k * _config.ringSpacing * ppm, 0f, 360f);
                painter.Stroke();
            }

            // Barra de escala (abajo a la izquierda, sobre la etiqueta)
            var bar = _config.ringSpacing * ppm;
            painter.strokeColor = _config.courseAheadColor;
            painter.lineWidth = 3f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(16f, r.height - 40f));
            painter.LineTo(new Vector2(16f + bar, r.height - 40f));
            painter.Stroke();

            // Luz del faro (el único amarillo de la carta)
            painter.fillColor = _config.lighthouseGlowColor;
            painter.BeginPath();
            painter.Arc(lh, Mathf.Max(16f, _config.lighthouseRadius * ppm), 0f, 360f);
            painter.Fill();

            // Rumbo: tramo hecho continuo, tramo que falta a trazos, ancla al final
            if (_hasCourse)
            {
                var from = ToPixels(_courseFrom, ppm);
                var to = ToPixels(_courseTo, ppm);
                painter.strokeColor = _config.courseDoneColor;
                painter.lineWidth = _config.courseWidth;
                painter.lineCap = LineCap.Round;
                painter.BeginPath();
                painter.MoveTo(from);
                painter.LineTo(lh);
                painter.Stroke();
                Dashed(painter, lh, to, _config.courseAheadColor, _config.courseWidth * 0.75f);
                AnchorRing(painter, to, _config.courseAheadColor);
            }
            if (_hasPreview)
            {
                var to = ToPixels(_previewTo, ppm);
                Dashed(painter, lh, to, _config.previewColor, _config.previewWidth);
                AnchorRing(painter, to, _config.previewColor);
            }
        }

        private void Dashed(Painter2D painter, Vector2 a, Vector2 b, Color color, float width)
        {
            var length = (b - a).magnitude;
            if (length < 1f)
            {
                return;
            }
            var dir = (b - a) / length;
            var dash = _config.dashLength;
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            for (var t = 0f; t < length; t += dash * 2f)
            {
                painter.MoveTo(a + dir * t);
                painter.LineTo(a + dir * Mathf.Min(length, t + dash));
            }
            painter.Stroke();
        }

        private static void AnchorRing(Painter2D painter, Vector2 at, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = 2.5f;
            painter.BeginPath();
            painter.Arc(at, 7f, 0f, 360f);
            painter.Stroke();
        }
    }
}
