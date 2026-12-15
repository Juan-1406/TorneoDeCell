Shader "TorneoCell/ContornoEstrellaDiddy"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tinte", Color) = (1,1,1,1)
        _Borde ("Contorno", Color) = (.035,.02,.07,1)
        _Grosor ("Grosor en píxeles de origen", Range(1,6)) = 4
        _RectSprite ("Límites UV", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Entrada { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Salida { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex; float4 _MainTex_TexelSize, _RectSprite;
            fixed4 _Color, _Borde;
            half _Grosor;
            Salida vert(Entrada v) { Salida o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o; }
            half Alfa(float2 uv)
            {
                float2 dentro = step(_RectSprite.xy, uv) * step(uv, _RectSprite.zw);
                return tex2D(_MainTex, clamp(uv, _RectSprite.xy, _RectSprite.zw)).a * dentro.x * dentro.y;
            }
            fixed4 frag(Salida i):SV_Target
            {
                fixed4 fuente=tex2D(_MainTex,i.uv);
                float2 paso=_MainTex_TexelSize.xy*_Grosor;
                half borde=0;
                borde=max(borde,Alfa(i.uv+float2(paso.x,0))); borde=max(borde,Alfa(i.uv-float2(paso.x,0)));
                borde=max(borde,Alfa(i.uv+float2(0,paso.y))); borde=max(borde,Alfa(i.uv-float2(0,paso.y)));
                borde=max(borde,Alfa(i.uv+paso)); borde=max(borde,Alfa(i.uv-paso));
                borde=max(borde,Alfa(i.uv+float2(paso.x,-paso.y))); borde=max(borde,Alfa(i.uv+float2(-paso.x,paso.y)));
                half a=max(fuente.a,borde*_Borde.a);
                fixed3 color=(fuente.rgb*i.color.rgb*fuente.a+_Borde.rgb*(a-fuente.a))/max(.001,a);
                return fixed4(color,a*i.color.a);
            }
            ENDCG
        }
    }
}
