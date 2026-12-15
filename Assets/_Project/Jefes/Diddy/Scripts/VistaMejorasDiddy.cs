using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Información de combate actualizada por los eventos del jefe y de sus componentes.
internal sealed class VistaMejorasDiddy : MonoBehaviour
{
    private RectTransform raiz, panelRobot, panelJackpot, panelAviso;
    private TMP_FontAsset fuente;
    private HudCombate hud;
    private TMP_Text aviso;
    private float finAviso;
    private readonly TMP_Text[] nombres = new TMP_Text[4], efectos = new TMP_Text[4], pasos = new TMP_Text[4];
    private readonly Image[] barras = new Image[4];
    private readonly Image[] impactos = new Image[4];
    private readonly int[] saludAnterior = { -1, -1, -1, -1 };
    private readonly float[] impactoHasta = new float[4];
    private readonly PlacaCombate[] fondosPaso = new PlacaCombate[4];
    private readonly List<Health> vidas = new List<Health>();
    private readonly List<Action<int, int>> suscripciones = new List<Action<int, int>>();
    private static readonly string[] Partes = { "LANZAMISILES", "TRAGAMONEDAS", "NÚCLEO", "CABINA" };
    private static readonly string[] Beneficios = { "Destruir: elimina misiles", "Destruir: elimina tragamonedas", "Destruir: elimina el rayo", "Protegida por las otras 3 piezas" };

    internal static VistaMejorasDiddy Crear(HudCombate hud)
    {
        var raiz = EstiloTorneo.Caja(hud.Contenido, "Información de las fases de Diddy");
        var vista = raiz.gameObject.AddComponent<VistaMejorasDiddy>();
        vista.raiz = raiz; vista.fuente = hud.Fuente; vista.hud = hud;
        vista.Construir();
        hud.DistribucionCambiada += vista.Distribuir;
        return vista;
    }

    private void Construir()
    {
        var avisoFondo = PlacaCombate.Crear(raiz, "Señal del ataque", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 10);
        panelAviso = avisoFondo.rectTransform;
        aviso = EstiloTorneo.Texto(panelAviso, "", fuente, 26, .025f, .05f, .95f, .90f, EstiloTorneo.Papel);
        panelAviso.gameObject.SetActive(false);

        var robot = PlacaCombate.Crear(raiz, "Esquema de componentes del robot", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 12);
        panelRobot = robot.rectTransform;
        EstiloTorneo.Texto(panelRobot, "ROBOT · COMPONENTES", fuente, 24, .035f, .87f, .93f, .10f, EstiloTorneo.Oro);
        for (int i = 0; i < 4; i++)
        {
            var fila = EstiloTorneo.Caja(panelRobot, "Componente " + Partes[i]);
            EstiloTorneo.Ubicar(fila, .035f, .035f + (3 - i) * .205f, .93f, .19f);
            impactos[i] = EstiloTorneo.Imagen(fila, "Impacto en " + Partes[i], Color.clear, -.012f, 0, 1.024f, 1);
            nombres[i] = EstiloTorneo.Texto(fila, "", fuente, 24, 0, .51f, 1, .46f, EstiloTorneo.Papel);
            nombres[i].alignment = TextAlignmentOptions.MidlineLeft;
            var fondoBarra = EstiloTorneo.Imagen(fila, "Fondo vida", EstiloTorneo.Acero, 0, .41f, 1, .065f);
            barras[i] = EstiloTorneo.Imagen(fondoBarra.transform, "Salud", EstiloTorneo.Oro, 0, 0, 1, 1);
            efectos[i] = EstiloTorneo.Texto(fila, "", fuente, 20, 0, .01f, 1, .34f, EstiloTorneo.Foco);
            efectos[i].alignment = TextAlignmentOptions.MidlineLeft;
            efectos[i].fontStyle = FontStyles.Normal;
        }
        panelRobot.gameObject.SetActive(false);

        var jackpot = PlacaCombate.Crear(raiz, "Secuencia anunciada del Jackpot", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 10);
        panelJackpot = jackpot.rectTransform;
        EstiloTorneo.Texto(panelJackpot, "JACKPOT · ORDEN DE ATAQUES", fuente, 22, .025f, .63f, .95f, .32f, EstiloTorneo.Oro);
        for (int i = 0; i < 4; i++)
        {
            var fondo = PlacaCombate.Crear(panelJackpot, "Paso " + (i + 1), EstiloTorneo.Azul, Color.clear, 0, 6);
            EstiloTorneo.Ubicar(fondo.rectTransform, .02f + i * .245f, .10f, .23f, .46f);
            fondosPaso[i] = fondo;
            pasos[i] = EstiloTorneo.Texto(fondo.transform, "", fuente, 23, .025f, .03f, .95f, .94f, EstiloTorneo.Papel);
        }
        panelJackpot.gameObject.SetActive(false);
        Distribuir();
    }

    private void OnRectTransformDimensionsChange() { if (panelRobot != null && panelAviso != null && panelJackpot != null) Distribuir(); }
    private void Distribuir()
    {
        float ancho = Mathf.Max(240, raiz.rect.width - 60);
        EstiloTorneo.Anclar(panelRobot, Vector2.one, new Vector2(-30, hud.YDetalleJefe), new Vector2(Mathf.Min(430, ancho * .44f), 286));
        EstiloTorneo.Anclar(panelAviso, new Vector2(.5f, 0), new Vector2(0, 132), new Vector2(Mathf.Min(650, ancho), 52));
        EstiloTorneo.Anclar(panelJackpot, new Vector2(.5f, 0), new Vector2(0, 32), new Vector2(Mathf.Min(710, ancho), 84));
    }

    internal void Avisar(string texto, Color color, float segundos)
    {
        if (panelAviso == null || aviso == null) return;
        aviso.text = texto; aviso.color = color;
        finAviso = Time.time + segundos;
        panelAviso.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (panelAviso == null) return;
        if (panelAviso.gameObject.activeSelf && Time.time >= finAviso) panelAviso.gameObject.SetActive(false);
        for (int i = 0; i < impactos.Length; i++)
            if (impactos[i] != null) impactos[i].color = new Color(.68f, .88f, 1f, Mathf.Clamp01((impactoHasta[i] - Time.time) / .32f) * .26f);
    }

    internal void PrepararRobot(IReadOnlyList<PuntoDebilRobotDiddy> partes)
    {
        if (panelRobot == null) return;
        LiberarSuscripciones();
        for (int i = 0; i < partes.Count && i < 4; i++)
        {
            int indice = i;
            saludAnterior[i] = -1; impactoHasta[i] = 0;
            var salud = partes[i].Salud;
            Action<int, int> actualizar = (actual, maxima) => ActualizarComponente(indice, actual, maxima);
            vidas.Add(salud); suscripciones.Add(actualizar);
            salud.OnVidaCambiada += actualizar;
            ActualizarComponente(i, salud.VidaActual, salud.VidaMaxima);
        }
        panelRobot.gameObject.SetActive(true);
    }

    private void ActualizarComponente(int i, int actual, int maxima)
    {
        if (nombres[i] == null || efectos[i] == null || barras[i] == null) return;
        bool destruido = actual <= 0;
        if (saludAnterior[i] >= 0 && actual < saludAnterior[i]) impactoHasta[i] = Time.time + .32f;
        saludAnterior[i] = actual;
        nombres[i].text = Partes[i] + " · " + (destruido ? "DESTRUIDO" : actual + "/" + maxima);
        nombres[i].color = destruido ? EstiloTorneo.Energia : EstiloTorneo.Papel;
        barras[i].rectTransform.anchorMax = new Vector2(maxima > 0 ? (float)actual / maxima : 0, 1);
        efectos[i].text = destruido ? (i == 0 ? "Misiles desactivados" : i == 1 ? "Tragamonedas desactivado" : i == 2 ? "Rayo desactivado" : "Robot derrotado") : Beneficios[i];
        if (i == 3 && !destruido && vidas.Count > 3 && !vidas[3].Invulnerable) efectos[i].text = "OBJETIVO FINAL · sube y dispara";
    }

    internal void ActualizarCabina()
    {
        if (vidas.Count > 3 && vidas[3] != null) ActualizarComponente(3, vidas[3].VidaActual, vidas[3].VidaMaxima);
    }

    internal void Jackpot(int paso, string ultimo)
    {
        if (panelJackpot == null) return;
        panelJackpot.gameObject.SetActive(paso >= 0);
        if (paso < 0) return;
        string[] orden = { "FICHAS", "DESCARGA", "DADOS", ultimo };
        for (int i = 0; i < 4; i++)
        {
            pasos[i].text = (i + 1) + " · " + orden[i];
            fondosPaso[i].color = i == paso ? EstiloTorneo.Oro : i < paso ? new Color32(20, 68, 57, 255) : EstiloTorneo.Azul;
            pasos[i].color = i == paso ? EstiloTorneo.Tinta : EstiloTorneo.Papel;
        }
    }

    private void LiberarSuscripciones()
    {
        for (int i = 0; i < vidas.Count; i++) if (vidas[i] != null) vidas[i].OnVidaCambiada -= suscripciones[i];
        vidas.Clear(); suscripciones.Clear();
    }
    private void OnDestroy()
    {
        LiberarSuscripciones();
        if (hud != null) hud.DistribucionCambiada -= Distribuir;
    }
}
