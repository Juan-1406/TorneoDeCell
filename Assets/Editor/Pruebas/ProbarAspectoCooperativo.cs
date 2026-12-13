using System;
using System.Collections;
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

public static class ProbarAspectoCooperativo
{
    private const BindingFlags Interno = BindingFlags.NonPublic | BindingFlags.Instance;
    private static Type Configuracion => typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo");
    private static void Reiniciar() => Configuracion.GetMethod("ReiniciarPorDefecto", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
    public static void Run() => Ejecutar("Logs/AspectoCooperativo", Recorrido);

    private static IEnumerator Esperar(Func<bool> condicion, string mensaje)
    {
        float limite = Time.realtimeSinceStartup + 15;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        Check(condicion(), mensaje);
    }

    private static IEnumerator Recorrido()
    {
        var aspecto = AspectoCooperativo.Cargar();
        Check(aspecto != null && aspecto.pose != null && aspecto.azul != null, "Pose y paleta cooperativa incluidas en Resources.");
        Check(!ShaderUtil.ShaderHasError(aspecto.azul.shader), "El shader de la ropa azul compila.");
        // Activa el mando de prueba por el mismo evento de entrada que usa el juego.
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        Reiniciar();
        PermitirReintento("Level2_PadrePasta");
        var selector = Object.FindFirstObjectByType<LevelSelectUI>();
        GameObject focoAnterior = EventSystem.current.currentSelectedGameObject;
        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState().WithButton(GamepadButton.South));
        typeof(LevelSelectUI).GetMethod("ElegirNivel", Interno).Invoke(selector, new object[] { "Level2_PadrePasta" });
        yield return null; yield return null;
        var menu = selector.GetType().GetField("menuElegirLado", Interno).GetValue(selector) as MonoBehaviour;
        Check(menu != null && menu.gameObject.activeSelf, "Un mando activo abre la asignación de lados.");
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "Mantener la confirmación al abrir no inicia el nivel accidentalmente.");
        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState());
        yield return null; yield return null;
        yield return ComprobarAislamiento(selector, menu, focoAnterior);
        Check(Convert.ToInt32(Configuracion.GetProperty("LadoTeclado", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)) == 0 &&
            Convert.ToInt32(Configuracion.GetMethod("ObtenerLadoMando", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { 0 })) == 0,
            "Cada apertura deja teclado y mando en el centro sin elegir personaje automáticamente.");
        Check(menu.GetComponentsInChildren<CanvasGroup>().Where(g => g.name.StartsWith("Ficha ")).All(g => Mathf.Approximately(((RectTransform)g.transform).anchoredPosition.x, 0)),
            "Las tres fichas de dispositivos aparecen centradas al abrir Elegir lado.");
        Check(menu.GetComponentsInChildren<Graphic>().Count(g => g.GetType().Name == "IconoDispositivo") == 3,
            "Teclado y ambos mandos tienen iconos geométricos independientes de la fuente.");
        Check(menu.GetComponentsInChildren<TMP_Text>().All(t => !t.text.Contains("🎮") && !t.text.Contains("⌨")),
            "Las fichas no contienen los glifos que aparecían como cuadrados.");
        var textosSelector = menu.GetComponentsInChildren<TMP_Text>();
        Check(textosSelector.Any(t => t.text.Replace("\n", " ") == "MATEO") &&
            textosSelector.Any(t => t.text.Replace("\n", " ") == "LUCAS"),
            "El selector presenta a Mateo y Lucas con sus nombres completos.");
        var teclasDelIcono = menu.GetComponentsInChildren<Graphic>()
            .Single(g => g.GetType().Name == "IconoDispositivo" && g.transform.parent.name == "Icono teclado")
            .GetComponentsInChildren<TMP_Text>();
        Check(new[] { "W", "A", "S", "D" }.All(letra => teclasDelIcono.Count(t => t.text == letra) == 1),
            "El teclado muestra únicamente las cuatro teclas WASD de la referencia.");
        var vistas = menu.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Vista Mateo")).ToArray();
        Check(vistas.Length == 2 && vistas.All(i => i.sprite == aspecto.pose), "Ambos lados muestran la misma identidad y silueta de Mateo.");
        Check(vistas.Single(i => i.name == "Vista Mateo 2").material == aspecto.azul &&
            vistas.Single(i => i.name == "Vista Mateo").material != aspecto.azul,
            "El selector aplica la ropa azul únicamente al jugador 2.");
        yield return Capturar("Selector-un-mando", 1280, 720);
        yield return Capturar("Selector-panoramico", 2560, 1080);
        yield return Capturar("Selector-vertical", 1080, 2340);

        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.South));
        Check(menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "Confirmar sin asignar ningún dispositivo no inicia una partida.");
        yield return Tecla(Key.LeftArrow);
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        Check((bool)Configuracion.GetProperty("EsCooperativo", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null),
            "La cruceta asigna el mando a Mateo 2 y mantiene el teclado en Mateo.");
        yield return Capturar("Selector-cooperativo", 1920, 1080, () => {
            foreach (var vista in vistas)
            {
                Rect retrato = RectEnPantalla(vista.rectTransform, Camera.main);
                foreach (var ficha in menu.GetComponentsInChildren<CanvasGroup>().Where(g => g.name.StartsWith("Ficha ")))
                    Check(!retrato.Overlaps(RectEnPantalla((RectTransform)ficha.transform, Camera.main)),
                        "Las fichas asignadas dejan visible la apariencia de " + vista.name + ".");
            }
        });
        yield return Tecla(Key.Enter);
        Check(menu.gameObject.activeSelf, "Mateo listo espera la confirmación independiente de Lucas.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.South));
        yield return Esperar(() => SceneManager.GetActiveScene().name == "Level2_PadrePasta" &&
            GameObject.FindGameObjectsWithTag("Player").Length == 2, "Confirmar inicia un nivel con ambos jugadores.");
        yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        padre.StopAllCoroutines();
        typeof(PadrePasta).GetMethod("LimpiarAtaques", Interno).Invoke(padre, null);
        var segundo = GameObject.Find(IdentidadJugadores.Cooperativo);
        var primero = GameObject.FindGameObjectsWithTag("Player").Single(p => p != segundo);
        Check(segundo.GetComponent<SpriteRenderer>().sharedMaterial == aspecto.azul &&
            primero.GetComponent<SpriteRenderer>().sharedMaterial != aspecto.azul,
            "El personaje cooperativo lleva su paleta y el primer jugador conserva la original.");
        Check(segundo.GetComponent<SpriteRenderer>().color == Color.white, "La piel y el pelo no reciben el antiguo tinte azul global.");
        var nombresHud = Object.FindFirstObjectByType<HudCombate>().GetComponentsInChildren<TMP_Text>();
        Check(nombresHud.Any(t => t.text == "MATEO") && nombresHud.Any(t => t.text == "LUCAS"),
            "Ambas barras de vida muestran los nombres nuevos.");
        var barra = GameObject.Find("Barra " + IdentidadJugadores.Cooperativo).GetComponent<HealthBarUI>();
        var estado = barra.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Estado");
        segundo.GetComponent<Health>().RestaurarVida(2);
        Check(estado.text == "JUGADOR 2" && estado.color.b > estado.color.g,
            "El HUD conserva la identidad del jugador 2 y su acento azul al actualizar la vida.");
        segundo.GetComponent<Health>().RestaurarVida(1);
        Check(estado.text == "¡CRÍTICA!", "La vida crítica conserva su aviso prioritario.");
        segundo.GetComponent<Health>().RestaurarVida(3);
        var acciones = segundo.GetComponent<AnimacionAccionesMateo>();
        Check(acciones.Imagen.sharedMaterial == aspecto.azul, "Las animaciones de acciones usan la misma ropa azul.");
        typeof(AnimacionAccionesMateo).GetMethod("Intentar", Interno).Invoke(acciones, new object[] { .5f });
        yield return null; yield return null;
        Check(acciones.Activa && acciones.Imagen.sharedMaterial == aspecto.azul, "El parry conserva el aspecto del jugador 2.");
        yield return Capturar("Combate-dos-jugadores", 1920, 1080);
        yield return CompararPaletas(aspecto);

        Reiniciar();
        SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        Check(GameObject.FindGameObjectsWithTag("Player").Length == 1 &&
            GameObject.FindGameObjectWithTag("Player").GetComponent<SpriteRenderer>().sharedMaterial != aspecto.azul,
            "Una partida individual sigue mostrando al Mateo original.");
        Check(!ShaderUtil.ShaderHasError(aspecto.azul.shader), "El shader no presenta errores tras renderizar sprites, retratos y máscaras.");
    }

    private static IEnumerator ComprobarAislamiento(LevelSelectUI selector, MonoBehaviour menu, GameObject focoAnterior)
    {
        var grupo = (CanvasGroup)typeof(LevelSelectUI).GetField("interaccionNiveles", Interno).GetValue(selector);
        var abrir = typeof(LevelSelectUI).GetMethod("ElegirNivel", Interno);
        var escenaPendiente = menu.GetType().GetField("escenaPendiente", Interno);
        Check(!grupo.interactable && !grupo.blocksRaycasts && grupo.GetComponentsInChildren<Button>().All(b => !b.IsInteractable()),
            "El diálogo bloquea la navegación, los clics y las acciones de todos los botones del selector.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadDown));
        yield return EstadoMando(new GamepadState { leftStick = Vector2.up });
        yield return Tecla(Key.DownArrow);
        Check(EventSystem.current.currentSelectedGameObject == menu.gameObject,
            "Cruceta, palanca y teclado conservan el foco en Elegir lado.");
        abrir.Invoke(selector, new object[] { "Level1_Renato" });
        selector.AbrirCartaConmemorativa();
        var carta = (GameObject)typeof(LevelSelectUI).GetField("cartaConmemorativa", Interno).GetValue(selector);
        Check((string)escenaPendiente.GetValue(menu) == "Level2_PadrePasta" && !carta.activeSelf,
            "Los eventos del fondo no cambian el nivel pendiente ni abren otra pantalla.");
        var volver = (Button)typeof(LevelSelectUI).GetField("botonVolver", Interno).GetValue(selector);
        yield return Clic(RectTransformUtility.WorldToScreenPoint(null, volver.transform.position));
        Check(menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "El clic sobre Volver detrás del diálogo no atraviesa el bloqueo.");
        yield return Tecla(Key.LeftArrow);
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        yield return Tecla(Key.Escape);
        Check(menu.gameObject.activeSelf && !grupo.interactable && !grupo.blocksRaycasts &&
            EventSystem.current.currentSelectedGameObject == menu.gameObject,
            "El primer Escape libera el lado del teclado y mantiene el bloqueo y el foco dentro del diálogo.");
        yield return Tecla(Key.Escape);
        Check(!menu.gameObject.activeSelf && grupo.interactable && grupo.blocksRaycasts &&
            SceneManager.GetActiveScene().name == "LevelSelect", "Sin personajes elegidos, Escape cierra Elegir lado y reactiva el selector.");
        Check(EventSystem.current.currentSelectedGameObject == focoAnterior,
            "Cancelar devuelve el foco al botón que estaba seleccionado antes de abrir.");
        abrir.Invoke(selector, new object[] { "Level2_PadrePasta" });
        yield return null; yield return null;
        Check(!(bool)Configuracion.GetProperty("EsCooperativo", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) &&
            Convert.ToInt32(Configuracion.GetProperty("LadoTeclado", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)) == 0 &&
            Convert.ToInt32(Configuracion.GetMethod("ObtenerLadoMando", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { 0 })) == 0,
            "Cancelar una selección y reabrirla devuelve todos los dispositivos al centro.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.East));
        Check(!menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "El botón Volver del mando no se propaga al menú principal.");
        abrir.Invoke(selector, new object[] { "Level2_PadrePasta" });
        yield return null; yield return null;
        Check(menu.gameObject.activeSelf && !grupo.interactable,
            "Se puede reabrir el diálogo y recuperar el bloqueo del fondo.");
    }

    private static IEnumerator CompararPaletas(AspectoCooperativo aspecto)
    {
        // Escenario temporal para revisar ambos trajes al mismo tamaño, sin tocar escenas del proyecto.
        var camara = Camera.main;
        var camaraMuestra = new GameObject("Cámara comparación cooperativa", typeof(Camera)).GetComponent<Camera>();
        var lienzos = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled).ToArray();
        var muestras = new GameObject[2];
        try
        {
            foreach (var c in lienzos) c.enabled = false;
            camara.tag = "Untagged";
            camaraMuestra.tag = "MainCamera";
            camaraMuestra.transform.position = new Vector3(0, .1f, -10);
            camaraMuestra.orthographic = true;
            camaraMuestra.orthographicSize = 1.35f;
            camaraMuestra.cullingMask = 1 << 31;
            camaraMuestra.clearFlags = CameraClearFlags.SolidColor;
            camaraMuestra.backgroundColor = new Color32(14, 20, 34, 255);
            for (int i = 0; i < 2; i++)
            {
                muestras[i] = new GameObject("Muestra " + i, typeof(SpriteRenderer));
                muestras[i].layer = 31;
                muestras[i].transform.position = new Vector3(i == 0 ? -.8f : .8f, 0, 0);
                var dibujo = muestras[i].GetComponent<SpriteRenderer>();
                dibujo.sprite = aspecto.pose;
                if (i == 1) dibujo.sharedMaterial = aspecto.azul;
            }
            yield return Capturar("Comparacion-Mateo-y-Mateo2", 1280, 720);
        }
        finally
        {
            foreach (var go in muestras) if (go != null) Object.Destroy(go);
            foreach (var c in lienzos) if (c != null) c.enabled = true;
            camara.tag = "MainCamera";
            Object.Destroy(camaraMuestra.gameObject);
        }
    }
}
