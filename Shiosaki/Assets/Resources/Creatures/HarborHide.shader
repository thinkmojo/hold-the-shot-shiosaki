Shader "Shiosaki/Harbor Animal Skin"
{
    Properties
    {
        _HideDetail("Skin grain", 2D) = "gray" {}
        _SpecimenPlate("Specimen plate", 2D) = "white" {}
        _Pigment("Cross-polarized animal hide", 2D) = "gray" {}
        _SkinMetres("Length or wingspan in metres", Float) = 1
        _Juvenile("Juvenile", Range(0,1)) = 0
        _Signal("Photophore activity", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Skin"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SkinVertex
            #pragma fragment SkinFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_HideDetail);
            SAMPLER(sampler_HideDetail);
            TEXTURE2D(_Pigment);
            SAMPLER(sampler_Pigment);
            TEXTURE2D(_SpecimenPlate);
            SAMPLER(sampler_SpecimenPlate);
            CBUFFER_START(UnityPerMaterial)
                float _Juvenile;
                float _Signal;
                float _SkinMetres;
            CBUFFER_END
            float _HarborFog, _HarborTime;

            struct Attr
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
                half2 surface : TEXCOORD0;
                float3 bindPos : TEXCOORD1;
                float3 plate : TEXCOORD2;
            };
            struct Vary
            {
                float4 clip : SV_POSITION;
                float3 ws : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 baseColor : TEXCOORD2;
                half2 surface : TEXCOORD3;
                float2 grainUV : TEXCOORD4;
                half3 plate : TEXCOORD5;
            };

            Vary SkinVertex(Attr i)
            {
                Vary o;
                o.ws = TransformObjectToWorld(i.vertex.xyz);
                o.clip = TransformWorldToHClip(o.ws);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.baseColor = i.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.baseColor = SRGBToLinear(o.baseColor);
                #endif
                o.surface = i.surface;
                o.plate = i.plate;
                // Oblique projection in bind space keeps grain attached to moving skin.
                o.grainUV = float2(dot(i.bindPos, float3(1.19,.74,.12)), dot(i.bindPos, float3(-.22,.81,1.10))) * 9.0;
                return o;
            }

            half4 SkinFragment(Vary i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(GetWorldSpaceViewDir(i.ws));
                Light key = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half3 l = normalize(key.direction);
                half ng = SAMPLE_TEXTURE2D(_HideDetail, sampler_HideDetail, i.grainUV).r;
                #ifndef UNITY_COLORSPACE_GAMMA
                    ng = LinearToSRGB(ng);
                #endif
                half3 pigment = SAMPLE_TEXTURE2D(_Pigment, sampler_Pigment, i.grainUV*.205).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    pigment = LinearToSRGB(pigment);
                #endif
                half grain = dot(pigment, half3(.27h,.55h,.18h));
                // Screen-space surface gradient, measured against world position, 
                // keeps the scanned creases lit as the telephoto lens approaches.
                float3 dpX = ddx(i.ws), dpY = ddy(i.ws);
                float3 r1 = cross(dpY, n), r2 = cross(n, dpX);
                float determinant = dot(dpX,r1);
                float relief = grain*.0015 + ng*.00055;
                float3 gradient = (ddx(relief)*r1 + ddy(relief)*r2) * sign(determinant);
                float skinResponse = smoothstep(.19,.47,i.surface.x)*(1.0-.80*i.surface.y);
                n = normalize(n - gradient * (_SkinMetres*skinResponse/max(1e-7,abs(determinant))));
                half sky = saturate(n.y * .5h + .5h);
                // A registered specimen photograph supplies irregular growth
                // patterns on the shell and face; analytic skin remains exposed
                // near the edges of the plate and on the moving photophores.
                half4 specimen = SAMPLE_TEXTURE2D(_SpecimenPlate,sampler_SpecimenPlate,i.plate.xy);
                half mask = smoothstep(.78h,1.h,specimen.a)*i.plate.z*skinResponse;
                half3 base = lerp(i.baseColor,specimen.rgb,mask) * lerp(.82h, 1.13h, ng);
                base *= lerp(half3(1,1,1), clamp(.29h+pigment*2.65h,.49h,1.93h), skinResponse);
                base *= lerp(half3(1,1,1), half3(1.24h,1.10h,.88h), _Juvenile);
                // Harbor waves are measured in world metres. The darker water
                // band and moving rivulets stay synchronized when tape is rewound.
                float water = 1.15*sin(i.ws.x*.053 + _HarborTime*.98) + .62*sin(i.ws.z*.107 - _HarborTime*1.27);
                half wetBand = 1.h - smoothstep(.8, 23.0, i.ws.y-water);
                float2 runoffUV = float2(i.grainUV.x*1.36, i.ws.y*.019 + _HarborTime*.083);
                half run = SAMPLE_TEXTURE2D(_HideDetail,sampler_HideDetail,runoffUV).r;
                #ifndef UNITY_COLORSPACE_GAMMA
                    run = LinearToSRGB(run);
                #endif
                half wet = saturate(wetBand*.78h + smoothstep(.59h,.78h,run)*.32h*(1.h-abs(n.y)));
                base *= lerp(1.h,.70h,wet);
                half wrap = saturate((dot(l,n) + .22h) / 1.22h);
                half3 skyFill = lerp(half3(.21h,.27h,.26h), half3(.72h,.88h,1.04h), sky);
                half3 halfDir = normalize(l + v);
                half shine = pow(saturate(dot(halfDir,n)), lerp(91.h,15.h,saturate(i.surface.x-.23h*wet)));
                half rim = pow(1.h-saturate(dot(v,n)), 3.8h);
                half3 lit = base * (skyFill + key.color * wrap * key.shadowAttenuation);
                lit += key.color * shine * (.045h + .13h*(1-i.surface.x) + .13h*wet) * (.45h+.55h*ng) * key.shadowAttenuation;
                lit += half3(.055h,.072h,.075h) * rim * (.25h+.75h*sky+.53h*wet);
                half gill = smoothstep(.22h,.26h,i.surface.y)*(1.h-smoothstep(.285h,.32h,i.surface.y));
                half calfSignal = _Juvenile*gill*(.18h+.82h*_Signal);
                lit += base * i.surface.y * (.55h + 1.45h*_Signal);
                lit += half3(.25h,.112h,.034h)*calfSignal;
                float distanceToCamera = distance(i.ws, _WorldSpaceCameraPos);
                half maritimeHaze = saturate((distanceToCamera-660.0)*.00011);
                half weatherHaze = clamp((distanceToCamera-700.0)*.00050*max(0.,_HarborFog-.70),0.,.38);
                half fog = min(.48h, maritimeHaze + weatherHaze);
                return half4(lerp(lit, half3(.31h,.39h,.40h), fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0 ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attr { float4 p:POSITION; half3 n:NORMAL; };
            float4 ShadowVertex(Attr i) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(i.p.xyz);
                float3 n = TransformObjectToWorldNormal(i.n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 d = normalize(_LightPosition - p);
                #else
                    float3 d = _LightDirection;
                #endif
                float4 clip = TransformWorldToHClip(ApplyShadowBias(p, n, d));
                return ApplyShadowClamping(clip);
            }
            half4 ShadowFragment() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 DepthVertex(float4 p:POSITION):SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half DepthFragment(float4 p:SV_POSITION):SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
