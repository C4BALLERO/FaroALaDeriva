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
// Opciones (2026-11-29, Chispa Gris de Tripo; los demas ecos no cambian, quedan con sus valores por defecto):
//   _ECO_TRANSLUCENT (_Translucent): fantasma traslucido. El material va en la cola Transparent (3000) con mezcla alfa
//     (_SrcBlend/_DstBlend = SrcAlpha/OneMinusSrcAlpha, _ZWriteFwd = 0). La pasada "GhostDepth" (SRPDefaultUnlit, URP la
//     dibuja antes que UniversalForward) escribe antes la profundidad: solo se ve la cara mas cercana (sin patas por
//     dentro del cuerpo) y no hay problemas de orden dentro del eco. Alfa = _Opacity en el interior y _EdgeOpacity en
//     el borde (fresnel), por el deshilachado (alfa suave, sin dither) y 1 en el nucleo. Sin este modo la pasada
//     GhostDepth descarta todos sus triangulos en el vertice. El agua es opaca (cola Geometry) y la niebla de escena va
//     en el propio shader: no hay problemas de orden con ellas.
//   _ECO_NORMALMAP (_UseNormalMap): mapa normal (_BumpMap, tangente) solo donde el color de vertice B = 1 (LOD0); el
//     borde fresnel recoge el detalle del modelo original. Necesita UV0 y tangentes.
//   _RimColor: color del borde fresnel; con alfa 0 (por defecto) es el del nucleo, como antes.
// Rubber Hose (2026-12-04, RH-06; docs/Dirección Rubber Hose.md). Tres opciones independientes, apagadas por defecto
// (los ecos que no las activan se ven igual que antes). Pensadas para todos los ecos y jefes:
//   _ECO_OUTLINE (_Outline): contorno de tinta #211923 por casco invertido en la pasada "InkOutline"
//     (UniversalForwardOnly, URP la dibuja despues de UniversalForward; Cull Front). Grosor en pantalla como
//     TintaEntorno.shader: _OutlineWidth (fraccion de media pantalla) hasta _OutlineMaxWidth en clip (a lo lejos
//     adelgaza). Se disuelve con el cuerpo (_Dissolve), recibe como mucho _FogLimitCore de niebla (se ve de noche) y
//     sirve en los dos modos (opaco y traslucido: la profundidad de GhostDepth tapa el casco salvo en la silueta).
//     Necesita normales suaves (con aristas partidas el casco se abre en ellas). Sin la opcion, la pasada descarta sus
//     triangulos en el vertice.
//   _ECO_TOON (_Toon): sombra dura de un solo corte (N.L = _ToonCut) con la normal de la malla (sin el mapa normal);
//     _ToonShade = luz en la parte en sombra. Tambien para las luces adicionales.
//   _ECO_EYE (_Eye): ojo de dibujo animado en el nucleo (color de vertice R = 1): anillo de tinta y pupila ovalada con
//     una cuna recortada (ojo "de pastel"), con UV0 del ojo = proyeccion plana en la esfera unidad (-1..1). El resto
//     del ojo sigue brillando con _CoreColor. Solo para mallas cuyo nucleo trae esas UV (Chispa Gris de Tripo).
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

        [Header(Fantasma traslucido y mapa normal)]
        [Toggle(_ECO_TRANSLUCENT)] _Translucent ("Traslucido (cola Transparent, mezcla alfa)", Float) = 0
        _Opacity ("Opacidad del interior (traslucido)", Range(0, 1)) = 1
        _EdgeOpacity ("Opacidad del borde (traslucido)", Range(0, 1)) = 1
        _RimColor ("Color del borde fresnel (alfa 0 = el del nucleo)", Color) = (0, 0, 0, 0)
        [Toggle(_ECO_NORMALMAP)] _UseNormalMap ("Mapa normal (donde el color de vertice B = 1)", Float) = 0
        [Normal][NoScaleOffset] _BumpMap ("Mapa normal", 2D) = "bump" {}
        _BumpScale ("Fuerza del mapa normal", Range(0, 2)) = 1
        [HideInInspector] _SrcBlend ("Mezcla origen", Float) = 1
        [HideInInspector] _DstBlend ("Mezcla destino", Float) = 0
        [HideInInspector] _ZWriteFwd ("ZWrite de la pasada de color", Float) = 1

        [Header(Rubber Hose RH 06)]
        [Toggle(_ECO_OUTLINE)] _Outline ("Contorno de tinta (casco invertido)", Float) = 0
        _OutlineColor ("Tinta del contorno y del ojo", Color) = (0.1294, 0.0980, 0.1373, 1) // #211923
        _OutlineWidth ("Grosor del contorno (fraccion de media pantalla)", Range(0, 0.02)) = 0.006
        _OutlineMaxWidth ("Grosor maximo en clip (adelgaza a lo lejos)", Range(0, 0.3)) = 0.09
        [Toggle(_ECO_TOON)] _Toon ("Sombra dura de un corte", Float) = 0
        _ToonCut ("Corte de la sombra (N.L)", Range(-1, 1)) = 0.1
        _ToonShade ("Luz en la parte en sombra", Range(0, 1)) = 0.35
        [Toggle(_ECO_EYE)] _Eye ("Ojo de dibujo (anillo y pupila en cuna; UV0 del ojo)", Float) = 0
        _PupilSize ("Pupila: radio x, y y altura del centro (UV del ojo)", Vector) = (0.36, 0.5, -0.06, 0)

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
            half _Opacity;
            half _EdgeOpacity;
            half4 _RimColor;
            half _BumpScale;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineMaxWidth;
            half _ToonCut;
            half _ToonShade;
            float4 _PupilSize;
        CBUFFER_END

        TEXTURE2D(_BumpMap);
        SAMPLER(sampler_BumpMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
        };

        // Normal con el mapa normal (solo con _ECO_NORMALMAP y donde B = 1; nunca en el nucleo)
        float3 EcoNormalWS(float3 normalWS, float4 tangentWS, float2 uv, half4 vcolor)
        {
            #if defined(_ECO_NORMALMAP)
                half strength = _BumpScale * vcolor.b * (1.0h - vcolor.r);
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), strength);
                float3 n = normalize(normalWS);
                float3 t = tangentWS.xyz - n * dot(n, tangentWS.xyz);
                t = dot(t, t) > 1e-8 ? normalize(t) : float3(1, 0, 0);
                float3 b = cross(n, t) * (tangentWS.w > 0.0 ? 1.0 : -1.0) * GetOddNegativeScale();
                return normalize(t * nTS.x + b * nTS.y + n * nTS.z);
            #else
                return normalWS;
            #endif
        }

        float4 EcoTangentWS(Attributes input)
        {
            #if defined(_ECO_NORMALMAP)
                return float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
            #else
                return float4(1, 0, 0, 1);
            #endif
        }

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

        // Ojo de dibujo (_ECO_EYE): 1 = tinta (anillo exterior y pupila ovalada con una cuna recortada hacia arriba y a
        // un lado, por donde asoma el brillo del nucleo). e = UV0 del ojo (esfera unidad: borde visible en r ~0,87).
        half EyeInk(float2 e)
        {
            float r = length(e);
            float aa = max(fwidth(r), 1e-3);
            half ring = smoothstep(0.74 - aa, 0.74 + aa, r);
            float2 p = (e - float2(0.0, _PupilSize.z)) / _PupilSize.xy;
            float pr = length(p);
            float paa = max(fwidth(pr), 1e-3);
            half pupil = 1.0h - smoothstep(1.0 - paa, 1.0 + paa, pr);
            float wedge = abs(p.y - 0.3) - max(0.0, p.x) * 0.75;   // < 0 dentro de la cuna
            float waa = max(fwidth(wedge), 1e-3);
            pupil *= smoothstep(-waa, waa, wedge);
            return saturate(max(ring, pupil));
        }

        // Recorte comun a todas las pasadas (la profundidad debe coincidir con el color).
        // Devuelve el borde de disolucion (0-1) para pintarlo con el color del nucleo, y el alfa de la mezcla
        // (1 en el modo opaco; en el traslucido el deshilachado es alfa suave en vez de dither).
        half EcoClip(float3 positionOS, float3 normalWS, float3 positionWS, half4 vcolor, float2 pixel, out half fresnel, out half alphaOut)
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
            #if defined(_ECO_TRANSLUCENT)
                half shell = lerp(_Opacity, _EdgeOpacity, saturate(fresnel * 1.4h));
                alphaOut = saturate(max(shell * alpha, vcolor.r));
            #else
                clip(alpha - Bayer4(pixel));
                alphaOut = 1.0h;
            #endif

            return (_Dissolve > 0.001h) ? (1.0h - saturate((d - _Dissolve) / _DissolveEdge)) : 0.0h;
        }
        ENDHLSL

        // Profundidad previa del modo traslucido (ver cabecera). URP dibuja SRPDefaultUnlit antes que UniversalForward.
        Pass
        {
            Name "GhostDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertGhost
            #pragma fragment fragGhost
            #pragma shader_feature_local _ECO_TRANSLUCENT

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vertGhost(Attributes input)
            {
                Varyings o = (Varyings)0;
                #if defined(_ECO_TRANSLUCENT)
                    o.positionWS = TransformObjectToWorld(WobbleOS(input));
                    o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                    o.positionOS = input.positionOS.xyz;
                    o.positionCS = TransformWorldToHClip(o.positionWS);
                    o.color = input.color;
                #else
                    o.positionCS = float4(2.0, 2.0, 2.0, 1.0); // fuera del volumen de recorte: el triangulo se descarta
                #endif
                return o;
            }

            half4 fragGhost(Varyings input) : SV_Target
            {
                half fresnel, alpha;
                EcoClip(input.positionOS, normalize(input.normalWS), input.positionWS, input.color, input.positionCS.xy, fresnel, alpha);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWriteFwd]
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ECO_TRANSLUCENT
            #pragma shader_feature_local _ECO_NORMALMAP
            #pragma shader_feature_local_fragment _ECO_TOON
            #pragma shader_feature_local_fragment _ECO_EYE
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
                float4 tangentWS : TEXCOORD4;
                float2 uv : TEXCOORD5;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 posOS = WobbleOS(input);
                o.positionWS = TransformObjectToWorld(posOS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.tangentWS = EcoTangentWS(input);
                o.uv = input.uv;
                o.positionOS = input.positionOS.xyz;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half fresnel, alpha;
                float3 n = EcoNormalWS(normalize(input.normalWS), input.tangentWS, input.uv, input.color);
                half dissolveEdge = EcoClip(input.positionOS, n, input.positionWS, input.color, input.positionCS.xy, fresnel, alpha);
                half core = input.color.r;
                half ink = 0.0h;
                #if defined(_ECO_EYE)
                    ink = EyeInk(input.uv) * step(0.5h, core);
                    core *= 1.0h - ink;
                #endif

                // Luz de escena atenuada: el eco es oscuro de dia y de noche, solo se tine un poco
                Light mainLight = GetMainLight();
                #if defined(_ECO_TOON)
                    // sombra dura de un corte, con la normal de la malla (el mapa normal solo para el fresnel)
                    float3 nL = normalize(input.normalWS);
                    half ndl = lerp(_ToonShade, 1.0h, smoothstep(_ToonCut - 0.02h, _ToonCut + 0.02h, dot(nL, mainLight.direction)));
                #else
                    float3 nL = n;
                    half ndl = saturate(dot(n, mainLight.direction)) * 0.5h + 0.5h;
                #endif
                half3 lighting = SampleSH(nL) + mainLight.color * ndl;

                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || defined(_CLUSTER_LIGHT_LOOP)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light l = GetAdditionalLight(lightIndex, input.positionWS);
                        #if defined(_ECO_TOON)
                            lighting += l.color * l.distanceAttenuation * smoothstep(_ToonCut - 0.02h, _ToonCut + 0.02h, dot(nL, l.direction));
                        #else
                            lighting += l.color * l.distanceAttenuation * saturate(dot(n, l.direction));
                        #endif
                    LIGHT_LOOP_END
                #endif

                half3 body = lerp(_BodyColor.rgb, _EdgeColor.rgb, saturate(fresnel * 0.8h));
                body *= lerp(1.0h, lighting, _LightResponse);
                body = lerp(body, _OutlineColor.rgb, ink);
                body = lerp(body, _HitColor.rgb, _HitFlash * 0.85h);

                // Aturdido: el nucleo parpadea
                half flicker = 0.35h + 0.65h * step(0.5h, frac(_Time.y * 6.0h + dot(ObjectSeed(), 1.0)));
                half coreBoost = lerp(1.0h, flicker, _Stunned);

                // Emision: nucleo HDR + fresnel (sin bloom) + borde de disolucion
                half3 emission = _CoreColor.rgb * _CoreIntensity * core * coreBoost;
                half3 rim = lerp(_CoreColor.rgb, _RimColor.rgb, _RimColor.a);
                emission += rim * fresnel * _FresnelStrength * (1.0h - core) * (1.0h - ink);
                emission += _CoreColor.rgb * _CoreIntensity * dissolveEdge;

                // Niebla limitada (style.md 1.10): visibilidad 1 = sin niebla
                half visibility = MixFogColor(half3(1, 1, 1), half3(0, 0, 0), input.fogFactor).r;
                half fogBody = min(1.0h - visibility, _FogLimitBody);
                half fogCore = min(1.0h - visibility, _FogLimitCore);
                half3 col = lerp(body, unity_FogColor.rgb, fogBody) + emission * (1.0h - fogCore);
                #if defined(_ECO_TRANSLUCENT)
                    // el destello de golpe y el borde de disolucion se ven aunque el cuerpo sea casi transparente
                    alpha = saturate(max(alpha, max(_HitFlash * 0.85h, dissolveEdge)));
                #endif
                return half4(col, alpha);
            }
            ENDHLSL
        }

        // Contorno de tinta (Rubber Hose, _ECO_OUTLINE; ver cabecera)
        Pass
        {
            Name "InkOutline"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Front
            ZWrite On
            ZTest LEqual
            Blend One Zero

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertInk
            #pragma fragment fragInk
            #pragma shader_feature_local _ECO_OUTLINE
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            Varyings vertInk(Attributes input)
            {
                Varyings o = (Varyings)0;
                #if defined(_ECO_OUTLINE)
                    float4 pos = TransformWorldToHClip(TransformObjectToWorld(WobbleOS(input)));
                    float3 nV = mul((float3x3)GetWorldToViewMatrix(), TransformObjectToWorldNormal(input.normalOS));
                    float2 d = nV.xy / max(0.15, length(nV.xy));
                    // de vista a clip: aspecto (pixeles cuadrados) y signo de Y (proyeccion invertida en las texturas)
                    float2 toClip = float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11) / max(1e-5, abs(UNITY_MATRIX_P._m11));
                    pos.xy += d * toClip * min(_OutlineWidth * pos.w, _OutlineMaxWidth);
                    o.positionCS = pos;
                    o.positionOS = input.positionOS.xyz;
                    o.fogFactor = ComputeFogFactor(pos.z);
                #else
                    o.positionCS = float4(2.0, 2.0, 2.0, 1.0); // fuera del volumen de recorte: el triangulo se descarta
                #endif
                return o;
            }

            half4 fragInk(Varyings input) : SV_Target
            {
                // se disuelve con el cuerpo (mismo ruido que EcoClip)
                half d = ValueNoise(input.positionOS * (_NoiseScale * 0.6) + ObjectSeed() * 3.1);
                d = d * 0.96h + 0.02h;
                clip(d - _Dissolve);
                half visibility = MixFogColor(half3(1, 1, 1), half3(0, 0, 0), input.fogFactor).r;
                half fog = min(1.0h - visibility, _FogLimitCore);
                return half4(lerp(_OutlineColor.rgb, unity_FogColor.rgb, fog), 1.0h);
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
            #pragma shader_feature_local _ECO_TRANSLUCENT
            #pragma shader_feature_local _ECO_NORMALMAP

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half4 color : COLOR;
                float4 tangentWS : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };

            Varyings vertDepth(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(WobbleOS(input));
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.tangentWS = EcoTangentWS(input);
                o.uv = input.uv;
                o.positionOS = input.positionOS.xyz;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                return o;
            }

            half fragDepth(Varyings input) : SV_Target
            {
                half fresnel, alpha;
                float3 n = EcoNormalWS(normalize(input.normalWS), input.tangentWS, input.uv, input.color);
                EcoClip(input.positionOS, n, input.positionWS, input.color, input.positionCS.xy, fresnel, alpha);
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
            #pragma shader_feature_local _ECO_TRANSLUCENT
            #pragma shader_feature_local _ECO_NORMALMAP

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half4 color : COLOR;
                float4 tangentWS : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };

            Varyings vertDN(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(WobbleOS(input));
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.tangentWS = EcoTangentWS(input);
                o.uv = input.uv;
                o.positionOS = input.positionOS.xyz;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                return o;
            }

            half4 fragDN(Varyings input) : SV_Target
            {
                half fresnel, alpha;
                float3 n = EcoNormalWS(normalize(input.normalWS), input.tangentWS, input.uv, input.color);
                EcoClip(input.positionOS, n, input.positionWS, input.color, input.positionCS.xy, fresnel, alpha);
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
