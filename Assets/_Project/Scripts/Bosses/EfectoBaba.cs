using UnityEngine;

public sealed class EfectoBaba : MonoBehaviour
{
    private SpriteRenderer imagen;
    private Sprite[] cuadros;
    private float inicio, duracion, ancho;

    internal static void Huellas(Vector2 punto, float ancho) =>
        Secuencia(punto, ancho, RecursosRenatoFinal.Cargar().salpicar, .3f);

    internal static void Secuencia(Vector2 punto, float ancho, Sprite[] sprites, float segundos)
    {
        if (sprites == null || sprites.Length == 0) return;
        var go = new GameObject("Salpicadura en la cancha");
        go.transform.position = punto;
        var efecto = go.AddComponent<EfectoBaba>();
        efecto.imagen = go.AddComponent<SpriteRenderer>();
        efecto.imagen.sortingOrder = 23;
        efecto.cuadros = sprites;
        efecto.duracion = segundos;
        efecto.inicio = Time.time;
        efecto.ancho = ancho;
        efecto.Dibujar(0f);
    }

    internal static LineRenderer Advertir(Vector2 punto, float ancho, Material material)
    {
        var r = new GameObject("Zona de caída de moco").AddComponent<LineRenderer>();
        r.sharedMaterial = material;
        r.sortingOrder = 18;
        r.startColor = r.endColor = new Color(.9f, .84f, .3f, .68f);
        r.widthMultiplier = .055f;
        r.loop = true;
        r.positionCount = 24;
        for (int i = 0; i < r.positionCount; i++)
        {
            float a = i * 2f * Mathf.PI / r.positionCount;
            r.SetPosition(i, punto + new Vector2(Mathf.Cos(a) * ancho, Mathf.Sin(a) * .13f));
        }
        return r;
    }

    private void Dibujar(float t)
    {
        imagen.sprite = cuadros[Mathf.Min((int)(t * cuadros.Length), cuadros.Length - 1)];
        transform.localScale = Vector3.one * (ancho / imagen.sprite.bounds.size.x);
        imagen.color = new Color(1, 1, 1, Mathf.Clamp01((1f-t)*4));
    }

    private void Update()
    {
        float t = (Time.time - inicio) / duracion;
        if (t >= 1f) { Destroy(gameObject); return; }
        Dibujar(t);
    }
}
