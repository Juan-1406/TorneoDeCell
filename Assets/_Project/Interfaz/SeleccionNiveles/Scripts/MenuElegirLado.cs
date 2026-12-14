using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

/// <summary>
/// Asigna teclado y mandos a Mateo (rojo) o Lucas (azul).
/// </summary>
internal sealed class MenuElegirLado : MonoBehaviour
{
    private Action<string> alConfirmar;
    private Action alCancelar;
    private string escenaPendiente;
    private TMP_Text aviso;
    private TMP_Text etiquetaModo;
    private CanvasGroup grupoLucas;
    private GameObject bloqueoLucas;
    private GameObject invitacionLucas;
    private readonly TMP_Text[] estadosListo = new TMP_Text[2];
    private readonly InputDevice[] dispositivosElegidos = new InputDevice[2];
    private readonly bool[] listos = new bool[2];
    private readonly PlacaCombate[] ayudasListo = new PlacaCombate[2];
    private readonly GameObject[,] variantesAyuda = new GameObject[2, 3];
    private readonly TMP_Text[,] textosAyuda = new TMP_Text[2, 3];
    private CanvasGroup ayudaTeclado;
    private RectTransform zonaDispositivos;
    private readonly RectTransform[] ranurasDispositivo = new RectTransform[2];
    private readonly GameObject[] sinDispositivo = new GameObject[2];
    private readonly PlacaCombate[] fondosEstado = new PlacaCombate[2];

    private RectTransform filaTeclado;
    private RectTransform[] filasMando = new RectTransform[2];
    private PlacaCombate[] fondosDispositivo = new PlacaCombate[3];
    private TMP_Text[] etiquetasDispositivo = new TMP_Text[3];
    private CanvasGroup grupoMando2, grupoTeclado;
    private float[] cooldownStick = new float[2];
    private int cuadroApertura;
    private bool esperarSoltarConfirmacion;

    internal static MenuElegirLado Crear(Transform raiz, AreaSeguraCombate area, TMP_FontAsset fuenteTitulo,
        TMP_FontAsset fuenteTexto, Action<string> onConfirmar, Action onCancelar, Sprite candado)
    {
        var velo = EstiloTorneo.Imagen(raiz, "Elegir lado cooperativo", new Color32(6, 9, 15, 236), 0, 0, 1, 1);
        velo.raycastTarget = true;

        var contenedor = EstiloTorneo.Caja(velo.transform, "Contenedor elegir lado");
        Vector2 formato = new Vector2(1920, 1080);
        EstiloTorneo.Anclar(contenedor, new Vector2(.5f, .5f), Vector2.zero, formato);
        void Ajustar(Vector2 disponible) =>
            contenedor.localScale = Vector3.one * Mathf.Min(disponible.x / formato.x, disponible.y / formato.y);
        area.CambioDeTamano += Ajustar;
        Ajustar(area.Contenido.rect.size);

        var comp = velo.gameObject.AddComponent<MenuElegirLado>();
        comp.alConfirmar = onConfirmar;
        comp.alCancelar = onCancelar;
        comp.Construir(contenedor, fuenteTitulo, fuenteTexto, candado);
        velo.gameObject.SetActive(false);
        return comp;
    }

    private void Construir(RectTransform contenedor, TMP_FontAsset fuenteTitulo, TMP_FontAsset fuenteTexto, Sprite candado)
    {
        TMP_FontAsset fuente = fuenteTexto != null ? fuenteTexto : fuenteTitulo;
        var tarjeta = EstiloTorneo.Caja(contenedor, "Panel elegir lado");
        EstiloTorneo.Anclar(tarjeta, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1260, 780));

        var placa = PlacaCombate.Crear(tarjeta, "Fondo elegir lado", new Color32(14, 20, 34, 255), EstiloTorneo.Oro, 3, 24, true);
        placa.Degradar(new Color32(22, 31, 50, 255), new Color32(10, 15, 25, 255));

        var cabecera = EstiloTorneo.Imagen(tarjeta, "Cabecera elegir lado", new Color32(36, 46, 68, 255), .02f, .88f, .96f, .095f);
        EstiloTorneo.Texto(cabecera.transform, "ELEGIR LADO", fuenteTitulo != null ? fuenteTitulo : fuente,
            46, .05f, .05f, .90f, .90f, EstiloTorneo.Papel);

        CrearPanelJugador(tarjeta, 0, fuenteTitulo != null ? fuenteTitulo : fuente, fuente, candado);
        CrearPanelJugador(tarjeta, 1, fuenteTitulo != null ? fuenteTitulo : fuente, fuente, candado);

        // Zona central con los 3 carriles (Teclado, Mando 1, Mando 2)
        var centro = EstiloTorneo.Imagen(tarjeta, "Zona central", new Color32(12, 17, 29, 210), .365f, .22f, .27f, .62f);
        zonaDispositivos = centro.rectTransform;
        EstiloTorneo.Texto(centro.transform, "DISPOSITIVOS", fuente, 22, .05f, .91f, .90f, .065f, EstiloTorneo.Foco);
        filaTeclado = CrearCarrilDispositivo(zonaDispositivos, 0, "TECLADO", .68f, fuente);
        grupoTeclado = filaTeclado.GetComponent<CanvasGroup>();
        filasMando[0] = CrearCarrilDispositivo(zonaDispositivos, 1, "MANDO 1", .405f, fuente);
        filasMando[1] = CrearCarrilDispositivo(zonaDispositivos, 2, "MANDO 2", .13f, fuente);
        grupoMando2 = filasMando[1].GetComponent<CanvasGroup>();

        etiquetaModo = EstiloTorneo.Texto(tarjeta, "", fuente, 26, .05f, .15f, .90f, .055f, EstiloTorneo.Oro);
        aviso = EstiloTorneo.Texto(tarjeta, "", fuente, 22, .05f, .111f, .90f, .035f, EstiloTorneo.Coral);
        // Ambas ayudas permanecen visibles: cada persona consulta su dispositivo.
        ayudaTeclado = CrearAyudaDispositivo(tarjeta, fuente, true);
        CrearAyudaDispositivo(tarjeta, fuente, false);
    }

    private void CrearPanelJugador(RectTransform tarjeta, int jugador, TMP_FontAsset titulo, TMP_FontAsset fuente, Sprite candado)
    {
        bool segundo = jugador == 1;
        Color acento = segundo ? ConfiguracionCooperativo.ColorMateo2 : ConfiguracionCooperativo.ColorMateo;
        var panel = PlacaCombate.Crear(tarjeta, segundo ? "Lado MATEO 2" : "Lado MATEO",
            segundo ? new Color32(18, 36, 62, 255) : new Color32(53, 22, 33, 255), acento, 3, 18);
        EstiloTorneo.Ubicar(panel.rectTransform, segundo ? .655f : .035f, .22f, .31f, .62f);

        string nombre = segundo ? IdentidadJugadores.Cooperativo : IdentidadJugadores.Principal;
        EstiloTorneo.Texto(panel.transform, nombre.ToUpperInvariant(), titulo, 38, .08f, .86f, .84f, .11f,
            segundo ? new Color32(210, 234, 255, 255) : new Color32(255, 215, 215, 255));
        EstiloTorneo.Texto(panel.transform, segundo ? "JUGADOR 2 · AZUL" : "JUGADOR 1 · ROJO", fuente,
            22, .08f, .79f, .84f, .06f, EstiloTorneo.Papel).fontStyle = FontStyles.Normal;

        var retrato = EstiloTorneo.Caja(panel.transform, "Retrato del jugador");
        if (segundo) grupoLucas = retrato.gameObject.AddComponent<CanvasGroup>();
        var escenario = PlacaCombate.Crear(retrato, "Escenario del personaje", new Color32(8, 12, 22, 150),
            Color.clear, 0, 12);
        EstiloTorneo.Ubicar(escenario.rectTransform, .08f, .43f, .84f, .34f);
        EstiloTorneo.Imagen(escenario.transform, "Base del personaje", Color.Lerp(acento, Color.clear, .5f), .20f, .045f, .60f, .012f);
        CrearVistaJugador(retrato, segundo);

        var estado = PlacaCombate.Crear(panel.transform, "Estado del jugador", EstiloTorneo.Tinta, Color.clear, 0, 7);
        EstiloTorneo.Ubicar(estado.rectTransform, .08f, .345f, .84f, .07f);
        fondosEstado[jugador] = estado;
        estadosListo[jugador] = EstiloTorneo.Texto(estado.transform, "", fuente, 24, .04f, .04f, .92f, .92f, EstiloTorneo.Papel);

        var ranura = EstiloTorneo.Caja(panel.transform, "Dispositivo asignado");
        EstiloTorneo.Ubicar(ranura, .08f, .18f, .84f, .14f);
        ranurasDispositivo[jugador] = ranura;
        var vacio = PlacaCombate.Crear(ranura, "Sin dispositivo", EstiloTorneo.Tinta, EstiloTorneo.Acero, 1, 10);
        EstiloTorneo.Texto(vacio.transform, "Sin dispositivo", fuente, 22, .04f, .05f, .92f, .90f, EstiloTorneo.Foco);
        sinDispositivo[jugador] = vacio.gameObject;
        CrearAyudaListo(panel.transform, jugador, fuente);
        if (segundo)
        {
            CrearBloqueoLucas(panel.transform, fuente, candado);
            CrearInvitacionLucas(panel.transform, fuente);
        }
    }

    private void CrearInvitacionLucas(Transform panel, TMP_FontAsset fuente)
    {
        var invitacion = EstiloTorneo.Caja(panel, "Invitación opcional de Lucas");
        invitacionLucas = invitacion.gameObject;

        var estado = PlacaCombate.Crear(invitacion, "Lucas disponible", new Color32(16, 43, 52, 255),
            Color.clear, 0, 7);
        EstiloTorneo.Ubicar(estado.rectTransform, .08f, .345f, .84f, .07f);
        EstiloTorneo.Texto(estado.transform, "DISPONIBLE", fuente, 24, .04f, .04f, .92f, .92f, EstiloTorneo.Energia);

        var mensaje = PlacaCombate.Crear(invitacion, "Cómo unirse al cooperativo", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 12);
        EstiloTorneo.Ubicar(mensaje.rectTransform, .08f, .045f, .84f, .275f);
        EstiloTorneo.Texto(mensaje.transform, "SEGUNDO JUGADOR OPCIONAL", fuente, 22,
            .04f, .72f, .92f, .21f, EstiloTorneo.Foco);
        var ayuda = EstiloTorneo.Texto(mensaje.transform, "Mueve otro dispositivo\na la derecha para unirte.", fuente, 22,
            .05f, .29f, .90f, .37f, EstiloTorneo.Papel);
        ayuda.fontStyle = FontStyles.Normal;
        EstiloTorneo.Texto(mensaje.transform, "Puedes jugar solo con Mateo.", fuente, 20,
            .04f, .06f, .92f, .18f, EstiloTorneo.Foco).fontStyle = FontStyles.Normal;
    }

    private void CrearBloqueoLucas(Transform panel, TMP_FontAsset fuente, Sprite candado)
    {
        var bloqueo = EstiloTorneo.Caja(panel, "Bloqueo de Lucas");
        bloqueoLucas = bloqueo.gameObject;

        var sello = PlacaCombate.Crear(bloqueo, "Sello bloqueado", EstiloTorneo.Tinta, EstiloTorneo.Oro, 2, 10);
        EstiloTorneo.Ubicar(sello.rectTransform, .40f, .50f, .20f, .19f);
        var icono = EstiloTorneo.Imagen(sello.transform, "Candado de Lucas", EstiloTorneo.Papel, .20f, .17f, .60f, .66f);
        icono.sprite = candado;
        icono.preserveAspect = true;

        var mensaje = PlacaCombate.Crear(bloqueo, "Cómo habilitar a Lucas", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 12);
        EstiloTorneo.Ubicar(mensaje.rectTransform, .08f, .065f, .84f, .31f);
        EstiloTorneo.Texto(mensaje.transform, "BLOQUEADO", fuente, 22, .06f, .74f, .88f, .20f, EstiloTorneo.Oro);
        EstiloTorneo.Texto(mensaje.transform, "ELIGE A MATEO PRIMERO", fuente, 24, .04f, .48f, .92f, .22f, EstiloTorneo.Papel);
        var ayuda = EstiloTorneo.Texto(mensaje.transform, "Luego únete con\notro dispositivo.", fuente, 22,
            .06f, .08f, .88f, .34f, EstiloTorneo.Foco);
        ayuda.fontStyle = FontStyles.Normal;
    }

    private void CrearAyudaListo(Transform panel, int jugador, TMP_FontAsset fuente)
    {
        var fondo = PlacaCombate.Crear(panel, "Confirmación del jugador", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 8);
        EstiloTorneo.Ubicar(fondo.rectTransform, .08f, .045f, .84f, .11f);
        ayudasListo[jugador] = fondo;
        string[] botones = { "ENTER", "PAD_A", "PAD_X" };
        for (int i = 0; i < botones.Length; i++)
        {
            var fila = EstiloTorneo.Caja(fondo.transform, "Confirmación " + botones[i]);
            variantesAyuda[jugador, i] = fila.gameObject;
            var layout = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            EstiloTorneo.CrearControlVisual(fila, botones[i], fuente, i == 0 ? 78 : 34, 34);
            var texto = EstiloTorneo.Texto(fila, "Marcar listo", fuente, 24, 0, 0, 0, 0, EstiloTorneo.Papel);
            texto.rectTransform.sizeDelta = new Vector2(163, 34);
            texto.alignment = TextAlignmentOptions.MidlineLeft;
            textosAyuda[jugador, i] = texto;
        }
    }

    private static CanvasGroup CrearAyudaDispositivo(RectTransform tarjeta, TMP_FontAsset fuente, bool teclado)
    {
        var fila = EstiloTorneo.Caja(tarjeta, teclado ? "Ayuda fija teclado" : "Ayuda fija mando");
        EstiloTorneo.Ubicar(fila, teclado ? .035f : .51f, .022f, .455f, .078f);
        PlacaCombate.Crear(fila, "Fondo ayuda", new Color32(19, 28, 44, 255), Color.clear, 0, 8);
        var nombre = EstiloTorneo.Texto(fila, teclado ? "TECLADO" : "MANDO", fuente, 20, .025f, 0, .18f, 1, EstiloTorneo.Foco);
        nombre.alignment = TextAlignmentOptions.MidlineLeft;
        var barra = EstiloTorneo.BarraTeclas(fila, "Acciones", fuente, 30, 22, EstiloTorneo.Papel,
            (teclado ? new[] { "←", "→" } : new[] { "PAD_LEFT", "PAD_RIGHT" }, "Mover lado"),
            (teclado ? new[] { "Esc" } : new[] { "PAD_B", "PAD_O" }, "Volver"));
        EstiloTorneo.Ubicar(barra, .21f, 0, .77f, 1);
        return fila.gameObject.AddComponent<CanvasGroup>();
    }

    private RectTransform CrearCarrilDispositivo(RectTransform tarjeta, int indice, string titulo, float y, TMP_FontAsset fuente)
    {
        var ficha = EstiloTorneo.Caja(tarjeta, "Ficha " + titulo);
        EstiloTorneo.Anclar(ficha, new Vector2(.5f, 0f), Vector2.zero, new Vector2(268, 96));
        ficha.anchorMin = ficha.anchorMax = new Vector2(.5f, y);
        ficha.gameObject.AddComponent<CanvasGroup>();

        var fondo = PlacaCombate.Crear(ficha, "Fondo dispositivo", ConfiguracionCooperativo.ColorNeutral, EstiloTorneo.Papel, 3, 14);
        fondosDispositivo[indice] = fondo;

        IconoDispositivo.Crear(fondo.transform, indice != 0, fuente);
        var label = EstiloTorneo.Texto(fondo.transform, titulo, fuente, 24, .555f, .13f, .405f, .74f, Color.white);
        etiquetasDispositivo[indice] = label;
        return ficha;
    }

    private static void CrearVistaJugador(Transform padre, bool segundo)
    {
        var aspecto = AspectoCooperativo.Cargar();
        if (aspecto == null || aspecto.pose == null) return;
        var imagen = EstiloTorneo.Imagen(padre, segundo ? "Vista Mateo 2" : "Vista Mateo",
            Color.white, .16f, .45f, .68f, .30f);
        imagen.sprite = aspecto.pose;
        imagen.preserveAspect = true;
        if (segundo)
        {
            imagen.material = aspecto.azul;
            imagen.rectTransform.localScale = new Vector3(-1, 1, 1);
        }
    }

    internal void Abrir(string escena)
    {
        if (gameObject.activeSelf) return;
        escenaPendiente = escena;
        cuadroApertura = Time.frameCount;
        esperarSoltarConfirmacion = true;
        ConfiguracionCooperativo.PrepararParaSelector();
        Array.Clear(listos, 0, listos.Length);
        Array.Clear(dispositivosElegidos, 0, dispositivosElegidos.Length);
        aviso.text = "";
        gameObject.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        RefrescarVisual();
    }

    internal void Cerrar()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        alCancelar?.Invoke();
    }

    private void OnEnable() => EntradaJugador.DispositivoCambiado += RevisarDispositivos;
    private void OnDisable() => EntradaJugador.DispositivoCambiado -= RevisarDispositivos;
    private void RevisarDispositivos()
    {
        if (filaTeclado == null) return;
        aviso.text = "";
        SincronizarConfirmaciones();
        RefrescarVisual();
    }

    private void Update()
    {
        if (Time.frameCount <= cuadroApertura) return;
        bool cambio = false;
        var k = ConfiguracionCooperativo.TecladoHabilitado ? Keyboard.current : null;
        bool confirmarMantenido = k != null && (k.enterKey.isPressed || k.numpadEnterKey.isPressed);
        foreach (var mando in ConfiguracionCooperativo.MandosConectados)
            confirmarMantenido |= mando.buttonSouth.isPressed;
        if (!confirmarMantenido) esperarSoltarConfirmacion = false;
        if (k != null)
        {
            if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)
            {
                ConfiguracionCooperativo.MoverTeclado(-1);
                cambio = true;
            }
            else if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)
            {
                ConfiguracionCooperativo.MoverTeclado(1);
                cambio = true;
            }
            if (k.escapeKey.wasPressedThisFrame)
            {
                VolverDesdeDispositivo(0);
                return;
            }
        }

        for (int i = 0; i < Mathf.Min(2, ConfiguracionCooperativo.MandosConectados.Count); i++)
        {
            Gamepad g = ConfiguracionCooperativo.MandosConectados[i];
            if (g.dpad.left.wasPressedThisFrame) { ConfiguracionCooperativo.MoverMando(i, -1); cambio = true; }
            else if (g.dpad.right.wasPressedThisFrame) { ConfiguracionCooperativo.MoverMando(i, 1); cambio = true; }
            else
            {
                float sx = g.leftStick.x.ReadValue();
                if (Mathf.Abs(sx) > .65f && Time.unscaledTime >= cooldownStick[i])
                {
                    ConfiguracionCooperativo.MoverMando(i, sx < 0f ? -1 : 1);
                    cooldownStick[i] = Time.unscaledTime + .24f;
                    cambio = true;
                }
            }

            if (g.buttonEast.wasPressedThisFrame)
            {
                VolverDesdeDispositivo(i + 1);
                return;
            }
        }

        bool cambioAsignacion = SincronizarConfirmaciones();
        if (cambio || cambioAsignacion)
        {
            aviso.text = ConfiguracionCooperativo.AvisoAsignacion;
            RefrescarVisual();
        }

        // Aplica todos los cambios de lado antes de procesar las confirmaciones del cuadro.
        if (esperarSoltarConfirmacion) return;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && ConfirmarListo(k))
            return;
        for (int i = 0; i < Mathf.Min(2, ConfiguracionCooperativo.MandosConectados.Count); i++)
        {
            var mando = ConfiguracionCooperativo.MandosConectados[i];
            if (mando.buttonSouth.wasPressedThisFrame && ConfirmarListo(mando)) return;
        }
    }

    private void VolverDesdeDispositivo(int dispositivo)
    {
        bool haySeleccion = ConfiguracionCooperativo.TieneJugadorEn(LadoJugador.Mateo) ||
            ConfiguracionCooperativo.TieneJugadorEn(LadoJugador.Mateo2);
        if (!haySeleccion)
        {
            Cerrar();
            return;
        }

        LadoJugador lado = dispositivo == 0 ? ConfiguracionCooperativo.LadoTeclado
            : ConfiguracionCooperativo.ObtenerLadoMando(dispositivo - 1);
        if (lado == LadoJugador.Ninguno)
        {
            aviso.text = "Libera el personaje desde su dispositivo asignado para volver.";
            return;
        }

        // Un solo Cancel libera la selección; hace falta otra pulsación para cerrar el diálogo.
        if (dispositivo == 0) ConfiguracionCooperativo.MoverTeclado(-(int)lado);
        else ConfiguracionCooperativo.MoverMando(dispositivo - 1, -(int)lado);
        SincronizarConfirmaciones();
        aviso.text = ConfiguracionCooperativo.AvisoAsignacion;
        RefrescarVisual();
    }

    private InputDevice DispositivoAsignado(LadoJugador lado)
    {
        if (ConfiguracionCooperativo.LadoTeclado == lado) return Keyboard.current;
        for (int i = 0; i < Mathf.Min(2, ConfiguracionCooperativo.MandosConectados.Count); i++)
            if (ConfiguracionCooperativo.ObtenerLadoMando(i) == lado)
                return ConfiguracionCooperativo.MandosConectados[i];
        return null;
    }

    private bool SincronizarConfirmaciones()
    {
        InputDevice mateo = DispositivoAsignado(LadoJugador.Mateo);
        InputDevice lucas = DispositivoAsignado(LadoJugador.Mateo2);
        if (dispositivosElegidos[0] == mateo && dispositivosElegidos[1] == lucas) return false;
        dispositivosElegidos[0] = mateo;
        dispositivosElegidos[1] = lucas;
        Array.Clear(listos, 0, listos.Length);
        return true;
    }

    private bool ConfirmarListo(InputDevice dispositivo)
    {
        int jugador = Array.IndexOf(dispositivosElegidos, dispositivo);
        if (jugador < 0)
        {
            aviso.text = "Elige un personaje con este dispositivo antes de confirmar.";
            return false;
        }
        listos[jugador] = !listos[jugador];
        aviso.text = "";
        RefrescarVisual();
        if (!listos[0] || (dispositivosElegidos[1] != null && !listos[1])) return false;
        string escena = escenaPendiente;
        ConfiguracionCooperativo.ConfirmarAsignacion();
        gameObject.SetActive(false);
        alConfirmar?.Invoke(escena);
        return true;
    }

    private void RefrescarVisual()
    {
        bool tecladoHabilitado = ConfiguracionCooperativo.TecladoHabilitado;
        bool mateoElegido = ConfiguracionCooperativo.TieneJugadorEn(LadoJugador.Mateo);
        grupoLucas.alpha = mateoElegido ? 1f : .22f;
        bloqueoLucas.SetActive(!mateoElegido);
        invitacionLucas.SetActive(mateoElegido && dispositivosElegidos[1] == null);
        for (int i = 0; i < estadosListo.Length; i++)
        {
            bool asignado = dispositivosElegidos[i] != null;
            estadosListo[i].text = asignado ? (listos[i] ? "LISTO" : "POR CONFIRMAR")
                : i == 0 ? "SIN ASIGNAR" : mateoElegido ? "JUGADOR OPCIONAL" : "ELIGE A MATEO PRIMERO";
            estadosListo[i].color = listos[i] ? new Color32(135, 240, 170, 255) : EstiloTorneo.Papel;
            fondosEstado[i].color = listos[i] ? new Color32(20, 52, 44, 255) : EstiloTorneo.Tinta;
            fondosEstado[i].gameObject.SetActive(i == 0 || asignado);
            ranurasDispositivo[i].gameObject.SetActive(i == 0 || asignado);
            sinDispositivo[i].SetActive(!asignado);
            ayudasListo[i].gameObject.SetActive(asignado);
            ayudasListo[i].color = listos[i] ? new Color32(20, 52, 44, 255) : EstiloTorneo.Tinta;
            int variante = dispositivosElegidos[i] is Keyboard ? 0 : dispositivosElegidos[i] is DualShockGamepad ? 2 : 1;
            for (int v = 0; v < 3; v++)
            {
                variantesAyuda[i, v].SetActive(v == variante);
                textosAyuda[i, v].text = listos[i] ? "Quitar listo" : "Marcar listo";
            }
        }
        UbicarFicha(filaTeclado, fondosDispositivo[0], ConfiguracionCooperativo.LadoTeclado, 0);
        etiquetasDispositivo[0].text = tecladoHabilitado ? "TECLADO" : "TECLADO\n(Desactivado)";
        grupoTeclado.alpha = tecladoHabilitado ? 1f : .25f;
        ayudaTeclado.alpha = tecladoHabilitado ? 1f : .3f;
        if (!tecladoHabilitado && string.IsNullOrEmpty(aviso.text))
            aviso.text = "Teclado desactivado: dos mandos conectados.";

        for (int i = 0; i < 2; i++)
        {
            bool conectado = i < ConfiguracionCooperativo.MandosConectados.Count;
            LadoJugador lado = conectado ? ConfiguracionCooperativo.ObtenerLadoMando(i) : LadoJugador.Ninguno;
            UbicarFicha(filasMando[i], fondosDispositivo[i + 1], lado, i + 1);
            etiquetasDispositivo[i + 1].text = conectado ? $"MANDO {i + 1}" : $"MANDO {i + 1}\n(Sin conectar)";
        }
        if (grupoMando2 != null) grupoMando2.alpha = ConfiguracionCooperativo.HayDosMandos ? 1f : .40f;

        if (ConfiguracionCooperativo.EsCooperativo)
            etiquetaModo.text = listos[0] ? $"Esperando la confirmación de {IdentidadJugadores.Cooperativo}"
                : listos[1] ? $"Esperando la confirmación de {IdentidadJugadores.Principal}"
                : "COOPERATIVO: cada jugador confirma desde su dispositivo";
        else if (ConfiguracionCooperativo.TieneJugadorEn(LadoJugador.Mateo))
            etiquetaModo.text = $"1 JUGADOR: {IdentidadJugadores.Principal} · Confirma para jugar";
        else
            etiquetaModo.text = $"Mueve un {(tecladoHabilitado ? "dispositivo" : "mando")} hacia {IdentidadJugadores.Principal} para comenzar";
    }

    private void UbicarFicha(RectTransform ficha, PlacaCombate fondo, LadoJugador lado, int indice)
    {
        RectTransform destino = lado == LadoJugador.Ninguno ? zonaDispositivos
            : ranurasDispositivo[lado == LadoJugador.Mateo ? 0 : 1];
        if (ficha.parent != destino) ficha.SetParent(destino, false);
        if (lado == LadoJugador.Ninguno)
        {
            EstiloTorneo.Anclar(ficha, new Vector2(.5f, .68f - indice * .275f), Vector2.zero, new Vector2(268, 96));
            ficha.pivot = new Vector2(.5f, 0f);
        }
        else
        {
            ficha.pivot = new Vector2(.5f, .5f);
            EstiloTorneo.Ubicar(ficha, 0, 0, 1, 1);
        }
        if (fondo != null)
        {
            fondo.color = lado == LadoJugador.Mateo ? Color.Lerp(ConfiguracionCooperativo.ColorMateo, EstiloTorneo.Tinta, .62f)
                : lado == LadoJugador.Mateo2 ? Color.Lerp(ConfiguracionCooperativo.ColorMateo2, EstiloTorneo.Tinta, .62f)
                : ConfiguracionCooperativo.ColorNeutral;
        }
    }
}
