#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEditor;

// Editor input/status adapter only. All combat remains in DiddyGonzalez.
[DisallowMultipleComponent]
public sealed class DepuracionDiddyEditor : MonoBehaviour
{
    private static DepuracionDiddyEditor actual;
    private static string escenaPendiente;
    private static int fasePendiente, vidasPendientes;
    private static int[] saludPendiente;
    private static bool invulnerable;
    private DiddyGonzalez jefe;
    private bool cargando;
    private GUIStyle estilo;
    private InputActionMap atajos;
    private readonly Queue<Key> pendientes = new Queue<Key>();
    private static double siguienteRevision;
    private static readonly Key[] teclas = { Key.J, Key.K, Key.L, Key.I, Key.U, Key.O, Key.P, Key.T, Key.Y, Key.H };
    internal bool Lista { get; set; } = true;
    internal int FaseActual => jefe.Fase3Activa ? 3 : jefe.Fase2Activa ? 2 : 1;
    internal static bool InvulnerabilidadActiva => invulnerable;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarEstado()
    {
        actual = null; escenaPendiente = null; fasePendiente = 0;
        vidasPendientes = 0; saludPendiente = null; invulnerable = false;
        siguienteRevision = 0;
    }

    // Also covers entering Play with scene reload disabled and recompiling scripts
    // while already playing: Diddy.Start does not run again in those cases.
    [InitializeOnLoadMethod]
    private static void RegistrarRecuperacion()
    {
        EditorApplication.update -= ComprobarControlador;
        EditorApplication.update += ComprobarControlador;
        siguienteRevision = 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegistrarEscenas()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        foreach (var raiz in escena.GetRootGameObjects())
            foreach (var propietario in raiz.GetComponentsInChildren<DiddyGonzalez>()) Asegurar(propietario);
    }

    private static void ComprobarControlador()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling ||
            EditorApplication.timeSinceStartup < siguienteRevision) return;
        siguienteRevision = EditorApplication.timeSinceStartup + .5;
        foreach (var propietario in FindObjectsByType<DiddyGonzalez>(FindObjectsSortMode.None)) Asegurar(propietario);
    }

    internal static DepuracionDiddyEditor Asegurar(DiddyGonzalez propietario)
    {
        var depuracion = propietario.GetComponent<DepuracionDiddyEditor>();
        if (depuracion == null) depuracion = propietario.gameObject.AddComponent<DepuracionDiddyEditor>();
        depuracion.Configurar(propietario);
        if (!depuracion.enabled)
        {
            depuracion.enabled = true;
            Debug.Log("[Diddy pruebas] Controlador reactivado.", propietario);
        }
        return depuracion;
    }

    internal void Configurar(DiddyGonzalez propietario)
    {
        if (jefe == propietario && actual == this) return;
        jefe = propietario;
        if (escenaPendiente != gameObject.scene.path) invulnerable = false;
        actual = this;
        Debug.Log("[Diddy pruebas] Controlador activo en " + gameObject.scene.name +
            ". J/K/L: fases; I: invulnerabilidad; U: salud/vidas; O: reiniciar; P: lluvia; T: fichas; Y: rayo; H: drones A/B/C. Enfoca Game.", this);
    }

    internal bool ConsumirDestino(out int fase)
    {
        fase = fasePendiente;
        bool pendiente = escenaPendiente == gameObject.scene.path && fase >= 1 && fase <= 3;
        escenaPendiente = null; fasePendiente = 0;
        Lista = !pendiente;
        return pendiente;
    }

    internal static bool Protege(Health salud) => invulnerable && actual != null &&
        salud != null && salud.gameObject.scene == actual.gameObject.scene && salud.CompareTag("Player");

    private List<Health> Participantes()
    {
        var jugadores = new List<Health>();
        foreach (var h in FindObjectsByType<Health>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (h.gameObject.scene == gameObject.scene && h.CompareTag("Player")) jugadores.Add(h);
        jugadores.Sort((a, b) => a.GetComponent<PlayerMovement>().IndiceJugador.CompareTo(b.GetComponent<PlayerMovement>().IndiceJugador));
        return jugadores;
    }

    private void OnEnable()
    {
        // Rebuild delegates after hot reload as well as after component reactivation.
        atajos?.Dispose();
        atajos = new InputActionMap("DiddyEditor");
        // A local map does not inherit the Player/UI device filter used in
        // gamepad-only mode, nor modify the project's normal combat bindings.
        foreach (var tecla in teclas)
        {
            Key capturada = tecla;
            var accion = atajos.AddAction(tecla.ToString(), InputActionType.Button, "<Keyboard>/" + tecla.ToString().ToLowerInvariant());
            accion.performed += _ => RegistrarPulsacion(capturada);
        }
        atajos.Enable();
    }

    private void OnDisable()
    {
        atajos?.Disable();
        atajos?.Dispose();
        atajos = null;
        pendientes.Clear();
    }

    private void RegistrarPulsacion(Key tecla)
    {
        Debug.Log("[Diddy pruebas] Tecla " + tecla + " detectada.", this);
        if (cargando || jefe == null || !Lista)
        {
            Debug.LogWarning("[Diddy pruebas] Espera a que termine la carga de fase y vuelve a pulsar " + tecla + ".", this);
            return;
        }
        pendientes.Enqueue(tecla);
    }

    private void Update()
    {
        // Scene loads must run outside Input System callbacks. Queuing also avoids
        // relying on wasPressedThisFrame being read in a matching input update.
        if (cargando || jefe == null || !Lista || pendientes.Count == 0) return;
        switch (pendientes.Dequeue())
        {
            case Key.J: CambiarFase(1); break;
            case Key.K: CambiarFase(2); break;
            case Key.L: CambiarFase(3); break;
            case Key.I:
                invulnerable = !invulnerable;
                Debug.Log("[Diddy pruebas] Invulnerabilidad " + (invulnerable ? "ACTIVADA" : "DESACTIVADA") + ".", this);
                break;
            case Key.U: RestaurarMateo(); break;
            case Key.O: CambiarFase(FaseActual); break;
            case Key.P: jefe.ProbarLluviaEditor(); break;
            case Key.T: jefe.ProbarFichasEditor(); break;
            case Key.Y: jefe.ProbarRayoEditor(); break;
            case Key.H: jefe.ProbarVigilanciaEditor(); break;
        }
    }

    internal bool CambiarFase(int fase, bool curar = false)
    {
        if (cargando || !Lista || jefe == null) return false;
        if (!jefe.TieneFasePruebasEditor(fase))
        {
            Debug.LogWarning("[Diddy pruebas] Fase " + fase + " no disponible: revisa las referencias de recursos del jefe.", this);
            return false;
        }
        var cargador = FindFirstObjectByType<SceneLoader>();
        if (cargador == null) { Debug.LogWarning("Diddy: falta SceneLoader para reiniciar las pruebas.", this); return false; }
        int vidas = curar ? SesionJuego.VidasIniciales : Mathf.Max(1, SesionJuego.VidasExtra);
        var jugadores = Participantes();
        int[] salud = new int[jugadores.Count];
        for (int i = 0; i < jugadores.Count; i++)
            salud[i] = curar || jugadores[i].VidaActual <= 0 ? jugadores[i].VidaMaxima : jugadores[i].VidaActual;
        escenaPendiente = gameObject.scene.path; fasePendiente = fase;
        vidasPendientes = vidas; saludPendiente = salud;
        // Unload destroys all remaining scene effects, parts, enemies and UI.
        // Only an accepted load disables this boss, invoking its existing OnDisable
        // cleanup immediately. A rejected load leaves the encounter untouched.
        cargando = true;
        Debug.Log("[Diddy pruebas] Cargando fase " + fase + "...", this);
        string repeticionPrevia = SesionJuego.EscenaRepeticion;
        SesionJuego.HabilitarRepeticion(gameObject.scene.name);
        if (cargador.IntentarCargarEscena(gameObject.scene.name))
        {
            if (jefe != null) jefe.enabled = false;
            return true;
        }
        SesionJuego.HabilitarRepeticion(repeticionPrevia);
        escenaPendiente = null; fasePendiente = 0; saludPendiente = null; cargando = false;
        Debug.LogError("No se pudo recargar la escena de Diddy para las pruebas.", this);
        return false;
    }

    internal void RestaurarParticipantes()
    {
        var jugadores = Participantes();
        for (int i = 0; i < jugadores.Count; i++)
            jugadores[i].RestaurarVida(saludPendiente != null && i < saludPendiente.Length ? saludPendiente[i] : jugadores[i].VidaMaxima);
        FindFirstObjectByType<LevelManager>()?.RestaurarMateoPruebasDiddy(false, vidasPendientes);
        saludPendiente = null;
    }

    internal void RestaurarMateo()
    {
        var nivel = FindFirstObjectByType<LevelManager>();
        // During death/respawn, reload the same phase instead of interrupting the
        // existing death coroutine halfway through restoring controls and physics.
        if (nivel == null || !nivel.RestaurarMateoPruebasDiddy(true, SesionJuego.VidasIniciales))
        {
            Debug.Log("[Diddy pruebas] Salud/vidas: reinicio limpio de fase por muerte o reaparicion en curso.", this);
            CambiarFase(FaseActual, true);
        }
        else Debug.Log("[Diddy pruebas] Salud y vidas restauradas.", this);
    }

    private void OnGUI()
    {
        if (!Application.isPlaying || jefe == null) return;
        if (estilo == null) estilo = new GUIStyle(GUI.skin.box) { fontSize = 12, alignment = TextAnchor.MiddleLeft, wordWrap = true };
        string texto = "DIDDY · EDITOR | Fase " + FaseActual + " | Invulnerabilidad: " + (invulnerable ? "ACTIVA" : "desactivada") +
            "\nJ/K/L: fases 1/2/3 · I: invulnerabilidad · U: salud/vidas · O: reiniciar · P: lluvia · T: fichas · Y: rayo · H: drones A/B/C"+
            (jefe.Fase3Activa&&jefe.VigilanciaEnCurso3?"\nDrones: "+(char)('A'+(int)jefe.UltimoPatronVigilancia3)+" - "+jefe.UltimoPatronVigilancia3:"");
        float ancho = Mathf.Min(550f, Screen.width - 16f);
        GUI.Box(new Rect(8f, Screen.height - 90f, ancho, 82f), texto, estilo);
    }

    private void OnDestroy()
    {
        atajos?.Dispose();
        if (actual == this) actual = null;
    }
}
#endif
