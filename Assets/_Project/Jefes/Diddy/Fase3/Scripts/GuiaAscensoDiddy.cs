using System.Linq;
using TMPro;
using UnityEngine;

internal sealed class GuiaAscensoDiddy : MonoBehaviour
{
    private Collider2D[] plataformas;
    private LineRenderer[] flechas;
    private RectTransform[] etiquetas;
    private CanvasGroup[] opacidades;
    private readonly Vector3[] esquinas = new Vector3[4];
    private float fin;
    internal static GuiaAscensoDiddy Crear(Transform padre, Material material, TMP_FontAsset fuente)
    {
        var objeto = new GameObject("Guía temporal del ascenso final"); objeto.transform.SetParent(padre, false);
        var guia = objeto.AddComponent<GuiaAscensoDiddy>();
        guia.plataformas = padre.GetComponentsInChildren<PlataformaRobotDiddy>().OrderByDescending(p => p.transform.position.x)
            .Select(p => p.GetComponent<Collider2D>()).ToArray();
        guia.flechas = new LineRenderer[guia.plataformas.Length];
        guia.etiquetas = new RectTransform[guia.plataformas.Length]; guia.opacidades = new CanvasGroup[guia.plataformas.Length];
        for (int i = 0; i < guia.plataformas.Length; i++)
        {
            var flecha = new GameObject("Salto " + (i + 1)).AddComponent<LineRenderer>(); flecha.transform.SetParent(objeto.transform, false);
            flecha.sharedMaterial = material; flecha.useWorldSpace = true; flecha.positionCount = 3;
            flecha.startWidth = flecha.endWidth = .08f; flecha.sortingOrder = 32; guia.flechas[i] = flecha;
            guia.etiquetas[i] = RotuloMundoDiddy.Crear(objeto.transform, "Ruta de ascenso " + (i + 1), 1.65f, .5f, fuente, out TMP_Text texto);
            texto.text = (i + 1) + " · SUBE"; texto.color = EstiloTorneo.Energia;
            guia.opacidades[i] = guia.etiquetas[i].gameObject.AddComponent<CanvasGroup>();
        }
        guia.fin = Time.time + 4f; return guia;
    }
    private void LateUpdate()
    {
        if (Time.time >= fin) { Destroy(gameObject); return; }
        for (int i = 0; i < plataformas.Length; i++)
        {
            if (plataformas[i] == null) continue;
            var caja = plataformas[i].bounds;
            Vector3 punto = new Vector3(caja.center.x, caja.max.y + .45f + Mathf.Sin(Time.time * 4) * .06f, 0);
            flechas[i].SetPositions(new[] { punto + new Vector3(-.25f, .16f), punto + Vector3.down * .10f, punto + new Vector3(.25f, .16f) });
            float alpha = Mathf.Clamp01(fin - Time.time);
            flechas[i].startColor = flechas[i].endColor = new Color(.37f, .92f, .81f, alpha);
            etiquetas[i].position = punto + Vector3.up * .65f; opacidades[i].alpha = alpha;
            bool visible = true;
            var camara = Camera.main;
            if (camara != null)
            {
                etiquetas[i].GetWorldCorners(esquinas);
                foreach (var esquina in esquinas)
                {
                    Vector3 pantalla = camara.WorldToViewportPoint(esquina);
                    visible &= pantalla.x >= .01f && pantalla.x <= .99f && pantalla.y >= .01f && pantalla.y <= .99f;
                }
            }
            // Las plataformas fuera de cámara no dejan rótulos cortados en los bordes.
            flechas[i].enabled = visible; opacidades[i].alpha = visible ? alpha : 0;
        }
    }
}
