using UnityEngine;

[RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class RecogibleCombate : MonoBehaviour
{
    public enum TipoRecompensa { Curacion, Cadencia }
    [SerializeField] private TipoRecompensa tipo;
    [SerializeField, Min(1)] private int puntosCuracion = 1;
    [SerializeField, Range(0.1f, 0.99f)] private float multiplicadorCadencia = 0.65f;
    [SerializeField, Min(0.1f)] private float duracionMejora = 8f;
    [SerializeField, Min(0.1f)] private float tiempoEnSuelo = 15f;
    [SerializeField, Min(0f)] private float demoraRecogida = 0.35f;
    [SerializeField] private Sprite[] cuadros;
    [SerializeField, Range(4f,20f)] private float fotogramasPorSegundo=10f;
    private static readonly Sprite[] figuras = new Sprite[2];
    private Health jugador;
    private Health companero;
    private RecompensasCombate director;
    private CircleCollider2D zona;
    private SpriteRenderer imagen;
    private Color colorBase;
    private float restante;
    private float demora;
    private bool consumido;
    private bool volando, reboto;
    private Vector2 impulso;
    private float piso, izquierda, derecha;
    private float reposoY;
    public bool EnVuelo => volando;
    public TipoRecompensa Tipo => tipo;
    public float SegundosRestantes => restante;

    private void Awake()
    {
        zona = GetComponent<CircleCollider2D>();
        zona.isTrigger = true;
        imagen = GetComponent<SpriteRenderer>();
        colorBase = imagen.color;
        if(cuadros!=null&&cuadros.Length>0){imagen.sprite=cuadros[0];colorBase=tipo==TipoRecompensa.Curacion?new Color(1,.3f,.3f):new Color(1,.7f,.15f);}
        else if (imagen.sprite == null) imagen.sprite = Figura(tipo);
        restante = Mathf.Max(1f, tiempoEnSuelo);
        demora = demoraRecogida;
    }

    public void Configurar(Health objetivo, RecompensasCombate propietario)
    {
        jugador = objetivo;
        companero = null;
        director = propietario;
    }

    public void Lanzar(Vector3 origen, float alturaSuelo, float minimoX, float maximoX)
    {
        piso = alturaSuelo; izquierda = minimoX; derecha = maximoX;
        origen.x = Mathf.Clamp(origen.x, izquierda, derecha);
        origen.y = Mathf.Max(origen.y, piso + 0.15f); origen.z = 0f;
        transform.position = origen;
        impulso = new Vector2(Random.Range(-1.5f, 1.5f), 4.2f);
        volando = true; reboto = false;
        FeedbackCombate.Emitir(this, colorBase, 6, 2.5f);
    }

    private void ActualizarVuelo()
    {
        if (!volando)
        {
            if (reboto) transform.position = new Vector3(transform.position.x,
                reposoY + Mathf.Sin(Time.time * 3.5f) * 0.06f, transform.position.z);
            return;
        }
        float dt = Time.deltaTime;
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x + impulso.x * dt, izquierda, derecha);
        p.y += impulso.y * dt - 6f * dt * dt;
        impulso.y -= 12f * dt;
        if (p.y <= piso)
        {
            p.y = piso;
            if (!reboto) { impulso.y = Mathf.Abs(impulso.y) * 0.25f; impulso.x *= 0.3f; reboto = true; }
            else { volando = false; reposoY = piso; }
        }
        transform.position = p;
    }

    private void Start()
    {
        if (jugador == null)
        {
            var objetivo = GameObject.FindGameObjectWithTag("Player");
            if (objetivo != null) jugador = objetivo.GetComponent<Health>();
        }
    }

    private void Update()
    {
        if (consumido || SesionJuego.EnPausa || Time.timeScale == 0f) return;
        if (director != null && director.Finalizado) return;
        ActualizarVuelo();
        // La pausa entre rondas permite recoger sin gastar la duración del objeto.
        if (director == null || !director.EnDescanso) restante -= Time.deltaTime;
        demora = Mathf.Max(0f, demora - Time.deltaTime);
        if (restante <= 0f) { Destroy(gameObject); return; }
        bool animado=cuadros!=null&&cuadros.Length>0;
        if(animado)imagen.sprite=cuadros[Mathf.FloorToInt(Time.time*fotogramasPorSegundo)%cuadros.Length];
        Color color = animado?Color.white:colorBase;
        if (restante < 3f) color.a *= 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 9f));
        imagen.color = color;
        if (demora > 0f) imagen.color = Color.Lerp(color, Color.white, 0.6f);
        if (demora > 0f) return;
        if (companero == null && ConfiguracionCooperativo.EsCooperativo)
            foreach (var salud in FindObjectsByType<Health>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (salud != jugador && salud.CompareTag("Player") && salud.gameObject.scene == gameObject.scene)
                { companero = salud; break; }
        float radio = zona.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        Vector2 centro = transform.TransformPoint(zona.offset);
        float distanciaJugador = Distancia(jugador, centro), distanciaCompanero = Distancia(companero, centro);
        // Quien toca la recompensa recibe el efecto; el otro puede intentarlo si no le sirve al primero.
        Health primero = distanciaJugador <= distanciaCompanero ? jugador : companero;
        Health segundo = primero == jugador ? companero : jugador;
        if (Mathf.Min(distanciaJugador, distanciaCompanero) <= radio * radio && IntentarRecogerPara(primero)) return;
        if (Mathf.Max(distanciaJugador, distanciaCompanero) <= radio * radio) IntentarRecogerPara(segundo);
    }

    private float Distancia(Health candidato, Vector2 centro)
    {
        if (candidato == null || !candidato.gameObject.activeInHierarchy || candidato.VidaActual <= 0) return float.PositiveInfinity;
        var colision = candidato.GetComponent<Collider2D>();
        return colision != null && colision.enabled ? (colision.ClosestPoint(centro) - centro).sqrMagnitude : float.PositiveInfinity;
    }

    public bool IntentarRecoger() => IntentarRecogerPara(jugador);

    private bool IntentarRecogerPara(Health recogedor)
    {
        if (consumido || demora > 0f || SesionJuego.EnPausa || Time.timeScale == 0f ||
            recogedor == null || !recogedor.gameObject.activeInHierarchy || !recogedor.CompareTag("Player") ||
            recogedor.gameObject.scene != gameObject.scene || recogedor.VidaActual <= 0 || (director != null && director.Finalizado)) return false;
        bool recogido;
        if (tipo == TipoRecompensa.Curacion) recogido = recogedor.Curar(puntosCuracion);
        else
        {
            var disparo = recogedor.GetComponent<PlayerShooting>();
            recogido = disparo != null && disparo.isActiveAndEnabled;
            if (recogido) disparo.MejorarCadenciaTemporal(multiplicadorCadencia, duracionMejora);
        }
        if (!recogido) return false;
        consumido = true;
        FeedbackCombate.Emitir(this, colorBase, 10, 3f);
        if (director != null) director.RegistrarRecogida(this, recogedor);
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }

    private void OnDestroy()
    {
        if (director != null) director.Retirar(this);
    }

    private static Sprite Figura(TipoRecompensa tipo)
    {
        int indice = (int)tipo;
        if (figuras[indice] != null) return figuras[indice];
        var textura = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixeles = new Color[256];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool visible = tipo == TipoRecompensa.Curacion
                    ? (x >= 6 && x <= 9 && y >= 2 && y <= 13) || (y >= 6 && y <= 9 && x >= 2 && x <= 13)
                    : (x >= 4 && x <= 7 && y >= 3 && y <= 12) || (x >= 9 && x <= 12 && y >= 3 && y <= 12);
                pixeles[y * 16 + x] = visible ? Color.white : Color.clear;
            }
        textura.SetPixels(pixeles);
        textura.Apply();
        return figuras[indice] = Sprite.Create(textura, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}

