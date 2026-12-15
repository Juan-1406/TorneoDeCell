using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    [Header("Drones de vigilancia - A / B / C")]
    [SerializeField,Range(1f,1.2f)] private float preparacionVigilancia3=1f;
    [SerializeField,Range(3f,5f)] private float velocidadVigilancia3=5f;
    [SerializeField,Range(10f,14f)] private float proyectilVigilancia3=12f;
    [SerializeField,Range(.6f,.8f)] private float avisoVigilancia3=.7f;
    [SerializeField,Min(.8f)] private float fotoVigilancia3=1f;
    [SerializeField,Range(.2f,.4f)] private float seguimientoVigilancia3=.35f;
    [SerializeField,Range(.8f,1.2f)] private float intervaloVigilancia3=.9f;
    [SerializeField,Range(7f,9f)] private float duracionVigilancia3=9f;
    [SerializeField,Min(.8f)] private float recuperacionVigilancia3=1.5f;
    [SerializeField,Min(.1f)] private float salidaVigilancia3=.14f;
    [SerializeField] private Vector2 limitesVigilancia3=new Vector2(-3.5f,13f);
    [SerializeField] private Vector2 tamanoFotoVigilancia3=new Vector2(3f,3f);
    [SerializeField,Tooltip("Carcasa del hombro izquierdo del robot completo; coordenadas normalizadas del cuadro.")]
    private Vector2 salidaNormalizadaVigilancia3=new Vector2(.23f,.55f);
    private GameObject grupoVigilancia3;
    private CamaraRoboticaDiddy fotografoVigilancia3;
    private readonly Dictionary<Bullet,CamaraRoboticaDiddy> balasVigilancia3=new Dictionary<Bullet,CamaraRoboticaDiddy>();
    private readonly List<Health> participantesVigilancia3=new List<Health>();
    private int versionVigilancia3,siguienteVigilancia3,sentidoFormacion3;
    private float finVigilancia3,minVigilancia3,maxVigilancia3,altoVigilancia3,inicioFormacion3;
    private bool formacionMovil3;
    public bool VigilanciaEnCurso3 {get;private set;}
    public VarianteVigilanciaDiddy UltimoPatronVigilancia3 {get;private set;}
    public int DisparosVigilancia3 {get;private set;}
    public bool FotoVigilanciaFijada3 {get;private set;}
    public Bounds ZonaFotoVigilancia3 {get;private set;}
    private bool VigenteVigilancia3(int version)=>version==versionVigilancia3&&grupoVigilancia3!=null&&Fase3Activa&&
        isActiveAndEnabled&&!terminando&&!SesionJuego.EnReaparicion&&jugador.VidaActual>0;
    private bool DronesVivos3()=>dronesRobot3.Exists(d=>d!=null&&d.DisponibleVigilancia3);
    private Vector2 SalidaVigilancia3
    {
        get
        {
            Bounds b=cuerpo.sprite.bounds;
            return cuerpo.transform.TransformPoint(new Vector3(Mathf.Lerp(b.min.x,b.max.x,salidaNormalizadaVigilancia3.x),
                Mathf.Lerp(b.min.y,b.max.y,salidaNormalizadaVigilancia3.y),0));
        }
    }
    private IEnumerator VigilanciaNormal3()=>EjecutarVigilancia3((VarianteVigilanciaDiddy)(siguienteVigilancia3++%3));

    private IEnumerator EjecutarVigilancia3(VarianteVigilanciaDiddy variante)
    {
        LimpiarVigilancia3();int version=versionVigilancia3;
        var ground=GameObject.Find("Ground").GetComponent<Collider2D>();
        minVigilancia3=Mathf.Max(limitesVigilancia3.x,ground.bounds.min.x+.5f);
        maxVigilancia3=Mathf.Min(limitesVigilancia3.y,ground.bounds.max.x-.5f);
        float techo=suelo+10;
        if(Camera.main!=null&&Camera.main.orthographic)
        {
            var cam=Camera.main;float ancho=cam.orthographicSize*cam.aspect;
            minVigilancia3=Mathf.Max(minVigilancia3,cam.transform.position.x-ancho+1);
            maxVigilancia3=Mathf.Min(maxVigilancia3,cam.transform.position.x+ancho-1);
            techo=cam.transform.position.y+cam.orthographicSize-1;
        }
        altoVigilancia3=Mathf.Min(suelo+7.2f,techo);
        if(maxVigilancia3-minVigilancia3<8||altoVigilancia3<suelo+6)
        {Debug.LogWarning("Diddy drones: arena insuficiente para los refugios previstos.",this);yield break;}
        grupoVigilancia3=new GameObject("Vigilancia coordinada de la azotea");grupoVigilancia3.transform.SetParent(azotea3,true);
        VigilanciaEnCurso3=true;UltimoPatronVigilancia3=variante;DisparosVigilancia3=0;
        finVigilancia3=Time.time+duracionVigilancia3;formacionMovil3=false;
        foreach(var h in participantesRobot3)if(h!=null){h.OnMuerte+=LimpiarVigilancia3;participantesVigilancia3.Add(h);}
        Mensaje("VIGILANCIA "+(char)('A'+(int)variante)+" - "+variante.ToString().ToUpperInvariant()+"\nDerriba las camaras o aprende su secuencia.");
        EstadoRobot3="Despliegue de drones";Pose3("Drones",preparacionVigilancia3);
        try
        {
            yield return EsperarVigilancia3(preparacionVigilancia3,version);
            if(!VigenteVigilancia3(version))yield break;
            EfectoVigilancia3("Carga",SalidaVigilancia3,.85f);Sonido2(.55f);
            int cantidad=PatronVigilanciaDiddy.Cantidad(variante,maximoDronesRobot3);
            sentidoFormacion3=sentidoFormacion3>=0?-1:1;
            for(int i=0;i<cantidad&&VigenteVigilancia3(version)&&(i==0||DronesVivos3());i++)
            {
                Vector2 destino=variante==VarianteVigilanciaDiddy.Coordinado?
                    new Vector2(i==0?minVigilancia3+.85f:maxVigilancia3-.85f,suelo+.7f):
                    new Vector2(variante==VarianteVigilanciaDiddy.Formacion?
                        PatronVigilanciaDiddy.Columna(minVigilancia3,maxVigilancia3,i,cantidad,0,velocidadVigilancia3,sentidoFormacion3):
                        Mathf.Lerp(minVigilancia3+2,maxVigilancia3-2,i),altoVigilancia3);
                var go=new GameObject("Camara de vigilancia "+i);go.layer=LayerMask.NameToLayer("Enemy");
                go.transform.SetParent(grupoVigilancia3.transform,true);go.transform.position=SalidaVigilancia3;
                var hp=go.AddComponent<Health>();hp.IniciarEtapa(vidaDronRobot3);
                var col=go.AddComponent<BoxCollider2D>();col.isTrigger=true;col.size=new Vector2(1.5f,1f);
                var rb=go.AddComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;
                var dron=go.AddComponent<CamaraRoboticaDiddy>();
                dron.IniciarVigilancia3(this,hp,jugador,destino,i,velocidadVigilancia3);dronesRobot3.Add(dron);
                yield return EsperarVigilancia3(salidaVigilancia3,version);
            }
            while(VigenteVigilancia3(version)&&Time.time<finVigilancia3&&DronesVivos3()&&
                dronesRobot3.Exists(d=>d!=null&&d.DisponibleVigilancia3&&!d.EnPosicionVigilancia3))
            {ActualizarBalasVigilancia3();yield return null;}
            if(!VigenteVigilancia3(version))yield break;
            EstadoRobot3="Drones "+(char)('A'+(int)variante);inicioFormacion3=Time.time;
            formacionMovil3=variante==VarianteVigilanciaDiddy.Formacion;
            if(variante==VarianteVigilanciaDiddy.Fotografia)yield return FotografiasVigilancia3(version);
            else yield return RafagasVigilancia3(version,variante);
            if(!VigenteVigilancia3(version))yield break;
            formacionMovil3=false;marca.enabled=false;fotografoVigilancia3=null;
            foreach(var d in dronesRobot3)if(d!=null)d.RetirarVigilancia3();
            CancelarBalasVigilancia3(null);EstadoRobot3="Recuperacion";Pose3("Recuperar",recuperacionVigilancia3);
            // Let the native destruction sequence finish, or fade surviving cameras.
            for(float t=0;t<recuperacionVigilancia3&&VigenteVigilancia3(version);t+=Time.deltaTime)yield return null;
        }
        finally {if(version==versionVigilancia3)LimpiarVigilancia3();}
    }
    private IEnumerator RafagasVigilancia3(int version,VarianteVigilanciaDiddy variante)
    {
        int salva=0;
        while(VigenteVigilancia3(version)&&DronesVivos3()&&Time.time+avisoVigilancia3<finVigilancia3)
        {
            if(variante==VarianteVigilanciaDiddy.Formacion)
            {
                var dron=dronesRobot3[salva%dronesRobot3.Count];salva++;
                if(dron==null||!dron.DisponibleVigilancia3)
                {yield return EsperarVigilancia3(intervaloVigilancia3,version);continue;}
                dron.ApuntarVigilancia3(Vector2.down,true);
                yield return EsperarVigilancia3(avisoVigilancia3,version,dron);
                if(VigenteVigilancia3(version)&&dron!=null&&dron.DisponibleVigilancia3&&Time.time<finVigilancia3)
                    EmitirVigilancia3(dron,Vector2.down,salva%3==0);
                yield return EsperarVigilancia3(Mathf.Max(0,intervaloVigilancia3-avisoVigilancia3),version);
            }
            else
            {
                float altura=suelo+PatronVigilanciaDiddy.Altura(salva);
                for(int i=0;i<dronesRobot3.Count;i++)if(dronesRobot3[i]!=null&&dronesRobot3[i].DisponibleVigilancia3)
                {
                    var d=dronesRobot3[i];d.MoverVigilancia3(new Vector2(i==0?minVigilancia3+.85f:maxVigilancia3-.85f,altura));
                    d.ApuntarVigilancia3(i==0?Vector2.right:Vector2.left,true);
                }
                float inicio=Time.time;
                do{yield return EsperarVigilancia3(.02f,version);}while(VigenteVigilancia3(version)&&DronesVivos3()&&Time.time<finVigilancia3&&
                    (Time.time-inicio<avisoVigilancia3||dronesRobot3.Exists(d=>d!=null&&d.DisponibleVigilancia3&&!d.EnPosicionVigilancia3)));
                for(int orden=0;orden<2&&VigenteVigilancia3(version)&&Time.time<finVigilancia3;orden++)
                {
                    int i=(orden+salva)%2;var d=dronesRobot3[i];
                    if(d!=null&&d.DisponibleVigilancia3)EmitirVigilancia3(d,i==0?Vector2.right:Vector2.left,(salva+i)%3==0);
                    if(orden==0)yield return EsperarVigilancia3(.16f,version);
                }
                salva++;
                yield return EsperarVigilancia3(Mathf.Max(0,intervaloVigilancia3-(Time.time-inicio)),version);
            }
        }
    }
    private IEnumerator FotografiasVigilancia3(int version)
    {
        int turno=0;
        float fijo=PatronVigilanciaDiddy.FijacionFoto(fotoVigilancia3,seguimientoVigilancia3,tamanoFotoVigilancia3.x,1.4f,6);
        while(VigenteVigilancia3(version)&&DronesVivos3()&&Time.time+seguimientoVigilancia3+fijo<finVigilancia3)
        {
            var d=dronesRobot3[turno++%dronesRobot3.Count];
            if(d==null||!d.DisponibleVigilancia3)
            {yield return EsperarVigilancia3(seguimientoVigilancia3+fijo+.12f,version);continue;}
            fotografoVigilancia3=d;FotoVigilanciaFijada3=false;Bounds zona=new Bounds(ObjetivoFase3,new Vector3(tamanoFotoVigilancia3.x,tamanoFotoVigilancia3.y,1));
            marca.enabled=true;
            for(float t=0;t<seguimientoVigilancia3&&VigenteVigilancia3(version)&&d!=null&&d.DisponibleVigilancia3;t+=Time.deltaTime)
            {
                zona.center=ObjetivoFase3;ZonaFotoVigilancia3=zona;DibujarZona(zona,new Color(1,.25f,.65f,.75f),TipoAvisoDiddy.Fotografia,t/seguimientoVigilancia3);
                d.ApuntarVigilancia3((Vector2)zona.center-(Vector2)d.transform.position,true);ActualizarBalasVigilancia3();yield return null;
            }
            if(!VigenteVigilancia3(version)||d==null||!d.DisponibleVigilancia3)continue;
            FotoVigilanciaFijada3=true;ZonaFotoVigilancia3=zona;
            DibujarZona(zona,new Color(1,.15f,.3f,1));
            yield return EsperarVigilancia3(fijo,version,d);
            if(VigenteVigilancia3(version)&&d!=null&&d.DisponibleVigilancia3&&Time.time<finVigilancia3)
            {
                d.DisparoVigilancia3();DibujarZona(zona,Color.white);AplicarFotoVigilancia3(zona);
                EfectoVigilancia3("Carga",zona.center,1.5f);Sonido2(.65f);DisparosVigilancia3++;
                yield return EsperarVigilancia3(.12f,version,d);
            }
            marca.enabled=false;fotografoVigilancia3=null;FotoVigilanciaFijada3=false;
            yield return EsperarVigilancia3(Mathf.Max(0,intervaloVigilancia3-seguimientoVigilancia3-fijo-.12f),version);
        }
    }
    private void AplicarFotoVigilancia3(Bounds zona)
    {
        if(!VigilanciaEnCurso3||SesionJuego.EnPausa||Time.timeScale==0||SesionJuego.EnReaparicion||terminando)return;
        int n=Physics2D.OverlapBox(zona.center,zona.size,0,filtroJugadoresRobot3,contactosRobot3);
        for(int i=0;i<n;i++)
        {
            if(contactosRobot3[i].TryGetComponent(out Health h)&&(!h.TryGetComponent(out PlayerParry escudo)||!escudo.EscudoActivo))h.RecibirDanio(danioRobot3);
            if(!VigilanciaEnCurso3||SesionJuego.EnReaparicion)break;
        }
    }
    private IEnumerator EsperarVigilancia3(float duracion,int version,CamaraRoboticaDiddy origen=null)
    {
        bool vigilarOrigen=origen!=null;
        for(float t=0;(t<duracion||SesionJuego.EnPausa||Time.timeScale==0)&&VigenteVigilancia3(version)&&Time.time<finVigilancia3&&
            (dronesRobot3.Count==0||DronesVivos3())&&
            (!vigilarOrigen||origen!=null&&origen.DisponibleVigilancia3);t+=Time.deltaTime)
        {ActualizarBalasVigilancia3();yield return null;}
    }
    private void ActualizarBalasVigilancia3()
    {
        if(formacionMovil3)
            for(int i=0;i<dronesRobot3.Count;i++)if(dronesRobot3[i]!=null&&dronesRobot3[i].DisponibleVigilancia3)
                dronesRobot3[i].MoverVigilancia3(new Vector2(PatronVigilanciaDiddy.Columna(minVigilancia3,maxVigilancia3,i,dronesRobot3.Count,
                    Time.time-inicioFormacion3,velocidadVigilancia3,sentidoFormacion3),altoVigilancia3));
        foreach(var par in new List<KeyValuePair<Bullet,CamaraRoboticaDiddy>>(balasVigilancia3))
        {
            var bala=par.Key;if(bala==null||!bala.gameObject.activeInHierarchy){balasVigilancia3.Remove(bala);continue;}
            Vector2 p=bala.transform.position;
            // Reflected shots retain room to reach the robot behind the arena edge.
            float min=bala.gameObject.layer==LayerMask.NameToLayer("PlayerBullet")?-15f:minVigilancia3-.7f;
            if(p.x<min||p.x>maxVigilancia3+.7f||p.y<suelo-.6f||p.y>altoVigilancia3+1f)
            {bala.Terminar(false);balasVigilancia3.Remove(bala);}
        }
    }
    private void EmitirVigilancia3(CamaraRoboticaDiddy d,Vector2 rumbo,bool parry)
    {
        if(!d.DisponibleVigilancia3||!VigilanciaEnCurso3)return;
        d.DisparoVigilancia3();var bala=EmitirRobot3("Energia",d.LenteVigilancia3,rumbo,proyectilVigilancia3,3f,.55f,parry,false,false,false,0);
        if(bala==null)return;bala.GetComponent<SpriteRenderer>().sharedMaterial=material;bala.ConservarSpriteAlReflejar();
        foreach(var plataforma in FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None))
            if(plataforma.gameObject.scene==gameObject.scene)Physics2D.IgnoreCollision(bala.GetComponent<Collider2D>(),plataforma.GetComponent<Collider2D>(),true);
        balasVigilancia3.Add(bala,d);EfectoVigilancia3("Carga",d.LenteVigilancia3,.45f);Sonido2(.35f);DisparosVigilancia3++;
    }
    internal void EfectoVigilancia3(string recurso,Vector2 punto,float ancho)
    {
        if(grupoVigilancia3==null)return;var cuadros=DibujosFase3(recurso);
        var r=Visual3("Vigilancia - "+recurso,punto,cuadros[0],ancho,24);r.transform.SetParent(grupoVigilancia3.transform,true);
        r.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(r,cuadros,12,false);Destroy(r.gameObject,cuadros.Length/12f);
    }
    internal void DronVigilanciaDestruido3(CamaraRoboticaDiddy dron,Vector2 punto)
    {
        if(!VigilanciaEnCurso3)return;
        if(fotografoVigilancia3==dron){marca.enabled=false;fotografoVigilancia3=null;FotoVigilanciaFijada3=false;}
        CancelarBalasVigilancia3(dron);EfectoVigilancia3("ExplosionHumo",punto,1.4f);EfectoVigilancia3("Residuos",punto,.85f);
        if(!DronesVivos3()){EstadoRobot3="Recuperacion";Pose3("Recuperar",recuperacionVigilancia3);}
    }
    private void CancelarBalasVigilancia3(CamaraRoboticaDiddy propietario)
    {
        foreach(var par in new List<KeyValuePair<Bullet,CamaraRoboticaDiddy>>(balasVigilancia3))
            if(propietario==null||par.Value==propietario){if(par.Key!=null)par.Key.Terminar(false);balasVigilancia3.Remove(par.Key);}
    }
    private void LimpiarVigilancia3()
    {
        versionVigilancia3++;VigilanciaEnCurso3=false;formacionMovil3=false;FotoVigilanciaFijada3=false;
        foreach(var h in participantesVigilancia3)if(h!=null)h.OnMuerte-=LimpiarVigilancia3;participantesVigilancia3.Clear();
        if(fotografoVigilancia3!=null&&marca!=null)marca.enabled=false;fotografoVigilancia3=null;
        CancelarBalasVigilancia3(null);
        foreach(var d in dronesRobot3)if(d!=null){d.gameObject.SetActive(false);Destroy(d.gameObject);}dronesRobot3.Clear();
        if(grupoVigilancia3!=null){grupoVigilancia3.SetActive(false);Destroy(grupoVigilancia3);}grupoVigilancia3=null;
    }
}
