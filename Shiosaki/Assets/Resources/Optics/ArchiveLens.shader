Shader "Shiosaki/Archive Lens" {
 Properties { _MainTex("Source",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _OldPlate;float4x4 _IntoPlate;float4 _Gates;float _ShowPlate,_SplitPlate,_Shutter;sampler2D _MainTex; float4 _MainTex_TexelSize; float _Period,_Seconds,_Signal,_Focus,_Intensity,_LocalRain;
 float hash(float2 n){return frac(sin(dot(n,float2(12.9898,78.233)))*4375.5453);}
 fixed4 frag(v2f_img i):SV_Target {
 float2 uv=i.uv; float frame=floor(_Seconds*(_Period>.5&&_Period<1.5?29.97:18.));float2 h=uv-.5;
 float jitter=hash(float2(frame,2.31))-.5;
 float roll=frac(_Seconds*.14+.77);float stripe=exp(-abs(uv.y-roll)*94.)*_Signal;
 float2 p=uv;
 float2 tile=uv*float2(21.,13.);float2 cell=floor(tile);float drip=hash(cell+2.31);
 float2 droplet=frac(tile)-float2(.23+.51*hash(cell+8.1),frac(.68+drip*.21-_Seconds*.055));
 float bead=1.-smoothstep(.05,.13,length(droplet*float2(1.4,.84)));bead*=smoothstep(.71,.95,drip)*_LocalRain;
 p+=droplet*bead*.022; p.x+=(jitter*.0008+sin(uv.y*82.+frame)*stripe*.006)*_Intensity;
 if(_Period<.5||_Period>1.5){p.y+=(hash(float2(frame,8.6))-.5)*.0016*_Intensity;}
 p=clamp(p,.002,.998);
 half3 src=tex2D(_MainTex,p).rgb;
 float2 off=_MainTex_TexelSize.xy*(1.+_Focus*6.);
 src=lerp(src,(tex2D(_MainTex,p+off).rgb+tex2D(_MainTex,p-off).rgb)*.5,_Focus*.72);
 #if !defined(UNITY_COLORSPACE_GAMMA)
 src=LinearToGammaSpace(src);
 #endif
 float lum=dot(src,float3(.299,.587,.114));
 float noise=hash(floor(uv*float2(960,548))+float2(frac(frame*.135)*791.,frac(frame*.381)*217.))-.5;
 float vig=1.-.23*dot(h,h)*2.;
 half3 c;
 if(_Period<.5){
 float silver=saturate((lum-.36)*1.29+.43);silver=pow(silver,.91)*(1.+jitter*.032)+noise*(.055+.045*(1.-lum));
 float sx=hash(float2(floor(frame/6.),6.4));float scratch=(1.-smoothstep(.0004,.0016,abs(uv.x-sx)))*step(.875,hash(float2(floor(frame/6.),5.8)))*.105;
 c=float3(.99,.983,.949)*(silver+scratch)*vig;
 } else if(_Period>1.5) {
 float hal=dot(tex2D(_MainTex,p+float2(.003,.002)).rgb+tex2D(_MainTex,p-float2(.003,.002)).rgb,float3(.30,.59,.11))*.5;
 half3 chroma=lerp(lum.xxx,src,1.27);c=pow(saturate((chroma-.19)*1.21+.17),float3(.93,1.02,1.11));
 c*=float3(1.09,1.016,.87);c+=float3(.11,.045,.013)*smoothstep(.57,.88,hal)*(1.-lum);
 c=(c+noise*.065+float3(.022,.012,.008))*(1.+jitter*.033)*vig;
 } else {
 half3 shift=tex2D(_MainTex,p+float2(_MainTex_TexelSize.x*2.2,0)).rgb;
 #if !defined(UNITY_COLORSPACE_GAMMA)
 shift=LinearToGammaSpace(shift);
 #endif
 c=lerp(src,lum+(shift-dot(shift,float3(.299,.587,.114)))*.86,.75);
 c=(c-.36)*1.11+.39; c*=float3(1.035,1.006,.942);c*=1.-.035*(.5+.5*sin(uv.y*478.*3.14159));c=(c+noise*.037+stripe*noise*.16)*vig;
 }
 float streak=pow(saturate(1.-abs(frac(uv.x*256.+uv.y*55.+_Seconds*.8)-.52)*12.),3.)*smoothstep(.67,.94,hash(floor(float2(uv.x*91.+uv.y*11.,uv.y*67.+_Seconds*13.))));
 c+=_LocalRain*(streak*.13+bead*.12);
 c=lerp(src,c,_Intensity);
 if(_ShowPlate>.001){
 float3 ray=mul((float3x3)_IntoPlate,float3((uv*2.-1.)*_Gates.xy,1.));
 float2 pt=ray.xy/max(.01,ray.z)/_Gates.zw*.5+.5;float2 edge=min(pt,1.-pt);
 float outline=min(edge.x,edge.y);float inside=smoothstep(0.,.005,outline)*step(.01,ray.z);
 float mask=lerp(1.,1.-smoothstep(.475,.502,pt.x),_SplitPlate);
 half3 silver=tex2D(_OldPlate,saturate(pt)).rgb;
 #if !defined(UNITY_COLORSPACE_GAMMA)
 silver=LinearToGammaSpace(silver);
 #endif
 float border=1.-smoothstep(.003,.012,outline);c=lerp(c,lerp(silver,half3(.92,.87,.73),border),inside*mask*_ShowPlate);
 if(_SplitPlate>.5)c=lerp(c,half3(.95,.78,.50),inside*(1.-smoothstep(0.,.0025,abs(pt.x-.49)))*_ShowPlate);
 }
 c*=1.-saturate(_Shutter*1.8);
 #if !defined(UNITY_COLORSPACE_GAMMA)
 c=GammaToLinearSpace(saturate(c));
 #endif
 return fixed4(c,1);
 }
 ENDCG } }
}
