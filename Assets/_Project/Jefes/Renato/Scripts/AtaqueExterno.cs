using System.Collections;
using UnityEngine;

public class AtaqueExterno : BossAttack
{
    public enum PatronExterno { Lateral, Diagonal }

    [SerializeField] private PatronExterno patron;
    [SerializeField] private float tiempoAviso = 0.8f;
    [SerializeField] private int cantidad = 2;
    [SerializeField] private float intervalo = 0.4f;
    [SerializeField] private float recuperacion = 0.3f;
    [SerializeField] private float alturaDiagonal = 3.5f;
    [SerializeField] private float limiteHorizontal = 8.1f;
    [SerializeField] private float alturaMinima = -2.8f;
    [SerializeField] private float margenCamara = 0.7f;
    [Header("Renato participa en el arco")]
    [SerializeField, Min(.1f)] private float preparacionTraslado = .25f;
    [SerializeField, Min(4f)] private float velocidadTraslado = 22f;
    [SerializeField, Min(.2f)] private float avisoLanzamiento = .35f;
    [Header("Ráfaga después de cada traslado")]
    [SerializeField, Min(1)] private int mocosPorLlegada = 3;
    [SerializeField, Min(.22f)] private float intervaloRafaga = .3f;
    [SerializeField, Range(0f, 24f)] private float abanicoSegundaFase = 14f;
    [SerializeField, Min(.3f)] private float descansoPorLlegada = .45f;
    private SeguirCamaraX movimiento;
    private int laterales;
    private GameObject aviso;
    private Material materialAviso;
    private DirectorOleadas director;

    public override IEnumerator Ejecutar(Transform objetivo)
    {
        if (objetivo == null || balaPrefab == null) yield break;
        movimiento = Presentacion != null ? Presentacion.GetComponent<SeguirCamaraX>() : null;
        if (movimiento != null && movimiento.MovimientoEscenico)
        {
            for (int i = 0; i < Mathf.Max(1, cantidad); i++)
            {
                if (objetivo == null) yield break;
                float alcance = patron == PatronExterno.Diagonal ? Random.Range(4.5f, 7f) : Random.Range(7f, 12f);
                Vector2 posicion = movimiento.DestinoDeLanzamiento(objetivo.position.x, alcance);
                // Evita quedarse en la misma esquina: cada moco tiene un traslado visible.
                if (Vector2.Distance(posicion, Presentacion.transform.position) < 1.5f)
                    posicion = movimiento.AcotarZonaArco(new Vector2(-posicion.x, posicion.y));
                Presentacion.Preparar(this);
                yield return new WaitForSeconds(preparacionTraslado);
                yield return movimiento.TrasladoRapido(posicion, velocidadTraslado);
                if (objetivo == null) yield break;
                yield return Presentacion.GirarHacia(objetivo.position.x);
                Presentacion.Preparar(this);
                // Dirección fijada durante la advertencia, nunca persigue a Mateo en el último instante.
                Vector2 blanco = objetivo.position;
                yield return new WaitForSeconds(avisoLanzamiento);
                bool avanzada = GetComponentInParent<SegundaFaseRenato>()?.CombateTransformado == true;
                for (int tiro = 0; tiro < Mathf.Max(1, mocosPorLlegada); tiro++)
                {
                    if (objetivo == null) yield break;
                    Presentacion.IniciarAtaque(this);
                    yield return Presentacion.EsperarSalida("DisparoExterno", .12f, null);
                    Presentacion.SincronizarPuntoDisparo();
                    Vector2 nariz = OrigenDisparo;
                    Vector2 rumbo = (blanco - nariz).normalized;
                    if (avanzada)
                    {
                        float angulo = mocosPorLlegada > 1 ? Mathf.Lerp(-abanicoSegundaFase * .5f, abanicoSegundaFase * .5f, tiro / (float)(mocosPorLlegada - 1)) : 0f;
                        rumbo = Quaternion.Euler(0, 0, angulo) * rumbo;
                    }
                    DispararDesde(nariz, rumbo);
                    Presentacion.GetComponent<VisualTrasladoRenato>()?.Lanzar(nariz, rumbo);
                    if (tiro + 1 < mocosPorLlegada) yield return new WaitForSeconds(Mathf.Max(.1f, intervaloRafaga - .12f));
                }
                Presentacion.Recuperar();
                yield return new WaitForSeconds(descansoPorLlegada);
                if (i < cantidad - 1) yield return new WaitForSeconds(Mathf.Max(.1f, intervalo));
            }
            if (recuperacion > 0f) yield return new WaitForSeconds(recuperacion);
            yield break;
        }

        // Se fija el objetivo antes de la preparacion: el jugador puede esquivar la trayectoria.
        Vector2 destino = objetivo.position;
        Vector2 origen = CalcularOrigen(destino);
        PlayerMovement jugador = objetivo.GetComponent<PlayerMovement>();
        bool lateral = patron == PatronExterno.Lateral && jugador != null;
        bool alta = lateral && laterales++ % 2 == 0;
        if (lateral)
        {
            float piso = FranjaEsquiva.Piso(objetivo);
            origen.y = destino.y = alta ? FranjaEsquiva.AlturaAlta(piso, jugador) : piso + .3f;
        }
        Vector2 direccion = (destino - origen).normalized;
        if (direccion.sqrMagnitude < 0.001f) yield break;

        MostrarAviso(origen, direccion, alta ? "AGÁCHATE · Disparo alto" : lateral ? "SALTA · Disparo bajo" : "MUÉVETE · Disparo diagonal");
        yield return new WaitForSeconds(Mathf.Max(.75f, tiempoAviso));
        RetirarAviso();

        for (int i = 0; i < Mathf.Max(1, cantidad); i++)
        {
            Bullet bala = DispararDesde(origen, direccion);
            if (lateral && bala != null) FranjaEsquiva.AjustarProyectil(bala, alta ? FranjaEsquiva.RadioAlto(jugador) : .22f);
            if (i < cantidad - 1) yield return new WaitForSeconds(Mathf.Max(0f, intervalo));
        }

        if (recuperacion > 0f) yield return new WaitForSeconds(recuperacion);
    }

    private void MostrarAviso(Vector2 origen, Vector2 direccion, string texto)
    {
        RetirarAviso();
        aviso = new GameObject("Trayectoria externa de Renato");
        aviso.transform.SetParent(transform, false);
        var linea = aviso.AddComponent<LineRenderer>();
        if (materialAviso == null) materialAviso = new Material(Shader.Find("Sprites/Default"));
        linea.sharedMaterial = materialAviso;
        linea.positionCount = 2;
        linea.SetPosition(0, origen);
        linea.SetPosition(1, origen + direccion * limiteHorizontal * 2f);
        linea.widthMultiplier = .045f;
        linea.sortingOrder = 22;
        linea.startColor = linea.endColor = new Color(1f, .72f, .25f, .38f);
        director = FindFirstObjectByType<DirectorOleadas>();
        if (director != null) director.MostrarAvisoEsquiva(texto);
    }

    private void RetirarAviso()
    {
        if (aviso != null) { aviso.SetActive(false); Destroy(aviso); }
    }

    public override void Cancelar()
    {
        movimiento?.CancelarTrasladoRapido();
        RetirarAviso();
        if (director != null) director.RestaurarObjetivoJefe();
    }

    private void OnDestroy()
    {
        if (materialAviso != null) Destroy(materialAviso);
    }

    private Vector2 CalcularOrigen(Vector2 destino)
    {
        float izquierda = -limiteHorizontal;
        float derecha = limiteHorizontal;
        float abajo = alturaMinima;
        float arriba = destino.y + alturaDiagonal;

        Camera camara = Camera.main;
        if (camara != null && camara.orthographic)
        {
            float profundidad = Mathf.Abs(camara.transform.position.z - transform.position.z);
            Vector3 esquinaInferior = camara.ViewportToWorldPoint(new Vector3(0f, 0f, profundidad));
            Vector3 esquinaSuperior = camara.ViewportToWorldPoint(new Vector3(1f, 1f, profundidad));
            izquierda = Mathf.Max(izquierda, esquinaInferior.x + margenCamara);
            derecha = Mathf.Min(derecha, esquinaSuperior.x - margenCamara);
            abajo = Mathf.Max(abajo, esquinaInferior.y + margenCamara);
            arriba = esquinaSuperior.y - margenCamara;
        }

        if (derecha <= izquierda)
        {
            izquierda = -limiteHorizontal;
            derecha = limiteHorizontal;
        }
        if (arriba < abajo) arriba = abajo;

        bool desdeIzquierda = Random.value < 0.5f;
        float x = desdeIzquierda ? izquierda : derecha;
        float otroX = desdeIzquierda ? derecha : izquierda;
        if (Mathf.Abs(x - destino.x) < 2.5f && Mathf.Abs(otroX - destino.x) > Mathf.Abs(x - destino.x))
            x = otroX;

        float y = patron == PatronExterno.Diagonal
            ? Mathf.Clamp(destino.y + alturaDiagonal, abajo, arriba)
            : Mathf.Clamp(destino.y, abajo, arriba);

        return new Vector2(x, y);
    }

}
