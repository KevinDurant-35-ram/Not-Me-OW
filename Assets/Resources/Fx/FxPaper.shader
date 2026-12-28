// Бумажные наклейки. Без света: свет заменяет _FxDim. Три листа в одном материале, чтобы был один вызов отрисовки.
Shader "Cats/FxPaper"
{
    Properties
    {
        [NoScaleOffset] _TexA ("Лист A", 2D) = "black" {}
        [NoScaleOffset] _TexB ("Лист B", 2D) = "black" {}
        [NoScaleOffset] _TexS ("Обрывки (sRGB выключен)", 2D) = "black" {}
        _Near ("Ближе этого уменьшать, м", Float) = 1.1
        _Far ("Дальше этого увеличивать, м", Float) = 3.4
        _FarMax ("Увеличивать не больше", Float) = 2.0
        _Pull ("Сдвиг к камере, м", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "FxPaper"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_TexA); TEXTURE2D(_TexB); TEXTURE2D(_TexS); SAMPLER(sampler_TexA);
            CBUFFER_START(UnityPerMaterial)
                float _Near, _Far, _FarMax, _Pull;
            CBUFFER_END
            float _FxDim;
            struct A { float3 pos : POSITION; float4 off : TEXCOORD0; float4 uv : TEXCOORD1; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; half4 col : COLOR; };
            V Vert(A i)
            {
                V o; float3 toCam = _WorldSpaceCameraPos - i.pos; float dist = max(length(toCam), 0.01); float3 w;
                if (i.uv.w > 0.75) w = i.pos + float3(i.off.x + i.off.z, 0.05, i.off.y + i.off.w);           // на полу, выше бумажных обрывков
                else
                {
                    float k = dist < _Near ? dist / _Near : clamp(dist / _Far, 1.0, _FarMax);                 // у самой камеры не закрывает экран, издалека не теряется
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    w = i.pos + (right * i.off.x + float3(0, 1, 0) * i.off.y + right * i.off.z + up * i.off.w) * k + toCam / dist * min(_Pull, dist * 0.25);
                }
                o.pos = TransformWorldToHClip(w); o.uv = i.uv.xyz; o.col = i.col; return o;
            }
            half3 ToLin(half3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return half3(FastSRGBToLinear(c));
            #endif
            }
            half4 Frag(V i) : SV_Target
            {
                float2 dx = ddx(i.uv.xy), dy = ddy(i.uv.xy); half4 c;
                if (i.uv.z > 1.5)
                {
                    c = SAMPLE_TEXTURE2D_GRAD(_TexS, sampler_TexA, i.uv.xy, dx, dy);                           // R светотень, G где красить
                    c.rgb = ToLin(c.r * lerp(half3(0.965, 0.933, 0.863), i.col.rgb, c.g));
                }
                else
                {
                    if (i.uv.z > 0.5) c = SAMPLE_TEXTURE2D_GRAD(_TexB, sampler_TexA, i.uv.xy, dx, dy); else c = SAMPLE_TEXTURE2D_GRAD(_TexA, sampler_TexA, i.uv.xy, dx, dy);
                    c.rgb *= ToLin(i.col.rgb);
                }
                clip(c.a - 0.004); c.rgb *= c.a * _FxDim; return c;
            }
            ENDHLSL
        }
    }
}
