// Faro a la Deriva - F3-02. Material de niebla compartido por todos los ecos y jefes (style.md 1.5, 1.10, 2.3).
// Cuerpo casi negro y frio, borde fresnel del color del nucleo, nucleo emisivo HDR, bordes deshilachados con
// alpha clip + dither (opaco: sin overdraw ni problemas de orden) y ruido animado en el tiempo.
// Color de vertice: R = mascara del nucleo (1 = brilla), G = deshilachado extra (puntas, colas).
// Mallas sin color de vertice se verian todo nucleo: los modelos de ecos deben traerlo (negro por defecto).
// No proyecta ni recibe sombras (no tiene pasada ShadowCaster): los ecos son niebla y asi se ahorra.
// Limita la niebla de escena: maximo _FogLimitBody sobre el cuerpo y _FogLimitCore sobre el nucleo.
// Estados para la IA (animar en una instancia temporal del material, nunca con MaterialPropertyBlock):
//   _HitFlash (0-1) destello de golpe, _Stunned (0-1) aturdido, _Dissolve (0-1) morir.
// Compatible con el SRP Batcher (todo en UnityPerMaterial) y con Forward+ (bucle de luces por cluster).
Shader "FaroALaDeriva/Eco Niebla"
{
    Properties
    {
        [Header(Cuerpo)]
        _BodyColor ("Cuerpo", Color) = (0.0863, 0.1098, 0.1569, 1)        // #161C28
        _EdgeColor ("Borde / disolucion", Color) = (0.2275, 0.2902, 0.3882, 1) // #3A4A63
        _LightResponse ("Respuesta a la luz de escena", Range(0, 1)) = 0.35

        [Header(Nucleo)]
        _CoreColor ("Nucleo", Color) = (0.5608, 0.9412, 0.9608, 1)        // #8FF0F5
        _CoreIntensity ("Intensidad del nucleo (HDR, 1.6-2.0)", Range(0, 2.5)) = 1.8

        [Header(Borde fresnel)]
        _FresnelStrength ("Fresnel (fraccion del color del nucleo, 0.25-0.4)", Range(0, 1)) = 0.3
        _FresnelPower ("Ancho del fresnel", Range(0.5, 8)) = 2.5

        [Header(Bruma)]
        _FrayAmount ("Deshilachado de bordes", Range(0, 1)) = 0.5
        _NoiseScale ("Escala del ruido (1/m)", Float) = 6
        _NoiseSpeed ("Velocidad del ruido", Range(0, 3)) = 0.8
        _WobbleAmount ("Bamboleo de vertices (m)", Range(0, 0.1)) = 0.02

        [Header(Estados animables por la IA)]
        _HitFlash ("Destello de golpe (0-1)", Range(0, 1)) = 0
        _HitColor ("Color del destello", Color) = (0.7882, 0.8392, 0.8627, 1) // #C9D6DC
        _Stunned ("Aturdido (0-1)", Range(0, 1)) = 0
        _Dissolve ("Disolucion al morir (0-1)", Range(0, 1)) = 0
        _DissolveEdge ("Ancho del borde de disolucion", Range(0.01, 0.3)) = 0.08

        [Header(Niebla de escena)]
        _FogLimitBody ("Mezcla maxima de niebla sobre el cuerpo", Range(0, 1)) = 0.6
        _FogLimitCore ("Mezcla maxima de niebla sobre el nucleo", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BodyColor;
            half4 _EdgeColor;
            half _LightResponse;
            half4 _CoreColor;
            half _CoreIntensity;
            half _FresnelStrength;
            half _FresnelPower;
            half _FrayAmount;
            float _NoiseScale;
            float _NoiseSpeed;
            float _WobbleAmount;
            half _HitFlash;
            half4 _HitColor;
            half _Stunned;
            half _Dissolve;
            half _DissolveEdge;
            half _FogLimitBody;
            half _FogLimitCore;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
        };

        // Ruido de valor 3D barato (sin texturas)
        float Hash31(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }

        float ValueNoise(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = lerp(Hash31(i), Hash31(i + float3(1, 0, 0)), f.x);
            float b = lerp(Hash31(i + float3(0, 1, 0)), Hash31(i + float3(1, 1, 0)), f.x);
            float c = lerp(Hash31(i + float3(0, 0, 1)), Hash31(i + float3(1, 0, 1)), f.x);
            float d = lerp(Hash31(i + float3(0, 1, 1)), Hash31(i + float3(1, 1, 1)), f.x);
            return lerp(lerp(a, b, f.y), lerp(c, d, f.y), f.z);
        }

        // Desfase por objeto (posicion del objeto en el mundo): cada eco ondula distinto sin propiedades por instancia
        float3 ObjectSeed()
        {
            return UNITY_MATRIX_M._m03_m13_m23 * 0.37;
        }

        // Bamboleo de niebla: desplaza el vertice a lo largo de la normal. El nucleo no se mueve.
        float3 WobbleOS(Attributes input)
        {
            float t = _Time.y * _NoiseSpeed * (1.0 + _Stunned * 2.0);
            float3 p = input.positionOS.xyz * 3.0 + ObjectSeed();
            float w = sin(p.x * 2.1 + t * 2.3) * sin(p.y * 1.7 - t * 1.9) + sin(p.z * 2.6 + t * 1.3) * 0.5;
            float amount = _WobbleAmount * (0.4 + input.color.g) * (1.0 - input.color.r);
            return input.positionOS.xyz + input.normalOS * w * amount;
        }

        // Dither ordenado 4x4 (umbral 0-1 por pixel)
        static const half kBayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        half Bayer4(float2 pixel)
        {
            uint2 p = uint2(pixel) & 3u;
            return (kBayer4[p.y * 4 + p.x] + 0.5h) / 16.0h;
        }

        // Recorte comun a todas las pasadas (la profundidad debe coincidir con el color).
        // Devuelve el borde de disolucion (0-1) para pintarlo con el color del nucleo.
        half EcoClip(float3 positionOS, float3 normalWS, float3 positionWS, half4 vcolor, float2 pixel, out half fresnel)
        {
            float3 viewDir = normalize(GetWorldSpaceViewDir(positionWS));
            half ndv = saturate(abs(dot(normalize(normalWS), viewDir)));
            fresnel = pow(1.0h - ndv, _FresnelPower);

            float t = _Time.y * _NoiseSpeed;
            float3 seed = ObjectSeed();
            half n = ValueNoise(positionOS * _NoiseScale + seed + float3(0, -t, t * 0.5));

            // Deshilachado: solo cerca del contorno (fresnel), mas en las zonas marcadas en G (puntas, cola).
            // El interior queda solido y el nucleo nunca se recorta.
            half frayRaw = fresnel * (0.7h + 0.6h * vcolor.g) + vcolor.g * 0.1h;
            half fray = smoothstep(0.2h, 1.0h, frayRaw) * _FrayAmount * (1.0h - vcolor.r);
            half alpha = 1.0h - fray * (0.4h + 0.9h * n);

            // Disolucion al morir: ruido estatico de grano mayor
            half d = ValueNoise(positionOS * (_NoiseScale * 0.6) + seed * 3.1);
            d = d * 0.96h + 0.02h;
            clip(d - _Dissolve);
            clip(alpha - Bayer4(pixel));

            return (_Dissolve > 0.001h) ? (1.0h - saturate((d - _Dissolve) / _DissolveEdge)) : 0.0h;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half4 color : COLOR;
                float fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 posOS = WobbleOS(input);
                o.positionWS = TransformObjectToWorld(posOS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = input.positionOS.xyz;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half fresnel;
                half dissolveEdge = EcoClip(input.positionOS, input.normalWS, input.positionWS, input.color, input.positionCS.xy, fresnel);
                float3 n = normalize(input.normalWS);
                half core = input.color.r;

                // Luz de escena atenuada: el eco es oscuro de dia y de noche, solo se tine un poco
                Light mainLight = GetMainLight();
                half ndl = saturate(dot(n, mainLight.direction)) * 0.5h + 0.5h;
                half3 lighting = SampleSH(n) + mainLight.color * ndl;

                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || defined(_CLUSTER_LIGHT_LOOP)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light l = GetAdditionalLight(lightIndex, input.positionWS);
                        lighting += l.color * l.distanceAttenuation * saturate(dot(n, l.direction));
                    LIGHT_LOOP_END
                #endif

                half3 body = lerp(_BodyColor.rgb, _EdgeColor.rgb, saturate(fresnel * 0.8h));
                body *= lerp(1.0h, lighting, _LightResponse);
                body = lerp(body, _HitColor.rgb, _HitFlash * 0.85h);

                // Aturdido: el nucleo parpadea
                half flicker = 0.35h + 0.65h * step(0.5h, frac(_Time.y * 6.0h + dot(ObjectSeed(), 1.0)));
                half coreBoost = lerp(1.0h, flicker, _Stunned);

                // Emision: nucleo HDR + fresnel (sin bloom) + borde de disolucion
                half3 emission = _CoreColor.rgb * _CoreIntensity * core * coreBoost;
                emission += _CoreColor.rgb * fresnel * _FresnelStrength * (1.0h - core);
                emission += _CoreColor.rgb * _CoreIntensity * dissolveEdge;

                // Niebla limitada (style.md 1.10): visibilidad 1 = sin niebla
                half visibility = MixFogColor(half3(1, 1, 1), half3(0, 0, 0), input.fogFactor).r;
                half fogBody = min(1.0h - visibility, _FogLimitBody);
                half fogCore = min(1.0h - visibility, _FogLimitCore);
                half3 col = lerp(body, unity_FogColor.rgb, fogBody) + emission * (1.0h - fogCore);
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
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vertDepth(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(WobbleOS(input));
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = input.positionOS.xyz;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                return o;
            }

            half fragDepth(Varyings input) : SV_Target
            {
                half fresnel;
                EcoClip(input.positionOS, input.normalWS, input.positionWS, input.color, input.positionCS.xy, fresnel);
                return input.positionCS.z;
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vertDN(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(WobbleOS(input));
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = input.positionOS.xyz;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                return o;
            }

            half4 fragDN(Varyings input) : SV_Target
            {
                half fresnel;
                EcoClip(input.positionOS, input.normalWS, input.positionWS, input.color, input.positionCS.xy, fresnel);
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
