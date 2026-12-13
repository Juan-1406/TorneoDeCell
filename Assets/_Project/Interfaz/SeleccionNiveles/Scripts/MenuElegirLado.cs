using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pantalla estilo "Elegir Lado" para asignar Teclado y Mandos a MATEO (rojo) o MATEO 2 (azul).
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
    private CanvasGroup grupoMando2;
    private float[] cooldownStick = new float[2];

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
        var txtMateo = EstiloTorneo.Texto(ladoIzq.transform, "MATEO", fuenteTitulo != null ? fuenteTitulo : fuente,
            44, .06f, .55f, .88f, .35f, new Color32(255, 215, 215, 255));
        txtMateo.fontStyle = FontStyles.Bold;
        EstiloTorneo.Texto(ladoIzq.transform, "JUGADOR 1\nRojo", fuente, 24, .08f, .18f, .84f, .30f, EstiloTorneo.Papel)
            .fontStyle = FontStyles.Normal;

        var ladoDer = PlacaCombate.Crear(tarjeta, "Lado MATEO 2", new Color32(16, 36, 68, 230), ConfiguracionCooperativo.ColorMateo2, 3, 18);
        EstiloTorneo.Ubicar(ladoDer.rectTransform, .73f, .22f, .24f, .62f);
        var txtMateo2 = EstiloTorneo.Texto(ladoDer.transform, "MATEO 2", fuenteTitulo != null ? fuenteTitulo : fuente,
            44, .06f, .55f, .88f, .35f, new Color32(210, 234, 255, 255));
        txtMateo2.fontStyle = FontStyles.Bold;
        EstiloTorneo.Texto(ladoDer.transform, "JUGADOR 2\nAzul", fuente, 24, .08f, .18f, .84f, .30f, EstiloTorneo.Papel)
            .fontStyle = FontStyles.Normal;

        // Zona central con los 3 carriles (Teclado, Mando 1, Mando 2)
        var centro = EstiloTorneo.Imagen(tarjeta, "Zona central", new Color32(12, 17, 29, 210), .285f, .22f, .43f, .62f);
        filaTeclado = CrearCarrilDispositivo(tarjeta, 0, "TECLADO", .68f, fuente);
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
        EstiloTorneo.Anclar(ficha, new Vector2(.5f, 0f), Vector2.zero, new Vector2(210, 108));
        ficha.anchorMin = ficha.anchorMax = new Vector2(.5f, y);
        ficha.gameObject.AddComponent<CanvasGroup>();

        var fondo = PlacaCombate.Crear(ficha, "Fondo dispositivo", ConfiguracionCooperativo.ColorNeutral, EstiloTorneo.Papel, 3, 14);
        fondosDispositivo[indice] = fondo;

        var icono = EstiloTorneo.Texto(fondo.transform, indice == 0 ? "⌨" : "🎮", fuente, 34, .06f, .44f, .88f, .48f, Color.white);
        icono.fontStyle = FontStyles.Bold;
        var label = EstiloTorneo.Texto(fondo.transform, titulo, fuente, 22, .06f, .08f, .88f, .38f, Color.white);
        etiquetasDispositivo[indice] = label;
        return ficha;
    }

    internal void Abrir(string escena)
    {
        escenaPendiente = escena;
        ConfiguracionCooperativo.PrepararParaSelector();
        aviso.text = "";
        gameObject.SetActive(true);
        RefrescarVisual();
    }

    internal void Cerrar()
    {
        gameObject.SetActive(false);
        alCancelar?.Invoke();
    }

    private void Update()
    {
        bool cambio = false;
        var k = Keyboard.current;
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
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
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

            if (g.buttonSouth.wasPressedThisFrame)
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
            aviso.text = "Asigna al menos un dispositivo en el lado de MATEO.";
            return;
        }
        string escena = escenaPendiente;
        gameObject.SetActive(false);
        alConfirmar?.Invoke(escena);
    }

    private void RefrescarVisual()
    {
        UbicarFicha(filaTeclado, fondosDispositivo[0], ConfiguracionCooperativo.LadoTeclado);
        etiquetasDispositivo[0].text = "TECLADO";

        for (int i = 0; i < 2; i++)
        {
            bool conectado = i < ConfiguracionCooperativo.MandosConectados.Count;
            LadoJugador lado = conectado ? ConfiguracionCooperativo.ObtenerLadoMando(i) : LadoJugador.Ninguno;
            UbicarFicha(filasMando[i], fondosDispositivo[i + 1], lado);
            etiquetasDispositivo[i + 1].text = conectado ? $"MANDO {i + 1}" : $"MANDO {i + 1}\n(Sin conectar)";
        }
        if (grupoMando2 != null) grupoMando2.alpha = ConfiguracionCooperativo.HayDosMandos ? 1f : .40f;

        if (ConfiguracionCooperativo.EsCooperativo)
            etiquetaModo.text = "MODO COOPERATIVO: MATEO (Rojo) + MATEO 2 (Azul)";
        else if (ConfiguracionCooperativo.TieneJugadorEn(LadoJugador.Mateo))
            etiquetaModo.text = "MODO 1 JUGADOR: MATEO";
        else
            etiquetaModo.text = "Mueve un dispositivo hacia MATEO para comenzar";
    }

    private static void UbicarFicha(RectTransform ficha, PlacaCombate fondo, LadoJugador lado)
    {
        float x = lado == LadoJugador.Mateo ? -430f : lado == LadoJugador.Mateo2 ? 430f : 0f;
        ficha.anchoredPosition = new Vector2(x, 0f);
        if (fondo != null)
        {
            fondo.color = lado == LadoJugador.Mateo ? ConfiguracionCooperativo.ColorMateo
                : lado == LadoJugador.Mateo2 ? ConfiguracionCooperativo.ColorMateo2
                : ConfiguracionCooperativo.ColorNeutral;
        }
    }
}
