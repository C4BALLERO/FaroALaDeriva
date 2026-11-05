// Faro a la Deriva - F1-05. Agua low-poly estilizada (style.md 1.1, 2.1, 2.3).
// Colores planos, olas por desplazamiento de vertices en el shader (sin scripts), facetas por normal de cara
// (ddx/ddy), sombra del sol recibida, niebla lineal de URP. Compatible con el SRP Batcher.
// No proyecta sombra (no tiene pasada ShadowCaster).
// F1-06: el tiempo de las olas puede venir de la red (_SeaTime global, ver SeaWaves.cs); las formulas de
// WaveHeight estan duplicadas en SeaWaves.Height (sin aplanado): si se cambian aqui, cambiarlas alli.
Shader "FaroALaDeriva/Water Stylized"
{
    Properties
    {
        [Header(Color)]
        _ShallowColor ("Mar (cerca)", Color) = (0.1647, 0.6157, 0.6039, 1)   // #2A9D9A
        _DeepColor ("Mar profundo (lejos)", Color) = (0.1216, 0.4353, 0.4784, 1) // #1F6F7A
        _FoamColor ("Espuma", Color) = (0.9098, 0.9569, 0.9412, 1)           // #E8F4F0
        _DeepStart ("Color profundo desde (m)", Float) = 25
        _DeepEnd ("Color profundo hasta (m)", Float) = 150

        [Header(Olas)]
        _WaveA ("Ola A (dir X, dir Z, amplitud m, longitud m)", Vector) = (1, 0.35, 0.22, 21)
        _WaveB ("Ola B (dir X, dir Z, amplitud m, longitud m)", Vector) = (-0.45, 1, 0.13, 12)
        _WaveC ("Ola C (dir X, dir Z, amplitud m, longitud m)", Vector) = (0.75, -0.7, 0.07, 7)
        _WaveSpeed ("Velocidad de las olas", Range(0, 2)) = 0.55
        _WaveFadeNear ("Ola se apaga desde (x longitud)", Float) = 3
        _WaveFadeFar ("Ola plana desde (x longitud)", Float) = 9

        [Header(Facetas y luz)]
        _FacetBoost ("Contraste de facetas", Range(1, 6)) = 3
        _LightWrap ("Luz envolvente", Range(0, 1)) = 0.35
        _ShadowStrength ("Fuerza de la sombra recibida", Range(0, 1)) = 0.55
        _SpecStrength ("Destello del sol", Range(0, 1)) = 0.25
        _SpecPower ("Tamano del destello", Range(8, 256)) = 64

        [Header(Espuma)]
        _FoamHeight ("Altura de espuma (0-1 de la ola)", Range(0, 1)) = 0.55
        _FoamAmount ("Mezcla de espuma", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _FoamColor;
            float _DeepStart;
            float _DeepEnd;
            float4 _WaveA;
            float4 _WaveB;
            float4 _WaveC;
            float _WaveSpeed;
            float _WaveFadeNear;
            float _WaveFadeFar;
            half _FacetBoost;
            half _LightWrap;
            half _ShadowStrength;
            half _SpecStrength;
            half _SpecPower;
            half _FoamHeight;
            half _FoamAmount;
        CBUFFER_END

        // F1-06 (@red): reloj global del mar alimentado por el tiempo de red (SeaWaves.PublishShaderTime),
        // para que el agua de todas las instancias vaya en fase con el faro. Globales (fuera del CBUFFER):
        // si nadie los asigna (_SeaTimeOverride = 0) se sigue usando _Time.y como antes.
        float _SeaTime;
        float _SeaTimeOverride;

        // Una ola senoidal: w = (dir.x, dir.z, amplitud, longitud). Velocidad de fase de agua profunda.
        // Cada ola se apaga con la distancia a la camara en proporcion a su longitud: la malla es menos densa
        // lejos y una ola corta ahi solo produciria parpadeo (aliasing).
        float WaveHeight(float4 w, float2 xz, float t, float dist)
        {
            float2 d = normalize(w.xy + 1e-5);
            float L = max(w.w, 0.01);
            float k = 6.2831853 / L;
            float c = sqrt(9.81 / k);
            float fade = 1.0 - smoothstep(_WaveFadeNear * L, _WaveFadeFar * L, dist);
            return w.z * fade * sin(k * (dot(d, xz) - c * t));
        }

        // Altura del mar en un punto del mundo vista desde una distancia dada
        float SeaHeight(float2 xz, float dist)
        {
            float t = (_SeaTimeOverride > 0.5 ? _SeaTime : _Time.y) * _WaveSpeed;
            return WaveHeight(_WaveA, xz, t, dist) + WaveHeight(_WaveB, xz, t, dist) + WaveHeight(_WaveC, xz, t, dist);
        }

        // Desplaza el vertice en mundo; devuelve la altura normalizada (-1..1) para la espuma
        float3 DisplaceWS(float3 positionWS, out float heightNorm)
        {
            float dist = distance(positionWS.xz, _WorldSpaceCameraPos.xz);
            float h = SeaHeight(positionWS.xz, dist);
            float maxH = max(_WaveA.z + _WaveB.z + _WaveC.z, 1e-4);
            heightNorm = h / maxH;
            positionWS.y += h;
            return positionWS;
        }

        // Normal de cara (sombreado plano) a partir de las derivadas de la posicion
        float3 FlatNormal(float3 positionWS)
        {
            float3 n = normalize(cross(ddy(positionWS), ddx(positionWS)));
            return n.y < 0 ? -n : n;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float heightNorm : TEXCOORD1; // interpolada: el corte de la espuma sigue las crestas
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float h;
                float3 positionWS = DisplaceWS(TransformObjectToWorld(input.positionOS.xyz), h);
                o.positionWS = positionWS;
                o.heightNorm = h;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 n = FlatNormal(input.positionWS);
                // exagera la inclinacion de las facetas solo para la luz (estilo low-poly)
                float3 nShade = normalize(float3(n.x * _FacetBoost, n.y, n.z * _FacetBoost));
                float3 toCam = _WorldSpaceCameraPos - input.positionWS;
                float dist = length(toCam.xz);

                half3 baseCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(_DeepStart, _DeepEnd, dist));
                half foam = step(_FoamHeight, input.heightNorm) * _FoamAmount;
                baseCol = lerp(baseCol, _FoamColor.rgb, foam);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);
                half ndl = saturate((dot(nShade, mainLight.direction) + _LightWrap) / (1.0h + _LightWrap));
                half3 ambient = SampleSH(nShade);
                half3 col = baseCol * (ambient + mainLight.color * ndl * shadow);

                // destello escalonado del sol por faceta (facetas que brillan), sin pasar de 1 para no activar el bloom.
                // Se usa la direccion de la camara (no la del pixel) para que cada faceta brille entera o nada.
                float3 hv = normalize(mainLight.direction + normalize(UNITY_MATRIX_V[2].xyz));
                half spec = pow(saturate(dot(nShade, hv)), _SpecPower);
                spec = smoothstep(0.45h, 0.55h, spec) * _SpecStrength * shadow;
                col += mainLight.color * spec;

                col = min(col, 0.95h);
                col = MixFog(col, input.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertDepth(Attributes input)
            {
                Varyings o;
                float h;
                float3 positionWS = DisplaceWS(TransformObjectToWorld(input.positionOS.xyz), h);
                o.positionCS = TransformWorldToHClip(positionWS);
                return o;
            }

            half fragDepth(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vertDN(Attributes input)
            {
                Varyings o;
                float h;
                o.positionWS = DisplaceWS(TransformObjectToWorld(input.positionOS.xyz), h);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 fragDN(Varyings input) : SV_Target
            {
                float3 n = FlatNormal(input.positionWS);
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
