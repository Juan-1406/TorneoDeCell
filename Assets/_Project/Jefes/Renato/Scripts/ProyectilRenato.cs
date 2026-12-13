using System.Collections.Generic;
using UnityEngine;

// El barrido permite colisionar con enemigos sin cambiar la matriz de capas del juego.
public sealed class ProyectilRenato : MonoBehaviour
{
    private static readonly Color Oro = new Color(1f, 0.7f, 0.12f);
    private static readonly Color RosadoParry = new Color(1f, 0.32f, 0.72f);
    private static readonly Color Devuelto = new Color(0.25f, 1f, 1f);
    private readonly List<RaycastHit2D> impactos = new List<RaycastHit2D>();
    private readonly List<Collider2D> vecinos = new List<Collider2D>();
    private readonly HashSet<Health> alcanzados = new HashSet<Health>();
    private SegundaFaseRenato origen;
    private SpriteRenderer imagen;
    private ContactFilter2D filtro;
    private Vector2 velocidad;
    private float vence, radio;
    private int danio, danioDevuelto, danioEnemigos;
    private bool devuelto, resuelto;
    private RecursosRenatoFinal recursos;
    private SpriteRenderer borde;
    private TrailRenderer estela;
    private EfectosRenatoFinal efectos;
    private float nacimiento, siguienteGota;
    private bool giganteNuevo;
    private RecursosNeon neon;
    private Bullet bala;
    private CircleCollider2D circulo;
    private Collider2D cuerpoMateo;
    private PlayerParry defensa;
    private Vector2 posicionAnteriorMateo, puntoContacto;
    private float gravedad, radioDanio;
    private float extensionNube;
    private bool contactoPendiente;
    private int fotograma = -1;
    private SegundaFaseRenato.Trayectoria patron;
    private LineRenderer marca;
    private Sprite[] dibujos, cell;
    private SpriteRenderer pasajero;
    private Vector2 avanceMedio;
    private float edad;
    private int rebotes;
    public int RebotesRealizados { get; private set; }
    public bool DireccionFijada => devuelto || patron != SegundaFaseRenato.Trayectoria.Guiado || edad >= origen.Guiado;

    internal void ConfigurarVuelo(SegundaFaseRenato.Trayectoria tipo, float caida, LineRenderer aviso, bool morado)
    {
        patron = tipo;
        gravedad = caida;
        avanceMedio = velocidad;
        rebotes = origen.RebotesGigante;
        marca = aviso;
        if (tipo == SegundaFaseRenato.Trayectoria.Nube)
        {
            dibujos = recursos.nube;
            transform.localScale *= 1.25f;
        }
        if (tipo == SegundaFaseRenato.Trayectoria.Superestornudo || tipo == SegundaFaseRenato.Trayectoria.Saltarin)
            dibujos = recursos.gota;
        if (tipo == SegundaFaseRenato.Trayectoria.Emergencia)
        {
            cell = morado ? recursos.cellMorado : recursos.cellRojo;
            pasajero = new GameObject("Cell expulsado entre mocos").AddComponent<SpriteRenderer>();
            pasajero.transform.SetParent(transform, false);
            pasajero.sharedMaterial = imagen.sharedMaterial;
            pasajero.sortingOrder = imagen.sortingOrder + 1;
            pasajero.sprite = cell[6];
            pasajero.transform.localScale = Vector3.one * (.65f / pasajero.sprite.bounds.size.x);
        }
        fotograma = -1;
        ActualizarDibujo();
    }

    private void OnDisable() { if (marca != null) Destroy(marca.gameObject); }
    private ContactFilter2D filtroJugador;
    private readonly List<RaycastHit2D> contactosJugador = new List<RaycastHit2D>(2);
    private float pausaImpactoHasta;
    internal void PausaPerfecta() => pausaImpactoHasta = Time.time + .045f;
    internal bool DevueltoAlJefe => devuelto;

    internal void ConfigurarGigante()
    {
        giganteNuevo = true;
        transform.localScale = Vector3.one * 1.8f;
        neon = RecursosNeon.Cargar();
        // La cabeza ocupa el extremo izquierdo del atlas. El cuerpo físico queda en el
        // origen nasal y el dibujo se desplaza en torno a él, incluso al darse vuelta.
        var original = imagen;
        imagen = new GameObject("Cabeza y cola del gigante").AddComponent<SpriteRenderer>();
        imagen.transform.SetParent(transform, false);
        imagen.sharedMaterial = original.sharedMaterial;
        imagen.sortingLayerID = original.sortingLayerID;
        imagen.sortingOrder = original.sortingOrder;
        imagen.sprite = original.sprite;
        original.forceRenderingOff = true;
        borde.transform.SetParent(imagen.transform, false);
        cuerpoMateo = origen.CuerpoMateo;
        defensa = cuerpoMateo.GetComponent<PlayerParry>();
        posicionAnteriorMateo = cuerpoMateo.bounds.center;
        filtroJugador.SetLayerMask(1 << cuerpoMateo.gameObject.layer);
        filtroJugador.useTriggers = true;
        ActualizarDibujo();
    }

    private void ActualizarDibujo()
    {
        // La nube flota con la base hacia abajo. Los demás mocos apuntan con la cabeza tangente al vuelo.
        float angulo = patron == SegundaFaseRenato.Trayectoria.Nube ?
            Mathf.Clamp(velocidad.y / Mathf.Max(.1f, velocidad.magnitude), -1f, 1f) * Mathf.Sign(velocidad.x) * 12f :
            Vector2.SignedAngle(Vector2.left, velocidad);
        transform.rotation = Quaternion.Euler(0, 0, angulo);
        var cuadros = dibujos ?? (giganteNuevo && neon != null ? neon.gigantes : recursos?.moco);
        if (cuadros == null || cuadros.Length == 0) return;
        int indice = Mathf.FloorToInt((Time.time - nacimiento) * 14f) % cuadros.Length;
        if (pasajero != null) pasajero.transform.rotation = Quaternion.Euler(0, 0, edad * 240f);
        if (indice == fotograma) return;
        fotograma = indice;
        imagen.sprite = borde.sprite = cuadros[indice];
        if (!giganteNuevo) return;
        var puntos = neon?.Silueta(imagen.sprite);
        Bounds silueta = imagen.sprite.bounds;
        if (puntos != null && puntos.Length > 0)
        {
            silueta = new Bounds(puntos[0], Vector3.zero);
            foreach (var punto in puntos) silueta.Encapsulate((Vector3)punto);
        }
        float mitadAlto = silueta.extents.y;
        bool nuevaGota = dibujos == recursos.gota;
        bool nube = dibujos == recursos.nube && dibujos != null;
        imagen.flipX = borde.flipX = nuevaGota;
        var cabeza = new Vector2(nube ? silueta.center.x : nuevaGota ? -silueta.max.x + mitadAlto : silueta.min.x + mitadAlto, silueta.center.y);
        imagen.transform.localPosition = -cabeza;
        float radioLocal = mitadAlto * origen.EscalaDanioGigante;
        if (circulo != null) { circulo.offset = Vector2.zero; circulo.radius = radioLocal; }
        radioDanio = radioLocal * Mathf.Abs(transform.lossyScale.x);
        extensionNube = nube ? Mathf.Max(0f, silueta.extents.x - mitadAlto) * Mathf.Abs(transform.lossyScale.x) : 0f;
    }

    internal void Configurar(SegundaFaseRenato jefe, Rigidbody2D rb, SpriteRenderer sprite,
        Vector2 direccion, float rapidez, int danioBase, int retorno, int aEnemigos, float radioExplosion)
    {
        origen = jefe;
        bala = GetComponent<Bullet>();
        circulo = GetComponent<CircleCollider2D>();
        radioDanio = .26f;
        imagen = sprite;
        rb.simulated = false;
        recursos = RecursosRenatoFinal.Cargar(); efectos = jefe.GetComponent<EfectosRenatoFinal>();
        nacimiento = Time.time;
        if (recursos != null && recursos.moco != null && recursos.moco.Length > 0) imagen.sprite = recursos.moco[0];
        imagen.color = Color.white;
        transform.localScale = Vector3.one * .65f;
        borde = new GameObject("Contorno de parry del moco").AddComponent<SpriteRenderer>();
        borde.transform.SetParent(transform, false); borde.transform.localScale = Vector3.one * 1.16f;
        borde.sharedMaterial = imagen.sharedMaterial; borde.sortingLayerID = imagen.sortingLayerID;
        borde.sortingOrder = imagen.sortingOrder - 1; borde.sprite = imagen.sprite;
        borde.color = GetComponent<Bullet>().EsReflejable ? RosadoParry : Oro;
        estela = new GameObject("Estela del moco de Renato").AddComponent<TrailRenderer>();
        estela.transform.SetParent(transform, false); estela.time = .12f; estela.minVertexDistance = .05f;
        estela.startWidth = .13f; estela.endWidth = 0f;
        estela.sharedMaterial = efectos != null ? efectos.MaterialParticulas : imagen.sharedMaterial;
        estela.startColor = borde.color * new Color(1,1,1,.45f); estela.endColor = Color.clear;
        estela.sortingOrder = imagen.sortingOrder - 2;
        filtro.SetLayerMask(LayerMask.GetMask("Player", "Enemy", "Ground"));
        filtro.useTriggers = true;
        velocidad = direccion.normalized * rapidez;
        danio = danioBase;
        danioDevuelto = retorno;
        danioEnemigos = aEnemigos;
        radio = radioExplosion;
        vence = Time.time + 12f;
    }

    internal void Devolver(Vector2 direccion)
    {
        if (devuelto || resuelto) return;
        devuelto = true;
        if (marca != null) Destroy(marca.gameObject);
        contactoPendiente = false;
        gravedad = 0f;
        if (giganteNuevo) direccion = origen.CentroVulnerable - (Vector2)transform.position;
        if (direccion.sqrMagnitude < 0.001f) direccion = -velocidad;
        velocidad = direccion.normalized * velocidad.magnitude * 1.45f;
        if (borde != null) borde.color = Devuelto;
        if (estela != null) estela.startColor = new Color(.25f, 1f, 1f, .6f);
        vence = Time.time + 12f;
        ActualizarDibujo();
        // El efecto de parry confirmado lo reproduce Mateo una sola vez.
    }

    private void FixedUpdate()
    {
        if (resuelto) return;
        if (Time.time >= vence || origen == null || !origen.CombateTransformado)
        {
            Retirar();
            return;
        }

        if (contactoPendiente || Time.time < pausaImpactoHasta) return;
        Vector2 salida = transform.position;
        if (origen.FueraDeArena(salida))
        {
            Retirar();
            return;
        }
        float dt = Time.fixedDeltaTime;
        Vector2 avance;
        if (!devuelto && patron == SegundaFaseRenato.Trayectoria.Pendulo)
        {
            float omega = 2f * Mathf.PI / origen.PeriodoPendulo;
            Vector2 lateral = Vector2.Perpendicular(avanceMedio.normalized) * origen.AmplitudPendulo;
            avance = avanceMedio * dt + lateral * (Mathf.Cos(omega*edad) - Mathf.Cos(omega*(edad+dt)));
            velocidad = avance / dt;
        }
        else
        {
            if (!devuelto && patron == SegundaFaseRenato.Trayectoria.Guiado && edad < origen.Guiado)
            {
                Vector2 hacia = ((Vector2)cuerpoMateo.bounds.center - salida);
                float maximo = origen.GiroGuiado * Mathf.Deg2Rad * Mathf.Min(dt, origen.Guiado-edad);
                if (hacia.magnitude > velocidad.magnitude * .5f)
                    velocidad = Vector3.RotateTowards(velocidad, hacia.normalized * velocidad.magnitude, maximo, 0f);
            }
            if (devuelto && giganteNuevo)
                velocidad = Vector3.RotateTowards(velocidad, (origen.CentroVulnerable - salida).normalized * velocidad.magnitude, 5f*dt, 0f);
            avance = velocidad * dt + Vector2.down * (.5f * gravedad * dt * dt);
        }
        edad += dt;
        velocidad.y -= gravedad * dt;
        ActualizarDibujo();
        bool tocaSuelo = ContactoSueloProyectil.Barrer(imagen, avance, out var suelo);
        float limite = tocaSuelo ? Mathf.Clamp01(suelo.distance / Mathf.Max(.0001f, avance.magnitude)) : 1f;
        if (giganteNuevo && !devuelto && BarrerMateo(salida, avance, limite)) return;

        Physics2D.CircleCast(salida, radioDanio, avance.normalized, filtro, impactos, avance.magnitude * limite);
        foreach (var impacto in impactos)
        {
            Health vida = impacto.collider.GetComponentInParent<Health>();
            if (vida == null || vida.VidaActual <= 0) continue;
            bool esJefe = vida == origen.Vida;
            bool jugador = vida.CompareTag("Player");
            if (esJefe && !devuelto || jugador && (devuelto || giganteNuevo)) continue;
            if (!esJefe && !jugador && (giganteNuevo || !vida.TryGetComponent<EnemigoMenor>(out _))) continue;
            transform.position = salida + avance.normalized * impacto.distance;
            Vector2 punto = impacto.collider.ClosestPoint(transform.position);
            if (jugador && vida.TryGetComponent(out PlayerParry parry) && parry.IntentarParryEn(bala, punto)) return;
            Explotar(punto, vida);
            return;
        }

        if (tocaSuelo)
        {
            if (!devuelto && patron == SegundaFaseRenato.Trayectoria.Saltarin && rebotes > 0 && suelo.normal.y > .65f && velocidad.y < 0f)
            {
                rebotes--;
                RebotesRealizados++;
                transform.position = salida + avance.normalized * suelo.distance + Vector2.up * .035f;
                velocidad = new Vector2(velocidad.x * .85f, Mathf.Max(2.5f, -velocidad.y * .73f));
                EfectoBaba.Huellas(suelo.point, 1.15f);
                return;
            }
            Explotar(suelo.point, null);
            return;
        }
        transform.position = salida + avance;
    }

    private bool BarrerMateo(Vector2 salida, Vector2 avance, float limite)
    {
        Vector2 centroActual = cuerpoMateo.bounds.center;
        Vector2 pasoMateo = centroActual - posicionAnteriorMateo;
        posicionAnteriorMateo = centroActual;
        Vector2 relativo = avance - pasoMateo;
        Vector2 desde = salida + pasoMateo;
        if (defensa.EscudoActivo && ContactoDefensa(desde, relativo, limite, out float tParry, out Vector2 contacto))
        {
            transform.position = salida + avance * tParry;
            puntoContacto = contacto;
            if (defensa.IntentarParryEn(bala, puntoContacto)) return true;
        }
        if (!ContactoMateo(desde, relativo, limite, radioDanio, out float t)) return false;
        transform.position = salida + avance * t;
        puntoContacto = cuerpoMateo.ClosestPoint(desde + relativo * t);
        // FixedUpdate puede anteceder a la lectura del clic del mismo fotograma.
        // Congela sólo este proyectil hasta que Mateo haya leído la entrada.
        contactoPendiente = true;
        return true;
    }

    private bool ContactoMateo(Vector2 desde, Vector2 paso, float limite, float radioConsulta, out float t)
    {
        t = 0f;
        if ((cuerpoMateo.ClosestPoint(desde) - desde).sqrMagnitude <= radioConsulta * radioConsulta) return true;
        float largo = paso.magnitude;
        if (largo < .0001f) return false;
        Physics2D.CircleCast(desde, radioConsulta, paso / largo, filtroJugador, contactosJugador, largo * limite);
        foreach (var hit in contactosJugador)
            if (hit.collider == cuerpoMateo) { t = hit.distance / largo; return true; }
        return false;
    }

    private bool ContactoDefensa(Vector2 desde, Vector2 paso, float limite, out float t, out Vector2 contacto)
    {
        float radio = radioDanio + origen.MargenDefensa;
        bool encontrado = ContactoMateo(desde, paso, limite, radio, out t);
        contacto = cuerpoMateo.ClosestPoint(desde + paso * t);
        // Los lóbulos laterales de la nube son visibles y se pueden devolver.
        // El daño sigue limitado al núcleo del proyectil.
        if (extensionNube <= 0f) return encontrado;
        Vector2 eje = transform.right;
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Vector2 lobulo = desde + eje * (lado * extensionNube);
            if (!ContactoMateo(lobulo, paso, encontrado ? t : limite, radio, out float entrada)) continue;
            encontrado = true;
            t = entrada;
            contacto = cuerpoMateo.ClosestPoint(lobulo + paso * t);
        }
        return encontrado;
    }

    private void LateUpdate()
    {
        if (resuelto || origen == null || !origen.CombateTransformado || SesionJuego.EnPausa || Time.timeScale == 0f) return;
        if (contactoPendiente)
        {
            contactoPendiente = false;
            if (!defensa.IntentarParryEn(bala, puntoContacto)) Explotar(puntoContacto, origen.VidaMateo);
            return;
        }
        if (giganteNuevo && !devuelto && defensa.EscudoActivo)
        {
            Vector2 centro = transform.position;
            if (ContactoDefensa(centro, Vector2.zero, 0f, out _, out puntoContacto) &&
                defensa.IntentarParryEn(bala, puntoContacto)) return;
        }
        if (Time.time >= siguienteGota) { efectos?.Gota(estela.transform.position); siguienteGota = Time.time + .12f; }
    }

    private void OnDrawGizmos()
    {
        if (!giganteNuevo || origen == null || !origen.VerContactos) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioDanio);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radioDanio + origen.MargenDefensa);
        if (contactoPendiente || devuelto)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(puntoContacto, .055f);
        }
    }

    private void Explotar(Vector2 punto, Health directo)
    {
        resuelto = true;
        if (cell != null) EfectoBaba.SoltarCell(punto, velocidad, origen.Cancha, cell);
        Residuo(punto,true);
        transform.position = punto;
        efectos?.Impactar(punto, false, devuelto ? .035f : .015f);
        if (directo != null)
        {
            alcanzados.Add(directo);
            if (directo == origen.Vida) origen.RecibirEnergiaDevuelta(danioDevuelto);
            else directo.RecibirDanio(directo.CompareTag("Player") ? danio : danioEnemigos);
        }

        if (radio > 0f && origen.CombateTransformado)
        {
            Physics2D.OverlapCircle(punto, radio, filtro, vecinos);
            foreach (Collider2D colision in vecinos)
            {
                Health vida = colision.GetComponentInParent<Health>();
                if (vida == null || vida == origen.Vida || !alcanzados.Add(vida)) continue;
                if (vida.TryGetComponent<EnemigoMenor>(out _)) vida.RecibirDanio(danioEnemigos);
                // Mateo solo recibe el contacto directo de un moco pequeño.
                // El daño de área al jugador pertenece al gigante previamente anunciado.
                if (!origen.CombateTransformado) break;
            }
        }
        Retirar();
    }

    private void Residuo(Vector2 punto,bool impacto) {
        var d=RecursosNeon.Cargar();if(d==null)return;
        var go=new GameObject("Residuo sin daño");go.transform.position=punto;
        var r=go.AddComponent<SpriteRenderer>();r.sharedMaterial=imagen.sharedMaterial;r.sortingOrder=imagen.sortingOrder;r.sortingLayerID=imagen.sortingLayerID;
        go.transform.localScale=Vector3.one*(giganteNuevo?2.4f:1f);
        var a=go.AddComponent<Animator>();a.runtimeAnimatorController=d.controladores[giganteNuevo?3:1];a.Play(impacto?"Impacto":"Disipacion",0,0);Destroy(go,.42f);
    }
    private void Retirar()
    {
        if (!resuelto)
        {
            if (cell != null && origen != null && origen.CombateTransformado)
                EfectoBaba.SoltarCell(transform.position, velocidad, origen.Cancha, cell);
            Residuo(transform.position,false);
        }
        resuelto = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
