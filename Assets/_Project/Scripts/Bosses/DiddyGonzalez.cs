using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DiddyGonzalez : MonoBehaviour
{
    public enum Ataque { Rafaga, Abanico, Encuadre, Corte, Flotador, Ola, Cortina, Rueda }
    [Header("Referencias")]
    [SerializeField] private Health jugador;
    [SerializeField] private Animator animador;
    [SerializeField] private SpriteRenderer cuerpo;
    [SerializeField] private Bullet flashPrefab;
    [SerializeField] private Sprite flash;
    [SerializeField] private TMP_Text aviso;
    [SerializeField] private AudioClip obturador, musica;
    [SerializeField] private Sprite[] flotador, ola;
    [SerializeField] private AudioClip salpicadura;
    [Header("Rodaje")]
    [SerializeField, Min(.4f)] private float preparacion = .7f;
    [SerializeField, Min(.3f)] private float descanso = .4f;
    [SerializeField, Min(1f)] private float rapidezFlash = 8f;
    [SerializeField, Range(.15f,.8f)] private float intervaloRafaga = .17f;
    [SerializeField, Range(.2f,.7f)] private float umbralSegundaToma = .65f;
    [SerializeField, Range(1f,1.6f)] private float multiplicadorCadencia = 1.25f;
    [SerializeField, Range(1f,3f)] private float anchoEncuadre = 2f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField, Range(0f,1f)] private float volumen = .35f;
    [Header("Presión de disparos · actos I / II / III")]
    [SerializeField] private Vector3Int tirosRafaga = new Vector3Int(7, 10, 12);
    [SerializeField] private Vector3Int tirosAbanico = new Vector3Int(7, 9, 11);
    [SerializeField] private Vector3Int salvasAbanico = new Vector3Int(2, 3, 4);
    [SerializeField, Range(60f,150f)] private float aperturaAbanico = 100f;
    [SerializeField, Min(.25f)] private float intervaloSalvas = .4f;
    [SerializeField, Range(12,64)] private int maximoProyectiles = 40;
    [SerializeField, Range(2f,6f)] private float vidaFlash = 4.5f;
    [Header("Cortina de flashes")]
    [SerializeField, Range(7,15)] private int columnasCortina = 11;
    [SerializeField] private Vector3Int filasCortina = new Vector3Int(3, 4, 5);
    [SerializeField, Range(3.6f,6f)] private float anchoRefugio = 4.4f;
    [SerializeField, Range(3f,5f)] private float desplazamientoRefugio = 3.6f;
    [SerializeField, Min(.35f)] private float intervaloCortina = .42f;
    [SerializeField, Range(3f,7f)] private float rapidezCortina = 4.8f;
    [Header("Carrete giratorio")]
    [SerializeField] private Vector3Int salvasRueda = new Vector3Int(3, 4, 5);
    [SerializeField, Range(24f,50f)] private float huecoRueda = 32f;
    [Header("Piscinazo")]
    [SerializeField, Min(1f)] private float rapidezOla = 5.5f;
    [SerializeField, Range(.8f,1.5f)] private float alturaOla = 1.1f;
    [SerializeField, Min(.7f)] private float avisoOla = 1.05f;
    [SerializeField, Range(.1f,.35f)] private float umbralUltimoClip = .25f;
    private readonly List<OlaPiscinaDiddy> olasActivas = new List<OlaPiscinaDiddy>();
    private Health vida;
    private Collider2D hurtbox;
    private Material material;
    private LineRenderer marca;
    private AudioSource audioEfectos, audioMusica;
    private CinemachineImpulseSource impulso;
    private Ataque ultimo;
    private bool tieneUltimo, terminando;
    private float suelo, siguienteDestello;
    private int disparos;
    private bool ultimoClip, audioPausado;
    public bool SegundaToma { get; private set; }
    public Ataque AtaqueActual { get; private set; }
    public int AtaquesCompletados { get; private set; }
    public int ProyectilesEmitidos => disparos;
    public int ActoActual => ultimoClip ? 3 : SegundaToma ? 2 : 1;
    public int MaximoProyectilesObservados { get; private set; }
    public float CentroRefugio { get; private set; }
    private int PorActo(Vector3Int cantidad) => Mathf.Clamp(ActoActual == 1 ? cantidad.x : ActoActual == 2 ? cantidad.y : cantidad.z, 1, 24);
    private int FlashesEnVuelo()
    {
        int cantidad = 0;
        foreach (var bala in Bullet.Activas)
            if (bala.gameObject.scene == gameObject.scene && bala.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")) cantidad++;
        return cantidad;
    }
    public Vector2 Origen => cuerpo.transform.TransformPoint(new Vector3(cuerpo.flipX ? -.95f : .95f, 1.5f));

    private void Awake()
    {
        vida = GetComponent<Health>();
        if (jugador == null) jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        hurtbox = GetComponent<Collider2D>();
        suelo = GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        material = new Material(Shader.Find("Sprites/Default"));
        marca = new GameObject("Encuadre anunciado").AddComponent<LineRenderer>();
        marca.transform.SetParent(transform, false);
        marca.sharedMaterial = material;
        marca.positionCount = 5;
        marca.widthMultiplier = .045f;
        marca.sortingOrder = 24;
        marca.enabled = false;
        audioEfectos = gameObject.AddComponent<AudioSource>();
        audioEfectos.playOnAwake = false;
        audioEfectos.volume = volumen;
        audioMusica = gameObject.AddComponent<AudioSource>();
        audioMusica.playOnAwake = false;
        audioMusica.clip = musica;
        audioMusica.loop = true;
        audioMusica.volume = volumen * .4f;
        impulso = jugador.GetComponent<CinemachineImpulseSource>();
        vida.AplazarMuerte = Despedida;
    }

    private void OnEnable() { jugador.OnMuerte += Detener; }
    private void Start() => StartCoroutine(Combate());
    private void OnDisable()
    {
        jugador.OnMuerte -= Detener;
        StopAllCoroutines();
        if (marca != null) marca.enabled = false;
        LimpiarFlashes();
        if (audioMusica != null) audioMusica.Stop();
        foreach (var activa in olasActivas) if (activa != null) Destroy(activa.gameObject);
        if (vida != null) vida.AplazarMuerte = null;
    }
    private void OnDestroy() { if (material != null) Destroy(material); }
    private void Detener() => enabled = false;
    private void Mensaje(string texto) { if (aviso != null) HudCombate.MostrarIndicador(aviso, texto); }
    private void Pose(string estado) { animador.speed = 1f; animador.Play(estado, 0, 0f); }
    private void Update()
    {
        bool pausa = SesionJuego.EnPausa || Time.timeScale == 0f;
        if (pausa == audioPausado) return;
        audioPausado = pausa;
        if (pausa) { audioMusica.Pause(); audioEfectos.Pause(); }
        else { audioMusica.UnPause(); audioEfectos.UnPause(); }
    }

    private IEnumerator Combate()
    {
        vida.Invulnerable = true;
        audioMusica.Play();
        Pose("Selfie");
        Mensaje("LA PREVIA EN LA CABAÑA\nYa po, Mateo, saluda a la cámara.");
        yield return new WaitForSeconds(2f);
        vida.Invulnerable = false;
        while (vida.VidaActual > 0 && jugador.VidaActual > 0)
        {
            bool estrenoFinal = false, estrenoSegundo = false;
            if (!SegundaToma && vida.VidaActual <= vida.VidaMaxima * umbralSegundaToma)
            {
                SegundaToma = true;
                estrenoSegundo = true;
                vida.Invulnerable = true;
                Pose("Mojado");
                Mensaje("ACTO II · SE PRENDIÓ LA PISCINA\n¡Oye, la cámara no se moja, po!");
                LimpiarFlashes();
                audioMusica.pitch = 1.08f;
                impulso?.GenerateImpulse(.04f);
                yield return new WaitForSeconds(1.6f);
                vida.Invulnerable = false;
            }
            if (!ultimoClip && vida.VidaActual <= vida.VidaMaxima * umbralUltimoClip)
            {
                ultimoClip = true;
                estrenoFinal = true;
                vida.Invulnerable = true;
                LimpiarFlashes();
                Pose("Celebrar");
                Mensaje("ÚLTIMO CLIP\n¡Esta toma va pa las redes!");
                yield return new WaitForSeconds(1.2f);
                vida.Invulnerable = false;
            }
            var siguiente = estrenoFinal ? Ataque.Ola : estrenoSegundo ? Ataque.Rueda : !tieneUltimo ? Ataque.Rafaga : Elegir();
            AtaqueActual = siguiente;
            tieneUltimo = true;
            ultimo = siguiente;
            cuerpo.flipX = jugador.transform.position.x < transform.position.x;
            switch (siguiente)
            {
                case Ataque.Encuadre: yield return Encuadre(); break;
                case Ataque.Corte: yield return Corte(); break;
                case Ataque.Flotador: yield return Flotador(); break;
                case Ataque.Ola: yield return Piscinazo(); break;
                case Ataque.Cortina: yield return Cortina(); break;
                case Ataque.Rueda: yield return Rueda(); break;
                default: yield return Flashes(siguiente == Ataque.Abanico); break;
            }
            AtaquesCompletados++;
            Pose("Reposo");
            if (siguiente == Ataque.Flotador)
                Mensaje("DIDDY\n¡Devuélvelo con estilo, po!");
            yield return new WaitForSeconds(descanso / (SegundaToma ? multiplicadorCadencia : 1f));
            if (siguiente == Ataque.Corte || siguiente == Ataque.Encuadre) yield return Trasladar();
        }
    }

    private Ataque Elegir()
    {
        // Bolsa ponderada según distancia y posición. Ningún patrón se repite inmediatamente.
        Ataque elegido = Ataque.Rafaga;
        float acumulado = 0f;
        bool elevado = jugador.GetComponent<Collider2D>().bounds.min.y > suelo + 1f;
        olasActivas.RemoveAll(o=>o==null);
        bool olaEnCurso = olasActivas.Count > 0;
        for (int i = 0; i < 8; i++)
        {
            var tipo = (Ataque)i;
            if (tieneUltimo && tipo == ultimo) continue;
            if (tipo == Ataque.Ola && (!SegundaToma || olaEnCurso)) continue;
            // Una ola obliga a saltar: solo se superpone con tiros dirigidos o flotadores rosas.
            if (olaEnCurso && tipo != Ataque.Rafaga && tipo != Ataque.Flotador) continue;
            if ((tipo == Ataque.Cortina || tipo == Ataque.Ola) && FlashesEnVuelo() > 6) continue;
            float peso = tipo == Ataque.Corte ? (elevado ? .25f : .5f) : tipo == Ataque.Encuadre ? .6f : 1.3f;
            acumulado += peso;
            if (Random.value * acumulado <= peso) elegido = tipo;
        }
        return elegido;
    }

    private IEnumerator Cargar(string texto)
    {
        Mensaje(texto);
        Pose("Preparar");
        yield return new WaitForSeconds(preparacion / (SegundaToma ? multiplicadorCadencia : 1f));
    }

    private IEnumerator Apuntar(Vector2 blanco)
    {
        Pose("Apuntar");
        marca.enabled = true;
        Vector3 desde = Origen, hasta = desde + ((Vector3)blanco-desde).normalized*27f;
        marca.SetPositions(new[]{desde,hasta,hasta,hasta,hasta});
        marca.startColor = marca.endColor = new Color(1f,.65f,.3f,.5f);
        yield return new WaitForSeconds(.24f);
        marca.enabled = false;
    }

    private IEnumerator Flashes(bool abanico)
    {
        yield return Cargar(abanico ? "FOTO DE GRUPO\nSalvas ámbar: esquiva. Rosa: parry." : "PAL FEED\nTres tiros por encuadre. ¡No te quedís quieto!");
        Vector2 blanco = jugador.GetComponent<Collider2D>().bounds.center;
        yield return Apuntar(blanco);
        Vector2 direccion = (blanco - Origen).normalized;
        Pose("Disparar");
        if (abanico)
        {
            int cantidad = Mathf.Max(2,PorActo(tirosAbanico)), salvas = PorActo(salvasAbanico);
            float paso = aperturaAbanico / (cantidad-1);
            for (int ronda=0; ronda<salvas; ronda++)
            {
                // El desplazamiento alternado de media separación mueve los huecos entre salvas.
                for (int i=0; i<cantidad; i++)
                {
                    float angulo = -aperturaAbanico*.5f+i*paso+(ronda%2==0 ? 0f : paso*.5f);
                    Emitir(Quaternion.Euler(0,0,angulo)*direccion, (i+ronda)%4==1);
                }
                yield return new WaitForSeconds(intervaloSalvas);
            }
        }
        else
        {
            for (int i=0; i<PorActo(tirosRafaga); i++)
            {
                if (i>0 && i%3==0)
                {
                    blanco = jugador.GetComponent<Collider2D>().bounds.center;
                    yield return Apuntar(blanco);
                    direccion = (blanco-Origen).normalized;
                    Pose("Disparar");
                }
                Emitir(direccion, true);
                yield return new WaitForSeconds(intervaloRafaga);
            }
        }
        Pose("Recuperar");
        yield return new WaitForSeconds(.22f);
    }

    private Bullet EmitirDesde(Vector2 salida, Vector2 rumbo, float rapidez, bool parry)
    {
        if (FlashesEnVuelo() >= maximoProyectiles) return null;
        var bala = Instantiate(flashPrefab, salida, Quaternion.identity);
        bala.DispararNota(flash, rumbo, rapidez, danio, vidaFlash);
        bala.PermiteParry = parry;
        bala.gameObject.AddComponent<VisualFlashDiddy>();
        disparos++;
        MaximoProyectilesObservados = Mathf.Max(MaximoProyectilesObservados, FlashesEnVuelo());
        return bala;
    }
    private void Emitir(Vector2 rumbo, bool parry = true)
    {
        if (EmitirDesde(Origen,rumbo,rapidezFlash,parry)==null) return;
        if (Time.time >= siguienteDestello)
        {
            siguienteDestello = Time.time + .1f;
            if (obturador != null) audioEfectos.PlayOneShot(obturador);
            DestelloDiddy.Emitir(Origen, new Color(1f,.75f,.35f), 5);
        }
    }

    private IEnumerator Cortina()
    {
        var pendientes = new List<Bullet>(Bullet.Activas);
        foreach (var bala in pendientes)
            if (bala.gameObject.scene==gameObject.scene && bala.gameObject.layer==LayerMask.NameToLayer("EnemyBullet"))
                bala.Terminar(false);
        Mensaje("LLUVIA DE FLASHES\n¡Métete al marco verde!");
        Pose("Dirigir");
        float lado = jugador.transform.position.x > 0 ? -1f : 1f;
        CentroRefugio = Mathf.Clamp(jugador.transform.position.x+lado*desplazamientoRefugio,-8f,8f);
        var refugio = new Bounds(new Vector3(CentroRefugio,suelo+4.5f),new Vector3(anchoRefugio,9f,1f));
        marca.enabled = true;
        DibujarZona(refugio,new Color(.3f,1f,.55f,.75f));
        yield return new WaitForSeconds(Mathf.Max(.8f,preparacion));
        Pose("Disparar");
        int columnas = Mathf.Clamp(columnasCortina,7,15);
        for (int fila=0; fila<PorActo(filasCortina); fila++)
        {
            for (int col=0; col<columnas; col++)
            {
                float x = Mathf.Lerp(-12f,12f,(float)col/(columnas-1));
                // Siempre la misma abertura durante toda la lluvia, incluso en el último acto.
                if (Mathf.Abs(x-CentroRefugio) < anchoRefugio*.5f+.3f) continue;
                EmitirDesde(new Vector2(x,suelo+9f),Vector2.down,rapidezCortina,(col+fila)%5==0);
            }
            yield return new WaitForSeconds(intervaloCortina);
        }
        // El marco permanece hasta que la última fila alcanza el suelo.
        yield return new WaitForSeconds(9f/rapidezCortina);
        marca.enabled = false;
        Pose("Recuperar");
    }

    private IEnumerator Rueda()
    {
        yield return Cargar("CARRETE SIN CORTE\nBusca el hueco entre los flashes.");
        Vector2 blanco = jugador.GetComponent<Collider2D>().bounds.center;
        yield return Apuntar(blanco);
        Vector2 direccion = (blanco-Origen).normalized;
        float distancia = Vector2.Distance(blanco,Origen);
        // Amplía el pasillo angular a corta distancia para que quepa el collider de Mateo.
        float margen = jugador.GetComponent<Collider2D>().bounds.extents.magnitude+.35f;
        float medioHueco = Mathf.Max(huecoRueda*.5f,Mathf.Atan2(margen,Mathf.Max(.1f,distancia))*Mathf.Rad2Deg);
        Pose("Disparar");
        int cantidad = PorActo(tirosAbanico)+5;
        for (int ronda=0; ronda<PorActo(salvasRueda); ronda++)
        {
            for(int i=0;i<cantidad;i++)
            {
                float angulo = Mathf.Lerp(-85f,85f,(float)i/(cantidad-1))+(ronda%2==0 ? -3f : 3f);
                if(Mathf.Abs(angulo)<medioHueco)continue;
                Emitir(Quaternion.Euler(0,0,angulo)*direccion,(i+ronda)%5==0);
            }
            yield return new WaitForSeconds(intervaloSalvas);
        }
        Pose("Recuperar");
        yield return new WaitForSeconds(.2f);
    }

    private IEnumerator Encuadre()
    {
        int cantidad = SegundaToma ? 3 : 2;
        for (int i = 0; i < cantidad; i++)
        {
            float x = Mathf.Clamp(jugador.transform.position.x,-10f,10f);
            var zona = new Bounds(new Vector3(x,suelo+1.7f),new Vector3(anchoEncuadre,3.4f,1));
            yield return Anunciar(zona,"ENCUADRE FIJO\nSal de la marca antes del flash.");
            Impactar(zona);
            yield return new WaitForSeconds(.3f);
            marca.enabled = false;
            yield return new WaitForSeconds(.25f);
        }
        Pose("Recuperar");
    }

    private IEnumerator Corte()
    {
        var zona = new Bounds(new Vector3(0,suelo+.35f),new Vector3(25f,.7f,1));
        yield return Anunciar(zona,"PLANO BAJO\nSalta sobre la franja ámbar del patio.");
        Impactar(zona);
        yield return new WaitForSeconds(.18f);
        marca.enabled = false;
        Pose("Recuperar");
        yield return new WaitForSeconds(.4f);
    }

    private IEnumerator Anunciar(Bounds zona, string mensaje)
    {
        Pose("Dirigir");
        Mensaje(mensaje);
        marca.enabled = true;
        float duracion = preparacion * (SegundaToma ? .85f : 1.2f);
        for (float t = 0; t < duracion; t += Time.deltaTime)
        {
            float u = Mathf.Clamp01(t/duracion);
            DibujarZona(zona, new Color(1f,.55f,.12f,.3f+.6f*u));
            yield return null;
        }
    }
    private void DibujarZona(Bounds b, Color color)
    {
        marca.SetPositions(new[]{new Vector3(b.min.x,b.min.y),new Vector3(b.min.x,b.max.y),
            new Vector3(b.max.x,b.max.y),new Vector3(b.max.x,b.min.y),new Vector3(b.min.x,b.min.y)});
        marca.startColor = marca.endColor = color;
    }
    private void Impactar(Bounds zona)
    {
        Pose("Disparar");
        DibujarZona(zona,Color.white);
        impulso?.GenerateImpulse(.035f);
        if (obturador != null) audioEfectos.PlayOneShot(obturador);
        // El flash instantáneo daña una sola vez y coincide con su encuadre anunciado.
        if (zona.Intersects(jugador.GetComponent<Collider2D>().bounds)) jugador.RecibirDanio(danio);
    }
    private IEnumerator Trasladar()
    {
        Mensaje("CAMBIO DE LADO\n¡Acá está mi mejor perfil!");
        Pose("Recuperar");
        Vector3 inicio = transform.position;
        Vector3 fin = new Vector3(inicio.x > 0 ? -8f : 8f,inicio.y,inicio.z);
        for (float t=0; t<1f; t+=Time.deltaTime)
        {
            transform.position = Vector3.Lerp(inicio,fin,Mathf.SmoothStep(0,1,t));
            yield return null;
        }
        transform.position = fin;
    }
    private bool Despedida()
    {
        if (terminando) return true;
        terminando = true;
        StopAllCoroutines();
        marca.enabled = false;
        hurtbox.enabled = false;
        LimpiarFlashes();
        Pose("Derrota");
        Mensaje("¡YA, CORTA EL VIDEO!\nEsa parte no la subai, po…");
        StartCoroutine(Terminar());
        return true;
    }
    private IEnumerator Terminar()
    {
        yield return new WaitForSeconds(1.6f);
        vida.ConfirmarMuerte();
        enabled = false;
    }
    private void LimpiarFlashes()
    {
        foreach (var activa in olasActivas) if (activa != null) Destroy(activa.gameObject);
        olasActivas.Clear();
        foreach (var bala in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            if (bala.gameObject.scene == gameObject.scene) bala.Terminar(false);
    }

    private IEnumerator Flotador()
    {
        Mensaje("FLOTADOR PAL INVITADO\nEl rosa se puede devolver con parry.");
        Pose("LanzarFlotador");
        Vector2 salida = new Vector2(transform.position.x + (cuerpo.flipX ? -2f : 2f), suelo + 2.4f);
        Vector2 blanco = jugador.GetComponent<Collider2D>().bounds.center;
        yield return new WaitForSeconds(.65f);
        float vuelo = Mathf.Max(.8f,Vector2.Distance(salida,blanco)/6.5f);
        const float gravedad = 2.5f;
        Vector2 velocidad = (blanco-salida)/vuelo + Vector2.up * (.5f*gravedad*vuelo);
        if (FlashesEnVuelo() >= maximoProyectiles) yield break;
        var bala = Instantiate(flashPrefab,salida,Quaternion.identity);
        bala.DispararNota(flotador[0],velocidad,velocidad.magnitude,danio,6f);
        float escala = 1.05f/flotador[0].bounds.size.x;
        bala.transform.localScale = Vector3.one * escala;
        bala.GetComponent<CircleCollider2D>().radius = .41f/escala;
        bala.GetComponent<Rigidbody2D>().gravityScale = gravedad/Mathf.Abs(Physics2D.gravity.y);
        bala.gameObject.AddComponent<VisualFlashDiddy>().AnimarFlotador(flotador);
        disparos++;
        MaximoProyectilesObservados = Mathf.Max(MaximoProyectilesObservados,FlashesEnVuelo());
        if (salpicadura != null) audioEfectos.PlayOneShot(salpicadura,.5f);
        yield return new WaitForSeconds(.12f);
        Pose("Celebrar");
        yield return new WaitForSeconds(.43f);
        Pose("Recuperar");
        yield return new WaitForSeconds(.4f);
    }

    private IEnumerator Piscinazo()
    {
        Mensaje("¡AL AGUA, PO!\nSalta la ola azul; el flotador rosa se devuelve.");
        Pose("Cubetazo");
        float sentido = transform.position.x > 0 ? -1f : 1f;
        var zona = new Bounds(new Vector3(transform.position.x + sentido*2f,suelo+.2f),new Vector3(2f,.4f,1f));
        marca.enabled = true;
        for(float t=0;t<avisoOla;t+=Time.deltaTime)
        {
            DibujarZona(zona,new Color(.1f,.8f,1f,.3f+.6f*t/avisoOla));
            yield return null;
        }
        marca.enabled = false;
        var go = new GameObject("Ola de la piscina");
        var efecto = go.AddComponent<OlaPiscinaDiddy>();
        efecto.Iniciar(this,jugador,ola,new Vector2(transform.position.x+sentido*2f,suelo),
            sentido*rapidezOla,alturaOla,danio);
        olasActivas.Add(efecto);
        if(salpicadura!=null)audioEfectos.PlayOneShot(salpicadura);
        impulso?.GenerateImpulse(.035f);
        yield return new WaitForSeconds(.5f);
        if (ultimoClip) yield return Flotador();
        else { Pose("Mojado"); yield return new WaitForSeconds(.7f); }
    }
}
