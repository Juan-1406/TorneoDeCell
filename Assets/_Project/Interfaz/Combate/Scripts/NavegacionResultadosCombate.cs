using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Navegación modal para solitario y cooperativo; el ratón conserva el foco.
internal sealed class NavegacionResultadosCombate : MonoBehaviour
{
    private Button[] botones;
    private Action[] acciones;
    private EventSystem eventos;
    private InputSystemUIInputModule modulo;
    private bool navegacionAnterior, deseleccionAnterior, capturado, listo, saliendo, ratonArmado;
    private readonly bool[] confirmarArmado = new bool[2];
    private readonly int[] direccionAnterior = new int[2];
    private int seleccion, propietarioRepeticion = -1, cuadroApertura;
    private float aceptarDesde, repetirDesde;
    private int Jugadores => ConfiguracionCooperativo.EsCooperativo ? 2 : 1;

    internal void Configurar(Button revancha, Button volver, Action jugar, Action salir)
    {
        botones = new[] { revancha, volver }; acciones = new[] { jugar, salir };
        eventos = EventSystem.current;
        if (eventos != null)
        {
            navegacionAnterior = eventos.sendNavigationEvents; eventos.sendNavigationEvents = false;
            modulo = eventos.GetComponent<InputSystemUIInputModule>();
            if (modulo != null) { deseleccionAnterior = modulo.deselectOnBackgroundClick; modulo.deselectOnBackgroundClick = false; }
            capturado = true;
        }
        cuadroApertura = Time.frameCount; aceptarDesde = Time.unscaledTime + .15f;
        for (int i = 0; i < botones.Length; i++)
        {
            int indice = i; botones[i].interactable = false;
            botones[i].onClick.AddListener(() => Confirmar(indice, true));
            var entrada = botones[i].gameObject.AddComponent<EventTrigger>();
            var hover = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            hover.callback.AddListener(_ => { if (listo && !saliendo) Seleccionar(indice); });
            entrada.triggers.Add(hover);
        }
    }

    private static int Direccion(int indice)
    {
        Vector2 movimiento = EntradaJugador.MovimientoPara(indice);
        if (movimiento.sqrMagnitude < .30f) return 0;
        return Mathf.Abs(movimiento.x) >= Mathf.Abs(movimiento.y) ? (movimiento.x > 0 ? 1 : -1) : (movimiento.y < 0 ? 1 : -1);
    }
    private static bool Confirmacion(int indice, bool pulsada)
    {
        if (ConfiguracionCooperativo.UsaTeclado(indice))
        {
            var k = Keyboard.current;
            return k != null && (pulsada ? k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame
                : k.enterKey.isPressed || k.numpadEnterKey.isPressed || k.spaceKey.isPressed);
        }
        var mando = ConfiguracionCooperativo.MandoDe(indice);
        return mando != null && (pulsada ? mando.buttonSouth.wasPressedThisFrame : mando.buttonSouth.isPressed);
    }
    private void Update()
    {
        if (botones == null || saliendo) return;
        for (int i = 0; i < Jugadores; i++) if (!Confirmacion(i, false)) confirmarArmado[i] = true;
        if (!ConfiguracionCooperativo.TecladoHabilitado || Mouse.current == null || !Mouse.current.leftButton.isPressed) ratonArmado = true;
        if (!listo)
        {
            for (int i = 0; i < Jugadores; i++) direccionAnterior[i] = Direccion(i);
            if (Time.frameCount <= cuadroApertura || Time.unscaledTime < aceptarDesde) return;
            listo = true; foreach (var boton in botones) boton.interactable = true; Seleccionar(0); return;
        }
        if (eventos != null)
        {
            if (eventos.currentSelectedGameObject == botones[0].gameObject) seleccion = 0;
            else if (eventos.currentSelectedGameObject == botones[1].gameObject) seleccion = 1;
            else Seleccionar(seleccion);
        }
        int cambio = 0;
        for (int i = 0; i < Jugadores; i++)
        {
            int actual = Direccion(i);
            if (actual != 0 && actual != direccionAnterior[i]) { cambio = actual; propietarioRepeticion = i; }
            direccionAnterior[i] = actual;
        }
        if (cambio == 0 && propietarioRepeticion >= 0 && Time.unscaledTime >= repetirDesde)
            cambio = direccionAnterior[propietarioRepeticion];
        if (cambio != 0) { Seleccionar((seleccion + (cambio > 0 ? 1 : -1) + botones.Length) % botones.Length); repetirDesde = Time.unscaledTime + .25f; }
        for (int i = 0; i < Jugadores; i++)
            if (confirmarArmado[i] && Confirmacion(i, true)) { Confirmar(seleccion, false); return; }
    }
    private void Seleccionar(int indice)
    {
        seleccion = indice;
        if (eventos != null && botones[indice].interactable && eventos.currentSelectedGameObject != botones[indice].gameObject)
            eventos.SetSelectedGameObject(botones[indice].gameObject);
    }
    private void Confirmar(int indice, bool raton)
    {
        if (!listo || saliendo || raton && !ratonArmado || !botones[indice].interactable) return;
        saliendo = true; foreach (var boton in botones) boton.interactable = false;
        acciones[indice]?.Invoke();
    }
    private void OnDisable()
    {
        if (!capturado) return;
        if (eventos != null) eventos.sendNavigationEvents = navegacionAnterior;
        if (modulo != null) modulo.deselectOnBackgroundClick = deseleccionAnterior;
        capturado = false;
    }
}
