using UnityEngine;

namespace FaroALaDeriva.World
{
    // Altura del mar para gameplay (flotación del faro, botes): reproduce las 3 olas senoidales de
    // Water_Stylized.shader SIN el aplanado por distancia a cámara, en función del tiempo de red.
    // Los parámetros salen del material del agua (fuente única); los registra SeaSurface.
    // También publica el tiempo del mar al shader (_SeaTime) para que el agua de todas las instancias
    // esté en fase con lo que flota en ella.
    public static class SeaWaves
    {
        private const double Gravity = 9.81;
        private const double TwoPi = 6.283185307179586;

        private static readonly int WaveAId = Shader.PropertyToID("_WaveA");
        private static readonly int WaveBId = Shader.PropertyToID("_WaveB");
        private static readonly int WaveCId = Shader.PropertyToID("_WaveC");
        private static readonly int WaveSpeedId = Shader.PropertyToID("_WaveSpeed");
        private static readonly int SeaTimeId = Shader.PropertyToID("_SeaTime");
        private static readonly int SeaTimeOverrideId = Shader.PropertyToID("_SeaTimeOverride");

        // Una ola precalculada: dirección unitaria, amplitud, número de onda y velocidad de fase.
        private struct Wave
        {
            public double DirX, DirZ, Amplitude, K, PhaseSpeed;
        }

        private static readonly Wave[] Waves = new Wave[3];
        private static double _speed;

        // Sin material registrado el mar es plano (altura 0).
        public static bool IsConfigured { get; private set; }

        // Solo visual: si el shader va con el tiempo de red y cuál fue el último publicado (s).
        // Sirve para medir el agua tal como se dibuja (p. ej. que la cámara no se meta bajo las olas).
        public static bool HasShaderTime { get; private set; }
        public static double ShaderTime { get; private set; }

        // Lee las olas del material del agua (mismas fórmulas que WaveHeight del shader).
        public static void Configure(Material water)
        {
            if (water == null || !water.HasProperty(WaveAId))
            {
                IsConfigured = false;
                return;
            }
            Waves[0] = MakeWave(water.GetVector(WaveAId));
            Waves[1] = MakeWave(water.GetVector(WaveBId));
            Waves[2] = MakeWave(water.GetVector(WaveCId));
            _speed = water.GetFloat(WaveSpeedId);
            IsConfigured = true;
        }

        public static void Clear()
        {
            IsConfigured = false;
        }

        // Altura del mar (m, sobre el nivel medio) en un punto del mundo en el instante seaTime (s de red).
        public static float Height(float x, float z, double seaTime)
        {
            if (!IsConfigured)
            {
                return 0f;
            }
            var t = seaTime * _speed;
            var h = 0.0;
            for (var i = 0; i < Waves.Length; i++)
            {
                var w = Waves[i];
                h += w.Amplitude * System.Math.Sin(w.K * (w.DirX * x + w.DirZ * z - w.PhaseSpeed * t));
            }
            return (float)h;
        }

        // Fija el tiempo del agua en todos los materiales que usan Water_Stylized (solo visual, local).
        public static void PublishShaderTime(double seaTime)
        {
            Shader.SetGlobalFloat(SeaTimeId, (float)seaTime);
            Shader.SetGlobalFloat(SeaTimeOverrideId, 1f);
            ShaderTime = seaTime;
            HasShaderTime = true;
        }

        // Vuelve al reloj local del shader (_Time.y): sin red o al salir de Play.
        public static void ReleaseShaderTime()
        {
            Shader.SetGlobalFloat(SeaTimeOverrideId, 0f);
            HasShaderTime = false;
        }

        // w = (dir X, dir Z, amplitud m, longitud m), igual que en el shader.
        private static Wave MakeWave(Vector4 w)
        {
            var dx = w.x + 1e-5;
            var dz = w.y + 1e-5;
            var len = System.Math.Sqrt(dx * dx + dz * dz);
            var k = TwoPi / System.Math.Max(w.w, 0.01);
            return new Wave
            {
                DirX = dx / len,
                DirZ = dz / len,
                Amplitude = w.z,
                K = k,
                PhaseSpeed = System.Math.Sqrt(Gravity / k)
            };
        }
    }
}
