Shader "DeepBelow/Canopy" {
 SubShader {Tags {"RenderPipeline"="UniversalPipeline"} Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Out {float4 clip:SV_POSITION;float3 col:TEXCOORD0;};
 Out vert(float4 pos:POSITION,float4 c:COLOR,float3 normal:NORMAL){Out o;float3 p=TransformObjectToWorld(pos.xyz);float ph=p.x*1.3+p.z*.6+_Time.y*1.3; p.x+=c.a*.045*sin(ph);p.y+=c.a*.033*cos(ph*.85);o.clip=TransformWorldToHClip(p);
 float d=distance(GetCameraPositionWS(),p);float f=(1-exp(-d*d*.00145))*smoothstep(-1,6,p.z);
 float sun=abs(dot(normal,normalize(float3(-.55,.82,.34))));float shafts=.55+.32*sin(p.z*2+p.x*1.8+p.y*.48)+.25*cos(p.y*1.34-p.x*3);
 float3 col=c.rgb*(float3(.23,.51,.58)+float3(2.2,1.68,.7)*sun*shafts);
 col*=lerp(.23,1.1,smoothstep(.5,6,p.z));o.col=lerp(col,float3(.32,.55,.5),f);return o;}
 float4 frag(Out i):SV_Target{return float4(i.col,1);}
 ENDHLSL
 }
 }}
