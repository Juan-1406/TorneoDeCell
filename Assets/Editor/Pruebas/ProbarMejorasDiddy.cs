using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarMejorasDiddy
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static DiddyGonzalez jefe;
    private static Health[] jugadores;
    private static Health vida;
    private static bool terminada;
    private static object Campo(string nombre) => typeof(DiddyGonzalez).GetField(nombre, Privado).GetValue(jefe);
    private static T Prop<T>(string nombre) => (T)typeof(DiddyGonzalez).GetProperty(nombre,
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jefe);
    private static object Invocar(string nombre, params object[] args) => typeof(DiddyGonzalez).GetMethod(nombre, Privado).Invoke(jefe, args);
    private static IEnumerator Rutina(string nombre) => (IEnumerator)Invocar(nombre);
    private static IEnumerator Vigilar(IEnumerator rutina) { terminada = false; yield return rutina; terminada = true; }
    private static IEnumerator Esperar(Func<bool> condicion, string texto, float segundos = 18)
    {
        float fin = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), texto);
    }
    public static void Run()
    {
        Ejecutar("Logs/Diddy-Mejoras", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, UnityEditor.EditorApplication.timeSinceStartup + 500d);
    }

    public static void RunLimiteVidas() => Ejecutar("Logs/Diddy-Limite-Vidas", LimiteVidas);

    private static IEnumerator LimiteVidas()
    {
        var externos = Gamepad.all.Where(g => g != Gamepad.current && g.enabled).ToArray();
        foreach (var mando in externos) InputSystem.DisableDevice(mando);
        try
        {
            var config = typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo");
            const BindingFlags estatico = BindingFlags.Static | BindingFlags.NonPublic;
            foreach (bool cooperativo in new[] { false, true })
            {
                config.GetMethod("ReiniciarPorDefecto", estatico).Invoke(null, null);
                if (cooperativo)
                {
                    config.GetMethod("PrepararParaSelector", estatico).Invoke(null, null);
                    config.GetMethod("MoverTeclado", estatico).Invoke(null, new object[] { -1 });
                    config.GetMethod("MoverMando", estatico).Invoke(null, new object[] { 0, 1 });
                    config.GetMethod("ConfirmarAsignacion", estatico).Invoke(null, null);
                }
                PermitirReintento("Level3_Diddy"); SceneManager.LoadScene("Level3_Diddy");
                yield return null; yield return null;
                jefe = Object.FindFirstObjectByType<DiddyGonzalez>(); jefe.StopAllCoroutines();
                jugadores = GameObject.FindGameObjectsWithTag("Player").Select(g => g.GetComponent<Health>()).ToArray();
                foreach (var jugador in jugadores) jugador.Invulnerable = true;
                Check(jugadores.Length == (cooperativo ? 2 : 1), "Se comprueba el límite de vidas en modo " + (cooperativo ? "cooperativo" : "individual") + ".");
                var marca = typeof(DiddyGonzalez).GetField("transicionesCuradas", Privado);
                foreach (int fase in new[] { 1, 2 })
                foreach (int iniciales in new[] { 0, 1, 2, 3 })
                {
                    marca.SetValue(jefe, 0); SesionJuego.VidasExtra = iniciales;
                    int esperado = new[] { 1, 2, 3, 3 }[iniciales];
                    Invocar("RecuperarCorazonTransicion", fase);
                    Check(SesionJuego.VidasExtra == esperado, "Fase " + fase + ": " + iniciales + " vidas extra pasan a " + esperado + ".");
                    Invocar("RecuperarCorazonTransicion", fase);
                    Check(SesionJuego.VidasExtra == esperado, "Repetir la recompensa de fase " + fase + " no suma otra vida.");
                    SesionJuego.VidasExtra--;
                    Invocar("RecuperarCorazonTransicion", fase);
                    Check(SesionJuego.VidasExtra == esperado - 1, "Gastar una vida después no permite reclamar otra vez la recompensa de fase " + fase + ".");
                }
                marca.SetValue(jefe, 0); SesionJuego.VidasExtra = 2;
                Invocar("ComenzarFase2");
                Check(SesionJuego.VidasExtra == 3, "La transición real de fase 1 suma una vida hasta el máximo de 3.");
                yield return Esperar(() => !Prop<bool>("CambiandoDeFase"), "Termina la transición real al centro de apuestas.");
                jefe.StopAllCoroutines(); Invocar("ComenzarFase3");
                Check(SesionJuego.VidasExtra == 3, "La transición real de fase 2 conserva las 3 vidas extra sin superar el máximo.");
                yield return Esperar(() => !Prop<bool>("CambiandoDeFase"), "Termina la transición real a la azotea.");
                jefe.StopAllCoroutines();
            }
            config.GetMethod("ReiniciarPorDefecto", estatico).Invoke(null, null);
            SceneManager.LoadScene("LevelSelect"); yield return null;
        }
        finally { foreach (var mando in externos) if (mando.added && !mando.enabled) InputSystem.EnableDevice(mando); }
    }

    private static IEnumerator Aislado()
    {
        var mandoPrueba = Gamepad.current;
        var externos = Gamepad.all.Where(g => g != mandoPrueba && g.enabled).ToArray();
        foreach (var mando in externos) InputSystem.DisableDevice(mando);
        try { yield return Recorrido(); }
        finally { foreach (var mando in externos) if (mando.added && !mando.enabled) InputSystem.EnableDevice(mando); }
    }

    private static IEnumerator Recorrido()
    {
        var config = typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo");
        var estatico = BindingFlags.Static | BindingFlags.NonPublic;
        config.GetMethod("PrepararParaSelector", estatico).Invoke(null, null);
        config.GetMethod("MoverTeclado", estatico).Invoke(null, new object[] { -1 });
        config.GetMethod("MoverMando", estatico).Invoke(null, new object[] { 0, 1 });
        config.GetMethod("ConfirmarAsignacion", estatico).Invoke(null, null);
        PermitirReintento("Level3_Diddy");
        SceneManager.LoadScene("Level3_Diddy"); yield return null; yield return null;
        jefe = Object.FindFirstObjectByType<DiddyGonzalez>();
        vida = jefe.GetComponent<Health>();
        jugadores = GameObject.FindGameObjectsWithTag("Player").OrderBy(p => p.name == IdentidadJugadores.Cooperativo ? 1 : 0)
            .Select(p => p.GetComponent<Health>()).ToArray();
        Check(jugadores.Length == 2, "Las mejoras funcionan con Mateo y Lucas presentes.");
        foreach (var jugador in jugadores) jugador.Invulnerable = true;
        yield return FaseUno();
        yield return FaseDos();
        yield return FaseTres();
        config.GetMethod("ReiniciarPorDefecto", estatico).Invoke(null, null);
        yield return ComprobarCancelacionSolo();
        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        Check(Object.FindFirstObjectByType<DiddyGonzalez>() == null && SceneManager.GetActiveScene().name == "LevelSelect",
            "Salir del nivel elimina las señales y el HUD de Diddy sin referencias destruidas.");
    }

    private static IEnumerator FaseUno()
    {
        var orden = new List<DiddyGonzalez.Ataque>();
        int paso = 0;
        float limite = Time.realtimeSinceStartup + 30;
        while (paso < 3 && Time.realtimeSinceStartup < limite)
        {
            int actual = Prop<int>("PasoApertura");
            if (actual > paso) { orden.Add(jefe.AtaqueActual); paso = actual; }
            yield return null;
        }
        Check(orden.SequenceEqual(new[] { DiddyGonzalez.Ataque.Rafaga, DiddyGonzalez.Ataque.Flotador, DiddyGonzalez.Ataque.Ola }),
            "La apertura real enseña flashes, flotador y ola en ese orden antes de los ataques aleatorios.");
        jefe.StopAllCoroutines(); Invocar("LimpiarFlashes");
        yield return null;
        jefe.StartCoroutine(Rutina("Flotador"));
        yield return new WaitForSeconds(.15f);
        Check(!PanelInferiorVisible(), "La preparación del flotador no muestra la franja inferior en la fase 1.");
        yield return new WaitForSeconds(.35f);
        var flotador = FlotadorVivo();
        Check(flotador != null && !PanelInferiorVisible(), "El flotador se lanza sin recuperar el aviso inferior redundante.");
        var parry = jugadores[0].GetComponent<PlayerParry>();
        parry.StartCoroutine((IEnumerator)typeof(PlayerParry).GetMethod("Parry", Privado).Invoke(parry, null));
        typeof(PlayerParry).GetField("inicioParry", Privado).SetValue(parry, Time.time - .14f);
        Check(parry.IntentarParry(flotador) && !Prop<bool>("AturdidoPorFlotador"),
            "Un parry normal devuelve el flotador sin otorgar el aturdimiento perfecto.");
        typeof(Bullet).GetMethod("Terminar", Privado).Invoke(flotador, new object[] { false });
        jefe.StopAllCoroutines(); yield return new WaitForSeconds(.25f);
        jefe.StartCoroutine(Rutina("Flotador")); yield return new WaitForSeconds(.45f);
        flotador = FlotadorVivo();
        parry.StartCoroutine((IEnumerator)typeof(PlayerParry).GetMethod("Parry", Privado).Invoke(parry, null));
        Check(flotador != null && parry.IntentarParry(flotador) && Prop<bool>("AturdidoPorFlotador"),
            "El parry perfecto real del flotador aturde a Diddy.");
        Check(flotador.gameObject.layer == LayerMask.NameToLayer("PlayerBullet") && !vida.Invulnerable,
            "El flotador reflejado sigue activo y Diddy permanece vulnerable durante el premio.");
        var pausa = Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar(); yield return new WaitForSecondsRealtime(.2f);
        Check(Prop<bool>("AturdidoPorFlotador"), "La pausa congela el aturdimiento.");
        pausa.Reanudar();
        yield return Esperar(() => !Prop<bool>("AturdidoPorFlotador"), "Diddy se recupera y reanuda el combate tras el aturdimiento.", 3);
        Check(Prop<int>("PasoApertura") == 3, "El aturdimiento no reinicia la secuencia de aprendizaje.");
        jefe.StopAllCoroutines();
        yield return ComprobarEstrellas();
        yield return ComprobarProducciones();
    }

    private static bool PanelInferiorVisible() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Single(t => t.name == "Señal del ataque").gameObject.activeInHierarchy;
    private static bool GuiaVisible()
    {
        var guia = Campo("avisoDisparoFase1") as MonoBehaviour;
        return guia != null && (bool)guia.GetType().GetProperty("Visible", Privado).GetValue(guia);
    }

    private static IEnumerator ComprobarEstrellas()
    {
        Invocar("LimpiarFlashes"); yield return null;
        float suelo = GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        var rb = jugadores[0].GetComponent<Rigidbody2D>();
        rb.position = new Vector2(jefe.Origen.x + 6, suelo + 1.05f); rb.linearVelocity = Vector2.zero;
        jugadores[1].GetComponent<Rigidbody2D>().position = new Vector2(-12, suelo + 1.05f);
        jugadores[0].RestaurarVida(3); jugadores[0].Invulnerable = true;
        Physics2D.SyncTransforms(); yield return new WaitForFixedUpdate();
        int antes = jefe.ProyectilesEmitidos;
        jefe.StartCoroutine(Vigilar((IEnumerator)Invocar("Flashes", false)));
        yield return Esperar(GuiaVisible, "La ráfaga anuncia su origen y dirección antes de disparar.");
        var guia = (MonoBehaviour)Campo("avisoDisparoFase1");
        Check(Vector2.Distance(guia.transform.position, jefe.Origen) < .02f && !PanelInferiorVisible(),
            "La señal nace en el punto de disparo y no utiliza la franja inferior.");
        yield return new WaitForSeconds(.18f);
        float escalaTiempo = Time.timeScale; Time.timeScale = 0;
        yield return Capturar("01-Trayectoria-estrellas", 1280, 720);
        yield return Capturar("01-Trayectoria-panoramica", 2560, 1080);
        yield return Capturar("01-Trayectoria-vertical", 1080, 2340);
        Check(GuiaVisible(), "La cuenta atrás del aviso se congela con el tiempo del combate.");
        Time.timeScale = escalaTiempo;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.D));
        var direcciones = new List<Vector2>(); var tiempos = new List<float>(); var registrados = new HashSet<int>();
        float limite = Time.realtimeSinceStartup + 12;
        while (!terminada && Time.realtimeSinceStartup < limite)
        {
            foreach (var bala in Bullet.Activas.ToArray())
            {
                if (!bala.gameObject.activeInHierarchy || bala.gameObject.layer != LayerMask.NameToLayer("EnemyBullet") || !registrados.Add(bala.GetInstanceID())) continue;
                var velocidad = bala.GetComponent<Rigidbody2D>().linearVelocity;
                direcciones.Add(velocidad.normalized); tiempos.Add(Time.time);
                Check(Mathf.Abs(velocidad.magnitude - 8f) < .02f, "Las estrellas conservan su velocidad original.");
                var colision = bala.GetComponent<CircleCollider2D>();
                Check(Mathf.Abs(colision.radius * Mathf.Abs(bala.transform.lossyScale.x) - .0945f) < .002f,
                    "La estrella reduce su colisión junto con su tamaño visual.");
            }
            yield return null;
        }
        Check(terminada && jefe.ProyectilesEmitidos - antes == 7 && direcciones.Count == 7,
            "La ráfaga conserva sus siete estrellas originales.");
        Check(Enumerable.Range(0, 6).All(i => Vector2.Dot(direcciones[i], direcciones[i / 3 * 3]) > .999f),
            "La ráfaga mantiene la dirección dentro de cada grupo original de tres tiros.");
        Check(Vector2.Dot(direcciones[0], direcciones[3]) < .99999f,
            "La ráfaga vuelve a apuntar al jugador después del tercer disparo.");
        Check(new[] { 1, 2, 4, 5 }.All(i => tiempos[i] - tiempos[i - 1] >= .16f && tiempos[i] - tiempos[i - 1] < .27f),
            "La cadencia entre estrellas conserva el intervalo original de 0,17 segundos.");
        Check(!GuiaVisible(), "El aviso desaparece después del disparo sin dejar marcas sobre la arena.");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null; yield return null;
        Invocar("LimpiarFlashes");
        rb.position = new Vector2(jefe.Origen.x + 4, suelo + 1.05f); rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms(); yield return new WaitForFixedUpdate();
        antes = jefe.ProyectilesEmitidos;
        jefe.StartCoroutine(Vigilar((IEnumerator)Invocar("Flashes", true)));
        yield return Esperar(GuiaVisible, "El abanico anuncia su origen y apertura antes de disparar.");
        Check((float)Campo("huecoAvisoFase1") == 0, "El aviso del abanico original no promete un pasillo seguro inexistente.");
        yield return Capturar("01-Abanico-original", 1280, 720);
        yield return Esperar(() => terminada, "El abanico completa sus dos salvas.");
        yield return new WaitForSeconds(1.5f);
        Check(jefe.ProyectilesEmitidos - antes == 14,
            "El abanico conserva las dos salvas originales de siete estrellas sin eliminar direcciones.");
        jugadores[0].Invulnerable = true;
        Invocar("LimpiarFlashes");
    }

    private static IEnumerator ComprobarProducciones()
    {
        var producciones = (Array)Campo("producciones");
        var bolsa = (List<int>)Campo("bolsaProducciones");
        float suelo = GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        foreach (int categoria in new[] { 0, 2, 10 })
        {
            Invocar("LimpiarFlashes"); yield return null;
            int indice = Enumerable.Range(0, producciones.Length).First(i =>
                (int)producciones.GetValue(i).GetType().GetField("categoria").GetValue(producciones.GetValue(i)) == categoria);
            bolsa.Clear(); bolsa.Add(indice);
            jefe.StartCoroutine(Vigilar(Rutina("Producir")));
            yield return Esperar(GuiaVisible, "La producción " + categoria + " anticipa sus proyectiles.");
            var guia = (MonoBehaviour)Campo("avisoDisparoFase1");
            Vector2 salidaAvisada = guia.transform.position;
            Check(categoria == 0 ? Mathf.Abs(salidaAvisada.y - suelo - 9) < .02f :
                categoria == 10 ? Mathf.Abs(salidaAvisada.y - suelo - .45f) < .02f :
                Vector2.Distance(salidaAvisada, (Vector2)jefe.transform.position + new Vector2(2, 2.4f)) < .02f,
                "La producción " + categoria + " anuncia la altura real de salida del proyectil.");
            yield return new WaitForSeconds(.18f);
            float escala = Time.timeScale; Time.timeScale = 0;
            yield return Capturar("01-Produccion-" + categoria, 1280, 720);
            Time.timeScale = escala;
            var primeraMarca = guia.GetComponentsInChildren<LineRenderer>().Single(l => l.name == "Dirección · marca 0");
            Vector2 rumboAvisado = primeraMarca.GetPosition(1);
            bool verificada = false;
            float fin = Time.realtimeSinceStartup + 8;
            while (!terminada && Time.realtimeSinceStartup < fin)
            {
                var bala = Bullet.Activas.FirstOrDefault(b => b.gameObject.activeInHierarchy &&
                    b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet"));
                if (!verificada && bala != null)
                {
                    Vector2 velocidad = bala.GetComponent<Rigidbody2D>().linearVelocity;
                    Check(categoria == 2 ? velocidad.y > 0 : Vector2.Dot(velocidad.normalized, rumboAvisado.normalized) > .999f,
                        "La producción " + categoria + " dispara en la dirección o arco que anuncia.");
                    verificada = true;
                }
                yield return null;
            }
            Check(terminada && verificada && !GuiaVisible(), "La producción " + categoria + " termina y retira el aviso.");
        }
        Invocar("LimpiarFlashes"); bolsa.Clear();
    }

    private static Bullet FlotadorVivo() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None)
        .FirstOrDefault(b => b.EsReflejable && typeof(Bullet).GetField("ParryConfirmado", Privado).GetValue(b) != null);
    private static TMP_Text[] Textos() => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);

    private static string EtapaTransicion(MonoBehaviour vista) => (string)vista.GetType().GetProperty("Etapa", Privado).GetValue(vista);
    private static bool DisparoBloqueado(Health salud) => (bool)typeof(PlayerShooting).GetProperty("BloqueadoPorDialogo", Privado)
        .GetValue(salud.GetComponent<PlayerShooting>());
    private static bool ControlBloqueado(Health salud) => !salud.GetComponent<PlayerMovement>().enabled &&
        !salud.GetComponent<PlayerParry>().enabled && DisparoBloqueado(salud) &&
        !salud.GetComponent<Rigidbody2D>().simulated;

    private static IEnumerator ComprobarTransicion(int fase)
    {
        yield return Esperar(() => Campo("vistaTransicion") as MonoBehaviour != null, "La fase " + fase + " utiliza la presentación de transición.");
        var vista = (MonoBehaviour)Campo("vistaTransicion");
        Check(jugadores.All(ControlBloqueado) && jugadores.All(h => !h.RecibirDanio(1)) && vida.Invulnerable,
            "La transición " + fase + " bloquea movimiento, disparo, parry y física de ambos jugadores y evita daño.");
        var estadisticas = typeof(LevelManager).GetField("estadisticas", Privado).GetValue(Object.FindFirstObjectByType<LevelManager>());
        var tiempo = estadisticas.GetType().GetProperty("Segundos", Privado);
        float segundosAntes = (float)tiempo.GetValue(estadisticas);
        Vector2 posicionAntes = jugadores[0].transform.position;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.D));
        yield return new WaitForSeconds(.15f);
        Check(Vector2.Distance(posicionAntes, jugadores[0].transform.position) < .02f,
            "Mantener movimiento durante el cierre " + fase + " no mueve ni teletransporta al jugador antes de cubrir la arena.");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        var hoja = vista.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Hoja superior del obturador");
        var pausa = Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar(); yield return null; yield return null;
        float posicionHoja = hoja.anchorMin.y;
        yield return new WaitForSecondsRealtime(.2f);
        Check(SesionJuego.EnPausa && !vista.GetComponent<Canvas>().enabled && Mathf.Abs(hoja.anchorMin.y - posicionHoja) < .001f,
            "Pausar durante el cambio " + fase + " congela el obturador y permite ver el menú de pausa.");
        if (fase == 2) yield return Capturar("09-Pausa-durante-transicion", 1280, 720);
        pausa.Reanudar(); yield return null; yield return null;
        Check(vista.GetComponent<Canvas>().enabled, "Reanudar restaura la presentación " + fase + " sin adelantarla.");
        yield return Esperar(() => EtapaTransicion(vista) == "Presentación", "El escenario " + fase + " se prepara detrás del obturador cerrado.");
        yield return new WaitForSeconds(.4f);
        float escala = Time.timeScale; Time.timeScale = 0;
        yield return Capturar("10-Transicion-fase-" + fase, 1280, 720);
        yield return Capturar("11-Transicion-fase-" + fase, 2560, 1080);
        yield return Capturar("12-Transicion-fase-" + fase, 1080, 2340, () =>
        {
            var tarjeta = vista.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Tarjeta de la siguiente fase");
            var esquinas = new Vector3[4]; tarjeta.GetWorldCorners(esquinas);
            Check(esquinas.All(p => { Vector2 q = RectTransformUtility.WorldToScreenPoint(Camera.main, p);
                return q.x >= 0 && q.x <= 1080 && q.y >= 0 && q.y <= 2340; }),
                "La tarjeta " + fase + " cabe completa en formato vertical.");
        });
        Time.timeScale = escala;
        yield return Esperar(() => EtapaTransicion(vista) == "Entrada", "La apertura " + fase + " presenta la nueva arena antes de devolver el control.");
        Check(jugadores.All(ControlBloqueado) && !Bullet.Activas.Any(b => b.gameObject.scene == jefe.gameObject.scene),
            "La entrada " + fase + " mantiene a ambos jugadores seguros y sin proyectiles de la fase anterior.");
        Check(((CanvasGroup)Campo("hudPresentacion")).alpha == 0,
            "Las bandas de la transición " + fase + " no recortan barras de vida ni avisos del HUD.");
        Check(jugadores.All(h => h.GetComponentsInChildren<SpriteRenderer>().Any(r => r.name == "Pose anclada de Mateo" &&
            r.enabled && r.flipX == (fase == 3))),
            "Los dos jugadores entran en reposo mirando hacia Diddy en la fase " + fase + ".");
        yield return Capturar("13-Entrada-fase-" + fase, 1280, 720);
        yield return Esperar(() => !Prop<bool>("CambiandoDeFase"), "El cambio " + fase + " termina y reanuda el combate.");
        Check((float)tiempo.GetValue(estadisticas) - segundosAntes < .1f,
            "La presentación " + fase + " no suma tiempo a la puntuación del combate.");
        Check(jugadores.All(h => h.GetComponent<PlayerMovement>().enabled && h.GetComponent<PlayerParry>().enabled &&
            h.GetComponent<Rigidbody2D>().simulated && !DisparoBloqueado(h)) &&
            Mathf.Abs(jugadores[0].transform.position.x - jugadores[1].transform.position.x) > 1f,
            "La fase " + fase + " devuelve los controles y coloca a los jugadores en puntos separados.");
        Check(Campo("hudPresentacion") == null && Object.FindFirstObjectByType<HudCombate>().GetComponentInChildren<CanvasGroup>().alpha == 1,
            "La fase " + fase + " recupera el HUD al devolver el control.");
        yield return null;
        Check(vista == null, "La transición " + fase + " elimina su interfaz al terminar.");
    }

    private static IEnumerator ComprobarCancelacionSolo()
    {
        PermitirReintento("Level3_Diddy");
        SceneManager.LoadScene("Level3_Diddy"); yield return null; yield return null;
        jefe = Object.FindFirstObjectByType<DiddyGonzalez>(); jefe.StopAllCoroutines();
        var solo = GameObject.FindGameObjectsWithTag("Player").Select(p => p.GetComponent<Health>()).ToArray();
        Check(solo.Length == 1, "La transición también puede comenzar con un solo jugador.");
        Invocar("ComenzarFase2"); yield return new WaitForSeconds(.15f);
        Check(ControlBloqueado(solo[0]), "El jugador individual queda protegido durante su transición.");
        jefe.enabled = false; yield return null; yield return null;
        Check(Campo("vistaTransicion") as MonoBehaviour == null && solo[0].GetComponent<PlayerMovement>().enabled &&
            solo[0].GetComponent<PlayerParry>().enabled && solo[0].GetComponent<Rigidbody2D>().simulated &&
            !DisparoBloqueado(solo[0]),
            "Interrumpir la transición limpia el cartel y restaura los controles y la física del jugador.");
    }

    private static IEnumerator FaseDos()
    {
        int vidasAntes = SesionJuego.VidasExtra;
        Invocar("RecuperarCorazonTransicion", 1);
        Check(SesionJuego.VidasExtra == Mathf.Min(vidasAntes + 1, SesionJuego.VidasIniciales),
            "Superar la fase 1 entrega exactamente una vida extra.");
        Invocar("RecuperarCorazonTransicion", 1);
        Check(SesionJuego.VidasExtra == Mathf.Min(vidasAntes + 1, SesionJuego.VidasIniciales), "Repetir la transición de la fase 1 no entrega otra vida extra.");
        typeof(DiddyGonzalez).GetField("transicionesCuradas", Privado).SetValue(jefe, 0);
        jugadores[1].gameObject.SetActive(true);
        jugadores[0].RestaurarVida(1); jugadores[1].RestaurarVida(2);
        foreach (var jugador in jugadores) jugador.Invulnerable = true;
        int vidasExtra = SesionJuego.VidasExtra;
        Invocar("ComenzarFase2");
        Check(SesionJuego.VidasExtra == Mathf.Min(vidasExtra + 1, SesionJuego.VidasIniciales),
            "Superar la fase 1 suma una vida extra al contador.");
        Invocar("ComenzarFase2"); Invocar("RecuperarCorazonTransicion", 1);
        Check(SesionJuego.VidasExtra == Mathf.Min(vidasExtra + 1, SesionJuego.VidasIniciales), "La transición de fase 1 entrega la vida extra una sola vez.");
        yield return ComprobarTransicion(2);
        yield return Esperar(() => jefe.Fase2Activa && !(bool)Campo("transicionFase2"), "La transición al centro de apuestas se completa.");
        jefe.StopAllCoroutines();
        yield return Rutina("InvocarCamaras2");
        var dron = Object.FindFirstObjectByType<CamaraRoboticaDiddy>();
        Check(dron != null, "La fase 2 invoca una cámara real.");
        int foco = Mathf.Clamp(Mathf.RoundToInt((dron.transform.position.x + 9) / 6), 0, 3);
        dron.GetComponent<Health>().RecibirDanio(1000);
        Check(!(bool)Invocar("FocoDisponible2", foco), "Destruir la cámara apaga el foco cercano.");
        yield return new WaitForSeconds(6.1f);
        Check((bool)Invocar("FocoDisponible2", foco), "El foco se recupera después de seis segundos.");
        vida.RestaurarVida(500);
        yield return Rutina("InvocarCamaras2");
        jefe.StartCoroutine(Vigilar(Rutina("Focos2")));
        yield return new WaitForSeconds(1.85f);
        var hacesActivos = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
            .Where(r => r.name == "Advertencia amarilla" && r.enabled).ToArray();
        var camaraBajoHaz = Object.FindObjectsByType<CamaraRoboticaDiddy>(FindObjectsSortMode.None)
            .First(d => hacesActivos.Any(r => Mathf.RoundToInt((r.transform.position.x + 9) / 6) ==
                Mathf.Clamp(Mathf.RoundToInt((d.transform.position.x + 9) / 6), 0, 3)));
        foco = Mathf.Clamp(Mathf.RoundToInt((camaraBajoHaz.transform.position.x + 9) / 6), 0, 3);
        var hazApagado = hacesActivos.Single(r => Mathf.RoundToInt((r.transform.position.x + 9) / 6) == foco);
        camaraBajoHaz.GetComponent<Health>().RecibirDanio(1000); yield return null; yield return null;
        Check(!hazApagado.enabled, "Destruir una cámara durante el daño apaga inmediatamente su haz activo.");
        ((float[])Campo("focosApagadosHasta2"))[foco] = Time.time - .1f;
        yield return null; yield return null;
        Check(!hazApagado.enabled, "Un foco no reaparece a mitad del ataque aunque expire su temporizador.");
        yield return Esperar(() => terminada, "El ataque de focos termina después de su desactivación.");

        jefe.StartCoroutine(Vigilar(Rutina("Fotografia2"))); yield return new WaitForSeconds(.2f);
        Check((Health)Campo("ultimoObjetivoFoto2") == jugadores[0] && Textos().Any(t => t.text.Contains("MATEO (J1)")),
            "La fotografía identifica a Mateo como primer objetivo, con nombre y número.");
        yield return Capturar("02-Foto-Mateo", 1280, 720);
        yield return Esperar(() => terminada, "La primera fotografía termina.");
        jefe.StartCoroutine(Vigilar(Rutina("Fotografia2"))); yield return new WaitForSeconds(.2f);
        Check((Health)Campo("ultimoObjetivoFoto2") == jugadores[1] && Textos().Any(t => t.text.Contains("LUCAS (J2)")),
            "La siguiente fotografía alterna a Lucas y lo identifica como J2.");
        yield return Capturar("03-Foto-Lucas", 1280, 720);
        yield return Esperar(() => terminada, "La segunda fotografía termina.");
        jugadores[1].RestaurarVida(0);
        yield return Rutina("Fotografia2");
        Check((Health)Campo("ultimoObjetivoFoto2") == jugadores[0], "Sin Lucas activo, las fotografías apuntan únicamente a Mateo.");
        jugadores[1].RestaurarVida(3); jugadores[1].Invulnerable = true;
        jefe.StartCoroutine(Vigilar(Rutina("Fotografia2"))); yield return new WaitForSeconds(.2f);
        jugadores[1].RestaurarVida(0); yield return null; yield return null;
        Check(!((LineRenderer)Campo("marca")).enabled, "Si el objetivo deja de estar activo durante el aviso, se cancela esa fotografía.");
        jugadores[1].RestaurarVida(3); jugadores[1].Invulnerable = true;
        jugadores[0].RestaurarVida(0); Invocar("Detener");
        Check(jefe.enabled && Prop<Health>("JugadorFase2Actual") == jugadores[1],
            "Si Mateo cae y Lucas sigue activo, Diddy conserva el combate y cambia al participante vivo.");
        jugadores[0].RestaurarVida(3); jugadores[0].Invulnerable = true;

        jugadores[0].transform.position = new Vector3(-9, jugadores[0].transform.position.y, 0);
        jugadores[1].transform.position = new Vector3(9, jugadores[1].transform.position.y, 0);
        vida.RestaurarVida(900);
        jefe.StartCoroutine(Vigilar(Rutina("ComboLucesEmbestida2")));
        yield return new WaitForSeconds(1.45f);
        var refugios = (HashSet<int>)Campo("refugiosCombo2");
        Check(refugios.Contains(0) && refugios.Contains(3) && Prop<bool>("DronesEnEspera2"),
            "El combo reserva un refugio cercano para cada jugador y suspende los disparos de las cámaras.");
        var haces = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Advertencia amarilla" && r.enabled);
        Check(haces.All(r => !refugios.Contains(Mathf.RoundToInt((r.transform.position.x + 9) / 6))),
            "Ningún haz del combo ocupa los refugios reservados.");
        yield return Capturar("04-Combo-refugios", 1280, 720);
        yield return Esperar(() => terminada, "El combo completa luces, margen de reacción, embestida y recuperación.", 16);
        Check(!Prop<bool>("DronesEnEspera2"), "Las cámaras recuperan su funcionamiento al terminar el combo.");
    }

    private static IEnumerator FaseTres()
    {
        jugadores[0].RestaurarVida(2); jugadores[0].Invulnerable = true;
        jugadores[1].RestaurarVida(0);
        int vidasExtra = SesionJuego.VidasExtra;
        Invocar("ComenzarFase3");
        Check(jugadores[0].VidaActual == 2 && jugadores[1].VidaActual == 0 && SesionJuego.VidasExtra == Mathf.Min(vidasExtra + 1, SesionJuego.VidasIniciales),
            "Superar la fase 2 entrega una vida extra sin revivir al jugador caído.");
        Invocar("ComenzarFase3"); Invocar("RecuperarCorazonTransicion", 2);
        Check(jugadores[0].VidaActual == 2 && jugadores[1].VidaActual == 0 && SesionJuego.VidasExtra == Mathf.Min(vidasExtra + 1, SesionJuego.VidasIniciales),
            "Repetir la transición de la fase 2 no entrega vidas extra adicionales.");
        jugadores[1].RestaurarVida(2); jugadores[1].Invulnerable = true;
        Invocar("RecuperarCorazonTransicion", 2);
        Check(jugadores[1].VidaActual == 2 && SesionJuego.VidasExtra == Mathf.Min(vidasExtra + 1, SesionJuego.VidasIniciales),
            "Un jugador que vuelve después de la transición no vuelve a reclamar la vida extra.");
        yield return ComprobarTransicion(3);
        yield return Esperar(() => jefe.Fase3Activa && !(bool)Campo("transicionRobot3"), "La transición al robot mantiene ambos jugadores.");
        jefe.StopAllCoroutines();
        Check(jefe.ComponentesRobot3.Count == 4 && Textos().Any(t => t.text == "ROBOT · COMPONENTES"),
            "El HUD presenta los cuatro componentes y sus efectos.");
        var partes = jefe.ComponentesRobot3;
        partes[0].Salud.RecibirDanio(50);
        Check(Textos().Any(t => t.text.Contains("LANZAMISILES · 450/500")), "La salud del esquema cambia al recibir daño real.");
        typeof(DiddyGonzalez).GetProperty("EtapaRobot3").SetValue(jefe, 3);
        jefe.StartCoroutine(Vigilar(Rutina("JackpotRobot3")));
        var vistos = new List<int>();
        float limite = Time.realtimeSinceStartup + 35;
        bool capturado = false;
        while (!terminada && Time.realtimeSinceStartup < limite)
        {
            int paso = Prop<int>("PasoJackpot");
            if (paso >= 0 && (vistos.Count == 0 || vistos[vistos.Count - 1] != paso)) vistos.Add(paso);
            if (paso == 1 && !capturado)
            {
                capturado = true;
                Check(Textos().Any(t => t.text == "1 · FICHAS") && Textos().Any(t => t.text == "4 · RAYO"),
                    "Jackpot anuncia fichas, descarga, dados y el ataque final antes de completarlos.");
                yield return Capturar("05-Robot-Jackpot", 1280, 720);
                yield return Capturar("06-Robot-panoramico", 2560, 1080);
                yield return Capturar("07-Robot-vertical", 1080, 2340, () =>
                {
                    var robot = Textos().Single(t => t.text == "ROBOT · COMPONENTES").transform.parent as RectTransform;
                    var aviso = GameObject.Find("Panel de oleada").transform as RectTransform;
                    var lucas = GameObject.Find("Barra " + IdentidadJugadores.Cooperativo).transform as RectTransform;
                    Check(!RectEnPantalla(robot, Camera.main).Overlaps(RectEnPantalla(aviso, Camera.main)) &&
                        !RectEnPantalla(aviso, Camera.main).Overlaps(RectEnPantalla(lucas, Camera.main)),
                        "En vertical, el esquema, los avisos y la vida de Lucas ocupan filas separadas.");
                });
            }
            yield return null;
        }
        Check(terminada && vistos.SequenceEqual(new[] { 0, 1, 2, 3 }), "El indicador sigue el orden real de los cuatro pasos del Jackpot.");
        Check(Prop<int>("PasoJackpot") == -1, "El indicador se oculta al terminar el Jackpot.");
        partes[0].Salud.RecibirDanio(10000);
        Check(!(bool)Invocar("DisponibleRobot3", 0) && !(bool)Invocar("DisponibleRobot3", 1) &&
            Textos().Any(t => t.text == "Misiles desactivados"), "Destruir el lanzador elimina sus ataques y el esquema explica la ventaja.");
        partes[1].Salud.RecibirDanio(10000);
        partes[2].Salud.RecibirDanio(10000);
        Check(Prop<bool>("PresentandoCabina") && !partes[3].Salud.Invulnerable &&
            Textos().Any(t => t.text.Contains("OBJETIVO FINAL")), "La tercera pieza destruida revela la cabina y actualiza el esquema.");
        Check(!Bullet.Activas.Any(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")),
            "La presentación de la cabina limpia los proyectiles para preparar el ascenso.");
        yield return new WaitForSeconds(.6f);
        Check(Prop<bool>("PresentandoCabina") && (string)Campo("poseRobot3") == "Danio",
            "La animación de revelación conserva su duración aunque el último componente haya recibido daño.");
        yield return Capturar("08-Cabina-expuesta", 1280, 720);
        var pausa = Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar(); yield return new WaitForSecondsRealtime(.2f);
        Check(Prop<bool>("PresentandoCabina"), "Pausar conserva la ventana de presentación de la cabina.");
        pausa.Reanudar();
        yield return Esperar(() => !Prop<bool>("PresentandoCabina"), "El combate final se reanuda después de la ventana segura.", 4);
        Check(jugadores.All(h => h.GetComponent<PlayerMovement>().enabled), "Ambos jugadores conservan sus controles tras la presentación.");
    }
}
