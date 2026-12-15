using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// LevelManager conserva las vidas; este componente solo presenta y restaura al jugador.
[DisallowMultipleComponent, RequireComponent(typeof(Health))]
public sealed partial class ReaparicionMateo : MonoBehaviour
{
    [Header("Aparicion del nivel (opcional: usa la posicion de escena y su Ground)")]
    [SerializeField] private Transform puntoAparicion;
    [SerializeField] private Transform[] puntosSeguros;
    [SerializeField] private Collider2D sueloSeguro;
    [SerializeField, Tooltip("Opcional. Solo estas plataformas pueden retirarse si invaden el punto de reaparicion.")]
    private ParlanteFlotante[] plataformasRetirables;
    [SerializeField, Min(.02f)] private float margenBorde = .1f;
    [SerializeField, Min(0f)] private float invulnerabilidad = 1.5f;
    private Vector3 inicio;
    private Health vida;
    private DerrotaMateoRenato derrota;
    private GameObject velo;
    private SpriteRenderer destello;
    private float escalaPrevia;
    private bool enCurso;

    public void ConfigurarRetiradaPlataformas(ParlanteFlotante[] plataformas) => plataformasRetirables = plataformas;

    // New arenas in the same scene can move the checkpoint without resetting lives.
    public void ConfigurarPuntoSeguro(Transform punto, Collider2D superficie)
    {
        puntoAparicion = punto;
        sueloSeguro = superficie;
        puntosSeguros = null;
    }

    private void Awake()
    {
        inicio = transform.position;
        vida = GetComponent<Health>();
        derrota = GetComponent<DerrotaMateoRenato>();
        if (derrota == null) derrota = gameObject.AddComponent<DerrotaMateoRenato>();
    }

    public IEnumerator Ejecutar(float duracionDerrota)
    {
        if (gameObject.scene.name == "Level3_Diddy")
        {
            yield return EjecutarRegresoDiddy(duracionDerrota);
            yield break;
        }
        if (enCurso) yield break;
        enCurso = SesionJuego.EnReaparicion = true;
        escalaPrevia = Time.timeScale;
        Time.timeScale = 0f;
        var movimiento = GetComponent<PlayerMovement>();
        var disparo = GetComponent<PlayerShooting>();
        var parry = GetComponent<PlayerParry>();
        var cuerpo = GetComponent<Rigidbody2D>();
        bool moverAntes = movimiento != null && movimiento.enabled;
        bool bloqueoDisparoAntes = disparo != null && disparo.BloqueadoPorDialogo;
        bool parryAntes = parry != null && parry.enabled;
        bool simularAntes = cuerpo != null && cuerpo.simulated;
        if (movimiento != null) movimiento.enabled = false;
        if (disparo != null) disparo.BloqueadoPorDialogo = true;
        if (parry != null) parry.enabled = false;
        if (cuerpo != null) { cuerpo.linearVelocity = Vector2.zero; cuerpo.simulated = false; }
        vida.Invulnerable = true;
        var parpadeo = GetComponent<ParpadeoDanio>();
        if (parpadeo != null) parpadeo.StopAllCoroutines();

        // La arena usa tiempo escalado; la derrota y el fundido usan tiempo real.
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, duracionDerrota));
        Vector3 preferida = puntoAparicion != null ? puntoAparicion.position : inicio;
        bool reservar = plataformasRetirables != null && plataformasRetirables.Length > 0;
        if (!IntentarBuscarPosicionSegura(preferida, out Vector3 posicion, !reservar, reservar))
        {
            // No reintentar para siempre con la misma geometria y el reloj congelado.
            SesionJuego.EnReaparicion = enCurso = false;
            Time.timeScale = escalaPrevia;
            Debug.LogError("No hay una superficie valida para reaparecer. Revisa el suelo y los puntos seguros del nivel.", this);
            yield break;
        }
        if (reservar)
        {
            Bounds zona = CajaJugador();
            zona.center += posicion - transform.position;
            zona.Expand(.2f);
            foreach (var plataforma in plataformasRetirables)
                if (plataforma != null && plataforma.gameObject.scene == gameObject.scene)
                    plataforma.RetirarParaReaparicion(zona);
            Physics2D.SyncTransforms();
        }
        velo = new GameObject("Fundido de reaparicion", typeof(RectTransform), typeof(Canvas));
        var canvas = velo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
        var imagen = new GameObject("Oscuro", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        imagen.transform.SetParent(velo.transform, false);
        imagen.rectTransform.anchorMin = Vector2.zero; imagen.rectTransform.anchorMax = Vector2.one;
        imagen.rectTransform.offsetMin = imagen.rectTransform.offsetMax = Vector2.zero;
        imagen.raycastTarget = false;
        yield return Fundir(imagen, 0f, 1f, .4f);

        derrota.Restaurar();
        Physics2D.SyncTransforms();
        transform.position = posicion;
        if (cuerpo != null)
        {
            cuerpo.position = transform.position;
            cuerpo.linearVelocity = Vector2.zero; cuerpo.angularVelocity = 0f;
        }
        vida.RestaurarVida(vida.VidaMaxima);
        vida.Invulnerable = true;
        CrearDestello();
        yield return Fundir(imagen, 1f, 0f, .35f);
        velo.SetActive(false); Destroy(velo); velo = null;
        if (movimiento != null) { movimiento.RestaurarTrasReaparicion(); movimiento.enabled = moverAntes; }
        if (disparo != null) disparo.BloqueadoPorDialogo = bloqueoDisparoAntes;
        if (parry != null) { parry.enabled = parryAntes; parry.IgnorarClicDeMenu(); }
        if (cuerpo != null) cuerpo.simulated = simularAntes;
        Physics2D.SyncTransforms();
        vida.Invulnerable = false;
        vida.DarInvulnerabilidad(invulnerabilidad);
        SesionJuego.SoltarEntradaDeMenu = true;
        SesionJuego.EnReaparicion = enCurso = false;
        Time.timeScale = escalaPrevia;
        // El destello termina con el combate ya reanudado.
        for (float t = 0; t < .3f; t += Time.deltaTime)
        {
            if (destello == null) yield break;
            destello.color = new Color(.15f, .7f, 1f, .65f * (1f - t / .3f));
            destello.transform.localScale += Vector3.one * Time.deltaTime * 2f;
            yield return null;
        }
        if (destello != null) Destroy(destello.gameObject);
    }

    private IEnumerator Fundir(Image imagen, float desde, float hasta, float segundos)
    {
        for (float t = 0; t < segundos; t += Time.unscaledDeltaTime)
        {
            imagen.color = new Color(.015f, .02f, .04f, Mathf.Lerp(desde, hasta, t / segundos));
            yield return null;
        }
        imagen.color = new Color(.015f, .02f, .04f, hasta);
    }

    public bool ValidarAparicionInicial()
    {
        if (!IntentarBuscarPosicionSegura(puntoAparicion != null ? puntoAparicion.position : inicio, out Vector3 posicion))
        {
            if (TryGetComponent(out Rigidbody2D rb)) rb.simulated = false;
            Debug.LogError("El nivel necesita un punto de aparicion y un suelo seguro validos.", this);
            return false;
        }
        Colocar(posicion);
        return true;
    }

    private void Colocar(Vector3 posicion)
    {
        transform.position = posicion;
        if (TryGetComponent(out Rigidbody2D rb))
        {
            rb.position = posicion;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
        Physics2D.SyncTransforms();
    }

    private Bounds CajaJugador()
    {
        // bounds de un collider sin simulacion no es una referencia fiable para el spawn.
        if (TryGetComponent(out BoxCollider2D caja))
        {
            var a = transform.TransformPoint(caja.offset - caja.size * .5f);
            var b = transform.TransformPoint(caja.offset + caja.size * .5f);
            return new Bounds((a + b) * .5f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 0));
        }
        return GetComponent<Collider2D>().bounds;
    }

    private bool SueloValido(Collider2D col) => col != null && col.enabled && col.gameObject.activeInHierarchy &&
        col.gameObject.scene == gameObject.scene && !col.isTrigger && !col.usedByEffector &&
        col.gameObject.layer == LayerMask.NameToLayer("Ground") &&
        (col.attachedRigidbody == null || col.attachedRigidbody.bodyType == RigidbodyType2D.Static);

    private Collider2D ResolverSuelo()
    {
        if (SueloValido(sueloSeguro)) return sueloSeguro;
        foreach (var col in GetSuelo()) if (col.name == "Ground") return col;
        return null;
    }

    private Collider2D[] GetSuelo() => System.Array.FindAll(
        FindObjectsByType<Collider2D>(FindObjectsSortMode.None), SueloValido);

    private bool Proyectar(Vector3 solicitado, Bounds caja, Bounds arena, out Vector3 posicion, bool validarEnemigos = true,
        bool ignorarRetirables = false)
    {
        posicion = default;
        Vector3 offset = caja.center - transform.position;
        float x = solicitado.x + offset.x;
        if (!float.IsFinite(x) || x - caja.extents.x < arena.min.x + margenBorde ||
            x + caja.extents.x > arena.max.x - margenBorde) return false;
        // Se busca apoyo estatico con el ancho completo del personaje, nunca en un parlante movil.
        var superficies = GetSuelo();
        float techo = arena.max.y, fondo = arena.min.y;
        foreach (var col in superficies) { techo = Mathf.Max(techo, col.bounds.max.y); fondo = Mathf.Min(fondo, col.bounds.min.y); }
        techo += caja.size.y + margenBorde;
        float alcance = techo - fondo + caja.size.y;
        RaycastHit2D apoyo = default;
        foreach (var hit in Physics2D.RaycastAll(new Vector2(x, techo), Vector2.down, alcance, LayerMask.GetMask("Ground")))
            if (SueloValido(hit.collider) && hit.normal.y > .7f && (apoyo.collider == null || hit.point.y > apoyo.point.y)) apoyo = hit;
        if (apoyo.collider == null) return false;
        for (int lado = -1; lado <= 1; lado += 2)
        {
            bool apoyado = false;
            foreach (var hit in Physics2D.RaycastAll(new Vector2(x + lado * caja.extents.x, techo), Vector2.down, alcance, LayerMask.GetMask("Ground")))
                if (SueloValido(hit.collider) && hit.normal.y > .7f && Mathf.Abs(hit.point.y - apoyo.point.y) < .025f)
                { apoyado = true; break; }
            if (!apoyado) return false;
        }
        posicion = new Vector3(solicitado.x, apoyo.point.y + caja.extents.y - offset.y + .04f, inicio.z);
        Vector2 centro = posicion + offset;
        foreach (var otro in Physics2D.OverlapBoxAll(centro, (Vector2)caja.size * .999f, 0))
            if (otro.gameObject.scene == gameObject.scene && !otro.isTrigger && !otro.transform.IsChildOf(transform) &&
                // La referencia define el recinto, no exige que sus ocupantes temporales esten lejos.
                (validarEnemigos || otro.GetComponentInParent<Health>() == null &&
                    (otro.attachedRigidbody == null || otro.attachedRigidbody.bodyType == RigidbodyType2D.Static)) &&
                !(ignorarRetirables && EsRetirable(otro)) &&
                !Physics2D.GetIgnoreLayerCollision(gameObject.layer, otro.gameObject.layer)) return false;
        return true;
    }

    private bool EsRetirable(Collider2D col)
    {
        var plataforma = col.GetComponentInParent<ParlanteFlotante>();
        return plataforma != null && plataformasRetirables != null && System.Array.IndexOf(plataformasRetirables, plataforma) >= 0;
    }

    public bool IntentarBuscarPosicionSegura(Vector3 preferida, out Vector3 posicion, bool alejarAmenazas = false,
        bool ignorarRetirables = false)
    {
        posicion = default;
        if (GetComponent<Collider2D>() == null) return false;
        Physics2D.SyncTransforms();
        var terreno = ResolverSuelo();
        if (terreno == null) return false;
        Bounds arena = terreno.bounds, caja = CajaJugador();
        // La posicion original de ESTA escena es la referencia; la camara no define el area jugable.
        bool referenciaValida = Proyectar(inicio, caja, arena, out Vector3 referencia, false);
        if (!referenciaValida && puntosSeguros != null)
            foreach (var punto in puntosSeguros)
                if (punto != null && Proyectar(punto.position, caja, arena, out referencia, false)) { referenciaValida = true; break; }
        if (!referenciaValida)
            referenciaValida = Proyectar(new Vector3(arena.center.x - (caja.center.x - transform.position.x), inicio.y, inicio.z), caja, arena, out referencia, false);
        if (!referenciaValida) return false;
        Vector2 offset = caja.center - transform.position;
        Vector2 centroReferencia = (Vector2)referencia + offset;
        // Recorta los extremos contra los muros actuales. Padre Pasta los mueve al cambiar de fase.
        float izquierda = arena.min.x, derecha = arena.max.x;
        foreach (int lado in new[] { -1, 1 })
            foreach (var hit in Physics2D.RaycastAll(centroReferencia, Vector2.right * lado, arena.size.x, LayerMask.GetMask("Ground")))
                if (SueloValido(hit.collider) && Mathf.Abs(hit.normal.x) > .7f)
                {
                    if (lado < 0) izquierda = Mathf.Max(izquierda, hit.point.x);
                    else derecha = Mathf.Min(derecha, hit.point.x);
                }
        arena.SetMinMax(new Vector3(izquierda, arena.min.y, arena.min.z), new Vector3(derecha, arena.max.y, arena.max.z));
        if (!alejarAmenazas && Proyectar(preferida, caja, arena, out posicion, true, ignorarRetirables)) return true;
        if (!alejarAmenazas && puntosSeguros != null)
            foreach (var punto in puntosSeguros)
                if (punto != null && Proyectar(punto.position, caja, arena, out posicion, true, ignorarRetirables)) return true;
        if (!alejarAmenazas && Proyectar(referencia, caja, arena, out posicion, true, ignorarRetirables)) return true;
        var amenazas = FindObjectsByType<Health>(FindObjectsSortMode.None);
        var balas = FindObjectsByType<Bullet>(FindObjectsSortMode.None);
        float mejor = float.NegativeInfinity;
        int marcados = puntosSeguros != null ? puntosSeguros.Length : 0;
        for (int i = -2; i <= marcados + 24; i++)
        {
            Vector3 candidato = i == -2 ? preferida : i == -1 ? referencia : i < marcados && puntosSeguros[i] != null
                ? puntosSeguros[i].position : new Vector3(Mathf.Lerp(izquierda + caja.extents.x + margenBorde,
                    derecha - caja.extents.x - margenBorde, Mathf.Clamp01((i - marcados) / 24f)) - offset.x, inicio.y, inicio.z);
            if (!Proyectar(candidato, caja, arena, out candidato, true, ignorarRetirables)) continue;
            float distancia = arena.size.x;
            foreach (var otro in amenazas)
                if (otro != vida && otro.gameObject.scene == gameObject.scene && otro.VidaActual > 0)
                    distancia = Mathf.Min(distancia, Vector2.Distance(candidato, otro.transform.position));
            foreach (var bala in balas)
                if (bala.gameObject.scene == gameObject.scene) distancia = Mathf.Min(distancia, Vector2.Distance(candidato, bala.transform.position));
            float puntaje = distancia - Mathf.Abs(candidato.x - preferida.x) * .05f;
            if (puntaje > mejor) { mejor = puntaje; posicion = candidato; }
        }
        return !float.IsNegativeInfinity(mejor);
    }

    private void CrearDestello()
    {
        var original = GetComponent<SpriteRenderer>();
        destello = new GameObject("Destello azul de Mateo").AddComponent<SpriteRenderer>();
        destello.transform.SetParent(transform, false);
        var caja = GetComponent<BoxCollider2D>();
        destello.transform.position = caja != null ? transform.TransformPoint(caja.offset) : transform.position;
        destello.transform.localScale = Vector3.one * 1.8f;
        destello.sprite = FeedbackCombate.Aro;
        destello.sharedMaterial = original.sharedMaterial;
        destello.sortingLayerID = original.sortingLayerID; destello.sortingOrder = original.sortingOrder + 5;
        destello.color = new Color(.15f, .7f, 1f, .85f);
    }

    private void OnDisable()
    {
        CancelarRegresoDiddy();
        if (plataformasRetirables != null)
            foreach (var plataforma in plataformasRetirables)
                if (plataforma != null) plataforma.RestaurarTrasReaparicion();
        if (velo != null) Destroy(velo);
        if (destello != null) Destroy(destello.gameObject);
        if (!enCurso) return;
        Time.timeScale = escalaPrevia;
        SesionJuego.EnReaparicion = enCurso = false;
    }
}
