using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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

    private RectTransform filaTeclado;
    private RectTransform[] filasMando = new RectTransform[2];
    private PlacaCombate[] fondosDispositivo = new PlacaCombate[3];
    private TMP_Text[] etiquetasDispositivo = new TMP_Text[3];
    private CanvasGroup grupoMando2, grupoTeclado;
    private int cantidadMandos = -1;
    private float[] cooldownStick = new float[2];
    private int cuadroApertura;
    private bool esperarSoltarConfirmacion;

    internal static MenuElegirLado Crear(Transform raiz, AreaSeguraCombate area, TMP_FontAsset fuenteTitulo,
        TMP_FontAsset fuenteTexto, Action<string> onConfirmar, Action onCancelar)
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
        comp.Construir(contenedor, fuenteTitulo, fuenteTexto);
        velo.gameObject.SetActive(false);
        return comp;
    }

    private void Construir(RectTransform contenedor, TMP_FontAsset fuenteTitulo, TMP_FontAsset fuenteTexto)
    {
        TMP_FontAsset fuente = fuenteTexto != null ? fuenteTexto : fuenteTitulo;
        var tarjeta = EstiloTorneo.Caja(contenedor, "Panel elegir lado");
        EstiloTorneo.Anclar(tarjeta, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1260, 780));

        var placa = PlacaCombate.Crear(tarjeta, "Fondo elegir lado", new Color32(14, 20, 34, 255), EstiloTorneo.Oro, 3, 24, true);
        placa.Degradar(new Color32(22, 31, 50, 255), new Color32(10, 15, 25, 255));

        var cabecera = EstiloTorneo.Imagen(tarjeta, "Cabecera elegir lado", new Color32(36, 46, 68, 255), .02f, .88f, .96f, .095f);
        EstiloTorneo.Texto(cabecera.transform, "ELEGIR LADO", fuenteTitulo != null ? fuenteTitulo : fuente,
            46, .05f, .05f, .90f, .90f, EstiloTorneo.Papel);

        // Paneles laterales: MATEO (rojo) y MATEO 2 (azul)
        var ladoIzq = PlacaCombate.Crear(tarjeta, "Lado MATEO", new Color32(58, 18, 26, 230), ConfiguracionCooperativo.ColorMateo, 3, 18);
        EstiloTorneo.Ubicar(ladoIzq.rectTransform, .03f, .22f, .24f, .62f);
        var txtMateo = EstiloTorneo.Texto(ladoIzq.transform, IdentidadJugadores.Principal.ToUpperInvariant(), fuenteTitulo != null ? fuenteTitulo : fuente,
            38, .06f, .87f, .88f, .11f, new Color32(255, 215, 215, 255));
        txtMateo.fontStyle = FontStyles.Bold;
        CrearVistaJugador(ladoIzq.transform, false);
        EstiloTorneo.Texto(ladoIzq.transform, "JUGADOR 1 · ROJO", fuente, 20, .04f, .51f, .92f, .08f, EstiloTorneo.Papel)
            .fontStyle = FontStyles.Normal;

        var ladoDer = PlacaCombate.Crear(tarjeta, "Lado MATEO 2", new Color32(16, 36, 68, 230), ConfiguracionCooperativo.ColorMateo2, 3, 18);
        EstiloTorneo.Ubicar(ladoDer.rectTransform, .73f, .22f, .24f, .62f);
        var txtMateo2 = EstiloTorneo.Texto(ladoDer.transform, IdentidadJugadores.Cooperativo.ToUpperInvariant(), fuenteTitulo != null ? fuenteTitulo : fuente,
            38, .06f, .87f, .88f, .11f, new Color32(210, 234, 255, 255));
        txtMateo2.fontStyle = FontStyles.Bold;
        CrearVistaJugador(ladoDer.transform, true);
        EstiloTorneo.Texto(ladoDer.transform, "JUGADOR 2 · AZUL", fuente, 20, .04f, .51f, .92f, .08f, EstiloTorneo.Papel)
            .fontStyle = FontStyles.Normal;

        // Zona central con los 3 carriles (Teclado, Mando 1, Mando 2)
        var centro = EstiloTorneo.Imagen(tarjeta, "Zona central", new Color32(12, 17, 29, 210), .285f, .22f, .43f, .62f);
        filaTeclado = CrearCarrilDispositivo(tarjeta, 0, "TECLADO", .68f, fuente);
        grupoTeclado = filaTeclado.GetComponent<CanvasGroup>();
        filasMando[0] = CrearCarrilDispositivo(tarjeta, 1, "MANDO 1", .48f, fuente);
        filasMando[1] = CrearCarrilDispositivo(tarjeta, 2, "MANDO 2", .28f, fuente);
        grupoMando2 = filasMando[1].GetComponent<CanvasGroup>();

        etiquetaModo = EstiloTorneo.Texto(tarjeta, "", fuente, 26, .05f, .135f, .90f, .065f, EstiloTorneo.Oro);
        aviso = EstiloTorneo.Texto(tarjeta, "", fuente, 24, .05f, .085f, .90f, .05f, EstiloTorneo.Coral);

        var barra = EstiloTorneo.BarraControlesAuto(tarjeta, "Ayuda elegir lado", fuente, 34f, 24f, EstiloTorneo.Papel,
            new[] { (new[] { "←", "→" }, "Mover lado"), (new[] { "ENTER" }, "Jugar"), (new[] { "Esc" }, "Volver") },
            new[] { (new[] { "PAD_LEFT", "PAD_RIGHT" }, "Mover lado"), (new[] { "PAD_X" }, "Jugar"), (new[] { "PAD_O" }, "Volver") });
        EstiloTorneo.Ubicar(barra, .05f, .018f, .90f, .065f);
    }

    private RectTransform CrearCarrilDispositivo(RectTransform tarjeta, int indice, string titulo, float y, TMP_FontAsset fuente)
    {
        var ficha = EstiloTorneo.Caja(tarjeta, "Ficha " + titulo);
        EstiloTorneo.Anclar(ficha, new Vector2(.5f, 0f), Vector2.zero, new Vector2(240, 108));
        ficha.anchorMin = ficha.anchorMax = new Vector2(.5f, y);
        ficha.gameObject.AddComponent<CanvasGroup>();

        var fondo = PlacaCombate.Crear(ficha, "Fondo dispositivo", ConfiguracionCooperativo.ColorNeutral, EstiloTorneo.Papel, 3, 14);
        fondosDispositivo[indice] = fondo;

        IconoDispositivo.Crear(fondo.transform, indice != 0, fuente);
        var label = EstiloTorneo.Texto(fondo.transform, titulo, fuente, 22, .555f, .13f, .405f, .74f, Color.white);
        etiquetasDispositivo[indice] = label;
        return ficha;
    }

    private static void CrearVistaJugador(Transform padre, bool segundo)
    {
        var aspecto = AspectoCooperativo.Cargar();
        if (aspecto == null || aspecto.pose == null) return;
        var imagen = EstiloTorneo.Imagen(padre, segundo ? "Vista Mateo 2" : "Vista Mateo",
            Color.white, .16f, .60f, .68f, .25f);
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
        if (filaTeclado == null || cantidadMandos == ConfiguracionCooperativo.MandosConectados.Count) return;
        aviso.text = "";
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
            if (!esperarSoltarConfirmacion && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            {
                IntentarIniciar();
                return;
            }
            if (k.escapeKey.wasPressedThisFrame)
            {
                Cerrar();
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

            if (!esperarSoltarConfirmacion && g.buttonSouth.wasPressedThisFrame)
            {
                IntentarIniciar();
                return;
            }
            if (g.buttonEast.wasPressedThisFrame)
            {
                Cerrar();
                return;
            }
        }

        if (cambio)
        {
            aviso.text = "";
            RefrescarVisual();
        }
    }

    private void IntentarIniciar()
    {
        if (!ConfiguracionCooperativo.TieneJugadorEn(LadoJugador.Mateo))
        {
            aviso.text = $"Asigna al menos un dispositivo a {IdentidadJugadores.Principal}.";
            return;
        }
        string escena = escenaPendiente;
        ConfiguracionCooperativo.ConfirmarAsignacion();
        gameObject.SetActive(false);
        alConfirmar?.Invoke(escena);
    }

    private void RefrescarVisual()
    {
        cantidadMandos = ConfiguracionCooperativo.MandosConectados.Count;
        bool tecladoHabilitado = ConfiguracionCooperativo.TecladoHabilitado;
        UbicarFicha(filaTeclado, fondosDispositivo[0], ConfiguracionCooperativo.LadoTeclado, 0);
        etiquetasDispositivo[0].text = tecladoHabilitado ? "TECLADO" : "TECLADO\n(Desactivado)";
        grupoTeclado.alpha = tecladoHabilitado ? 1f : .25f;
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
            etiquetaModo.text = $"COOPERATIVO: {IdentidadJugadores.Principal} + {IdentidadJugadores.Cooperativo}";
        else if (ConfiguracionCooperativo.TieneJugadorEn(LadoJugador.Mateo))
            etiquetaModo.text = $"1 JUGADOR: {IdentidadJugadores.Principal}";
        else
            etiquetaModo.text = $"Mueve un {(tecladoHabilitado ? "dispositivo" : "mando")} hacia {IdentidadJugadores.Principal} para comenzar";
    }

    private static void UbicarFicha(RectTransform ficha, PlacaCombate fondo, LadoJugador lado, int indice)
    {
        float x = lado == LadoJugador.Mateo ? -430f : lado == LadoJugador.Mateo2 ? 430f : 0f;
        float y = lado == LadoJugador.Ninguno ? .68f - indice * .20f : .43f - indice * .10f;
        ficha.anchorMin = ficha.anchorMax = new Vector2(.5f, y);
        ficha.sizeDelta = new Vector2(240, lado == LadoJugador.Ninguno ? 108 : 76);
        ficha.anchoredPosition = new Vector2(x, 0f);
        if (fondo != null)
        {
            fondo.color = lado == LadoJugador.Mateo ? ConfiguracionCooperativo.ColorMateo
                : lado == LadoJugador.Mateo2 ? ConfiguracionCooperativo.ColorMateo2
                : ConfiguracionCooperativo.ColorNeutral;
        }
    }
}
