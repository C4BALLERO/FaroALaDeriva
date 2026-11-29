using FaroALaDeriva.DayNight;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FaroALaDeriva.World.Lighting
{
    // Luz, cielo, niebla, agua y post-procesado por fase (F2-12). Solo visual y local: cada instancia lo calcula
    // a partir del estado en red del ciclo (DayNightCycle), sin estado [Networked] propio. Va en Mar.unity
    // (objeto "LuzDiaNoche", lo coloca ArtSource/Environment/Lighting/LightingBuilder.cs).
    //
    // Cada frame (LateUpdate):
    // - Colores: mezcla el perfil de la fase actual con el de la siguiente según PhaseProgress01
    //   (desde LightingProfile.blendToNextFrom). Al terminar la fase vale ya el perfil siguiente: sin saltos.
    // - Sol / luna: la posición sale del tiempo del ciclo (CycleProgress01). Cada perfil da la altura y el rumbo
    //   a mitad de su fase; entre dos mitades se interpola. Si cambia el astro (atardecer -> noche, noche -> amanecer),
    //   el primero baja hasta el horizonte en el límite de las fases y el segundo sale desde ahí; la luz directa
    //   se apaga cerca del horizonte (horizonFadeDegrees), así el cambio de astro no se ve.
    // Sin ciclo (menú, escena sin sesión) usa el perfil fallback (Día). LightingDebug.Preview fija una fase y progreso.
    //
    // Rendimiento: sin búsquedas ni asignaciones por frame. El ambiente es por gradiente (Trilight): Unity
    // recalcula solo la sonda ambiente (armónicos esféricos) al cambiar los colores, sin rebake ni GI en tiempo real
    // (el proyecto no usa Realtime GI). No se llama a DynamicGI.UpdateEnvironment ni se tocan reflection probes.
    // Materiales del cielo y del agua: copias en memoria (no se modifican los .mat). Volume: perfil instanciado
    // solo en Play (Volume.profile), se suelta al desactivar.
    [DisallowMultipleComponent]
    public class DayNightLighting : MonoBehaviour
    {
        [SerializeField] private DayNightLightingConfig config;
        [Tooltip("Luz direccional (sol/luna). Vacío = RenderSettings.sun.")]
        [SerializeField] private Light mainLight;
        [Tooltip("Global Volume con Color Adjustments. Vacío = se busca una vez al activar.")]
        [SerializeField] private Volume volume;
        [Tooltip("Renderer del agua (Water Stylized). Vacío = el de SeaSurface, buscado una vez al activar.")]
        [SerializeField] private Renderer waterRenderer;

        public static DayNightLighting Instance { get; private set; }

        public DayNightLightingConfig Config => config;
        // Último estado aplicado (para depuración y pruebas).
        public LightingState Current => _state;
        public float CurrentElevation => _elevation;
        public float CurrentAzimuth => _azimuth;
        public float CurrentLightIntensity => _effectiveIntensity;
        public DayNightPhase CurrentPhase => _phase;
        public float CurrentPhaseProgress => _progress;
        public float CurrentBlend => _blend;
        // "cycle", "preview" o "fallback".
        public string CurrentSource => _source;

        // Skybox Gradient
        private static readonly int ZenithId = Shader.PropertyToID("_ZenithColor");
        private static readonly int HorizonId = Shader.PropertyToID("_HorizonColor");
        private static readonly int SkyFogId = Shader.PropertyToID("_FogColor");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int SunSizeId = Shader.PropertyToID("_SunSize");
        private static readonly int SunGlowId = Shader.PropertyToID("_SunGlow");
        // Water Stylized
        private static readonly int ShallowId = Shader.PropertyToID("_ShallowColor");
        private static readonly int DeepId = Shader.PropertyToID("_DeepColor");
        private static readonly int FoamId = Shader.PropertyToID("_FoamColor");
        private static readonly int SpecId = Shader.PropertyToID("_SpecStrength");

        private bool _active;
        private LightingState _state;
        private float _elevation, _azimuth, _effectiveIntensity, _progress, _blend;
        private float _zoneMix, _zoneBank;
        private DayNightPhase _phase;
        private string _source = "-";

        // Copias en memoria y originales para restaurar
        private Material _skySource, _skyInstance;
        private Material _waterSource, _waterInstance;
        private ColorAdjustments _colorAdjustments;
        private VolumeProfile _volumeInstance;
        private bool _savedSettings;
        private bool _fog;
        private FogMode _fogMode;
        private Color _fogColor;
        private float _fogStart, _fogEnd;
        private AmbientMode _ambientMode;
        private Color _ambientLight, _ambientSky, _ambientEquator, _ambientGround;
        private Color _lightColor;
        private float _lightIntensity, _lightShadowStrength;
        private Quaternion _lightRotation;

        private void OnEnable()
        {
            if (config == null || !config.IsComplete)
            {
                Debug.LogError("[Lighting] Falta DayNightLightingConfig o algún perfil (ejecuta ArtSource/Environment/Lighting/LightingBuilder.cs).", this);
                enabled = false;
                return;
            }
            Instance = this;
            ResolveReferences();
            TakeOver();
            LateUpdate();
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            Restore();
        }

        private void LateUpdate()
        {
            if (!_active)
            {
                return;
            }
            Evaluate();
            Apply();
            if (LightingDebug.IsRecording)
            {
                LightingDebug.Record(this);
            }
        }

        // ---------- Cálculo ----------

        private void Evaluate()
        {
            var cycle = DayNightCycle.Instance;
            var cycleReady = cycle != null && cycle.IsReady;
            DayNightConfig durations = cycleReady ? cycle.Config : config.cycleConfig;

            if (LightingDebug.HasPreview)
            {
                _source = "preview";
                _phase = LightingDebug.PreviewPhase;
                _progress = LightingDebug.PreviewProgress;
            }
            else if (cycleReady)
            {
                _source = "cycle";
                _phase = cycle.Phase;
                _progress = cycle.PhaseProgress01;
            }
            else
            {
                // Fuera de partida: perfil fijo, astro en su posición de mitad de fase.
                _source = "fallback";
                var p = config.fallback != null ? config.fallback : config.day;
                _phase = DayNightPhase.Day;
                _progress = 0.5f;
                _blend = 0f;
                _state = LightingState.From(p);
                _elevation = p.elevation;
                _azimuth = p.azimuth;
                return;
            }

            // Colores: fase actual -> siguiente
            var current = config.ForPhase(_phase);
            var next = config.ForPhase(DayNightConfig.Next(_phase));
            _blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(current.blendToNextFrom, 1f, _progress));
            _state = LightingState.Lerp(LightingState.From(current), LightingState.From(next), _blend);

            // F4-04: perfiles de la zona del faro, mezcla al cruzar el borde y banco de Bruma (ZoneDirector, local)
            _zoneMix = 0f;
            _zoneBank = 0f;
            var zones = Zones.ZoneDirector.Instance;
            if (zones != null && zones.EvaluateVisual(config, out var zone))
            {
                _zoneMix = zone.Mix;
                _zoneBank = zone.Bank;
                var from = zone.From != null ? zone.From : config;
                var to = zone.To != null ? zone.To : from;
                if (from != config || to != config)
                {
                    var a = PhaseState(from);
                    _state = to == from || _zoneMix <= 0f ? a : LightingState.Lerp(a, PhaseState(to), _zoneMix);
                }
                if (_zoneBank > 0f)
                {
                    ApplyBank(ref _state, zone);
                }
            }

            // Sol / luna con el tiempo del ciclo
            if (durations != null && durations.CycleSeconds > 0f)
            {
                var time = durations.SecondsBefore(_phase) + _progress * durations.PhaseSeconds(_phase);
                EvaluateCelestial(durations, time, out _elevation, out _azimuth);
            }
            else
            {
                _elevation = current.elevation;
                _azimuth = current.azimuth;
            }
        }

        // Posición del astro en el segundo "time" del ciclo (0 = empieza el amanecer).
        // Puntos clave: la mitad de cada fase (altura y rumbo del perfil de esa fase).
        private void EvaluateCelestial(DayNightConfig durations, float time, out float elevation, out float azimuth)
        {
            var total = durations.CycleSeconds;
            // Segmento entre la mitad de la fase "a" y la de la siguiente
            var a = DayNightPhase.Night;
            for (var p = DayNightPhase.Dawn; p <= DayNightPhase.Night; p++)
            {
                if (time >= Mid(durations, p))
                {
                    a = p;
                }
            }
            var b = DayNightConfig.Next(a);
            var startA = Mid(durations, a);
            var startB = Mid(durations, b);
            var boundary = durations.SecondsBefore(b);
            if (b == DayNightPhase.Dawn)
            {
                // Noche -> amanecer: cruza el fin del ciclo
                startB += total;
                boundary = total;
                if (time < startA)
                {
                    time += total;
                }
            }

            var pa = config.ForPhase(a);
            var pb = config.ForPhase(b);
            var u = Mathf.InverseLerp(startA, startB, time);
            azimuth = Mathf.LerpAngle(pa.azimuth, pb.azimuth, u);
            if (azimuth < 0f) azimuth += 360f;

            if (pa.body == pb.body)
            {
                elevation = Mathf.Lerp(pa.elevation, pb.elevation, Mathf.SmoothStep(0f, 1f, u));
            }
            else if (time < boundary)
            {
                // El astro de "a" se pone en el límite de las fases
                elevation = Mathf.Lerp(pa.elevation, 0f, Mathf.InverseLerp(startA, boundary, time));
            }
            else
            {
                // El astro de "b" sale desde el horizonte
                elevation = Mathf.Lerp(0f, pb.elevation, Mathf.InverseLerp(boundary, startB, time));
            }
        }

        // Estado de una config de zona en la fase y el progreso actuales (misma mezcla fase -> siguiente).
        private LightingState PhaseState(DayNightLightingConfig source)
        {
            var current = source.ForPhase(_phase);
            var next = source.ForPhase(DayNightConfig.Next(_phase));
            var blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(current.blendToNextFrom, 1f, _progress));
            return LightingState.Lerp(LightingState.From(current), LightingState.From(next), blend);
        }

        // Banco de Bruma del borde de la zona: la niebla se acerca y se agrisa, el horizonte desaparece en ella.
        private static void ApplyBank(ref LightingState s, in Zones.ZoneVisual zone)
        {
            var w = Mathf.Clamp01(zone.Bank);
            var bankColor = Color.Lerp(s.FogColor, zone.BankColor, zone.BankColorMix);
            s.FogColor = Color.Lerp(s.FogColor, bankColor, w);
            s.FogStart = Mathf.Lerp(s.FogStart, zone.BankRange.x, w);
            s.FogEnd = Mathf.Lerp(s.FogEnd, Mathf.Max(zone.BankRange.x + 1f, zone.BankRange.y), w);
            s.SkyHorizon = Color.Lerp(s.SkyHorizon, s.FogColor, w * zone.BankSky);
            s.SkyZenith = Color.Lerp(s.SkyZenith, s.FogColor, w * zone.BankSky * 0.6f);
            s.SkyDiscGlow = Mathf.Lerp(s.SkyDiscGlow, 0f, w * 0.7f);
        }

        // Mezcla de zona y banco de Bruma del último frame (depuración).
        public float ZoneMix => _zoneMix;
        public float ZoneBank => _zoneBank;

        private static float Mid(DayNightConfig durations, DayNightPhase phase) =>
            durations.SecondsBefore(phase) + durations.PhaseSeconds(phase) * 0.5f;

        // ---------- Aplicar ----------

        private void Apply()
        {
            ref var s = ref _state;

            if (mainLight != null)
            {
                var fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elevation / Mathf.Max(0.01f, config.horizonFadeDegrees)));
                _effectiveIntensity = s.LightIntensity * fade;
                mainLight.color = s.LightColor;
                mainLight.intensity = _effectiveIntensity;
                mainLight.shadowStrength = s.ShadowStrength;
                mainLight.transform.rotation = Quaternion.Euler(_elevation, _azimuth, 0f);
            }

            // Ambiente por gradiente: la intensidad se aplica en lineal
            RenderSettings.ambientSkyColor = Scale(s.AmbientSky, s.AmbientIntensity);
            RenderSettings.ambientEquatorColor = Scale(s.AmbientEquator, s.AmbientIntensity);
            RenderSettings.ambientGroundColor = Scale(s.AmbientGround, s.AmbientIntensity);

            RenderSettings.fogColor = s.FogColor;
            RenderSettings.fogStartDistance = s.FogStart;
            RenderSettings.fogEndDistance = Mathf.Max(s.FogStart + 0.1f, s.FogEnd);

            if (_skyInstance != null)
            {
                _skyInstance.SetColor(ZenithId, s.SkyZenith);
                _skyInstance.SetColor(HorizonId, s.SkyHorizon);
                _skyInstance.SetColor(SkyFogId, s.FogColor);
                _skyInstance.SetColor(SunColorId, s.SkyDiscColor);
                _skyInstance.SetFloat(SunSizeId, s.SkyDiscSize);
                _skyInstance.SetFloat(SunGlowId, s.SkyDiscGlow);
            }

            if (_waterInstance != null)
            {
                _waterInstance.SetColor(ShallowId, s.WaterShallow);
                _waterInstance.SetColor(DeepId, s.WaterDeep);
                _waterInstance.SetColor(FoamId, s.WaterFoam);
                _waterInstance.SetFloat(SpecId, s.WaterSpecular);
            }

            if (_colorAdjustments != null)
            {
                _colorAdjustments.postExposure.Override(s.PostExposure);
                _colorAdjustments.colorFilter.Override(s.ColorFilter);
                _colorAdjustments.saturation.Override(s.Saturation);
            }
        }

        private static Color Scale(Color srgb, float intensity)
        {
            if (Mathf.Approximately(intensity, 1f))
            {
                return srgb;
            }
            var linear = srgb.linear * intensity;
            linear.a = 1f;
            return linear.gamma;
        }

        // ---------- Tomar y soltar la escena ----------

        private void ResolveReferences()
        {
            if (mainLight == null)
            {
                mainLight = RenderSettings.sun;
            }
            if (volume == null)
            {
                volume = FindAnyObjectByType<Volume>();
            }
            if (waterRenderer == null)
            {
                var sea = FindAnyObjectByType<SeaSurface>();
                if (sea != null)
                {
                    waterRenderer = sea.GetComponentInChildren<Renderer>();
                }
            }
        }

        private void TakeOver()
        {
            if (_active)
            {
                return;
            }
            _active = true;

            _fog = RenderSettings.fog;
            _fogMode = RenderSettings.fogMode;
            _fogColor = RenderSettings.fogColor;
            _fogStart = RenderSettings.fogStartDistance;
            _fogEnd = RenderSettings.fogEndDistance;
            _ambientMode = RenderSettings.ambientMode;
            _ambientLight = RenderSettings.ambientLight;
            _ambientSky = RenderSettings.ambientSkyColor;
            _ambientEquator = RenderSettings.ambientEquatorColor;
            _ambientGround = RenderSettings.ambientGroundColor;
            _savedSettings = true;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = AmbientMode.Trilight;

            if (mainLight != null)
            {
                _lightColor = mainLight.color;
                _lightIntensity = mainLight.intensity;
                _lightShadowStrength = mainLight.shadowStrength;
                _lightRotation = mainLight.transform.rotation;
            }

            _skySource = RenderSettings.skybox;
            if (_skySource != null && _skySource.HasProperty(ZenithId))
            {
                _skyInstance = new Material(_skySource) { name = _skySource.name + " (DayNight)", hideFlags = HideFlags.DontSave };
                RenderSettings.skybox = _skyInstance;
            }
            else if (_skySource != null)
            {
                Debug.LogWarning("[Lighting] El skybox no es Skybox Gradient: no se tiñe el cielo.", this);
            }

            if (waterRenderer != null)
            {
                _waterSource = waterRenderer.sharedMaterial;
                if (_waterSource != null && _waterSource.HasProperty(ShallowId))
                {
                    _waterInstance = new Material(_waterSource) { name = _waterSource.name + " (DayNight)", hideFlags = HideFlags.DontSave };
                    waterRenderer.sharedMaterial = _waterInstance;
                }
            }

            // Post-procesado: solo en Play (Volume.profile instancia el perfil; en edición se guardaría en la escena)
            if (volume != null && Application.isPlaying)
            {
                _volumeInstance = volume.profile;
                if (!_volumeInstance.TryGet(out _colorAdjustments))
                {
                    _colorAdjustments = _volumeInstance.Add<ColorAdjustments>();
                }
            }
        }

        private void Restore()
        {
            if (!_active)
            {
                return;
            }
            _active = false;

            if (_savedSettings)
            {
                RenderSettings.fog = _fog;
                RenderSettings.fogMode = _fogMode;
                RenderSettings.fogColor = _fogColor;
                RenderSettings.fogStartDistance = _fogStart;
                RenderSettings.fogEndDistance = _fogEnd;
                RenderSettings.ambientMode = _ambientMode;
                RenderSettings.ambientLight = _ambientLight;
                RenderSettings.ambientSkyColor = _ambientSky;
                RenderSettings.ambientEquatorColor = _ambientEquator;
                RenderSettings.ambientGroundColor = _ambientGround;
                _savedSettings = false;
            }

            if (mainLight != null)
            {
                mainLight.color = _lightColor;
                mainLight.intensity = _lightIntensity;
                mainLight.shadowStrength = _lightShadowStrength;
                mainLight.transform.rotation = _lightRotation;
            }

            if (_skyInstance != null)
            {
                if (RenderSettings.skybox == _skyInstance)
                {
                    RenderSettings.skybox = _skySource;
                }
                DestroySafe(_skyInstance);
                _skyInstance = null;
            }

            if (_waterInstance != null)
            {
                if (waterRenderer != null && waterRenderer.sharedMaterial == _waterInstance)
                {
                    waterRenderer.sharedMaterial = _waterSource;
                }
                DestroySafe(_waterInstance);
                _waterInstance = null;
            }

            if (_volumeInstance != null)
            {
                if (volume != null)
                {
                    volume.profile = null; // vuelve a usar sharedProfile
                }
                foreach (var component in _volumeInstance.components)
                {
                    DestroySafe(component);
                }
                DestroySafe(_volumeInstance);
                _volumeInstance = null;
                _colorAdjustments = null;
            }
        }

        private static void DestroySafe(Object obj)
        {
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
