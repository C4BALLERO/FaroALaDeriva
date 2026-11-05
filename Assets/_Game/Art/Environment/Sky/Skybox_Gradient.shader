// Faro a la Deriva - F1-05. Skybox de degradado plano (style.md 1.1).
// Cenit -> horizonte, con una banda del color de la niebla pegada al horizonte para que el borde del mar
// (ya cubierto por la niebla lineal) se funda con el cielo. Disco de sol suave sin pasar de 1 (no activa bloom).
Shader "FaroALaDeriva/Skybox Gradient"
{
    Properties
    {
        _ZenithColor ("Cenit", Color) = (0.3725, 0.7059, 0.7882, 1)    // #5FB4C9
        _HorizonColor ("Horizonte", Color) = (1, 0.6863, 0.4941, 1) // #FFAF7E: compensado para que en pantalla salga ~#F2C9A0 (ver docs/design/Mar.md)
        _FogColor ("Banda de niebla", Color) = (0.7882, 0.8392, 0.8627, 1) // #C9D6DC
        _HorizonFalloff ("Caida del horizonte (mas alto = franja calida mas fina)", Range(1, 16)) = 3.5
        _FogBandHeight ("Alto de la banda de niebla", Range(0, 0.3)) = 0
        _FogBandSoftness ("Suavidad de la banda", Range(0.001, 0.3)) = 0.02
        _SunColor ("Sol", Color) = (1, 0.8863, 0.7216, 1)              // #FFE2B8
        _SunSize ("Tamano del sol", Range(0.0005, 0.05)) = 0.006
        _SunGlow ("Halo del sol", Range(0, 1)) = 0.35
        _SunGlowPower ("Concentracion del halo", Range(1, 256)) = 24
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _FogColor;
                half _HorizonFalloff;
                half _FogBandHeight;
                half _FogBandSoftness;
                half4 _SunColor;
                half _SunSize;
                half _SunGlow;
                half _SunGlowPower;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                half up = saturate(d.y);
                // degradado en espacio sRGB. Melocoton y turquesa son casi complementarios: la mezcla pasa por gris,
                // asi que la franja calida se mantiene fina y pegada al horizonte (1 - (1 - y)^n).
                half t = 1.0h - pow(1.0h - up, _HorizonFalloff);
                half3 col = SRGBToLinear(lerp(LinearToSRGB(_HorizonColor.rgb), LinearToSRGB(_ZenithColor.rgb), t));

                // banda de niebla sobre el horizonte; por debajo, todo niebla
                half band = 1.0h - smoothstep(_FogBandHeight, _FogBandHeight + _FogBandSoftness, d.y);
                col = lerp(col, _FogColor.rgb, band);

                // sol: direccion de la luz principal de URP
                float3 sunDir = normalize(_MainLightPosition.xyz);
                half s = saturate(dot(d, sunDir));
                half glow = pow(s, _SunGlowPower) * _SunGlow * (1.0h - band);
                half disc = smoothstep(1.0h - _SunSize, 1.0h - _SunSize * 0.7h, s) * (1.0h - band);
                col = lerp(col, _SunColor.rgb, saturate(glow + disc));

                return half4(min(col, 0.95h), 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
