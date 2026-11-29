using System;
using System.Collections.Generic;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Player;
using FaroALaDeriva.World.Zones;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Ventana del mapa del timón (F4-03): carta a la izquierda (NavigationChart) y, a la derecha, estado del rumbo,
    // isla elegida, botones Zarpar / Echar el ancla, avisos y lista de islas.
    // Solo el timonel manda: clic = PlayerHelmsman.RequestSelect, doble clic o "Zarpar" = RequestSetCourse,
    // "Echar el ancla" = RequestHalt. El host valida y responde con OnLocalNotice. Los demás la ven en solo lectura.
    public class NavigationMapWindow
    {
        private class Row
        {
            public int Index;
            public VisualElement Root;
            public Label Tag;
            public Label Distance;
            public int ShownMeters = -1;
            public float SortDistance;
        }

        private readonly VisualElement _root;
        private readonly UiTexts _texts;
        private readonly HudConfig _hudConfig;
        private readonly NavigationMapConfig _config;
        private readonly NavigationChart _chart;
        private readonly Label _zone;
        private readonly Label _status;
        private readonly VisualElement _progress;
        private readonly VisualElement _progressFill;
        private readonly Label _progressText;
        private readonly Label _helmsmanLabel;
        private readonly Label _selectedName;
        private readonly Label _selectedKind;
        private readonly Label _selectedTrip;
        private readonly VisualElement _actions;
        private readonly Button _sail;
        private readonly Button _halt;
        private readonly Label _warning;
        private readonly Label _result;
        private readonly ScrollView _list;
        private readonly Label _hint;
        private readonly Label _nextZone;
        private readonly List<Row> _rows = new List<Row>();

        private PlayerHelmsman _helmsman;
        private int _listSignature;
        private float _resultHideAt;
        // Selección pedida y aún no confirmada por el host (se ve al instante; caduca si el host no la acepta).
        private int _pendingSelection = LighthouseNavigation.NoDestination;
        private float _pendingUntil;
        private VisualElement _scrollTo;

        public NavigationMapWindow(VisualElement hudRoot, UiTexts texts, HudConfig hudConfig, NavigationMapConfig config,
                                   Action onClose)
        {
            _root = hudRoot.Q("mapWindow");
            _texts = texts;
            _hudConfig = hudConfig;
            _config = config;
            _root.Q<Label>("mapTitle").text = texts.mapTitle;
            _zone = _root.Q<Label>("mapZone");
            var close = _root.Q<Button>("mapClose");
            close.text = texts.closeButton;
            close.focusable = false;
            close.clicked += onClose;
            _status = _root.Q<Label>("mapStatus");
            _progress = _root.Q("mapProgress");
            _progressFill = _root.Q("mapProgressFill");
            _progressText = _root.Q<Label>("mapProgressText");
            _helmsmanLabel = _root.Q<Label>("mapHelmsman");
            _root.Q<Label>("mapSelectedLabel").text = texts.mapSelectedLabel;
            _selectedName = _root.Q<Label>("mapSelectedName");
            _selectedKind = _root.Q<Label>("mapSelectedKind");
            _selectedTrip = _root.Q<Label>("mapSelectedTrip");
            _actions = _root.Q("mapActions");
            _sail = _root.Q<Button>("mapSail");
            _sail.focusable = false;
            _sail.clicked += () => Sail();
            _halt = _root.Q<Button>("mapHalt");
            _halt.text = texts.mapHaltButton;
            _halt.focusable = false;
            _halt.clicked += () => Halt();
            _warning = _root.Q<Label>("mapWarning");
            _result = _root.Q<Label>("mapResult");
            _root.Q<Label>("mapIslandsLabel").text = texts.mapIslandsLabel;
            _list = _root.Q<ScrollView>("mapIslandList");
            _nextZone = _root.Q<Label>("mapNextZone");
            _nextZone.text = texts.mapNextZoneLocked;
            _hint = _root.Q<Label>("mapHint");
            HudLayout.AddRivets(_root);
            _chart = new NavigationChart(_root.Q("mapChart"), texts, config);
            _chart.OnIslandClicked += i => Select(i);
            _chart.OnIslandDoubleClicked += i => SailTo(i);
        }

        public bool IsOpen => !_root.ClassListContains("hud-hidden");
        public NavigationChart Chart => _chart;
        public string StatusText => _status.text;
        public string WarningText => _warning.text;
        public string ResultText => _result.text;
        public string SelectedText => _selectedName.text;
        public bool SailEnabled => _sail.enabledSelf && _actions.resolvedStyle.display != DisplayStyle.None;
        public bool HaltEnabled => _halt.enabledSelf && _actions.resolvedStyle.display != DisplayStyle.None;
        public bool CanCommand => _helmsman != null && _helmsman.IsReady && _helmsman.AtHelm;

        public void Bind(PlayerHelmsman helmsman)
        {
            _helmsman = helmsman;
        }

        public void Show()
        {
            _root.RemoveFromClassList("hud-hidden");
            _result.text = string.Empty;
            _pendingSelection = LighthouseNavigation.NoDestination;
            Tick();
        }

        public void Hide()
        {
            _root.AddToClassList("hud-hidden");
        }

        public void ShowResult(string text, NoticeKind kind)
        {
            _result.text = text;
            _result.EnableInClassList("result-line--good", kind == NoticeKind.Good);
            _result.EnableInClassList("result-line--bad", kind == NoticeKind.Bad);
            _resultHideAt = Time.unscaledTime + _config.resultSeconds;
        }

        // ---------- Acciones (ratón, botones y pruebas) ----------

        public bool Select(int index)
        {
            if (!CanCommand || !_helmsman.RequestSelect(index))
            {
                return false;
            }
            _pendingSelection = index;
            _pendingUntil = Time.unscaledTime + (_hudConfig != null ? _hudConfig.pendingTimeout : 1.2f);
            return true;
        }

        public bool SailTo(int index)
        {
            if (!CanCommand || !_helmsman.RequestSetCourse(index))
            {
                return false;
            }
            _pendingSelection = index;
            _pendingUntil = Time.unscaledTime + (_hudConfig != null ? _hudConfig.pendingTimeout : 1.2f);
            return true;
        }

        public bool Sail()
        {
            var selected = SelectedIndex(LighthouseNavigation.Instance);
            return selected != LighthouseNavigation.NoDestination && SailTo(selected);
        }

        public bool Halt() => CanCommand && _helmsman.RequestHalt();

        // ---------- Refresco ----------

        public void Tick()
        {
            var navigation = LighthouseNavigation.Instance;
            var canCommand = CanCommand && navigation != null && navigation.IsReady;
            var selected = SelectedIndex(navigation);
            _chart.Tick(navigation, selected, canCommand);
            if (_result.text.Length > 0 && Time.unscaledTime >= _resultHideAt)
            {
                _result.text = string.Empty;
            }
            _hint.text = canCommand ? _texts.mapHint : _texts.mapHintReadOnly;
            _actions.style.display = canCommand ? DisplayStyle.Flex : DisplayStyle.None;

            if (navigation == null || !navigation.IsReady)
            {
                SetStatus(_texts.mapNotReady, false, 0f, 0f);
                _helmsmanLabel.text = string.Empty;
                _zone.text = string.Empty;
                SetSelected(null);
                _warning.text = string.Empty;
                ClearRows();
                return;
            }

            RefreshZone(navigation);
            RefreshStatus(navigation);
            _helmsmanLabel.text = navigation.HasHelmsman
                ? UiTexts.Format(_texts.mapHelmsmanFormat, PlayerName(navigation))
                : _texts.mapNoHelmsman;
            SetSelected(navigation.TryGetDestination(selected, out var destination) ? (NavDestination?)destination : null);
            var canSail = navigation.CanSailNow();
            var sailing = navigation.IsSailing;
            var goingThere = sailing && !navigation.Halting && navigation.Destination == selected;
            var queuedThere = sailing && navigation.Halting && navigation.PendingDestination == selected;
            var arrivedThere = navigation.Status == NavCourseStatus.Arrived && navigation.Destination == selected;
            // Navegando hacia ella, el progreso ya dice lo que falta
            if (destination.Name != null && !goingThere && navigation.EstimateTrip(selected, out var meters, out var seconds))
            {
                _selectedTrip.text = UiTexts.Format(_texts.mapTripFormat, meters, seconds);
            }

            _sail.text = sailing && !goingThere ? _texts.mapChangeCourseButton : _texts.mapSailButton;
            _sail.SetEnabled(canCommand && canSail && selected != LighthouseNavigation.NoDestination && !goingThere && !queuedThere
                             && !arrivedThere);
            _halt.SetEnabled(canCommand && sailing && !navigation.Halting);

            if (LighthouseHelm.Instance == null)
            {
                _warning.text = _texts.mapNoHelm;
            }
            else if (!canSail)
            {
                _warning.text = _texts.mapNightWarning;
                if (_result.text == _texts.navNotDaytime)
                {
                    _result.text = string.Empty; // el aviso de la noche ya está escrito encima
                }
            }
            else if (!canCommand)
            {
                _warning.text = _texts.mapReadOnly;
            }
            else
            {
                _warning.text = string.Empty;
            }
            RefreshRows(navigation, selected, canCommand);
        }

        // Isla que se ve elegida: la pedida (mientras el host responde) o la del timón.
        private int SelectedIndex(LighthouseNavigation navigation)
        {
            if (navigation == null || !navigation.IsReady)
            {
                return LighthouseNavigation.NoDestination;
            }
            if (_pendingSelection != LighthouseNavigation.NoDestination)
            {
                if (navigation.SelectedDestination == _pendingSelection || Time.unscaledTime >= _pendingUntil)
                {
                    _pendingSelection = LighthouseNavigation.NoDestination;
                }
                else
                {
                    return _pendingSelection;
                }
            }
            // Sin timonel, lo interesante es el rumbo en curso.
            if (!navigation.HasHelmsman && navigation.Destination != LighthouseNavigation.NoDestination)
            {
                return navigation.Destination;
            }
            return navigation.SelectedDestination;
        }

        private void RefreshStatus(LighthouseNavigation navigation)
        {
            string text;
            var showProgress = false;
            switch (navigation.Status)
            {
                case NavCourseStatus.Sailing:
                    showProgress = true;
                    if (navigation.Halting)
                    {
                        text = navigation.PendingDestination != LighthouseNavigation.NoDestination
                            ? UiTexts.Format(_texts.mapStatusQueuedFormat, navigation.DestinationName(navigation.PendingDestination))
                            : _texts.mapStatusHalting;
                    }
                    else
                    {
                        text = UiTexts.Format(_texts.mapStatusSailingFormat, navigation.DestinationName(navigation.Destination));
                    }
                    break;
                case NavCourseStatus.Arrived:
                    text = UiTexts.Format(_texts.mapStatusArrivedFormat, navigation.DestinationName(navigation.Destination));
                    break;
                case NavCourseStatus.Halted:
                    text = _texts.mapStatusHalted;
                    break;
                default:
                    text = _texts.mapStatusIdle;
                    break;
            }
            SetStatus(text, showProgress, navigation.Progress01, navigation.EtaSeconds);
        }

        private void SetStatus(string text, bool showProgress, float progress, float eta)
        {
            _status.text = text;
            _progress.style.display = showProgress ? DisplayStyle.Flex : DisplayStyle.None;
            _progressText.style.display = showProgress ? DisplayStyle.Flex : DisplayStyle.None;
            if (showProgress)
            {
                _progressFill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
                _progressText.text = UiTexts.Format(_texts.mapProgressFormat, progress * 100f, eta);
            }
        }

        private void SetSelected(NavDestination? destination)
        {
            if (destination == null)
            {
                _selectedName.text = _texts.mapNoSelection;
                _selectedKind.text = string.Empty;
                _selectedTrip.text = string.Empty;
                return;
            }
            var d = destination.Value;
            _selectedName.text = d.Name;
            _selectedKind.text = d.Kind == NavDestinationKind.ZoneEdge ? _texts.mapZoneEdge
                : d.IsFixed ? _texts.mapFixedIsland : _texts.mapProceduralIsland;
            _selectedTrip.text = string.Empty;
        }

        // ---------- Lista de islas (por distancia) ----------

        private void RefreshRows(LighthouseNavigation navigation, int selected, bool canCommand)
        {
            var destinations = navigation.Destinations;
            var signature = destinations.Count;
            foreach (var d in destinations)
            {
                signature = unchecked(signature * 31 + d.Index);
            }
            if (signature != _listSignature || _rows.Count != destinations.Count)
            {
                BuildRows(destinations);
                _listSignature = signature;
            }
            var here = navigation.Status == NavCourseStatus.Arrived ? navigation.Destination : LighthouseNavigation.NoDestination;
            var course = navigation.IsSailing && !navigation.Halting ? navigation.Destination : LighthouseNavigation.NoDestination;
            var resort = false;
            foreach (var row in _rows)
            {
                navigation.EstimateTrip(row.Index, out var meters, out _);
                var rounded = Mathf.RoundToInt(meters);
                if (rounded != row.ShownMeters)
                {
                    row.ShownMeters = rounded;
                    row.Distance.text = UiTexts.Format(_texts.mapRowDistanceFormat, meters);
                    resort = true;
                }
                row.SortDistance = meters;
                var isSelected = row.Index == selected;
                if (isSelected && !row.Root.ClassListContains("map-row--selected"))
                {
                    _scrollTo = row.Root;
                }
                row.Root.EnableInClassList("map-row--selected", isSelected);
                row.Root.EnableInClassList("map-row--interactive", canCommand);
                var tag = row.Index == course ? _texts.mapRowCourseTag : row.Index == here ? _texts.mapRowHereTag : string.Empty;
                row.Tag.text = tag;
                row.Tag.style.display = tag.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (resort)
            {
                _rows.Sort((a, b) => a.SortDistance.CompareTo(b.SortDistance));
                for (var i = 0; i < _rows.Count; i++)
                {
                    _rows[i].Root.BringToFront();
                }
            }
            // La fila elegida siempre a la vista (cuando ya tiene tamaño)
            if (_scrollTo != null && _scrollTo.layout.height > 0f)
            {
                _list.ScrollTo(_scrollTo);
                _scrollTo = null;
            }
        }

        private void BuildRows(IReadOnlyList<NavDestination> destinations)
        {
            ClearRows();
            foreach (var d in destinations)
            {
                var row = new Row { Index = d.Index, Root = new VisualElement { name = $"mapRow{d.Index}" } };
                row.Root.AddToClassList("map-row");
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.AddToClassList("map-row-dot");
                dot.EnableInClassList("map-row-dot--fixed", d.IsFixed);
                dot.EnableInClassList("map-row-dot--edge", d.Kind == NavDestinationKind.ZoneEdge);
                var name = new Label(d.Name) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("map-row-name");
                row.Tag = new Label { pickingMode = PickingMode.Ignore };
                row.Tag.AddToClassList("map-row-tag");
                row.Distance = new Label { pickingMode = PickingMode.Ignore };
                row.Distance.AddToClassList("map-row-distance");
                row.Root.Add(dot);
                row.Root.Add(name);
                row.Root.Add(row.Tag);
                row.Root.Add(row.Distance);
                var index = d.Index;
                row.Root.RegisterCallback<ClickEvent>(e =>
                {
                    if (e.clickCount >= 2)
                    {
                        SailTo(index);
                    }
                    else
                    {
                        Select(index);
                    }
                });
                _list.Add(row.Root);
                _rows.Add(row);
            }
        }

        private void ClearRows()
        {
            if (_rows.Count == 0)
            {
                return;
            }
            _list.Clear();
            _rows.Clear();
            _listSignature = 0;
        }

        // ---------- Utilidades ----------

        // Zona actual y estado de la siguiente (F4-04: bloqueada hasta derrotar al jefe, abierta con destino en la carta).
        private void RefreshZone(LighthouseNavigation navigation)
        {
            var zones = ZoneDirector.Instance;
            if (zones == null || !zones.IsReady)
            {
                _zone.text = UiTexts.Format(_texts.mapZoneFormat, ZoneOf(navigation));
                _nextZone.text = _texts.mapNextZoneLocked;
                return;
            }
            var current = zones.Current;
            _zone.text = current != null
                ? UiTexts.Format(_texts.mapZoneNamedFormat, zones.CurrentZone, current.displayName)
                : UiTexts.Format(_texts.mapZoneFormat, zones.CurrentZone);
            var next = zones.Next;
            if (next == null)
            {
                _nextZone.text = _texts.mapLastZone;
            }
            else if (zones.IsNextUnlocked)
            {
                _nextZone.text = UiTexts.Format(_texts.mapNextZoneOpenFormat, next.displayName);
            }
            else
            {
                var boss = current != null && current.gateBoss != null ? BossName(current) : "?";
                _nextZone.text = UiTexts.Format(_texts.mapNextZoneLockedFormat, next.displayName, boss);
            }
            _nextZone.EnableInClassList("map-next-zone--open", next != null && zones.IsNextUnlocked);
        }

        private static string BossName(ZoneProfile zone)
        {
            return !string.IsNullOrEmpty(zone.gateBossName) ? zone.gateBossName : zone.gateBoss != null ? zone.gateBoss.name : "?";
        }

        private static int ZoneOf(LighthouseNavigation navigation)
        {
            foreach (var d in navigation.Destinations)
            {
                if (d.IsFixed && d.Zone > 0)
                {
                    return d.Zone;
                }
            }
            return 1;
        }

        private static string PlayerName(LighthouseNavigation navigation)
        {
            var runner = navigation.Runner;
            if (runner != null && runner.TryGetPlayerObject(navigation.Helmsman, out var obj) && obj != null)
            {
                var identity = obj.GetComponent<PlayerIdentity>();
                if (identity != null)
                {
                    return identity.DisplayName;
                }
            }
            return navigation.Helmsman.ToString();
        }
    }
}
