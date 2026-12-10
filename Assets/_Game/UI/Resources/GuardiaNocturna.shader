Shader "Faro/Menu/GuardiaNocturna" {
SubShader {
  Tags { "Queue"="Background" "RenderType"="Opaque" }
  Cull Off ZWrite Off ZTest Always
  Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 V vert(appdata_base a){ V o; o.pos=UnityObjectToClipPos(a.vertex); o.uv=a.texcoord.xy; return o; }
 float disk(float2 p,float r){return 1-smoothstep(r,r+.002,length(p));}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 float _SeaTime;
 fixed4 frag(V i):SV_Target {
 float t=_SeaTime; float2 uv=i.uv;
 float2 p=float2((uv.x-.72)*_ScreenParams.x/_ScreenParams.y,uv.y)+float2(.013*sin(t*.09),.007*sin(t*.12));
 float horizon=.38;
 float3 sky=lerp(float3(.88,.53,.32),float3(.12,.27,.38),smoothstep(.33,.96,p.y));
 float mist=noise(float2(p.x*2.5+t*.019,p.y*12))*.65+noise(float2(p.x*5+t*.025,p.y*23))*.35;
 sky=lerp(sky,float3(.92,.72,.52),smoothstep(.54,.82,mist)*.32);
 float2 sun=p-float2(.24,.61); sky+=float3(.42,.27,.11)*(disk(sun,.047)+.4*exp(-8*length(sun)));
 float ridge=horizon+.012+.055*noise(float2(p.x*5,2))+.035*noise(float2(p.x*13,3));
 float3 col=lerp(sky,float3(.32,.40,.42),1-smoothstep(ridge,ridge+.002,p.y));
 if(p.y<horizon){
 float depth=saturate((horizon-p.y)/horizon);
 float wave=noise(float2(p.x*14+t*.18,p.y*170+t*.9));
 col=lerp(float3(.37,.54,.53),float3(.055,.19,.23),depth);
 col+=smoothstep(.52,.84,wave)*float3(.56,.39,.20)*exp(-abs(p.x-.24)*9);
 col+=wave*.055;
 }
 float rock=.21+.11*exp(-abs(p.x)*4)+.025*noise(float2(p.x*19,5));
 float land=(1-smoothstep(rock,rock+.002,p.y))*smoothstep(-.40,-.32,p.x);
 col=lerp(col,float3(.055,.125,.15),land);
 float tower=step(.30,p.y)*step(p.y,.59)*step(abs(p.x),lerp(.039,.023,saturate((p.y-.30)/.29)));
 col=lerp(col,lerp(float3(.20,.25,.26),float3(.71,.60,.46),saturate(p.x*16+.46)),tower);
 float rim=step(abs(p.x),.035)*step(.578,p.y)*step(p.y,.589);
 float roof=step(abs(p.x),max(0,.651-p.y))*step(.619,p.y)*step(p.y,.651);
 float lamp=step(abs(p.x),.023)*step(.589,p.y)*step(p.y,.619);
 col=lerp(col,float3(.12,.18,.20),max(rim,roof)); col=lerp(col,float3(1,.83,.48),lamp);
 float sweep=sin(t*.48);float ray=abs(p.y-.604-.045*p.x*sweep);
 col+=float3(.50,.39,.19)*exp(-ray/(.003+.025*abs(p.x)))*exp(-2*abs(p.x))*smoothstep(-.16,.3,p.x*sweep);
 col=lerp(float3(.025,.075,.094),col,smoothstep(.09,.67,uv.x)*.91+.09);
 // Celdas de color, perfil entintado y rostro del faro sobre el paisaje animado.
 float3 ink=float3(.022,.014,.024);
 col=lerp(dot(col,float3(.30,.59,.11)).xxx,col,1.65);
 col=lerp(max(col,0),floor(max(col,0)*20+.5)/20,.25);
 float bodyEdge=saturate(abs(ddx(tower))+abs(ddy(tower))+abs(ddx(roof))+abs(ddy(roof)));
 col=lerp(col,ink,bodyEdge);
 float2 face=p-float2(0,.51);
 float eyeL=disk((face-float2(-.012,0))*float2(1.5,.86),.010);
 float eyeR=disk((face-float2(.012,.002))*float2(1.5,.86),.010);
 col=lerp(col,ink,max(eyeL,eyeR));
 float smile=1-smoothstep(.0018,.0035,abs(length(face-float2(0,-.005))-.020));
 col=lerp(col,ink,smile*step(face.y,-.014));
 // Brazo continuo y guante del faro, con un saludo que se curva desde el hombro.
 float armU=saturate((p.x-.021)/.091);
 float waveY=.456+.033*armU+.016*sin(armU*5+t*2.2)*armU;
 float arm=(1-smoothstep(.003,.005,abs(p.y-waveY)))*step(.021,p.x)*step(p.x,.112);
 float2 hand=p-float2(.112,.489+.016*sin(5+t*2.2));
 float glove=disk(hand*float2(1,.8),.010);
 float fingers=max(disk((hand-float2(-.005,.009))*float2(1,.55),.0045),disk((hand-float2(.004,.011))*float2(1,.55),.0045));
 col=lerp(col,ink,arm);
 col=lerp(col,float3(1,.90,.65),max(glove,fingers));
 col+=(hash(floor(uv*_ScreenParams.xy))-.5)*.012;
 return fixed4(col,1);
 }
 ENDCG
 }
}
}
