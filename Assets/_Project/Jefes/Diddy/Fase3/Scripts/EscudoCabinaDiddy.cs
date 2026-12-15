using TMPro;
using UnityEngine;

internal sealed class EscudoCabinaDiddy : MonoBehaviour
{
    private LineRenderer borde, silueta;
    private RectTransform cartel;
    private TMP_Text texto;
    private float hasta, siguienteSonido;
    internal static EscudoCabinaDiddy Crear(Transform padre, Material material, TMP_FontAsset fuente)
    {
        var raiz = new GameObject("Respuesta del escudo de cabina"); raiz.transform.SetParent(padre, false);
        var vista = raiz.AddComponent<EscudoCabinaDiddy>();
        LineRenderer Anillo(string nombre, float ancho, int orden)
        {
            var linea = new GameObject(nombre).AddComponent<LineRenderer>(); linea.transform.SetParent(raiz.transform, false);
            linea.sharedMaterial = material; linea.useWorldSpace = false; linea.positionCount = 7;
            linea.startWidth = linea.endWidth = ancho; linea.sortingOrder = orden;
            for (int i = 0; i < 7; i++)
            { float a = (30 + i * 60) * Mathf.Deg2Rad; linea.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 1.15f); }
            return linea;
        }
        vista.silueta = Anillo("Contorno del escudo", .14f, 30);
        vista.borde = Anillo("Escudo hexagonal", .065f, 31);
        vista.cartel = RotuloMundoDiddy.Crear(raiz.transform, "Cabina protegida", 2.8f, .62f, fuente, out vista.texto);
        vista.cartel.localPosition = Vector3.up * 1.55f;
        vista.texto.text = "CABINA PROTEGIDA"; vista.texto.color = EstiloTorneo.Foco;
        vista.Ocultar(); return vista;
    }
    internal bool Rebotar()
    {
        hasta = Time.time + .38f;
        bool sonido = Time.time >= siguienteSonido;
        if (sonido) siguienteSonido = Time.time + .25f;
        return sonido;
    }
    internal void Ocultar()
    {
        hasta = 0;
        if (borde != null) borde.enabled = false;
        if (silueta != null) silueta.enabled = false;
        if (cartel != null) cartel.gameObject.SetActive(false);
    }
    private void Update()
    {
        bool visible = Time.time < hasta;
        borde.enabled = silueta.enabled = visible; cartel.gameObject.SetActive(visible);
        if (!visible) return;
        float alpha = Mathf.Clamp01((hasta - Time.time) / .20f);
        borde.startColor = borde.endColor = new Color(.65f, .90f, 1, alpha);
        silueta.startColor = silueta.endColor = new Color(.02f, .03f, .07f, alpha);
    }
}
