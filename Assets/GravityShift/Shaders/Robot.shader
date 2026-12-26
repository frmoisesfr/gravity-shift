// Robot en 3D dentro de un juego 2D: plástico brillante con luz de estudio propia, sin luces de escena.
Shader "GravityShift/Robot"
{
    Properties
    {
        [MainColor] _Color ("Color", Color) = (1,1,1,1)
        _Tint ("Color del dibujo", Color) = (1,1,1,1)
        [NoScaleOffset] _Pattern ("Dibujo (usa su transparencia)", 2D) = "black" {}
        _Gloss ("Brillo", Range(0,1.5)) = 0.7
        _Rim ("Luz de contorno", Range(0,1)) = 0.45
        _Glow ("Luz propia", Range(0,3)) = 0
        _Glass ("Reflejo de cristal", Range(0,1)) = 0
        _Shade ("Sombra: altura inicial, final y fuerza", Vector) = (0,1,0,0)
        _Outline ("Contorno", Range(0,0.04)) = 0.0095
    }
    HLSLINCLUDE
    #include "GravityFx.hlsl"
    TEXTURE2D(_Pattern); SAMPLER(sampler_Pattern);
    CBUFFER_START(UnityPerMaterial)
        half4 _Color, _Tint; float4 _Shade;
        half _Gloss, _Rim, _Glow, _Glass, _Outline;
    CBUFFER_END
    struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
    struct Vy { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float2 uv : TEXCOORD1; float3 os : TEXCOORD2; half4 c : COLOR; };

    // El robot ocupa una capa finísima al fondo del búfer de profundidad: sus piezas se tapan bien
    // entre ellas y cualquier dibujo posterior queda delante.
    float RobotDepth(float z, float w)
    {
        float d = 0.001 + 0.02 * saturate(0.5 - z * 0.25);
        #if UNITY_REVERSED_Z
        return d * w;
        #else
        return lerp(UNITY_NEAR_CLIP_VALUE, 1, 1 - d) * w;
        #endif
    }

    Vy Vertex(A v, float grow)
    {
        Vy o;
        float3 w = TransformObjectToWorld(v.p);
        o.n = normalize(TransformObjectToWorldNormal(v.n));
        w += o.n * grow;
        o.cs = TransformWorldToHClip(w);
        o.cs.z = RobotDepth(w.z, o.cs.w);
        o.uv = v.uv;
        o.os = v.p;
        o.c = v.c;
        return o;
    }
    ENDHLSL
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Contorno"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Vy vert(A v) { return Vertex(v, _Outline); }
            half4 frag(Vy i) : SV_Target
            {
                half3 c = _Color.rgb * i.c.rgb;
                return half4(c * c * 0.16 + half3(0.012, 0.008, 0.045), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Plastico"
            Tags { "LightMode"="Universal2D" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Vy vert(A v) { return Vertex(v, 0); }
            half4 frag(Vy i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 base = _Color.rgb * i.c.rgb;
                base = lerp(base, _Tint.rgb, SAMPLE_TEXTURE2D(_Pattern, sampler_Pattern, i.uv).a);
                const half3 L = half3(-0.424, 0.707, -0.566);
                half ndl = dot(n, L), facing = saturate(-n.z);
                half lit = smoothstep(-0.45, 0.62, ndl);
                half3 shadow = base * half3(0.36, 0.33, 0.60) + base * base * half3(0.10, 0.02, 0.06);
                half3 c = lerp(shadow, base, lit);
                // Transición cálida entre luz y sombra, y rebote del suelo.
                c += base * half3(0.16, 0.05, 0.03) * lit * (1 - lit) * 4;
                c += base * half3(0.20, 0.26, 0.34) * saturate(-n.y) * (1 - facing * 0.6);
                c *= 1 - _Shade.z * (1 - smoothstep(_Shade.x, _Shade.y, i.os.y));
                half edge = 1 - facing;
                c += half3(0.62, 0.80, 1.0) * (edge * edge * edge * _Rim * saturate(0.45 + n.y * 0.7));
                half h = saturate(dot(n, normalize(L + half3(0, 0, -1))));
                c += _Gloss * (smoothstep(0.972, 0.992, h) * 0.55 + pow(h, 14) * 0.16);
                // Cristal: una ventana curva arriba y un velo de luz abajo.
                half window = smoothstep(0.30, 0.36, n.y) * smoothstep(0.80, 0.70, n.y) * smoothstep(0.34, 0.24, n.x + n.y * 0.25);
                c += _Glass * (window * half3(0.30, 0.40, 0.60) + saturate(-n.y + 0.1) * base * 1.3);
                c = lerp(c, base, saturate(_Glow)) + base * max(0, _Glow - 1);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
