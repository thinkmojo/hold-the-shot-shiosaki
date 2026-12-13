Shader "Shiosaki/Sea Mist"{
 Properties{_Cloud("Cloud",Color)=(.72,.75,.72,.5)}
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"} Pass{Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct In{float4 p:POSITION;float2 uv:TEXCOORD0;};struct Out{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float2 id:TEXCOORD1;};
 float4 _Cloud;float _HarborTime;
 Out Vert(In i){Out o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;o.id=GetObjectToWorldMatrix()._m03_m13*.017;return o;}
 float noise(float2 p){float2 g=floor(p),f=frac(p);f=f*f*(3.-2.*f);float4 v=frac(sin(float4(dot(g,float2(29.3,21.7)),dot(g+float2(1,0),float2(29.3,21.7)),dot(g+float2(0,1),float2(29.3,21.7)),dot(g+1,float2(29.3,21.7))))*2918.37);return lerp(lerp(v.x,v.y,f.x),lerp(v.z,v.w,f.x),f.y);}
 half4 Frag(Out i):SV_Target{float2 q=i.uv-.5;float n=noise(i.uv*5.6+i.id+float2(_HarborTime*.08,0))*.62+noise(i.uv*14.+i.id)*.28+noise(i.uv*37.+i.id)*.1;float a=saturate((.86-length(q)*2.+(n-.5)*.72)*1.6);return half4(_Cloud.rgb*(.75+n*.38),a*a*_Cloud.a);}
 ENDHLSL }}}
