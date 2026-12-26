// Ojos, boca y mofletes: dibujos luminosos pegados al visor del robot.
Shader "GravityShift/Robot Face"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Dibujo", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Back ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "GravityFx.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };
            struct Vy { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            Vy vert(A v)
            {
                Vy o;
                float3 w = TransformObjectToWorld(v.p);
                o.cs = TransformWorldToHClip(w);
                // Un poco por delante del visor para no atravesarlo.
                float d = 0.001 + 0.02 * saturate(0.5 - (w.z - 0.05) * 0.25);
                #if UNITY_REVERSED_Z
                o.cs.z = d * o.cs.w;
                #else
                o.cs.z = lerp(UNITY_NEAR_CLIP_VALUE, 1, 1 - d) * o.cs.w;
                #endif
                o.uv = v.uv;
                return o;
            }
            half4 frag(Vy i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color; }
            ENDHLSL
        }
    }
}
