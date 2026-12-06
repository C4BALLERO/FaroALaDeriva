// Faro a la Deriva - "FaroALaDeriva/Guardafaro Tinte": fragmento de la pasada ForwardLit con la sombra dura de un corte
// (Rubber Hose, _GUARDAFARO_TOON). Se incluye despues de SimpleLitForwardPass.hlsl (URP 17.5) y reutiliza su
// Varyings, InitializeInputData e InitializeBakedGIData. Sin la opcion llama al fragmento original (Blinn-Phong).
#ifndef GUARDAFARO_TINT_TOON_INCLUDED
#define GUARDAFARO_TINT_TOON_INCLUDED

// Corte de N.L con un borde de 0,04 (sin dientes de sierra)
half GuardafaroToonStep(half ndl)
{
    return smoothstep(_ToonCut - 0.02h, _ToonCut + 0.02h, ndl);
}

half3 GuardafaroToonAdditional(Light light, half3 toonNormalWS)
{
    // luces adicionales (la linterna): sin luz en la parte en sombra, como Eco_Niebla
    return light.color * (light.distanceAttenuation * light.shadowAttenuation * _ToonLit * GuardafaroToonStep(dot(toonNormalWS, light.direction)));
}

// Como UniversalFragmentBlinnPhong (mismo GI, sombras, capas de luz y bucle de luces de Forward+), sin especular
half4 GuardafaroToonLighting(InputData inputData, SurfaceData surfaceData, half3 toonNormalWS)
{
    #if defined(DEBUG_DISPLAY)
    half4 debugColor;
    if (CanDebugOverrideOutputColor(inputData, surfaceData, debugColor))
        return debugColor;
    #endif

    uint meshRenderingLayers = GetMeshRenderingLayer();
    half4 shadowMask = CalculateShadowMask(inputData);
    AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(inputData, surfaceData);
    Light mainLight = GetMainLight(inputData, shadowMask, aoFactor);
    MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI, aoFactor);

    half3 direct = half3(0, 0, 0);
#ifdef _LIGHT_LAYERS
    if (IsMatchingLightLayer(mainLight.layerMask, meshRenderingLayers))
#endif
    {
        // luz principal: un corte por N.L y otro por la sombra proyectada; la parte en sombra recibe _ToonShade
        half lit = GuardafaroToonStep(dot(toonNormalWS, mainLight.direction)) * smoothstep(0.4h, 0.6h, mainLight.shadowAttenuation);
        direct += mainLight.color * (mainLight.distanceAttenuation * lerp(_ToonShade, _ToonLit, lit));
    }

    #if defined(_ADDITIONAL_LIGHTS)
    uint pixelLightCount = GetAdditionalLightsCount();

    #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK

        Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
#ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(light.layerMask, meshRenderingLayers))
#endif
        {
            direct += GuardafaroToonAdditional(light, toonNormalWS);
        }
    }
    #endif

    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
#ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(light.layerMask, meshRenderingLayers))
#endif
        {
            direct += GuardafaroToonAdditional(light, toonNormalWS);
        }
    LIGHT_LOOP_END
    #endif

    #if defined(_ADDITIONAL_LIGHTS_VERTEX)
    direct += inputData.vertexLighting;
    #endif

    return half4(surfaceData.albedo * (inputData.bakedGI + direct) + surfaceData.emission, surfaceData.alpha);
}

void GuardafaroLitFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
#if defined(_GUARDAFARO_TOON)
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    SurfaceData surfaceData;
    InitializeSimpleLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

    // normal del corte: la de la malla (formas grandes) con un poco del mapa normal (pliegues)
    half3 meshNormalWS = NormalizeNormalPerPixel(input.normalWS.xyz);
    half3 toonNormalWS = SafeNormalize(lerp(meshNormalWS, inputData.normalWS, _ToonDetail));

    half4 color = GuardafaroToonLighting(inputData, surfaceData, toonNormalWS);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent());
    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
#else
    LitPassFragmentSimple(input, outColor
#ifdef _WRITE_RENDERING_LAYERS
        , outRenderingLayers
#endif
    );
#endif
}

#endif
