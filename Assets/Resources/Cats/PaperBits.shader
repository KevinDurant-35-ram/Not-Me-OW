// Crumbs of wallpaper and plaster: colour from the particle, light from the house, pale paper behind.
Shader "SixtyFun/PaperBits"
{
    Properties { _Back ("Back", Color) = (0.84,0.77,0.65,1) }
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
            #pragma multi_compile_fragment _ _SF_LOOK
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/RenovationToon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Back;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float fog : TEXCOORD2; };
            V vert(A i) { V o; VertexPositionInputs p = GetVertexPositionInputs(i.p.xyz); o.cs = p.positionCS; o.ws = p.positionWS; o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.fog = ComputeFogFactor(p.positionCS.z); return o; }
            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                clip(distance(_WorldSpaceCameraPos, i.ws) - 0.45);                       // nothing flies into the lens
                bool front = IS_FRONT_VFACE(face, true, false); half3 a = lerp(_Back.rgb, i.c.rgb, front ? 1.0 : 1.0 - i.c.a);      // alpha 1 = paper with a pale back, 0 = plaster, the same all round
                return half4(MixFog(SF_ToonLight(a, normalize(i.n) * (front ? 1.0 : -1.0), i.ws, i.cs, 0), i.fog), 1);
            }
            ENDHLSL
        }
    }
}
