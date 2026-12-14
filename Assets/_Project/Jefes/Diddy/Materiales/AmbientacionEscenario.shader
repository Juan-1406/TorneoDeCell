Shader "Torneo/AmbientacionEscenario"
{
    Properties
    {
        [PerRendererData] _MainTex ("Escenario original", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Intensidad ("Intensidad", Range(0,1)) = .65
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Color;
            float _Reloj, _Intensidad, _Particulas, _ReaccionAgua, _Alerta, _Carga, _Disparo, _Foto, _Publico, _Fallo;
            int _NumeroZonas;
            float4 _Zonas[32]; // UV rectangle, bottom-left origin
            float4 _Ajustes[32]; // kind, intensity, speed, independent phase
            float4 _Geometria[32]; // horizontal skew
            float4 _Simbolos[4];
            int _NumeroSimbolos;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o; }
            float hash(float p) { return frac(sin(p*127.1+311.7)*43758.5453); }
            float interior(float2 p,float borde)
            {
                float2 a=smoothstep(0,borde,p)*smoothstep(0,borde,1-p);
                return a.x*a.y;
            }
            fixed4 frag(v2f input):SV_Target
            {
                float2 uv=input.uv, muestra=uv;
                if(_Intensidad<=.001)
                {
                    fixed4 original=tex2D(_MainTex,uv)*input.color;
                    original.rgb*=original.a;
                    return original;
                }
                float3 luz=0;
                float3 simboloColor=0;
                float simboloPeso=0;
                float multiplicador=1;
                float t=_Reloj;
                [loop] for(int i=0;i<_NumeroZonas;i++)
                {
                    float4 r=_Zonas[i], a=_Ajustes[i];
                    float2 p=(uv-r.xy)/r.zw;
                    p.x-=(p.y-.5)*_Geometria[i].x;
                    if(p.x<=0 || p.x>=1 || p.y<=0 || p.y>=1) continue;
                    float m=interior(p,.08)*a.y*_Intensidad;
                    float reloj=t*a.z+a.w;
                    int tipo=(int)a.x;
                    float pulso=.5+.5*sin(reloj*1.6);
                    if(tipo==0) // Water: refraction and caustics, contained in the pool.
                    {
                        float orilla=smoothstep(0,.08,p.y)*smoothstep(0,.1,1-p.y);
                        float onda=sin(p.x*62+reloj*1.3+sin(p.y*32-reloj));
                        muestra+=float2(onda,sin(p.x*48+p.y*36-reloj*1.2))*.0012*m*(1+_ReaccionAgua)*orilla;
                        float caustica=pow(saturate(sin(p.x*90+reloj)*sin(p.y*75-reloj*.8)),10);
                        luz+=float3(.08,.3,.28)*caustica*m;
                        float2 centro=float2(.27+.46*hash(floor(reloj*.24)),.45);
                        float radio=length((p-centro)*float2(1,.5));
                        float anillo=pow(saturate(1-abs(radio-frac(reloj*.24)*.45)*130),3)*(1-frac(reloj*.24));
                        luz+=float3(.1,.2,.2)*anillo*m*(.2+_ReaccionAgua);
                    }
                    else if(tipo==1 || tipo==2 || tipo==3 || tipo==10 || tipo==11 || tipo==12)
                    {
                        // Feathered source-pixel deformation: no detached cut-outs or holes.
                        float movimiento=tipo==1 ? 1.4 : tipo==2 ? 2.8 : tipo==3 ? 1.2 : tipo==10 ? .65 : tipo==11 ? .45+_Publico*1.4 : .35;
                        if(tipo==1)
                        {
                            float3 hoja=tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
                            m*=saturate((hoja.g-hoja.b)*8)*smoothstep(.75,.98,hoja.g/max(hoja.r,.01));
                        }
                        float ritmo=tipo==12 ? 9 : tipo==10 ? .27 : tipo==2 ? .13 : .8;
                        float fuerza=tipo==1 ? p.y : 1;
                        muestra+=float2(sin(reloj*ritmo),cos(reloj*ritmo*.73)) * _MainTex_TexelSize.xy * movimiento*m*fuerza;
                    }
                    else if(tipo==4) // Neon: original bright strokes retain all lettering.
                    {
                        float barrido=pow(saturate(.5+.5*sin(p.x*8-reloj*.4)),4);
                        luz+=float3(.23,.035,.045)*m*(.2+.35*pulso+.25*barrido);
                        float oro=pow(saturate(sin(reloj*.47)),18);
                        luz+=float3(.22,.12,.025)*oro*m;
                        multiplicador-=m*_Fallo*.05*pulso;
                    }
                    else if(tipo==5) // Slot reels reuse original symbols within each screen.
                    {
                        float ciclo=reloj*.15;
                        float giro=smoothstep(.15,.3,frac(ciclo))*(1-smoothstep(.62,.77,frac(ciclo)));
                        float columna=floor(p.x*3);
                        float2 q=p;
                        q.y=frac(p.y+floor(ciclo*7+columna*1.8)/3+sin(reloj*3+columna)*giro*.15);
                        q.y=clamp(q.y,.04,.96);
                        if(_NumeroSimbolos>0)
                        {
                            int simbolo=min(_NumeroSimbolos-1,(int)(hash(floor(ciclo)+columna*13+a.w)*_NumeroSimbolos));
                            float4 origen=_Simbolos[simbolo];
                            float2 uvSimbolo=origen.xy+float2(frac(p.x*3),q.y)*origen.zw;
                            simboloColor=tex2Dlod(_MainTex,float4(uvSimbolo,0,0)).rgb;
                            // Opaque source symbols replace the old digit, avoiding ghosted overlays.
                            simboloPeso=interior(p,.03)*step(.001,a.y*_Intensidad);
                        }
                        else
                        {
                            float2 origen=r.xy+float2(q.x+(q.y-.5)*_Geometria[i].x,q.y)*r.zw;
                            muestra=lerp(muestra,origen,m*.9);
                        }
                        float premio=pow(saturate(sin(reloj*.31)),24)*(1-giro);
                        luz+=float3(.24,.15,.025)*premio*m;
                    }
                    else if(tipo==6) // Graphs animate from the original chart; no new UI.
                    {
                        muestra.y+=sin(p.x*16+reloj*.7)*_MainTex_TexelSize.y*1.2*m;
                        float refresco=pow(saturate(1-abs(p.y-frac(reloj*.1))*18),3);
                        luz+=float3(.025,.12,.09)*refresco*m;
                        luz+=float3(.12,.012,.025)*_Alerta*m;
                        multiplicador-=m*_Fallo*(.06+.08*pulso);
                    }
                    else if(tipo==7) // Numeric table: independent row choices, preserving glyphs.
                    {
                        float columna=floor(p.x*4), fila=floor(p.y*6);
                        float actualizacion=floor(reloj*.16+columna*.3);
                        float filaFuente=fmod(fila+floor(hash(actualizacion+columna*12)*6),6);
                        float2 q=float2(p.x,(filaFuente+frac(p.y*6))/6);
                        float margen=interior(frac(p*float2(4,6)),.1);
                        muestra=lerp(muestra,r.xy+q*r.zw,step(.001,m)*margen);
                        luz+=float3(.04,.07,.08)*m*pulso*.3;
                        multiplicador-=m*_Fallo*.15*pulso;
                    }
                    else if(tipo==8) // Audio activity follows source waveform pixels.
                    {
                        muestra.y+=(p.y-.5)*sin(reloj*2.4+p.x*12)*r.w*.06*m;
                        luz+=float3(.12,.025,.16)*m*pulso;
                    }
                    else if(tipo==9) // Tiny equipment lamps, slower than combat warnings.
                    {
                        luz+=float3(.25,.035,.025)*m*(.25+.45*pulso+_Alerta*.3);
                    }
                    else if(tipo==13) // Low, diffuse blue-purple floor reflections.
                    {
                        float luzSuave=pow(saturate(.5+.5*sin(p.x*13-reloj*.18)),5);
                        luz+=float3(.055,.035,.09)*luzSuave*m;
                        luz+=float3(.09,.045,.15)*_Disparo*m;
                        luz+=float3(.12,.1,.08)*_Foto*m;
                    }
                    else if(tipo==14) // Dust/haze: fixed-size procedural field, no spawning.
                    {
                        float2 celda=p*float2(27,12)+float2(reloj*.018,-reloj*.025);
                        float id=dot(floor(celda),float2(1,71));
                        float2 centro=float2(hash(id),hash(id+31));
                        float mota=pow(saturate(1-length(frac(celda)-centro)*26),3)*step(.88,hash(id+8));
                        float humo=(.5+.5*sin(p.x*16+sin(p.y*12+reloj*.11)+reloj*.08))*.012;
                        luz+=(float3(.11,.09,.15)*mota+float3(.4,.25,.55)*humo)*m*_Particulas;
                    }
                    else if(tipo==15)
                    {
                        // Warm bulb/slot trim only; preserve the colored detailed housing.
                        float3 fuente=tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
                        float brillo=saturate((max(fuente.r,fuente.g)-.4)*2);
                        float premio=pow(saturate(sin(reloj*.31)),24);
                        luz+=float3(.18,.1,.018)*m*brillo*(.3+.3*pulso+premio);
                    }
                    else if(tipo==16)
                    {
                        // Broad blue/purple light on backdrop pixels only, no warning-shaped edge.
                        float centro=.5+.28*sin(reloj*.12)+(p.y-.5)*.25;
                        float haz=exp(-pow((p.x-centro)*6,2));
                        luz+=float3(.025,.012,.05)*haz*m*(.5+.5*p.y);
                    }
                }
                fixed4 color=tex2D(_MainTex,muestra)*input.color;
                color.rgb=lerp(color.rgb,simboloColor*input.color.rgb,simboloPeso);
                // Restrict emission to existing colored/luminous source detail.
                float luminosidad=max(color.r,max(color.g,color.b));
                float superficie=.2+.8*saturate(luminosidad*2);
                color.rgb*=max(.65,multiplicador-_Carga*.12*_Intensidad);
                color.rgb+=luz*superficie*input.color.a;
                color.rgb+=float3(.035,.02,.065)*_Disparo*_Intensidad*luminosidad;
                color.rgb*=color.a;
                return color;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
