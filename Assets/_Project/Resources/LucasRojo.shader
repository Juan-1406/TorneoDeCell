Shader "Torneo/Mateo/SegundoJugador"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _EnergiaRoja ("Pistola y energía rojas", Range(0,1)) = 0
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnitySprites.cginc"
            #include "UnityUI.cginc"
            float4 _ClipRect;
            float _EnergiaRoja;
            struct Salida
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Salida vert(appdata_t v)
            {
                v2f sprite = SpriteVert(v);
                Salida o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = sprite.vertex;
                o.color = sprite.color;
                o.uv = sprite.texcoord;
                o.local = v.vertex.xy;
                return o;
            }
            fixed4 frag(Salida i) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(i.uv);
                // La tela y el brillo de la pistola usan rojo, conservando piel, pelo y tonos neutros.
                float verde = smoothstep(.005, .025, c.g - max(c.r, c.b));
                float3 rojo = c.g * float3(3.80, .45, .65);
                float energia = _EnergiaRoja * (1 - verde) * smoothstep(.18, .35, c.b - c.r) * smoothstep(.25, .50, c.b);
                float3 armaRoja = float3(max(c.b, c.g), c.r + (c.g - c.r) * .16, c.r + (c.b - c.r) * .10);
                c.rgb = lerp(c.rgb, saturate(rojo), verde);
                c.rgb = lerp(c.rgb, armaRoja, energia);
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - .001);
                #endif
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
