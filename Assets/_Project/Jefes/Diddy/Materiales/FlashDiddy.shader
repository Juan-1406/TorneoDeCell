Shader "TorneoCell/FlashDiddy"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Claridad ("Claridad del flash", Range(0,1)) = .9
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Entrada { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Salida { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            fixed4 _Color;
            half _Claridad;
            Salida vert(Entrada v)
            {
                Salida o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            fixed4 frag(Salida i) : SV_Target
            {
                fixed4 fuente = tex2D(_MainTex,i.uv);
                // Mantiene la silueta original; evita que azul por ámbar produzca negro.
                return fixed4(lerp(fuente.rgb,fixed3(1,1,1),_Claridad)*i.color.rgb,fuente.a*i.color.a);
            }
            ENDCG
        }
    }
}
