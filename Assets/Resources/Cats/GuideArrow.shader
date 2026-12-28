// The big arrow of the tutorial: bright toy plastic with a dark outline, and a pale ghost of itself where a wall is in the way.
Shader "SixtyFun/GuideArrow"
{
    Properties { _Tint ("Tint", Color) = (1,0.75,0.3,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float3 grow : TEXCOORD0; };
        struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float y : TEXCOORD1; };
        V Make(A i, float w) { V o; o.cs = TransformObjectToHClip(i.p.xyz + i.grow * w); o.n = TransformObjectToWorldNormal(i.n); o.y = i.p.y; return o; }
        ENDHLSL

        Pass
        {
            Name "Ghost" Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            V vert(A i) { return Make(i, 0.0); }
            half4 frag(V i) : SV_Target { return half4(lerp(_Tint.rgb, 1, 0.15), 0.62); }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags { "LightMode"="UniversalForward" }
            ZWrite On Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            V vert(A i) { return Make(i, 0.022); }
            half4 frag(V i) : SV_Target { return half4(0.10, 0.08, 0.09, 1); }
            ENDHLSL
        }
        Pass
        {
            Name "Body" Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            V vert(A i) { return Make(i, 0.0); }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                half face = saturate(abs(dot(n, normalize(UNITY_MATRIX_I_V._m02_m12_m22))));
                half3 c = _Tint.rgb * lerp(0.62, 1.08, smoothstep(0.35, 0.75, face));
                half sweep = smoothstep(0.10, 0.0, abs(frac(_Time.y * 0.7) * 0.9 - 0.2 - (0.48 - i.y)));      // light runs towards the tip
                return half4(c + (0.12 + 0.55 * sweep) * face, 1);
            }
            ENDHLSL
        }
    }
}
