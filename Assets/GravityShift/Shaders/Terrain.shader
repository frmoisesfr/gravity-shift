// Terreno: repite la textura en coordenadas de mundo para que los bloques encajen sin juntas.
Shader "GravityShift/Terrain"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        [NoScaleOffset] _Tile ("Textura del terreno", 2D) = "gray" {}
        _Color ("Color", Color) = (1,1,1,1)
        _TileSize ("Unidades por repetición", Float) = 2
        _Deep ("Color en profundidad", Color) = (0.2,0.1,0.3,1)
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
            TEXTURE2D(_Tile); SAMPLER(sampler_Tile);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Deep; float _TileSize;
            CBUFFER_END
            FxVaryings vert(FxAttributes v) { return FxVertex(v, _Color); }
            half4 frag(FxVaryings i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_Tile, sampler_Tile, i.world / _TileSize).rgb * i.color.rgb;
                float depth = max(_RoomBounds.x - i.world.y, i.world.y - _RoomBounds.y);
                c = lerp(c, _Deep.rgb, smoothstep(0.6, 9.0, depth) * 0.75);
                return half4(VortexTint(c, i.world), i.color.a);
            }
            ENDHLSL
        }
    }
}
