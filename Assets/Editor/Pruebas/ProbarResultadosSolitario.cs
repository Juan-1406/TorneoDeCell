using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarResultadosSolitario
{
    private const BindingFlags P = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic;
    private static LevelManager nivel;
    private static Health mateo;
    private static object Datos => typeof(LevelManager).GetField("estadisticas", P).GetValue(nivel);
    private static object Propios => Datos.GetType().GetMethod("Jugador", P).Invoke(Datos, new object[] { 0 });
    private static GameObject Resultado => (GameObject)typeof(LevelManager).GetField("resultados", P).GetValue(nivel);
    private static object C(string metodo, params object[] args) => typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo").GetMethod(metodo, S).Invoke(null, args);
    private static readonly Dictionary<string, int?> Preferencias = new Dictionary<string, int?>();
    private static Gamepad[] externos;
    private static bool desbloqueo, restaurado;
    public static void Run()
    {
        Ejecutar("Logs/Resultados-Solitario", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", S).SetValue(null, EditorApplication.timeSinceStartup + 500);
    }
    private static void Record(string escena, int valor)
    {
        string clave = "record_nivel_" + escena;
        if (!Preferencias.ContainsKey(clave)) Preferencias[clave] = PlayerPrefs.HasKey(clave) ? PlayerPrefs.GetInt(clave) : (int?)null;
        PlayerPrefs.SetInt(clave, valor);
    }
    private static void AlSalir(PlayModeStateChange estado) { if (estado == PlayModeStateChange.ExitingPlayMode) Restaurar(); }
    private static void Restaurar()
    {
        if (restaurado) return; restaurado = true;
        foreach (var p in Preferencias) if (p.Value.HasValue) PlayerPrefs.SetInt(p.Key, p.Value.Value); else PlayerPrefs.DeleteKey(p.Key);
        PlayerPrefs.Save(); ProgresoJuego.EstablecerDesbloqueoPruebas(desbloqueo);
        foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g);
        EditorApplication.playModeStateChanged -= AlSalir;
    }
    private static IEnumerator Aislado()
    {
        restaurado = false; Preferencias.Clear(); desbloqueo = ProgresoJuego.DesbloqueoPruebasActivo;
        externos = Gamepad.all.Where(g => g != Gamepad.current && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        EditorApplication.playModeStateChanged += AlSalir;
        ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        try
        {
            yield return Recorrido();
            // La franja y la navegación son compartidas: verificar también el flujo cooperativo completo.
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(2, 2) });
            yield return null; yield return null;
            yield return (IEnumerator)typeof(ProbarResultadosCooperativos).GetMethod("Aislado", S).Invoke(null, null);
        }
        finally { Restaurar(); }
    }
    private static IEnumerator Esperar(Func<bool> condicion, string mensaje, float maximo = 20)
    {
        float fin = Time.realtimeSinceStartup + maximo;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), mensaje);
    }
    private static void Obtener()
    {
        nivel = Object.FindFirstObjectByType<LevelManager>(); mateo = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        mateo.Invulnerable = true; typeof(LevelManager).GetField("retardo", P).SetValue(nivel, .05f);
    }
    private static IEnumerator Cargar(string escena, bool mando = false)
    {
        Time.timeScale = 1; SesionJuego.Reiniciar(); C("ReiniciarPorDefecto");
        if (mando) { C("PrepararParaSelector"); C("MoverMando", 0, -1); C("ConfirmarAsignacion"); }
        SesionJuego.RegistrarCinematica(escena, "renato.introduccion"); SesionJuego.RegistrarCinematica(escena, "renato.entrada");
        SceneManager.LoadScene(escena); yield return null; yield return null; Obtener();
        yield return Esperar(() => mateo.GetComponent<PlayerMovement>().enabled && !(bool)typeof(PlayerShooting)
            .GetProperty("BloqueadoPorDialogo", P).GetValue(mateo.GetComponent<PlayerShooting>()), "Mateo recibe sus controles en " + escena + ".");
        Object.FindFirstObjectByType<BossController>()?.StopAllCoroutines();
        Object.FindFirstObjectByType<PadrePasta>()?.StopAllCoroutines();
        Object.FindFirstObjectByType<DiddyGonzalez>()?.StopAllCoroutines();
        var director = Object.FindFirstObjectByType<DirectorOleadas>(); if (director != null) { director.StopAllCoroutines(); director.enabled = false; }
    }
    private static void Ganar()
    {
        Datos.GetType().GetProperty("Segundos", P).SetValue(Datos, 123.08f);
        typeof(LevelManager).GetMethod("AlVencerJefe", P).Invoke(nivel, null);
    }
    private static Button Boton(string nombre) => Resultado.GetComponentsInChildren<Button>().Single(b => b.name == nombre);
    private static TMP_Text Valor(string nombre) => Resultado.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Valor de " + nombre);
    private static IEnumerator Lista() => Esperar(() => Resultado != null && Boton("Revancha").interactable, "Los botones de victoria quedan listos para recibir una nueva pulsación.");
    private static bool NuevoRecord => Resultado.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "¡Nuevo récord!");
    private static IEnumerator Recorrido()
    {
        Record("Level1_Renato", 0); yield return Cargar("Level1_Renato");
        var parry = mateo.GetComponent<PlayerParry>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jugador/Mateo/Proyectiles/Prefabs/Bala.prefab");
        for (int i = 0; i < 8; i++)
        {
            parry.StartCoroutine((IEnumerator)typeof(PlayerParry).GetMethod("Parry", P).Invoke(parry, null));
            var bala = Object.Instantiate(prefab, mateo.transform.position + Vector3.right, Quaternion.identity).GetComponent<Bullet>();
            bala.gameObject.layer = LayerMask.NameToLayer("EnemyBullet"); bala.Disparar(Vector2.left);
            Check(parry.IntentarParry(bala), "Se registra un parry perfecto real de Mateo.");
            Object.Destroy(bala.gameObject); yield return new WaitForSeconds(.25f);
        }
        mateo.RestaurarVida(3); Check(mateo.RecibirDanio(3), "Se aplica una muerte real en solitario.");
        yield return Esperar(() => mateo.VidaActual == 3 && !SesionJuego.EnReaparicion, "Mateo reaparece con una vida extra.");
        Check((int)Propios.GetType().GetProperty("VidasExtraUsadas", P).GetValue(Propios) == 1 && SesionJuego.VidasExtra == 2,
            "El recuento registra la vida utilizada sin cambiar las reglas de reaparición.");
        Ganar(); yield return Lista();
        Check(Valor("Parrys perfectos").text == "8" && Valor("Daño recibido").text == "3" && Valor("Vidas extra usadas").text == "1",
            "La tarjeta muestra parrys, daño y vidas utilizadas reales del combate.");
        Check(Valor("PUNTUACIÓN FINAL").text == "8.250" && Valor("TIEMPO").text == "02:03.08" &&
            Valor("RÉCORD PERSONAL").text == "8.250" && NuevoRecord, "La franja conserva la fórmula de puntuación y anuncia un récord superior al anterior.");
        Check(Resultado.GetComponentsInChildren<TMP_Text>().All(t => t.text != "MODO INDIVIDUAL" && t.text != "LUCAS") &&
            Resultado.GetComponentsInChildren<Image>().Single(i => i.name == "Celebración de Mateo").sprite != null, "Solo aparecen Mateo y su pose de victoria, sin el subtítulo eliminado.");
        foreach (var formato in new[] { new Vector2Int(1280, 720), new Vector2Int(2560, 1080), new Vector2Int(1080, 2340) })
            yield return Capturar("Solo-01-Victoria-Mateo", formato.x, formato.y, () => Diseno(formato));
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "Revancha recibe el foco inicial en solitario.");
        EventSystem.current.SetSelectedGameObject(null); yield return null; yield return null;
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "La pantalla individual recupera el foco si se pierde.");
        yield return Clic(new Vector2(2, 2));
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "Un clic en el fondo conserva la selección.");
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = RectEnPantalla((RectTransform)Boton("Elegir nivel").transform, null).center });
        yield return null; yield return null;
        Check(EventSystem.current.currentSelectedGameObject == Boton("Elegir nivel").gameObject, "El ratón destaca Elegir nivel.");
        yield return Tecla(Key.LeftArrow); yield return Tecla(Key.Enter); yield return null; Obtener();
        Check(Resultado == null && (int)Propios.GetType().GetProperty("VidasExtraUsadas", P).GetValue(Propios) == 0 && SesionJuego.VidasExtra == 3,
            "Revancha reinicia vidas utilizadas, salud y reserva del nuevo intento.");
        Record("Level1_Renato", 10000); Ganar(); yield return Lista();
        Check(!NuevoRecord && Valor("RÉCORD PERSONAL").text == "10.000", "Un resultado inferior conserva la marca anterior sin mostrar Nuevo récord.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        Check(EventSystem.current.currentSelectedGameObject == Boton("Elegir nivel").gameObject, "El mando también navega en los resultados individuales.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.South)); yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect" && EventSystem.current.sendNavigationEvents, "Cruz abre la selección de niveles y restaura la navegación.");

        Record("Level1_Renato", 6000); yield return Cargar("Level1_Renato", true);
        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
        yield return null; yield return null; Ganar(); yield return new WaitForSecondsRealtime(.3f);
        Check(Resultado != null && !NuevoRecord && Valor("RÉCORD PERSONAL").text == "6.000" &&
            EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject,
            "Empatar el récord no lo anuncia como nuevo; mantener Cruz y el stick al ganar no activa botones ni mueve la selección.");
        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState()); yield return null; yield return null;
        yield return Tecla(Key.RightArrow); yield return Tecla(Key.Enter);
        Check(Resultado != null && EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject,
            "El teclado no interfiere si Mateo tiene asignado exclusivamente un mando.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.South)); yield return null; Obtener();
        Check(Resultado == null, "El mando asignado confirma una revancha individual.");

        yield return Cargar("Level2_PadrePasta"); Ganar(); yield return Lista();
        Check(Resultado.GetComponentsInChildren<Transform>().Any(t => t.name == "Victoria de Mateo") && Valor("Vidas extra usadas").text == "0",
            "Padre Pasta utiliza el diseño individual y no inventa vidas utilizadas.");
        yield return Clic(RectEnPantalla((RectTransform)Boton("Elegir nivel").transform, null).center); yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "El ratón confirma Elegir nivel en solitario.");

        yield return Cargar("Level3_Diddy");
        var diddy = Object.FindFirstObjectByType<DiddyGonzalez>();
        typeof(DiddyGonzalez).GetMethod("ComenzarFase2", P).Invoke(diddy, null);
        yield return Esperar(() => !(bool)typeof(DiddyGonzalez).GetProperty("CambiandoDeFase", P).GetValue(diddy), "Diddy termina su transición a la fase 2.");
        diddy.StopAllCoroutines(); typeof(DiddyGonzalez).GetMethod("ComenzarFase3", P).Invoke(diddy, null);
        yield return Esperar(() => !(bool)typeof(DiddyGonzalez).GetProperty("CambiandoDeFase", P).GetValue(diddy), "Diddy termina su transición a la fase 3.");
        diddy.StopAllCoroutines(); Ganar(); yield return Lista();
        Check(Resultado.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "¡VICTORIA FINAL!") && Boton("Menú principal") != null && Valor("Vidas extra usadas").text == "0",
            "La victoria final conserva el título, el menú principal y distingue vidas ganadas de vidas utilizadas.");
        yield return Capturar("Solo-02-Victoria-final-Diddy", 1280, 720, () => Diseno(new Vector2Int(1280, 720)));
        yield return Clic(RectEnPantalla((RectTransform)Boton("Menú principal").transform, null).center); yield return null;
        Check(SceneManager.GetActiveScene().name == "MainMenu", "El botón final vuelve al menú principal.");
    }
    private static void Diseno(Vector2Int formato)
    {
        var cartel = Resultado.GetComponentsInChildren<RectTransform>().Single(t => t.name == "Victoria de Mateo");
        var marco = RectEnPantalla(cartel, Camera.main);
        Check(marco.xMin >= 0 && marco.xMax <= formato.x && marco.yMin >= 0 && marco.yMax <= formato.y,
            "La pantalla individual cabe dentro del área segura en " + formato + ".");
        var retrato = Resultado.GetComponentsInChildren<Image>().Single(i => i.name == "Celebración de Mateo");
        foreach (var fila in new[] { "Parrys perfectos", "Daño recibido", "Vidas extra usadas" })
            Check(!RectEnPantalla(retrato.rectTransform, Camera.main).Overlaps(RectEnPantalla((RectTransform)Valor(fila).transform.parent, Camera.main)),
                "La ilustración no tapa " + fila + " en " + formato + ".");
        foreach (var t in cartel.GetComponentsInChildren<TMP_Text>())
        {
            t.ForceMeshUpdate(); Check(!t.isTextOverflowing, "Se muestra completo «" + t.text + "» en " + formato + ".");
        }
    }
}
