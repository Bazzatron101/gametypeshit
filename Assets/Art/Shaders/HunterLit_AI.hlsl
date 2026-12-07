// The overworld's own lit passes (ticket 173): one include for the blended ground and the swaying foliage. Placeholder (AI).
// A shader defines HUNTER_GROUND (albedo from the vertex colour) or HUNTER_FOLIAGE (base colour, a little colour per plant,
// and wind) before including this. Every pass moves the vertices the same way, so depth, shadows and colour agree.
#ifndef HUNTER_LIT_AI_INCLUDED
#define HUNTER_LIT_AI_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half _Smoothness;
    half _ColourNoise;
    half _HueVariation;
    half _WindStrength;
    half _WindSpeed;
    half _WindHeight;
CBUFFER_END

struct HunterAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float3 HunterObjectOrigin()
{
    return float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
}

// Sways a vertex in the wind: nothing at the root, most at the top (its height in the object over _WindHeight).
float3 HunterWind(float3 positionWS, float3 positionOS)
{
#if defined(HUNTER_FOLIAGE)
    float3 origin = HunterObjectOrigin();
    float h = saturate(positionOS.y / max((float)_WindHeight, 0.01));
    float phase = dot(origin.xz, float2(0.37, 0.53)) + dot(positionWS.xz, float2(0.06, 0.08));
    float t = _Time.y * _WindSpeed;
    float sway = sin(t + phase) * 0.7 + sin(t * 2.3 + phase * 1.7) * 0.3;
    positionWS.xz += float2(0.93, 0.37) * (sway * _WindStrength * h * h);
#endif
    return positionWS;
}

// A small, steady difference in colour per plant, from where it stands (the same every frame and on every machine).
half3 HunterPlantTint(half3 albedo)
{
    float3 origin = HunterObjectOrigin();
    float n = frac(sin(dot(floor(origin.xz * 2.0), float2(12.9898, 78.233))) * 43758.5453);
    float m = frac(n * 7.13);
    half3 shift = half3(n - 0.5, m - 0.5, (n + m) * 0.5 - 0.5) * half3(0.6, 1.0, 0.4);
    return saturate(albedo * (1.0 + shift * _HueVariation));
}

float3 HunterPositionWS(HunterAttributes input)
{
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    return HunterWind(positionWS, input.positionOS.xyz);
}

#endif
