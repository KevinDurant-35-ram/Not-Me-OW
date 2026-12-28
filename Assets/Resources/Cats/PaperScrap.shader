// A piece of torn wallpaper: the room's paper in front, bare paper behind. Bent on the CPU by Wreckage.
Shader "SixtyFun/PaperScrap"
{
    Properties
    {
        _BaseMap ("Paper", 2D) = "white" {}
        _Tint ("Front Tint", Color) = (1,1,1,1)
        _Back ("Back", Color) = (0.84,0.77,0.65,1)
        _Grade ("New Look Grade", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SF_LOOK
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/RenovationToon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Tint; half4 _Back; half4 _Grade;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 rim : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float2 rim : TEXCOORD3; float fog : TEXCOORD4; };
            float Torn(float2 rim) { float saw = abs(frac(rim.y * 5.0) - 0.5) * 0.12, saw2 = abs(frac(rim.x * 3.0 + 0.3) - 0.5) * 0.10; return min(min(rim.x, 1.0 - rim.x) - saw, min(rim.y, 1.0 - rim.y) - saw2); }
            V vert(A i) { V o; VertexPositionInputs p = GetVertexPositionInputs(i.p.xyz); o.cs = p.positionCS; o.ws = p.positionWS; o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.rim = i.rim; o.fog = ComputeFogFactor(p.positionCS.z); return o; }
            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                // a scrap that flies past the lens must not hide the cat: it dissolves in a dot pattern
                float near = saturate((distance(_WorldSpaceCameraPos, i.ws) - 0.75) / 0.75); float2 px = floor(fmod(i.cs.xy, 4.0));
                float dots = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))); clip(near - dots * 0.98 - 0.01);
                bool front = IS_FRONT_VFACE(face, true, false);
                float d = Torn(i.rim); clip(d);                  // zigzag edges: the piece was ripped, not cut
                half3 a = front ? SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Tint.rgb : _Back.rgb * (0.90 + 0.13 * smoothstep(0.35, 0.65, frac(i.rim.x * 5.0 + sin(i.rim.y * 9.0) * 0.25)));     // dry paste on the back
            #if defined(_SF_LOOK)
                if (front) a = SF_Grade(a, _Grade);
            #endif
                a = lerp(_Back.rgb, a, step(0.045, d));
                half3 N = normalize(i.n) * (front ? 1.0 : -1.0);
                return half4(MixFog(SF_ToonLight(a, N, i.ws, i.cs, 0), i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Tint; half4 _Back; half4 _Grade;
            CBUFFER_END
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 rim : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 rim : TEXCOORD0; };
            float Torn(float2 rim) { float saw = abs(frac(rim.y * 5.0) - 0.5) * 0.12, saw2 = abs(frac(rim.x * 3.0 + 0.3) - 0.5) * 0.10; return min(min(rim.x, 1.0 - rim.x) - saw, min(rim.y, 1.0 - rim.y) - saw2); }
            V vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.p.xyz);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - ws);
            #else
                float3 l = _LightDirection;
            #endif
                float3 n = TransformObjectToWorldNormal(i.n); n *= dot(n, l) < 0 ? -1 : 1;
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l))); o.rim = i.rim; return o;
            }
            half4 frag(V i) : SV_Target { clip(Torn(i.rim)); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Tint; half4 _Back; half4 _Grade;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 rim : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float2 rim : TEXCOORD1; float3 ws : TEXCOORD2; };
            float Torn(float2 rim) { float saw = abs(frac(rim.y * 5.0) - 0.5) * 0.12, saw2 = abs(frac(rim.x * 3.0 + 0.3) - 0.5) * 0.10; return min(min(rim.x, 1.0 - rim.x) - saw, min(rim.y, 1.0 - rim.y) - saw2); }
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.rim = i.rim; return o; }
            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float near = saturate((distance(_WorldSpaceCameraPos, i.ws) - 0.75) / 0.75); float2 px = floor(fmod(i.cs.xy, 4.0));
                float dots = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))); clip(near - dots * 0.98 - 0.01); clip(Torn(i.rim));
                return half4(normalize(i.n) * IS_FRONT_VFACE(face, 1.0, -1.0), 0);
            }
            ENDHLSL
        }
    }
}
