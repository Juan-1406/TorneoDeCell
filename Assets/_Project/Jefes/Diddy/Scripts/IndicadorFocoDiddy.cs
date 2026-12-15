using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class RotuloMundoDiddy
{
    internal static RectTransform Crear(Transform padre, string nombre, float ancho, float alto, TMP_FontAsset fuente, out TMP_Text texto)
    {
        var raiz = (RectTransform)new GameObject(nombre, typeof(RectTransform), typeof(Canvas)).transform;
        raiz.SetParent(padre, false); raiz.sizeDelta = new Vector2(ancho * 100, alto * 100);
        raiz.localScale = Vector3.one * .01f;
        var canvas = raiz.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 38;
        PlacaCombate.Crear(raiz, "Fondo legible", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 7);
        texto = EstiloTorneo.Texto(raiz, "", fuente, 32, .04f, .12f, .92f, .80f, EstiloTorneo.Papel);
        return raiz;
    }
}

internal sealed class IndicadorFocoDiddy : MonoBehaviour
{
    private DiddyGonzalez jefe;
    private int indice;
    private RectTransform cartel;
    private TMP_Text texto;
    private Image barra;
    internal static void Crear(DiddyGonzalez jefe, Transform padre, Vector2 punto, int indice, TMP_FontAsset fuente)
    {
        var objeto = new GameObject("Indicador de foco " + (indice + 1)); objeto.transform.SetParent(padre, false);
        var vista = objeto.AddComponent<IndicadorFocoDiddy>(); vista.jefe = jefe; vista.indice = indice;
        vista.cartel = RotuloMundoDiddy.Crear(objeto.transform, "Cuenta atrás del foco", 2.8f, .68f, fuente, out vista.texto);
        vista.cartel.position = punto;
        vista.barra = EstiloTorneo.Imagen(vista.cartel, "Tiempo de ventaja", EstiloTorneo.Energia, .05f, .08f, .90f, .065f);
        vista.cartel.gameObject.SetActive(false);
    }
    private void Update()
    {
        if (jefe == null || cartel == null) return;
        float restante = jefe.TiempoFocoApagado2(indice);
        cartel.gameObject.SetActive(jefe.Fase2Activa && restante > 0);
        if (restante <= 0) return;
        texto.text = "FOCO " + (indice + 1) + " · " + restante.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s";
        texto.color = restante <= 1 ? EstiloTorneo.Oro : EstiloTorneo.Energia;
        barra.color = texto.color;
        barra.rectTransform.anchorMax = new Vector2(.05f + .90f * Mathf.Clamp01(restante / 6), .145f);
    }
}
