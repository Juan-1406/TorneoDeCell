using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

// Las entradas de combate comparten el asset de acciones del proyecto con teclado y mando.
internal static class EntradaJugador
{
    private static InputActionMap acciones;
    private static Gamepad mandoActual;
    internal static bool UsaMando { get; private set; }
    internal static event Action DispositivoCambiado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        InputSystem.onActionChange -= AlCambiarAccion;
        InputSystem.onDeviceChange -= AlCambiarDispositivo;
        acciones = null;
        UsaMando = false;
        mandoActual = null;
        DispositivoCambiado = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        acciones = InputSystem.actions.FindActionMap("Player", true);
        acciones.Enable();
        InputSystem.onActionChange += AlCambiarAccion;
        InputSystem.onDeviceChange += AlCambiarDispositivo;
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

    private static void AlCambiarAccion(object objeto, InputActionChange cambio)
    {
        if (cambio != InputActionChange.ActionPerformed || !(objeto is InputAction accion)) return;
        var dispositivo = accion.activeControl?.device;
        if (dispositivo is Gamepad mando)
        {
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
            .Replace("{Parry}", playstation ? "R1" : "RB")
            .Replace("{Dash}", playstation ? "L1" : "LB")
            .Replace("{Fijar}", playstation ? "L2" : "LT")
            .Replace("{Pausa}", playstation ? "Options" : "Start");
    }

    private static void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
    {
        if (dispositivo is Gamepad && (cambio == InputDeviceChange.Disconnected || cambio == InputDeviceChange.Removed))
            CambiarModo(false);
    }

    private static void CambiarModo(bool mando)
    {
        if (UsaMando == mando) return;
        UsaMando = mando;
        DispositivoCambiado?.Invoke();
    }
}
