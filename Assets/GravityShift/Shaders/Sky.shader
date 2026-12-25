// Cielo en degradado con rayos suaves, estrellas y espiral durante el vórtice.
Shader "GravityShift/Sky"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Top ("Arriba", Color) = (0.2,0.6,1,1)
        _Bottom ("Abajo", Color) = (0.8,0.95,1,1)
        _Rays ("Rayos de luz", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend Off Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "GravityFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Top, _Bottom; half _Rays;
            CBUFFER_END
            FxVaryings vert(FxAttributes v) { return FxVertex(v, _Color); }
            half4 frag(FxVaryings i) : SV_Target
            {
                float2 w = i.world + WaveOffset(i.world);
                half t = saturate((w.y - _RoomBounds.x) / max(0.01, _RoomBounds.y - _RoomBounds.x));
                half3 c = lerp(_Bottom.rgb, _Top.rgb, smoothstep(0, 1, t));
                float2 p = i.uv - float2(0.25, 0.95);
                float a = atan2(p.y, p.x);
                half ray = smoothstep(0.35, 1, sin(a * 14 + _Time.y * 0.18) * 0.5 + 0.5) * saturate(1 - length(p) * 1.1);
                c += ray * _Rays * 0.35;
                float2 q = i.uv - 0.5;
                half swirl = sin(atan2(q.y, q.x) * 5 + length(q) * 22 - _Time.y * 5) * 0.5 + 0.5;
                half3 wild = 0.55 + 0.45 * cos(6.2831 * (length(q) * 1.4 - _Time.y * 0.25 + float3(0, 0.33, 0.67)));
                c = lerp(c, lerp(wild, 1 - (1 - wild) * 0.45, smoothstep(0.4, 0.6, swirl)), _VortexAmount * 0.85);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
