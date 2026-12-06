// Faro a la Deriva - "FaroALaDeriva/Guardafaro Tinte": pasada InkOutline (Rubber Hose, _GUARDAFARO_OUTLINE).
// Casco invertido (Cull Front) desplazado en pantalla como el de Eco_Niebla.shader, pero extruido por la normal SUAVE:
// UV3 = normal media de todos los vertices de la misma posicion, en el espacio tangente (T, B, N) del vertice. Asi el
// casco no se abre en las aristas duras ni en las costuras de UV, y la direccion sigue al skinning (la GPU solo deforma
// posicion, normal y tangente). La escribe GuardafaroOutlineNormals.cs (AssetPostprocessor) al importar el FBX.
#ifndef GUARDAFARO_TINT_OUTLINE_INCLUDED
#define GUARDAFARO_TINT_OUTLINE_INCLUDED

struct InkAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float3 smoothTS   : TEXCOORD3;
};

struct InkVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half fogFactor    : TEXCOORD1;
};

// Normal suave en espacio objeto; sin canal UV3 (o sin tangente) devuelve la normal de la malla
float3 GuardafaroSmoothNormalOS(InkAttributes input)
{
    float3 n = normalize(input.normalOS);
    float3 t = input.tangentOS.xyz - n * dot(n, input.tangentOS.xyz);
    float3 s = input.smoothTS;
    if (dot(s, s) < 0.25 || dot(t, t) < 1e-8)
        return n;
    t = normalize(t);
    float3 b = cross(n, t) * (input.tangentOS.w >= 0.0 ? 1.0 : -1.0);
    return normalize(t * s.x + b * s.y + n * s.z);
}

InkVaryings InkPassVertex(InkAttributes input)
{
    InkVaryings o = (InkVaryings)0;
    #if defined(_GUARDAFARO_OUTLINE)
        float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
        float4 pos = TransformWorldToHClip(positionWS);
        float3 nV = mul((float3x3)GetWorldToViewMatrix(), TransformObjectToWorldNormal(GuardafaroSmoothNormalOS(input)));
        float2 d = nV.xy / max(0.15, length(nV.xy));
        // de vista a clip: aspecto (pixeles cuadrados) y signo de Y (proyeccion invertida en las texturas)
        float2 toClip = float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11) / max(1e-5, abs(UNITY_MATRIX_P._m11));
        pos.xy += d * toClip * min(_OutlineWidth * pos.w, _OutlineMaxWidth);
        o.positionCS = pos;
        o.positionWS = positionWS;
        o.fogFactor = ComputeFogFactor(pos.z);
    #else
        o.positionCS = float4(2.0, 2.0, 2.0, 1.0); // fuera del volumen de recorte: el triangulo se descarta
    #endif
    return o;
}

half4 InkPassFragment(InkVaryings input) : SV_Target
{
    half fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
    return half4(MixFog(_OutlineColor.rgb, fogCoord), 1.0h);
}

#endif
