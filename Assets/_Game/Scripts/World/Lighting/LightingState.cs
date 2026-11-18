using UnityEngine;

namespace FaroALaDeriva.World.Lighting
{
    // Valores de luz ya mezclados que se aplican a la escena (struct: sin asignaciones por frame).
    // Colores en sRGB; la mezcla de colores se hace en sRGB (oscurece y aclara de forma más pareja a la vista).
    public struct LightingState
    {
        public Color LightColor;
        public float LightIntensity;
        public float ShadowStrength;

        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        public float AmbientIntensity;

        public Color FogColor;
        public float FogStart;
        public float FogEnd;

        public Color SkyZenith;
        public Color SkyHorizon;
        public Color SkyDiscColor;
        public float SkyDiscSize;
        public float SkyDiscGlow;

        public Color WaterShallow;
        public Color WaterDeep;
        public Color WaterFoam;
        public float WaterSpecular;

        public float PostExposure;
        public Color ColorFilter;
        public float Saturation;

        public static LightingState From(LightingProfile p)
        {
            return new LightingState
            {
                LightColor = p.lightColor,
                LightIntensity = p.lightIntensity,
                ShadowStrength = p.shadowStrength,
                AmbientSky = p.ambientSky,
                AmbientEquator = p.ambientEquator,
                AmbientGround = p.ambientGround,
                AmbientIntensity = p.ambientIntensity,
                FogColor = p.fogColor,
                FogStart = p.fogStart,
                FogEnd = p.fogEnd,
                SkyZenith = p.skyZenith,
                SkyHorizon = p.skyHorizon,
                SkyDiscColor = p.skyDiscColor,
                SkyDiscSize = p.skyDiscSize,
                SkyDiscGlow = p.skyDiscGlow,
                WaterShallow = p.waterShallow,
                WaterDeep = p.waterDeep,
                WaterFoam = p.waterFoam,
                WaterSpecular = p.waterSpecular,
                PostExposure = p.postExposure,
                ColorFilter = p.colorFilter,
                Saturation = p.saturation
            };
        }

        public static LightingState Lerp(in LightingState a, in LightingState b, float t)
        {
            return new LightingState
            {
                LightColor = Color.Lerp(a.LightColor, b.LightColor, t),
                LightIntensity = Mathf.Lerp(a.LightIntensity, b.LightIntensity, t),
                ShadowStrength = Mathf.Lerp(a.ShadowStrength, b.ShadowStrength, t),
                AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t),
                AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t),
                AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t),
                AmbientIntensity = Mathf.Lerp(a.AmbientIntensity, b.AmbientIntensity, t),
                FogColor = Color.Lerp(a.FogColor, b.FogColor, t),
                FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t),
                FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t),
                SkyZenith = Color.Lerp(a.SkyZenith, b.SkyZenith, t),
                SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, t),
                SkyDiscColor = Color.Lerp(a.SkyDiscColor, b.SkyDiscColor, t),
                SkyDiscSize = Mathf.Lerp(a.SkyDiscSize, b.SkyDiscSize, t),
                SkyDiscGlow = Mathf.Lerp(a.SkyDiscGlow, b.SkyDiscGlow, t),
                WaterShallow = Color.Lerp(a.WaterShallow, b.WaterShallow, t),
                WaterDeep = Color.Lerp(a.WaterDeep, b.WaterDeep, t),
                WaterFoam = Color.Lerp(a.WaterFoam, b.WaterFoam, t),
                WaterSpecular = Mathf.Lerp(a.WaterSpecular, b.WaterSpecular, t),
                PostExposure = Mathf.Lerp(a.PostExposure, b.PostExposure, t),
                ColorFilter = Color.Lerp(a.ColorFilter, b.ColorFilter, t),
                Saturation = Mathf.Lerp(a.Saturation, b.Saturation, t)
            };
        }
    }
}
