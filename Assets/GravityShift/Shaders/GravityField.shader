// Zona de gravedad: flechas que fluyen hacia donde caerá el robot.
Shader "GravityShift/GravityField"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (0.7,0.4,1,1)
        _Flow ("Sentido (1 igual, -1 inverso, 0 fijo)", Float) = 1
        _Speed ("Velocidad", Float) = 1.5
        _Fill ("Relleno", Range(0,1)) = 0.22
        _Lines ("Intensidad de flechas", Range(0,1)) = 0.5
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
            #include "GravityFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Flow, _Speed, _Fill, _Lines;
            CBUFFER_END
            FxVaryings vert(FxAttributes v) { return FxVertex(v, _Color); }
            half4 frag(FxVaryings i) : SV_Target
            {
                float2 w = i.world;
                float dir = _GravitySign * _Flow;
                float2 cell = float2(frac(w.x) - 0.5, 0);
                float arrows;
                if (abs(_Flow) > 0.01)
                {
                    float y = w.y * 0.8 - dir * _Time.y * _Speed + dir * abs(cell.x) * 0.9;
                    float band = abs(frac(y) - 0.5);
                    arrows = smoothstep(0.13, 0.09, band) * smoothstep(0.36, 0.3, abs(cell.x));
                }
                else
                {
                    float d = frac((w.x + w.y) * 0.5 + _Time.y * 0.08);
                    arrows = smoothstep(0.02, 0.06, d) * smoothstep(0.5, 0.46, d) * 0.55;
                }
                float edge = min(i.uv.x, 1 - i.uv.x) / max(fwidth(i.uv.x), 1e-5);
                float rim = smoothstep(9, 3, edge) * (0.65 + 0.35 * sin(w.y * 5 - _Time.y * 6));
                half4 c = i.color;
                c.a *= saturate(_Fill + arrows * _Lines + rim * 0.8);
                c.rgb += arrows * 0.25 + rim * 0.3;
                return c;
            }
            ENDHLSL
        }
    }
}
