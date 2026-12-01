using UnityEngine;

public sealed class EfectoBaba : MonoBehaviour
{
    private SpriteRenderer imagen;
    private Sprite[] cuadros;
    private float inicio, duracion, ancho;

    private Sprite[] cell;
    private Vector2 salidaCell, aterrizaje;
    private float vueloCell;
    private bool espejo;

    // El invitado es sólo un actor visual. Al separarse del proyectil ya no lleva daño.
    internal static void SoltarCell(Vector2 punto, Vector2 velocidad, Bounds cancha, Sprite[] poses)
    {
        var go = new GameObject("Caída del Cell Junior");
        var efecto = go.AddComponent<EfectoBaba>();
        efecto.imagen = go.AddComponent<SpriteRenderer>();
        efecto.imagen.sortingOrder = 24;
        efecto.cell = poses;
        efecto.inicio = Time.time;
        efecto.ancho = 1.45f;
        float piso = cancha.max.y;
        efecto.salidaCell = new Vector2(punto.x, Mathf.Max(piso, punto.y - .35f));
        float altura = efecto.salidaCell.y - piso;
        efecto.vueloCell = Mathf.Sqrt(2f * altura / 15f);
        float x = punto.x + Mathf.Clamp(velocidad.x * .22f, -3f, 3f) * efecto.vueloCell;
        efecto.aterrizaje = new Vector2(Mathf.Clamp(x, cancha.min.x + .75f, cancha.max.x - .75f), piso);
        efecto.espejo = velocidad.x < 0f;
        efecto.DibujarCell(0f);
    }

    private void DibujarCell(float tiempo)
    {
        float enSuelo = tiempo - vueloCell;
        if (enSuelo >= 1.4f) { Destroy(gameObject); return; }
        bool cayendo = enSuelo < 0f;
        int pose = cayendo ? 7 : enSuelo < .18f ? 8 : enSuelo < .38f ? 9 : enSuelo < .96f ? 10 : 11;
        imagen.sprite = cell[pose];
        imagen.flipX = espejo;
        Vector2 pies = aterrizaje;
        if (cayendo)
        {
            float t = tiempo / vueloCell;
            pies.x = Mathf.Lerp(salidaCell.x, aterrizaje.x, t);
            pies.y = Mathf.Lerp(salidaCell.y, aterrizaje.y, t*t);
        }
        float escala = ancho / imagen.sprite.bounds.size.x;
        transform.localScale = Vector3.one * escala;
        transform.position = pies - Vector2.up * (imagen.sprite.bounds.min.y * escala);
        imagen.color = new Color(1, 1, 1, Mathf.Clamp01((1.4f - enSuelo) / .24f));
    }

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
        if (cell != null) { DibujarCell(Time.time - inicio); return; }
        float t = (Time.time - inicio) / duracion;
        if (t >= 1f) { Destroy(gameObject); return; }
        Dibujar(t);
    }
}
