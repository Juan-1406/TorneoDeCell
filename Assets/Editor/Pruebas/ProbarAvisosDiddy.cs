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

public static class ProbarAvisosDiddy
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static DiddyGonzalez jefe;
    private static Health[] jugadores;
    private static bool terminada;
    private static object Campo(string nombre) => typeof(DiddyGonzalez).GetField(nombre, Privado).GetValue(jefe);
    private static object Invocar(string nombre, params object[] args) => typeof(DiddyGonzalez).GetMethod(nombre, Privado).Invoke(jefe, args);
    private static IEnumerator Rutina(string nombre, params object[] args) => (IEnumerator)Invocar(nombre, args);
    private static IEnumerator Vigilar(IEnumerator rutina) { terminada = false; yield return rutina; terminada = true; }
    private static bool Cambiando => (bool)typeof(DiddyGonzalez).GetProperty("CambiandoDeFase", Privado).GetValue(jefe);
    private static MonoBehaviour Aviso => Campo("avisoZona") as MonoBehaviour;
    private static bool Visible => Aviso != null && (bool)Aviso.GetType().GetProperty("Visible", Privado).GetValue(Aviso);
    private static string Tipo => Visible ? Aviso.GetType().GetProperty("Tipo", Privado).GetValue(Aviso).ToString() : "Oculto";
    private static Bounds Zona => (Bounds)Aviso.GetType().GetProperty("Zona", Privado).GetValue(Aviso);
    private static IEnumerator Esperar(Func<bool> condicion, string texto, float maximo = 15)
    {
        float fin = Time.realtimeSinceStartup + maximo;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), texto);
    }
    public static void Run()
    {
        Ejecutar("Logs/Diddy-Avisos", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, EditorApplication.timeSinceStartup + 500);
    }
    private static IEnumerator Aislado()
    {
        var mando = Gamepad.current;
        var externos = Gamepad.all.Where(g => g != mando && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        try
        {
            // Regresión de contorno, focos, cámara, escudo y HUD con los nuevos avisos.
            yield return (IEnumerator)typeof(ProbarPulidoDiddy).GetMethod("Recorrido", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            yield return Recorrido();
        }
        finally { foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g); }
    }
    private static IEnumerator Capturas(string nombre, bool tres = false)
    {
        float escala = Time.timeScale; Time.timeScale = 0;
        yield return Capturar(nombre, 1280, 720);
        if (tres) { yield return Capturar(nombre, 2560, 1080); yield return Capturar(nombre, 1080, 2340); }
        Time.timeScale = escala;
    }
    private static IEnumerator Recorrido()
    {
        var config = typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo"); var estatico = BindingFlags.Static | BindingFlags.NonPublic;
        config.GetMethod("PrepararParaSelector", estatico).Invoke(null, null);
        config.GetMethod("MoverTeclado", estatico).Invoke(null, new object[] { -1 });
        config.GetMethod("MoverMando", estatico).Invoke(null, new object[] { 0, 1 });
        config.GetMethod("ConfirmarAsignacion", estatico).Invoke(null, null);
        PermitirReintento("Level3_Diddy"); SceneManager.LoadScene("Level3_Diddy"); yield return null; yield return null;
        jefe = Object.FindFirstObjectByType<DiddyGonzalez>(); jefe.StopAllCoroutines();
        jugadores = GameObject.FindGameObjectsWithTag("Player").Select(g => g.GetComponent<Health>()).ToArray();
        foreach (var h in jugadores) h.Invulnerable = true;
        Check(!Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "Relleno anunciado"),
            "El marcador rectangular relleno se ha retirado del encuentro.");
        foreach (var caso in new[] { ("Piscinazo", "Ola"), ("Corte", "Salto"), ("Eliminacion", "Cierre"), ("Cortina", "Refugio") })
        {
            jefe.StartCoroutine(Vigilar(Rutina(caso.Item1)));
            yield return Esperar(() => Tipo == caso.Item2, "El ataque " + caso.Item1 + " tiene una señal propia: " + caso.Item2 + ".");
            yield return new WaitForSeconds(.2f);
            Check(((LineRenderer)Campo("marca")).startColor.a == 0 && Aviso.GetComponentsInChildren<Collider2D>().Length == 0,
                "La señal " + caso.Item2 + " sustituye al cuadro y no altera las colisiones.");
            yield return Capturas("08-Aviso-" + caso.Item2, caso.Item2 == "Ola");
            yield return Esperar(() => terminada, "Finaliza el ataque " + caso.Item1 + ".");
            yield return null;
            Check(!Visible, "La señal " + caso.Item2 + " se retira al concluir la amenaza.");
            Invocar("LimpiarFlashes");
        }
        Invocar("ComenzarFase2"); yield return Esperar(() => !Cambiando, "El cambio a fase 2 limpia las señales anteriores.");
        jefe.StopAllCoroutines(); jefe.GetComponent<Health>().RestaurarVida(500);
        var barras = Object.FindObjectsByType<HealthBarUI>(FindObjectsSortMode.None).Select(b => (RectTransform)b.transform).ToArray();
        Vector2[] posiciones = barras.Select(b => b.anchoredPosition).ToArray();
        yield return Rutina("InvocarCamaras2");
        var drones = Object.FindObjectsByType<CamaraRoboticaDiddy>(FindObjectsSortMode.None);
        Check(drones.Length == 2, "Las dos cámaras de la fase 2 aparecen en una altura visible.");
        yield return Capturar("09-Camaras-visibles", 1280, 720, () => ComprobarCamaras(drones));
        yield return Capturar("09-Camaras-panoramicas", 2560, 1080, () => ComprobarCamaras(drones));
        yield return Capturar("09-Camaras-vertical", 1080, 2340, () => ComprobarCamaras(drones));
        yield return null; yield return null;
        Check(barras.Select((b, i) => Vector2.Distance(b.anchoredPosition, posiciones[i]) < .01f).All(v => v),
            "La posición de las vidas y del HUD permanece intacta.");
        Vector3 demasiadoAlto = Camera.main.ScreenToWorldPoint(new Vector3(Camera.main.pixelWidth * .18f, Camera.main.pixelHeight * .94f, 10));
        drones[0].transform.position = demasiadoAlto; yield return null; yield return null;
        ComprobarCamaras(drones);
        var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar(); yield return null;
        Vector3 quieto = drones[0].transform.position; yield return new WaitForSecondsRealtime(.2f);
        Check(drones[0].transform.position == quieto, "La pausa congela las cámaras en su nueva zona visible."); pausa.Reanudar();
        jefe.StartCoroutine(Vigilar(Rutina("Fotografia2")));
        yield return Esperar(() => Tipo == "Fotografia", "La fotografía de fase 2 utiliza esquinas de encuadre y obturador.");
        yield return new WaitForSeconds(.2f); yield return Capturas("10-Fotografia-fase2");
        yield return new WaitForSeconds(.48f);
        Vector3 fijo = Zona.center;
        var objetivo = (Health)Campo("ultimoObjetivoFoto2"); objetivo.GetComponent<Rigidbody2D>().position += Vector2.right;
        yield return new WaitForSeconds(.1f);
        Check(Vector3.Distance(fijo, Zona.center) < .01f, "Al fijarse la foto, el nuevo encuadre conserva la zona anunciada.");
        yield return Esperar(() => terminada, "La foto mantiene su secuencia original.");
        jefe.StartCoroutine(Vigilar(Rutina("Embestida2")));
        yield return Esperar(() => Tipo == "Embestida", "La embestida avisa mediante flechas en la dirección de la carrera.");
        Check(Mathf.Abs(Zona.size.y - 2.2f) < .01f, "El carril avisa la altura real del daño de la embestida.");
        yield return Capturas("11-Carril-embestida"); yield return Esperar(() => terminada, "La embestida se completa.");
        Invocar("ComenzarFase3"); yield return Esperar(() => !Cambiando, "La azotea conserva la transición y elimina señales del centro.");
        jefe.StopAllCoroutines(); foreach (var h in jugadores) h.Invulnerable = true;
        var metodo = typeof(DiddyGonzalez).GetMethod("EjecutarVigilancia3", Privado);
        jefe.StartCoroutine(Vigilar((IEnumerator)metodo.Invoke(jefe, new[] { Enum.ToObject(metodo.GetParameters()[0].ParameterType, 1) })));
        yield return Esperar(() => jefe.FotoVigilanciaFijada3 && Tipo == "Fotografia", "Los drones de fase 3 comparten el nuevo aviso fotográfico.");
        Check(Vector3.Distance(Zona.center, jefe.ZonaFotoVigilancia3.center) < .01f && Zona.size == jefe.ZonaFotoVigilancia3.size,
            "El encuadre de la azotea representa exactamente la zona real de la foto.");
        yield return Capturas("12-Fotografia-azotea", true);
        yield return Esperar(() => terminada, "La vigilancia de fase 3 concluye sin alterar su patrón.", 16);
        config.GetMethod("ReiniciarPorDefecto", estatico).Invoke(null, null);
        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        Check(!Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(m => m != null && m.GetType().Name == "AvisoZonaDiddy"),
            "Salir del nivel elimina las nuevas señales del escenario.");
    }
    private static Rect Pantalla(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>(); var camara = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var esquinas = new Vector3[4]; rect.GetWorldCorners(esquinas);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(camara, esquinas[0]), b = RectTransformUtility.WorldToScreenPoint(camara, esquinas[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }
    private static void ComprobarCamaras(CamaraRoboticaDiddy[] drones)
    {
        var obstaculos = Object.FindObjectsByType<HealthBarUI>(FindObjectsSortMode.None).Select(b => Pantalla((RectTransform)b.transform)).ToList();
        obstaculos.AddRange(Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)
            .Where(r => r.name == "Panel de oleada" || r.name == "Panel de recompensa").Select(Pantalla));
        foreach (var dron in drones)
        {
            Bounds caja = dron.GetComponentsInChildren<SpriteRenderer>().First(r => r.name == "Dibujo").bounds; caja.Expand(.25f);
            Vector3 a = Camera.main.WorldToScreenPoint(caja.min), b = Camera.main.WorldToScreenPoint(caja.max);
            var pantalla = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            Check(a.x >= 0 && b.x <= Camera.main.pixelWidth && a.y >= 0 && b.y <= Camera.main.pixelHeight && !obstaculos.Any(r => r.Overlaps(pantalla)),
                "La cámara está dentro del campo visible y no queda detrás de las vidas ni de los mensajes.");
        }
    }
}
