using UnityEngine;
using System.Collections.Generic;

public class Bullet : MonoBehaviour
{
    [SerializeField] private float velocidad = 15f;
    [SerializeField] private float tiempoVida = 3f;
    [SerializeField] private int danio = 10;

    [Header("Visual")]
    [SerializeField] private float orientacionSpriteGrados;

    [Header("Al ser reflejada (parry)")]
    [SerializeField] private int danioReflejado = 25;
    [SerializeField] private float multiplicadorVelocidad = 1.5f;
    [SerializeField] private Color colorReflejada = Color.cyan;
    [SerializeField] private Sprite spriteReflejado;

    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private float expira;
    private ProyectilRenato proyectilRenato;
    private bool notaMusical;
    private VisualProyectilNeon neon;
    private bool usaBarridoNeon;
    private bool terminado;
    internal event System.Action<bool> Finalizo;
    internal event System.Action<Bullet, bool> ParryConfirmado;
    internal void NotificarParry(bool perfecto) => ParryConfirmado?.Invoke(this, perfecto);
    internal VueloMocoEspecial Especial { get; set; }
    private Collider2D terreno;
    internal bool EsProyectilRenato => proyectilRenato != null;
    internal float SegundosRestantes => Mathf.Max(0f, expira - Time.time);
    private static readonly HashSet<Bullet> activas = new HashSet<Bullet>();
    public static IEnumerable<Bullet> Activas => activas;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarRegistro() => activas.Clear();
    private void OnEnable() => activas.Add(this);
    private void OnDisable() => activas.Remove(this);
    public bool AmenazaA(Vector2 posicion)
    {
        if (gameObject.layer != LayerMask.NameToLayer("PlayerBullet") || rb == null) return false;
        Vector2 delta = posicion - rb.position;
        float rapidez = rb.linearVelocity.magnitude;
        if (rapidez < 0.1f || delta.sqrMagnitude > 25f) return false;
        float adelante = Vector2.Dot(delta, rb.linearVelocity / rapidez);
        return adelante > 0f && adelante < rapidez * 0.5f &&
            Mathf.Abs(delta.x * rb.linearVelocity.y - delta.y * rb.linearVelocity.x) / rapidez < 0.8f;
    }
    // Permite que un jefe marque qué proyectiles se pueden devolver con parry (por ejemplo, solo los rosados).
    internal bool PermiteParry { get; set; } = true;
    public bool EsReflejable => isActiveAndEnabled && PermiteParry && gameObject.layer == LayerMask.NameToLayer("EnemyBullet");

    // Conserva el arte animado del proyectil en lugar del flash heredado del prefab.
    internal void ConservarSpriteAlReflejar() => spriteReflejado = null;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        usaBarridoNeon = gameObject.scene.name == "Level1_Renato";
        if (usaBarridoNeon) terreno = GameObject.Find("Ground")?.GetComponent<Collider2D>();
    }

    public void Disparar(Vector2 direccion)
    {
        rb.linearVelocity = direccion.normalized * velocidad;
        Orientar(direccion);
        if (!notaMusical) neon=VisualProyectilNeon.Instalar(this, gameObject.layer==LayerMask.NameToLayer("PlayerBullet")?0:2);
        expira = Time.time + Mathf.Max(gameObject.scene.name=="Level1_Renato"?10f:.1f, tiempoVida);
    }

    internal void DispararNota(Sprite nota, Vector2 direccion, float rapidez, int impacto, float duracion)
    {
        notaMusical = true;
        sprite.sprite = nota;
        velocidad = rapidez;
        danio = impacto;
        tiempoVida = duracion;
        Disparar(direccion);
    }

    private void FixedUpdate(){
        if (terminado || neon == null || !usaBarridoNeon || proyectilRenato != null) return;
        Especial?.PrepararPaso();
        if (ContactoSueloProyectil.Barrer(neon.Imagen, rb.linearVelocity * Time.fixedDeltaTime, out var hit))
        {
            if (Especial != null && Especial.Contacto(hit)) return;
            neon.FijarContacto(hit.point);
            Terminar(true);
        }
    }

    private void Update()
    {
        if (expira > 0f && Time.time >= expira) Terminar(false);
        if(terreno!=null && proyectilRenato==null){var b=terreno.bounds;Vector2 p=transform.position;if(p.x<b.min.x-3 || p.x>b.max.x+3 || p.y<b.max.y-3 || p.y>b.max.y+18)Terminar(false);}
    }

    public void Reflejar()
    {
        Reflejar(Vector2.zero);
    }

    internal void Reflejar(Vector2 direccionJugador)
    {
        if (!EsReflejable || terminado) return;
        if (Especial != null) { Especial.enabled = false; Especial = null; }
        neon?.Reflejar();
        if (proyectilRenato != null)
        {
            proyectilRenato.Devolver(direccionJugador);
            gameObject.layer = LayerMask.NameToLayer("PlayerBullet");
            gameObject.tag = "Untagged";
            return;
        }
        expira = Time.time + Mathf.Max(gameObject.scene.name=="Level1_Renato"?10f:.1f, tiempoVida);
        Vector2 direccion = -rb.linearVelocity;

        GameObject jefe = GameObject.FindGameObjectWithTag("Boss");
        Collider2D colisionJefe = jefe != null ? jefe.GetComponent<Collider2D>() : null;
        if (colisionJefe != null && colisionJefe.enabled)
        {
            direccion = colisionJefe.bounds.center - transform.position;
        }
        else
        {
            float distanciaMenor = float.PositiveInfinity;
            foreach (EnemigoMenor enemigo in FindObjectsByType<EnemigoMenor>(FindObjectsSortMode.None))
            {
                if (enemigo.gameObject.scene != gameObject.scene || enemigo.Vida == null || enemigo.Vida.VidaActual <= 0) continue;
                float distancia = (enemigo.transform.position - transform.position).sqrMagnitude;
                if (distancia >= distanciaMenor) continue;
                distanciaMenor = distancia;
                direccion = enemigo.transform.position - transform.position;
            }
        }

        float rapidez = rb.linearVelocity.magnitude * multiplicadorVelocidad;
        rb.linearVelocity = direccion.normalized * rapidez;

        danio = danioReflejado;
        gameObject.layer = LayerMask.NameToLayer("PlayerBullet");
        gameObject.tag = "Untagged";
        if (spriteReflejado != null)
        {
            sprite.sprite = spriteReflejado;
            orientacionSpriteGrados = 0f;
        }
        sprite.color = colorReflejada;
        Orientar(direccion);
    }

    private void Orientar(Vector2 direccion)
    {
        if (notaMusical || direccion.sqrMagnitude < 0.001f) return;
        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angulo - orientacionSpriteGrados);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (proyectilRenato != null || terminado) return;
        int capaEnemiga = LayerMask.NameToLayer("EnemyBullet");
        int capaJugador = LayerMask.NameToLayer("PlayerBullet");
        if (gameObject.layer == capaEnemiga &&
            other.TryGetComponent(out PlayerParry parry) && parry.IntentarParry(this))
        {
            return;
        }

        if (other.TryGetComponent(out Health vida))
        {
            if (gameObject.layer == capaEnemiga && other.gameObject.layer != LayerMask.NameToLayer("Player")) return;
            if (gameObject.layer == capaJugador && other.gameObject.layer == LayerMask.NameToLayer("Player")) return;
            bool recibioDanio;
            if (gameObject.layer == capaJugador &&
                other.TryGetComponent(out PadrePasta padrePasta) && padrePasta.isActiveAndEnabled)
                recibioDanio = padrePasta.RecibirDisparo(danio);
            else if (gameObject.layer == capaJugador &&
                other.TryGetComponent(out PresentacionRenato renato) && renato.isActiveAndEnabled &&
                other.TryGetComponent(out BossController jefe) && jefe.isActiveAndEnabled)
                recibioDanio = jefe.RecibirDisparoRenato(danio);
            else
                recibioDanio = vida.RecibirDanio(danio);
            if (recibioDanio && gameObject.layer == capaJugador)
                BancoAudioTorneo.Reproducir(BancoAudioTorneo.GolpeJefe, .22f);
            if (recibioDanio || usaBarridoNeon && neon != null && vida.EsInvulnerable) Terminar(true);
            return;
        }

        if ((!usaBarridoNeon || neon == null) && !other.usedByEffector &&
            other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            Terminar(true);
        }
    }

    internal void Terminar(bool impacto) {
        if(terminado)return;terminado=true;
        if (impacto && proyectilRenato != null)
            BancoAudioTorneo.Reproducir(BancoAudioTorneo.MocoImpacto, .35f);
        Finalizo?.Invoke(impacto);
        foreach(var c in GetComponents<Collider2D>())c.enabled=false;
        if(rb!=null){rb.linearVelocity=Vector2.zero;rb.simulated=false;}
        neon?.Terminar(impacto);gameObject.SetActive(false);Destroy(gameObject);
    }
    internal void DispararMoco(Vector2 direccion)
    {
        if (gameObject.scene.name != "Level1_Renato") { Disparar(direccion); return; }
        rb.linearVelocity = direccion.normalized * velocidad;
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.MocoLanzamiento, .32f);
        VisualMoco();
        expira = Time.time + Mathf.Max(10f, tiempoVida);
    }

    internal void VisualMoco()
    {
        neon = VisualProyectilNeon.Instalar(this, 1);
        if (neon == null) return;
        orientacionSpriteGrados = 0f;
        Orientar(rb.linearVelocity);
    }

    internal void DispararEnergia(SegundaFaseRenato origen, Vector2 direccion, float rapidez,
        int danioDevuelto, int danioEnemigos, float radio)
    {
        proyectilRenato = gameObject.AddComponent<ProyectilRenato>();
        proyectilRenato.Configurar(origen, rb, sprite, direccion, rapidez, danio, danioDevuelto, danioEnemigos, radio);
    }
}
