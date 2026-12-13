using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarPrologoComic
{
    private static ComicNarrativo datos;
    private static bool existia, restaurado;
    private static int valor;
    public static void AbrirMenuReal()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Escenas/MainMenu.unity");
    }
    public static void Run()
    {
        datos = Resources.Load<ComicNarrativo>("PrologoTorneoCell");
        if (datos == null) throw new InvalidOperationException("Falta el prólogo configurado.");
        existia = PlayerPrefs.HasKey(datos.ClaveGuardado); valor = PlayerPrefs.GetInt(datos.ClaveGuardado);
        EditorApplication.quitting += Restaurar;
        string[] argumentos = Environment.GetCommandLineArgs(); int i = Array.IndexOf(argumentos, "-resultadosPrologo");
        Ejecutar(i >= 0 ? argumentos[i + 1] : "Logs/PrologoComic", Pruebas);
    }
    public static void RunMenuYaVisto()
    {
        datos = Resources.Load<ComicNarrativo>("PrologoTorneoCell");
        if (Environment.GetCommandLineArgs().Contains("-restablecerPrologoPrueba")) datos.ReiniciarVisto();
        System.IO.Directory.CreateDirectory("Logs/MenuAfiche");
        existia = PlayerPrefs.HasKey(datos.ClaveGuardado); valor = PlayerPrefs.GetInt(datos.ClaveGuardado);
        EditorApplication.quitting += Restaurar; datos.MarcarVisto();
        ProbarMenuAfiche.Run();
    }
    private static void Restaurar()
    {
        if (restaurado || datos == null) return;
        restaurado = true;
        if (existia) PlayerPrefs.SetInt(datos.ClaveGuardado, valor); else PlayerPrefs.DeleteKey(datos.ClaveGuardado);
        PlayerPrefs.Save(); EditorApplication.quitting -= Restaurar;
    }
    private static ReproductorComic Lector => Object.FindFirstObjectByType<ReproductorComic>();
    private static IEnumerator Hasta(Func<bool> condicion, string mensaje, float segundos = 6)
    {
        float limite = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        if (!condicion()) Debug.Log("Diagnóstico: " + mensaje + "; escena=" + SceneManager.GetActiveScene().name + "; lector=" + (Lector == null ? "null" : Lector.EnCurso+" pagina="+Lector.PaginaActual+" viñeta="+Lector.VinetaActual+" completado="+Lector.Completado) + "; transicion="+TransicionPapelAfiche.EnCurso);
        Check(condicion(), mensaje);
    }
    private static IEnumerator Menu()
    {
        SceneManager.LoadScene("MainMenu"); yield return null; yield return null;
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(Screen.width-2,Screen.height-2) });
        yield return null; yield return null;
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(Object.FindFirstObjectByType<MenuAfiche>().Jugar.gameObject);
        Check(Object.FindFirstObjectByType<MenuAfiche>() != null, "Menú principal original disponible.");
    }
    private static IEnumerator Clic(Vector2 posicion)
    {
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = posicion }.WithButton(MouseButton.Left));
        yield return null; yield return null;
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = posicion });
        yield return null; yield return null;
    }
    private static IEnumerator CapturarComicMenu(string nombre, int ancho, int alto, Action comprobar = null)
    {
        yield return ProbarMenuPausa.Capturar(nombre, ancho, alto, () => {
            foreach (var menu in Object.FindObjectsByType<MenuAfiche>(FindObjectsSortMode.None)) menu.ActualizarComposicion();
            Canvas.ForceUpdateCanvases();
            comprobar?.Invoke();
        });
        Canvas.ForceUpdateCanvases();
        foreach (var menu in Object.FindObjectsByType<MenuAfiche>(FindObjectsSortMode.None)) menu.ActualizarComposicion();
        Canvas.ForceUpdateCanvases();
        yield return null;
    }
    private static float Area(Vector2[] puntos)
    {
        float suma = 0;
        for (int i = 0; i < puntos.Length; i++) { var a = puntos[i]; var b = puntos[(i + 1) % puntos.Length]; suma += a.x * b.y - b.x * a.y; }
        return Mathf.Abs(suma) * .5f;
    }
    private static void Aspecto()
    {
        var lector = Lector; var marco = lector.Marco;
        var padre = (RectTransform)marco.parent;
        Check(Mathf.Abs(marco.rect.width / marco.rect.height - 1672f / 941f) < .001f,
            "La imagen conserva exactamente su proporción original.");
        Check(marco.rect.width <= padre.rect.width + .1f && marco.rect.height <= padre.rect.height + .1f,
            "La página completa cabe en el área de lectura sin recortar contenido.");
    }
    private static IEnumerator Pruebas()
    {
        try { yield return Recorrido(); }
        finally { Restaurar(); }
    }
    private static IEnumerator Recorrido()
    {
        Check(datos.Valido && datos.paginas.Length == 4 && datos.paginas.Sum(p => p.vinetas.Length) == 19,
            "Cuatro páginas definitivas y 19 viñetas configuradas.");
        foreach (var pagina in datos.paginas)
        {
            Check(Mathf.Abs(pagina.vinetas.Sum(v => Area(v.region)) - 1) < .00001f,
                "Las regiones cubren toda la página, incluidas las divisiones diagonales.");
            Check(pagina.vinetas.All(v => v.region.All(p => p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1)),
                "Los polígonos permanecen dentro de la imagen.");
        }
        var progresos = new[] { "jefe_derrotado_0", "jefe_derrotado_1", "jefe_derrotado_2", "jefe_derrotado_3", "padre_pasta_fase_1_superada" };
        var progresoAntes = progresos.Select(k => PlayerPrefs.GetInt(k, -1)).ToArray();
        foreach (bool visto in new[] { false, true })
        {
            if (visto) datos.MarcarVisto(); else datos.ReiniciarVisto();
            yield return Menu();
            var menuReal = Object.FindFirstObjectByType<MenuAfiche>();
            Check(menuReal.VerPrologo != null && menuReal.VerPrologo.IsInteractable(), "Ver prólogo existe en el menú real.");
            Check(menuReal.Salir.navigation.selectOnDown == menuReal.VerPrologo &&
                menuReal.VerPrologo.navigation.selectOnDown == menuReal.Jugar, "La navegación incluye Ver prólogo sin perder Jugar ni Salir.");
            yield return CapturarComicMenu("Menu-Ver-Prologo",1280,720);
            yield return Clic(RectTransformUtility.WorldToScreenPoint(null,menuReal.VerPrologo.transform.position));
            yield return Hasta(() => Lector != null && Lector.EnCurso,"Clic en Ver prólogo abre el cómic, visto=" + visto);
            Check(!menuReal.Jugar.interactable && !menuReal.Salir.interactable && !menuReal.VerPrologo.interactable,
                "El lector bloquea los tres botones del menú de fondo.");
            yield return new WaitForSecondsRealtime(.3f);
            yield return CapturarComicMenu("Ver-Prologo-Real",1280,720);
            yield return Tecla(Key.Escape);
            yield return Hasta(() => Lector == null && !menuReal.EnTransicion, "Omitir la repetición devuelve al menú real.");
            Check(SceneManager.GetActiveScene().name == "MainMenu" && datos.Visto == visto,
                "Ver prólogo conserva el guardado y no inicia una partida.");
            Check(menuReal.Jugar.interactable && menuReal.Salir.interactable && menuReal.VerPrologo.interactable,
                "El menú queda utilizable después de repetir el prólogo.");
            yield return Tecla(Key.Escape);
            Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == menuReal.Salir.gameObject,
                "Escape sigue seleccionando Salir desde el nuevo botón.");
        }
        foreach (bool visto in new[] { false, true })
        {
            if (visto) datos.MarcarVisto(); else datos.ReiniciarVisto();
            yield return Menu();
            Object.FindFirstObjectByType<MenuAfiche>().ProbarPrologo();
            yield return Hasta(() => Lector != null && Lector.EnCurso, "La previsualización abre el prólogo con visto=" + visto);
            Check(datos.Visto == visto, "La previsualización no cambia el guardado al abrir.");
            yield return new WaitForSecondsRealtime(.2f);
            yield return Tecla(Key.Escape);
            yield return Hasta(() => SceneManager.GetActiveScene().name == "LevelSelect" && !TransicionPapelAfiche.EnCurso,
                "La previsualización conserva el destino de Jugar.");
            Check(datos.Visto == visto, "La previsualización no cambia el guardado al saltar.");
        }
        datos.ReiniciarVisto(); yield return Menu();
        MantenerTeclas(Key.Enter);
        yield return Hasta(() => Lector != null && Lector.EnCurso, "Jugar por primera vez abre el cómic antes de cambiar de escena.");
        var lector = Lector;
        yield return new WaitForSecondsRealtime(.3f);
        Check(lector.PaginaActual == 0 && lector.VinetaActual == 0 && lector.VinetasVisibles == 1,
            "Enter mantenido desde Jugar no salta la primera viñeta.");
        MantenerTeclas(); yield return null; yield return null;
        Check(SceneManager.GetActiveScene().name == "MainMenu" && !datos.Visto, "El prólogo incompleto todavía no se marca como visto.");
        yield return CapturarComicMenu("01-primera-vineta", 1280, 720, Aspecto);
        yield return CapturarComicMenu("02-formato-vertical", 1080, 1920, Aspecto);
        yield return Tecla(Key.Enter);
        Check(lector.VinetaActual == 1 && lector.VinetasVisibles == 2, "Enter revela una viñeta y conserva la anterior.");
        Vector2 centro = RectTransformUtility.WorldToScreenPoint(null, lector.Marco.position);
        MantenerTeclas(Key.Enter);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = centro }.WithButton(MouseButton.Left));
        yield return null; yield return null;
        Check(lector.VinetaActual == 2, "Enter y clic en el mismo cuadro producen un solo avance.");
        MantenerTeclas(); InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = centro });
        yield return null; yield return null;
        yield return CapturarComicMenu("03-diagonales-pagina-1", 1280, 720, Aspecto);
        yield return Clic(centro);
        Check(lector.VinetaActual == 3 && lector.VinetasVisibles == 4, "El clic izquierdo revela exactamente la siguiente viñeta.");
        yield return Tecla(Key.Enter);
        Check(lector.VinetaActual == 4 && lector.VinetasVisibles == 5, "Se completa la primera página progresivamente.");
        yield return new WaitForSecondsRealtime(.25f);
        yield return CapturarComicMenu("04-pagina-1-completa", 1280, 720);
        for (int pagina = 1; pagina < 4; pagina++)
        {
            yield return Tecla(Key.Enter);
            Check(lector.PaginaActual == pagina && lector.VinetaActual == 0 && lector.VinetasVisibles == 1,
                "Página " + (pagina + 1) + " comienza con una sola viñeta.");
            for (int v = 1; v < datos.paginas[pagina].vinetas.Length; v++) yield return Tecla(Key.Enter);
            yield return new WaitForSecondsRealtime(.25f);
            yield return CapturarComicMenu("Pagina-" + (pagina + 1) + "-completa", 1280, 720);
        }
        yield return Tecla(Key.Enter);
        yield return Hasta(() => SceneManager.GetActiveScene().name == "LevelSelect" && !TransicionPapelAfiche.EnCurso,
            "La última viñeta continúa al selector con la transición de papel original.");
        Check(datos.Visto, "Completar el cómic persiste su estado visto.");
        yield return Menu(); yield return Tecla(Key.Enter);
        yield return Hasta(() => SceneManager.GetActiveScene().name == "LevelSelect" && !TransicionPapelAfiche.EnCurso,
            "Jugar de nuevo va directamente al destino original.");
        Check(Lector == null, "El prólogo visto no se crea al volver a Jugar.");

        datos.ReiniciarVisto(); yield return Menu(); yield return Tecla(Key.Enter);
        yield return Hasta(() => Lector != null && Lector.EnCurso, "El reinicio específico permite probar el prólogo otra vez.");
        var boton = GameObject.Find("Saltar prólogo").GetComponent<RectTransform>();
        yield return Clic(RectTransformUtility.WorldToScreenPoint(null, boton.position));
        yield return Hasta(() => SceneManager.GetActiveScene().name == "LevelSelect" && !TransicionPapelAfiche.EnCurso,
            "Saltar prólogo continúa al mismo destino sin atravesar el resto de viñetas.");
        Check(datos.Visto, "Omitir también evita repeticiones involuntarias.");

        datos.ReiniciarVisto(); yield return Menu(); yield return Tecla(Key.Enter);
        yield return Hasta(() => Lector != null && Lector.EnCurso, "Prólogo disponible para comprobar la tecla de omisión.");
        yield return Tecla(Key.Escape);
        yield return Hasta(() => SceneManager.GetActiveScene().name == "LevelSelect" && datos.Visto && !TransicionPapelAfiche.EnCurso,
            "Escape omite y guarda el prólogo sin activar Salir en el menú de fondo.");

        // Recorre el prólogo de producción completo, con sus tiempos reales, desde Jugar.
        datos.ReiniciarVisto(); yield return Menu();
        var menuAutomatico=Object.FindFirstObjectByType<MenuAfiche>();
        yield return Clic(RectTransformUtility.WorldToScreenPoint(null,menuAutomatico.Jugar.transform.position));
        yield return Hasta(() => Lector != null && Lector.EnCurso,"Jugar por clic inicia el prólogo automático real.");
        var vistos = new List<string>(); float limiteAuto = Time.realtimeSinceStartup + 100;
        while (Lector != null && Lector.EnCurso && Time.realtimeSinceStartup < limiteAuto)
        {
            string clave = Lector.PaginaActual + ":" + Lector.VinetaActual;
            if (vistos.Count == 0 || vistos[vistos.Count - 1] != clave) vistos.Add(clave);
            yield return null;
        }
        var esperados = new List<string>();
        for (int p = 0; p < datos.paginas.Length; p++) for (int v = 0; v < datos.paginas[p].vinetas.Length; v++) esperados.Add(p + ":" + v);
        Check(vistos.SequenceEqual(esperados), "Las 19 viñetas avanzan automáticamente con sus tiempos originales desde el menú real.");
        yield return Hasta(() => SceneManager.GetActiveScene().name == "LevelSelect" && !TransicionPapelAfiche.EnCurso,
            "El prólogo automático completo llega al destino original de Jugar.");
        Check(datos.Visto && datos.paginas.SelectMany(p => p.vinetas).All(v => v.segundos >= 2 && v.segundos <= 5),
            "Se guarda visto y se conservan los tiempos originales.");
        yield return Menu();
        var menuRepetir=Object.FindFirstObjectByType<MenuAfiche>();
        yield return Clic(RectTransformUtility.WorldToScreenPoint(null,menuRepetir.VerPrologo.transform.position));
        yield return Hasta(() => Lector != null && Lector.EnCurso, "La repetición sigue disponible después de completar Jugar.");
        yield return new WaitForSecondsRealtime(.3f);
        for (int p = 0; p < datos.paginas.Length; p++)
            for (int v = 0; v < datos.paginas[p].vinetas.Length; v++) yield return Tecla(Key.Enter);
        yield return Hasta(() => Lector == null && !menuRepetir.EnTransicion, "Completar Ver prólogo también vuelve al menú.");
        Check(SceneManager.GetActiveScene().name == "MainMenu" && datos.Visto,"Completar la repetición conserva la partida y la marca de visto.");
        yield return CapturarComicMenu("Menu-Restaurado",1280,720);
        Check(progresos.Select((k, i) => PlayerPrefs.GetInt(k, -1) == progresoAntes[i]).All(v => v),
            "La marca del cómic no altera logros ni fases guardadas.");
        Check(Lector == null, "No queda un lector oculto después de volver al menú.");
    }
}
