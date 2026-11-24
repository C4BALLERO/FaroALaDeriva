using System;
using FaroALaDeriva.Boat;
using FaroALaDeriva.Cameras;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Player;
using FaroALaDeriva.World.Islands;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace FaroALaDeriva.UI
{
    public enum VelaTutorialStep : byte
    {
        None = 0,
        Greeting = 1,      // saludo (tecla de seguir)
        MoveLook = 2,      // moverse y mirar
        ReachIsland = 3,   // nadar o ir en bote a una isla
        Gather = 4,        // recolectar madera o fibra
        OpenInventory = 5, // abrir la mochila
        Craft = 6,         // craftear en la mesa
        LoadLamp = 7,      // cargar Aceite de Luz
        NightWarning = 8,  // atardecer: defender el faro
        SurviveNight = 9,  // sobrevivir la primera noche
        Finished = 10
    }

    // Tutorial de Vela (F3-15). Vela (Vela_Visual, local, sin red) vive junto a la lámpara de aceite y guía al jugador
    // con un bocadillo en la HUD (VelaSpeech). Los pasos se cumplen haciendo la acción; solo el saludo pide una tecla.
    // Todo es local de cada instancia: cada jugador ve su propio tutorial según sus propias acciones, y el host no
    // fuerza nada. Solo escucha eventos y lee estado; nunca cambia estado de red.
    // Se guarda en PlayerPrefs (VelaTutorialConfig.donePrefsKey) que ya se completó o se saltó: no se repite.
    // Lo crea y lo engancha GameHud (Bind/Unbind/Tick), igual que el resto de piezas de la HUD.
    // Gancho para tareas futuras (zonas, humores de la noche): Say(texto, segundos, asustada).
    public class VelaTutorial
    {
        public const int TotalSteps = 9;
        private const float IslandCheckInterval = 0.25f;
        private const float MaxFrameWalk = 3f; // más que esto en un frame es un teletransporte (reaparecer, bote)

        public enum StepPhase : byte
        {
            Intro = 0,   // instrucción en pantalla, esperando la acción
            Done = 1,    // línea de "paso hecho" unos segundos
            Waiting = 2  // pasos de día hechos: espera al atardecer sin bocadillo
        }

        // Eventos locales (audio, VFX, pruebas). Nunca viajan por la red.
        public static event Action<VelaTutorialStep> OnStepChanged;
        public static event Action<VelaTutorialStep> OnStepCompleted;
        public static event Action<bool> OnTutorialEnded; // true = saltado

        private readonly UiTexts _texts;
        private readonly VelaTutorialConfig _config;
        private readonly VelaSpeech _speech;
        private readonly InputAction _continueAction;
        private readonly InputAction _skipAction;
        private readonly bool[] _did = new bool[(int)VelaTutorialStep.Finished + 1];

        private PlayerInventory _inventory;
        private PlayerGatherer _gatherer;
        private PlayerCrafting _crafting;
        private PlayerMovement _movement;
        private PlayerBoatPassenger _passenger;
        private PlayerLife _life;

        private VelaActor _actor;
        private bool _running;
        private VelaTutorialStep _step;
        private StepPhase _phase;
        private string _line;
        private int _greetIndex;
        private float _doneUntil;
        private bool _nightDone;
        private bool _nightLost;
        private bool _swimTipShown;
        private bool _boatTipShown;

        private string _overrideText;
        private float _overrideUntil;
        private bool _overrideScared;
        private float _skipConfirmUntil;

        private string _shownText;
        private float _talkUntil;

        private bool _pointWhenArrived;
        private Vector3 _pointTarget;

        private Vector3 _lastPlayerPos;
        private bool _hasLastPlayerPos;
        private float _lastYaw;
        private bool _hasLastYaw;
        private float _walked;
        private float _looked;
        private float _nextIslandCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnStepChanged = null;
            OnStepCompleted = null;
            OnTutorialEnded = null;
        }

        public VelaTutorial(VisualElement root, UiTexts texts, VelaTutorialConfig config)
        {
            _texts = texts;
            _config = config;
            _speech = new VelaSpeech(root, texts, config);
            _continueAction = MakeAction("VelaContinue", config.continueBindings);
            _skipAction = MakeAction("VelaSkip", config.skipBindings);
        }

        public bool IsRunning => _running;
        public VelaTutorialStep Step => _step;
        public StepPhase Phase => _phase;
        public VelaActor Actor => _actor;
        public VelaSpeech Speech => _speech;
        public bool IsSavedDone => IsDone(_config);
        public bool DidStep(VelaTutorialStep step) => _did[(int)step];
        public bool NightDone => _nightDone;
        public float Walked => _walked;
        public float Looked => _looked;

        public static bool IsDone(VelaTutorialConfig config) =>
            config != null && PlayerPrefs.GetInt(config.donePrefsKey, 0) == 1;

        // Para pruebas: borra la marca guardada (la siguiente partida vuelve a tener tutorial).
        public static void ResetSaved(VelaTutorialConfig config)
        {
            if (config == null)
            {
                return;
            }
            PlayerPrefs.DeleteKey(config.donePrefsKey);
            PlayerPrefs.Save();
        }

        private static InputAction MakeAction(string name, string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            if (bindings != null)
            {
                foreach (var path in bindings)
                {
                    if (!string.IsNullOrEmpty(path))
                    {
                        action.AddBinding(path);
                    }
                }
            }
            return action;
        }

        // ---------- Enganche al jugador local (GameHud) ----------

        public void Bind(PlayerInventory inventory)
        {
            Unbind();
            if (inventory == null || !_config.enabledInGame || !_speech.IsValid)
            {
                return;
            }
            _inventory = inventory;
            var player = inventory.gameObject;
            _gatherer = player.GetComponent<PlayerGatherer>();
            _crafting = player.GetComponent<PlayerCrafting>();
            _movement = player.GetComponent<PlayerMovement>();
            _passenger = player.GetComponent<PlayerBoatPassenger>();
            _life = player.GetComponent<PlayerLife>();

            if (_gatherer != null) _gatherer.OnGatherResult += HandleGather;
            if (_crafting != null) _crafting.OnCraftResult += HandleCraft;
            if (_movement != null) _movement.OnSwimmingChanged += HandleSwimming;
            if (_passenger != null) _passenger.OnSeatChanged += HandleSeat;
            OilLamp.OnLocalLoadResult += HandleLamp;
            DayNightCycle.OnPhaseChanged += HandlePhaseChanged;
            DayNightCycle.OnNightApproaching += HandleNightApproaching;
            NightRetry.OnCollapseStarted += HandleCollapse;
            _continueAction.Enable();
            _skipAction.Enable();

            if (IsDone(_config))
            {
                _running = false;
                _step = VelaTutorialStep.None;
            }
            else
            {
                StartTutorial();
            }
        }

        public void Unbind()
        {
            if (_inventory == null)
            {
                return;
            }
            if (_gatherer != null) _gatherer.OnGatherResult -= HandleGather;
            if (_crafting != null) _crafting.OnCraftResult -= HandleCraft;
            if (_movement != null) _movement.OnSwimmingChanged -= HandleSwimming;
            if (_passenger != null) _passenger.OnSeatChanged -= HandleSeat;
            OilLamp.OnLocalLoadResult -= HandleLamp;
            DayNightCycle.OnPhaseChanged -= HandlePhaseChanged;
            DayNightCycle.OnNightApproaching -= HandleNightApproaching;
            NightRetry.OnCollapseStarted -= HandleCollapse;
            _continueAction.Disable();
            _skipAction.Disable();
            DestroyActor();
            _speech.Hide();
            _shownText = null;
            _running = false;
            _inventory = null;
            _gatherer = null;
            _crafting = null;
            _movement = null;
            _passenger = null;
            _life = null;
        }

        // Empieza desde el saludo (también para pruebas: VelaTutorialDebug.Restart).
        public void StartTutorial()
        {
            Array.Clear(_did, 0, _did.Length);
            _running = true;
            _nightDone = false;
            _nightLost = false;
            _swimTipShown = false;
            _boatTipShown = false;
            _walked = 0f;
            _looked = 0f;
            _hasLastPlayerPos = false;
            _hasLastYaw = false;
            _overrideUntil = 0f;
            _skipConfirmUntil = 0f;
            EnterStep(VelaTutorialStep.Greeting);
        }

        // ---------- Gancho para otras tareas (zonas, humores) ----------

        // Vela dice una línea suelta unos segundos (por encima del paso del tutorial, que vuelve después).
        public void Say(string text, float seconds, bool scared = false)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            _overrideText = text;
            _overrideUntil = Time.unscaledTime + Mathf.Max(0.5f, seconds);
            _overrideScared = scared;
        }

        // ---------- Teclas ----------

        // Tecla de seguir: siguiente línea del saludo, o no esperar a que acabe la línea de "paso hecho".
        public void Continue()
        {
            if (!_running)
            {
                return;
            }
            if (_step == VelaTutorialStep.Greeting && _phase == StepPhase.Intro)
            {
                var lines = _texts.velaGreetingLines;
                _greetIndex++;
                if (lines != null && _greetIndex < lines.Length)
                {
                    SetLine(lines[_greetIndex]);
                    return;
                }
                _did[(int)VelaTutorialStep.Greeting] = true;
                OnStepCompleted?.Invoke(VelaTutorialStep.Greeting);
                _actor?.Happy();
                Advance();
            }
            else if (_phase == StepPhase.Done)
            {
                Advance();
            }
        }

        // Tecla de saltar: la primera pulsación pide confirmación; la segunda (a tiempo) salta y lo guarda.
        public void Skip(bool confirmed = false)
        {
            if (!_running)
            {
                return;
            }
            var now = Time.unscaledTime;
            if (!confirmed && now > _skipConfirmUntil)
            {
                _skipConfirmUntil = now + _config.skipConfirmSeconds;
                Say(UiTexts.Format(_texts.velaSkipConfirmFormat, _texts.velaSkipKey), _config.skipConfirmSeconds);
                return;
            }
            _skipConfirmUntil = 0f;
            EndTutorial(true);
        }

        // ---------- Pasos ----------

        private void EnterStep(VelaTutorialStep step)
        {
            _step = step;
            _phase = StepPhase.Intro;
            _pointWhenArrived = false;
            if (_actor != null)
            {
                _actor.ClearLook();
                _actor.ReturnHome();
                _actor.SetScared(step == VelaTutorialStep.NightWarning || step == VelaTutorialStep.SurviveNight);
            }
            switch (step)
            {
                case VelaTutorialStep.Greeting:
                    _greetIndex = 0;
                    var lines = _texts.velaGreetingLines;
                    SetLine(lines != null && lines.Length > 0 ? lines[0] : _texts.velaName);
                    break;
                case VelaTutorialStep.MoveLook:
                    SetLine(_texts.velaMoveLook);
                    break;
                case VelaTutorialStep.ReachIsland:
                    SetLine(_texts.velaIsland);
                    if (TryNearestIsland(LampPosition(), out var island, out _))
                    {
                        PointFromHome(island.transform.position);
                    }
                    break;
                case VelaTutorialStep.Gather:
                    SetLine(_texts.velaGather);
                    break;
                case VelaTutorialStep.OpenInventory:
                    SetLine(_texts.velaInventory);
                    break;
                case VelaTutorialStep.Craft:
                    SetLine(_texts.velaCraft);
                    var station = NearestStation();
                    if (station != null && _actor != null)
                    {
                        var point = station.InteractPoint;
                        _actor.FlyTo(point + _config.stationOffset, point);
                        _pointWhenArrived = true;
                        _pointTarget = point;
                    }
                    break;
                case VelaTutorialStep.LoadLamp:
                    SetLine(_texts.velaLamp);
                    var lamp = OilLamp.Main;
                    if (lamp != null)
                    {
                        PointFromHome(lamp.InteractPoint);
                    }
                    break;
                case VelaTutorialStep.NightWarning:
                    SetLine(_texts.velaNightWarning);
                    break;
                case VelaTutorialStep.SurviveNight:
                    _did[(int)VelaTutorialStep.NightWarning] = true; // el aviso del atardecer ya pasó (o se lo perdió)
                    SetLine(_texts.velaSurvive);
                    break;
            }
            OnStepChanged?.Invoke(step);
        }

        // Paso actual cumplido: línea de "hecho", Happy y, al rato (o con la tecla de seguir), el siguiente.
        private void CompleteStep()
        {
            var step = _step;
            _did[(int)step] = true;
            _phase = StepPhase.Done;
            _doneUntil = Time.unscaledTime + _config.doneLineSeconds;
            _pointWhenArrived = false;
            if (step == VelaTutorialStep.SurviveNight)
            {
                _nightDone = true;
                _actor?.SetScared(false);
            }
            if (_actor != null)
            {
                _actor.ClearLook();
                _actor.ReturnHome();
                _actor.Happy();
            }
            SetLine(DoneText(step));
            OnStepCompleted?.Invoke(step);
        }

        private string DoneText(VelaTutorialStep step)
        {
            switch (step)
            {
                case VelaTutorialStep.MoveLook: return _texts.velaMoveLookDone;
                case VelaTutorialStep.ReachIsland: return _texts.velaIslandDone;
                case VelaTutorialStep.Gather: return _texts.velaGatherDone;
                case VelaTutorialStep.OpenInventory: return _texts.velaInventoryDone;
                case VelaTutorialStep.Craft: return _texts.velaCraftDone;
                case VelaTutorialStep.LoadLamp: return _texts.velaLampDone;
                case VelaTutorialStep.SurviveNight: return _texts.velaSurviveDone;
                default: return null;
            }
        }

        // Siguiente paso: la noche manda (si está llegando o ya es de noche); si no, el primer paso de día que falte,
        // en orden. Los que el jugador ya hizo por su cuenta se saltan sin decir nada.
        private void Advance()
        {
            if (!_nightDone)
            {
                var cycle = DayNightCycle.Instance;
                if (cycle != null && cycle.IsReady)
                {
                    if (cycle.Phase == DayNightPhase.Night)
                    {
                        EnterStep(VelaTutorialStep.SurviveNight);
                        return;
                    }
                    if (cycle.Phase == DayNightPhase.Dusk)
                    {
                        EnterStep(VelaTutorialStep.NightWarning);
                        return;
                    }
                }
            }
            for (var s = VelaTutorialStep.MoveLook; s <= VelaTutorialStep.LoadLamp; s++)
            {
                if (!_did[(int)s])
                {
                    EnterStep(s);
                    return;
                }
            }
            if (!_nightDone)
            {
                // Pasos de día hechos: a esperar el atardecer sin bocadillo fijo.
                _step = VelaTutorialStep.NightWarning;
                _phase = StepPhase.Waiting;
                _line = null;
                _actor?.ReturnHome();
                Say(_texts.velaFreeDay, _config.tipSeconds);
                OnStepChanged?.Invoke(_step);
                return;
            }
            EndTutorial(false);
        }

        private void EndTutorial(bool skipped)
        {
            _running = false;
            _step = VelaTutorialStep.Finished;
            _phase = StepPhase.Done;
            _line = null;
            _pointWhenArrived = false;
            PlayerPrefs.SetInt(_config.donePrefsKey, 1);
            PlayerPrefs.Save();
            if (_actor != null)
            {
                _actor.SetScared(false);
                _actor.ClearLook();
                _actor.ReturnHome();
                _actor.Happy();
            }
            Say(skipped ? _texts.velaSkipped : _texts.velaFinished, _config.doneLineSeconds + 1f);
            OnTutorialEnded?.Invoke(skipped);
        }

        private void SetLine(string text) => _line = text;

        // Señala desde su sitio (al llegar a casa, si venía volando).
        private void PointFromHome(Vector3 target)
        {
            _pointWhenArrived = true;
            _pointTarget = target;
        }

        // ---------- Cada frame (Update de GameHud) ----------

        public void Tick()
        {
            if (_inventory == null)
            {
                return;
            }
            EnsureActor();
            var now = Time.unscaledTime;

            if (_running)
            {
                if (_skipAction.WasPressedThisFrame())
                {
                    Skip();
                }
                else if (_continueAction.WasPressedThisFrame())
                {
                    Continue();
                }
            }
            if (_running)
            {
                TrackMoveLook();
                TrackIsland(now);
                var hud = GameHud.Instance;
                if (hud != null && hud.Mode == GameHud.WindowMode.Inventory)
                {
                    _did[(int)VelaTutorialStep.OpenInventory] = true;
                }
                if (_phase == StepPhase.Intro && _step >= VelaTutorialStep.MoveLook &&
                    _step <= VelaTutorialStep.LoadLamp && _did[(int)_step])
                {
                    CompleteStep();
                }
                else if (_phase == StepPhase.Done && now >= _doneUntil)
                {
                    Advance();
                }
            }

            UpdatePlacement();

            // Señalar al llegar (mesa) o desde casa (isla, lámpara)
            if (_pointWhenArrived && _actor != null && _actor.IsAtDestination)
            {
                _pointWhenArrived = false;
                _actor.PointAt(_pointTarget);
            }

            UpdateSpeech(now);
        }

        private void UpdateSpeech(float now)
        {
            string text = null;
            var overrideActive = now < _overrideUntil;
            if (overrideActive)
            {
                text = _overrideText;
            }
            else if (_running && _phase != StepPhase.Waiting)
            {
                text = _line;
            }
            if (_overrideScared && !overrideActive)
            {
                _overrideScared = false;
                _actor?.SetScared(_running && _phase != StepPhase.Waiting &&
                                  (_step == VelaTutorialStep.NightWarning || _step == VelaTutorialStep.SurviveNight));
            }
            else if (_overrideScared && _actor != null && !_actor.IsScared)
            {
                _actor.SetScared(true);
            }

            if (string.IsNullOrEmpty(text))
            {
                if (_speech.IsShown)
                {
                    _speech.Hide();
                }
                _shownText = null;
            }
            else
            {
                var isLine = !overrideActive;
                var showContinue = _running && isLine &&
                                   ((_step == VelaTutorialStep.Greeting && _phase == StepPhase.Intro) ||
                                    _phase == StepPhase.Done);
                var stepNumber = _running && isLine ? (int)_step : 0;
                if (!ReferenceEquals(text, _shownText) || !_speech.IsShown)
                {
                    _talkUntil = now + Mathf.Clamp(text.Length * 0.045f, 1.5f, 5f);
                }
                _speech.Show(text, stepNumber, TotalSteps, showContinue, _running);
                _shownText = text;
            }
            // Habla mientras dice la línea; luego el bocadillo queda, pero ella calla
            _actor?.SetTalking(_speech.IsShown && now < _talkUntil);
            var hud = GameHud.Instance;
            var windowOpen = hud != null && hud.Mode != GameHud.WindowMode.None;
            _speech.Tick(_actor != null && _actor.IsVisible ? _actor.SpeechAnchor : null, windowOpen,
                _inventory != null ? _inventory.transform : null);
        }

        // Dónde está Vela: durante el tutorial acompaña al jugador mientras esté cerca del faro; en la lámpara para
        // cargarla y de noche (se refugia asustada); volando a la mesa en el paso de craftear; fuera del tutorial, en casa.
        private void UpdatePlacement()
        {
            if (_actor == null || _actor.HasDestination)
            {
                return;
            }
            var follow = false;
            if (_running && _phase != StepPhase.Waiting && _inventory != null &&
                _step != VelaTutorialStep.LoadLamp && _step != VelaTutorialStep.NightWarning &&
                _step != VelaTutorialStep.SurviveNight && (_life == null || _life.CanAct))
            {
                var d = _inventory.transform.position - LampPosition();
                d.y = 0f;
                // Margen de 4 m para no ir y volver en el borde
                var leash = _actor.IsFollowing ? _config.followLeash + 4f : _config.followLeash;
                follow = d.sqrMagnitude <= leash * leash;
            }
            if (follow && !_actor.IsFollowing)
            {
                _actor.Follow(_inventory.transform);
            }
            else if (!follow && _actor.IsFollowing)
            {
                _actor.Follow(null);
            }
        }

        // Paso 2: metros andados (horizontal) y grados de cámara, acumulados.
        private void TrackMoveLook()
        {
            if (_did[(int)VelaTutorialStep.MoveLook] || _step == VelaTutorialStep.Greeting)
            {
                return;
            }
            var pos = _inventory.transform.position;
            if (_hasLastPlayerPos)
            {
                var delta = pos - _lastPlayerPos;
                delta.y = 0f;
                var walked = delta.magnitude;
                if (walked < MaxFrameWalk && (_life == null || _life.CanAct))
                {
                    _walked += walked;
                }
            }
            _lastPlayerPos = pos;
            _hasLastPlayerPos = true;

            var cam = Camera.main;
            if (cam != null)
            {
                var yaw = cam.transform.eulerAngles.y;
                if (_hasLastYaw && !UiCursor.IsFree)
                {
                    _looked += Mathf.Abs(Mathf.DeltaAngle(_lastYaw, yaw));
                }
                _lastYaw = yaw;
                _hasLastYaw = true;
            }
            if (_walked >= _config.moveDistance && _looked >= _config.lookDegrees)
            {
                _did[(int)VelaTutorialStep.MoveLook] = true;
            }
        }

        // Paso 3: el jugador está dentro del radio de alguna isla (más un margen), a pie, nadando o en bote.
        private void TrackIsland(float now)
        {
            if (_did[(int)VelaTutorialStep.ReachIsland] || now < _nextIslandCheck)
            {
                return;
            }
            _nextIslandCheck = now + IslandCheckInterval;
            if (TryNearestIsland(_inventory.transform.position, out _, out var edgeDistance) &&
                edgeDistance <= _config.islandMargin)
            {
                _did[(int)VelaTutorialStep.ReachIsland] = true;
            }
        }

        // Isla más cercana a un punto. edgeDistance = distancia horizontal al centro menos el radio.
        private static bool TryNearestIsland(Vector3 from, out ProceduralIsland nearest, out float edgeDistance)
        {
            nearest = null;
            edgeDistance = float.MaxValue;
            var field = IslandField.Instance;
            if (field == null)
            {
                return false;
            }
            foreach (var island in field.Islands)
            {
                if (island == null)
                {
                    continue;
                }
                var d = island.transform.position - from;
                d.y = 0f;
                var edge = d.magnitude - island.Radius;
                if (edge < edgeDistance)
                {
                    edgeDistance = edge;
                    nearest = island;
                }
            }
            return nearest != null;
        }

        private CraftingStation NearestStation()
        {
            CraftingStation best = null;
            var bestSqr = float.MaxValue;
            var from = LampPosition();
            foreach (var station in CraftingStation.All)
            {
                if (station == null)
                {
                    continue;
                }
                var sqr = (station.InteractPoint - from).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = station;
                }
            }
            return best;
        }

        private Vector3 LampPosition()
        {
            var lamp = OilLamp.Main;
            return lamp != null ? lamp.transform.position :
                _inventory != null ? _inventory.transform.position : Vector3.zero;
        }

        // ---------- Eventos de otros sistemas (solo escuchar) ----------

        private void HandleGather(GatherNotice notice)
        {
            if (!_running || notice.Result != GatherResult.Gathered || notice.Amount <= 0)
            {
                return;
            }
            var items = _config.gatherItems;
            var counts = items == null || items.Length == 0;
            if (!counts)
            {
                foreach (var item in items)
                {
                    if (item != null && item.Id == notice.ItemId)
                    {
                        counts = true;
                        break;
                    }
                }
            }
            if (counts)
            {
                _did[(int)VelaTutorialStep.Gather] = true;
            }
        }

        private void HandleCraft(CraftNotice notice)
        {
            if (_running && notice.Result == CraftResult.Crafted)
            {
                _did[(int)VelaTutorialStep.Craft] = true;
            }
        }

        // "Lleno" también cuenta: ya sabe cargarla.
        private void HandleLamp(LampLoadNotice notice)
        {
            if (_running && (notice.Result == LampLoadResult.Loaded || notice.Result == LampLoadResult.Full))
            {
                _did[(int)VelaTutorialStep.LoadLamp] = true;
            }
        }

        private void HandleSwimming(bool swimming)
        {
            if (!_running || !swimming || _swimTipShown || _step != VelaTutorialStep.ReachIsland ||
                _phase != StepPhase.Intro)
            {
                return;
            }
            _swimTipShown = true;
            Say(_texts.velaSwimTip, _config.tipSeconds);
        }

        private void HandleSeat(RowBoat boat, BoatSeat seat)
        {
            if (!_running || boat == null || seat == BoatSeat.None || _boatTipShown ||
                _step != VelaTutorialStep.ReachIsland || _phase != StepPhase.Intro)
            {
                return;
            }
            _boatTipShown = true;
            Say(_texts.velaBoatTip, _config.tipSeconds);
        }

        private void HandleNightApproaching(int night, float secondsLeft) => NightIncoming();

        private void HandlePhaseChanged(DayNightPhase oldPhase, DayNightPhase newPhase)
        {
            switch (newPhase)
            {
                case DayNightPhase.Dusk:
                    NightIncoming();
                    break;
                case DayNightPhase.Night:
                    NightStarted();
                    break;
                case DayNightPhase.Dawn:
                    DawnArrived();
                    break;
            }
        }

        // Atardecer (o aviso de "la noche llega"): interrumpe el paso de día; los que falten vuelven tras la noche.
        private void NightIncoming()
        {
            if (!_running || _nightDone || _step == VelaTutorialStep.Greeting ||
                _step == VelaTutorialStep.SurviveNight ||
                (_step == VelaTutorialStep.NightWarning && _phase != StepPhase.Waiting))
            {
                return;
            }
            EnterStep(VelaTutorialStep.NightWarning);
        }

        private void NightStarted()
        {
            if (!_running || _nightDone || _step == VelaTutorialStep.Greeting || _step == VelaTutorialStep.SurviveNight)
            {
                return;
            }
            _did[(int)VelaTutorialStep.NightWarning] = true;
            EnterStep(VelaTutorialStep.SurviveNight);
        }

        private void DawnArrived()
        {
            if (!_running || _step != VelaTutorialStep.SurviveNight || _phase != StepPhase.Intro)
            {
                return;
            }
            if (_nightLost)
            {
                // Noche perdida: NightRetry vuelve al amanecer del mismo día. La primera noche sigue pendiente.
                _nightLost = false;
                _did[(int)VelaTutorialStep.NightWarning] = false;
                _actor?.SetScared(false);
                Advance();
                return;
            }
            CompleteStep();
        }

        private void HandleCollapse(int night, float pauseSeconds)
        {
            if (!_running || _step != VelaTutorialStep.SurviveNight)
            {
                return;
            }
            _nightLost = true;
            Say(_texts.velaNightLost, Mathf.Max(_config.tipSeconds, pauseSeconds), true);
        }

        // ---------- Vela en el mundo ----------

        private void EnsureActor()
        {
            var lamp = OilLamp.Main;
            if (lamp == null)
            {
                DestroyActor();
                return;
            }
            var wanted = _running || _config.keepVelaAfterTutorial || Time.unscaledTime < _overrideUntil;
            if (_actor != null)
            {
                _actor.SetHome(lamp.transform);
                _actor.SetVisible(wanted);
                return;
            }
            if (!wanted || _config.velaPrefab == null)
            {
                return;
            }
            var go = Object.Instantiate(_config.velaPrefab);
            go.name = "Vela (local)";
            // A la escena de la lámpara (Mar): se descarga con ella.
            if (lamp.gameObject.scene.IsValid())
            {
                SceneManager.MoveGameObjectToScene(go, lamp.gameObject.scene);
            }
            _actor = go.AddComponent<VelaActor>();
            _actor.Setup(_config, lamp.transform);
            _actor.SetFaceTarget(_inventory != null ? _inventory.transform : null);
            _actor.SetScared(_running && _phase != StepPhase.Waiting &&
                             (_step == VelaTutorialStep.NightWarning || _step == VelaTutorialStep.SurviveNight));
            // Si al empezar el paso aún no existía Vela, la mesa se señala ahora
            if (_running && _step == VelaTutorialStep.Craft && _phase == StepPhase.Intro)
            {
                var station = NearestStation();
                if (station != null)
                {
                    _actor.FlyTo(station.InteractPoint + _config.stationOffset, station.InteractPoint);
                }
            }
        }

        private void DestroyActor()
        {
            if (_actor != null)
            {
                Object.Destroy(_actor.gameObject);
            }
            _actor = null;
        }

        // Para pruebas (VelaTutorialDebug.State).
        public string Describe()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"tutorial={(_running ? "en curso" : "parado")} guardado={(IsDone(_config) ? "hecho" : "pendiente")}");
            sb.Append($" paso={_step}({Mathf.Min((int)_step, TotalSteps)}/{TotalSteps}) fase={_phase} nocheHecha={_nightDone}");
            sb.Append(" hechos=");
            for (var s = VelaTutorialStep.Greeting; s <= VelaTutorialStep.SurviveNight; s++)
            {
                sb.Append(_did[(int)s] ? "x" : "-");
            }
            sb.Append($" andado={_walked:0.0} m girado={_looked:0} gr");
            sb.Append($" | bocadillo={(_speech.IsShown ? (_speech.IsDocked ? "fijo" : "sobre Vela") : "oculto")} '{_speech.CurrentText}'");
            if (_actor != null)
            {
                var p = _actor.transform.position;
                sb.Append($" | Vela ({p.x:0.00}, {p.y:0.00}, {p.z:0.00}) visible={_actor.IsVisible} habla={_actor.IsTalking}" +
                          $" asustada={_actor.IsScared} speed={_actor.CurrentSpeed:0.0} enDestino={_actor.IsAtDestination}");
            }
            else
            {
                sb.Append(" | sin Vela");
            }
            return sb.ToString();
        }
    }
}
