using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarCamaraCooperativa
{
    private const BindingFlags P = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic;
    private static Health[] jugadores;
    private static LevelManager nivel;
    private static CinemachineCamera vista;
    private static object C(string metodo, params object[] args) => typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo")
        .GetMethod(metodo, S).Invoke(null, args);
    public static void Run()
    {
        Ejecutar("Logs/Camara-Cooperativa", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", S).SetValue(null, EditorApplication.timeSinceStartup + 300);
    }
    private static IEnumerator Aislado()
    {
        var externos = Gamepad.all.Where(g => g != Gamepad.current && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        try { yield return Recorrido(); }
        finally { foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g); }
    }
    private static IEnumerator Esperar(Func<bool> condicion, string mensaje, float maximo = 12)
    {
        float fin = Time.realtimeSinceStartup + maximo;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), mensaje);
    }
    private static IEnumerator Cargar(string escena, bool coop = true, bool introduccion = false)
    {
        Time.timeScale = 1; SesionJuego.Reiniciar(); C("ReiniciarPorDefecto");
        if (coop) { C("PrepararParaSelector"); C("MoverTeclado", -1); C("MoverMando", 0, 1); C("ConfirmarAsignacion"); }
        if (!introduccion) SesionJuego.RegistrarCinematica(escena, "renato.introduccion");
        SesionJuego.RegistrarCinematica(escena, "renato.entrada");
        PermitirReintento(escena); SceneManager.LoadScene(escena); yield return null; yield return null;
        nivel = Object.FindFirstObjectByType<LevelManager>(); vista = Object.FindFirstObjectByType<CinemachineCamera>();
        jugadores = GameObject.FindGameObjectsWithTag("Player").OrderBy(g => g.name == IdentidadJugadores.Cooperativo ? 1 : 0)
            .Select(g => g.GetComponent<Health>()).ToArray();
        foreach (var h in jugadores) h.Invulnerable = true;
        if (!introduccion)
            yield return Esperar(() => jugadores.All(h => h.GetComponent<PlayerMovement>().enabled &&
                !(bool)typeof(PlayerShooting).GetProperty("BloqueadoPorDialogo", P).GetValue(h.GetComponent<PlayerShooting>())), "Combate preparado en " + escena + ".");
        var director = Object.FindFirstObjectByType<DirectorOleadas>();
        if (!introduccion && director != null) { director.StopAllCoroutines(); director.enabled = false; }
        Object.FindFirstObjectByType<BossController>()?.StopAllCoroutines();
        Object.FindFirstObjectByType<PadrePasta>()?.StopAllCoroutines();
        Object.FindFirstObjectByType<DiddyGonzalez>()?.StopAllCoroutines();
    }
    private static void Colocar(int i, Vector3 posicion)
    {
        var rb = jugadores[i].GetComponent<Rigidbody2D>(); rb.simulated = false; rb.position = posicion;
        jugadores[i].transform.position = posicion; Physics2D.SyncTransforms();
    }
    private static void Caer(int i)
    {
        jugadores[i].RestaurarVida(3);
        Check(jugadores[i].RecibirDanio(3), "Se aplica la muerte real de " + jugadores[i].name + ".");
    }
    private static void Objetivo(int i, string mensaje) => Check(vista.Target.TrackingTarget == jugadores[i].transform, mensaje);
    private static IEnumerator Recorrido()
    {
        yield return Cargar("Level1_Renato");
        var camara = Camera.main; camara.aspect = 4f / 3;
        var compositor = vista.GetComponent<CinemachinePositionComposer>();
        var limites = vista.GetComponent<CinemachineConfiner2D>();
        float zoom = vista.Lens.OrthographicSize; Vector3 damping = compositor.Damping;
        var forma = limites.BoundingShape2D; string encuadre = JsonUtility.ToJson(compositor.Composition);
        Check(vista.GetComponents<MonoBehaviour>().Count(c => c.GetType().Name == "SeguimientoCamaraCooperativo") == 1,
            "La cámara existente recibe un único controlador cooperativo.");
        Objetivo(0, "Con ambos vivos, la cámara sigue a Mateo.");
        float suelo = jugadores[0].transform.position.y;
        Colocar(0, new Vector3(-2, suelo, 0)); Colocar(1, new Vector3(2, suelo, 0));
        yield return new WaitForSeconds(.8f);
        Vector3 antes = camara.transform.position;
        Colocar(1, new Vector3(4, suelo, 0)); yield return new WaitForSeconds(.3f);
        Objetivo(0, "Mover a Lucas no roba el seguimiento cuando Mateo está vivo.");
        Check(Mathf.Abs(camara.transform.position.x - antes.x) < .15f, "El encuadre habitual de Mateo conserva su comportamiento.");

        typeof(LevelManager).GetField("retardo", P).SetValue(nivel, 2f);
        antes = camara.transform.position; Caer(0); yield return null; yield return null;
        Objetivo(1, "Al morir Mateo, la cámara sigue a Lucas durante la espera de reaparición.");
        Check(Mathf.Abs(camara.transform.position.x - antes.x) < 2f, "El cambio hacia Lucas comienza sin un salto de seis unidades.");
        yield return new WaitForSeconds(.5f);
        Check(camara.transform.position.x > antes.x + .5f, "La cámara se desplaza realmente hacia Lucas, no queda atada al lugar de la muerte.");
        Vector3 siguiendo = camara.transform.position;
        Colocar(1, new Vector3(1, suelo, 0)); yield return new WaitForSeconds(.5f);
        Check(camara.transform.position.x < siguiendo.x - .2f, "La cámara acompaña también los movimientos posteriores de Lucas.");
        Time.timeScale = 0; SesionJuego.EnPausa = true; antes = camara.transform.position;
        yield return new WaitForSecondsRealtime(.15f);
        Check(Vector3.Distance(camara.transform.position, antes) < .01f, "La pausa conserva el encuadre durante el seguimiento de Lucas.");
        SesionJuego.EnPausa = false; Time.timeScale = 1;
        yield return Esperar(() => jugadores[0].VidaActual > 0 && jugadores[0].gameObject.activeInHierarchy, "Mateo reaparece con su vida extra propia.");
        yield return null; yield return null; Objetivo(0, "Al reaparecer Mateo, recupera el seguimiento automáticamente.");
        Check(vista.Lens.OrthographicSize == zoom && compositor.Damping == damping && limites.BoundingShape2D == forma &&
            JsonUtility.ToJson(compositor.Composition) == encuadre, "El cambio conserva zoom, amortiguación, encuadre y límites originales.");
        Colocar(0, new Vector3(-1, suelo, 0)); jugadores[0].Invulnerable = true;
        Caer(1); yield return null; yield return null; Objetivo(0, "La muerte de Lucas mantiene el seguimiento de Mateo.");
        yield return Esperar(() => jugadores[1].VidaActual > 0 && jugadores[1].gameObject.activeInHierarchy, "Lucas reaparece sin cambiar la prioridad de cámara.");

        // Una cámara de cinemática puede reclamar otro objetivo y recuperarlo después.
        var objetivoCine = new GameObject("Objetivo temporal de cinemática");
        objetivoCine.transform.position = jugadores[0].transform.position;
        vista.Target.TrackingTarget = objetivoCine.transform; yield return null; yield return null;
        Check(vista.Target.TrackingTarget == objetivoCine.transform, "El seguimiento cooperativo respeta un objetivo temporal de cinemática.");
        vista.Target.TrackingTarget = jugadores[0].transform; Object.Destroy(objetivoCine); yield return null;
        SesionJuego.VidasExtra = 0; Caer(0); yield return null; yield return null; Objetivo(1, "Lucas conserva el seguimiento si Mateo se queda sin vidas extra.");
        yield return new WaitForSeconds(2.1f); Objetivo(1, "La ausencia permanente de Mateo no devuelve la cámara a su cuerpo.");
        Check(jugadores[0].VidaActual == 0 && SesionJuego.VidasExtraLucas == 2, "El seguimiento no revive jugadores ni altera las reservas de vidas.");
        Time.timeScale = 0; yield return Capturar("01-Lucas-superviviente", 1280, 720); Time.timeScale = 1;
        SesionJuego.VidasExtraLucas = 0; Caer(1); yield return null; yield return null;
        Check(vista.Target.TrackingTarget == null, "Sin supervivientes, la cámara deja de seguir cuerpos derrotados.");
        antes = camara.transform.position;
        Colocar(0, new Vector3(-8, suelo, 0)); Colocar(1, new Vector3(8, suelo, 0));
        yield return new WaitForSeconds(.2f);
        Check(Vector3.Distance(camara.transform.position, antes) < .02f, "Si ambos mueren, se conserva el último encuadre aunque los cuerpos cambien de posición.");

        yield return Cargar("Level1_Renato");
        typeof(LevelManager).GetField("retardo", P).SetValue(nivel, .4f); Caer(0); Caer(1);
        yield return null; yield return null;
        Check(vista.Target.TrackingTarget == null, "La cámara también se detiene cuando ambos esperan reaparecer.");
        yield return Esperar(() => jugadores.Any(h => h.VidaActual > 0 && h.gameObject.activeInHierarchy) && !SesionJuego.EnReaparicion,
            "La reaparición doble termina normalmente.");
        yield return null; yield return null;
        Objetivo(jugadores[0].VidaActual > 0 ? 0 : 1, "Tras la reaparición doble se recupera el seguimiento del jugador vivo con prioridad para Mateo.");

        yield return Cargar("Level1_Renato", true, true);
        var cine = Object.FindFirstObjectByType<CinematicaRenato>();
        yield return Esperar(() => cine.EnCurso && !Camera.main.GetComponent<CinemachineBrain>().enabled, "La cinemática inicial conserva el control de la cámara.");
        Objetivo(0, "La cinemática conserva el objetivo normal mientras ambos están vivos.");
        cine.Omitir(); yield return Esperar(() => !cine.EnCurso, "La cinemática puede omitirse normalmente.");
        Check(Camera.main.GetComponent<CinemachineBrain>().enabled, "Cinemachine recupera su control después de la cinemática.");
        yield return null; Objetivo(0, "Al terminar la cinemática, se mantiene el seguimiento habitual de Mateo.");

        yield return Cargar("Level1_Renato", false);
        Objetivo(0, "En solitario se conserva el seguimiento original de Mateo.");
        Check(!vista.GetComponents<MonoBehaviour>().Any(c => c.GetType().Name == "SeguimientoCamaraCooperativo"), "El modo solitario no incorpora el controlador cooperativo.");
        foreach (string escena in new[] { "Level2_PadrePasta", "Level3_Diddy" })
        {
            yield return Cargar(escena);
            Check(vista == null, "Se conserva la cámara fija de " + escena + ".");
            camara = Camera.main; antes = camara.transform.position; zoom = camara.orthographicSize;
            Caer(0); yield return null; yield return null;
            Colocar(1, jugadores[1].transform.position + Vector3.right * 2); yield return new WaitForSeconds(.2f);
            Check(Vector3.Distance(camara.transform.position, antes) < .01f && camara.orthographicSize == zoom,
                "La cámara fija conserva posición y zoom aunque Mateo muera y Lucas se mueva en " + escena + ".");
        }
    }
}
