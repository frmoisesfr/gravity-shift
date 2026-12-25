// Decorado y parallax: onda de gravedad, baile y cambio de color durante el vórtice.
Shader "GravityShift/Scenery"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Ripple ("Fuerza de la onda", Range(0, 2)) = 1
        _Dance ("Baile en el vórtice", Range(0, 1)) = 0.35
        _Saturate ("Saturación", Range(0, 1.5)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "GravityFx.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Ripple, _Dance, _Saturate;
            CBUFFER_END
            FxVaryings vert(FxAttributes v)
            {
                FxVaryings o = FxVertex(v, _Color);
                float2 w = o.world;
                w += WaveOffset(w) * _Ripple * 1.4;
                float h = max(0, w.y - _RoomBounds.x);
                w.y += sin(_Time.y * 6.0 + w.x * 0.8) * 0.16 * h * _Dance * _VortexAmount;
                w.x += sin(_Time.y * 3.0 + w.y) * 0.12 * h * _Dance * _VortexAmount;
                o.positionCS = TransformWorldToHClip(float3(w, 0));
                return o;
            }
            half4 frag(FxVaryings i) : SV_Target
            {
                // La onda se percibe a través de las derivadas de la textura.
                float2 offset = WaveOffset(i.world) * _Ripple * 0.35;
                float2 dx = float2(ddx(i.uv.x), ddx(i.world.x)), dy = float2(ddy(i.uv.y), ddy(i.world.y));
                float2 scale = float2(abs(dx.y) > 1e-6 ? dx.x / dx.y : 0, abs(dy.y) > 1e-6 ? dy.x / dy.y : 0);
                float2 uv = i.uv + offset * scale;
                half4 c = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, ddx(i.uv), ddy(i.uv)) * i.color;
                half g = dot(c.rgb, half3(0.3, 0.59, 0.11));
                c.rgb = lerp(g.xxx, c.rgb, _Saturate);
                c.rgb = VortexTint(c.rgb, i.world);
                return c;
            }
            ENDHLSL
        }
    }
}
