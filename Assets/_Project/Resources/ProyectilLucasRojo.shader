Shader "Torneo/Proyectil/LucasRojo"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(i.texcoord);
                // Remapea el azul/cian del mismo fotograma; conserva el núcleo blanco y el alfa.
                float energia = smoothstep(.01, .06, max(c.b, c.g) - c.r);
                float3 rojo = float3(max(c.b, c.g), c.r + (c.g - c.r) * .16, c.r + (c.b - c.r) * .10);
                c.rgb = lerp(c.rgb, rojo, energia);
                c *= i.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
