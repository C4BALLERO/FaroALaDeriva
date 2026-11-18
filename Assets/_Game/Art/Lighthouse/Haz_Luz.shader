// Faro a la Deriva - F3-01. Haz de luz del faro (style.md 1.4: nucleo #FFD34D 5,5-7,5, borde #FFB830 4-5).
// Cono aditivo sin iluminacion, sin sombras y sin escribir profundidad (barato: una pasada, sin texturas).
// Brillo suave: mas fuerte donde la superficie mira a la camara (centro del cono) y se apaga hacia la silueta,
// a lo largo del cono (UV.y = 0 en la linterna, 1 al final) y muy cerca de la camara (por si la atraviesa).
// Color de vertice R = nucleo (1 = color del nucleo puro). La niebla lineal de escena lo atenua (_FogFade).
// _Fade lo anima LightBeamVisual en una instancia del material (encendido/apagado, combustible bajo).
// Compatible con el SRP Batcher (todo en UnityPerMaterial).
Shader "FaroALaDeriva/Haz de Luz"
{
    Properties
    {
        _CoreColor ("Nucleo", Color) = (1, 0.827, 0.302, 1)          // #FFD34D
        _CoreIntensity ("Intensidad del nucleo (HDR, 5.5-7.5)", Range(0, 10)) = 6.5
        _EdgeColor ("Borde", Color) = (1, 0.722, 0.188, 1)           // #FFB830
        _EdgeIntensity ("Intensidad del borde (HDR, 4-5)", Range(0, 10)) = 4.5
        _Opacity ("Opacidad general", Range(0, 1)) = 0.12
        _Fade ("Encendido (0-1, lo anima el codigo)", Range(0, 1)) = 1
        _SoftPower ("Suavidad de la silueta", Range(0.25, 8)) = 1.5
        _LengthFalloff ("Atenuacion a lo largo (0 = ninguna)", Range(0, 1)) = 1
        _LengthPower ("Curva de la atenuacion a lo largo", Range(0.25, 4)) = 1.2
        _ApexFade ("Fundido junto a la linterna (fraccion del largo)", Range(0.001, 0.3)) = 0.03
        _NearFadeStart ("Fundido cerca de la camara: inicio (m)", Float) = 0.5
        _NearFadeRange ("Fundido cerca de la camara: ancho (m)", Float) = 4
        _FogFade ("Cuanto lo apaga la niebla de escena", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Haz"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half _CoreIntensity;
                half4 _EdgeColor;
                half _EdgeIntensity;
                half _Opacity;
                half _Fade;
                half _SoftPower;
                half _LengthFalloff;
                half _LengthPower;
                half _ApexFade;
                float _NearFadeStart;
                float _NearFadeRange;
                half _FogFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half core : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.core = input.color.r;
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half ndv = saturate(abs(dot(normalize(input.normalWS), viewDir)));
                half soft = pow(ndv, _SoftPower);

                half len = saturate(input.uv.y);
                half along = pow(1.0h - len, _LengthPower) * smoothstep(0.0h, _ApexFade, len);
                along = lerp(1.0h, along, _LengthFalloff);

                float camDistance = distance(_WorldSpaceCameraPos, input.positionWS);
                half near = saturate((camDistance - _NearFadeStart) / max(_NearFadeRange, 0.01));

                half3 edge = _EdgeColor.rgb * _EdgeIntensity;
                half3 core = _CoreColor.rgb * _CoreIntensity;
                half3 color = lerp(lerp(edge, core, soft), core, input.core);

                half amount = soft * along * near * _Opacity * _Fade;
                color *= amount;
                // Aditivo: la niebla funde hacia negro (no suma su color)
                half3 fogged = MixFogColor(color, half3(0, 0, 0), input.fogFactor);
                color = lerp(color, fogged, _FogFade);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
