using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentación del jugador: obturador en solitario, señal local en cooperativo.
internal sealed class RegresoJugadorDiddy : MonoBehaviour
{
    private RectTransform arriba, abajo;
    private CanvasGroup grupo;
    private LineRenderer aro;
    private Material material;
    private bool local;
    private CanvasGroup hud;
    private float alphaHud;
    internal string Etapa { get; private set; }

    internal static RegresoJugadorDiddy Crear(Health jugador, DiddyGonzalez jefe, bool cooperativo, Vector3 punto)
    {
        var objeto = new GameObject("Regreso de " + jugador.name + " en Diddy", typeof(RectTransform));
        var vista = objeto.AddComponent<RegresoJugadorDiddy>(); vista.local = cooperativo;
        var arte = Object.FindFirstObjectByType<HudCombate>();
        int indice = jugador.GetComponent<PlayerMovement>().IndiceJugador;
        string nombre = indice == 0 ? IdentidadJugadores.Principal : IdentidadJugadores.Cooperativo;
        Color color = indice == 0 ? ConfiguracionCooperativo.ColorMateo : ConfiguracionCooperativo.ColorMateo2;
        if (cooperativo)
        {
            objeto.transform.position = punto;
            var cartel = RotuloMundoDiddy.Crear(objeto.transform, "Entrada del compañero", 3.0f, .6f, arte.Fuente, out TMP_Text texto);
            cartel.localPosition = Vector3.up * 2.4f; texto.text = nombre.ToUpperInvariant() + " · DE VUELTA"; texto.color = color;
            vista.grupo = cartel.gameObject.AddComponent<CanvasGroup>();
            vista.aro = new GameObject("Aro de reaparición").AddComponent<LineRenderer>(); vista.aro.transform.SetParent(objeto.transform, false);
            vista.material = new Material(Shader.Find("Sprites/Default")); vista.aro.sharedMaterial = vista.material;
            vista.aro.useWorldSpace = false; vista.aro.positionCount = 41; vista.aro.startWidth = vista.aro.endWidth = .075f; vista.aro.sortingOrder = 35;
            vista.aro.startColor = vista.aro.endColor = color;
        }
        else
        {
            var canvas = objeto.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
            vista.arriba = EstiloTorneo.Imagen(objeto.transform, "Cierre superior", EstiloTorneo.Tinta, 0, 1, 1, .5f).rectTransform;
            vista.abajo = EstiloTorneo.Imagen(objeto.transform, "Cierre inferior", EstiloTorneo.Tinta, 0, -.5f, 1, .5f).rectTransform;
            EstiloTorneo.Imagen(vista.arriba, "Luz del obturador", color, 0, 0, 1, .004f);
            EstiloTorneo.Imagen(vista.abajo, "Luz del obturador", color, 0, .996f, 1, .004f);
            var zona = AreaSeguraCombate.Crear(objeto.transform, "Reaparición segura");
            var tarjeta = EstiloTorneo.Caja(zona.Contenido, "Otra toma");
            EstiloTorneo.Anclar(tarjeta, new Vector2(.5f, .5f), Vector2.zero, new Vector2(820, 270));
            vista.grupo = tarjeta.gameObject.AddComponent<CanvasGroup>(); vista.grupo.alpha = 0;
            PlacaCombate.Crear(tarjeta, "Placa de regreso", EstiloTorneo.Azul, color, 3, 22, true);
            EstiloTorneo.Texto(tarjeta, "OTRA TOMA", arte.Fuente, 58, .05f, .56f, .90f, .32f, color);
            EstiloTorneo.Texto(tarjeta, nombre.ToUpperInvariant() + " VUELVE A LA PELEA", arte.Fuente, 30, .05f, .30f, .90f, .20f, EstiloTorneo.Papel);
            int fase = jefe.Fase3Activa ? 3 : jefe.Fase2Activa ? 2 : 1;
            EstiloTorneo.Texto(tarjeta, "FASE " + fase + " · " + (fase == 1 ? "PATIO Y PISCINA" : fase == 2 ? "CENTRO DE APUESTAS" : "LA ÚLTIMA APUESTA"),
                arte.Fuente, 26, .05f, .08f, .90f, .17f, EstiloTorneo.Foco);
            vista.hud = arte.Contenido.GetComponent<CanvasGroup>();
            if (vista.hud == null) vista.hud = arte.Contenido.gameObject.AddComponent<CanvasGroup>();
            vista.alphaHud = vista.hud.alpha; vista.hud.alpha = 0;
        }
        vista.Etapa = "Cierre"; return vista;
    }
    private void Cubrir(float p)
    {
        EstiloTorneo.Ubicar(arriba, 0, 1 - p * .5f, 1, .5f);
        EstiloTorneo.Ubicar(abajo, 0, -.5f + p * .5f, 1, .5f);
    }
    internal IEnumerator Cerrar()
    {
        Etapa = "Cierre";
        yield return Animar(.32f, p => { Cubrir(p); grupo.alpha = p; });
        Etapa = "Regreso";
        yield return Animar(.45f, p => grupo.alpha = 1);
    }
    internal IEnumerator Abrir()
    {
        Etapa = "Entrada";
        yield return Animar(.42f, p => { Cubrir(1 - p); grupo.alpha = 1 - p; });
    }
    internal IEnumerator Materializar()
    {
        Etapa = "Entrada";
        yield return Animar(.45f, p =>
        {
            grupo.alpha = 1 - p;
            for (int i = 0; i < aro.positionCount; i++)
            {
                float a = i / 40f * Mathf.PI * 2;
                aro.SetPosition(i, new Vector3(Mathf.Cos(a) * (.85f + p * .35f), .08f + Mathf.Sin(a) * .20f));
            }
            Color color = aro.startColor; color.a = 1 - p; aro.startColor = aro.endColor = color;
        });
    }
    private IEnumerator Animar(float segundos, System.Action<float> pintar)
    {
        for (float t = 0; t < segundos; t += local ? Time.deltaTime : Time.unscaledDeltaTime)
        { pintar(Mathf.SmoothStep(0, 1, t / segundos)); yield return null; }
        pintar(1);
    }
    private void OnDestroy()
    {
        if (hud != null) hud.alpha = alphaHud;
        if (material != null) Destroy(material);
    }
}
