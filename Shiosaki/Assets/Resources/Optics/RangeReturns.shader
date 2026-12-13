Shader "Shiosaki/Range Returns" {
 Properties{_DiscSize("Return radius",Float)=1.9}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"} Pass{
 Cull Off ZWrite On Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct In{float4 pos:POSITION;float2 corner:TEXCOORD0;half4 color:COLOR;};struct Out{float4 p:SV_POSITION;float2 q:TEXCOORD0;half3 c:COLOR;};float _DiscSize;
 Out Vert(In v){Out o;float3 w=TransformObjectToWorld(v.pos.xyz);float3 view=TransformWorldToView(w);view.xy+=v.corner*(_DiscSize+abs(view.z)*.00065);o.p=mul(UNITY_MATRIX_P,float4(view,1));o.q=v.corner;o.c=v.color.rgb;return o;}
 half4 Frag(Out i):SV_Target{float d=dot(i.q,i.q);clip(.97-d);float a=exp(-2.1*d);return half4(lerp(i.c,half3(.71,.91,.87),.14)*1.15+.04,.47+.53*a);}
 ENDHLSL } } }
