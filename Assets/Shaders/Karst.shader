Shader "DeepBelow/Karst" {
 Properties { _Stone("Limestone",2D)="white"{} _Ground("Soil",Float)=0 }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
 CBUFFER_START(UnityPerMaterial)
 float _Ground;
 CBUFFER_END
 struct Out {float4 clip:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
 Out vert(float4 p:POSITION,float3 n:NORMAL){Out o;o.w=TransformObjectToWorld(p.xyz);o.clip=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);return o;}
 float3 stone(float2 uv){return SAMPLE_TEXTURE2D(_Stone,sampler_Stone,uv).rgb;}
 float4 frag(Out i):SV_Target{
 float3 p=i.w,n=normalize(i.n),v=normalize(GetCameraPositionWS()-p);if(dot(n,v)<0)n=-n;
 float d=distance(GetCameraPositionWS(),p);float3 a=pow(abs(n),5);a/=max(.0001,a.x+a.y+a.z);
 float3 surf=stone(p.zy*.26)*a.x+stone(p.xz*.26)*a.y+stone(p.xy*.26)*a.z;
 float gr=stone(p.xz*.082+p.yy*.042).g;float chips=stone(p.xz*.84).g;
 float sun=saturate(dot(n,normalize(float3(-.66,.82,.36))));float sky=saturate(.3+.7*n.y);
 float depth=smoothstep(-2.5,4.8,p.z+.25*p.y+gr);float rim=smoothstep(1,3.8,abs(p.x))*.45;
 float outside=max(depth,rim*smoothstep(-.3,3,p.z));
 float patch=smoothstep(.08,.3,gr+surf.g*.26);float moss=smoothstep(.05,.38,gr+sky*.1+surf.g*.22);
 float3 base=surf*float3(.84,.96,.98)*lerp(float3(1,1,1),float3(.51,.86,.29),moss);
 if(_Ground>.5){float edge=smoothstep(1.1,4.1,abs(p.x)+gr*4);base=lerp(float3(.19,.108,.06),float3(.044,.084,.024),edge)*(.24+surf.g*1.65+chips*1.9+gr*.67);}
 float3 lit=base*(float3(.24,.40,.49)*(.46+sky)+float3(1.65,1.29,.69)*sun*(.16+.95*patch));
 float3 col=lerp(surf*float3(.016,.033,.041)*(.24+sky),lit,outside);
 float3 dir=normalize(float3(.04,-.16,1));float spot=pow(saturate(dot(dir,-v)),21)*saturate(1-d/15)*saturate((4-GetCameraPositionWS().z)/4);
 col+=spot*surf*float3(.83,1.25,1.35)*(1.1+sky)*1.5;
 col+=pow(saturate(dot(reflect(v,n),dir)),34)*spot*surf.g;
 float fog=(1-exp(-d*d*.00086))*smoothstep(-1,7,p.z);
 return float4(lerp(col,float3(.33,.55,.50),fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }}

