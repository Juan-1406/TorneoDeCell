using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static partial class ProbarPadrePredicador
{
    private const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] claves = { "jefe_derrotado_1", "padre_pasta_fase_1_superada", "record_nivel_Level2_PadrePasta" };
    private static bool[] existian; private static int[] valores;
    public static void Run()
    {
        PrepararPadrePredicadorJugable.Preparar();
        RunConRecursosDelProyecto();
    }

    public static void RunConRecursosDelProyecto()
    {
        existian = claves.Select(PlayerPrefs.HasKey).ToArray(); valores = claves.Select(c => PlayerPrefs.GetInt(c)).ToArray();
        Application.logMessageReceived += RestaurarAnteError;
        Ejecutar("Logs/PadrePredicador", Recorrido);
    }
    private static void RestaurarAnteError(string a, string b, LogType tipo) { if (tipo == LogType.Exception) RestaurarPreferencias(); }
    private static void RestaurarPreferencias()
    {
        if (existian == null) return;
        for (int i = 0; i < claves.Length; i++) { if (existian[i]) PlayerPrefs.SetInt(claves[i], valores[i]); else PlayerPrefs.DeleteKey(claves[i]); }
        PlayerPrefs.Save(); Application.logMessageReceived -= RestaurarAnteError;
    }
    private static T Leer<T>(object o, string n)
    {
        var propiedad = o.GetType().GetProperty(n, F);
        return (T)(propiedad != null ? propiedad.GetValue(o) : o.GetType().GetField(n, F).GetValue(o));
    }
    private static void Poner(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
    private static object Llamar(object o, string n, params object[] args) => o.GetType().GetMethod(n, F).Invoke(o, args);
    private static Bullet[] Notas() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None);
    private static void Detener(PadrePasta padre)
    { padre.StopAllCoroutines(); Llamar(padre, "LimpiarAtaques"); Poner(padre, "cambiandoApoyos", false); Poner(padre, "fraseEnCurso", false); MantenerTeclas(); }
    private static void Colocar(GameObject jugador, float x, float pies)
    {
        var rb = jugador.GetComponent<Rigidbody2D>(); var c = jugador.GetComponent<Collider2D>();
        rb.position = new Vector2(x, pies - (c.bounds.min.y - rb.position.y)); rb.linearVelocity = Vector2.zero; Physics2D.SyncTransforms();
    }
    private static IEnumerator Esperar(Func<bool> condicion, string nombre, float segundos = 7)
    {
        float limite = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        if (!condicion()) yield return Capturar("Fallo", 1280, 720);
        Check(condicion(), nombre);
    }
    private static IEnumerator Recorrido()
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta"); SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>(); var vida = padre.GetComponent<Health>();
        var jugador = GameObject.FindGameObjectWithTag("Player"); var salud = jugador.GetComponent<Health>();
        var rb = jugador.GetComponent<Rigidbody2D>(); var caja = jugador.GetComponent<Collider2D>(); var movimiento = jugador.GetComponent<PlayerMovement>();
        salud.Invulnerable = true; Colocar(jugador, -9, -4.13f); Detener(padre);
        yield return new WaitForSeconds(7.8f);
        var arte = Resources.Load<RecursosPadrePredicador>("PadrePredicador");
        Check(arte != null && arte.poses.Length == 4 && arte.retrato != null && arte.atardecer != null, "Se cargan traje cómico, cuatro poses, retrato y atardecer de producción");
        Check(!Leer<bool>(padre, "habilitarContratiempo"), "El prototipo antiguo al 50% permanece desactivado");
        vida.RestaurarVida(375); yield return new WaitForSeconds(.1f);
        Check(!padre.SegundaFaseActiva && !padre.EnTransicion, "La mitad de la primera barra no activa la procesión");
        int muertes = 0; vida.OnMuerte += () => muertes++;
        var tirador = jugador.GetComponent<PlayerShooting>();
        tirador.MejorarCadenciaTemporal(.6f, 6f);
        salud.Invulnerable = false; yield return Tecla(Key.Space);
        Check(Leer<bool>(movimiento, "HaciendoDash"), "Se alcanza la transición durante un dash real");
        float mejoraAntes = tirador.SegundosMejora;
        vida.RestaurarVida(1); vida.RecibirDanio(1);
        Check(padre.EnTransicion && vida.VidaActual == 0 && muertes == 0 && GameObject.Find("Resultados del combate") == null,
            "Agotar la primera barra inicia la transición sin publicar muerte ni victoria");
        Check(!movimiento.enabled && !rb.simulated && salud.Invulnerable && !padre.GetComponent<Collider2D>().enabled,
            "La transición protege y conserva a Mateo mientras retira el daño del jefe");
        yield return new WaitForSeconds(.85f); yield return Capturar("Transicion-inicio", 1280, 720);
        var montaje = Object.FindFirstObjectByType<PresentacionPadrePredicador>();
        float avance = Leer<float>(montaje, "Avance"); Vector3 posicion = padre.transform.position;
        var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar();
        yield return new WaitForSecondsRealtime(.25f);
        Check(avance == Leer<float>(montaje, "Avance") && padre.transform.position == posicion && vida.VidaActual == 0,
            "La pausa congela páginas, entrada de góndola, traje y progreso de transición");
        yield return Capturar("Transicion-pausada", 1280, 720); pausa.Reanudar();
        yield return new WaitForSeconds(1.9f); yield return Capturar("Transicion-revelacion", 1280, 720);
        yield return ValidarTarjeta("Transicion-ultrapanoramica", 2560, 1080);
        yield return ValidarTarjeta("Transicion-vertical", 1080, 2340);
        yield return Esperar(() => padre.SegundaFaseActiva && !padre.EnTransicion, "Se presenta Padre Predicador después de derrotar la primera fase");
        Detener(padre); yield return null;
        Check(vida.VidaActual == 600 && vida.VidaMaxima == 600 && muertes == 0 && movimiento.enabled && rb.simulated,
            "Comienza una segunda barra independiente y se devuelve el control sin consumir vidas");
        Check(!salud.Invulnerable && !Leer<bool>(movimiento, "HaciendoDash"), "Terminar un dash para la transición no deja invulnerabilidad permanente");
        Check(tirador.SegundosMejora > mejoraAntes - .3f, "La transición conserva la mejora de disparo y suspende su duración");
        Check(arte.poses.Contains(padre.GetComponent<SpriteRenderer>().sprite), "El jefe viste el traje nuevo y conserva sus poses cómicas");
        Check(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == "PADRE PREDICADOR") &&
            Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == "FASE 2"), "El HUD identifica al predicador y su segunda fase");
        Check(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(s => s.name == "Playa chilena y muelle" && s.sprite == arte.atardecer),
            "El atardecer sustituye el fondo sin duplicar el escenario");
        yield return Capturar("Fase2-HUD", 1280, 720);
        yield return Capturar("Fase2-ultrapanoramica", 2560, 1080);
        yield return Capturar("Fase2-vertical", 1080, 2340);

        var plataformas = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p => p.name).ToArray();
        var cabina = montaje.GetComponentsInChildren<SpriteRenderer>().Single(s => s.name == "Púlpito ambulante con dos cables");
        Check(cabina.bounds.min.y > .45f && padre.GetComponent<Collider2D>().bounds.max.y < 4.1f,
            "La góndola elevada y el cuerpo del predicador quedan fuera del pasillo de apoyos y debajo del HUD");
        Check(cabina.sortingOrder < jugador.GetComponent<SpriteRenderer>().sortingOrder,
            "Mateo se dibuja delante de la góndola al saltar por su recorrido");
        Check(plataformas.All(p => Leer<bool>(p, "EnRutaProcesion")), "Los tres apoyos cambian al repertorio exclusivo de la procesión");
        foreach (var p in plataformas)
        {
            Colocar(jugador, p.transform.position.x, p.GetComponent<Collider2D>().bounds.max.y + .02f);
            yield return new WaitForSeconds(.15f);
            float relativo = rb.position.x - p.transform.position.x, errorX = 0, errorY = 0;
            Vector3 min = p.transform.position, max = min; bool apoyo = true;
            bool despejado = true;
            for (float t = 0; t < 4f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                min = Vector3.Min(min, p.transform.position); max = Vector3.Max(max, p.transform.position);
                errorX = Mathf.Max(errorX, Mathf.Abs(rb.position.x - p.transform.position.x - relativo));
                errorY = Mathf.Max(errorY, Mathf.Abs(caja.bounds.min.y - p.GetComponent<Collider2D>().bounds.max.y));
                apoyo &= Leer<bool>(movimiento, "EnSueloVisual");
                despejado &= caja.bounds.max.y + .15f < cabina.bounds.min.y;
            }
            Check(max.x - min.x > .25f && max.y - min.y > .25f, "La ruta cambia en ambos ejes: " + p.name);
            Check(apoyo && errorX < .09f && errorY < .09f, "Mateo viaja sin deslizamientos ni pérdida de apoyo: " + p.name + "; error=" + errorX + "," + errorY);
            Check(despejado, "La cabeza del pasajero queda debajo de la góndola durante toda la ruta: " + p.name);
            if (p == plataformas[1])
            {
                Vector3[] congeladas = plataformas.Select(q => q.transform.position).ToArray(); Vector2 mateoAntes = rb.position;
                pausa.Pausar(); yield return new WaitForSecondsRealtime(.2f);
                Check(plataformas.Select((q, i) => q.transform.position == congeladas[i]).All(v => v) && rb.position == mateoAntes,
                    "La pausa congela los tres recorridos y el transporte del pasajero");
                pausa.Reanudar(); yield return new WaitForSeconds(.05f);
            }
            yield return Tecla(Key.W); yield return new WaitForSeconds(.12f); yield return Tecla(Key.W);
            Check(Leer<int>(movimiento, "saltosAereosRestantes") == 0, "Se conserva un salto aéreo desde la ruta móvil: " + p.name);
            Colocar(jugador, -9, -4.13f); yield return new WaitForSeconds(.2f);
        }
        yield return ProbarRetirada(plataformas[0], plataformas, jugador, true);
        yield return ProbarRetirada(plataformas[1], plataformas, jugador, false);
        yield return ProbarRetirada(plataformas[2], plataformas, jugador, false);

        // Se contrasta el aviso con la velocidad real después de mover al jugador.
        Colocar(jugador, -8, -4.13f); yield return new WaitForSeconds(.15f);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "AmenPredicador"));
        yield return new WaitForSeconds(.3f);
        var lineas = padre.transform.Find("Ataques de Padre Pasta/Aviso del amén fijado").GetComponentsInChildren<LineRenderer>();
        Vector2[] direcciones = lineas.Select(l => ((Vector2)(l.GetPosition(1) - l.GetPosition(0))).normalized).ToArray();
        Colocar(jugador, -4.4f, -4.13f);
        yield return Esperar(() => Notas().Length == 3, "El amén dispara tres notas después de su aviso propio");
        Check(Notas().Count(n => n.EsReflejable) == 1 && Notas().All(n => direcciones.Any(d => Vector2.Dot(d, n.GetComponent<Rigidbody2D>().linearVelocity.normalized) > .9999f)),
            "Solo el centro rosado admite parry y las tres trayectorias respetan el aviso fijado");
        Detener(padre); yield return null;

        // La cortina permite atravesar una abertura real sin exigir parry.
        salud.RestaurarVida(salud.VidaMaxima); Colocar(jugador, -8, -4.13f); yield return new WaitForSeconds(.2f);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "DescargaPredicador", true, .95f));
        yield return new WaitForSeconds(.2f);
        var cortina = padre.transform.Find("Ataques de Padre Pasta/Aviso de cortina con abertura").GetComponentsInChildren<LineRenderer>();
        Vector2 eje = ((Vector2)caja.bounds.center - (Vector2)Leer<Transform>(padre, "bocaMicrofono").position).normalized;
        Vector2[] anunciadas = cortina.Select(l => ((Vector2)(l.GetPosition(1) - l.GetPosition(0))).normalized).ToArray();
        yield return Esperar(() => Notas().Length == 4, "La segunda fase añade una cortina de cuatro trayectorias");
        Check(Notas().Count(n => n.EsReflejable) == 1 && Notas().All(n => anunciadas.Any(d => Vector2.Dot(d, n.GetComponent<Rigidbody2D>().linearVelocity.normalized) > .9999f)) &&
            Notas().All(n => Vector2.Angle(eje, n.GetComponent<Rigidbody2D>().linearVelocity) > 13.5f),
            "La cortina respeta sus avisos y deja el eje central sin proyectiles");
        yield return Esperar(() => Notas().Length == 0, "La cortina termina sin balas residuales");
        Check(salud.VidaActual == salud.VidaMaxima, "La abertura de la cortina protege a Mateo vulnerable sin dash ni parry");
        Detener(padre); yield return null;

        Colocar(jugador, -8, -4.13f); yield return new WaitForSeconds(.15f);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "PredicaDoble"));
        yield return new WaitForSeconds(.2f);
        var primerAviso = padre.transform.Find("Ataques de Padre Pasta/Aviso del amén fijado");
        Vector2 primerEje = ((Vector2)caja.bounds.center - (Vector2)Leer<Transform>(padre, "bocaMicrofono").position).normalized;
        Colocar(jugador, -3.5f, -4.13f);
        yield return Esperar(() => Notas().Length == 3, "Sale el primer abanico de la prédica doble");
        float primerDisparo = Time.time;
        yield return Esperar(() => padre.transform.Find("Ataques de Padre Pasta/Aviso del amén fijado") != null &&
            padre.transform.Find("Ataques de Padre Pasta/Aviso del amén fijado") != primerAviso, "El segundo abanico recibe un aviso independiente");
        var segundoAviso = padre.transform.Find("Ataques de Padre Pasta/Aviso del amén fijado");
        Vector2 segundoEje = ((Vector2)caja.bounds.center - (Vector2)Leer<Transform>(padre, "bocaMicrofono").position).normalized;
        Vector2[] segundas = segundoAviso.GetComponentsInChildren<LineRenderer>().Select(l => ((Vector2)(l.GetPosition(1) - l.GetPosition(0))).normalized).ToArray();
        var primeras = Notas(); Colocar(jugador, -7, -4.13f);
        yield return Esperar(() => Notas().Any(n => !primeras.Contains(n)), "La prédica doble dispara su segundo abanico");
        Check(Vector2.Angle(primerEje, segundoEje) > 5 && Notas().Where(n => !primeras.Contains(n)).All(n => segundas.Any(d => Vector2.Dot(d, n.GetComponent<Rigidbody2D>().linearVelocity.normalized) > .9999f)),
            "El segundo aviso apunta a la nueva posición y sus notas no persiguen al jugador");
        Check(Time.time - primerDisparo > .6f, "Los dos abanicos respetan la recarga de parry de 0,6 segundos");
        Detener(padre); yield return null;

        // Solución vulnerable de abanico + eco: moverse, agacharse y saltar en tiempos diferentes.
        salud.RestaurarVida(salud.VidaMaxima); Colocar(jugador, -8, -4.13f); yield return new WaitForSeconds(.2f);
        padre.StartCoroutine(Combinacion());
        IEnumerator Combinacion() { yield return (IEnumerator)Llamar(padre, "AmenPredicador"); yield return (IEnumerator)Llamar(padre, "EcoPredicador", Leer<int>(padre, "devoluciones"), false); }
        yield return new WaitForSeconds(.1f); MantenerTeclas(Key.D); yield return new WaitForSeconds(.28f); MantenerTeclas(Key.S);
        yield return Esperar(() => Notas().Any(n => n.GetComponent<SpriteRenderer>().sprite == Leer<Sprite>(padre, "notaNaranja")), "El eco anuncia una segunda fuente naranja");
        var onda = Notas().First(n => n.GetComponent<SpriteRenderer>().sprite == Leer<Sprite>(padre, "notaNaranja"));
        yield return Esperar(() => onda != null && Mathf.Abs(onda.transform.position.x - rb.position.x) < 3.2f, "La onda se acerca a distancia de salto");
        yield return Tecla(Key.W); yield return Esperar(() => !Notas().Any(), "Termina la combinación sin solapar órdenes de salto y agacharse");
        Check(salud.VidaActual == salud.VidaMaxima, "La combinación se esquiva con movimiento, postura y salto, sin dash ni parry");
        yield return Capturar("Combinacion-esquivada", 1280, 720); Detener(padre); yield return null;

        Colocar(jugador, -8.5f, -4.13f); yield return new WaitForSeconds(.75f);
        int version = Leer<int>(padre, "devoluciones");
        padre.StartCoroutine((IEnumerator)Llamar(padre, "EcoPredicador", version, false));
        yield return new WaitForSeconds(.3f);
        MantenerTeclas(Key.Q);
        yield return Esperar(() => Leer<bool>(jugador.GetComponent<PlayerParry>(), "EscudoActivo"), "La entrada Q activa el escudo antes del contacto físico", .5f);
        var rosada = (Bullet)Llamar(padre, "Lanzar", Leer<Sprite>(padre, "notaRosada"), (Vector2)caja.bounds.center + Vector2.right * .65f, Vector2.left, 6f, 1, 2f);
        yield return Esperar(() => Leer<int>(padre, "devoluciones") > version, "El contacto físico con parry devuelve una nota propia del predicador");
        MantenerTeclas();
        yield return new WaitForSeconds(.15f);
        Check(Leer<bool>(padre, "Expuesto") && padre.GetComponent<SpriteRenderer>().sprite == arte.gestos[3] &&
            !Notas().Any(n => n.GetComponent<SpriteRenderer>().sprite == Leer<Sprite>(padre, "notaNaranja")),
            "El parry cancela el eco pendiente y muestra la pose del libro al revés");
        yield return Capturar("Parry-libro-al-reves", 1280, 720); Detener(padre); yield return null;

        Poner(padre, "expuestoHasta", -1f);
        salud.RestaurarVida(salud.VidaMaxima);
        var refugio = plataformas[0];
        Colocar(jugador, refugio.transform.position.x, refugio.GetComponent<Collider2D>().bounds.max.y + .02f);
        yield return new WaitForSeconds(.18f);
        Vector3 salidaRefugio = refugio.transform.position;
        padre.StartCoroutine((IEnumerator)Llamar(padre, "PuenteDeSonido"));
        yield return Esperar(() => Leer<bool>(refugio, "RefugioMarcado"), "El puente marca el parlante que Mateo está usando");
        yield return Esperar(() => Notas().Length == 3, "El puente dispara la onda y las dos columnas en la misma descarga");
        Check(Notas().Count(n => n.EsReflejable) == 1, "La columna rosada conserva su oportunidad de parry");
        yield return Capturar("Puente-de-sonido", 1280, 720);
        yield return Esperar(() => !Notas().Any(), "La descarga del puente despeja el muelle");
        Check(salud.VidaActual == salud.VidaMaxima && Leer<ParlanteFlotante>(movimiento, "PlataformaActual") == refugio &&
            Vector3.Distance(salidaRefugio, refugio.transform.position) > .2f,
            "Mateo esquiva toda la descarga a bordo del refugio móvil sin invulnerabilidad");
        Detener(padre); yield return null;

        salud.Invulnerable = true; Colocar(jugador, -8.8f, -4.13f); vida.RestaurarVida(350);
        Poner(padre, "frasesPredicador", 0); Poner(padre, "ultimoPatronPredicador", -1);
        Poner(padre, "puentePresentado", false); vida.RestaurarVida(600);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "CombatePredicador"));
        padre.StartCoroutine((IEnumerator)Llamar(padre, "RelevoPlataformas"));
        float hastaDirector = Time.time + 36f; float minJefe = padre.transform.position.x, maxJefe = minJefe;
        int maxAusentes = 0; bool vioRetirada = false, vioReentrada = false;
        bool preparoConNotasEnVuelo = false;
        var ataques = padre.transform.Find("Ataques de Padre Pasta");
        int capaEnemiga = LayerMask.NameToLayer("EnemyBullet");
        var patrones = new System.Collections.Generic.HashSet<string>();
        Time.timeScale = 2.5f; // Solo selección y coordinación; las rutas físicas se probaron a velocidad normal.
        while (Time.time < hastaDirector)
        {
            minJefe = Mathf.Min(minJefe, padre.transform.position.x); maxJefe = Mathf.Max(maxJefe, padre.transform.position.x);
            maxAusentes = Mathf.Max(maxAusentes, plataformas.Count(p => !p.GetComponent<Collider2D>().enabled));
            vioRetirada |= plataformas.Any(p => Leer<bool>(p, "AvisandoRetirada"));
            vioReentrada |= plataformas.Any(p => Leer<bool>(p, "EntrandoProcesion"));
            if (!preparoConNotasEnVuelo && ataques.GetComponentInChildren<AvisoDisparoPadrePasta>() != null)
                preparoConNotasEnVuelo = Notas().Any(n => n.gameObject.layer == capaEnemiga);
            patrones.Add(Leer<string>(padre, "PatronPredicadorActual"));
            yield return null;
        }
        Time.timeScale = 1;
        Check(maxJefe - minJefe > 5 && Leer<int>(padre, "FrasesPredicador") > 4,
            "El director real viaja entre estaciones y completa varias frases (recorrido " + (maxJefe - minJefe).ToString("F1") + "; frases " + Leer<int>(padre, "FrasesPredicador") + ")");
        Check(patrones.Contains("PredicaDoble") && patrones.Contains("Cortina") && patrones.Contains("EcosEscalera"),
            "Con la segunda barra llena ya aparecen los tres patrones exclusivos, sin esperar a perder el 30% de vida");
        Check(patrones.Contains("CoroDelMuelle") && patrones.Contains("LlamadaYRespuesta"),
            "El director incorpora el coro vertical y la respuesta después del eco");
        Check(patrones.Contains("PuenteDeSonido") && preparoConNotasEnVuelo,
            "El director presenta el puente y encadena avisos mientras la tanda anterior sigue en vuelo");
        Check(maxAusentes <= 1 && vioRetirada && vioReentrada && Leer<int>(padre, "MaximoAmenazas") <= 3,
            "El director coordina retiradas y regresos de un solo apoyo con hasta tres trayectorias separadas");
        yield return Capturar("Procesion-en-combate", 1280, 720); Detener(padre); yield return null;

        // La reserva conserva la etapa y su vida, sin repetir el cambio de traje.
        vida.RestaurarVida(317); SesionJuego.VidasExtra = 2; salud.RestaurarVida(salud.VidaMaxima); salud.RecibirDanio(999);
        yield return null;
        Check(Object.FindFirstObjectByType<PresentacionPadrePredicador>() == null && Notas().Length == 0,
            "La derrota retira góndola, avisos, eco y proyectiles de la segunda fase");
        yield return Esperar(() => padre == null, "La reserva recarga la escena"); yield return null; yield return null;
        padre = Object.FindFirstObjectByType<PadrePasta>(); vida = padre.GetComponent<Health>();
        jugador = GameObject.FindGameObjectWithTag("Player"); salud = jugador.GetComponent<Health>();
        Check(padre.SegundaFaseActiva && !padre.EnTransicion && vida.VidaActual == 317 && vida.VidaMaxima == 600 &&
            GameObject.Find("Transición Padre Predicador") == null, "La reserva restaura la fase 2 y sus 317 puntos sin repetir la cinemática");
        Check(GameObject.Find("MuroDer").GetComponent<Collider2D>().bounds.min.x > 9.9f,
            "La reserva conserva abierto el antiguo sector del jefe");
        Detener(padre); SesionJuego.VidasExtra = 1; salud.RestaurarVida(salud.VidaMaxima); salud.RecibirDanio(999);
        yield return Esperar(() => Time.timeScale == 0, "Se muestra derrota definitiva durante la segunda fase");
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.GetComponentInChildren<TMP_Text>()?.text == "Revancha").onClick.Invoke();
        yield return null; yield return null;
        padre = Object.FindFirstObjectByType<PadrePasta>(); vida = padre.GetComponent<Health>();
        Check(!padre.SegundaFaseActiva && vida.VidaActual == 750 && SesionJuego.VidasExtra == SesionJuego.VidasIniciales,
            "Revancha reinicia ambas fases desde la barra original de 750 puntos");
        Check(GameObject.Find("MuroDer").GetComponent<Collider2D>().bounds.min.x < 5.2f,
            "Revancha restaura el límite original durante la primera fase");
        jugador = GameObject.FindGameObjectWithTag("Player"); jugador.GetComponent<Health>().Invulnerable = true;
        vida.RecibirDanio(750);
        yield return Esperar(() => padre.SegundaFaseActiva && !padre.EnTransicion, "La revancha presenta una sola transición al volver a vencer la primera barra");
        Detener(padre); vida.RestaurarVida(1);
        Colocar(jugador, padre.transform.position.x - 5.9f, -4.13f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState());
        yield return null; yield return null;
        var raton = new MouseState { position = Camera.main.WorldToScreenPoint(padre.GetComponent<Collider2D>().bounds.center) }.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(Mouse.current, raton);
        int muertesFinales = 0; vida.OnMuerte += () => muertesFinales++;
        yield return Esperar(() => vida.VidaActual == 0, "Los disparos normales de Mateo derrotan al predicador sin exigir parry", 4f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState()); yield return null;
        Check(Leer<bool>(padre, "FinalizandoPredicador") && padre.EnTransicion && muertesFinales == 0 &&
            !jugador.GetComponent<PlayerMovement>().enabled && jugador.GetComponent<Health>().Invulnerable && Notas().Length == 0,
            "La barra agotada inicia un cierre seguro, sin disparos ni resultados prematuros");
        yield return Capturar("Desenlace-1-versiculo", 1280, 720);
        var pausaFinal = Object.FindFirstObjectByType<PauseManager>(); pausaFinal.Pausar();
        var poseFinal = padre.GetComponent<SpriteRenderer>().sprite;
        yield return new WaitForSecondsRealtime(.25f);
        Check(padre.GetComponent<SpriteRenderer>().sprite == poseFinal && muertesFinales == 0 && Time.timeScale == 0,
            "La pausa congela también el cierre cómico y su confirmación de victoria"); pausaFinal.Reanudar();
        yield return new WaitForSeconds(1.35f);
        Check(Leer<bool>(padre, "mateoAsentadoFinal") && !jugador.GetComponent<Rigidbody2D>().simulated &&
            jugador.GetComponent<SpriteRenderer>().sprite == arte.reposoMateoCierre,
            "Mateo aterriza físicamente y baja el arma durante el cierre, sin quedar suspendido");
        yield return Capturar("Desenlace-2-microfono", 2560, 1080, ValidarCierre);
        yield return Capturar("Desenlace-vertical", 1080, 2340, ValidarCierre);
        yield return new WaitForSeconds(1.3f);
        yield return Capturar("Desenlace-3-fin", 1280, 720, ValidarCierre);
        yield return Esperar(() => GameObject.Find("Resultados del combate") != null, "El cierre entrega el control a la pantalla de victoria", 5f);
        Check(muertesFinales == 1 && !jugador.GetComponent<PlayerMovement>().enabled && !jugador.GetComponent<Rigidbody2D>().simulated,
            "La victoria se publica una sola vez y conserva bloqueados los controles del combate");
        Check(GameObject.Find("Resultados del combate") != null && Object.FindFirstObjectByType<PresentacionPadrePredicador>() == null && Notas().Length == 0,
            "Solo vencer la segunda barra muestra resultados y limpia todo el combate");
        yield return Capturar("Victoria-dos-fases", 1280, 720);
        RestaurarPreferencias();
        Check(claves.Select((c, i) => PlayerPrefs.HasKey(c) == existian[i] && PlayerPrefs.GetInt(c) == valores[i]).All(v => v),
            "La prueba restaura los logros y récords originales del usuario");
    }

    private static void ValidarCierre()
    {
        var placa = GameObject.Find("Cierre del sermón").GetComponent<RectTransform>();
        bool dentro = placa.GetComponentsInChildren<TMP_Text>().All(t => { t.ForceMeshUpdate(); return !t.isTextOverflowing; });
        Check(dentro && !placa.GetComponentInParent<CanvasGroup>().blocksRaycasts,
            "El cierre conserva sus textos completos y permite usar la pausa en esta resolución");
        var controles = GameObject.Find("Controles de combate").GetComponent<RectTransform>();
        Vector3[] borde = new Vector3[4], margen = new Vector3[4]; placa.GetWorldCorners(borde); controles.GetWorldCorners(margen);
        Check(borde[0].y > margen[1].y, "La tarjeta del cierre deja libres los controles, también en vertical");
    }

    private static IEnumerator ValidarTarjeta(string nombre, int ancho, int alto)
    {
        yield return Capturar(nombre, ancho, alto, Comprobar);
        void Comprobar()
        {
        var tarjeta = GameObject.Find("Tarjeta de segunda fase").GetComponent<RectTransform>();
        var textos = tarjeta.GetComponentsInChildren<TMP_Text>();
        bool dentro = true;
        foreach (var texto in textos)
        {
            texto.ForceMeshUpdate();
            var esquinas = new Vector3[4]; texto.rectTransform.GetWorldCorners(esquinas);
            dentro &= esquinas.All(e => tarjeta.rect.Contains(tarjeta.InverseTransformPoint(e))) && !texto.isTextOverflowing;
        }
        Check(dentro && textos.Any(t => t.text == "PADRE PREDICADOR"), "La tarjeta conserva la jerarquía y todos los textos dentro del marco a " + ancho + "x" + alto);
        Check(!tarjeta.GetComponentInParent<CanvasGroup>().blocksRaycasts, "La presentación no captura entradas ni el foco de pausa");
        }
    }

    private static IEnumerator ProbarRetirada(ParlanteFlotante p, ParlanteFlotante[] todas, GameObject jugador, bool pasajero)
    {
        var rb = jugador.GetComponent<Rigidbody2D>(); var caja = jugador.GetComponent<Collider2D>();
        if (pasajero) Colocar(jugador, p.transform.position.x, p.GetComponent<Collider2D>().bounds.max.y + .02f);
        else Colocar(jugador, -9, -4.13f);
        yield return new WaitForSeconds(.15f);
        bool terminada = false;
        p.StartCoroutine(Retirada());
        IEnumerator Retirada() { yield return (IEnumerator)Llamar(p, "RetirarseProcesion", (Action<bool>)(_ => { })); terminada = true; }
        yield return new WaitForSeconds(.6f);
        Check(Leer<bool>(p, "AvisandoRetirada") && p.GetComponent<Collider2D>().enabled, "El apoyo avisa antes de retirar la superficie: " + p.name);
        Check(p.GetComponentsInChildren<LineRenderer>().Any(l => l.enabled && l.name == "Chevron de retirada" && l.startColor.r > .9f),
            "La retirada combina una forma de aviso con luz ámbar, manteniendo aún la superficie sólida");
        yield return Esperar(() => Leer<bool>(p, "AusenteProcesion"), "Desaparece un solo apoyo: " + p.name);
        Check(!p.GetComponent<Collider2D>().enabled && todas.Count(q => Leer<bool>(q, "Disponible")) == 2, "Permanecen dos apoyos sólidos durante la retirada");
        yield return new WaitForSeconds(.9f);
        if (pasajero) Check(caja.bounds.min.y < -4f, "Mateo cae al muelle sin ser arrastrado fuera del escenario");
        yield return Esperar(() => Leer<bool>(p, "EntrandoProcesion"), "El apoyo vuelve a entrar como silueta sin colisión");
        Check(!p.GetComponent<Collider2D>().enabled, "La reentrada es intangible hasta alcanzar su destino");
        yield return null;
        Check(p.GetComponentsInChildren<LineRenderer>().Any(l => l.enabled && l.name.StartsWith("Silueta intangible")),
            "El regreso intangible presenta un contorno discontinuo distinto del apoyo sólido");
        if (pasajero)
        {
            Vector2 destino = (Vector2)Llamar(p, "PuntoRuta"); float gravedad = rb.gravityScale;
            Colocar(jugador, destino.x, destino.y - .2f); rb.gravityScale = 0;
            Vector2 antes = rb.position; yield return new WaitForSeconds(1.25f);
            Check(!p.GetComponent<Collider2D>().enabled && Vector2.Distance(antes, rb.position) < .05f,
                "La plataforma espera a que Mateo deje su volumen antes de solidificar, sin empujarlo");
            Colocar(jugador, destino.x < -2 ? 3.9f : -9f, -4.13f); rb.gravityScale = gravedad;
        }
        yield return Esperar(() => terminada, "La reentrada recupera superficie y recorrido: " + p.name);
        Check(p.GetComponent<Collider2D>().enabled && todas.Count(q => Leer<bool>(q, "Disponible")) == 3, "Regresan los tres apoyos sin duplicarlos");
    }

    public static void Rutas()
    {
        PrepararPadrePredicadorJugable.Preparar();
        Ejecutar("Logs/PadrePredicadorRutas", RutasEnMovimiento);
    }

    public static void Arena()
    {
        PrepararPadrePredicadorJugable.Preparar();
        Ejecutar("Logs/PadrePredicadorArena", ArenaAmpliada);
    }

    private static IEnumerator ArenaAmpliada()
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta"); SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>(); Detener(padre);
        var jugador = GameObject.FindGameObjectWithTag("Player"); var salud = jugador.GetComponent<Health>();
        var cuerpo = jugador.GetComponent<Collider2D>(); var rb = jugador.GetComponent<Rigidbody2D>();
        var pared = GameObject.Find("MuroDer").GetComponent<Collider2D>();
        var tarima = GameObject.Find("Escenario de madera").GetComponent<Collider2D>();
        salud.Invulnerable = true;
        yield return new WaitForSeconds(7.8f);
        Colocar(jugador, 3.8f, -4.13f); MantenerTeclas(Key.D); yield return new WaitForSeconds(.65f); MantenerTeclas();
        Check(pared.bounds.min.x < 5.2f && cuerpo.bounds.max.x <= 5.15f, "La primera fase conserva la pared y su área original");
        padre.GetComponent<Health>().RecibirDanio(750);
        Check(pared.bounds.min.x < 5.2f, "La pared no cambia antes de terminar la transición");
        yield return Esperar(() => padre.SegundaFaseActiva && !padre.EnTransicion, "La transición abre la arena ampliada");
        Detener(padre); yield return null;
        Check(pared.bounds.min.x > 9.9f && Leer<Vector2>(padre, "limitesMuelle").y > 9.7f,
            "La pared y los límites de ataques alcanzan el borde real del muelle");
        Check(!tarima.enabled, "La fase 2 retira la cara vertical que atascaba al jugador");
        tarima = GameObject.Find("Acceso continuo a la tarima").GetComponent<Collider2D>();

        var movimiento = jugador.GetComponent<PlayerMovement>(); float ultimoSalto = Leer<float>(movimiento, "InstanteSalto");
        Colocar(jugador, 1, -4.13f); MantenerTeclas(Key.D);
        float limitePaso = Time.time + 3;
        while (rb.position.x < 7.8f && Time.time < limitePaso) yield return null;
        MantenerTeclas(); yield return new WaitForSeconds(.3f);
        Check(rb.position.x > 7 && Mathf.Abs(cuerpo.bounds.min.y - tarima.bounds.max.y) < .07f,
            "Mateo sube caminando desde el muelle hasta la tarima sin quedar pegado");
        Check(Leer<float>(movimiento, "InstanteSalto") == ultimoSalto, "El acceso a la tarima no exige ni activa un salto");
        yield return Capturar("Mateo-en-antiguo-escenario", 1280, 720);
        yield return CapturarDetalleAcceso();

        MantenerTeclas(Key.A); limitePaso = Time.time + 3;
        while (rb.position.x > .1f && Time.time < limitePaso) yield return null;
        MantenerTeclas(); yield return new WaitForSeconds(.3f);
        Check(rb.position.x < 2 && Mathf.Abs(cuerpo.bounds.min.y + 4.15f) < .07f,
            "Mateo vuelve caminando desde la tarima al muelle sin saltar ni atascarse; x=" + rb.position.x + "; pies=" + cuerpo.bounds.min.y);
        Colocar(jugador, 1, -4.13f); MantenerTeclas(Key.D, Key.S); yield return new WaitForSeconds(2.6f);
        MantenerTeclas(); yield return new WaitForSeconds(.2f);
        Check(rb.position.x > 7 && Leer<float>(movimiento, "InstanteSalto") == ultimoSalto,
            "Se puede recorrer la pendiente agachado sin saltos automáticos");

        Colocar(jugador, -.5f, -4.13f); yield return new WaitForSeconds(.15f);
        MantenerTeclas(Key.D, Key.Space); yield return new WaitForSeconds(.18f); MantenerTeclas(); yield return new WaitForSeconds(.12f);
        Check(rb.position.x > 1.8f, "El dash iniciado antes de la pendiente entra sin tratarla como una pared");
        yield return new WaitForSeconds(1f);

        // El dash debe atravesar la unión incluso cuando comienza sobre la pendiente.
        Colocar(jugador, 1, -4.13f); MantenerTeclas(Key.D); yield return new WaitForSeconds(.44f);
        MantenerTeclas(Key.D, Key.Space); yield return new WaitForSeconds(.19f); MantenerTeclas(); yield return new WaitForSeconds(.3f);
        Check(rb.position.x > 5.5f, "El dash desde el suelo cruza la unión de la pendiente y la tarima");
        Colocar(jugador, 8.8f, tarima.bounds.max.y + .02f); yield return new WaitForSeconds(.4f);
        yield return Tecla(Key.D); MantenerTeclas(Key.D, Key.Space); yield return new WaitForSeconds(.25f); MantenerTeclas();
        Check(rb.position.x > 9.1f && cuerpo.bounds.max.x <= 10.01f, "La nueva pared y el límite de dash evitan salir por el borde derecho");

        Colocar(jugador, 8.2f, tarima.bounds.max.y + .02f); yield return new WaitForSeconds(.3f);
        salud.Invulnerable = false; salud.RestaurarVida(salud.VidaMaxima);
        Poner(padre, "estacionAnterior", 1);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "EcoPredicador", Leer<int>(padre, "devoluciones"), false));
        yield return Esperar(() => Notas().Any(n => n.transform.position.x > 5.2f), "El eco naranja cruza el escalón y entra en la nueva zona");
        yield return Esperar(() => salud.VidaActual < salud.VidaMaxima, "La tarima ampliada recibe daño real y no permite ignorar los ecos");
        Detener(padre); salud.Invulnerable = true; yield return null;

        padre.StartCoroutine((IEnumerator)Llamar(padre, "AmenPredicador")); yield return new WaitForSeconds(.2f);
        var aviso = padre.transform.Find("Ataques de Padre Pasta/Aviso del amén fijado");
        Check(padre.GetComponent<SpriteRenderer>().flipX && aviso.GetComponentsInChildren<LineRenderer>().All(l => l.GetPosition(0).x > padre.transform.position.x),
            "El jefe gira y anuncia sus notas desde el micrófono hacia Mateo situado a su derecha");
        yield return Capturar("Ataque-hacia-tarima", 1280, 720); Detener(padre);

        var apoyo = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p => p.name).Last();
        float maximo = apoyo.transform.position.x;
        for (float t = 0; t < 9; t += Time.fixedDeltaTime)
        { yield return new WaitForFixedUpdate(); maximo = Mathf.Max(maximo, apoyo.GetComponent<Collider2D>().bounds.max.x); }
        Check(maximo > 6.5f, "El parlante derecho recorre parte del antiguo sector reservado al jefe");
    }
    private static IEnumerator CapturarDetalleAcceso()
    {
        var camara = Camera.main; Vector3 posicion = camara.transform.position; float altura = camara.orthographicSize;
        var lienzos = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        bool[] habilitados = lienzos.Select(c => c.enabled).ToArray();
        try
        {
            yield return Capturar("Detalle-rampa", 1400, 400, () =>
            {
                camara.transform.position = new Vector3(3f, -3.95f, posicion.z); camara.orthographicSize = .7f;
                foreach (var lienzo in lienzos) lienzo.enabled = false;
            });
        }
        finally
        {
            camara.transform.position = posicion; camara.orthographicSize = altura;
            for (int i = 0; i < lienzos.Length; i++) if (lienzos[i] != null) lienzos[i].enabled = habilitados[i];
        }
    }
    private static IEnumerator RutasEnMovimiento()
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta"); SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        Llamar(padre, "RestaurarProcesion", 600); Detener(padre);
        var jugador = GameObject.FindGameObjectWithTag("Player"); jugador.GetComponent<Health>().Invulnerable = true;
        var apoyos = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p => p.name).ToArray();
        Colocar(jugador, -8.5f, -4.13f); yield return new WaitForSeconds(1.5f);
        for (int vuelta = 0; vuelta < 2; vuelta++)
        {
            Colocar(jugador, apoyos[0].transform.position.x, -4.13f); yield return new WaitForSeconds(.1f);
            foreach (var apoyo in apoyos) yield return SaltarAlApoyo(jugador, apoyo, vuelta);
            yield return Capturar("Ruta-movil-" + vuelta, 1280, 720);
            yield return new WaitForSeconds(1.1f);
        }
        Check(apoyos.All(p => p.GetComponent<Collider2D>().enabled), "La ruta completa se recorre sin fijar ni desactivar los apoyos");
    }
    private static IEnumerator SaltarAlApoyo(GameObject jugador, ParlanteFlotante apoyo, int vuelta)
    {
        var movimiento = jugador.GetComponent<PlayerMovement>();
        var propiedad = typeof(PlayerMovement).GetProperty("PlataformaActual", F);
        MantenerTeclas(); yield return null;
        MantenerTeclas(Key.W); yield return null;
        float inicio = Time.time; bool segundo = false, usoDash = false;
        while (Time.time - inicio < 1.65f && propiedad.GetValue(movimiento) != (object)apoyo)
        {
            float dx = apoyo.transform.position.x - jugador.transform.position.x;
            bool pulso = !segundo && Time.time - inicio >= .28f;
            if (pulso) segundo = true;
            if (!usoDash && segundo && !pulso && Time.time - inicio > .42f && Mathf.Abs(dx) > 3.3f)
            { usoDash = true; MantenerTeclas(dx > 0 ? Key.D : Key.A, Key.Space); yield return null; continue; }
            if (Mathf.Abs(dx) < .08f) { if (pulso) MantenerTeclas(Key.W); else MantenerTeclas(); }
            else if (pulso) MantenerTeclas(dx > 0 ? Key.D : Key.A, Key.W);
            else MantenerTeclas(dx > 0 ? Key.D : Key.A);
            yield return null;
        }
        MantenerTeclas();
        bool llego = propiedad.GetValue(movimiento) == (object)apoyo;
        if (!llego)
        {
            Debug.Log("RUTA_PROCESION: jugador=" + jugador.transform.position + " apoyo=" + apoyo.transform.position + " pies=" + jugador.GetComponent<Collider2D>().bounds.min.y);
            yield return Capturar("Ruta-fallida", 1280, 720);
        }
        Check(llego, "Mateo alcanza con salto, doble salto" + (usoDash ? " y dash" : "") + " el apoyo móvil " + apoyo.name + ", recorrido " + (vuelta + 1));
        yield return new WaitForSeconds(.14f);
    }
}
