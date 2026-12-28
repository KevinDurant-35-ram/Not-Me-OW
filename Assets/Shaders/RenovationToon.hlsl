// The house's own light (same bands as ToonLit), so a work wall and the wall beside it belong to one room.
#ifndef SF_RENOVATION_TOON
#define SF_RENOVATION_TOON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half SF_Ramp(half ndl) { half x = ndl * 0.5h + 0.5h; return smoothstep(0.33h, 0.57h, x); }

// ---- The new look (Docs/Visual_Style_Guide.md). On while the global keyword _SF_LOOK is set; without it the game draws as before.
// The old light gave a surface in full shadow 62-72% of the sun, so no shadow could be seen and every room got the same orange wash.
// Here a shadowed surface gets only the ambient: its colour is the shadow colour.
half4 _SF_HeroRim;                                   // rgb rim colour x strength, a = extra ambient on heroes
half _SF_Calm;                                       // 0 print as painted .. 1 flat average colour
half4 _SF_Props;                                     // grade of everything that is not a hero: rgb multiplies, a = saturation
half4 _SF_Line;                                      // x tint from base near, y tint far, z distance of 'far', w lightness of the line

#ifndef SF_FEET
#define SF_FEET
float4 _SF_Feet[4];                                   // cats and painter: xyz on the ground, w radius (0 = nobody)
#endif

half SF_Lum(half3 c) { return dot(c, half3(0.3h, 0.59h, 0.11h)); }
half3 SF_Grade(half3 c, half4 g) { return lerp(SF_Lum(c).xxx, c, g.a) * g.rgb; }
half3 SF_Duo(half3 c, half3 lo, half3 hi, half from, half to) { return lerp(lo, hi, saturate((SF_Lum(c) - from) / (to - from))); }

// Soft dark spot under a hero, on whatever is below: the one shadow that is there when no lamp reaches the place. It fades and widens as he jumps.
half SF_Ground(float3 p, half3 N)
{
    half open = 1;
    for (int i = 0; i < 4; i++)
    {
        float r = _SF_Feet[i].w; float h = _SF_Feet[i].y - p.y; if (r <= 0 || h < -0.06 || h > 1.2) continue;
        float wide = r * (1.0 + saturate(h) * 0.7), d = length(p.xz - _SF_Feet[i].xz) / wide; open *= 1.0 - 0.52 * (1.0 - smoothstep(0.25, 1.0, d)) * (1.0 - smoothstep(0.05, 1.2, h));
    }
    return lerp(1.0h, open, saturate(N.y * 2.0h - 0.6h));
}

half3 SF_House(half3 albedo, half3 N, half3 V, float3 positionWS, float4 positionCS, half ao, half spec, half gloss, half hero, out half key)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS; inputData.normalWS = N; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    AmbientOcclusionFactor occ = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV); half4 shadowMask = half4(1, 1, 1, 1);
    half keep = hero * 0.72h; occ.directAmbientOcclusion = lerp(occ.directAmbientOcclusion, 1.0h, keep); occ.indirectAmbientOcclusion = lerp(occ.indirectAmbientOcclusion, 1.0h, keep);   // folds and chins of a hero came out as soot on a pale shirt
    half3 light = 0, shine = 0; key = 0;
    Light m = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, shadowMask);
    half w = SF_Ramp(dot(N, m.direction)) * m.shadowAttenuation * m.distanceAttenuation; light += m.color * w; key += SF_Lum(m.color) * w;
    shine += m.color * w * smoothstep(0.80h, 0.88h, pow(saturate(dot(N, SafeNormalize(m.direction + V))), gloss));
#if defined(_ADDITIONAL_LIGHTS)
    uint lightCount = GetAdditionalLightsCount();
    #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    { Light d = GetAdditionalLight(lightIndex, positionWS, shadowMask); light += d.color * SF_Ramp(dot(N, d.direction)) * d.shadowAttenuation; }
    #endif
    LIGHT_LOOP_BEGIN(lightCount)
        Light l = GetAdditionalLight(lightIndex, positionWS, shadowMask);
        // a lamp next to a face must not burn it while the wall behind stays dim: the falloff is flattened, as a painter would do
        float near = SF_Lum(l.color) * l.distanceAttenuation; half a = SF_Ramp(dot(N, l.direction)) * l.distanceAttenuation * l.shadowAttenuation / (1.0 + 0.55 * near); light += l.color * a; key += SF_Lum(l.color) * a;
        shine += l.color * a * smoothstep(0.80h, 0.88h, pow(saturate(dot(N, SafeNormalize(l.direction + V))), gloss));
    LIGHT_LOOP_END
#endif
    if (hero < 0.5h) { half g = SF_Ground(positionWS, N); ao *= g; light *= lerp(1.0h, g, 0.45h); }
    half lift = hero * _SF_HeroRim.a * smoothstep(0.012h, 0.09h, SF_Lum(albedo));      // the help from nowhere is for coats that need it: a black cat must stay black in the dark, only his white parts and his rim shine
    half3 color = albedo * (light * occ.directAmbientOcclusion + SampleSH(N) * ao * occ.indirectAmbientOcclusion * (1.0h + lift)) + shine * spec;
    // heroes carry a rim that does not depend on the lamp they stand under: stronger on top, where light would come from
    half f = 1.0h - saturate(dot(N, V)); half rim = smoothstep(0.66h, 0.82h, f) * saturate(N.y * 0.6h + 0.55h);
    return color + rim * hero * _SF_HeroRim.rgb * (0.10h + albedo);
}

#if defined(_SF_LOOK)
half3 SF_ToonLight(half3 albedo, half3 N, float3 positionWS, float4 positionCS, half gloss)
{ half key; return SF_House(albedo, N, GetWorldSpaceNormalizeViewDir(positionWS), positionWS, positionCS, 1.0h, 0.0h, 60.0h, 0.0h, key); }      // paper, plaster and boards are matt: a hard highlight drew the lamp as a disc on the wall
#else
half3 SF_ToonLight(half3 albedo, half3 N, float3 positionWS, float4 positionCS, half gloss)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS; inputData.normalWS = N;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    half3 V = GetWorldSpaceNormalizeViewDir(positionWS);
    half4 shadowMask = half4(1, 1, 1, 1); const half3 tint = half3(0.72h, 0.62h, 0.66h);
    Light m = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, shadowMask);
    half lit = SF_Ramp(dot(N, m.direction)) * m.shadowAttenuation * m.distanceAttenuation;
    half3 color = albedo * lerp(tint, half3(1, 1, 1), lit) * m.color;
#if defined(_ADDITIONAL_LIGHTS)
    uint lightCount = GetAdditionalLightsCount();
    #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        Light dl = GetAdditionalLight(lightIndex, positionWS, shadowMask);
        color += albedo * lerp(tint, half3(1, 1, 1), SF_Ramp(dot(N, dl.direction)) * dl.shadowAttenuation) * dl.color;
    }
    #endif
    LIGHT_LOOP_BEGIN(lightCount)
        Light l = GetAdditionalLight(lightIndex, positionWS, shadowMask);
        half w = SF_Ramp(dot(N, l.direction)) * saturate(l.distanceAttenuation * l.shadowAttenuation * 1.6h);
        half spec = smoothstep(0.75h, 0.95h, pow(saturate(dot(N, SafeNormalize(l.direction + V))), 60.0h)) * gloss;
        color += (albedo * 0.9h + spec) * l.color * w;
    LIGHT_LOOP_END
#endif
    return color + albedo * SampleSH(N) * 0.85h;
}
#endif
#endif
