using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarDispositivosCooperativos
{
    private const BindingFlags Interno = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags Instancia = BindingFlags.Instance | BindingFlags.NonPublic;
    private static Type Config => typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo");
    private static Type Entrada => typeof(LevelManager).Assembly.GetType("EntradaJugador");
    private static Gamepad mando1, mando2;
    private static Keyboard teclado;
    private static Mouse raton;
    public static void Run() => Ejecutar("Logs/DispositivosCooperativos", Aislado);
    private static object C(string metodo, params object[] args) => Config.GetMethod(metodo, Interno).Invoke(null, args);
    private static T Prop<T>(string nombre) => (T)Config.GetProperty(nombre, Interno).GetValue(null);
    private static T E<T>(string metodo, params object[] args) => (T)Entrada.GetMethod(metodo, Interno).Invoke(null, args);
    private static void Teclas(params Key[] teclas) => InputSystem.QueueStateEvent(teclado, new KeyboardState(teclas));
    private static void Estado(Gamepad mando, GamepadState estado) => InputSystem.QueueStateEvent(mando, estado);
    private static IEnumerator Pulsar(Gamepad mando, GamepadState estado)
    {
        Estado(mando, estado); yield return null; yield return null;
        Estado(mando, new GamepadState()); yield return null; yield return null;
    }
    private static IEnumerator Aislado()
    {
        mando1 = Gamepad.current; teclado = Keyboard.current; raton = Mouse.current;
        var externos = Gamepad.all.Where(g => g != mando1 && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        try
        {
            yield return Recorrido();
            SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
            // También comprueba las funciones existentes del selector, su bloqueo y las apariencias.
            yield return (IEnumerator)typeof(ProbarAspectoCooperativo).GetMethod("Recorrido", Interno).Invoke(null, null);
        }
        finally
        {
            if (mando2 != null && mando2.added) InputSystem.RemoveDevice(mando2);
            C("ReiniciarPorDefecto");
            foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g);
        }
    }

    private static MonoBehaviour AbrirSelector()
    {
        var selector = Object.FindFirstObjectByType<LevelSelectUI>();
        typeof(LevelSelectUI).GetMethod("ElegirNivel", Instancia).Invoke(selector, new object[] { "Level2_PadrePasta" });
        return (MonoBehaviour)typeof(LevelSelectUI).GetField("menuElegirLado", Instancia).GetValue(selector);
    }
    private static GameObject[] Jugadores()
    {
        var todos = GameObject.FindGameObjectsWithTag("Player");
        return new[] { todos.Single(p => p.name != IdentidadJugadores.Cooperativo), todos.Single(p => p.name == IdentidadJugadores.Cooperativo) };
    }
    private static IEnumerator EsperarNivel()
    {
        float limite = Time.realtimeSinceStartup + 12;
        while ((SceneManager.GetActiveScene().name != "Level2_PadrePasta" || GameObject.FindGameObjectsWithTag("Player").Length != 2) &&
            Time.realtimeSinceStartup < limite) yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta" && GameObject.FindGameObjectsWithTag("Player").Length == 2,
            "La combinación seleccionada inicia un nivel con Mateo y Lucas.");
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        padre.StopAllCoroutines();
        typeof(PadrePasta).GetMethod("LimpiarAtaques", Instancia).Invoke(padre, null);
        padre.enabled = false;
        foreach (var p in Jugadores()) p.GetComponent<Health>().Invulnerable = true;
        yield return new WaitForSecondsRealtime(.25f);
    }

    private static IEnumerator Recorrido()
    {
        C("ReiniciarPorDefecto");
        Check(Prop<bool>("HayMandoConectado") && !Prop<bool>("HayDosMandos"), "Un mando se detecta al conectarlo, sin pulsar sus botones.");
        Check(Prop<bool>("TecladoHabilitado"), "Con un mando, el teclado está disponible.");
        PermitirReintento("Level2_PadrePasta");
        var menu = AbrirSelector(); yield return null; yield return null;
        yield return Tecla(Key.LeftArrow);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadRight));
        Check(Prop<bool>("EsCooperativo") && (bool)C("UsaTeclado", 0) && (Gamepad)C("MandoDe", 1) == mando1,
            "Teclado–mando asigna Mateo al teclado y Lucas al mando.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        yield return EsperarNivel();
        Teclas(Key.A); Estado(mando1, new GamepadState { leftStick = Vector2.right });
        yield return new WaitForSecondsRealtime(.12f);
        var jugadores = Jugadores();
        Check(jugadores[0].GetComponent<Rigidbody2D>().linearVelocity.x < -1 && jugadores[1].GetComponent<Rigidbody2D>().linearVelocity.x > 1,
            "Teclado y mando mueven a sus personajes simultáneamente en direcciones independientes.");
        Teclas(); Estado(mando1, new GamepadState()); yield return null; yield return null;
        Teclas(Key.E, Key.Q); yield return null; yield return null;
        Check(E<bool>("MantenidaPara", 0, "Attack") && E<bool>("MantenidaPara", 0, "Parry") &&
            !E<bool>("MantenidaPara", 1, "Attack") && !E<bool>("MantenidaPara", 1, "Parry"),
            "Disparo y parry del teclado solo corresponden a Mateo.");
        Teclas(); Estado(mando1, new GamepadState { rightTrigger = 1, leftTrigger = 1 }); yield return null; yield return null;
        Check(!E<bool>("MantenidaPara", 0, "Attack") && E<bool>("MantenidaPara", 1, "Attack") && E<bool>("MantenidaPara", 1, "Parry"),
            "Disparo y parry del mando solo corresponden a Lucas.");
        Estado(mando1, new GamepadState()); yield return null; yield return null;

        mando2 = InputSystem.AddDevice<Gamepad>(); yield return null; yield return null;
        Check(Prop<bool>("HayDosMandos") && !Prop<bool>("TecladoHabilitado"), "Conectar el segundo mando bloquea el teclado de inmediato.");
        Check(Prop<bool>("EsCooperativo") && (Gamepad)C("MandoDe", 0) == mando2 && (Gamepad)C("MandoDe", 1) == mando1,
            "Al conectar el segundo mando durante la partida, ocupa el lugar del teclado sin cambiar al otro jugador.");
        yield return ComprobarTecladoBloqueado();

        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        C("ReiniciarPorDefecto");
        menu = AbrirSelector(); yield return null; yield return null;
        Check(Convert.ToInt32(Config.GetProperty("LadoTeclado", Interno).GetValue(null)) == 0,
            "Con dos mandos, el teclado no ocupa ningún lado del selector.");
        Check(menu.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("Desactivado")),
            "El selector indica que el teclado está desactivado.");
        Teclas(Key.RightArrow, Key.Enter, Key.Escape); yield return null; yield return null;
        Check(menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect" && !Prop<bool>("EsCooperativo"),
            "El teclado no puede cambiar de lado, confirmar ni cancelar al haber dos mandos.");
        Teclas(); yield return null; yield return null;
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadLeft));
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.DpadRight));
        Check(Prop<bool>("EsCooperativo") && !(bool)C("UsaTeclado", 0) && !(bool)C("UsaTeclado", 1),
            "Mando–mando forma el cooperativo sin ningún jugador de teclado.");
        yield return Capturar("Dos-mandos-teclado-bloqueado", 1920, 1080);
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.South));
        yield return EsperarNivel();
        Check((Gamepad)C("MandoDe", 0) == mando1 && (Gamepad)C("MandoDe", 1) == mando2,
            "La partida conserva exactamente los mandos elegidos para cada personaje.");
        Estado(mando1, new GamepadState { leftStick = Vector2.left });
        Estado(mando2, new GamepadState { leftStick = Vector2.right });
        yield return new WaitForSecondsRealtime(.12f);
        jugadores = Jugadores();
        Check(jugadores[0].GetComponent<Rigidbody2D>().linearVelocity.x < -1 && jugadores[1].GetComponent<Rigidbody2D>().linearVelocity.x > 1,
            "Ambos mandos pueden mover a Mateo y Lucas al mismo tiempo.");
        Estado(mando1, new GamepadState()); Estado(mando2, new GamepadState()); yield return null; yield return null;
        Estado(mando2, new GamepadState { rightTrigger = 1, leftTrigger = 1 }); yield return null; yield return null;
        Check(!E<bool>("MantenidaPara", 0, "Attack") && E<bool>("MantenidaPara", 1, "Attack") && E<bool>("MantenidaPara", 1, "Parry"),
            "Los gatillos del segundo mando no disparan ni hacen parry con el primer jugador.");
        Estado(mando2, new GamepadState()); yield return null; yield return null;
        yield return ComprobarTecladoBloqueado();

        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.Start));
        Check(SesionJuego.EnPausa, "Los jugadores pueden abrir la pausa desde el mando.");
        var entradaUI = EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        Check(entradaUI.actionsAsset.devices.HasValue && entradaUI.actionsAsset.devices.Value.All(d => d is Gamepad),
            "La pausa también filtra su propio asset de UI para aceptar únicamente mandos.");
        GameObject foco = EventSystem.current.currentSelectedGameObject;
        Teclas(Key.DownArrow, Key.Enter, Key.Escape); yield return null; yield return null;
        Check(SesionJuego.EnPausa && EventSystem.current.currentSelectedGameObject == foco,
            "Una tercera persona no puede navegar, confirmar ni cerrar la pausa con el teclado.");
        Teclas(); yield return null; yield return null;
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.Start));
        Check(!SesionJuego.EnPausa, "El mando puede reanudar la partida.");

        InputSystem.RemoveDevice(mando2); yield return null; yield return null;
        Check(Prop<bool>("EsCooperativo") && !Prop<bool>("TecladoHabilitado") && (Gamepad)C("MandoDe", 1) == null,
            "Una desconexión mantiene el cooperativo y no entrega el personaje al teclado.");
        yield return ComprobarTecladoBloqueado();
        InputSystem.AddDevice(mando2); yield return null; yield return null;
        Check((Gamepad)C("MandoDe", 0) == mando1 && (Gamepad)C("MandoDe", 1) == mando2,
            "Reconectar el mando recupera su personaje original.");
        InputSystem.RemoveDevice(mando2); yield return null; yield return null;
        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        Check(Prop<bool>("TecladoHabilitado"), "El teclado se recupera al regresar al selector con un solo mando, antes de abrir Elegir lado.");
        Check(!EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset.devices.HasValue,
            "La interfaz restaura su acceso a teclado y ratón al abandonar la partida con dos mandos.");
        var focoSelector = EventSystem.current.currentSelectedGameObject;
        yield return Tecla(Key.DownArrow);
        Check(EventSystem.current.currentSelectedGameObject != focoSelector,
            "El teclado vuelve a poder navegar por el selector después de terminar la partida con mandos.");
        menu = AbrirSelector(); yield return null; yield return null;
        Check(Prop<bool>("TecladoHabilitado") && menu.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "TECLADO"),
            "Al volver al selector con un solo mando, vuelve a estar disponible teclado–mando.");
        menu.GetType().GetMethod("Cerrar", Instancia).Invoke(menu, null);
        C("ReiniciarPorDefecto");
    }

    private static IEnumerator ComprobarTecladoBloqueado()
    {
        Teclas(Key.A, Key.D, Key.W, Key.S, Key.E, Key.Q, Key.Space, Key.Escape, Key.Enter, Key.LeftShift);
        InputSystem.QueueStateEvent(raton, new MouseState { position = new Vector2(1500, 900) }.WithButton(MouseButton.Left).WithButton(MouseButton.Right));
        yield return null; yield return null;
        foreach (int jugador in new[] { 0, 1 })
        {
            Check(E<Vector2>("MovimientoPara", jugador) == Vector2.zero && E<Vector2>("MiradaPara", jugador) == Vector2.zero,
                "Teclado y ratón no mueven ni apuntan con el jugador " + (jugador + 1) + ".");
            Check(new[] { "Attack", "Parry", "Jump", "Crouch", "Dash", "AimLock", "Pause" }.All(a => !E<bool>("MantenidaPara", jugador, a)),
                "Teclado y ratón no activan ninguna acción del jugador " + (jugador + 1) + ".");
        }
        Check(!SesionJuego.EnPausa && !E<bool>("Pulsada", "Pause"), "Escape no interrumpe el combate con dos mandos.");
        Teclas(); InputSystem.QueueStateEvent(raton, new MouseState()); yield return null; yield return null;
    }
}
