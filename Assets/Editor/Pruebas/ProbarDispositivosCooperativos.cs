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
    private static bool[] Listos(MonoBehaviour menu) => (bool[])menu.GetType().GetField("listos", Instancia).GetValue(menu);
    private static Transform AyudaJugador(MonoBehaviour menu, bool lucas) => menu.GetComponentsInChildren<Transform>()
        .Single(t => t.name == (lucas ? "Lado MATEO 2" : "Lado MATEO")).Find("Confirmación del jugador");
    private static bool Escudo(GameObject jugador) => (bool)typeof(PlayerParry).GetProperty("EscudoActivo", Instancia)
        .GetValue(jugador.GetComponent<PlayerParry>());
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
            yield return Capturar("Rivales-del-torneo", 1280, 720);
            yield return Capturar("Rivales-panoramico", 2560, 1080);
            yield return Capturar("Rivales-vertical", 1080, 2340);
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
    private static IEnumerator EsperarNivel(int cantidad = 2)
    {
        float limite = Time.realtimeSinceStartup + 12;
        while ((SceneManager.GetActiveScene().name != "Level2_PadrePasta" || GameObject.FindGameObjectsWithTag("Player").Length != cantidad) &&
            Time.realtimeSinceStartup < limite) yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta" && GameObject.FindGameObjectsWithTag("Player").Length == cantidad,
            "La combinación seleccionada inicia un nivel con " + cantidad + " jugador(es).");
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        padre.StopAllCoroutines();
        typeof(PadrePasta).GetMethod("LimpiarAtaques", Instancia).Invoke(padre, null);
        padre.enabled = false;
        foreach (var p in GameObject.FindGameObjectsWithTag("Player")) p.GetComponent<Health>().Invulnerable = true;
        yield return new WaitForSecondsRealtime(.25f);
    }

    private static IEnumerator Recorrido()
    {
        C("ReiniciarPorDefecto");
        Check(Prop<bool>("HayMandoConectado") && !Prop<bool>("HayDosMandos"), "Un mando se detecta al conectarlo, sin pulsar sus botones.");
        Check(Prop<bool>("TecladoHabilitado"), "Con un mando, el teclado está disponible.");
        PermitirReintento("Level2_PadrePasta");
        var menu = AbrirSelector(); yield return null; yield return null;
        yield return ComprobarOrdenYExclusividad(menu);
        yield return ComprobarVolverPorDispositivo(menu);
        yield return Tecla(Key.LeftArrow);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadRight));
        Check(Prop<bool>("EsCooperativo") && (bool)C("UsaTeclado", 0) && (Gamepad)C("MandoDe", 1) == mando1,
            "Teclado–mando asigna Mateo al teclado y Lucas al mando.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        Check(menu.gameObject.activeSelf && !Listos(menu)[0] && Listos(menu)[1],
            "Lucas confirma únicamente su estado y espera a Mateo desde el teclado.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        Check(menu.gameObject.activeSelf && Listos(menu).All(l => !l) && LadoMando(0) == 1 && LadoTeclado() == -1,
            "Repetir la confirmación del mando quita Listo a Lucas sin cambiar las asignaciones.");
        Check(AyudaJugador(menu, true).GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Marcar listo"),
            "La ayuda de Lucas vuelve a indicar Marcar listo después de quitar su confirmación.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        yield return Capturar("Listo-Lucas-espera-Mateo", 1920, 1080);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadLeft));
        Check(Listos(menu).All(l => !l), "Cambiar la asignación cancela las confirmaciones anteriores.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadRight));
        yield return Tecla(Key.Enter);
        Check(menu.gameObject.activeSelf && Listos(menu)[0] && !Listos(menu)[1],
            "Mateo confirma desde su teclado y espera a Lucas, sin iniciar antes de tiempo.");
        Check(AyudaJugador(menu, false).GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Quitar listo") &&
            AyudaJugador(menu, false).GetComponentsInChildren<Transform>().Any(t => t.name == "Tecla ENTER"),
            "Mateo muestra Enter y Quitar listo junto al personaje cuando juega con teclado.");
        yield return Tecla(Key.Enter);
        Check(menu.gameObject.activeSelf && Listos(menu).All(l => !l) && LadoTeclado() == -1 && LadoMando(0) == 1,
            "Enter también quita Listo a Mateo sin modificar su lado ni el de Lucas.");
        Teclas(Key.Enter); yield return null; yield return null;
        yield return new WaitForSecondsRealtime(.15f);
        Check(Listos(menu)[0] && !Listos(menu)[1], "Mantener Enter pulsado no alterna repetidamente el estado Listo.");
        Teclas(); yield return null; yield return null;
        yield return Capturar("Listo-Mateo-espera-Lucas", 1280, 720);
        yield return Capturar("Listo-panoramico", 2560, 1080);
        yield return Capturar("Listo-vertical", 1080, 2340);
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
        yield return new WaitForSecondsRealtime(.7f);
        Estado(mando1, new GamepadState().WithButton(GamepadButton.RightShoulder)); yield return null; yield return null;
        Check(E<bool>("MantenidaPara", 1, "Parry") && Escudo(jugadores[1]) && !Escudo(jugadores[0]),
            "R1/RB activa el escudo de parry de Lucas sin activar el de Mateo.");
        Estado(mando1, new GamepadState()); yield return null; yield return null;
        Check(InputSystem.actions.FindAction("Player/Parry", true).bindings.Any(b => b.path == "<Gamepad>/rightShoulder"),
            "El mapa de acciones también incluye R1/RB para las partidas individuales sin selector.");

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
        yield return ComprobarVolverDosMandos(menu);
        yield return Capturar("Dos-mandos-teclado-bloqueado", 1920, 1080);
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.South));
        Check(menu.gameObject.activeSelf && !Listos(menu)[0] && Listos(menu)[1],
            "En mando–mando, el segundo mando solo confirma a Lucas.");
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.South));
        Check(Listos(menu).All(l => !l) && LadoMando(0) == -1 && LadoMando(1) == 1,
            "En mando–mando, Lucas puede quitar Listo conservando ambos dispositivos asignados.");
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.South));
        InputSystem.DisableDevice(mando2); yield return null; yield return null;
        Check(Listos(menu).All(l => !l), "Desconectar un dispositivo del selector invalida las confirmaciones.");
        InputSystem.EnableDevice(mando2); yield return null; yield return null;
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.DpadRight));
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        Check(menu.gameObject.activeSelf && Listos(menu)[0] && !Listos(menu)[1],
            "Reconectar exige una nueva confirmación desde el mando de Lucas.");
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
        yield return new WaitForSecondsRealtime(.7f);
        Estado(mando1, new GamepadState().WithButton(GamepadButton.RightShoulder)); yield return null; yield return null;
        Check(Escudo(jugadores[0]) && !Escudo(jugadores[1]), "R1/RB del primer mando activa exclusivamente el parry de Mateo.");
        Estado(mando1, new GamepadState()); yield return null; yield return null;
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
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadDown));
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadDown));
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        var controles = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
        Check(controles.Any(t => t.text == "R1") && controles.Any(t => t.text == "L2") &&
            controles.All(t => !t.text.Contains("RB") && !t.text.Contains("LT")),
            "Los controles de pausa muestran solo R1 y L2 de PlayStation para el parry.");
        yield return Capturar("Controles-parry-mando", 1920, 1080);
        yield return Capturar("Controles-parry-vertical", 1080, 2340);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.East));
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
        yield return ComprobarPartidasIndividuales();
    }

    private static int LadoTeclado() => Convert.ToInt32(Config.GetProperty("LadoTeclado", Interno).GetValue(null));
    private static int LadoMando(int indice) => Convert.ToInt32(C("ObtenerLadoMando", indice));

    private static IEnumerator ComprobarVolverPorDispositivo(MonoBehaviour menu)
    {
        yield return Tecla(Key.LeftArrow);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.East));
        Check(menu.gameObject.activeSelf && LadoTeclado() == -1 && LadoMando(0) == 0,
            "Un mando sin personaje no cierra el diálogo ni libera al Mateo del teclado.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadRight));
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.East));
        Check(menu.gameObject.activeSelf && LadoTeclado() == -1 && LadoMando(0) == 0 && Listos(menu).All(l => !l),
            "B/Círculo libera al Lucas del mando, cancela Listo y conserva al Mateo del teclado.");
        Teclas(Key.Escape); yield return null; yield return null;
        yield return new WaitForSecondsRealtime(.15f);
        Check(menu.gameObject.activeSelf && LadoTeclado() == 0 && LadoMando(0) == 0 &&
            EventSystem.current.currentSelectedGameObject == menu.gameObject,
            "Mantener Escape después de liberar a Mateo no cierra Elegir lado ni pierde el foco.");
        Teclas(); yield return null; yield return null;
        yield return Tecla(Key.Escape);
        Check(!menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "Otro Escape sin personajes seleccionados vuelve a los niveles, sin llegar al menú principal.");

        yield return null; yield return null;
        AbrirSelector(); yield return null; yield return null;
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadLeft));
        yield return Tecla(Key.RightArrow);
        yield return Tecla(Key.Enter);
        yield return Tecla(Key.Escape);
        Check(menu.gameObject.activeSelf && LadoMando(0) == -1 && LadoTeclado() == 0 && Listos(menu).All(l => !l),
            "Escape libera al Lucas del teclado y conserva al Mateo del mando.");
        yield return Tecla(Key.Escape);
        Check(menu.gameObject.activeSelf && LadoMando(0) == -1,
            "El teclado sin personaje tampoco cierra el diálogo mientras otro dispositivo siga seleccionado.");
        yield return Tecla(Key.RightArrow);
        Estado(mando1, new GamepadState().WithButton(GamepadButton.East)); yield return null; yield return null;
        yield return new WaitForSecondsRealtime(.15f);
        Check(menu.gameObject.activeSelf && LadoMando(0) == 0 && LadoTeclado() == 0,
            "B/Círculo libera a Mateo, devuelve a Lucas al centro y no cierra el diálogo al mantenerlo pulsado.");
        Estado(mando1, new GamepadState()); yield return null; yield return null;
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.East));
        Check(!menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "Otra pulsación de B/Círculo sin personajes vuelve a los niveles.");
        yield return null; yield return null;
        AbrirSelector(); yield return null; yield return null;
    }

    private static IEnumerator ComprobarVolverDosMandos(MonoBehaviour menu)
    {
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.East));
        Check(menu.gameObject.activeSelf && LadoMando(0) == -1 && LadoMando(1) == 0 && Listos(menu).All(l => !l),
            "Con dos mandos, Volver del segundo libera solo a Lucas y reinicia las confirmaciones.");
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.East));
        Check(menu.gameObject.activeSelf && LadoMando(0) == -1,
            "El mando que quedó libre no puede cerrar el selector mientras Mateo siga elegido.");
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.DpadRight));
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.East));
        Check(menu.gameObject.activeSelf && LadoMando(0) == 0 && LadoMando(1) == 0,
            "Con dos mandos, retirar a Mateo también libera a Lucas sin cerrar el diálogo.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.East));
        Check(!menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "Sin jugadores elegidos, Volver de un mando regresa a la selección de niveles.");
        yield return null; yield return null;
        AbrirSelector(); yield return null; yield return null;
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadLeft));
        yield return Pulsar(mando2, new GamepadState().WithButton(GamepadButton.DpadRight));
    }

    private static IEnumerator ComprobarOrdenYExclusividad(MonoBehaviour menu)
    {
        Check(menu.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("ELIGE A MATEO")),
            "Lucas aparece bloqueado mientras no se haya elegido a Mateo.");
        yield return Capturar("Seleccion-Mateo-primero", 1280, 720);
        yield return Tecla(Key.RightArrow);
        Check(LadoTeclado() == 0, "El teclado no puede elegir a Lucas antes de Mateo.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadRight));
        Check(LadoMando(0) == 0 && !Prop<bool>("EsCooperativo"), "El mando tampoco puede elegir a Lucas como primer personaje.");
        yield return Tecla(Key.LeftArrow);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadLeft));
        Check(LadoTeclado() == -1 && LadoMando(0) == 0, "El mando no puede ocupar a Mateo si ya está asignado al teclado.");
        Check(menu.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("ya tiene un dispositivo")),
            "El selector explica que el personaje ya tiene un dispositivo.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadRight));
        Check(Prop<bool>("EsCooperativo") && LadoTeclado() == -1 && LadoMando(0) == 1,
            "Lucas se habilita para otro dispositivo después de elegir a Mateo.");
        yield return Tecla(Key.RightArrow);
        Check(LadoTeclado() == 0 && LadoMando(0) == 0 && !Prop<bool>("EsCooperativo"),
            "Liberar a Mateo devuelve a Lucas al centro.");
        C("MoverTeclado", -1);
        C("MoverTeclado", 2);
        Check(LadoTeclado() == -1, "Un dispositivo no puede saltar directamente de Mateo a Lucas y dejar al principal sin entrada.");
        yield return Tecla(Key.RightArrow);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadLeft));
        yield return Tecla(Key.LeftArrow);
        Check(LadoMando(0) == -1 && LadoTeclado() == 0, "El teclado tampoco puede ocupar al Mateo elegido con mando.");
        yield return Tecla(Key.RightArrow);
        Check(Prop<bool>("EsCooperativo") && (bool)C("UsaTeclado", 1) && (Gamepad)C("MandoDe", 0) == mando1,
            "También se puede elegir a Mateo con mando y a Lucas con teclado.");
        Check(AyudaJugador(menu, true).GetComponentsInChildren<Transform>().Any(t => t.name == "Tecla ENTER") &&
            AyudaJugador(menu, false).GetComponentsInChildren<Transform>().Any(t => t.name == "Boton PAD_A"),
            "Con asignación inversa, Lucas conserva la ayuda de Enter y Mateo muestra el botón A del mando.");
        yield return Capturar("Ayuda-Mateo-mando-Lucas-teclado", 1280, 720);
        yield return Tecla(Key.Enter);
        Check(Listos(menu)[1] && !Listos(menu)[0], "El teclado confirma exclusivamente a Lucas con la asignación inversa.");
        yield return Tecla(Key.Enter);
        Check(Listos(menu).All(l => !l) && LadoTeclado() == 1 && LadoMando(0) == -1,
            "El teclado puede quitar Listo a Lucas sin cambiar los personajes asignados.");
        menu.GetType().GetMethod("Cerrar", Instancia).Invoke(menu, null);
        yield return null; yield return null;
        AbrirSelector(); yield return null; yield return null;
    }

    private static IEnumerator ComprobarPartidasIndividuales()
    {
        // Deja terminar el cuadro de Cancel antes de volver a abrir el selector.
        yield return null; yield return null;
        var menu = AbrirSelector(); yield return null; yield return null;
        Check(menu.gameObject.activeSelf, "El selector está abierto para elegir una partida individual.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.DpadLeft));
        Check(LadoMando(0) == -1 && LadoTeclado() == 0 && !Prop<bool>("EsCooperativo"),
            "Elegir solo a Mateo con mando no exige añadir a Lucas ni asignar teclado.");
        yield return Capturar("Lucas-disponible-opcional", 1280, 720);
        yield return Capturar("Lucas-opcional-panoramico", 2560, 1080);
        yield return Capturar("Lucas-opcional-vertical", 1080, 2340);
        yield return Tecla(Key.Enter);
        Check(menu.gameObject.activeSelf && Listos(menu).All(l => !l), "El teclado sin asignar no puede confirmar al Mateo del mando.");
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        yield return EsperarNivel(1);
        Check((Gamepad)C("MandoDe", 0) == mando1 && !(bool)C("UsaTeclado", 0),
            "La partida individual conserva el mando como única entrada de Mateo.");
        yield return ComprobarTecladoBloqueado();
        Estado(mando1, new GamepadState { leftStick = Vector2.left, rightTrigger = 1 });
        yield return new WaitForSecondsRealtime(.12f);
        Check(GameObject.FindGameObjectWithTag("Player").GetComponent<Rigidbody2D>().linearVelocity.x < -1 &&
            E<bool>("MantenidaPara", 0, "Attack"), "El mando seleccionado mueve y dispara con Mateo en solitario.");
        Estado(mando1, new GamepadState()); yield return null; yield return null;

        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        menu = AbrirSelector(); yield return null; yield return null;
        yield return Tecla(Key.LeftArrow);
        yield return Pulsar(mando1, new GamepadState().WithButton(GamepadButton.South));
        Check(menu.gameObject.activeSelf && Listos(menu).All(l => !l), "El mando sin asignar no puede confirmar al Mateo del teclado.");
        yield return Tecla(Key.Enter);
        yield return EsperarNivel(1);
        Check((bool)C("UsaTeclado", 0) && (Gamepad)C("MandoDe", 0) == null,
            "La partida individual con teclado no asigna automáticamente el mando conectado.");
        Estado(mando1, new GamepadState { leftStick = Vector2.left, rightTrigger = 1, leftTrigger = 1 }.WithButton(GamepadButton.Start));
        yield return null; yield return null;
        Check(E<Vector2>("MovimientoPara", 0) == Vector2.zero && !E<bool>("MantenidaPara", 0, "Attack") &&
            !E<bool>("MantenidaPara", 0, "Parry") && !SesionJuego.EnPausa,
            "El mando sin asignar no controla ni pausa al Mateo del teclado.");
        Estado(mando1, new GamepadState()); Teclas(Key.A, Key.E);
        yield return new WaitForSecondsRealtime(.12f);
        Check(GameObject.FindGameObjectWithTag("Player").GetComponent<Rigidbody2D>().linearVelocity.x < -1 &&
            E<bool>("MantenidaPara", 0, "Attack"), "El teclado seleccionado mueve y dispara con Mateo en solitario.");
        Teclas(); yield return null; yield return null;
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
        Check(!SesionJuego.EnPausa && !E<bool>("Pulsada", "Pause"), "El teclado sin asignar no interrumpe la partida con mandos.");
        Teclas(); InputSystem.QueueStateEvent(raton, new MouseState()); yield return null; yield return null;
    }
}
