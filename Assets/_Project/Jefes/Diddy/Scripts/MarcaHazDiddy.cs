using TMPro;
using UnityEngine;

// La preparación usa corchetes abiertos; el daño, una franja dentada y una cruz.
internal sealed class MarcaHazDiddy : MonoBehaviour
{
    private LineRenderer trazo;
    private TMP_Text etiqueta;
    private RectTransform cartel;
    internal static MarcaHazDiddy Crear(Transform padre, Vector2 punto, Material material, TMP_FontAsset fuente)
    {
        var objeto = new GameObject("Estado del foco sobre el suelo"); objeto.transform.SetParent(padre, false); objeto.transform.position = punto;
        var vista = objeto.AddComponent<MarcaHazDiddy>();
        vista.trazo = objeto.AddComponent<LineRenderer>();
        vista.trazo.sharedMaterial = material; vista.trazo.useWorldSpace = false;
        vista.trazo.startWidth = vista.trazo.endWidth = .055f; vista.trazo.sortingOrder = 28;
        vista.cartel = RotuloMundoDiddy.Crear(objeto.transform, "Estado del haz", 1.75f, .50f, fuente, out vista.etiqueta);
        vista.cartel.localPosition = new Vector3(0, .62f, 0);
        vista.Mostrar(false, true);
        return vista;
    }
    internal void Mostrar(bool danio, bool visible)
    {
        trazo.enabled = visible; cartel.gameObject.SetActive(visible);
        if (!visible) return;
        Color color = danio ? EstiloTorneo.Coral : EstiloTorneo.Oro;
        etiqueta.text = danio ? "X  PELIGRO" : "PREPARA"; etiqueta.color = color;
        trazo.startColor = trazo.endColor = color;
        Vector3[] puntos = danio ? new[] { new Vector3(-1.6f, 0), new Vector3(-1.2f, .18f), new Vector3(-.8f, 0),
            new Vector3(-.4f, .18f), Vector3.zero, new Vector3(.4f, .18f), new Vector3(.8f, 0),
            new Vector3(1.2f, .18f), new Vector3(1.6f, 0) } : new[] {
            new Vector3(-1.6f, .30f), new Vector3(-1.6f, 0), new Vector3(-.9f, 0),
            new Vector3(.9f, 0), new Vector3(1.6f, 0), new Vector3(1.6f, .30f) };
        trazo.positionCount = puntos.Length; trazo.SetPositions(puntos);
    }
}
