using UnityEngine;

// Anima la línea ya calculada. Nunca recalcula el blanco ni desplaza sus extremos.
[DisallowMultipleComponent]
public sealed class AvisoDisparoPadrePasta : MonoBehaviour
{
    private LineRenderer linea;
    private SpriteRenderer[] motas;
    private float inicio, duracion, ancho;
    private Color color;

    internal void ContrastePredicador()
    {
        ancho *= .7f; color.a *= .78f;
        for (int i = 1; i < motas.Length; i += 2) motas[i].gameObject.SetActive(false);
    }

    internal void Configurar(LineRenderer trayectoria, float segundos, int cantidad)
    {
        linea = trayectoria;
        inicio = Time.time;
        duracion = Mathf.Max(.01f, segundos);
        color = linea.startColor;
        ancho = linea.widthMultiplier;
        motas = new SpriteRenderer[Mathf.Clamp(cantidad, 0, 6)];
        for (int i = 0; i < motas.Length; i++)
        {
            var mota = new GameObject("Pulso hacia el disparo").AddComponent<SpriteRenderer>();
            mota.transform.SetParent(transform, false);
            mota.sprite = FeedbackCombate.Punto;
            mota.sharedMaterial = linea.sharedMaterial;
            mota.sortingOrder = linea.sortingOrder + 1;
            motas[i] = mota;
        }
        Update();
    }

    private void Update()
    {
        if (linea == null) return;
        float avance = Mathf.Clamp01((Time.time - inicio) / duracion);
        float destello = avance > .88f ? Mathf.Sin((avance - .88f) / .12f * Mathf.PI) : 0f;
        Color tinte = Color.Lerp(color, Color.white, destello * .55f);
        tinte.a = color.a * Mathf.Lerp(.35f, 1f, avance) + destello * .16f;
        linea.startColor = linea.endColor = tinte;
        linea.widthMultiplier = ancho * (1f + avance * .25f + destello * .5f);
        Vector3 origen = linea.GetPosition(0), fin = linea.GetPosition(1);
        float angulo = Mathf.Atan2(fin.y - origen.y, fin.x - origen.x) * Mathf.Rad2Deg;
        for (int i = 0; i < motas.Length; i++)
        {
            float progreso = Mathf.Repeat((Time.time - inicio) * 1.25f + i / (float)motas.Length, 1f);
            var mota = motas[i];
            mota.transform.position = Vector3.Lerp(origen, fin, progreso);
            mota.transform.rotation = Quaternion.Euler(0f, 0f, angulo);
            mota.transform.localScale = new Vector3(.14f + avance * .08f, .035f, 1f);
            tinte.a = (.2f + avance * .35f) * Mathf.Sin(progreso * Mathf.PI);
            mota.color = tinte;
        }
    }
}
