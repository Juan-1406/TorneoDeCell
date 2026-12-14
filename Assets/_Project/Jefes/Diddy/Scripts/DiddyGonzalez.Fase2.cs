using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class DiddyGonzalez
{
    [Serializable] private sealed class HojaFase2
    {
        public string nombre;
        public Sprite[] cuadros;
        public Vector2[] lentes;
    }
    [Header("Centro de apuestas - fase 2")]
    [SerializeField] private Sprite arenaFase2;
    [SerializeField] private HojaFase2[] hojasFase2;
    [SerializeField, Min(1)] private int vidaFase2 = 2000;
    [SerializeField, Range(1,2)] private int maximoCamarasFase2 = 2;
    [SerializeField, Min(.5f)] private float avisoFocoFase2 = 1.2f;
    [SerializeField, Min(.2f)] private float duracionFocoFase2 = 1f;
    [SerializeField, Min(.8f)] private float cargaRayoFase2 = 1.5f;
    [SerializeField, Min(.2f)] private float duracionRayoFase2 = 1.2f;
    [SerializeField, Min(.4f)] private float avisoCarreraFase2 = .6f;
    [SerializeField, Min(.5f)] private float recuperacionFase2 = 1.6f;
    [SerializeField, Min(1f)] private float caminarFase2 = 3f, correrFase2 = 13f;
    [SerializeField, Min(1)] private int vidaDronFase2 = 70;
    public bool Fase2Activa { get; private set; }
    public bool ListaTerceraFase { get; private set; }
    public event Action SegundaFaseCompletada;
    public int AtaqueFase2Actual { get; private set; } = -1;
    private bool Fase2Preparada => arenaFase2 != null && hojasFase2 != null && hojasFase2.Length == 18;
    private readonly List<CamaraRoboticaDiddy> dronesFase2 = new List<CamaraRoboticaDiddy>();
    private readonly List<SpriteRenderer> efectosFase2 = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> focosFase2 = new List<SpriteRenderer>();
    private Transform centroApuestas, checkpointFase2;
    private Image fundidoFase2;
    private PlayerMovement movimientoTransicion;
    private PlayerShooting disparoTransicion;
    private bool movimientoPrevio, bloqueoPrevio, invulnerablePrevio, transicionFase2;
    private Rigidbody2D rbTransicion;
    private bool simulacionPrevia;
    private float izquierdaFase2, derechaFase2, inicioPoseFase2;
    private string poseFase2 = "Idle";
    private int ultimoAtaqueFase2 = -1;
    private readonly List<int> bolsaFase2 = new List<int>();
    private int IntensidadFase2 => vida.VidaActual > vida.VidaMaxima*.7f ? 0 : vida.VidaActual > vida.VidaMaxima*.35f ? 1 : 2;
    private HojaFase2 Hoja2(string nombre) => Array.Find(hojasFase2,h => h.nombre == nombre);
    internal Sprite[] DibujosFase2(string nombre) => Hoja2(nombre).cuadros;
    private void Pose2(string nombre, float duracion = 0f)
    {
        poseFase2 = nombre; inicioPoseFase2 = Time.time;
        poseDelSet = null;
        cuerpo.transform.localScale = escalaOriginal;
        var dibujos = DibujosFase2(nombre);
        animador.speed = duracion > 0f ? dibujos.Length / (12f*duracion) : 1f;
        animador.Play("Fase2"+nombre,0,0f);
    }
    private Vector2 LenteFase2
    {
        get
        {
            var h = Hoja2(poseFase2);
            int i = Mathf.Clamp(Mathf.FloorToInt((Time.time-inicioPoseFase2)*12f*animador.speed),0,h.lentes.Length-1);
            Vector2 local = h.lentes[i];
            if (cuerpo.flipX) local.x = -local.x;
            return cuerpo.transform.TransformPoint(local);
        }
    }
    private void Mirar2() => cuerpo.flipX = jugador.transform.position.x < transform.position.x;
    private void ComenzarFase2()
    {
        StopAllCoroutines(); LimpiarFlashes(); OcultarReticula(); marca.enabled = false;
        foreach (Transform panel in marca.transform) Destroy(panel.gameObject);
        Fase2Activa = true; SegundaToma = true; ultimoClip = false;
        vida.IniciarEtapa(vidaFase2); vida.Invulnerable = true;
        hurtbox.enabled = false;
        StartCoroutine(TransicionFase2());
    }
    private IEnumerator TransicionFase2()
    {
        transicionFase2 = true;
        movimientoTransicion = jugador.GetComponent<PlayerMovement>();
        disparoTransicion = jugador.GetComponent<PlayerShooting>();
        rbTransicion = jugador.GetComponent<Rigidbody2D>();
        movimientoPrevio = movimientoTransicion != null && movimientoTransicion.enabled;
        bloqueoPrevio = disparoTransicion != null && disparoTransicion.BloqueadoPorDialogo;
        invulnerablePrevio = jugador.Invulnerable;
        if (movimientoTransicion != null) movimientoTransicion.enabled = false;
        if (disparoTransicion != null) disparoTransicion.BloqueadoPorDialogo = true;
        if (rbTransicion != null) { simulacionPrevia = rbTransicion.simulated; rbTransicion.linearVelocity = Vector2.zero; rbTransicion.simulated = false; }
        jugador.Invulnerable = true;
        var velo = new GameObject("Fundido entre arenas",typeof(Canvas));
        var canvas = velo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 180;
        fundidoFase2 = new GameObject("Negro",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        fundidoFase2.transform.SetParent(velo.transform,false);
        fundidoFase2.rectTransform.anchorMin = Vector2.zero; fundidoFase2.rectTransform.anchorMax = Vector2.one;
        fundidoFase2.rectTransform.offsetMin = fundidoFase2.rectTransform.offsetMax = Vector2.zero;
        fundidoFase2.raycastTarget = false;
        yield return Fundir2(0,1);
        PrepararArenaFase2();
        Pose2("Idle");
        Mensaje("CENTRO DE APUESTAS\nAhora la apuesta es entre tú y yo, po.");
        yield return Fundir2(1,0);
        LiberarTransicionFase2();
        hurtbox.enabled = true; vida.Invulnerable = false;
        jugador.DarInvulnerabilidad(1.5f);
        StartCoroutine(CombateFase2());
    }
    private IEnumerator Fundir2(float desde,float hasta)
    {
        for (float t=0;t<.45f;t+=Time.deltaTime)
        { fundidoFase2.color = new Color(0,0,0,Mathf.Lerp(desde,hasta,t/.45f)); yield return null; }
        fundidoFase2.color = new Color(0,0,0,hasta);
    }
    private void LiberarTransicionFase2()
    {
        if (fundidoFase2 != null) Destroy(fundidoFase2.transform.parent.gameObject);
        if (!transicionFase2) return;
        transicionFase2 = false;
        if (movimientoTransicion != null) movimientoTransicion.enabled = movimientoPrevio;
        if (disparoTransicion != null) disparoTransicion.BloqueadoPorDialogo = bloqueoPrevio;
        if (rbTransicion != null) rbTransicion.simulated = simulacionPrevia;
        if (jugador != null) jugador.Invulnerable = invulnerablePrevio;
    }
    private void PrepararArenaFase2()
    {
        // Keep Ground and the original boundary colliders: the arena changes within this scene.
        var ground = GameObject.Find("Ground").GetComponent<Collider2D>();
        float altoArena = 27f*arenaFase2.bounds.size.y/arenaFase2.bounds.size.x;
        float centroY = Camera.main != null ? Camera.main.transform.position.y : 0f;
        float pisoArena = centroY-altoArena*.33f;
        ground.transform.position += Vector3.up*(pisoArena-ground.bounds.max.y);
        Physics2D.SyncTransforms();
        suelo = ground.bounds.max.y;
        izquierdaFase2 = ground.bounds.min.x + 2f; derechaFase2 = ground.bounds.max.x - 2f;
        foreach (var ambiente in FindObjectsByType<AmbienteCabanaDiddy>(FindObjectsSortMode.None)) ambiente.gameObject.SetActive(false);
        centroApuestas = new GameObject("Centro de apuestas - fase 2").transform;
        var fondo = new GameObject("Arena original").AddComponent<SpriteRenderer>();
        fondo.transform.SetParent(centroApuestas,false); fondo.sprite = arenaFase2; fondo.sortingOrder = -95;
        float escala = 27f/arenaFase2.bounds.size.x;
        fondo.transform.localScale = Vector3.one*escala;
        fondo.transform.position = new Vector3(0,suelo+arenaFase2.bounds.size.y*escala*.33f,0);
        transform.position = new Vector3(derechaFase2-1f,suelo,0);
        cuerpo.flipX = true;
        var caja = hurtbox as BoxCollider2D;
        if (caja != null) { caja.size = new Vector2(2.05f,3.9f); caja.offset = new Vector2(0,2f); }
        checkpointFase2 = new GameObject("Punto seguro del centro").transform;
        checkpointFase2.SetParent(centroApuestas,false);
        checkpointFase2.position = new Vector3(izquierdaFase2+2f,suelo+1f,0);
        foreach (var salud in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (!salud.CompareTag("Player")) continue;
            var reap = salud.GetComponent<ReaparicionMateo>();
            if (reap != null) { reap.ConfigurarPuntoSeguro(checkpointFase2,ground); reap.ValidarAparicionInicial(); }
        }
        for (int i=0;i<4;i++)
        {
            var foco = CrearVisual2("Foco superior",DibujosFase2("Foco")[0],new Vector2(-9f+i*6f,suelo+11.3f),1.5f,4);
            foco.transform.SetParent(centroApuestas,true); focosFase2.Add(foco);
        }
        Physics2D.SyncTransforms();
    }
    private IEnumerator CombateFase2()
    {
        Pose2("Idle"); yield return new WaitForSeconds(1f);
        while (!terminando && vida.VidaActual > 0)
        {
            if (jugador.VidaActual<=0 || SesionJuego.EnReaparicion) { yield return null; continue; }
            Mirar2();
            if (bolsaFase2.Count==0)
            {
                bolsaFase2.AddRange(new[]{0,1,2,3,4});
                if (IntensidadFase2==2) bolsaFase2.Add(2);
            }
            int indice = UnityEngine.Random.Range(0,bolsaFase2.Count);
            if (bolsaFase2[indice]==ultimoAtaqueFase2 && bolsaFase2.Count>1) indice=(indice+1)%bolsaFase2.Count;
            int ataque = bolsaFase2[indice]; bolsaFase2.RemoveAt(indice);
            if (ataque==ultimoAtaqueFase2) ataque=(ataque+1)%5;
            AtaqueFase2Actual = ultimoAtaqueFase2 = ataque;
            switch (ataque)
            {
                case 0: yield return InvocarCamaras2(); break;
                case 1: yield return Focos2(); break;
                case 2: yield return Rayo2(); break;
                case 3: yield return Embestida2(); break;
                case 4: yield return Fotografia2(); break;
            }
            AtaquesCompletados++;
            Pose2("Idle");
            yield return new WaitForSeconds(recuperacionFase2*(IntensidadFase2==0 ? 1.2f : IntensidadFase2==1 ? 1f : .72f));
            if (UnityEngine.Random.value < .45f+IntensidadFase2*.15f) yield return Caminar2();
        }
    }
    private IEnumerator Caminar2()
    {
        float destino = Mathf.Clamp(transform.position.x + (jugador.transform.position.x>transform.position.x ? 3f : -3f),izquierdaFase2,derechaFase2);
        cuerpo.flipX = destino < transform.position.x; Pose2("Caminar");
        while (Mathf.Abs(transform.position.x-destino)>.05f)
        { transform.position = new Vector3(Mathf.MoveTowards(transform.position.x,destino,caminarFase2*Time.deltaTime),suelo,0); yield return null; }
        Pose2("Idle"); yield return new WaitForSeconds(.3f);
    }
    private IEnumerator InvocarCamaras2()
    {
        Mensaje("CÁMARAS AL AIRE\n¡Que no se pierdan la toma!"); Pose2("Invocar");
        yield return new WaitForSeconds(.55f);
        dronesFase2.RemoveAll(d=>d==null);
        int limite = Mathf.Min(maximoCamarasFase2,IntensidadFase2==0?1:2);
        for (int i=dronesFase2.Count;i<limite;i++)
        {
            float x = i==0 ? izquierdaFase2+.8f : derechaFase2-.8f;
            var go = new GameObject("Cámara robótica"); go.layer = LayerMask.NameToLayer("Enemy");
            go.transform.position = new Vector3(x,suelo+10f,0);
            var salud = go.AddComponent<Health>(); salud.IniciarEtapa(vidaDronFase2);
            var col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(1.7f,.9f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            var dron = go.AddComponent<CamaraRoboticaDiddy>();
            dron.Iniciar(this,salud,jugador,new Vector2(x,suelo+6.5f),i);
            dronesFase2.Add(dron);
        }
        yield return new WaitForSeconds(.4f);
    }
    internal void DispararDron2(Vector2 desde,Vector2 destino)
    {
        if (!isActiveAndEnabled || terminando || SesionJuego.EnReaparicion) return;
        var bala = EmitirDesde(desde,(destino-desde).normalized,5.3f,false);
        if (bala != null) bala.GetComponent<VisualFlashDiddy>().AnimarAdjunto(DibujosFase2("Proyectil"),null,.65f);
        DestelloDiddy.Emitir(desde,new Color(.6f,.8f,1f),4);
        Sonido2(.6f);
    }
    private IEnumerator Focos2()
    {
        Mensaje("LUCES DEL SHOW\nAmarillo avisa; rojo quema."); Pose2("Focos");
        yield return new WaitForSeconds(.5f);
        int seguro = UnityEngine.Random.Range(0,4);
        var activos = new List<int>();
        for(int paso=1;paso<4 && activos.Count<1+IntensidadFase2;paso++) activos.Add((seguro+paso)%4);
        var haces = new List<SpriteRenderer>();
        foreach(int i in activos)
        {
            var r=CrearVisual2("Advertencia amarilla",DibujosFase2("Amarillo")[0],new Vector2(-9f+i*6f,suelo+5.5f),1,18);
            efectosFase2.Add(r); haces.Add(r);
        }
        for(float t=0;t<avisoFocoFase2;t+=Time.deltaTime)
        {
            foreach(var r in haces) AjustarHaz2(r,"Amarillo",t/avisoFocoFase2);
            foreach(int i in activos) focosFase2[i].sprite=DibujosFase2("Foco")[Mathf.Min(5,Mathf.FloorToInt(t*5f))];
            yield return null;
        }
        Sonido2(.45f);
        for(float t=0;t<duracionFocoFase2;t+=Time.deltaTime)
        {
            foreach(var r in haces)
            {
                AjustarHaz2(r,"Rojo",.4f+.6f*Mathf.PingPong(t*4f,1f));
                // Cone widens linearly towards the floor; leave broad gaps between beams.
                foreach(var salud in Jugadores2())
                {
                    Bounds b=salud.GetComponent<Collider2D>().bounds;
                    float alto=Mathf.Clamp01((suelo+11f-b.min.y)/11f);
                    if(b.min.y<suelo+11f && b.max.y>suelo && Mathf.Abs(b.center.x-r.transform.position.x)<1.55f*alto+b.extents.x*.65f)
                        salud.RecibirDanio(danio);
                }
            }
            yield return null;
        }
        foreach(var r in haces) RetirarEfecto2(r);
        foreach(int i in activos) focosFase2[i].sprite=DibujosFase2("Foco")[0];
    }
    private void AjustarHaz2(SpriteRenderer r,string hoja,float progreso)
    {
        var dibujos=DibujosFase2(hoja); r.sprite=dibujos[Mathf.Clamp(Mathf.FloorToInt(progreso*5),0,5)];
        r.transform.localScale=new Vector3(3.2f/r.sprite.bounds.size.x,11f/r.sprite.bounds.size.y,1);
    }
    private IEnumerator Rayo2()
    {
        Mensaje("CÁMARA GIGANTE\n¡Salta cuando termine de cargar!"); Mirar2();
        Pose2("Sacar"); yield return new WaitForSeconds(8f/12f);
        Pose2("Cargar",cargaRayoFase2);
        var energia=CrearVisual2("Carga del lente",DibujosFase2("Energia")[0],LenteFase2,1,26); efectosFase2.Add(energia);
        Sonido2(.35f);
        for(float t=0;t<cargaRayoFase2;t+=Time.deltaTime)
        {
            float p=t/cargaRayoFase2;
            energia.sprite=DibujosFase2("Energia")[Mathf.Clamp((int)(p*6),0,5)];
            energia.transform.position=LenteFase2;
            energia.transform.localScale=Vector3.one*((.3f+p*.8f)/energia.sprite.bounds.size.x);
            yield return null;
        }
        RetirarEfecto2(energia);
        Pose2("Disparar",duracionRayoFase2); impulso?.GenerateImpulse(.08f); Sonido2(1f);
        var rayo=CrearVisual2("Rayo horizontal activo",DibujosFase2("Rayo")[2],LenteFase2,1,24); efectosFase2.Add(rayo);
        float sentido=cuerpo.flipX?-1:1;
        for(float t=0;t<duracionRayoFase2;t+=Time.deltaTime)
        {
            float p=t/duracionRayoFase2;
            int frame=p<.15f ? Mathf.Clamp(2+(int)(p/.15f*2),2,3) : p>.8f ? Mathf.Clamp(5+(int)((p-.8f)/.2f*3),5,7) : 2+Mathf.FloorToInt(t*12)%3;
            rayo.sprite=DibujosFase2("Rayo")[frame];
            Vector2 lente=LenteFase2;
            float largo=Mathf.Max(.1f,(sentido>0?derechaFase2+1f-lente.x:lente.x-izquierdaFase2+1f));
            float grosor=p>.85f?Mathf.Lerp(.65f,.08f,(p-.85f)/.15f):.65f;
            rayo.transform.position=lente+Vector2.right*sentido*largo*.5f;
            rayo.flipX=sentido<0;
            rayo.transform.localScale=new Vector3(largo/rayo.sprite.bounds.size.x,grosor/rayo.sprite.bounds.size.y,1);
            if(p<.9f) DanioZona2(new Bounds(rayo.transform.position,new Vector3(largo,grosor*.7f,1)));
            yield return null;
        }
        RetirarEfecto2(rayo); Pose2("Idle");
    }
    private IEnumerator Embestida2()
    {
        Mensaje("¡HAZTE A UN LADO!\nSalta o usa tu dash.");
        float destino=transform.position.x>0?izquierdaFase2:derechaFase2;
        cuerpo.flipX=destino<transform.position.x; Pose2("Idle");
        marca.enabled=true;
        DibujarZona(new Bounds(new Vector3((destino+transform.position.x)*.5f,suelo+.4f),new Vector3(Mathf.Abs(destino-transform.position.x),.75f,1)),new Color(1,.5f,.2f,.6f));
        yield return new WaitForSeconds(avisoCarreraFase2); marca.enabled=false; Pose2("Correr");
        while(Mathf.Abs(transform.position.x-destino)>.05f)
        {
            float antes=transform.position.x;
            float despues=Mathf.MoveTowards(antes,destino,correrFase2*Time.deltaTime);
            transform.position=new Vector3(despues,suelo,0);
            DanioZona2(new Bounds(new Vector3((antes+despues)*.5f,suelo+1.1f),new Vector3(Mathf.Abs(despues-antes)+1.9f,2.1f,1)));
            yield return null;
        }
        Pose2("Idle"); yield return new WaitForSeconds(.3f);
    }
    private IEnumerator Fotografia2()
    {
        Mensaje("¡SONRÍE!\nEsquiva cuando el marco se detenga."); Mirar2(); Pose2("Fotografia",1.45f);
        Bounds zona=new Bounds(colisionJugador.bounds.center,new Vector3(3.3f,3.5f,1));
        marca.enabled=true;
        for(float t=0;t<.65f;t+=Time.deltaTime)
        { zona.center=colisionJugador.bounds.center; DibujarZona(zona,new Color(1,.8f,.2f,.75f)); yield return null; }
        DibujarZona(zona,new Color(1,.3f,.2f,.9f));
        yield return new WaitForSeconds(.55f);
        DibujarZona(zona,Color.white); DanioZona2(zona); Sonido2(1f);
        DestelloDiddy.Emitir(LenteFase2,Color.white,5);
        yield return new WaitForSeconds(.12f); marca.enabled=false;
        yield return new WaitForSeconds(.15f);
    }
    private IEnumerable<Health> Jugadores2()
    {
        foreach(var salud in FindObjectsByType<Health>(FindObjectsSortMode.None))
            if(salud.CompareTag("Player") && salud.VidaActual>0 && salud.gameObject.scene==gameObject.scene) yield return salud;
    }
    private void DanioZona2(Bounds zona)
    {
        if(SesionJuego.EnReaparicion) return;
        foreach(var salud in Jugadores2())
            if(zona.Intersects(salud.GetComponent<Collider2D>().bounds)) salud.RecibirDanio(danio);
    }
    private void Sonido2(float fuerza) { if(obturador!=null) audioEfectos.PlayOneShot(obturador,fuerza); }
    private SpriteRenderer CrearVisual2(string nombre,Sprite sprite,Vector2 punto,float ancho,int orden)
    {
        var r=new GameObject(nombre).AddComponent<SpriteRenderer>(); r.sprite=sprite; r.sortingOrder=orden;
        r.transform.position=punto; r.transform.localScale=Vector3.one*(ancho/sprite.bounds.size.x);
        return r;
    }
    private void RetirarEfecto2(SpriteRenderer r) { efectosFase2.Remove(r); if(r!=null) { r.enabled=false; Destroy(r.gameObject); } }
    private void LimpiarFase2()
    {
        foreach(var r in efectosFase2) if(r!=null) { r.enabled=false; Destroy(r.gameObject); }
        efectosFase2.Clear();
        foreach(var d in dronesFase2) if(d!=null) { d.gameObject.SetActive(false); Destroy(d.gameObject); }
        dronesFase2.Clear();
        foreach(var f in focosFase2) if(f!=null) f.sprite=DibujosFase2("Foco")[0];
        if(Fase2Activa && terminando && !ListaTerceraFase) { ListaTerceraFase=true; SegundaFaseCompletada?.Invoke(); }
    }
    private void ReanudarFase2TrasMuerte()
    {
        if(transicionFase2) return;
        StopAllCoroutines(); LimpiarFase2(); LimpiarFlashes(); marca.enabled=false;
        Pose2("Idle"); StartCoroutine(EsperarReaparicion2());
    }
    private IEnumerator EsperarReaparicion2()
    {
        while(jugador.VidaActual<=0 || SesionJuego.EnReaparicion) yield return null;
        // Preserve boss health and phase; move the boss away from the safe checkpoint.
        transform.position=new Vector3(derechaFase2-1f,suelo,0); Mirar2();
        yield return new WaitForSeconds(1f);
        yield return CombateFase2();
    }
}
