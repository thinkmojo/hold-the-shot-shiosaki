Shader "Shiosaki/Backdrop"{
 Properties{_MainTex("Plate",2D)="white"{}}
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Background"} Pass {Cull Off ZWrite On
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct In{float4 p:POSITION;float2 uv:TEXCOORD0;};struct Out{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);float _HarborFog;
 Out Vert(In i){Out o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;return o;}
 half4 Frag(Out i):SV_Target{half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;return half4(lerp(c,half3(.31,.385,.395),saturate((_HarborFog-.75)*.19)),1);}
 ENDHLSL }} }
