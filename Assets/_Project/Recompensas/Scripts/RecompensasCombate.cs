using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RecompensasCombate : MonoBehaviour
{
    [SerializeField] private Health jugador;
    [SerializeField] private Health jefe;
    [SerializeField] private Collider2D sueloArena;
    [SerializeField] private RecogibleCombate curacionPrefab;
    [SerializeField] private RecogibleCombate cadenciaPrefab;
    [SerializeField] private TMP_Text textoRecompensas;
    [SerializeField, Range(0f, 1f)] private float probabilidadParry = 0.35f;
    [SerializeField, Min(0f)] private float recargaPremioParry = 6f;
    [SerializeField, Min(1)] private int maximoObjetos = 3;
    private readonly HashSet<RecogibleCombate> objetos = new HashSet<RecogibleCombate>();
    private PlayerParry parry;
    private PlayerShooting disparo;
    private PlayerShooting disparoAdicional;
    private float siguientePremio;
    private Coroutine caducidadMensaje;
    private string mensaje;
    public bool Finalizado { get; private set; }
    public bool EnDescanso { get; set; }
    public int ObjetosActivos => objetos.Count;

    private void Awake()
    {
        if (jugador != null)
        {
            parry = jugador.GetComponent<PlayerParry>();
            disparo = jugador.GetComponent<PlayerShooting>();
        }
    }

    private void OnEnable()
    {
        if (disparo != null) disparo.CambioDuracionMejora += ActualizarIndicador;
        if (parry != null) parry.ParryPerfecto += AlParryPerfecto;
        if (jugador != null) jugador.OnMuerte += AlMorirJugador;
        if (jefe != null) jefe.OnMuerte += Terminar;
    }

    private void AlMorirJugador()
    {
        if (!jugador.MuerteTemporal && !ConfiguracionCooperativo.HayOtroJugadorVivo(jugador) &&
            !ConfiguracionCooperativo.HayOtroJugadorReapareciendo(jugador)) Terminar();
    }
    private void Update()
    {
        if (Finalizado || jugador == null || jugador.VidaActual > 0 || jugador.MuerteTemporal) return;
        var activo = ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
        if (activo == null || activo == jugador || activo.VidaActual <= 0) return;
        if (disparo != null) disparo.CambioDuracionMejora -= ActualizarIndicador;
        if (parry != null) parry.ParryPerfecto -= AlParryPerfecto;
        jugador.OnMuerte -= AlMorirJugador;
        jugador = activo; disparo = jugador.GetComponent<PlayerShooting>(); parry = jugador.GetComponent<PlayerParry>();
        if (disparoAdicional == disparo)
        {
            disparoAdicional.CambioDuracionMejora -= ActualizarIndicador;
            disparoAdicional = null;
        }
        jugador.OnMuerte += AlMorirJugador;
        if (disparo != null) disparo.CambioDuracionMejora += ActualizarIndicador;
        if (parry != null) parry.ParryPerfecto += AlParryPerfecto;
    }
    private void OnDisable()
    {
        if (disparo != null) disparo.CambioDuracionMejora -= ActualizarIndicador;
        if (parry != null) parry.ParryPerfecto -= AlParryPerfecto;
        if (jugador != null) jugador.OnMuerte -= AlMorirJugador;
        if (jefe != null) jefe.OnMuerte -= Terminar;
        if (disparoAdicional != null) disparoAdicional.CambioDuracionMejora -= ActualizarIndicador;
        Terminar();
    }

    public RecogibleCombate IntentarCrear(RecogibleCombate prefab, float probabilidad, Vector3 posicion)
    {
        if (Finalizado || jugador == null || jugador.VidaActual <= 0 || prefab == null) return null;
        objetos.RemoveWhere(item => item == null);
        int delTipo = 0;
        foreach (var item in objetos) if (item.Tipo == prefab.Tipo) delTipo++;
        int limiteTipo = prefab.Tipo == RecogibleCombate.TipoRecompensa.Curacion ? 2 : 1;
        if (objetos.Count >= Mathf.Max(1, maximoObjetos) || delTipo >= limiteTipo ||
            probabilidad <= 0f || Random.value >= Mathf.Clamp01(probabilidad)) return null;

        Vector3 origen = posicion;
        float izquierda = posicion.x - 2f, derecha = posicion.x + 2f;
        if (sueloArena != null)
        {
            Bounds b = sueloArena.bounds;
            izquierda = b.min.x + 1f; derecha = b.max.x - 1f;
            posicion.x = Mathf.Clamp(posicion.x, b.min.x + 1f, b.max.x - 1f);
            posicion.y = b.max.y + 0.65f;
        }
        posicion.z = 0f;
        var itemNuevo = Instantiate(prefab, posicion, Quaternion.identity, transform);
        itemNuevo.Configurar(jugador, this);
        itemNuevo.Lanzar(origen, posicion.y, izquierda, derecha);
        objetos.Add(itemNuevo);
        return itemNuevo;
    }

    private void AlParryPerfecto()
    {
        if (Finalizado || SesionJuego.EnPausa || Time.time < siguientePremio) return;
        siguientePremio = Time.time + Mathf.Max(0.1f, recargaPremioParry);
        MostrarMensaje("¡Devolución perfecta!");
        var prefab = jugador.VidaActual < jugador.VidaMaxima ? curacionPrefab : cadenciaPrefab;
        IntentarCrear(prefab, probabilidadParry, jugador.transform.position);
    }

    public void AlRecoger(RecogibleCombate item) => RegistrarRecogida(item, jugador);

    internal void RegistrarRecogida(RecogibleCombate item, Health recogedor)
    {
        objetos.Remove(item);
        var fuente = recogedor != null ? recogedor.GetComponent<PlayerShooting>() : null;
        if (fuente != null && fuente != disparo && fuente != disparoAdicional)
        {
            if (disparoAdicional != null) disparoAdicional.CambioDuracionMejora -= ActualizarIndicador;
            disparoAdicional = fuente; disparoAdicional.CambioDuracionMejora += ActualizarIndicador;
        }
        if (gameObject.scene.name == "Level1_Renato") FindFirstObjectByType<EfectosRenatoFinal>()?.Recoger();
        string nombre = ConfiguracionCooperativo.EsCooperativo && recogedor != null
            ? (recogedor.GetComponent<PlayerMovement>().IndiceJugador == 1 ? IdentidadJugadores.Cooperativo : IdentidadJugadores.Principal).ToUpperInvariant() + " · " : "";
        MostrarMensaje(nombre + (item.Tipo == RecogibleCombate.TipoRecompensa.Curacion
            ? "Vida recuperada" : "Disparo rápido activado"));
    }

    public void Retirar(RecogibleCombate item) => objetos.Remove(item);

    private void MostrarMensaje(string texto)
    {
        mensaje = texto;
        if (caducidadMensaje != null) StopCoroutine(caducidadMensaje);
        caducidadMensaje = StartCoroutine(BorrarMensaje());
        ActualizarIndicador();
    }

    private System.Collections.IEnumerator BorrarMensaje()
    {
        yield return new WaitForSeconds(2f);
        mensaje = "";
        caducidadMensaje = null;
        ActualizarIndicador();
    }

    private void ActualizarIndicador()
    {
        if (Finalizado || textoRecompensas == null) return;
        string buff = IndicadorMejora(disparo), adicional = IndicadorMejora(disparoAdicional);
        if (buff.Length > 0 && adicional.Length > 0)
            buff = $"Disparo rápido · {Nombre(disparo)} {Mathf.CeilToInt(disparo.SegundosMejora)} s / {Nombre(disparoAdicional)} {Mathf.CeilToInt(disparoAdicional.SegundosMejora)} s";
        else if (adicional.Length > 0) buff = adicional;
        HudCombate.MostrarIndicador(textoRecompensas, string.IsNullOrEmpty(mensaje) ? buff :
            mensaje + (buff.Length == 0 ? "" : "\n" + buff));
    }

    private string IndicadorMejora(PlayerShooting fuente)
    {
        int segundos = fuente != null ? Mathf.CeilToInt(fuente.SegundosMejora) : 0;
        if (segundos <= 0) return "";
        string nombre = ConfiguracionCooperativo.EsCooperativo ? Nombre(fuente) + " · " : "";
        return nombre + $"Disparo rápido · {segundos} s";
    }

    private static string Nombre(PlayerShooting fuente) => fuente.GetComponent<PlayerMovement>().IndiceJugador == 1
        ? IdentidadJugadores.Cooperativo : IdentidadJugadores.Principal;

    public void Terminar()
    {
        if (Finalizado) return;
        Finalizado = true;
        if (caducidadMensaje != null) StopCoroutine(caducidadMensaje);
        if (disparo != null) disparo.LimpiarMejora();
        if (disparoAdicional != null) disparoAdicional.LimpiarMejora();
        foreach (var item in new List<RecogibleCombate>(objetos))
            if (item != null) { item.gameObject.SetActive(false); Destroy(item.gameObject); }
        objetos.Clear();
        HudCombate.MostrarIndicador(textoRecompensas, "");
    }
}
