using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarVidasIndividualesCoop
{
    private const BindingFlags P = BindingFlags.Instance | BindingFlags.NonPublic;
    private static Health[] jugadores;
    private static LevelManager nivel;
    private static DiddyGonzalez diddy;
    private static HealthBarUI[] barras;
    public static void Run()
    {
        Ejecutar("Logs/Vidas-Individuales-Coop", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, EditorApplication.timeSinceStartup + 500);
    }
    public static void RunTiempos() => Ejecutar("Logs/Tiempos-Reaparicion-Coop", Tiempos);
    private static IEnumerator Tiempos()
    {
        foreach (string escena in new[] { "Level1_Renato", "Level2_PadrePasta", "Level3_Diddy" })
        {
            yield return Cargar(escena);
            typeof(LevelManager).GetField("retardo", P).SetValue(nivel, 1.5f);
            float tiempoMateo = 0;
            jugadores[0].RestaurarVida(3); jugadores[0].RecibirDanio(1);
            jugadores[0].gameObject.SetActive(false); jugadores[0].gameObject.SetActive(true);
            Check(jugadores[0].GetComponent<SpriteRenderer>().enabled, "Desactivar al jugador durante el parpadeo restablece su visibilidad.");
            jugadores[0].RestaurarVida(3); jugadores[0].Invulnerable = true;
            foreach (int i in new[] { 0, 1, 0 })
            {
                jugadores[i].RestaurarVida(3);
                float inicio = Time.realtimeSinceStartup;
                jugadores[i].RecibirDanio(3);
                bool global = SesionJuego.EnReaparicion;
                yield return Esperar(() => jugadores[i].gameObject.activeInHierarchy && jugadores[i].VidaActual > 0,
                    "El jugador reaparece en " + escena + ".");
                float aparece = Time.realtimeSinceStartup - inicio;
                yield return Esperar(() => Controles(jugadores[i]) && !SesionJuego.EnReaparicion,
                    "El jugador recupera sus controles en " + escena + ".");
                float control = Time.realtimeSinceStartup - inicio;
                bool visible = jugadores[i].GetComponentsInChildren<SpriteRenderer>().Any(r => r.enabled && !r.forceRenderingOff && r.sprite != null && r.color.a > 0);
                Debug.Log("TIEMPO_COOP " + escena + " " + jugadores[i].name + " aparece=" + aparece + " controla=" + control + " visible=" + visible + " global=" + global);
                Check(visible, "El jugador vuelve visible al recuperar sus controles, sin esperar otro golpe.");
                if (i == 0 && tiempoMateo == 0) tiempoMateo = control;
                if (i == 1) Check(Mathf.Abs(control - tiempoMateo) < .12f,
                    "Mateo y Lucas reaparecen y recuperan el control con la misma demora en " + escena + ".");
                jugadores[i].Invulnerable = true; LimpiarAtaques(); yield return new WaitForSeconds(.1f);
            }
        }
    }
    private static IEnumerator Aislado()
    {
        var externos = Gamepad.all.Where(g => g != Gamepad.current && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        try { yield return Recorrido(); }
        finally { foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g); }
    }
    private static object C(string metodo, params object[] args) => typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo")
        .GetMethod(metodo, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    private static object D(string metodo, params object[] args) => typeof(DiddyGonzalez).GetMethod(metodo, P).Invoke(diddy, args);
    private static bool EnCurso => !(bool)typeof(LevelManager).GetField("combateFinalizado", P).GetValue(nivel);
    private static bool Cambiando => (bool)typeof(DiddyGonzalez).GetProperty("CambiandoDeFase", P).GetValue(diddy);
    private static int Vidas(int i) => i == 0 ? SesionJuego.VidasExtra : SesionJuego.VidasExtraLucas;
    private static TMP_Text Contador(int i) => barras[i].GetComponentsInChildren<TMP_Text>().Single(t => t.text.StartsWith("×"));
    private static TMP_Text Estado(int i) => barras[i].GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Estado");
    private static void Refrescar() => typeof(LevelManager).GetMethod("ActualizarTextoVidas", P).Invoke(nivel, null);
    private static bool Controles(Health h) => h.GetComponent<PlayerMovement>().enabled && h.GetComponent<PlayerParry>().enabled &&
        h.GetComponent<Rigidbody2D>().simulated && !(bool)typeof(PlayerShooting).GetProperty("BloqueadoPorDialogo", P).GetValue(h.GetComponent<PlayerShooting>());
    private static IEnumerator Esperar(Func<bool> condicion, string mensaje, float maximo = 18)
    {
        float fin = Time.realtimeSinceStartup + maximo;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), mensaje);
    }
    private static void LimpiarAtaques()
    {
        diddy?.StopAllCoroutines();
        Object.FindFirstObjectByType<PadrePasta>()?.StopAllCoroutines();
        Object.FindFirstObjectByType<BossController>()?.StopAllCoroutines();
        foreach (var b in Bullet.Activas.ToArray()) if (b != null) Object.Destroy(b.gameObject);
    }
    private static IEnumerator Cargar(string escena, bool cooperativo = true)
    {
        Time.timeScale = 1; SesionJuego.Reiniciar(); C("ReiniciarPorDefecto");
        if (cooperativo) { C("PrepararParaSelector"); C("MoverTeclado", -1); C("MoverMando", 0, 1); C("ConfirmarAsignacion"); }
        SesionJuego.RegistrarCinematica(escena, "renato.introduccion"); SesionJuego.RegistrarCinematica(escena, "renato.entrada");
        PermitirReintento(escena); SceneManager.LoadScene(escena); yield return null; yield return null;
        nivel = Object.FindFirstObjectByType<LevelManager>(); diddy = Object.FindFirstObjectByType<DiddyGonzalez>();
        typeof(LevelManager).GetField("retardo", P).SetValue(nivel, .05f);
        jugadores = GameObject.FindGameObjectsWithTag("Player").OrderBy(g => g.name == IdentidadJugadores.Cooperativo ? 1 : 0).Select(g => g.GetComponent<Health>()).ToArray();
        foreach (var h in jugadores) h.Invulnerable = true;
        yield return Esperar(() => jugadores.All(Controles), "Los jugadores reciben sus controles en " + escena + ".");
        LimpiarAtaques();
        barras = Object.FindObjectsByType<HealthBarUI>(FindObjectsSortMode.None)
            .Where(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "MATEO" || t.text == "LUCAS"))
            .OrderBy(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "LUCAS") ? 1 : 0).ToArray();
    }
    private static IEnumerator MorirYVolver(int i)
    {
        int propias = Vidas(i), ajenas = Vidas(1 - i);
        jugadores[i].RestaurarVida(3); Check(jugadores[i].RecibirDanio(3), "Se aplica la caída real de " + jugadores[i].name + ".");
        Check(Vidas(i) == propias - 1 && Vidas(1 - i) == ajenas && Contador(i).text == "×" + (propias - 1) && Contador(1 - i).text == "×" + ajenas,
            "La muerte descuenta únicamente la reserva y el contador del jugador caído.");
        yield return Esperar(() => jugadores[i].gameObject.activeSelf && jugadores[i].VidaActual == 3 && !SesionJuego.EnReaparicion && Controles(jugadores[i]),
            "El jugador vuelve usando su propia vida extra, incluida la última disponible.");
        Check(!jugadores[i].GetComponent<DerrotaMateoRenato>().Reproduciendo, "El regreso restaura la pose del jugador.");
        jugadores[i].Invulnerable = true; LimpiarAtaques();
    }
    private static IEnumerator Recorrido()
    {
        foreach (string escena in new[] { "Level1_Renato", "Level2_PadrePasta", "Level3_Diddy" })
        {
            yield return Cargar(escena);
            Check(jugadores.Length == 2 && barras.Length == 2 && Vidas(0) == 3 && Vidas(1) == 3 && Contador(0).text == "×3" && Contador(1).text == "×3",
                "Mateo y Lucas comienzan con tres vidas extra propias en " + escena + ".");
            for (int i = 0; i < 2; i++)
            {
                foreach (var h in jugadores) { h.RestaurarVida(3); h.Invulnerable = true; }
                jugadores[i].Invulnerable = false; jugadores[i].RecibirDanio(1);
                Check(Mathf.Abs(barras[i].GetComponent<Slider>().normalizedValue - 2f / 3) < .001f && barras[1 - i].GetComponent<Slider>().normalizedValue == 1,
                    "El golpe actualiza solo el medidor de salud del jugador que lo recibe.");
                var luzPropia = barras[i].GetComponentsInChildren<Image>().Single(img => img.name == "Impacto");
                var luzAjena = barras[1 - i].GetComponentsInChildren<Image>().Single(img => img.name == "Impacto");
                Check(luzPropia.color.a > 0 && luzAjena.color.a == 0, "El destello de daño se muestra únicamente en la ficha correcta.");
            }
            foreach (var h in jugadores) { h.RestaurarVida(3); h.Invulnerable = true; }
            yield return Capturas("01-" + escena, escena == "Level3_Diddy");
            yield return MorirYVolver(1); yield return MorirYVolver(0);
            jugadores[0].RestaurarVida(1); jugadores[0].Invulnerable = true;
            Check(Estado(0).text == "¡CRÍTICA!" && Vidas(0) == 2 && Vidas(1) == 2, "El aviso de salud crítica no altera las reservas independientes.");
            if (diddy != null) yield return Capturas("02-Critica-reservas", true);
        }
        yield return Agotamiento();
        yield return LucasContinuaRenato();
        yield return CaidaAsimetrica();
        yield return Premios();
        yield return Cargar("Level2_PadrePasta", false);
        Check(jugadores.Length == 1 && Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).All(r => r.name != "Salud del equipo") &&
            barras[0].GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Vidas extra: 3"), "La interfaz individual conserva su contador y distribución habituales.");
        C("ReiniciarPorDefecto"); SceneManager.LoadScene("LevelSelect"); yield return null;
    }
    private static IEnumerator Agotamiento()
    {
        yield return Cargar("Level3_Diddy");
        for (int i = 0; i < 3; i++) yield return MorirYVolver(1);
        Check(Vidas(1) == 0 && jugadores[1].VidaActual == 3 && Vidas(0) == 3, "Lucas puede agotar sus tres reapariciones extra sin gastar las de Mateo.");
        jugadores[1].RestaurarVida(3); jugadores[1].RecibirDanio(3);
        Check(!jugadores[1].gameObject.activeSelf && Estado(1).text == "CAÍDO" && EnCurso && Vidas(0) == 3,
            "Sin reservas Lucas queda fuera, su ficha sigue visible y Mateo continúa con sus propias vidas.");
        yield return Capturas("03-Lucas-sin-vidas", true);
        for (int i = 0; i < 3; i++) yield return MorirYVolver(0);
        jugadores[0].RestaurarVida(3); jugadores[0].RecibirDanio(3);
        yield return Esperar(() => !EnCurso && Time.timeScale == 0, "La derrota aparece solo cuando ninguno puede continuar.");
        Check(Vidas(0) == 0 && Vidas(1) == 0, "Las reservas no se vuelven negativas ni se transfieren al compañero.");
        nivel.ReintentarJuego(); yield return null; yield return null;
        Check(SesionJuego.VidasExtra == 3 && SesionJuego.VidasExtraLucas == 3 && GameObject.FindGameObjectsWithTag("Player").Length == 2,
            "Reintentar devuelve tres vidas extra a cada jugador.");
    }
    private static IEnumerator CaidaAsimetrica()
    {
        yield return Cargar("Level3_Diddy"); SesionJuego.VidasExtra = 1; SesionJuego.VidasExtraLucas = 0; Refrescar();
        jugadores[0].RestaurarVida(3); jugadores[0].RecibirDanio(3);
        jugadores[1].RestaurarVida(3); jugadores[1].RecibirDanio(3);
        yield return Esperar(() => jugadores[0].gameObject.activeSelf && jugadores[0].VidaActual == 3 && !SesionJuego.EnReaparicion,
            "Una caída simultánea permite volver a quien ya gastó su última reserva aunque el otro no tenga vidas.");
        Check(EnCurso && diddy.enabled && !jugadores[1].gameObject.activeSelf && Vidas(0) == 0 && Vidas(1) == 0,
            "El combate continúa con el jugador que puede volver, sin revivir al compañero agotado.");
        LimpiarAtaques(); D("ComenzarFase2");
        Check(Vidas(0) == 1 && Vidas(1) == 0 && !jugadores[1].gameObject.activeSelf, "La recompensa de fase beneficia al superviviente sin revivir al jugador eliminado.");
        yield return Esperar(() => !Cambiando, "La transición de Diddy también termina con un compañero eliminado.");
    }
    private static IEnumerator LucasContinuaRenato()
    {
        foreach (bool dorado in new[] { false, true })
        {
            yield return Cargar("Level1_Renato");
            var director = Object.FindFirstObjectByType<DirectorOleadas>();
            var segunda = Object.FindFirstObjectByType<SegundaFaseRenato>();
            if (dorado)
            {
                typeof(SegundaFaseRenato).GetMethod("IniciarSegundaFase", P).Invoke(segunda, null);
                segunda.StartCoroutine((IEnumerator)typeof(SegundaFaseRenato).GetMethod("CombatirTransformado", P).Invoke(segunda, null));
            }
            SesionJuego.VidasExtra = 0; Refrescar();
            jugadores[0].RestaurarVida(3); jugadores[0].RecibirDanio(3);
            yield return null; yield return null;
            Check(EnCurso && !jugadores[0].gameObject.activeSelf && Vidas(0) == 0 && Vidas(1) == 3 &&
                director.Estado.ToString() != "Detenido" && (Health)typeof(DirectorOleadas).GetField("jugador", P).GetValue(director) == jugadores[1],
                "Lucas mantiene sus vidas y las oleadas continúan apuntándolo cuando Mateo queda fuera (dorado " + dorado + ").");
            Check((Health)typeof(SegundaFaseRenato).GetField("jugador", P).GetValue(segunda) == jugadores[1] &&
                (bool)typeof(SegundaFaseRenato).GetProperty("CombateTransformado", P).GetValue(segunda) == dorado,
                "La segunda fase de Renato conserva su estado y utiliza al jugador superviviente.");
            var premios = Object.FindFirstObjectByType<RecompensasCombate>();
            Check(premios == null || !premios.Finalizado && (Health)typeof(RecompensasCombate).GetField("jugador", P).GetValue(premios) == jugadores[1],
                "El sistema de recompensas sigue disponible para Lucas.");
            if (!dorado) yield return Capturas("05-Lucas-continua-Renato", false);
        }
    }
    private static IEnumerator Premios()
    {
        yield return Cargar("Level3_Diddy"); SesionJuego.VidasExtra = 2; SesionJuego.VidasExtraLucas = 1; Refrescar();
        D("ComenzarFase2");
        Check(Vidas(0) == 3 && Vidas(1) == 2 && Contador(0).text == "×3" && Contador(1).text == "×2", "Superar fase 1 añade una vida a cada reserva por separado.");
        D("RecuperarCorazonTransicion", 1);
        Check(Vidas(0) == 3 && Vidas(1) == 2, "Repetir la transición no duplica ninguna recompensa.");
        yield return Esperar(() => !Cambiando, "Termina la transición real al centro de apuestas.");
        LimpiarAtaques(); D("ComenzarFase3");
        Check(Vidas(0) == 3 && Vidas(1) == 3 && Contador(0).text == "×3" && Contador(1).text == "×3", "La fase 2 aplica el máximo de tres individualmente a Mateo y Lucas.");
        yield return Esperar(() => !Cambiando, "Termina la transición real a la azotea.");
        LimpiarAtaques(); yield return Capturas("04-Azotea-reservas", true);
    }
    private static IEnumerator Capturas(string nombre, bool todos)
    {
        float anterior = Time.timeScale; Time.timeScale = 0;
        foreach (var tamano in todos ? new[] { new Vector2Int(1280, 720), new Vector2Int(2560, 1080), new Vector2Int(1080, 2340) } : new[] { new Vector2Int(1280, 720) })
            yield return Capturar(nombre, tamano.x, tamano.y, () => RevisarDiseno(tamano));
        Time.timeScale = anterior;
    }
    private static void RevisarDiseno(Vector2Int tamano)
    {
        var grupo = (RectTransform)barras[0].transform.parent;
        Rect region = RectEnPantalla(grupo, Camera.main);
        Check(grupo.rect.height <= 208.1f && grupo.rect.width <= 476.1f && region.xMin >= 0 && region.yMax <= tamano.y && region.yMin > 0,
            "El panel cooperativo permanece compacto y dentro de pantalla en " + tamano + ".");
        Check(!RectEnPantalla((RectTransform)barras[0].transform, Camera.main).Overlaps(RectEnPantalla((RectTransform)barras[1].transform, Camera.main)),
            "Las dos fichas y sus reservas tienen filas independientes.");
        foreach (var texto in grupo.GetComponentsInChildren<TMP_Text>())
        {
            texto.ForceMeshUpdate();
            Check(!texto.isTextOverflowing, "Se lee completo «" + texto.text + "» en " + tamano + ".");
        }
    }
}
