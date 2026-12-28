// The light of a hint. Mode 1: a column over a thing, 2: a claw stroke playing on a wall, 3: chevrons running along the way.
Shader "SixtyFun/GuideGlow"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,0.75,0.3,1)
        _Mode ("Mode", Float) = 1
        _Fade ("Fade", Range(0,1)) = 1
        _Long ("Trail Length, m", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint; float _Mode; half _Fade; float _Long;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }

            // distance to a segment, for the claw lines
            float Seg(float2 p, float2 a, float2 b, out float along) { float2 d = b - a; along = saturate(dot(p - a, d) / dot(d, d)); return length(p - a - d * along); }

            half4 frag(V i) : SV_Target
            {
                half beat = 0.5 + 0.5 * sin(_Time.y * 5.5); half3 c = _Tint.rgb, hot = lerp(_Tint.rgb, 1, 0.75);
                if (_Mode < 1.5)
                {
                    if (i.uv.x < 1.0) { half up = 1 - i.uv.y; return half4(lerp(c, hot, up * up), up * up * lerp(0.30, 0.55, beat) * _Fade); }
                    float r = i.uv.y, wave = frac(_Time.y * 0.8);
                    half ring = smoothstep(0.10, 0.03, abs(r - 0.93)), run = smoothstep(0.12, 0.0, abs(r - wave)) * (1 - wave);
                    return half4(lerp(c, hot, ring), saturate(ring * 0.9 + run * 0.8 + r * r * 0.25) * _Fade);
                }
                if (_Mode < 2.5)
                {
                    float2 p = i.uv - 0.5; float2 q = abs(p) - 0.36; float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - 0.09;
                    half frame = smoothstep(0.022, 0.010, abs(d + 0.012)), halo = exp(-abs(d) * 22) * lerp(0.35, 0.8, beat), fill = step(d, 0) * 0.10;
                    // four claws go down the wall, wait, and start again
                    float t = frac(_Time.y * 0.75), head = smoothstep(0.05, 0.55, t), gone = smoothstep(0.75, 1.0, t); half claw = 0;
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        float x = -0.21 + k * 0.14, along; float dist = Seg(p, float2(x + 0.05, 0.27 - abs(k - 1.5) * 0.03), float2(x - 0.05, -0.27 + abs(k - 1.5) * 0.03), along);
                        float w = 0.026 * (1 - pow(abs(along * 2 - 1), 3) * 0.8); claw = max(claw, smoothstep(w, w * 0.55, dist) * step(along, head) * (head > 0.001));
                    }
                    claw *= 1 - gone; half a = saturate(max(max(frame, halo * step(0, d + 0.03)), max(fill, claw)));
                    return half4(lerp(lerp(c, hot, frame), half3(1, 1, 1), claw), a * _Fade);
                }
                // chevrons: point forward, run to the goal, die out at both ends
                float v = abs(i.uv.y - 0.5) * 2, s = frac((i.uv.x + v * 0.30) / 0.80 - _Time.y * 1.7);
                half chev = smoothstep(0.0, 0.06, s) * smoothstep(0.52, 0.46, s) * smoothstep(1.0, 0.9, v), ends = smoothstep(0.35, 1.0, i.uv.x) * smoothstep(0.15, 0.7, _Long - i.uv.x);
                half core = smoothstep(0.08, 0.2, s) * smoothstep(0.44, 0.32, s) * smoothstep(0.85, 0.7, v), bed = (1 - v * v) * 0.20;
                half3 body = lerp(half3(0.12, 0.09, 0.10), lerp(c * 1.1, hot, 0.25 * beat), core);                    // dark edge: readable on any floor
                return half4(lerp(c, body, chev), saturate(chev * 0.96 + bed) * ends * _Fade);
            }
            ENDHLSL
        }
    }
}
