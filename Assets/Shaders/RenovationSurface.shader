// 60s of Fun - Renovation Surface (URP 17 / Unity 6, Forward+ compatible)
// Old -> Clean directional wipe-fill with roller-stroke noisy edges, sabotage overlay with pulsing coral rim,
// and Black Tar mode. Driven per-zone through MaterialPropertyBlocks by RenovationZone.cs.
Shader "SixtyFun/RenovationSurface"
{
    Properties
    {
        _OldTex ("Old (plaster / peeling wallpaper / worn boards)", 2D) = "white" {}
        _CleanTex ("Clean (glossy paint / crisp wallpaper / varnished oak)", 2D) = "white" {}
        _MidTex ("Mid stage (fresh base coat)", 2D) = "white" {}
        _MidTint ("Mid Tint", Color) = (0.97,0.94,0.87,1)
        _ProgressA ("Stage A Progress (base coat)", Range(0,1)) = 0
        _UseMid ("Use Mid Stage", Range(0,1)) = 0
        _WipeModeB ("Stage B Mode (0 roller, 1 hanging strips)", Range(0,1)) = 0
        _Strips ("Wallpaper Strips", Float) = 6
        _SabotageTex ("Sabotage (paw streaks / claw gashes / trash)", 2D) = "white" {}
        _OldTint ("Old Tint", Color) = (1,1,1,1)
        _CleanTint ("Clean Tint", Color) = (1,1,1,1)
        _TexScale ("Texture Scale (xy)", Vector) = (1,1,0,0)
        _CleanProgress ("Clean Progress", Range(0,1)) = 0
        _SabotageAmount ("Sabotage Amount", Range(0,1)) = 0
        _UnderAttack ("Under Attack Pulse", Range(0,1)) = 0
        _TarMode ("Black Tar Mode", Range(0,1)) = 0
        _Highlight ("Aim Highlight", Range(0,1)) = 0
        _WipeStripes ("Roller Stripes", Float) = 7
        _RimColor ("Attack Rim Color", Color) = (1,0.38,0.32,1)
        _OldSmoothness ("Old Smoothness", Range(0,1)) = 0.12
        _CleanSmoothness ("Clean Smoothness", Range(0,1)) = 0.55
        [Header(Cats mode. Wreckage sets these per zone)]
        _Local ("Damage where the claws were (0 = old mode)", Range(0,1)) = 0
        _IsFloor ("Floor", Range(0,1)) = 0
        _TornMap ("Torn Cells", 2D) = "black" {}
        _RawTex ("Raw Wall, 4 x 3.05 m", 2D) = "white" {}
        _TornTex ("Under The Paper, 4 x 3.05 m", 2D) = "gray" {}
        _SkinUv ("Pattern From Mesh Uv", Range(0,1)) = 0
        _Panelling ("Wood Or Tile Below The Rail", Range(0,1)) = 0
        _PanelO ("Panel Corner", Vector) = (0,0,0,0)
        _PanelU ("Panel Right", Vector) = (1,0,0,0)
        _PanelV ("Panel Up", Vector) = (0,1,0,0)
        _HouseTint ("Tint Of The Neighbour Walls", Color) = (1,1,1,1)
        [Header(New look. HouseLook sets these per room)]
        _SF_Paper ("Paper Grade", Vector) = (1,1,1,1)
        _SF_Dado ("Panelling Grade", Vector) = (1,1,1,1)
        _SF_Floor ("Floor Grade", Vector) = (1,1,1,1)
        _SF_TornLo ("Under The Paper, Dark", Color) = (0.3,0.2,0.28,1)
        _SF_TornHi ("Under The Paper, Light", Color) = (0.6,0.42,0.5,1)
        _SF_BoardLo ("Bare Boards, Dark", Color) = (0.3,0.24,0.28,1)
        _SF_BoardHi ("Bare Boards, Light", Color) = (0.56,0.46,0.45,1)
        _SF_RawLo ("Raw Wall, Dark", Color) = (0.43,0.46,0.56,1)
        _SF_RawHi ("Raw Wall, Light", Color) = (0.68,0.69,0.72,1)
        _SF_DustLo ("Dusty Floor, Dark", Color) = (0.41,0.4,0.47,1)
        _SF_Sheet ("Size Of The Sheets, metres (z = raw sheet has the panelling too, w = every wall its own part)", Vector) = (4,3.05,0,0)
        _SF_DustHi ("Dusty Floor, Light", Color) = (0.61,0.59,0.63,1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_OldTex);      SAMPLER(sampler_OldTex);
        TEXTURE2D(_CleanTex);    SAMPLER(sampler_CleanTex);
        TEXTURE2D(_MidTex);      SAMPLER(sampler_MidTex);
        TEXTURE2D(_SabotageTex); SAMPLER(sampler_SabotageTex);
        TEXTURE2D(_TornMap); SAMPLER(sampler_TornMap);
        TEXTURE2D(_RawTex); TEXTURE2D(_TornTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _OldTex_ST;
            float4 _CleanTex_ST;
            float4 _SabotageTex_ST;
            half4 _OldTint;
            half4 _CleanTint;
            float4 _TexScale;
            half _CleanProgress;
            half _SabotageAmount;
            half _UnderAttack;
            half _TarMode;
            half _Highlight;
            float _WipeStripes;
            half4 _RimColor;
            half _OldSmoothness;
            half _CleanSmoothness;
            float4 _MidTex_ST;
            half4 _MidTint;
            half _ProgressA;
            half _UseMid;
            half _WipeModeB;
            float _Strips;
            half _Local;
            half _IsFloor;
            half4 _HouseTint;
            half _SkinUv;
            half _Panelling;
            float4 _PanelO;
            float4 _PanelU;
            float4 _PanelV;
            half4 _SF_Paper, _SF_Dado, _SF_Floor, _SF_TornLo, _SF_TornHi, _SF_BoardLo, _SF_BoardHi, _SF_RawLo, _SF_RawHi, _SF_DustLo, _SF_DustHi;
            float4 _SF_Sheet;
        CBUFFER_END

        float SF_Hash11(float p) { p = frac(p * 0.1031); p *= p + 33.33; p *= p + p; return frac(p); }
        float SF_Hash21(float2 p) { float3 p3 = frac(float3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
        float SF_Noise(float2 p)
        {
            float2 i = floor(p); float2 f = frac(p);
            float a = SF_Hash21(i), b = SF_Hash21(i + float2(1,0)), c = SF_Hash21(i + float2(0,1)), d = SF_Hash21(i + float2(1,1));
            float2 u = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }
        float SF_Fbm(float2 p) { return SF_Noise(p) * 0.55 + SF_Noise(p * 2.13 + 7.1) * 0.3 + SF_Noise(p * 4.37 + 3.3) * 0.15; }

        // 1 = clean. Roller-stroke wipe from uv.y = 0 upward; every vertical stripe has its own lead so
        // walls transform stroke-by-stroke instead of a flat line.
        float SF_CleanMaskP(float2 uv, float progress, out float edgeBand)
        {
            const float W = 0.32;
            float stripe = floor(uv.x * _WipeStripes);
            float lead = SF_Hash11(stripe + 3.7) * W;
            float ragged = (SF_Noise(float2(uv.x * 38.0, stripe)) - 0.5) * 0.06;
            float t = uv.y + lead + ragged;
            float front = progress * (1.0 + W + 0.04) - 0.02;
            float d = front - t;
            edgeBand = saturate(1.0 - abs(d) / 0.08) * step(0.001, progress) * step(progress, 0.999);
            return smoothstep(-0.008, 0.008, d);
        }

        float SF_SabotageMask(float2 uv, float3 posWS)
        {
            float n = SF_Fbm(posWS.xz * 1.7 + posWS.y * 1.3 + uv * 3.1);
            float thr = _SabotageAmount * 1.15;
            return smoothstep(thr, thr - 0.06, n) * step(0.001, _SabotageAmount);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SF_LOOK
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "RenovationToon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(p.positionCS.z);
                return OUT;
            }

            // Cats mode: raw | fresh | wrecked must read in a second and without colour, so each state has its own shape:
            // raw = pale plaster with patches and plumb lines, fresh = one even pattern, wrecked = dark holes with a white torn rim.
            float _SF_Full;      // 1 = compute everything, for measuring (CatsPerf)
            half4 LocalFrag(Varyings IN)
            {
                // the whole surface shares these answers, so the branches are cheap: a finished wall has no raw side, an unhurt one no holes
                bool needRaw = _IsFloor > 0.5 || _CleanProgress < 1.0 || _SF_Full > 0.5, hurt = _SabotageAmount >= 0.001 || _SF_Full > 0.5;
                float3 rel = IN.positionWS - _PanelO.xyz;
                float2 m = float2(dot(rel, _PanelU.xyz), dot(rel, _PanelV.xyz)), uv = m / _TexScale.xy;
                // rooms without a work wall read one long sheet; w: every wall starts at its own place on it (south, west, east), so no two say the same
                float2 sheet = (m + float2(_SF_Sheet.w > 0.5 ? (_PanelU.z > 0.5 ? 3.5 : _PanelU.z < -0.5 ? 6.9 : 0.0) : 0.0, 0.0)) / _SF_Sheet.xy;
                half3 house = _HouseTint.rgb;
                half3 fresh = SAMPLE_TEXTURE2D(_CleanTex, sampler_CleanTex, (_SkinUv > 0.5 ? IN.uv : m) * _CleanTex_ST.xy).rgb * _CleanTint.rgb * house;
                half3 raw = fresh; half gloss = 0; float tapeMask = 0;
                // a finished floor is the same floor as around it: same pattern, same phase, no rectangle
                if (_IsFloor > 0.5) fresh = SAMPLE_TEXTURE2D(_CleanTex, sampler_CleanTex, IN.positionWS.xz).rgb * _CleanTint.rgb * house;
                float edge = 0, clean = 0;
                if (_IsFloor > 0.5)
                {
                    float2 e = min(m, _TexScale.xy - m); float side = min(e.x, e.y);
                    half dust = smoothstep(0.35, 0.7, SF_Fbm(m * 2.3)) * 0.34 + 0.18;
                    raw = lerp(fresh * 0.75, half3(0.60, 0.55, 0.50), dust);
                    float along = e.x < e.y ? m.y : m.x;
                    float tape = step(0.03, side) * step(side, 0.085) * step(0.05, frac(along / 0.8 + SF_Hash11(floor(along / 0.8)) * 0.1));
                    raw = lerp(raw, half3(0.16, 0.42, 0.56), tape); tapeMask = tape;
                    clean = SF_CleanMaskP(uv, _CleanProgress, edge);
                    gloss = 0.08 * clean;
                }
                else
                {
                    UNITY_BRANCH if (needRaw)
                    {
                    raw = SAMPLE_TEXTURE2D(_RawTex, sampler_OldTex, sheet).rgb * 0.72;
                    // panelling is not papered: before its turn it is sanded and dusty
                    if (_Panelling > 0.5) raw = lerp(dot(fresh, half3(0.3, 0.59, 0.11)).xxx * half3(0.62, 0.56, 0.50), half3(0.50, 0.45, 0.39), smoothstep(0.35, 0.7, SF_Fbm(m * 2.6)) * 0.45 + 0.1);
                    }
                    float n = max(1.0, _Strips), sx = uv.x * n, si = floor(sx), sf = frac(sx), sp = saturate(_CleanProgress * n - si);
                    float d = sp * 1.05 - (1.0 - uv.y) + (SF_Noise(float2(m.x * 6.0, si * 3.1)) - 0.5) * 0.025;
                    clean = smoothstep(-0.004, 0.004, d) * step(0.001, sp);
                    edge = saturate(1.0 - abs(d) / 0.06) * step(0.001, sp) * step(sp, 0.999);
                    if (_Panelling < 0.5)
                    {
                        // real paper: the print is pressed in, sheets differ a little, and the edge of each one catches the light over a thin shadow
                        float2 puv = (_SkinUv > 0.5 ? IN.uv : m) * _CleanTex_ST.xy;
                        half lum = dot(SAMPLE_TEXTURE2D(_CleanTex, sampler_CleanTex, puv + float2(0.0035, -0.0045) * _CleanTex_ST.xy).rgb, half3(0.3, 0.59, 0.11)) - dot(SAMPLE_TEXTURE2D(_CleanTex, sampler_CleanTex, puv).rgb, half3(0.3, 0.59, 0.11));
                        fresh *= 1.0 + clamp(lum, -0.25, 0.25) * 0.55;
                        fresh *= 0.965 + 0.07 * SF_Hash11(si + 1.7);
                        float fromSeam = sf * _TexScale.x / n, toSeam = (1.0 - sf) * _TexScale.x / n;
                        fresh *= 1.0 - 0.30 * smoothstep(0.010, 0.002, toSeam) - 0.10 * smoothstep(0.045, 0.0, toSeam);
                        fresh += 0.10 * fresh * smoothstep(0.012, 0.003, fromSeam);
                        gloss = 0.05 * clean;
                    }
                }
            #if defined(_SF_LOOK)
                {
                    float2 guv = _IsFloor > 0.5 ? IN.positionWS.xz : (_SkinUv > 0.5 ? IN.uv : m) * _CleanTex_ST.xy;
                    half3 flat = SAMPLE_TEXTURE2D_LOD(_CleanTex, sampler_CleanTex, guv, 9.0).rgb * _CleanTint.rgb * house;
                    fresh = SF_Grade(lerp(fresh, flat, _SF_Calm), _IsFloor > 0.5 ? _SF_Floor : _Panelling > 0.5 ? _SF_Dado : _SF_Paper);
                    // a room with sheets of its own (alpha 0 in the light end) keeps their colours; the others are two-tone
                    UNITY_BRANCH if (needRaw)
                    {
                    if (_IsFloor > 0.5 && _SF_DustHi.a < 0.5) raw = lerp(SAMPLE_TEXTURE2D(_RawTex, sampler_OldTex, sheet).rgb, half3(0.10, 0.25, 0.33), tapeMask);
                    else if (_IsFloor < 0.5 && _SF_RawHi.a < 0.5) raw = _SF_Sheet.z > 0.5 ? SAMPLE_TEXTURE2D(_RawTex, sampler_OldTex, sheet).rgb : _Panelling > 0.5 ? SF_Duo(raw, _SF_RawLo.rgb, _SF_RawHi.rgb, 0.26h, 0.62h) : raw / 0.72h;
                    else raw = _IsFloor > 0.5 ? lerp(SF_Duo(raw, _SF_DustLo.rgb, _SF_DustHi.rgb, 0.10h, 0.34h), raw, step(raw.r * 1.8, raw.b)) : SF_Duo(raw, _SF_RawLo.rgb, _SF_RawHi.rgb, 0.26h, 0.62h);
                    }
                }
            #endif
                half3 albedo = lerp(raw, lerp(fresh, fresh * 1.15 + 0.06, edge * 0.6), clean);

                UNITY_BRANCH if (hurt)
                {
                float2 wob = float2(SF_Noise(m * 6.0) - 0.5, SF_Noise(m * 6.0 + 31.7) - 0.5) * 0.16 + float2(SF_Noise(m * 21.0 + 5.0) - 0.5, SF_Noise(m * 21.0 + 57.0) - 0.5) * 0.06;
                half t = SAMPLE_TEXTURE2D(_TornMap, sampler_TornMap, (m + wob) / _TexScale.xy).r * step(0.001, _SabotageAmount);
                // fibres along the rip, a wide pale core with a thin bright lip, and the whole paper above throwing its shadow into the hole
                t += (SF_Noise(m * float2(95.0, 38.0)) - 0.5) * 0.09 * step(0.05, t) * step(t, 0.9);
                half above = SAMPLE_TEXTURE2D(_TornMap, sampler_TornMap, (m + wob + float2(0.022, 0.055)) / _TexScale.xy).r;
                half hole = smoothstep(0.49, 0.52, t), rim = smoothstep(0.29, 0.32, t) * (1.0 - hole), lip = smoothstep(0.41, 0.45, t) * (1.0 - hole);
                half shade = hole * (1.0 - smoothstep(0.40, 0.66, above)) * (1.0 - _IsFloor);
                albedo *= 1.0 - 0.16 * smoothstep(0.16, 0.29, t) * (1.0 - rim);
                half3 layer = SAMPLE_TEXTURE2D(_TornTex, sampler_OldTex, sheet).rgb;
            #if defined(_SF_LOOK)
                if ((_IsFloor > 0.5 ? _SF_BoardHi.a : _SF_TornHi.a) > 0.5) layer = _IsFloor > 0.5 ? SF_Duo(layer, _SF_BoardLo.rgb, _SF_BoardHi.rgb, 0.03h, 0.21h) : SF_Duo(layer, _SF_TornLo.rgb, _SF_TornHi.rgb, 0.08h, 0.36h);
            #endif
                half3 under = layer * lerp(0.62, 1.0, smoothstep(0.52, 0.74, t)) * (1.0 - 0.42 * shade);
                albedo = lerp(albedo, _IsFloor + _Panelling > 0.5 ? half3(0.80, 0.58, 0.38) : lerp(half3(0.80, 0.70, 0.56), half3(0.97, 0.93, 0.84), lip), rim);
                albedo = lerp(albedo, under, hole);
                gloss *= 1.0 - saturate(hole + rim);
                }
                half3 color = SF_ToonLight(albedo, normalize(IN.normalWS), IN.positionWS, IN.positionCS, gloss) + fresh * _Highlight * 0.12;
                return half4(MixFog(color, IN.fogFactor), 1);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                if (_Local > 0.5) return LocalFrag(IN);
                float2 tuv = IN.uv * _TexScale.xy;
                half3 oldCol = SAMPLE_TEXTURE2D(_OldTex, sampler_OldTex, tuv * _OldTex_ST.xy + _OldTex_ST.zw).rgb * _OldTint.rgb;
                half3 cleanCol = SAMPLE_TEXTURE2D(_CleanTex, sampler_CleanTex, tuv * _CleanTex_ST.xy + _CleanTex_ST.zw).rgb * _CleanTint.rgb;
                half4 sab = SAMPLE_TEXTURE2D(_SabotageTex, sampler_SabotageTex, tuv * 1.3 * _SabotageTex_ST.xy + _SabotageTex_ST.zw);

                half3 midCol = SAMPLE_TEXTURE2D(_MidTex, sampler_MidTex, tuv * _MidTex_ST.xy + _MidTex_ST.zw).rgb * _MidTint.rgb;

                // stage A (optional): old -> fresh base coat, roller strokes
                float edgeA = 0;
                float maskA = _UseMid > 0.5 ? SF_CleanMaskP(IN.uv, _ProgressA, edgeA) : 0;
                half3 albedo = lerp(oldCol, midCol, maskA);
                half smooth = lerp(_OldSmoothness, 0.35, maskA);
                smooth = max(smooth, edgeA * 0.9 * maskA);

                // stage B: roller wipe, or wallpaper strips hung top-down one after another with visible seams
                float edge, clean, seam = 0;
                if (_WipeModeB > 0.5)
                {
                    float n = max(1.0, _Strips);
                    float sx = IN.uv.x * n;
                    float si = floor(sx);
                    float sf = frac(sx);
                    float sp = saturate(_CleanProgress * n - si);
                    float wav = (SF_Noise(float2(IN.uv.x * 26.0, si * 3.1)) - 0.5) * 0.025;
                    float d = sp * 1.05 - (1.0 - IN.uv.y) + wav;
                    clean = smoothstep(-0.004, 0.004, d) * step(0.001, sp);
                    edge = saturate(1.0 - abs(d) / 0.06) * step(0.001, sp) * step(sp, 0.999);
                    seam = saturate(1.0 - min(sf, 1.0 - sf) / 0.012);
                }
                else clean = SF_CleanMaskP(IN.uv, _CleanProgress, edge);
                half3 finalCol = cleanCol * (1.0 - seam * 0.16 * clean);
                albedo = lerp(albedo, finalCol, clean);
                smooth = lerp(smooth, _CleanSmoothness, clean);
                smooth = max(smooth, edge * 0.92 * clean);             // wet paint / fresh paste sheen at the working edge
                albedo = lerp(albedo, finalCol * 1.08, edge * clean * 0.5);

                float sMask = SF_SabotageMask(IN.uv, IN.positionWS) * saturate(sab.a + 0.35);
                // v8: tar is a saturated aubergine goo with lighter puddle centres, never a black hole
                half tarN = SF_Noise(IN.uv * 9.0 + 3.7);
                half3 tar = lerp(half3(0.2, 0.09, 0.16), half3(0.34, 0.16, 0.27), smoothstep(0.55, 0.8, tarN));
                half3 sabCol = lerp(sab.rgb, tar, _TarMode);
                albedo = lerp(albedo, sabCol, sMask);
                smooth = lerp(smooth, lerp(0.08, 0.93, _TarMode), sMask);

            #if defined(_SF_LOOK)
                return half4(MixFog(SF_ToonLight(albedo, normalize(IN.normalWS), IN.positionWS, IN.positionCS, 0.05h), IN.fogFactor), 1);
            #else
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalize(IN.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.fogCoord = IN.fogFactor;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = 0;
                s.specular = 0;
                s.smoothness = smooth;
                s.occlusion = 1;
                s.alpha = 1;
                s.normalTS = half3(0, 0, 1);

                float border = 1.0 - smoothstep(0.0, 0.07, min(min(IN.uv.x, 1.0 - IN.uv.x), min(IN.uv.y, 1.0 - IN.uv.y)));
                float pulse = 0.55 + 0.45 * sin(_Time.y * 12.0);
                s.emission = _RimColor.rgb * (border * pulse * _UnderAttack * 1.6 + sMask * _UnderAttack * 0.18)
                           + cleanCol * _Highlight * 0.12;

                half4 color = UniversalFragmentPBR(inputData, s);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1;
                return color;
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };

            V ShadowVert(A IN)
            {
                V OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                OUT.positionCS = ApplyShadowClamping(positionCS);
                return OUT;
            }
            half4 ShadowFrag(V IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };
            V DepthVert(A IN) { V OUT; UNITY_SETUP_INSTANCE_ID(IN); OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz); return OUT; }
            half DepthFrag(V IN) : SV_Target { return IN.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V DNVert(A IN) { V OUT; UNITY_SETUP_INSTANCE_ID(IN); OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz); OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS); return OUT; }
            half4 DNFrag(V IN) : SV_Target { return half4(NormalizeNormalPerPixel(IN.normalWS), 0.0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
