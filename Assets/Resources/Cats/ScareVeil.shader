// Over one player's half: the cartoon circle that opens and closes, blood in the eyes, manga lines at the edges.
Shader "SixtyFun/ScareVeil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Open ("Circle", Float) = 2
        _Red ("Red", Range(0,1)) = 0
        _Lines ("Lines", Range(0,1)) = 0
        _Aspect ("Aspect", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Open, _Red, _Lines, _Aspect;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.cs = UnityObjectToClipPos(i.p); o.uv = i.uv; return o; }
            float hash(float n) { return frac(sin(n * 91.7) * 43758.5453); }
            fixed4 frag(V i) : SV_Target
            {
                float2 p = (i.uv - float2(0.5, 0.54)) * float2(_Aspect, 1); float r = length(p), a = atan2(p.y, p.x) / 6.2831853 + 0.5;
                float tick = floor(_Time.y * 14.0), k = a * 70.0 + hash(tick) * 3.0, id = floor(k), f = abs(frac(k) - 0.5) * 2.0;
                float from = 0.40 + 0.30 * hash(id + tick * 1.7), line_ = step(0.45, hash(id * 5.3 + tick)) * smoothstep(0.1, 0.0, f - saturate((r - from) * 1.6)) * _Lines;
                float edge = smoothstep(0.22, 0.75, r) * _Red;
                float3 c = lerp(float3(0.62, 0.03, 0.02), float3(0.05, 0.01, 0.02), line_); float al = max(edge * 0.75, line_ * 0.85);
                float wob = 0.006 * sin(a * 62.8 + _Time.y * 9.0), shut = smoothstep(-0.006, 0.006, r - _Open + wob) * step(_Open, 1.5);
                return float4(lerp(c, float3(0.02, 0.016, 0.022), shut), max(al, shut));
            }
            ENDHLSL
        }
    }
}
