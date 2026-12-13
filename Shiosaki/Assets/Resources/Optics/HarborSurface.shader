Shader "Shiosaki/Harbor Surface" {
 Properties { _Color("Color", Color)=(1,1,1,1) _Details("Port material atlas",2D)="gray"{} }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Input {float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR;};
 struct Vary {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 normal:TEXCOORD1; half4 color:COLOR;float3 local:TEXCOORD2;};
 half4 _Color; float _HarborFog; TEXTURE2D(_Details); SAMPLER(sampler_Details);
 Vary Vert(Input v) {Vary o; o.local=v.pos.xyz; o.ws=TransformObjectToWorld(v.pos.xyz); o.pos=TransformWorldToHClip(o.ws); o.normal=TransformObjectToWorldNormal(v.normal); o.color=v.color*_Color;return o;}
 half4 Frag(Vary i):SV_Target {
 float3 n=normalize(i.normal);
 half sun=saturate(dot(n,normalize(float3(.57,.50,.51)))); half sky=saturate(n.y*.5+.5);
 half3 col=i.color.rgb*(half3(.25,.36,.40)+sky*half3(.31,.33,.31)+sun*half3(.68,.40,.22));
 float fleck=frac(sin(dot(floor(i.ws*1.7),float3(.146,.802,.367)))*213.539);
 float3 axis=abs(n);float2 uv=axis.y>.67?i.local.xz:(axis.x>axis.z?i.local.zy:i.local.xy);
 bool rusty=i.color.r>i.color.b*1.29 && i.color.g<i.color.r*.9;bool cement=abs(i.color.r-i.color.g)<.095 && i.color.r>.47;
 float2 offset=rusty?float2(.5,0):cement?float2(.5,.5):i.color.r<.27?float2(0,0):float2(0,.5);
 float2 coord=uv/(cement?11.:rusty?5.:8.);float2 auv=offset+.012+frac(coord)*.476;
 half3 detail=SAMPLE_TEXTURE2D_GRAD(_Details,sampler_Details,auv,ddx(coord)*.476,ddy(coord)*.476).rgb;
 float value=dot(detail,float3(.32,.47,.21));
 col*=clamp(.61+value*(rusty?1.35:1.13),.62,1.37)*lerp(.95,1.03,fleck);
 float splash=1-smoothstep(0.,4.,i.ws.y);col*=1.-splash*.22;
 half dist=length(i.ws-_WorldSpaceCameraPos);
 half fog=saturate((dist-660)*.00033*_HarborFog);
 return half4(lerp(col,half3(.31,.39,.40),fog),1);
 }
 ENDHLSL } }
}
