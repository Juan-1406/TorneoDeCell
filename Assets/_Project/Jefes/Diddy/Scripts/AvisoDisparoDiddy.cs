using System.Collections.Generic;
using UnityEngine;

// Aviso local: obturador, cuenta atrás y dirección. No tapa la arena ni tiene colisiones.
internal sealed class AvisoDisparoDiddy : MonoBehaviour
{
    private LineRenderer propietario, carga;
    private Material material;
    private readonly List<(LineRenderer linea, LineRenderer sombra, Color color)> trazos =
        new List<(LineRenderer, LineRenderer, Color)>();
    private readonly List<LineRenderer> flechas = new List<LineRenderer>();
    private readonly List<LineRenderer> objetivo = new List<LineRenderer>();
    private float inicio, duracion;
    private bool visible;
    internal bool Visible => visible;

    internal static AvisoDisparoDiddy Crear(Transform padre, Material material, LineRenderer propietario)
    {
        var objeto = new GameObject("Aviso de trayectoria de Diddy");
        objeto.transform.SetParent(padre, false);
        var aviso = objeto.AddComponent<AvisoDisparoDiddy>();
        aviso.material = material; aviso.propietario = propietario;
        aviso.carga = aviso.Linea("Obturador · cuenta atrás", 33, .055f, EstiloTorneo.Oro);
        for (int i = 0; i < 4; i++)
        {
            var esquina = aviso.Linea("Cámara · esquina " + i, 3, .055f, EstiloTorneo.Papel);
            Esquina(esquina, Vector2.zero, .48f, .48f, .16f, i);
            aviso.objetivo.Add(aviso.Linea("Objetivo · esquina " + i, 3, .045f, EstiloTorneo.Oro));
        }
        // Tres marcas para un tiro dirigido, dos por cada dirección de un abanico.
        for (int i = 0; i < 10; i++)
            aviso.flechas.Add(aviso.Linea("Dirección · marca " + i, 3, .05f, new Color(1f, .76f, .34f, .85f)));
        aviso.Ocultar();
        return aviso;
    }

    private LineRenderer Linea(string nombre, int puntos, float grosor, Color color)
    {
        LineRenderer Crear(string sufijo, float ancho, Color tinta, int orden)
        {
            var linea = new GameObject(nombre + sufijo).AddComponent<LineRenderer>();
            linea.transform.SetParent(transform, false); linea.sharedMaterial = material;
            linea.useWorldSpace = false; linea.positionCount = puntos;
            linea.startWidth = linea.endWidth = ancho;
            linea.startColor = linea.endColor = tinta;
            linea.sortingOrder = orden; linea.numCapVertices = 2;
            return linea;
        }
        var frente = Crear("", grosor, color, 25);
        var contorno = Crear(" · contorno", grosor + .055f, new Color(.025f, .04f, .08f, .8f), 24);
        trazos.Add((frente, contorno, color));
        return frente;
    }

    private static void Esquina(LineRenderer linea, Vector2 centro, float x, float y, float tramo, int indice)
    {
        float sx = indice < 2 ? -1 : 1, sy = indice % 2 == 0 ? -1 : 1;
        var vertice = centro + new Vector2(sx * x, sy * y);
        linea.SetPosition(0, vertice - new Vector2(sx * tramo, 0));
        linea.SetPosition(1, vertice);
        linea.SetPosition(2, vertice - new Vector2(0, sy * tramo));
    }

    private static void Flecha(LineRenderer linea, Vector2 punto, Vector2 rumbo)
    {
        Vector2 normal = new Vector2(-rumbo.y, rumbo.x) * .13f;
        linea.SetPosition(0, punto - rumbo * .20f - normal);
        linea.SetPosition(1, punto);
        linea.SetPosition(2, punto - rumbo * .20f + normal);
        linea.enabled = true;
    }

    internal void Configurar(Vector2 origen, Vector2 destino, float apertura, float hueco, float segundos)
    {
        transform.SetPositionAndRotation(origen, Quaternion.identity);
        inicio = Time.time; duracion = Mathf.Max(.1f, segundos);
        visible = true;
        foreach (var trazo in trazos) trazo.linea.enabled = true;
        foreach (var flecha in flechas) flecha.enabled = false;
        Vector2 rumbo = (destino - origen).normalized;
        if (rumbo.sqrMagnitude < .1f) rumbo = Vector2.right;
        float distancia = Vector2.Distance(origen, destino);
        int cantidad = apertura > 0 ? 5 : 1, marca = 0;
        for (int i = 0; i < cantidad; i++)
        {
            float angulo = cantidad > 1 ? Mathf.Lerp(-apertura, apertura, i / (float)(cantidad - 1)) : 0;
            if (hueco > 0 && Mathf.Abs(angulo) < hueco) continue;
            Vector2 direccion = Quaternion.Euler(0, 0, angulo) * rumbo;
            int pasos = cantidad > 1 ? 2 : 3;
            for (int j = 0; j < pasos; j++)
                Flecha(flechas[marca++], direccion * Mathf.Min(distancia * (.3f + j * .18f), 1.1f + j * .8f), direccion);
        }
        // El marco queda vertical, independiente de la inclinación del disparo.
        for (int i = 0; i < objetivo.Count; i++)
        {
            Esquina(objetivo[i], destino - origen, .48f, .62f, .18f, i);
            objetivo[i].enabled = hueco <= 0;
        }
        ActualizarCarga();
    }

    private void ActualizarCarga()
    {
        float progreso = Mathf.Clamp01((Time.time - inicio) / duracion);
        for (int i = 0; i < carga.positionCount; i++)
        {
            float a = (90 - Mathf.Lerp(0, Mathf.Max(.02f, progreso) * 360, i / (float)(carga.positionCount - 1))) * Mathf.Deg2Rad;
            carga.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * .34f);
        }
        foreach (var trazo in trazos)
        {
            Color color = trazo.linea == carga ? Color.Lerp(EstiloTorneo.Oro, EstiloTorneo.Coral, progreso) : trazo.color;
            trazo.linea.startColor = trazo.linea.endColor = color;
            trazo.sombra.enabled = trazo.linea.enabled;
            if (!trazo.linea.enabled) continue;
            for (int i = 0; i < trazo.linea.positionCount; i++) trazo.sombra.SetPosition(i, trazo.linea.GetPosition(i));
        }
    }

    internal void Curva(Vector2 velocidad, float gravedad, float vuelo)
    {
        foreach (var flecha in flechas) flecha.enabled = false;
        for (int i = 0; i < 3; i++)
        {
            float t = vuelo * (.18f + i * .22f);
            Vector2 punto = velocidad * t + Vector2.down * (.5f * gravedad * t * t);
            Flecha(flechas[i], punto, (velocidad + Vector2.down * (gravedad * t)).normalized);
        }
        ActualizarCarga();
    }

    private void Update()
    {
        if (!visible) return;
        if (propietario == null || !propietario.enabled || Time.time >= inicio + duracion) { Ocultar(); return; }
        ActualizarCarga();
    }

    internal void Ocultar()
    {
        visible = false;
        foreach (var trazo in trazos) { trazo.linea.enabled = false; trazo.sombra.enabled = false; }
    }
}
