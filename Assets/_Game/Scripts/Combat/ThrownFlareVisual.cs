using System;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Solo visual, en todas las instancias (F4-10): coloca la bengala lanzada en Render con el estado de red de
    // ThrownFlare (sin NetworkTransform) y anima su luz y sus chispas.
    // Tiempo: vuelo y caída en el tiempo de render de la bengala (host: local; cliente: remoto, como los ecos), y una vez
    // caída sobre el faro, en el tiempo de render del faro (local) para que se quede pegada a la cubierta sin tirones.
    // Luz: apagada en vuelo (solo una chispa en la punta), fogonazo al encenderse, parpadeo suave mientras arde y fundido
    // al apagarse. Eventos estáticos para @audio y efectos: OnLanded, OnIgnited, OnBurnedOut (quien entra tarde no oye
    // un encendido antiguo: solo si fue hace menos de LateEventWindow s).
    [RequireComponent(typeof(ThrownFlare))]
    public class ThrownFlareVisual : NetworkBehaviour
    {
        [Tooltip("Modelo de la bengala (sin lógica ni colliders). Su hijo 'Tip' marca la llama.")]
        [SerializeField] private Transform model;
        [SerializeField] private Light flareLight;
        [Tooltip("Chispas mientras arde (espacio del mundo).")]
        [SerializeField] private ParticleSystem sparks;
        [Tooltip("Renderers de la llama (emisivos): se encienden al encenderse la bengala.")]
        [SerializeField] private Renderer[] flameRenderers = new Renderer[0];
        [Tooltip("Disco aditivo plano que marca el área encendida en el suelo o el agua (legible de noche).")]
        [SerializeField] private Transform areaGlow;

        // Todas las instancias: la bengala toca el suelo o el agua / se enciende / se apaga. Para audio y VFX.
        public static event Action<ThrownFlare> OnLanded;
        public static event Action<ThrownFlare> OnIgnited;
        public static event Action<ThrownFlare> OnBurnedOut;

        private const double LateEventWindow = 0.5;
        // Inclinación de la bengala ya caída (tumbada, con la punta un poco levantada)
        private static readonly Quaternion RestTilt = Quaternion.Euler(-12f, 0f, 0f);
        // Fracción de la intensidad en vuelo antes de encenderse (chispa de la mecha)
        private const float FuseGlow = 0.08f;
        private const float FlickerAmount = 0.12f;
        private const float FlickerSpeed = 13f;
        // Disco del área: diámetro = radio de juego × AreaGlowSize (la textura se apaga hacia el borde), y altura sobre el suelo
        private const float AreaGlowSize = 2.3f;
        private const float AreaGlowLift = 0.12f;

        private ThrownFlare _flare;
        private Transform _tip;
        private bool _landedShown;
        private bool _ignitedShown;
        private bool _burnedOutShown;
        private bool _flameOn;
        private Quaternion _restYaw = Quaternion.identity;

        private void Awake()
        {
            _flare = GetComponent<ThrownFlare>();
            _tip = model != null ? model.Find("Tip") : null;
            if (flareLight != null)
            {
                flareLight.intensity = 0f;
                flareLight.enabled = false;
            }
            _flameOn = true; // fuerza el apagado inicial
            SetFlame(false);
        }

        public override void Spawned()
        {
            var data = _flare.Data;
            if (flareLight != null && data != null)
            {
                flareLight.color = data.lightColor;
                flareLight.range = data.lightRange;
            }
            var flat = _flare.Velocity;
            flat.y = 0f;
            _restYaw = flat.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(flat) : Quaternion.identity;
            // Lo que ya pasó antes de entrar (tarde) no lanza eventos
            var now = RenderTime();
            _landedShown = _flare.Landed && now - _flare.LandTime > LateEventWindow;
            _ignitedShown = _flare.IgniteTick > 0 && now - _flare.IgniteTime > LateEventWindow;
            _burnedOutShown = _flare.IgniteTick > 0 && now > _flare.BurnEndTime + LateEventWindow;
            if (sparks != null)
            {
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            Render();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (flareLight != null)
            {
                flareLight.enabled = false;
            }
        }

        private double RenderTime() =>
            Object != null && Object.IsInSimulation ? Runner.LocalRenderTime : Runner.RemoteRenderTime;

        public override void Render()
        {
            var data = _flare.Data;
            if (data == null || Runner == null)
            {
                return;
            }
            var time = RenderTime();
            var platformTime = Runner.LocalRenderTime;
            var seaTime = SeaWaves.HasShaderTime ? SeaWaves.ShaderTime : platformTime;

            // Aún no lanzada en este instante (cliente: el tiempo remoto va detrás del tick del lanzamiento)
            var visible = time >= _flare.ThrowTime;
            if (model != null && model.gameObject.activeSelf != visible)
            {
                model.gameObject.SetActive(visible);
            }

            var landed = _flare.Landed && time >= _flare.LandTime;
            transform.position = _flare.PositionAtTime(time, platformTime, seaTime);
            if (landed)
            {
                transform.rotation = _restYaw * RestTilt;
                if (!_landedShown)
                {
                    _landedShown = true;
                    OnLanded?.Invoke(_flare);
                }
            }
            else
            {
                var v = _flare.FlightVelocity(time - _flare.ThrowTime);
                if (v.sqrMagnitude > 1e-4f)
                {
                    transform.rotation = Quaternion.LookRotation(v);
                }
            }

            var ignited = _flare.IgniteTick > 0 && time >= _flare.IgniteTime;
            var burnedOut = ignited && time >= _flare.BurnEndTime;
            if (ignited && !_ignitedShown)
            {
                _ignitedShown = true;
                OnIgnited?.Invoke(_flare);
            }
            if (burnedOut && !_burnedOutShown)
            {
                _burnedOutShown = true;
                OnBurnedOut?.Invoke(_flare);
            }

            var glow = UpdateLight(data, time, visible, ignited, burnedOut);
            UpdateAreaGlow(data, ignited && !burnedOut ? glow : 0f);
            var burning = ignited && !burnedOut;
            SetFlame(burning);
            if (sparks != null)
            {
                if (_tip != null)
                {
                    sparks.transform.position = _tip.position;
                }
                if (burning && !sparks.isEmitting)
                {
                    sparks.Play(true);
                }
                else if (!burning && sparks.isEmitting)
                {
                    sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        // Devuelve el factor de brillo (0 = apagada, 1 = normal) para el resto de efectos.
        private float UpdateLight(FlareData data, double time, bool visible, bool ignited, bool burnedOut)
        {
            float factor;
            if (!visible)
            {
                factor = 0f;
            }
            else if (!ignited)
            {
                factor = FuseGlow;
            }
            else
            {
                var since = (float)(time - _flare.IgniteTime);
                var left = (float)(_flare.BurnEndTime - time);
                var fade = Mathf.Max(0.05f, data.fadeSeconds);
                // Fogonazo al encender (×1,6 que baja a ×1), parpadeo y fundido final
                var flash = since < fade ? Mathf.Lerp(1.6f, 1f, since / fade) : 1f;
                var flicker = 1f + FlickerAmount * (Mathf.PerlinNoise((float)time * FlickerSpeed, Object.Id.Raw * 0.37f) - 0.5f) * 2f;
                factor = burnedOut ? 0f : flash * flicker * Mathf.Clamp01(left / fade);
            }
            if (flareLight == null)
            {
                return factor;
            }
            var intensity = data.lightIntensity * factor;
            flareLight.enabled = intensity > 0.01f;
            flareLight.intensity = intensity;
            if (_tip != null)
            {
                flareLight.transform.position = _tip.position + Vector3.up * 0.15f;
            }
            return factor;
        }

        private void UpdateAreaGlow(FlareData data, float factor)
        {
            if (areaGlow == null)
            {
                return;
            }
            var on = factor > 0.01f;
            if (areaGlow.gameObject.activeSelf != on)
            {
                areaGlow.gameObject.SetActive(on);
            }
            if (!on)
            {
                return;
            }
            // Plano y sin girar con la bengala; crece con el fogonazo y se apaga con ella
            areaGlow.SetPositionAndRotation(transform.position + Vector3.up * AreaGlowLift, Quaternion.Euler(90f, 0f, 0f));
            areaGlow.localScale = Vector3.one * (data.radius * AreaGlowSize * Mathf.Clamp(factor, 0f, 1.2f));
        }

        private void SetFlame(bool on)
        {
            if (on == _flameOn || flameRenderers == null)
            {
                return;
            }
            _flameOn = on;
            foreach (var r in flameRenderers)
            {
                if (r != null) r.enabled = on;
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Combat/RangedWeaponsBuilder.cs).
        public void EditorSetup(Transform newModel, Light newLight, ParticleSystem newSparks, Renderer[] newFlames, Transform newAreaGlow)
        {
            areaGlow = newAreaGlow;
            model = newModel;
            flareLight = newLight;
            sparks = newSparks;
            flameRenderers = newFlames;
        }
#endif
    }
}
