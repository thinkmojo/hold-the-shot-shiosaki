Shader "Shiosaki/Harbor Sea" {
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_HarborReflection);SAMPLER(sampler_HarborReflection);float4x4 _ReflectionVP;float _HasReflection;float _HarborTime,_HarborFog,_Rain,_Gust; float4 _HarborWake,_HarborWake2,_HarborWake3;
 struct Input {float4 pos:POSITION;}; struct Vary {float4 pos:SV_POSITION;float3 ws:TEXCOORD0;};
 Vary Vert(Input v) {Vary o;o.ws=TransformObjectToWorld(v.pos.xyz);o.pos=TransformWorldToHClip(o.ws);return o;}
 float noise2(float2 p){float2 g=floor(p);float2 f=frac(p);f=f*f*(3.-2.*f);float4 h=frac(sin(float4(dot(g,float2(27.1,13.7)),dot(g+float2(1,0),float2(27.1,13.7)),dot(g+float2(0,1),float2(27.1,13.7)),dot(g+1,float2(27.1,13.7))))*1839.52);return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);}
 float ring(float2 p,float4 at,float t){float2 uv=p-at.xy; float d=length(uv*float2(.75,1));float band=sin(d*.58-t*3.);return pow(saturate(band),6.)*exp(-d/max(3.,at.z))*at.w;}
 half4 Frag(Vary i):SV_Target {
 float t=_HarborTime;float2 p=i.ws.xz;float a=noise2(p*float2(.017,.074)+float2(t*.057,-t*.048));float b=noise2(p*float2(.071,.36)+a*2.+float2(-t*.13,t*.13));float fine=noise2(p*float2(.21,1.3)+b+float2(t*.17,-t*.29));
 float r=saturate(a*.25+b*.55+fine*.2+_Gust*(b-.5)*.22);
 float gloss=smoothstep(.57,.86,r);
 float shaft=exp(-abs(p.x-320.-(p.y-120.)*.28)*.0028);
 float white=ring(p,_HarborWake,t)+ring(p,_HarborWake2,t)+ring(p,_HarborWake3,t);
 half3 c=lerp(half3(.047,.105,.126),half3(.25,.34,.34),r)+gloss*(.11+shaft*half3(.63,.37,.16));
 float4 clipRef=mul(_ReflectionVP,float4(i.ws,1));float2 uv=clipRef.xy/max(.01,clipRef.w)*.5+.5;
 #if UNITY_UV_STARTS_AT_TOP
 uv.y=1.-uv.y;
 #endif
 uv+=float2((b-.5)*.027+(fine-.5)*.007,(a-.5)*.056+(b-.5)*.016);
 half3 reflected=SAMPLE_TEXTURE2D(_HarborReflection,sampler_HarborReflection,clamp(uv,.004,.996)).rgb;
 c=lerp(c,reflected*half3(.80,.91,.93)+gloss*.11,(.30+.21*a)*_HasReflection);
 float age=t-45.2;float d=length((p-float2(2.,140.))*float2(.92,1.15));
 float strike=age>0.?exp(-abs(d-age*15.)/3.7)*exp(-age*.16):0.;
 float rainlet=saturate((fine-.68)*4.8)*_Rain;
 c=lerp(c,half3(.72,.73,.69),saturate(white*(.48+.5*fine)+strike*.65+rainlet*.16));
 float horizon=saturate((p.y+180.)*.00042*_HarborFog);
 return half4(lerp(c,half3(.38,.43,.42),horizon),1);}
 ENDHLSL } }
}
