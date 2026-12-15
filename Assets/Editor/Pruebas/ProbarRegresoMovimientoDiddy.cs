using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarRegresoMovimientoDiddy
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static DiddyGonzalez jefe;
    private static Health jugador;
    private static object Campo(string nombre) => typeof(DiddyGonzalez).GetField(nombre, Privado).GetValue(jefe);
    private static object Invocar(string nombre, params object[] args) => typeof(DiddyGonzalez).GetMethod(nombre, Privado).Invoke(jefe, args);
    private static bool Cambiando => (bool)typeof(DiddyGonzalez).GetProperty("CambiandoDeFase", Privado).GetValue(jefe);
    private static MonoBehaviour[] Vistas => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
        .Where(m => m != null && m.GetType().Name == "RegresoJugadorDiddy").ToArray();
    private static string Etapa(MonoBehaviour vista) => (string)vista.GetType().GetProperty("Etapa", Privado).GetValue(vista);
    private static int Reserva(Health h) => h.name == IdentidadJugadores.Cooperativo ? SesionJuego.VidasExtraLucas : SesionJuego.VidasExtra;
    private static IEnumerator Esperar(Func<bool> condicion, string texto, float maximo = 16)
    {
        float fin = Time.realtimeSinceStartup + maximo;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), texto);
    }
    private static void Configurar(bool cooperativo)
    {
        var tipo = typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo"); var flags = BindingFlags.Static | BindingFlags.NonPublic;
        tipo.GetMethod("ReiniciarPorDefecto", flags).Invoke(null, null);
        if (!cooperativo) return;
        tipo.GetMethod("PrepararParaSelector", flags).Invoke(null, null);
        tipo.GetMethod("MoverTeclado", flags).Invoke(null, new object[] { -1 });
        tipo.GetMethod("MoverMando", flags).Invoke(null, new object[] { 0, 1 });
        tipo.GetMethod("ConfirmarAsignacion", flags).Invoke(null, null);
    }
    private static bool Controles(Health h) => h.GetComponent<PlayerMovement>().enabled && h.GetComponent<PlayerParry>().enabled &&
        h.GetComponent<Rigidbody2D>().simulated && !(bool)typeof(PlayerShooting).GetProperty("BloqueadoPorDialogo", Privado).GetValue(h.GetComponent<PlayerShooting>());
    public static void Run()
    {
        PrepararEnvolventesRobotDiddy.Preparar();
        Ejecutar("Logs/Diddy-Regreso-Movimiento", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, EditorApplication.timeSinceStartup + 500);
    }
    private static IEnumerator Aislado()
    {
        var mando = Gamepad.current; var externos = Gamepad.all.Where(g => g != mando && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        try { yield return Recorrido(); }
        finally { foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g); }
    }
    private static IEnumerator Cargar(bool coop)
    {
        Configurar(coop); PermitirReintento("Level3_Diddy");
        SceneManager.LoadScene("Level3_Diddy"); yield return null; yield return null;
        jefe = Object.FindFirstObjectByType<DiddyGonzalez>();
        jugador = GameObject.FindGameObjectsWithTag("Player").First(g => g.name != IdentidadJugadores.Cooperativo).GetComponent<Health>();
        jefe.StopAllCoroutines(); jugador.Invulnerable = true;
    }
    private static IEnumerator Recorrido()
    {
        SesionJuego.Reiniciar(); yield return Cargar(false);
        var plataformas = Object.FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None);
        Check(plataformas.Length == 2 && plataformas.All(p => p.name != "Plataforma madera izquierda"), "La fase 1 mantiene solo las plataformas de madera central y derecha.");
        var envolventes = plataformas.Select(p => p.EnvolventeMovimiento).ToArray();
        yield return Capturar("01-Patio-dos-plataformas", 1280, 720);
        foreach (int fase in new[] { 1, 2, 3 })
        {
            if (fase > 1)
            {
                Invocar(fase == 2 ? "ComenzarFase2" : "ComenzarFase3");
                yield return Esperar(() => !Cambiando, "Se prepara la fase " + fase + " para comprobar el regreso del jugador.");
                jefe.StopAllCoroutines();
            }
            if (fase == 3) yield return MovimientoRobot();
            jefe.GetComponent<Health>().Invulnerable = false;
            if (fase < 3) jefe.GetComponent<Health>().RestaurarVida(jefe.GetComponent<Health>().VidaActual - 50);
            else jefe.ComponentesRobot3[1].Salud.RecibirDanio(10000);
            yield return RegresoIndividual(fase);
        }
        jefe.StopAllCoroutines();
        for (int i = 0; i < 3; i++) if (!jefe.ComponentesRobot3[i].Destruido) jefe.ComponentesRobot3[i].Salud.RecibirDanio(10000);
        Vector3 final = jefe.transform.position; yield return new WaitForSeconds(1.2f);
        Check(jefe.transform.position == final, "El robot se detiene cuando se expone la cabina para facilitar el ascenso.");
        yield return Cooperativo();
        yield return CancelarAlTerminarCombate();
        Configurar(false); PermitirReintento("Level2_PadrePasta"); SceneManager.LoadScene("Level2_PadrePasta"); yield return null; yield return null;
        var otro = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>(); otro.RestaurarVida(3); SesionJuego.VidasExtra = 3;
        yield return Esperar(() => Controles(otro), "Padre Pasta finaliza su presentación antes de comprobar la reaparición original.");
        otro.RecibirDanio(3);
        yield return Esperar(() => otro.VidaActual > 0 && !SesionJuego.EnReaparicion, "La reaparición habitual de Padre Pasta sigue funcionando.");
        Check(Vistas.Length == 0 && Controles(otro), "La presentación nueva se aplica solamente a Diddy.");
        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
    }
    private static IEnumerator RegresoIndividual(int fase)
    {
        int hp = jefe.GetComponent<Health>().VidaActual, vidas = SesionJuego.VidasExtra;
        int[] componentes = jefe.ComponentesRobot3.Select(p => p.Salud.VidaActual).ToArray();
        jugador.RestaurarVida(3); jugador.RecibirDanio(3);
        Check(jugador.VidaActual == 0 && SesionJuego.EnReaparicion && Time.timeScale == 0, "Morir en fase " + fase + " inicia el regreso del jugador y congela las amenazas.");
        yield return Esperar(() => Vistas.Any(v => Etapa(v) == "Regreso"), "La fase " + fase + " presenta una nueva toma antes de reponer al jugador.");
        Check(Textos().Any(t => t.text == "OTRA TOMA") && Textos().Any(t => t.text.Contains("FASE " + fase)), "El regreso muestra al jugador y la fase correctos.");
        yield return Capturar("02-Regreso-fase-" + fase, 1280, 720);
        if (fase == 2) { yield return Capturar("03-Regreso-panoramico", 2560, 1080); yield return Capturar("04-Regreso-vertical", 1080, 2340); }
        yield return Esperar(() => jugador.VidaActual == 3 && !SesionJuego.EnReaparicion, "El jugador vuelve a la fase " + fase + " sin reiniciar el encuentro.");
        Check(Controles(jugador) && Time.timeScale == 1 && !jugador.GetComponent<DerrotaMateoRenato>().Reproduciendo,
            "Movimiento, disparo, parry, física y pose se restauran después del regreso " + fase + ".");
        Check(SesionJuego.VidasExtra == vidas - 1 && jefe.GetComponent<Health>().VidaActual == hp,
            "El regreso " + fase + " consume una sola vida extra y conserva la salud de Diddy.");
        Check(componentes.SequenceEqual(jefe.ComponentesRobot3.Select(p => p.Salud.VidaActual)), "El regreso " + fase + " conserva el estado de los componentes.");
        Check(!jugador.RecibirDanio(1), "La protección de entrada evita recibir daño inmediato en fase " + fase + ".");
        yield return null;
        Check(Vistas.Length == 0, "La presentación de regreso " + fase + " se elimina al terminar.");
        jugador.Invulnerable = true; jefe.StopAllCoroutines();
    }
    private static TMP_Text[] Textos() => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
    private static IEnumerator MovimientoRobot()
    {
        var plataformas = Object.FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None);
        Check(plataformas.Length == 2, "La azotea conserva sus dos plataformas.");
        var zonas = plataformas.Select(p => p.EnvolventeMovimiento).ToArray();
        var dibujo = (SpriteRenderer)Campo("cuerpo");
        float min = jefe.transform.position.x, max = min;
        bool libre = true, anclas = true;
        Debug.Log("ROBOT_GEOMETRIA dibujo=" + dibujo.bounds + " plataformas=" + string.Join(";", zonas.Select(z => z.ToString())));
        for (float t = 0; t < 8; t += Time.deltaTime)
        {
            min = Mathf.Min(min, jefe.transform.position.x); max = Mathf.Max(max, jefe.transform.position.x);
            var datos = Resources.Load<EnvolventesRobotDiddy>("EnvolventesRobotDiddy");
            foreach (var franja in datos.Bandas(dibujo.sprite))
            {
                Vector3 a = dibujo.transform.TransformPoint(franja.min), b = dibujo.transform.TransformPoint(franja.max);
                var silueta = new Bounds((a + b) * .5f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), .1f));
                libre &= zonas.All(z => !z.Intersects(silueta));
            }
            Vector2 lente = (Vector2)typeof(DiddyGonzalez).GetProperty("LenteRobot3", Privado).GetValue(jefe);
            anclas &= Vector2.Distance(lente, jefe.ComponentesRobot3[2].transform.position) < .08f;
            yield return null;
        }
        Debug.Log("ROBOT_RECORRIDO " + min + ".." + max + " limites=" + Campo("extremoIzquierdoRobot3") + ".." + Campo("extremoDerechoRobot3"));
        Check(max - min > .25f, "El robot se desplaza de forma perceptible durante el reposo y la recuperación.");
        Check(libre && anclas, "El robot respeta el recorrido completo de ambas plataformas y sus componentes acompañan el movimiento.");
        typeof(DiddyGonzalez).GetField("enAtaqueRobot3", Privado).SetValue(jefe, true);
        Vector3 quieto = jefe.transform.position; yield return new WaitForSeconds(.6f);
        Check(jefe.transform.position == quieto, "El robot permanece estable mientras prepara o ejecuta un ataque.");
        typeof(DiddyGonzalez).GetField("enAtaqueRobot3", Privado).SetValue(jefe, false);
        var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar(); yield return null;
        quieto = jefe.transform.position; yield return new WaitForSecondsRealtime(.2f);
        Check(jefe.transform.position == quieto, "Pausar detiene el desplazamiento del robot."); pausa.Reanudar();
        yield return Capturar("05-Robot-en-movimiento", 1280, 720);
    }
    private static IEnumerator Cooperativo()
    {
        yield return Cargar(true); SesionJuego.VidasExtra = SesionJuego.VidasExtraLucas = 3;
        var jugadores = GameObject.FindGameObjectsWithTag("Player").Select(g => g.GetComponent<Health>()).ToArray();
        foreach (var h in jugadores) h.Invulnerable = true;
        Check(jugadores.Length == 2, "Se comprueba el regreso tanto de Mateo como de Lucas en cooperativo.");
        foreach (var caido in jugadores)
        {
            var companero = jugadores.First(h => h != caido);
            int vidas = Reserva(caido); caido.RestaurarVida(3); caido.RecibirDanio(3);
            Check(!caido.gameObject.activeSelf && !SesionJuego.EnReaparicion && Time.timeScale == 1 && Controles(companero),
                "La caída de " + caido.name + " permite que el compañero continúe jugando.");
            yield return Esperar(() => Vistas.Length > 0 && caido.gameObject.activeSelf, "El compañero vuelve con una señal local de entrada.");
            var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar(); yield return new WaitForSecondsRealtime(.2f);
            Check(Vistas.Length > 0 && SesionJuego.EnPausa, "La pausa conserva la entrada cooperativa."); pausa.Reanudar();
            yield return Capturar("06-Regreso-cooperativo-" + caido.name, 1280, 720);
            yield return Esperar(() => Vistas.Length == 0 && Controles(caido), "Se devuelven los controles del compañero que reaparece.");
            Check(caido.VidaActual == 3 && !caido.GetComponent<DerrotaMateoRenato>().Reproduciendo && Reserva(caido) == vidas - 1,
                "La entrada local restaura la pose y consume exactamente una vida extra.");
            caido.Invulnerable = true;
        }
        int antes = SesionJuego.VidasExtra;
        int antesLucas = SesionJuego.VidasExtraLucas;
        foreach (var h in jugadores) { h.RestaurarVida(3); h.RecibirDanio(3); }
        yield return Esperar(() => jugadores.All(h => h.gameObject.activeSelf && h.VidaActual == 3 && Controles(h)) && !SesionJuego.EnReaparicion,
            "Si caen los dos jugadores, ambos pueden volver sin dejar a uno oculto o bloqueado.", 22);
        Check(SesionJuego.VidasExtra == antes - 1 && SesionJuego.VidasExtraLucas == antesLucas - 1 && Time.timeScale == 1,
            "La caída doble descuenta una vida propia a cada jugador y conserva el reloj del juego.");
        SesionJuego.VidasExtra = 3;
        jugadores[1].gameObject.SetActive(false); jugadores[0].RestaurarVida(3); jugadores[0].RecibirDanio(3);
        yield return Esperar(() => Vistas.Length > 0, "Se inicia otra entrada para verificar su cancelación.");
        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        Check(!SesionJuego.EnReaparicion && Time.timeScale == 1 && Vistas.Length == 0, "Salir durante el regreso elimina el velo y restaura el tiempo.");
    }
    private static IEnumerator CancelarAlTerminarCombate()
    {
        foreach (bool duranteEntrada in new[] { false, true })
        {
            yield return Cargar(true); SesionJuego.VidasExtra = SesionJuego.VidasExtraLucas = 3;
            var caido = GameObject.Find(IdentidadJugadores.Cooperativo).GetComponent<Health>();
            caido.RestaurarVida(3); caido.RecibirDanio(3);
            if (duranteEntrada) yield return Esperar(() => Vistas.Length > 0, "Se comprueba el cierre del combate durante la entrada cooperativa.");
            var nivel = Object.FindFirstObjectByType<LevelManager>();
            typeof(LevelManager).GetMethod("FinalizarCombate", Privado).Invoke(nivel, null);
            yield return new WaitForSeconds(2f);
            Check(Vistas.Length == 0 && !caido.GetComponent<PlayerMovement>().enabled &&
                !caido.GetComponent<PlayerShooting>().enabled && !caido.GetComponent<PlayerParry>().enabled &&
                !caido.GetComponent<Rigidbody2D>().simulated && (duranteEntrada || !caido.gameObject.activeSelf),
                "Cerrar el combate cancela el regreso cooperativo sin reactivar controles (entrada " + duranteEntrada + ").");
        }
    }
}
