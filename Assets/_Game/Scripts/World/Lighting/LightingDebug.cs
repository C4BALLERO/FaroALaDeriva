using FaroALaDeriva.DayNight;
using UnityEngine;

namespace FaroALaDeriva.World.Lighting
{
    // Herramientas de prueba de la luz por fase (F2-12). Para "script eval" del Unity CLI, en Play:
    //   FaroALaDeriva.World.Lighting.LightingDebug.Preview(3, 0.5f)        // fija Noche al 50 % (0 Dawn, 1 Day, 2 Dusk, 3 Night)
    //   FaroALaDeriva.World.Lighting.LightingDebug.Preview("Dusk", 0.2f)   // igual, por nombre
    //   FaroALaDeriva.World.Lighting.LightingDebug.Release()               // vuelve a seguir el ciclo
    //   FaroALaDeriva.World.Lighting.LightingDebug.Dump()                  // valores aplicados ahora (luz, niebla, ambiente...)
    //   FaroALaDeriva.World.Lighting.LightingDebug.StartRecording()        // graba cada frame...
    //   FaroALaDeriva.World.Lighting.LightingDebug.StopRecording()         // ...y dice el mayor salto entre frames
    // La vista previa es local (solo esta instancia) y no toca el ciclo en red. Funciona también sin ciclo
    // (Mar abierta sin sesión). Para ver un ciclo entero en ~30 s: CycleDebug.SetSpeed(30) en el host.
    public static class LightingDebug
    {
        public static bool HasPreview { get; private set; }
        public static DayNightPhase PreviewPhase { get; private set; }
        public static float PreviewProgress { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HasPreview = false;
            IsRecording = false;
            s_count = 0;
        }

        // ---------- Grabación: busca saltos de un frame a otro (p. ej. al cambiar de fase) ----------
        //   LightingDebug.StartRecording()  ...  LightingDebug.StopRecording()   // informe de los mayores saltos

        private const int MaxSamples = 16384;

        private struct Sample
        {
            public int Frame;
            public DayNightPhase Phase;
            public float Progress, Elevation, Intensity, FogStart, FogEnd;
            public Color Light, Fog, Ambient, Zenith, Water;
        }

        private static Sample[] s_samples;
        private static int s_count;
        public static bool IsRecording { get; private set; }

        public static string StartRecording()
        {
            if (s_samples == null) s_samples = new Sample[MaxSamples];
            s_count = 0;
            IsRecording = true;
            return $"grabando (máx. {MaxSamples} frames)";
        }

        // Lo llama DayNightLighting después de aplicar (solo mientras se graba).
        internal static void Record(DayNightLighting l)
        {
            if (s_count >= MaxSamples)
            {
                IsRecording = false;
                return;
            }
            var s = l.Current;
            s_samples[s_count++] = new Sample
            {
                Frame = Time.frameCount,
                Phase = l.CurrentPhase,
                Progress = l.CurrentPhaseProgress,
                Elevation = l.CurrentElevation,
                Intensity = l.CurrentLightIntensity,
                FogStart = s.FogStart,
                FogEnd = s.FogEnd,
                Light = s.LightColor,
                Fog = s.FogColor,
                Ambient = s.AmbientSky,
                Zenith = s.SkyZenith,
                Water = s.WaterShallow
            };
        }

        public static string StopRecording()
        {
            IsRecording = false;
            if (s_count < 2) return "sin muestras";
            var sb = new System.Text.StringBuilder();
            var phases = 0;
            float worst = 0f, worstAtChange = 0f;
            int worstIndex = 1;
            for (var i = 1; i < s_count; i++)
            {
                var d = Delta(s_samples[i - 1], s_samples[i]);
                var change = s_samples[i].Phase != s_samples[i - 1].Phase;
                if (change)
                {
                    phases++;
                    worstAtChange = Mathf.Max(worstAtChange, d);
                    sb.Append($"\n  cambio {s_samples[i - 1].Phase}({s_samples[i - 1].Progress:0.000}) -> {s_samples[i].Phase}({s_samples[i].Progress:0.000}) frame {s_samples[i].Frame}: salto {d:0.0000}");
                }
                if (d > worst)
                {
                    worst = d;
                    worstIndex = i;
                }
            }
            var a = s_samples[worstIndex - 1];
            var b = s_samples[worstIndex];
            return $"{s_count} frames ({s_samples[0].Frame}-{s_samples[s_count - 1].Frame}), {phases} cambios de fase. " +
                   $"Salto máximo por frame {worst:0.0000} en frame {b.Frame} ({a.Phase} {a.Progress:0.000} -> {b.Phase} {b.Progress:0.000}); " +
                   $"máximo en un cambio de fase {worstAtChange:0.0000}. (Salto = mayor cambio entre canales de color 0-1, " +
                   $"intensidad, altura/90°, niebla/250 m.)" + sb;
        }

        private static float Delta(in Sample a, in Sample b)
        {
            var d = Mathf.Abs(a.Intensity - b.Intensity);
            d = Mathf.Max(d, Mathf.Abs(a.Elevation - b.Elevation) / 90f);
            d = Mathf.Max(d, Mathf.Abs(a.FogStart - b.FogStart) / 250f);
            d = Mathf.Max(d, Mathf.Abs(a.FogEnd - b.FogEnd) / 250f);
            d = Mathf.Max(d, ColorDelta(a.Light, b.Light));
            d = Mathf.Max(d, ColorDelta(a.Fog, b.Fog));
            d = Mathf.Max(d, ColorDelta(a.Ambient, b.Ambient));
            d = Mathf.Max(d, ColorDelta(a.Zenith, b.Zenith));
            d = Mathf.Max(d, ColorDelta(a.Water, b.Water));
            return d;
        }

        private static float ColorDelta(Color a, Color b) =>
            Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)));

        public static string Preview(int phase, float progress)
        {
            if (phase < 0 || phase >= DayNightConfig.PhaseCount) return "fase no válida (0..3)";
            return Preview((DayNightPhase)phase, progress);
        }

        public static string Preview(string phase, float progress)
        {
            if (!System.Enum.TryParse(phase, true, out DayNightPhase parsed)) return "fase no válida: " + phase;
            return Preview(parsed, progress);
        }

        public static string Preview(DayNightPhase phase, float progress)
        {
            HasPreview = true;
            PreviewPhase = phase;
            PreviewProgress = Mathf.Clamp01(progress);
            var lighting = DayNightLighting.Instance;
            return lighting != null
                ? $"vista previa: {phase} {PreviewProgress:0.00}"
                : $"vista previa guardada ({phase} {PreviewProgress:0.00}), pero no hay DayNightLighting activo (¿Play con Mar?)";
        }

        public static string Release()
        {
            HasPreview = false;
            return "vista previa soltada: la luz sigue el ciclo";
        }

        public static string Dump()
        {
            var l = DayNightLighting.Instance;
            if (l == null) return "sin DayNightLighting activo";
            var s = l.Current;
            return $"[{l.CurrentSource}] {l.CurrentPhase} {l.CurrentPhaseProgress:0.000} mezcla {l.CurrentBlend:0.000} · " +
                   $"astro alt {l.CurrentElevation:0.0}° rumbo {l.CurrentAzimuth:0.0}° · " +
                   $"luz #{ColorUtility.ToHtmlStringRGB(s.LightColor)} x{l.CurrentLightIntensity:0.000} (perfil {s.LightIntensity:0.000}) sombra {s.ShadowStrength:0.00} · " +
                   $"ambiente #{ColorUtility.ToHtmlStringRGB(RenderSettings.ambientSkyColor)}/#{ColorUtility.ToHtmlStringRGB(RenderSettings.ambientEquatorColor)}/#{ColorUtility.ToHtmlStringRGB(RenderSettings.ambientGroundColor)} · " +
                   $"niebla #{ColorUtility.ToHtmlStringRGB(RenderSettings.fogColor)} {RenderSettings.fogStartDistance:0.0}-{RenderSettings.fogEndDistance:0.0} m · " +
                   $"cielo #{ColorUtility.ToHtmlStringRGB(s.SkyZenith)}/#{ColorUtility.ToHtmlStringRGB(s.SkyHorizon)} · " +
                   $"agua #{ColorUtility.ToHtmlStringRGB(s.WaterShallow)}/#{ColorUtility.ToHtmlStringRGB(s.WaterDeep)}/#{ColorUtility.ToHtmlStringRGB(s.WaterFoam)} · " +
                   $"post {s.PostExposure:0.00} EV filtro #{ColorUtility.ToHtmlStringRGB(s.ColorFilter)} sat {s.Saturation:0}";
        }
    }
}
