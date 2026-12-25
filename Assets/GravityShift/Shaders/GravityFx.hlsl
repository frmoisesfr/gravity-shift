#ifndef GRAVITY_FX_INCLUDED
#define GRAVITY_FX_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

// Variables globales que escribe WorldFx.cs
float4 _GravityWave;   // xy origen, z radio, w fuerza
float _GravitySign;    // -1 abajo, +1 arriba
float _VortexAmount;   // 0..1 efecto vórtice
float4 _RoomBounds;    // x suelo, y techo

struct FxAttributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct FxVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float2 world : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

FxVaryings FxVertex(FxAttributes v, half4 tint)
{
    FxVaryings o = (FxVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
    float3 w = TransformObjectToWorld(p);
    o.positionCS = TransformWorldToHClip(w);
    o.world = w.xy;
    o.uv = v.uv;
    o.color = v.color * tint * unity_SpriteColor;
    return o;
}

// Desplazamiento de la onda que deja cada cambio de gravedad.
float2 WaveOffset(float2 world)
{
    float2 d = world - _GravityWave.xy;
    float len = max(length(d), 0.001);
    float ring = exp(-pow((len - _GravityWave.z) * 0.9, 2.0));
    return d / len * ring * _GravityWave.w;
}

half3 HueShift(half3 c, float a)
{
    const half3 k = half3(0.57735, 0.57735, 0.57735);
    half ca = cos(a);
    return c * ca + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - ca);
}

half3 VortexTint(half3 c, float2 world)
{
    float hue = sin(world.x * 0.18 + _Time.y * 2.2) * 1.5 + sin(world.y * 0.3 - _Time.y * 1.4) * 0.7;
    return lerp(c, saturate(HueShift(c, hue)) * 1.08, _VortexAmount);
}
#endif
