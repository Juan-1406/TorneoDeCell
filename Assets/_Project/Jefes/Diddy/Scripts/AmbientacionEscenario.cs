using System;
using UnityEngine;

// One material per background, one bounded list of UV regions, no per-frame object creation.
// Other levels can use the same component with their own renderer and pixel regions.
[DisallowMultipleComponent]
public sealed class AmbientacionEscenario : MonoBehaviour
{
    public enum Efecto { Agua, Vegetacion, Nube, Flotante, Neon, Rodillos, Grafico, Numeros,
        Audio, Indicador, Camara, Espectadores, Parlante, Reflejo, Polvo, Bombillas, LuzDecorativa }
    [Serializable] public sealed class Zona
    {
        public string nombre;
        public Efecto efecto;
        [Tooltip("Rectangulo en pixeles del original; origen arriba a la izquierda.")]
        public Rect pixeles;
        [Range(0f,1f)] public float intensidad = .65f;
        [Min(.01f)] public float velocidad = 1f;
        public float desfase;
        [Range(-1f,1f)] public float inclinacion;
        public bool activa = true;
        public Zona(string nombre,Efecto efecto,float x,float y,float w,float h,float intensidad=.65f,float velocidad=1f,float inclinacion=0)
        {
            this.nombre=nombre; this.efecto=efecto; pixeles=new Rect(x,y,w,h);
            this.intensidad=intensidad; this.velocidad=velocidad; this.inclinacion=inclinacion;
            // Deterministic private phase: does not consume UnityEngine.Random used by combat.
            desfase=x*.017f+y*.031f;
        }
    }
    [Header("Presentacion (sin colisiones)")]
    [SerializeField] private Material plantilla;
    [SerializeField] private SpriteRenderer fondo;
    [SerializeField,Range(0,1)] private float intensidad=.65f;
    [SerializeField,Range(.05f,2f)] private float velocidad=1f;
    [SerializeField,Range(0,1)] private float particulas=.45f;
    [SerializeField] private bool efectosActivos=true;
    [SerializeField] private bool seguirFasesDiddy=true;
    [SerializeField] private DiddyGonzalez diddy;
    [SerializeField] private Zona[] zonasPiscina;
    [SerializeField] private Zona[] zonasCentro;
    [SerializeField] private Zona[] zonasPersonalizadas;
    [Tooltip("Simbolos recortados de la misma imagen. Origen arriba a la izquierda; hasta cuatro.")]
    [SerializeField] private Rect[] simbolosRodillos = { new Rect(160,591,12,22),new Rect(160,553,27,26),new Rect(215,517,34,20) };
    private SpriteRenderer piscina, centro, primerPlano;
    private Material originalPrimerPlano;
    private Material materialPiscina, materialCentro, originalPiscina, originalCentro;
    private Health salud;
    private Animator actor;
    private float reloj, proximaBusqueda;
    private float agua, alerta, carga, disparo, foto, publico, fallo;
    private bool segunda;
    private bool terminado;
    public enum ReaccionAmbiental { Agua, Alerta, Carga, Disparo, Foto, Publico, Fallo }
    private readonly float[] eventosHasta = new float[7];
    public bool EfectosActivos { get => efectosActivos; set { efectosActivos=value; AplicarCambios(); } }
    // Optional event API for other levels; the Diddy adapter below only reads existing states.
    public void Reaccionar(ReaccionAmbiental evento,float segundos=.7f) => eventosHasta[(int)evento]=reloj+Mathf.Max(0,segundos);
    public int MaterialesActivos => (materialPiscina!=null?1:0)+(materialCentro!=null?1:0);
    public float RelojAmbiental => reloj;
    public SpriteRenderer FondoActivo => seguirFasesDiddy ? (segunda?centro:piscina) : fondo;
    public void ConfigurarFondo(SpriteRenderer destino,Zona[] zonas)
    {
        if(materialPiscina!=null) return;
        seguirFasesDiddy=false;fondo=destino;zonasPersonalizadas=zonas;
        if(plantilla==null)plantilla=Resources.Load<Material>("AmbienteDiddy");
        Asignar(destino,zonas,false);enabled=true;
    }
    private static readonly int RelojId=Shader.PropertyToID("_Reloj"), IntensidadId=Shader.PropertyToID("_Intensidad");
    private static readonly int AguaId=Shader.PropertyToID("_ReaccionAgua"), AlertaId=Shader.PropertyToID("_Alerta"), CargaId=Shader.PropertyToID("_Carga");
    private static readonly int DisparoId=Shader.PropertyToID("_Disparo"), FotoId=Shader.PropertyToID("_Foto"), PublicoId=Shader.PropertyToID("_Publico"), FalloId=Shader.PropertyToID("_Fallo");

    private void Awake()
    {
        if(plantilla==null) plantilla=Resources.Load<Material>("AmbienteDiddy");
        if(seguirFasesDiddy)
        {
            if(diddy==null) diddy=GetComponent<DiddyGonzalez>();
            if(diddy==null) { enabled=false; return; }
            salud=diddy.GetComponent<Health>(); actor=diddy.GetComponentInChildren<Animator>();
            if(zonasPiscina==null || zonasPiscina.Length==0) zonasPiscina=CrearPiscina();
            if(zonasCentro==null || zonasCentro.Length==0) zonasCentro=CrearCentro();
        }
        else if(fondo!=null) Asignar(fondo,zonasPersonalizadas,false);
    }
    private void OnEnable()
    {
        if(piscina!=null && materialPiscina!=null && !segunda) piscina.sharedMaterial=materialPiscina;
        if(centro!=null && materialCentro!=null) centro.sharedMaterial=materialCentro;
        if(primerPlano!=null && materialPiscina!=null && !segunda) primerPlano.sharedMaterial=materialPiscina;
    }
    private void Update()
    {
        // Explicit scaled clock also freezes on the last frame of a paused game.
        if(SesionJuego.EnPausa || Time.timeScale==0f || !efectosActivos) return;
        float dt=Time.deltaTime;
        reloj+=dt*velocidad;
        bool reaccionAgua=false, reaccionAlerta=false, reaccionCarga=false, reaccionDisparo=false,
            reaccionFoto=false, reaccionPublico=false, reaccionFallo=false;
        if(seguirFasesDiddy && diddy!=null)
        {
            segunda=diddy.Fase2Activa;
            if(Time.time>=proximaBusqueda && (piscina==null || (segunda && centro==null)))
            {
                BuscarFondos(); proximaBusqueda=Time.time+.25f;
            }
            bool combate=diddy.isActiveAndEnabled && salud!=null && salud.VidaActual>0 && !SesionJuego.EnReaparicion;
            var estado=actor!=null?actor.GetCurrentAnimatorStateInfo(0):default;
            reaccionAgua=combate&&!segunda&&(diddy.AnimacionFase1=="InvocarOla" || diddy.AnimacionFase1=="Balde" || diddy.AnimacionFase1=="Flotador");
            reaccionAlerta=combate&&segunda&&estado.IsName("Fase2Invocar");
            reaccionCarga=combate&&segunda&&estado.IsName("Fase2Cargar");
            reaccionDisparo=combate&&segunda&&estado.IsName("Fase2Disparar");
            // The original photograph flashes near the last quarter of this existing animation.
            reaccionFoto=combate&&segunda&&estado.IsName("Fase2Fotografia")&&estado.normalizedTime>.78f&&estado.normalizedTime<.91f;
            reaccionPublico=combate&&segunda&&estado.IsName("Fase2Correr");
            reaccionFallo=combate&&segunda&&salud.VidaActual<salud.VidaMaxima*.25f;
        }
        Suavizar(ref agua,reaccionAgua||reloj<eventosHasta[0],dt);
        Suavizar(ref alerta,reaccionAlerta||reloj<eventosHasta[1],dt);
        Suavizar(ref carga,reaccionCarga||reloj<eventosHasta[2],dt);
        Suavizar(ref disparo,reaccionDisparo||reloj<eventosHasta[3],dt);
        Suavizar(ref foto,reaccionFoto||reloj<eventosHasta[4],dt);
        Suavizar(ref publico,reaccionPublico||reloj<eventosHasta[5],dt);
        Suavizar(ref fallo,reaccionFallo||reloj<eventosHasta[6],dt);
        // An inactive arena receives no updates; its shared material is restored once on the switch.
        if(segunda && !terminado)
        {
            if(piscina!=null && materialPiscina!=null) piscina.sharedMaterial=originalPiscina;
            if(primerPlano!=null) primerPlano.sharedMaterial=originalPrimerPlano;
            terminado=true;
        }
        var mat=segunda?materialCentro:materialPiscina;
        if(mat==null) return;
        mat.SetFloat(RelojId,reloj); mat.SetFloat(IntensidadId,intensidad);
        mat.SetFloat("_Particulas",particulas);
        mat.SetFloat(AguaId,agua); mat.SetFloat(AlertaId,alerta); mat.SetFloat(CargaId,carga);
        mat.SetFloat(DisparoId,disparo); mat.SetFloat(FotoId,foto); mat.SetFloat(PublicoId,publico); mat.SetFloat(FalloId,fallo);
    }
    private static void Suavizar(ref float valor,bool activo,float dt) => valor=Mathf.MoveTowards(valor,activo?1f:0f,dt*(activo?3f:1.8f));
    private void BuscarFondos()
    {
        if(piscina==null)
        {
            foreach(var a in FindObjectsByType<AmbienteCabanaDiddy>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(a.gameObject.scene==gameObject.scene) { Asignar(a.GetComponent<SpriteRenderer>(),zonasPiscina,false); break; }
        }
        if(segunda && centro==null)
        {
            var go=GameObject.Find("Arena original");
            if(go!=null && go.scene==gameObject.scene) Asignar(go.GetComponent<SpriteRenderer>(),zonasCentro,true);
        }
    }
    private void Asignar(SpriteRenderer destino,Zona[] zonas,bool esCentro)
    {
        if(destino==null || destino.sprite==null || plantilla==null) return;
        var nuevo=new Material(plantilla) { name="Ambiente - "+destino.name };
        if(esCentro) { centro=destino; originalCentro=destino.sharedMaterial; materialCentro=nuevo; }
        else { piscina=destino; originalPiscina=destino.sharedMaterial; materialPiscina=nuevo; }
        destino.sharedMaterial=nuevo;
        if(!esCentro && destino.TryGetComponent(out PrimerPlanoArenaRenato recorte) && recorte.Franja!=null)
        {
            primerPlano=recorte.Franja; originalPrimerPlano=primerPlano.sharedMaterial;
            primerPlano.sharedMaterial=nuevo;
        }
        AplicarZonas(nuevo,zonas,destino.sprite.texture.width,destino.sprite.texture.height);
        AplicarSimbolos(nuevo,esCentro || !seguirFasesDiddy,destino.sprite.texture.width,destino.sprite.texture.height);
        nuevo.SetFloat(IntensidadId,efectosActivos?intensidad:0f);
    }
    private static void AplicarZonas(Material mat,Zona[] zonas,float ancho,float alto)
    {
        var rects=new Vector4[32]; var datos=new Vector4[32]; var geo=new Vector4[32]; int n=0;
        if(zonas!=null) foreach(var z in zonas)
        {
            if(z==null || !z.activa || z.pixeles.width<=0 || z.pixeles.height<=0 || n==32) continue;
            rects[n]=new Vector4(z.pixeles.x/ancho,1f-z.pixeles.yMax/alto,z.pixeles.width/ancho,z.pixeles.height/alto);
            datos[n]=new Vector4((int)z.efecto,z.intensidad,z.velocidad,z.desfase); geo[n]=new Vector4(z.inclinacion,0,0,0); n++;
        }
        mat.SetVectorArray("_Zonas",rects); mat.SetVectorArray("_Ajustes",datos); mat.SetVectorArray("_Geometria",geo); mat.SetInt("_NumeroZonas",n);
    }
    private void AplicarSimbolos(Material mat,bool usar,float ancho,float alto)
    {
        var rects=new Vector4[4]; int cantidad=usar&&simbolosRodillos!=null?Mathf.Min(4,simbolosRodillos.Length):0;
        for(int i=0;i<cantidad;i++)
        {
            Rect r=simbolosRodillos[i]; rects[i]=new Vector4(r.x/ancho,1-r.yMax/alto,r.width/ancho,r.height/alto);
        }
        mat.SetVectorArray("_Simbolos",rects); mat.SetInt("_NumeroSimbolos",cantidad);
    }
    [ContextMenu("Aplicar cambios de zonas")]
    public void AplicarCambios()
    {
        if(materialPiscina!=null && piscina!=null) AplicarZonas(materialPiscina,seguirFasesDiddy?zonasPiscina:zonasPersonalizadas,piscina.sprite.texture.width,piscina.sprite.texture.height);
        if(materialCentro!=null && centro!=null) AplicarZonas(materialCentro,zonasCentro,centro.sprite.texture.width,centro.sprite.texture.height);
        if(materialCentro!=null && centro!=null) AplicarSimbolos(materialCentro,true,centro.sprite.texture.width,centro.sprite.texture.height);
        if(materialPiscina!=null) materialPiscina.SetFloat(IntensidadId,efectosActivos?intensidad:0f);
        if(materialCentro!=null) materialCentro.SetFloat(IntensidadId,efectosActivos?intensidad:0f);
    }
    private void OnValidate() => AplicarCambios();
    [ContextMenu("Restaurar zonas originales de Diddy")]
    private void Reset() { zonasPiscina=CrearPiscina(); zonasCentro=CrearCentro(); AplicarCambios(); }
    private void OnDisable()
    {
        if(piscina!=null && piscina.sharedMaterial==materialPiscina) piscina.sharedMaterial=originalPiscina;
        if(centro!=null && centro.sharedMaterial==materialCentro) centro.sharedMaterial=originalCentro;
        if(primerPlano!=null && primerPlano.sharedMaterial==materialPiscina) primerPlano.sharedMaterial=originalPrimerPlano;
    }
    private void OnDestroy() { if(materialPiscina!=null) Destroy(materialPiscina); if(materialCentro!=null) Destroy(materialCentro); }
    private static Zona[] CrearPiscina() => new[] {
        new Zona("Piscina, solo superficie interior",Efecto.Agua,456,570,600,32,.75f,.65f),
        new Zona("Agua lejana del lago",Efecto.Agua,673,391,357,44,.5f,.48f),
        new Zona("Reflejo del atardecer en lago",Efecto.Agua,1247,406,49,143,.5f,.55f),
        new Zona("Copa izquierda",Efecto.Vegetacion,0,0,121,137,.6f,.7f),
        new Zona("Hojas junto a estructura",Efecto.Vegetacion,400,0,241,104,.6f,.5f),
        new Zona("Copa derecha",Efecto.Vegetacion,1311,0,360,189,.6f,.65f),
        new Zona("Arbustos de la terraza",Efecto.Vegetacion,91,473,88,82,.5f,.9f),
        new Zona("Hojas del primer plano",Efecto.Vegetacion,0,790,186,150,.5f,.6f),
        new Zona("Hojas junto a la valla",Efecto.Vegetacion,1430,782,241,158,.5f,.8f),
        new Zona("Nubes sobre el lago",Efecto.Nube,1180,42,150,108,.5f,.55f),
        new Zona("Flamenco decorativo",Efecto.Flotante,885,515,89,67,.55f,.65f),
        new Zona("Guirnalda de terraza",Efecto.Bombillas,32,302,574,77,.45f,.4f),
        new Zona("Guirnalda derecha",Efecto.Bombillas,1532,191,140,66,.45f,.51f),
        new Zona("Focos decorativos sobre el lago",Efecto.Bombillas,582,106,499,47,.4f,.4f),
        new Zona("Pantalla del reality",Efecto.Audio,741,66,181,85,.5f,.55f),
        new Zona("Polvo sobre vegetacion distante",Efecto.Polvo,647,309,393,73,.25f,.5f)
    };
    private static Zona[] CrearCentro() => new[] {
        new Zona("Neon y letras originales",Efecto.Neon,523,149,606,202,.7f,.6f),
        new Zona("Rodillos izquierda 1",Efecto.Rodillos,154,590,43,24,.85f,.71f,-.12f),
        new Zona("Rodillos izquierda 2",Efecto.Rodillos,208,590,43,24,.85f,.93f,-.08f),
        new Zona("Rodillos izquierda 3",Efecto.Rodillos,266,591,44,25,.85f,1.13f,.04f),
        new Zona("Rodillos derecha 1",Efecto.Rodillos,1363,590,44,26,.85f,.81f,-.03f),
        new Zona("Rodillos derecha 2",Efecto.Rodillos,1424,588,43,25,.85f,1.07f,.06f),
        new Zona("Rodillos derecha 3",Efecto.Rodillos,1481,586,43,25,.85f,.64f,.1f),
        new Zona("Luces de maquinas izquierda",Efecto.Bombillas,142,515,189,122,.5f,.63f),
        new Zona("Luces de maquinas derecha",Efecto.Bombillas,1347,515,188,122,.5f,.84f),
        new Zona("Grafico izquierdo",Efecto.Grafico,461,378,211,114,.7f,.65f),
        new Zona("Grafico derecho",Efecto.Grafico,1001,378,209,114,.7f,.83f),
        new Zona("Cuotas centrales",Efecto.Numeros,780,378,191,116,.8f,.72f),
        new Zona("Audio cabina izquierda",Efecto.Audio,330,340,77,48,.8f,.8f),
        new Zona("Audio cabina derecha",Efecto.Audio,1260,339,78,48,.8f,1.13f),
        new Zona("Consola audio izquierda",Efecto.Audio,685,528,82,35,.7f,.91f),
        new Zona("Consola audio derecha",Efecto.Audio,780,527,76,35,.7f,.73f),
        new Zona("REC izquierda",Efecto.Indicador,385,244,22,14,.7f,.6f),
        new Zona("REC derecha",Efecto.Indicador,1240,243,22,14,.7f,.78f),
        new Zona("Camara seguridad izquierda",Efecto.Camara,127,237,64,49,.8f,.5f),
        new Zona("Camara seguridad derecha",Efecto.Camara,1474,237,65,49,.8f,.63f),
        new Zona("Conos parlante izquierdo",Efecto.Parlante,454,242,51,103,.75f,.9f),
        new Zona("Conos parlante derecho",Efecto.Parlante,1167,241,52,104,.75f,1.07f),
        new Zona("Cabezas mesa izquierda",Efecto.Espectadores,365,601,192,42,.5f,.55f),
        new Zona("Cabezas mesa centro",Efecto.Espectadores,734,598,167,42,.5f,.73f),
        new Zona("Cabezas mesa derecha",Efecto.Espectadores,1072,598,170,42,.5f,.63f),
        new Zona("Reflejos difusos del suelo",Efecto.Reflejo,88,718,1490,117,.5f,.64f),
        new Zona("Luz violeta decorativa, sin peligro",Efecto.LuzDecorativa,435,215,784,495,.65f,.7f),
        new Zona("Polvo y humo tenue del fondo",Efecto.Polvo,225,202,1210,481,.5f,.5f)
    };
}
