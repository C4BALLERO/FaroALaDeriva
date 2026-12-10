Shader "Faro/Entorno/Tinta" {
 Properties {
  [MainTexture] _BaseMap("Papel",2D)="white"{}
  [MainColor] _BaseColor("Pigmento",Color)=(1,1,1,1)
  _Cutoff("Recorte",Range(0,1))=.5
  _Wind("Brisa por metro de altura",Range(0,.08))=0
  [Toggle(_CAPSTAN_FACE)] _CapstanFace("Cara del cabrestante",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff; float _Wind;
 CBUFFER_END
 float3 BreezePosition(float3 local) {
     float3 world = TransformObjectToWorld(local);
     float3 root = TransformObjectToWorld(float3(0,0,0));
     float height = max(0,world.y-root.y);
     float phase = dot(root.xz,float2(.29,.17)) + _Time.y * 1.13;
     float sway = sin(phase + height*.18) + .32*sin(phase*1.67 + world.x*.7);
     world.xz += float2(.87,.49) * (height * _Wind * sway);
     return world;
 }
 ENDHLSL
 Pass {
 Name "Silueta" Tags {"LightMode"="SRPDefaultUnlit"}
 Cull Front
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Input {float4 vertex:POSITION; float3 normal:NORMAL;};
 float4 vert(Input i):SV_POSITION {
 float4 pos=TransformWorldToHClip(BreezePosition(i.vertex.xyz));
 float3 n=TransformWorldToViewDir(TransformObjectToWorldNormal(i.normal));
 pos.xy+=n.xy/max(.15,length(n.xy))*min(.006*pos.w,.09)*float2(_ScreenParams.y/_ScreenParams.x,1);
 return pos;
 }
 half4 frag():SV_Target{return half4(.024,.014,.021,1);}
 ENDHLSL
 }
 Pass {
 Name "Pigmento" Tags {"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma shader_feature_local_fragment _CAPSTAN_FACE
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

 struct Input {float4 vertex:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float3 world:TEXCOORD2;half fog:TEXCOORD3;float3 local:TEXCOORD4;};
 V vert(Input i){V o;o.local=i.vertex.xyz;o.world=BreezePosition(i.vertex.xyz);o.pos=TransformWorldToHClip(o.world);o.n=TransformObjectToWorldNormal(i.n);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.pos.z);return o;}
 half4 frag(V i):SV_Target {
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
 half3 pigment=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
 #if defined(_CAPSTAN_FACE)
 // Impresión sobre la chapa roja del tambor.

 float2 f=float2(i.local.z-.50,i.local.y-.015);
 float face=smoothstep(.06,.15,abs(i.local.x))*smoothstep(.04,.15,pigment.r-max(pigment.g,pigment.b));
 float2 eye=float2(abs(f.x)-.041,f.y-.030);
 float cream=1-smoothstep(.95,1.06,length(eye/float2(.034,.052)));
 float pupil=1-smoothstep(.92,1.06,length((eye-float2(.002,-.005))/float2(.017,.031)));
 pupil*=1-step(abs(eye.y-.012),max(0,eye.x)*.8);
 pigment=lerp(pigment,half3(1,.89,.60),cream*face);
 pigment=lerp(pigment,half3(.019,.012,.024),pupil*face);
 float smile=1-smoothstep(.006,.010,abs(length((f-float2(0,.005))*float2(.85,1))-.054));
 pigment=lerp(pigment,half3(.019,.012,.024),smile*step(f.y,-.023)*face);
 #endif
 half lit=smoothstep(.10,.15,dot(normalize(i.n),sun.direction))*sun.shadowAttenuation;
 half3 colour=pigment*(SampleSH(normalize(i.n))*.55+sun.color*(.32+.64*lit));
 return half4(MixFog(colour,i.fog),1);
 }
 ENDHLSL
 }
 Pass {
 Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ColorMask 0 ZWrite On
 HLSLPROGRAM
 #pragma vertex shadowVert
 #pragma fragment depthFrag
 #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
 float3 _LightDirection; float3 _LightPosition;
 float4 shadowVert(float4 pos:POSITION,float3 n:NORMAL):SV_POSITION {
   float3 world=BreezePosition(pos.xyz);
   #ifdef _CASTING_PUNCTUAL_LIGHT_SHADOW
   float3 lightDir=normalize(_LightPosition-world);
   #else
   float3 lightDir=_LightDirection;
   #endif
   return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world,TransformObjectToWorldNormal(n),lightDir)));
 }
 half4 depthFrag():SV_Target {return 0;}
 ENDHLSL
 }
 Pass {
 Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ColorMask R ZWrite On
 HLSLPROGRAM
 #pragma vertex depthVert
 #pragma fragment depthFrag
 float4 depthVert(float4 pos:POSITION):SV_POSITION{return TransformWorldToHClip(BreezePosition(pos.xyz));}
 half4 depthFrag():SV_Target{return 0;}
 ENDHLSL
 }
 }
}
