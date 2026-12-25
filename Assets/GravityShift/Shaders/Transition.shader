// Cortina en espiral con franjas de color para cambiar de pantalla.
Shader "GravityShift/Transition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Progress ("Cierre", Range(0,1)) = 0
        _A ("Color 1", Color) = (0.16,0.1,0.38,1)
        _B ("Color 2", Color) = (0.55,0.3,1,1)
        _C ("Color 3", Color) = (1,0.37,0.68,1)
        _D ("Color 4", Color) = (1,0.8,0.25,1)
        _Aspect ("Proporción", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Progress, _Aspect; fixed4 _A, _B, _C, _D;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float mask(float2 p, float progress)
            {
                float r = length(p);
                float a = atan2(p.y, p.x) + r * 2.5 - progress * 5;
                float wave = 1 + 0.16 * sin(a * 6);
                float radius = (1 - progress) * 1.75;
                float e = fwidth(r) * 1.5 + 0.001;
                return smoothstep(radius * wave - e, radius * wave + e, r);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2;
                p.x *= min(1, _Aspect) == 1 ? 1 : _Aspect;
                p.y *= _Aspect > 1 ? 1 / _Aspect : 1;
                float k = _Progress * 1.36;
                fixed4 c = 0;
                float m = mask(p, saturate(k)); c = lerp(c, _D, m); c.a = m;
                m = mask(p, saturate(k - 0.12)); c.rgb = lerp(c.rgb, _C.rgb, m);
                m = mask(p, saturate(k - 0.24)); c.rgb = lerp(c.rgb, _B.rgb, m);
                m = mask(p, saturate(k - 0.36)); c.rgb = lerp(c.rgb, _A.rgb, m);
                return c;
            }
            ENDCG
        }
    }
}
