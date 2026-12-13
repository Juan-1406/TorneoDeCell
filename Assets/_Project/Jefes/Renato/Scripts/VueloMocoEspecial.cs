using UnityEngine;

public sealed class VueloMocoEspecial : MonoBehaviour
{
    private AtaqueNasalRenato.Tipo tipo;
    private Rigidbody2D cuerpo;
    private VisualProyectilNeon visual;
    private Sprite[] cuadros;
    private CircleCollider2D nucleo;
    private Vector2 offsetOriginal;
    private float radioOriginal;
    private float tiempo, gravedad, piso, sentido;
    private int rebotes;
    private EfectosRenatoFinal efectos;
    private float siguienteGota;
    private bool arrastrando;
    private LineRenderer marca;
    public int RebotesRealizados { get; private set; }

    internal void Configurar(AtaqueNasalRenato.Tipo patron, Vector2 salida, float caida, int saltos,
        float superficie, LineRenderer aviso)
    {
        tipo = patron;
        efectos = FindFirstObjectByType<EfectosRenatoFinal>();
        cuerpo = GetComponent<Rigidbody2D>();
        visual = GetComponent<VisualProyectilNeon>();
        nucleo = GetComponent<CircleCollider2D>();
        offsetOriginal = nucleo.offset;
        radioOriginal = nucleo.radius;
        cuerpo.linearVelocity = salida;
        sentido = Mathf.Sign(salida.x);
        gravedad = caida;
        piso = superficie;
        rebotes = saltos;
        marca = aviso;
        var arte = RecursosRenatoFinal.Cargar();
        cuadros = tipo == AtaqueNasalRenato.Tipo.Boomerang ? arte.curva : tipo == AtaqueNasalRenato.Tipo.Burbuja ? arte.burbuja : arte.gota;
        GetComponent<Bullet>().Especial = this;
        Dibujar();
    }

    internal void PrepararPaso()
    {
        tiempo += Time.fixedDeltaTime;
        Vector2 v = cuerpo.linearVelocity;
        if (tipo == AtaqueNasalRenato.Tipo.Boomerang)
        {
            float giro = Mathf.Clamp01((tiempo - .48f) / .94f);
            float anterior = Mathf.Clamp01((tiempo - Time.fixedDeltaTime - .48f) / .94f);
            v = Quaternion.Euler(0f, 0f, -sentido * 168f * (giro - anterior)) * v;
        }
        if (!arrastrando) v.y -= gravedad * Time.fixedDeltaTime;
        cuerpo.linearVelocity = v;
        Dibujar();
        if (tiempo >= siguienteGota)
        {
            siguienteGota = tiempo + .11f;
            efectos?.Gota(visual.Imagen.bounds.center);
        }
    }

    private void Dibujar()
    {
        if (cuerpo.linearVelocity.sqrMagnitude > .0001f) transform.right = cuerpo.linearVelocity.normalized;
        if (cuadros == null || cuadros.Length == 0 || visual == null) return;
        Sprite cuadro = cuadros[Mathf.FloorToInt(tiempo * 12f) % cuadros.Length];
        visual.DibujarBaba(cuadro, arrastrando ? .9f : tipo == AtaqueNasalRenato.Tipo.Boomerang ? 1f : .82f, arrastrando);
        var imagen = visual.Imagen.transform;
        Bounds b = cuadro.bounds;
        Vector2 centro = b.center;
        if (!arrastrando && tipo != AtaqueNasalRenato.Tipo.Boomerang) centro.x = b.max.x - b.extents.y;
        nucleo.offset = transform.InverseTransformPoint(imagen.TransformPoint(centro));
        nucleo.radius = Mathf.Min(b.extents.x, b.extents.y) * Mathf.Abs(imagen.localScale.x);
    }

    internal bool Contacto(RaycastHit2D hit)
    {
        if (hit.normal.y < .65f || cuerpo.linearVelocity.y >= 0f) return false;
        if (tipo == AtaqueNasalRenato.Tipo.Rastrero && !arrastrando)
        {
            arrastrando = true;
            cuadros = RecursosRenatoFinal.Cargar().charco;
            cuerpo.linearVelocity = new Vector2(sentido * 5.4f, 0f);
            Dibujar();
            cuerpo.position += Vector2.up * (piso + .02f - visual.Imagen.bounds.min.y);
            return true;
        }
        if (tipo != AtaqueNasalRenato.Tipo.Saltarin || rebotes <= 0) return false;
        rebotes--;
        RebotesRealizados++;
        Vector2 v = cuerpo.linearVelocity;
        cuerpo.position += v.normalized * hit.distance + Vector2.up * .03f;
        cuerpo.linearVelocity = new Vector2(v.x * .87f, Mathf.Abs(v.y) * .68f);
        EfectoBaba.Huellas(hit.point, .65f);
        return true;
    }

    private void OnDisable()
    {
        if (marca != null) Destroy(marca.gameObject);
        if (nucleo != null) { nucleo.offset = offsetOriginal; nucleo.radius = radioOriginal; }
    }
}
