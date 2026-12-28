// What a caught cat sees behind his head: near darkness while he breathes in, then jagged rays that jump twelve times a second like a drawn film.
Shader "SixtyFun/Nightmare"
{
    Properties { _Roar ("Roar", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Roar;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv - 0.5; return o; }
            float hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            half4 frag(V i) : SV_Target
            {
                float r = length(i.uv) * 7.0, a = atan2(i.uv.y, i.uv.x) / 6.2831853 + 0.5, tick = floor(_Time.y * 12.0);
                half3 calm = lerp(half3(0.075, 0.085, 0.075), half3(0.012, 0.010, 0.018), smoothstep(0.1, 1.5, r));
                float n = 26.0, k = a * n + hash(tick) * 1.0, id = fmod(floor(k), n), f = abs(frac(k) - 0.5) * 2.0;
                float wide = lerp(0.35, 0.85, hash(id + tick * 0.37)), from = lerp(0.15, 0.75, hash(id * 3.1 + tick));
                float ray = smoothstep(0.04, 0.0, f - wide * saturate((r - from) * 0.9));
                half3 hot = lerp(half3(0.80, 0.13, 0.06), half3(0.42, 0.03, 0.05), smoothstep(0.4, 2.4, r)), dark = half3(0.10, 0.01, 0.03);
                half3 yell = lerp(hot, dark, ray); yell += half3(0.95, 0.55, 0.12) * smoothstep(0.75, 0.15, r) * 0.6;
                return half4(lerp(calm, yell, _Roar), 1);
            }
            ENDHLSL
        }
    }
}
