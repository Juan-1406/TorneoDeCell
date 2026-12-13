using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

// Las entradas de combate comparten el asset de acciones del proyecto con teclado y mando.
internal static class EntradaJugador
{
    private static InputActionMap acciones;
    private static Gamepad mandoActual;
    private static bool usaMando;
    private static readonly Dictionary<InputActionAsset, InputDevice[]> filtrosAnteriores = new Dictionary<InputActionAsset, InputDevice[]>();
    private static readonly System.Collections.Generic.List<Gamepad> mandosActivos = new System.Collections.Generic.List<Gamepad>();
    internal static System.Collections.Generic.IReadOnlyList<Gamepad> MandosActivos
    {
        get
        {
            for (int i = mandosActivos.Count - 1; i >= 0; i--)
                if (mandosActivos[i] == null || !mandosActivos[i].added || !mandosActivos[i].enabled) mandosActivos.RemoveAt(i);
            return mandosActivos;
        }
    }
    internal static Gamepad MandoActivo => mandoActual != null && mandoActual.added && mandoActual.enabled
        ? mandoActual : MandosActivos.Count > 0 ? mandosActivos[0] : null;
    internal static bool UsaMando => ConfiguracionCooperativo.AsignacionConfirmada && !ConfiguracionCooperativo.EsCooperativo
        ? !ConfiguracionCooperativo.UsaTeclado(0) : !ConfiguracionCooperativo.TecladoHabilitado || usaMando;
    internal static event Action DispositivoCambiado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        InputSystem.onActionChange -= AlCambiarAccion;
        InputSystem.onDeviceChange -= AlCambiarDispositivo;
        SceneManager.sceneLoaded -= AlCargarEscena;
        RestaurarFiltroDispositivos();
        acciones = null;
        usaMando = false;
        mandoActual = null;
        mandosActivos.Clear();
        DispositivoCambiado = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        acciones = InputSystem.actions.FindActionMap("Player", true);
        acciones.Enable();
        InputSystem.onActionChange -= AlCambiarAccion;
        InputSystem.onDeviceChange -= AlCambiarDispositivo;
        InputSystem.onActionChange += AlCambiarAccion;
        InputSystem.onDeviceChange += AlCambiarDispositivo;
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        foreach (var mando in Gamepad.all)
            if (mando.added && mando.enabled && !mandosActivos.Contains(mando)) mandosActivos.Add(mando);
        ConfiguracionCooperativo.ActualizarDispositivos();
        ActualizarFiltroDispositivos();
    }

    internal static void ActualizarFiltroDispositivos()
    {
        var asset = InputSystem.actions;
        if (asset == null) return;
        if (ConfiguracionCooperativo.TecladoHabilitado && !ConfiguracionCooperativo.AsignacionConfirmada)
        { RestaurarFiltroDispositivos(); return; }
        var mandos = MandosActivos;
        var dispositivos = new List<InputDevice>();
        if (ConfiguracionCooperativo.AsignacionConfirmada)
        {
            if (ConfiguracionCooperativo.TecladoHabilitado)
            {
                if (Keyboard.current != null) dispositivos.Add(Keyboard.current);
                if (Mouse.current != null) dispositivos.Add(Mouse.current);
            }
            for (int i = 0; i < 2; i++)
            {
                var mando = ConfiguracionCooperativo.MandoDe(i);
                if (mando != null) dispositivos.Add(mando);
            }
        }
        else for (int i = 0; i < Mathf.Min(2, mandos.Count); i++) dispositivos.Add(mandos[i]);
        var permitidos = dispositivos.ToArray();
        // Player y UI aceptan solo los dispositivos elegidos, también en partidas individuales.
        Filtrar(asset, permitidos);
        // Las escenas también pueden usar el asset de UI predeterminado de Unity.
        foreach (var modulo in UnityEngine.Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Filtrar(modulo.actionsAsset, permitidos);
    }

    private static void Filtrar(InputActionAsset asset, InputDevice[] permitidos)
    {
        if (asset == null) return;
        if (!filtrosAnteriores.ContainsKey(asset)) filtrosAnteriores.Add(asset, asset.devices?.ToArray());
        asset.devices = permitidos;
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (escena.name == "LevelSelect") ConfiguracionCooperativo.PrepararParaSelector();
        else if (escena.name == "MainMenu") ConfiguracionCooperativo.ReiniciarPorDefecto();
        else ActualizarFiltroDispositivos();
    }

    private static void RestaurarFiltroDispositivos()
    {
        foreach (var filtro in filtrosAnteriores)
            if (filtro.Key != null)
            {
                // null significa todos los dispositivos; convertir un array null produciría un filtro vacío.
                if (filtro.Value == null) filtro.Key.devices = null;
                else filtro.Key.devices = filtro.Value;
            }
        filtrosAnteriores.Clear();
    }

    private static InputAction Accion(string nombre)
    {
        if (acciones == null) Iniciar();
        return acciones.FindAction(nombre, true);
    }

    internal static Vector2 Movimiento => Accion("Move").ReadValue<Vector2>();
    internal static Vector2 Mirada => Accion("Look").ReadValue<Vector2>();
    internal static Vector2 Puntero => Accion("Point").ReadValue<Vector2>();
    internal static bool Mantenida(string nombre) => Accion(nombre).IsPressed();
    internal static bool Pulsada(string nombre) => Accion(nombre).WasPressedThisFrame();
    internal static bool BotonCombateMantenido => Mantenida("Attack") || Mantenida("Parry") ||
        Mantenida("Jump") || Mantenida("Dash") || Mantenida("Crouch") || Mantenida("Pause");

    internal static Vector2 MovimientoPara(int indiceJugador)
    {
        if (!ConfiguracionCooperativo.UsarAsignacionDeDispositivos) return Movimiento;
        if (ConfiguracionCooperativo.UsaTeclado(indiceJugador) && Keyboard.current != null)
        {
            var k = Keyboard.current;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) -
                      (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) -
                      (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
        }
        Gamepad g = ConfiguracionCooperativo.MandoDe(indiceJugador);
        if (g == null) return Vector2.zero;
        Vector2 stick = g.leftStick.ReadValue();
        Vector2 pad = g.dpad.ReadValue();
        return pad.sqrMagnitude > stick.sqrMagnitude ? pad : stick;
    }

    internal static Vector2 MiradaPara(int indiceJugador)
    {
        if (!ConfiguracionCooperativo.UsarAsignacionDeDispositivos) return Mirada;
        Gamepad g = ConfiguracionCooperativo.MandoDe(indiceJugador);
        return g != null ? g.rightStick.ReadValue() : Vector2.zero;
    }

    internal static bool MantenidaPara(int indiceJugador, string nombre)
    {
        if (!ConfiguracionCooperativo.UsarAsignacionDeDispositivos) return Mantenida(nombre);
        return LeerAccionDispositivo(indiceJugador, nombre, false);
    }

    internal static bool PulsadaPara(int indiceJugador, string nombre)
    {
        if (!ConfiguracionCooperativo.UsarAsignacionDeDispositivos) return Pulsada(nombre);
        return LeerAccionDispositivo(indiceJugador, nombre, true);
    }

    internal static bool BotonCombateMantenidoPara(int indiceJugador) =>
        MantenidaPara(indiceJugador, "Attack") || MantenidaPara(indiceJugador, "Parry") ||
        MantenidaPara(indiceJugador, "Jump") || MantenidaPara(indiceJugador, "Dash") ||
        MantenidaPara(indiceJugador, "Crouch") || MantenidaPara(indiceJugador, "Pause");

    private static bool LeerAccionDispositivo(int indiceJugador, string nombre, bool soloEsteFrame)
    {
        bool teclado = ConfiguracionCooperativo.UsaTeclado(indiceJugador);
        Gamepad mando = ConfiguracionCooperativo.MandoDe(indiceJugador);

        if (teclado)
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            switch (nombre)
            {
                case "Jump":
                    return LeerTecla(k?.wKey, soloEsteFrame) || LeerTecla(k?.upArrowKey, soloEsteFrame);
                case "Crouch":
                    return LeerTecla(k?.sKey, soloEsteFrame) || LeerTecla(k?.downArrowKey, soloEsteFrame) ||
                           LeerTecla(k?.cKey, soloEsteFrame);
                case "Dash":
                    return LeerTecla(k?.spaceKey, soloEsteFrame);
                case "Attack":
                    return LeerBoton(m?.leftButton, soloEsteFrame) || LeerTecla(k?.leftCtrlKey, soloEsteFrame) ||
                           LeerTecla(k?.eKey, soloEsteFrame) || LeerTecla(k?.enterKey, soloEsteFrame);
                case "Parry":
                    return LeerBoton(m?.rightButton, soloEsteFrame) || LeerTecla(k?.qKey, soloEsteFrame);
                case "AimLock":
                    return LeerTecla(k?.leftShiftKey, soloEsteFrame) || LeerTecla(k?.rightShiftKey, soloEsteFrame);
                case "Pause":
                    return LeerTecla(k?.escapeKey, soloEsteFrame);
            }
            return false;
        }

        if (mando != null)
        {
            switch (nombre)
            {
                case "Jump":
                    return LeerBoton(mando.buttonSouth, soloEsteFrame) || LeerBoton(mando.leftStickButton, soloEsteFrame);
                case "Crouch":
                    return LeerBoton(mando.dpad.down, soloEsteFrame) ||
                           (!soloEsteFrame && mando.leftStick.down.isPressed);
                case "Dash":
                    return LeerBoton(mando.buttonEast, soloEsteFrame);
                case "Attack":
                    return LeerBoton(mando.buttonWest, soloEsteFrame) || LeerBoton(mando.rightTrigger, soloEsteFrame);
                case "Parry":
                    return LeerBoton(mando.rightShoulder, soloEsteFrame) || LeerBoton(mando.leftTrigger, soloEsteFrame);
                case "AimLock":
                    return LeerBoton(mando.leftShoulder, soloEsteFrame);
                case "Pause":
                    return LeerBoton(mando.startButton, soloEsteFrame);
            }
        }
        return false;
    }

    private static bool LeerTecla(UnityEngine.InputSystem.Controls.KeyControl tecla, bool soloEsteFrame) =>
        tecla != null && (soloEsteFrame ? tecla.wasPressedThisFrame : tecla.isPressed);

    private static bool LeerBoton(UnityEngine.InputSystem.Controls.ButtonControl boton, bool soloEsteFrame) =>
        boton != null && (soloEsteFrame ? boton.wasPressedThisFrame : boton.isPressed);

    private static void AlCambiarAccion(object objeto, InputActionChange cambio)
    {
        if (cambio != InputActionChange.ActionPerformed || !(objeto is InputAction accion)) return;
        var dispositivo = accion.activeControl?.device;
        if (dispositivo is Gamepad mando)
        {
            if (accion.activeControl is UnityEngine.InputSystem.Controls.StickControl stick &&
                stick.ReadValue().sqrMagnitude < .25f) return;
            if (accion.activeControl is UnityEngine.InputSystem.Controls.AxisControl eje &&
                !(accion.activeControl is UnityEngine.InputSystem.Controls.ButtonControl) &&
                Mathf.Abs(eje.ReadValue()) < .45f) return;

            bool cambioMando = mandoActual != mando;
            mandoActual = mando;
            if (UsaMando && cambioMando) DispositivoCambiado?.Invoke();
            CambiarModo(true);
        }
        else if (dispositivo is Keyboard) CambiarModo(false);
        else if (dispositivo is Mouse raton &&
            (accion.type == InputActionType.Button || raton.delta.ReadValue().sqrMagnitude > 4f)) CambiarModo(false);
    }

    internal static string TextoMando(string texto)
    {
        bool playstation = (mandoActual ?? Gamepad.current) is DualShockGamepad;
        return texto.Replace("{Aceptar}", playstation ? "Cruz" : "A")
            .Replace("{Volver}", playstation ? "Círculo" : "B")
            .Replace("{Ataque}", playstation ? "Cuadrado / R2" : "X / RT")
            .Replace("{Parry}", playstation ? "R1 / L2" : "RB / LT")
            .Replace("{Dash}", playstation ? "Círculo" : "B")
            .Replace("{Fijar}", playstation ? "L1" : "LB")
            .Replace("{Pausa}", playstation ? "Options" : "Start");
    }

    private static void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
    {
        if (!(dispositivo is Gamepad mando)) return;
        if (cambio == InputDeviceChange.Added || cambio == InputDeviceChange.Reconnected || cambio == InputDeviceChange.Enabled)
        {
            if (mando.added && mando.enabled && !mandosActivos.Contains(mando)) mandosActivos.Add(mando);
        }
        else if (cambio == InputDeviceChange.Disconnected || cambio == InputDeviceChange.Removed || cambio == InputDeviceChange.Disabled)
        {
            mandosActivos.Remove(mando);
            if (mandoActual == mando) mandoActual = mandosActivos.Count > 0 ? mandosActivos[0] : null;
            if (mandosActivos.Count == 0) CambiarModo(false);
        }
        else return;
        ConfiguracionCooperativo.ActualizarDispositivos();
        ActualizarFiltroDispositivos();
        DispositivoCambiado?.Invoke();
    }

    internal static void ForzarModoTeclado() => CambiarModo(false);

    private static void CambiarModo(bool mando)
    {
        if (!mando && !ConfiguracionCooperativo.TecladoHabilitado) return;
        if (usaMando == mando) return;
        usaMando = mando;
        DispositivoCambiado?.Invoke();
    }
}
