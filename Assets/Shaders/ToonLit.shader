// 60s of Fun - stylized toy-box toon shader v2 (URP 17, Forward+, SRP Batcher + GPU instancing)
// v1: 2-band cel ramp, tinted shadows, main-light shadows, additional lights, blob highlight, rim, emission, inverted-hull
//     ink outline from import-time smoothed normals (UV3).
// v2 (art pass v8, all new features default OFF so v1 materials look identical):
//   _Bands 3        - optional mid-tone band (2-step -> 3-step cel ramp)
//   _MapGloss       - palette atlas alpha drives the surface response: 0 matte, 0.5 gloss, 1 metal
//   _VertexAO       - vertex colour R = baked ambient occlusion (darkens albedo + ambient, deepens shadow tint);
//                     when > 0.5 vertex colour B also scales the outline width per part (B * 2 x _OutlineWidth)
//   _AccentStrength - vertex colour G = "you can use this" mask -> mint rim (_AccentColor), light independent
//   _RimLightGate   - rim only on the lit side (no glowing silhouettes in shadow)
//   _OutlineMaxDist - distance up to which the outline keeps a constant pixel width (then it thins with distance)
//   outline colour is taken from the sampled base map (palette cell) instead of the material colour only
//   Meta pass for lightmapping / GI previews.
Shader "SixtyFun/ToonLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.62,0.5,0.62,1)
        _RampThreshold ("Ramp Threshold", Range(0,1)) = 0.52
        _RampSmooth ("Ramp Smoothness", Range(0.001,0.5)) = 0.07
        [IntRange] _Bands ("Cel Bands (2 or 3)", Range(2,3)) = 2
        _MidTone ("3-band Mid Tone", Range(0,1)) = 0.55
        _SpecStrength ("Highlight Strength", Range(0,2)) = 0.25
        _Gloss ("Highlight Size", Range(1,256)) = 48
        [Toggle] _MapGloss ("Base Map Alpha = Gloss/Metal Mask", Float) = 0
        _RimStrength ("Rim Strength", Range(0,2)) = 0.35
        _RimPower ("Rim Power", Range(0.5,8)) = 3
        _RimLightGate ("Rim Light Gate", Range(0,1)) = 0
        _VertexAO ("Vertex AO (colour R)", Range(0,1)) = 0
        _AccentColor ("Accent Rim Color", Color) = (0.204,0.722,0.537,1)
        _AccentStrength ("Accent Rim (colour G mask)", Range(0,2)) = 0
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _OutlineWidth ("Outline Width", Range(0,4)) = 1
        _OutlineColor ("Outline Color", Color) = (0.16,0.13,0.16,1)
        _OutlineTintMix ("Outline Tint From Base", Range(0,1)) = 0.35
        _OutlineMaxDist ("Outline Constant-Width Distance", Range(1,30)) = 6
        [Toggle] _Hero ("Cat Or Painter", Float) = 0
        [HideInInspector] _Flush ("Red Face", Range(0,1)) = 0
        [HideInInspector] _FlushAt ("Face (world)", Vector) = (0,0,0,0)
        _Grade ("New Look Grade (rgb x, a saturation)", Vector) = (1,1,1,1)
        _Sway ("Draught (metres, world y of the rail, direction x z)", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half _RampThreshold;
            half _RampSmooth;
            half _Bands;
            half _MidTone;
            half _SpecStrength;
            half _Gloss;
            half _MapGloss;
            half _RimStrength;
            half _RimPower;
            half _RimLightGate;
            half _VertexAO;
            half4 _AccentColor;
            half _AccentStrength;
            half4 _EmissionColor;
            half _OutlineWidth;
            half4 _OutlineColor;
            half _OutlineTintMix;
            half _OutlineMaxDist;
            half _Hero;
            half _Flush;
            float4 _FlushAt;
            half4 _Grade;
            float4 _Sway;
        CBUFFER_END
        #define SF_FEET
        float4 _SF_Feet[4];                          // cats and painter: xyz on the ground, w radius (0 = nobody)

        // A curtain in a draught: still at the rail, held by the tie, free at the hem. It bulges away from a cat that comes close.
        float3 SF_Swayed(float3 ws)
        {
            if (_Sway.x <= 0) return ws;
            float2 side = float2(_Sway.w, -_Sway.z); float k = saturate((_Sway.y - ws.y) / 1.92), along = dot(ws.xz, side), t = _Time.y, tie = (k - 0.62) / 0.15, hold = k * k * (1.0 - 0.82 * exp(-tie * tie)) + 0.30 * sin(3.14159 * saturate(k / 0.62));
            float gust = 0.68 + 0.32 * sin(t * 0.37 + along * 0.4), wave = sin(t * 1.25 - k * 2.6 + along * 3.0) * 0.65 + sin(t * 2.7 - k * 5.0 + along * 7.0) * 0.35, push = 0;
            for (int i = 0; i < 4; i++) if (_SF_Feet[i].w > 0) { float3 d = ws - _SF_Feet[i].xyz; if (abs(d.y - 0.3) < 0.7) push += saturate(1.0 - length(d.xz) / 0.9); }
            float a = _Sway.x * hold * (0.12 + wave * gust * 0.30) + 0.07 * hold * min(push, 1.0); ws.xz += _Sway.zw * a + side * _Sway.x * hold * gust * sin(t * 0.95 - k * 2.2 + along * 0.6); return ws;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SF_LOOK
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RenovationToon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                half2 vcol : TEXCOORD4;      // x = AO, y = accent mask
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionWS = SF_Swayed(TransformObjectToWorld(IN.positionOS.xyz));
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                OUT.vcol = IN.color.rg;
                return OUT;
            }

            half RampStep(half x, half t) { return smoothstep(t - _RampSmooth, t + _RampSmooth, x); }

            // 2-band: shadow | lit.  3-band: shadow | mid tone | lit (mid band sits 0.22 below the main threshold).
            half Ramp(half ndl)
            {
                half x = ndl * 0.5h + 0.5h;
                half main = RampStep(x, _RampThreshold);
                if (_Bands < 2.5h) return main;
                half low = RampStep(x, _RampThreshold - 0.22h);
                return lerp(low * _MidTone, 1.0h, main);
            }

            struct Surf { half3 albedo; half spec; half gloss; half metal; };

            half3 ToonLight(Light light, Surf s, half3 N, half3 V, half shadowedAtten, half3 shadowTint, out half lit)
            {
                half3 L = light.direction;
                half ndl = dot(N, L);
                lit = Ramp(ndl) * shadowedAtten;
                half3 shade = lerp(shadowTint, half3(1, 1, 1), lit);
                half3 H = SafeNormalize(L + V);
                half spec = smoothstep(0.82h, 0.86h, pow(saturate(dot(N, H)), s.gloss)) * s.spec * lit;
                half3 specCol = lerp(half3(1, 1, 1), s.albedo * 1.6h + 0.25h, s.metal);   // metals tint their highlight
                return (s.albedo * shade + spec * specCol) * light.color;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                Surf s;
                s.albedo = tex.rgb * _BaseColor.rgb;
                half mask = _MapGloss > 0.5h ? tex.a : 0.0h;
                half isGloss = saturate(mask * 2.0h);
                s.metal = saturate(mask * 2.0h - 1.0h);
                s.spec = lerp(_SpecStrength, 0.55h, isGloss) + s.metal * 0.3h;
                s.gloss = lerp(_Gloss, 40.0h, isGloss) * lerp(1.0h, 0.55h, s.metal);
                s.albedo *= lerp(1.0h, 0.78h, s.metal);
                // anger: skin (warm, middling bright and saturated) near the head turns red; hair, whites and the hat keep their colour
                if (_Flush > 0.001h)
                {
                    half hi = max(s.albedo.r, max(s.albedo.g, s.albedo.b)), lo = min(s.albedo.r, min(s.albedo.g, s.albedo.b)), sat = (hi - lo) / max(hi, 0.001h);
                    half skin = smoothstep(0.14h, 0.26h, hi) * smoothstep(0.40h, 0.52h, sat) * step(s.albedo.g, s.albedo.r) * step(s.albedo.b, s.albedo.g + 0.02h) * (1.0h - smoothstep(0.36, 0.44, distance(IN.positionWS, _FlushAt.xyz))) * smoothstep(_FlushAt.y - 0.17, _FlushAt.y - 0.11, IN.positionWS.y);
                    s.albedo = lerp(s.albedo, half3(hi * 1.12h, hi * 0.20h, hi * 0.15h), skin * _Flush * 0.85h);
                }

                half ao = lerp(1.0h, IN.vcol.x, _VertexAO);
                s.albedo *= lerp(1.0h, ao, 0.55h);
                half3 shadowTint = _ShadowTint.rgb * lerp(1.0h, ao, 0.35h);

                half3 N = normalize(IN.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);

            #if defined(_SF_LOOK)
                {
                    if (_Hero < 0.5h) s.albedo = SF_Grade(SF_Grade(s.albedo, _Grade), _SF_Props);
                    half key = 0; half3 c = SF_House(s.albedo, N, V, IN.positionWS, IN.positionCS, ao, s.spec * (s.metal > 0.5h ? 0.8h : 0.35h), s.gloss, _Hero, key);
                    c += smoothstep(0.45h, 0.55h, pow(1.0h - saturate(dot(N, V)), _RimPower)) * IN.vcol.y * _AccentStrength * _AccentColor.rgb + _EmissionColor.rgb;
                    return half4(MixFog(c, ComputeFogFactor(IN.positionCS.z)), 1);
                }
            #else

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                half4 shadowMask = half4(1, 1, 1, 1);
                Light mainLight = GetMainLight(inputData.shadowCoord, IN.positionWS, shadowMask);
                half mainLit;
                half3 color = ToonLight(mainLight, s, N, V, mainLight.shadowAttenuation * mainLight.distanceAttenuation, shadowTint, mainLit);

            #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    Light dl = GetAdditionalLight(lightIndex, IN.positionWS, shadowMask);
                    half dlLit;
                    color += ToonLight(dl, s, N, V, dl.shadowAttenuation * dl.distanceAttenuation, shadowTint, dlLit);
                }
                #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, IN.positionWS, shadowMask);
                    half atten = l.distanceAttenuation * l.shadowAttenuation;
                    half w = Ramp(dot(N, l.direction)) * saturate(atten * 1.6h);
                    color += s.albedo * l.color * w * 0.9h;
                LIGHT_LOOP_END
            #endif

                half3 ambient = SampleSH(N);
                color += s.albedo * ambient * 0.85h * ao;
                half fres = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half rim = smoothstep(0.45h, 0.55h, fres);
                half gate = lerp(1.0h, 0.25h + 0.75h * mainLit, _RimLightGate);
                color += rim * _RimStrength * gate * (mainLight.color * 0.35h + ambient * 0.6h) * s.albedo;
                color += rim * IN.vcol.y * _AccentStrength * _AccentColor.rgb;
                color += _EmissionColor.rgb;
                color = MixFog(color, ComputeFogFactor(IN.positionCS.z));
                return half4(color, 1);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _SF_LOOK
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 smoothN : TEXCOORD3; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V2 { float4 positionCS : SV_POSITION; float fog : TEXCOORD0; half3 ink : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            half4 _SF_Line;

            V2 vert(A IN)
            {
                V2 OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 n = dot(IN.smoothN.xyz, IN.smoothN.xyz) > 0.01 ? IN.smoothN.xyz : IN.normalOS;
                float4 pos = TransformWorldToHClip(SF_Swayed(TransformObjectToWorld(IN.positionOS.xyz)));
                float3 nWS = TransformObjectToWorldNormal(n);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = max(length(nCS), 1e-4);
                float aspect = _ScreenParams.y / _ScreenParams.x;
                // v8 palette meshes carry a per-part outline multiplier in vertex colour B (0.5 = 1x); v1 meshes ignore it
                float inkScale = _VertexAO > 0.5h ? IN.color.b * 2.0 : 1.0;
                float2 offset = nCS / len * _OutlineWidth * inkScale * 0.0024 * float2(aspect, 1);
                // constant pixel width up to _OutlineMaxDist, then the line thins with distance (no fat far outlines)
                pos.xy += offset * min(pos.w, _OutlineMaxDist);
                OUT.positionCS = pos;
                OUT.fog = ComputeFogFactor(pos.z);
                half3 baseCol = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(IN.uv, _BaseMap), 0).rgb * _BaseColor.rgb;
                OUT.ink = lerp(_OutlineColor.rgb, baseCol * 0.28h, _OutlineTintMix);
                // line weight as depth: heroes keep the dark ink, the house is drawn in darker versions of its own colours that fade with distance
            #if defined(_SF_LOOK)
                if (_Hero < 0.5h) OUT.ink = lerp(_OutlineColor.rgb, baseCol * _SF_Line.w, lerp(_SF_Line.x, _SF_Line.y, saturate((pos.w - 1.5) / _SF_Line.z)));
            #endif
                return OUT;
            }

            half4 frag(V2 IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                return half4(MixFog(IN.ink, IN.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V2 { float4 positionCS : SV_POSITION; };
            V2 ShadowVert(A IN)
            {
                V2 OUT; UNITY_SETUP_INSTANCE_ID(IN);
                float3 positionWS = SF_Swayed(TransformObjectToWorld(IN.positionOS.xyz));
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                OUT.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
                return OUT;
            }
            half4 ShadowFrag(V2 IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DV
            #pragma fragment DF
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V2 { float4 positionCS : SV_POSITION; };
            V2 DV(A IN) { V2 OUT; UNITY_SETUP_INSTANCE_ID(IN); OUT.positionCS = TransformWorldToHClip(SF_Swayed(TransformObjectToWorld(IN.positionOS.xyz))); return OUT; }
            half DF(V2 IN) : SV_Target { return IN.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DV
            #pragma fragment DF
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V2 { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; };
            V2 DV(A IN) { V2 OUT; UNITY_SETUP_INSTANCE_ID(IN); OUT.positionCS = TransformWorldToHClip(SF_Swayed(TransformObjectToWorld(IN.positionOS.xyz))); OUT.n = TransformObjectToWorldNormal(IN.normalOS); return OUT; }
            half4 DF(V2 IN) : SV_Target { return half4(NormalizeNormalPerPixel(IN.n), 0); }
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode"="Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex MV
            #pragma fragment MF
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 positionOS : POSITION; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct V2 { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V2 MV(A IN) { V2 OUT; OUT.positionCS = UnityMetaVertexPosition(IN.positionOS.xyz, IN.uv1, IN.uv2); OUT.uv = TRANSFORM_TEX(IN.uv0, _BaseMap); return OUT; }
            half4 MF(V2 IN) : SV_Target
            {
                UnityMetaInput m = (UnityMetaInput)0;
                m.Albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                m.Emission = _EmissionColor.rgb;
                return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
