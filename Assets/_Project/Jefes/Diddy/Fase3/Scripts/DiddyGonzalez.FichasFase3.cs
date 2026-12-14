using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    [Header("Rafaga normal de fichas - A / B / C")]
    [SerializeField,Range(8f,18f)] private float velocidadPatronesFichas3=12f;
    [SerializeField,Range(1f,1.2f)] private float preparacionPatronesFichas3=1.1f;
    [SerializeField,Range(.2f,.5f)] private float intervaloEscalonadas3=.25f;
    [SerializeField,Range(.8f,1.5f)] private float intervaloAbanicos3=1f;
    [SerializeField,Range(1.5f,3f)] private float intervaloMuros3=1.875f;
    [SerializeField,Range(1f,1.5f)] private float recuperacionFichas3=1.25f;
    [SerializeField] private Vector3 alturasEscalonadas3=new Vector3(.7f,4f,6.35f);
    [SerializeField] private Vector3 alturasHuecos3=new Vector3(1.15f,3.5f,5.8f);
    [SerializeField,Min(2.8f)] private float alturaHuecoFichas3=3f;
    [SerializeField,Range(.5f,.8f)] private float pasoMuroFichas3=.7f;
    [SerializeField,Min(8f)] private float altoMuroFichas3=9.8f;
    [SerializeField,Range(35f,50f)] private float aperturaAbanicoFichas3=50f;
    [SerializeField,Range(0f,5f)] private float variacionAbanicoFichas3=4f;
    [SerializeField,Range(.55f,.8f)] private float diametroFichaPatron3=.65f;
    [SerializeField,Range(.1f,.3f)] private float despliegueFichas3=.18f;
    private int siguientePatronFichas3,siguienteSecuenciaFichas3;
    private readonly List<Bullet> fichasPatronActivas3=new List<Bullet>();
    private readonly List<LineRenderer> guiasPatronFichas3=new List<LineRenderer>();
    private sealed class HuecoMovilFichas3
    {
        public LineRenderer linea;public float x,y,inicio;
    }
    private readonly List<HuecoMovilFichas3> huecosMovilesFichas3=new List<HuecoMovilFichas3>();
    public bool RafagaFichasEnCurso3 { get; private set; }
    public VarianteFichasDiddy UltimoPatronFichas3 { get; private set; }
    public int FichasPatronEmitidas3 { get; private set; }
    public float IntervaloMurosCalculado3 { get; private set; }

    private IEnumerator RafagaNormalFichas3()
    {
        yield return EjecutarPatronFichas3((VarianteFichasDiddy)(siguientePatronFichas3++%3));
    }
    private IEnumerator EjecutarPatronFichas3(VarianteFichasDiddy variante)
    {
        LimpiarPatronFichas3();RafagaFichasEnCurso3=true;UltimoPatronFichas3=variante;FichasPatronEmitidas3=0;
        string nombre=variante==VarianteFichasDiddy.Escalonada?"A: BAJA / MEDIA / ALTA":variante==VarianteFichasDiddy.Abanico?"B: TRES ABANICOS":"C: ABAJO -> MEDIO -> ARRIBA";
        Mensaje("FICHAS "+nombre+"\n"+(variante==VarianteFichasDiddy.Muros?"Sigue el hueco verde; usa las plataformas.":"Lee la secuencia y cambia de altura o posicion."));
        EstadoRobot3="Preparacion de fichas";
        int[] orden=PatronFichasDiddy.OrdenEscalonado(siguienteSecuenciaFichas3);
        if(variante==VarianteFichasDiddy.Escalonada)
        {
            siguienteSecuenciaFichas3++;
            Mensaje("FICHAS A: "+TextoAlturasFichas3(orden)+"\nUna ficha por altura. Salta la baja; lee las siguientes.");
            foreach(int altura in orden)
            {
                float y=suelo+alturasEscalonadas3[altura];
                var guia=GuiaFichas3("Altura anunciada",new Color(1,.65f,.2f,.55f));
                guia.positionCount=2;guia.SetPositions(new[]{new Vector3(-1.5f,y),new Vector3(13f,y)});
            }
        }
        Vector2 origenPrevisto=cuerpo.transform.TransformPoint(Recurso3("Manos").manos[2]);
        float centroAbanico=Mathf.Atan2(ObjetivoFase3.y-origenPrevisto.y,Mathf.Max(3,ObjetivoFase3.x-origenPrevisto.x))*Mathf.Rad2Deg;
        if(variante==VarianteFichasDiddy.Abanico)
        {
            Mensaje("FICHAS B: TRES ABANICOS\nToma distancia y cruza los huecos. No te persiguen.");
            foreach(float angulo in PatronFichasDiddy.AngulosAbanico(centroAbanico,aperturaAbanicoFichas3,variacionAbanicoFichas3,0))
            {
                float r=angulo*Mathf.Deg2Rad;Vector2 direccion=new Vector2(Mathf.Cos(r),Mathf.Sin(r));
                var guia=GuiaFichas3("Direccion del abanico",new Color(1,.65f,.2f,.4f));
                guia.positionCount=2;guia.SetPositions(new[]{(Vector3)origenPrevisto,(Vector3)(origenPrevisto+direccion*7f)});
            }
        }
        yield return PrepararManoFichas3();
        EstadoRobot3="Fichas "+(char)('A'+(int)variante);
        if(variante==VarianteFichasDiddy.Escalonada)
        {
            for(int i=0;i<orden.Length;i++)
            {
                yield return AvisarSalvaFichas3();
                Vector2 salida=ManoRobot3;Vector2 canal=new Vector2(salida.x+.45f,suelo+alturasEscalonadas3[orden[i]]);
                EmitirFichaPatron3(salida,canal,Vector2.right,despliegueFichas3,i);
                DestelloFichaPatron3(salida);yield return EsperarPatronFichas3(Mathf.Max(0,intervaloEscalonadas3-avisoSalvaFichas3));
            }
        }
        else if(variante==VarianteFichasDiddy.Abanico)
        {
            // Snapshot only: no re-aiming or homing between the three volleys.
            for(int salva=0;salva<3;salva++)
            {
                yield return AvisarSalvaFichas3();
                Vector2 salida=ManoRobot3;
                foreach(float angulo in PatronFichasDiddy.AngulosAbanico(centroAbanico,aperturaAbanicoFichas3,variacionAbanicoFichas3,salva))
                {
                    float r=angulo*Mathf.Deg2Rad;EmitirFichaPatron3(salida,salida,new Vector2(Mathf.Cos(r),Mathf.Sin(r)),0,FichasPatronEmitidas3);
                }
                DestelloFichaPatron3(salida);
                if(salva<2)yield return EsperarPatronFichas3(Mathf.Max(0,intervaloAbanicos3-avisoSalvaFichas3));
            }
        }
        else
        {
            IntervaloMurosCalculado3=PatronFichasDiddy.IntervaloMuros(intervaloMuros3,10f,Mathf.Abs(Physics2D.gravity.y)*3,8f,4f,velocidadPatronesFichas3);
            for(int muro=0;muro<3;muro++)
            {
                yield return AvisarSalvaFichas3();
                Vector2 salida=ManoRobot3;float x=salida.x+.45f,centro=alturasHuecos3[muro];
                Mensaje("FICHAS C - MURO "+(muro+1)+"/3\nHueco "+new[]{"INFERIOR","INTERMEDIO","SUPERIOR"}[muro]+". Sigue el marco verde.");
                var marco=GuiaFichas3("Hueco del muro",new Color(.25f,1f,.55f,.95f));
                huecosMovilesFichas3.Add(new HuecoMovilFichas3{linea=marco,x=x,y=suelo+centro,inicio=Time.time+despliegueFichas3});
                foreach(float y in PatronFichasDiddy.FilasMuro(altoMuroFichas3,pasoMuroFichas3,centro,alturaHuecoFichas3,diametroFichaPatron3*.35f))
                    EmitirFichaPatron3(salida,new Vector2(x,suelo+y),Vector2.right,despliegueFichas3,FichasPatronEmitidas3);
                DestelloFichaPatron3(salida);
                if(muro<2)yield return EsperarPatronFichas3(Mathf.Max(0,IntervaloMurosCalculado3-avisoSalvaFichas3));
            }
        }
        // Do not begin another attack while this pattern is still crossing the arena.
        while(fichasPatronActivas3.Exists(b=>b!=null&&b.gameObject.activeInHierarchy))
        {
            ActualizarHuecosFichas3();ActualizarBrilloPalma3();yield return null;
        }
        foreach(var guia in guiasPatronFichas3)if(guia!=null)Destroy(guia.gameObject);
        guiasPatronFichas3.Clear();huecosMovilesFichas3.Clear();
        yield return RecuperarManoFichas3();
        Pose3(IdleRobot3);EstadoRobot3="Recuperacion";RafagaFichasEnCurso3=false;
    }
    private Bullet EmitirFichaPatron3(Vector2 origen,Vector2 canal,Vector2 rumbo,float despliegue,int indice)
    {
        string[] dibujos={"FichaCereza","FichaDiamante","FichaPica"};
        var bala=EmitirRobot3(dibujos[indice%3],origen,rumbo,velocidadPatronesFichas3,4f,diametroFichaPatron3,indice%5==2,false,false,false,0);
        if(bala==null)return null;
        var circulo=bala.GetComponent<CircleCollider2D>();
        circulo.radius=diametroFichaPatron3*.35f/Mathf.Abs(bala.transform.lossyScale.x);
        var terreno=GameObject.Find("Ground").GetComponent<Collider2D>();
        float techo=Camera.main!=null?Camera.main.transform.position.y+Camera.main.orthographicSize:7.5f;
        float fondo=Camera.main!=null?Camera.main.transform.position.y-Camera.main.orthographicSize:suelo-3;
        bala.GetComponent<ProyectilRobotDiddy>().ConfigurarFichaPatron(canal,despliegue,terreno.bounds.min.x-1,terreno.bounds.max.x+.5f,fondo-1,techo+1);
        fichasPatronActivas3.Add(bala);FichasPatronEmitidas3++;return bala;
    }
    private void DestelloFichaPatron3(Vector2 salida){Fx3("Fogonazo",salida,.45f);Sonido2(.45f);}
    private IEnumerator EsperarPatronFichas3(float segundos)
    {
        for(float t=0;t<segundos;t+=Time.deltaTime){ActualizarHuecosFichas3();ActualizarBrilloPalma3();yield return null;}
    }
    private LineRenderer GuiaFichas3(string nombre,Color color)
    {
        var r=new GameObject(nombre).AddComponent<LineRenderer>();r.sharedMaterial=marca.sharedMaterial;r.useWorldSpace=true;
        r.startColor=r.endColor=color;r.sortingOrder=26;r.widthMultiplier=.045f;guiasPatronFichas3.Add(r);return r;
    }
    private void ActualizarHuecosFichas3()
    {
        foreach(var h in huecosMovilesFichas3)
        {
            if(h.linea==null)continue;
            float x=h.x+Mathf.Max(0,Time.time-h.inicio)*velocidadPatronesFichas3;
            if(x>14f){h.linea.enabled=false;continue;}
            float y0=h.y-alturaHuecoFichas3*.5f,y1=h.y+alturaHuecoFichas3*.5f;
            h.linea.positionCount=5;h.linea.SetPositions(new[]{new Vector3(x-.4f,y0),new Vector3(x+.4f,y0),new Vector3(x+.4f,y1),new Vector3(x-.4f,y1),new Vector3(x-.4f,y0)});
        }
    }
    private string TextoAlturasFichas3(int[] orden)
    {
        string[] nombres={"BAJA","MEDIA","ALTA"};return nombres[orden[0]]+" -> "+nombres[orden[1]]+" -> "+nombres[orden[2]];
    }
    private void LimpiarPatronFichas3()
    {
        RetirarBrilloPalma3();
        foreach(var bala in fichasPatronActivas3)if(bala!=null)bala.Terminar(false);fichasPatronActivas3.Clear();
        foreach(var r in guiasPatronFichas3)if(r!=null){r.enabled=false;Destroy(r.gameObject);}guiasPatronFichas3.Clear();
        huecosMovilesFichas3.Clear();RafagaFichasEnCurso3=false;
    }
}
