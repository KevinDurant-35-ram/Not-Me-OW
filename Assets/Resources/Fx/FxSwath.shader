// Полоса не той краски поверх обоев. _Reveal растёт снизу вверх за валиком, _Drip отпускает капли, _Wipe стирает сверху вниз.
Shader "Cats/FxSwath"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("T_Fx_PinkSwath", 2D) = "white" {}
        _Color ("Оттенок", Color) = (1,1,1,1)
        _Reveal ("Покрашено 0..1", Range(0,1)) = 1
        _Drip ("Капли 0..1", Range(0,1)) = 1
        _Wipe ("Стёрто 0..1 (меньше нуля: не стирали)", Range(-1,1)) = -1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "FxSwath"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SF_LOOK
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/RenovationToon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Reveal, _Drip, _Wipe;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; };
            V Vert(A i) { V o; o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target
            {
                float u = i.uv.x, v = 1.0 - i.uv.y; half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color; float b = frac(abs(sin(floor(u * 38.0) * 12.9898) * 43758.5453));
                float q = 1.0 - _Reveal * 1.08 + 0.055 * b; c.a *= smoothstep(q - 0.004, q + 0.004, v);                                      // щетинистый передний край
                float d = 0.835 + 0.165 * _Drip; if (v > 0.835) c.a *= 1.0 - smoothstep(d - 0.01, d, v);
                float w = _Wipe * 1.1 - 0.05 + 0.03 * sin(u * 11.0 + _Wipe * 40.0), s = 1.0 - smoothstep(w - 0.03, w, v);
                c.a = lerp(c.a, c.a * 0.30 * step(0.55, b) * (1.0 - smoothstep(0.55, 1.0, _Wipe)), s);                                       // за тряпкой остаются разводы
                clip(c.a - 0.004); return half4(SF_ToonLight(c.rgb, normalize(i.n), i.w, i.pos, 0.0h) * c.a, c.a);
            }
            ENDHLSL
        }
    }
}
