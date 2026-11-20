// Faro a la Deriva - F3-13. Material de Vela, el espiritu-luciernaga de la lampara (style.md 1.4 y 1.9).
// Sin iluminacion: Vela ES luz. Color HDR del cuerpo (#FFF1B0, intensidad 2,2-2,5) multiplicado por el color de
// vertice (RGB = cuanto brilla cada zona: cuerpo 1, alas ~0,5, ojos casi negros) y un borde mas calido (#FFD34D)
// hacia la silueta. Opaco (sin overdraw), sin sombras, niebla de escena limitada (_FogLimit) para que se vea
// como un punto de luz dentro de la niebla. Una sola variante: sin propiedades animables (el brillo al hablar lo da
// la luz puntual y la escala, animadas por el Animator; nunca MaterialPropertyBlock).
// Compatible con el SRP Batcher (todo en UnityPerMaterial).
Shader "FaroALaDeriva/Vela Luz"
{
    Properties
    {
        _Color ("Cuerpo (color base)", Color) = (1, 0.945, 0.69, 1)    // #FFF1B0
        _Intensity ("Intensidad HDR (2.2-2.5)", Range(0, 3)) = 2.4
        _RimColor ("Borde calido", Color) = (1, 0.827, 0.302, 1)           // #FFD34D
        _RimPower ("Ancho del borde", Range(0.5, 8)) = 2
        _RimStrength ("Fuerza del borde", Range(0, 1)) = 0.6
        _FogLimit ("Mezcla maxima de niebla", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Intensity;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _FogLimit;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half ndv = saturate(abs(dot(normalize(input.normalWS), viewDir)));
                half rim = pow(1.0h - ndv, _RimPower) * _RimStrength;
                half3 col = lerp(_Color.rgb, _RimColor.rgb, rim) * input.color.rgb * _Intensity;
                half visibility = MixFogColor(half3(1, 1, 1), half3(0, 0, 0), input.fogFactor).r;
                half fog = min(1.0h - visibility, _FogLimit);
                return half4(lerp(col, unity_FogColor.rgb, fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            float4 vertDepth(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half fragDepth(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct AttributesDN { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct VaryingsDN { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            VaryingsDN vertDN(AttributesDN input)
            {
                VaryingsDN o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 fragDN(VaryingsDN input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5);
                    return half4(PackFloat2To888(oct), 0.0);
                #else
                    return half4(n, 0.0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
