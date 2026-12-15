using UnityEngine;

internal enum TipoAvisoDiddy { Fotografia, Ola, Salto, Embestida, Cierre, Refugio }

// Señales sin colisiones. Conservan los límites reales; la forma explica la amenaza.
internal sealed class AvisoZonaDiddy : MonoBehaviour
{
    private readonly LineRenderer[] lineas = new LineRenderer[22], sombras = new LineRenderer[22];
    private LineRenderer propietario;
    private Bounds zona;
    private Color color;
    private float progreso, sentido;
    private bool activo;
    private int usados;
    internal TipoAvisoDiddy Tipo { get; private set; }
    internal Bounds Zona => zona;
    internal bool Visible => activo && propietario != null && propietario.enabled;

    internal static AvisoZonaDiddy Crear(LineRenderer propietario, Material material)
    {
        var objeto = new GameObject("Señal del ataque de Diddy"); objeto.transform.SetParent(propietario.transform, false);
        var aviso = objeto.AddComponent<AvisoZonaDiddy>(); aviso.propietario = propietario;
        LineRenderer CrearLinea(string nombre, float ancho, int orden)
        {
            var linea = new GameObject(nombre).AddComponent<LineRenderer>(); linea.transform.SetParent(objeto.transform, false);
            linea.sharedMaterial = material; linea.useWorldSpace = true; linea.sortingOrder = orden;
            linea.startWidth = linea.endWidth = ancho; linea.numCapVertices = 2; linea.enabled = false;
            return linea;
        }
        for (int i = 0; i < aviso.lineas.Length; i++)
        {
            aviso.sombras[i] = CrearLinea("Contraste " + i, .13f, 25);
            aviso.lineas[i] = CrearLinea("Símbolo " + i, .05f, 26);
        }
        return aviso;
    }

    internal void Mostrar(Bounds limites, Color tinta, TipoAvisoDiddy tipo, float avance, float direccion)
    {
        zona = limites; color = tinta; Tipo = tipo; progreso = Mathf.Clamp01(avance);
        sentido = direccion < 0 ? -1 : 1; activo = tinta.a > .01f;
        Dibujar();
    }

    private void Trazo(params Vector3[] puntos)
    {
        var linea = lineas[usados]; var sombra = sombras[usados++];
        linea.enabled = sombra.enabled = true;
        linea.positionCount = sombra.positionCount = puntos.Length;
        linea.SetPositions(puntos); sombra.SetPositions(puntos);
        Color tinta = color; tinta.a = Mathf.Max(.65f, color.a);
        linea.startColor = linea.endColor = tinta;
        sombra.startColor = sombra.endColor = new Color(.02f, .035f, .065f, .85f);
    }
    private void Flecha(Vector3 punto, Vector2 rumbo, float tamano = .30f)
    {
        rumbo.Normalize(); Vector3 normal = new Vector3(-rumbo.y, rumbo.x) * tamano;
        Vector3 atras = punto - (Vector3)rumbo * tamano;
        Trazo(atras + normal, punto, atras - normal);
    }
    private void Salto(Vector3 punto)
    {
        Trazo(punto + new Vector3(-.45f, 0), punto + new Vector3(-.33f, .52f), punto + new Vector3(0, .85f),
            punto + new Vector3(.33f, .52f), punto + new Vector3(.45f, 0));
        Flecha(punto + Vector3.up * .85f, Vector2.up, .22f);
    }
    private void Dibujar()
    {
        usados = 0;
        if (Visible)
        {
            Vector3 min = zona.min, max = zona.max, centro = zona.center;
            if (Tipo == TipoAvisoDiddy.Ola)
            {
                float alto = Mathf.Max(.85f, zona.size.y);
                var onda = new Vector3[25];
                for (int i = 0; i < onda.Length; i++)
                {
                    float u = i / (float)(onda.Length - 1);
                    onda[i] = new Vector3(Mathf.Lerp(min.x, max.x, u), min.y + alto * (.42f + .22f * Mathf.Sin(u * Mathf.PI * 4 - Time.time * 5)), 0);
                }
                Trazo(onda);
                for (int i = 0; i < 3; i++) Flecha(new Vector3(centro.x + sentido * (.6f + i * .55f), min.y + .22f), Vector2.right * sentido, .17f);
                Salto(new Vector3(centro.x, min.y + alto + .15f));
            }
            else if (Tipo == TipoAvisoDiddy.Salto || Tipo == TipoAvisoDiddy.Embestida)
            {
                float y = min.y + .07f;
                for (int i = 0; i < 5; i++)
                {
                    float x = Mathf.Lerp(min.x + .55f, max.x - .55f, (i + .5f) / 5);
                    Trazo(new Vector3(x - .43f, y), new Vector3(x, y + .13f), new Vector3(x + .43f, y));
                    if (Tipo == TipoAvisoDiddy.Embestida)
                        Flecha(new Vector3(x + sentido * Mathf.Repeat(Time.time * .9f, .22f), centro.y), Vector2.right * sentido, .34f);
                    else Salto(new Vector3(x, max.y + .10f));
                }
                Trazo(new Vector3(min.x, min.y), new Vector3(min.x, max.y));
                Trazo(new Vector3(max.x, min.y), new Vector3(max.x, max.y));
            }
            else if (Tipo == TipoAvisoDiddy.Refugio)
            {
                Trazo(new Vector3(min.x, min.y + .6f), new Vector3(min.x, min.y), new Vector3(max.x, min.y), new Vector3(max.x, min.y + .6f));
                for (int i = 0; i < 3; i++)
                {
                    float y = min.y + 1 + i;
                    Trazo(new Vector3(min.x, y), new Vector3(min.x, y + .45f));
                    Trazo(new Vector3(max.x, y), new Vector3(max.x, y + .45f));
                }
                Vector3 escudo = new Vector3(centro.x, min.y + 1.7f);
                Trazo(escudo + new Vector3(-.50f, .35f), escudo + new Vector3(0, .6f), escudo + new Vector3(.50f, .35f),
                    escudo + new Vector3(.42f, -.25f), escudo + new Vector3(0, -.55f), escudo + new Vector3(-.42f, -.25f), escudo + new Vector3(-.50f, .35f));
                Trazo(escudo + new Vector3(-.25f, 0), escudo + new Vector3(-.04f, -.20f), escudo + new Vector3(.30f, .23f));
            }
            else
            {
                float tramo = Mathf.Min(.55f, Mathf.Min(zona.size.x, zona.size.y) * .24f);
                for (int i = 0; i < 4; i++)
                {
                    float sx = i < 2 ? -1 : 1, sy = i % 2 == 0 ? -1 : 1;
                    Vector3 esquina = centro + new Vector3(sx * zona.extents.x, sy * zona.extents.y, 0);
                    Trazo(esquina - new Vector3(sx * tramo, 0), esquina, esquina - new Vector3(0, sy * tramo));
                }
                if (Tipo == TipoAvisoDiddy.Cierre)
                {
                    float espacio = zona.extents.x * Mathf.Lerp(.80f, .20f, progreso);
                    Flecha(centro + Vector3.left * espacio, Vector2.right, .26f);
                    Flecha(centro + Vector3.right * espacio, Vector2.left, .26f);
                    Trazo(new Vector3(min.x, min.y), new Vector3(min.x, max.y));
                    Trazo(new Vector3(max.x, min.y), new Vector3(max.x, max.y));
                }
                else
                {
                    float radio = .27f;
                    var aro = new Vector3[25];
                    for (int i = 0; i < aro.Length; i++)
                    { float a = (90 - i / 24f * Mathf.Max(.04f, progreso) * 360) * Mathf.Deg2Rad; aro[i] = centro + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * radio; }
                    Trazo(aro);
                    Trazo(centro + Vector3.left * .10f, centro + Vector3.right * .10f);
                    Trazo(centro + Vector3.down * .10f, centro + Vector3.up * .10f);
                }
            }
        }
        for (int i = usados; i < lineas.Length; i++) lineas[i].enabled = sombras[i].enabled = false;
    }
    private void LateUpdate() { if (!Visible) activo = false; Dibujar(); }
}
