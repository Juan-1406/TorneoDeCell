using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(20)]
public sealed class AnimacionVueloCellJunior : MonoBehaviour
{
    [SerializeField] private bool camisetaMorada;
    [SerializeField, Range(6f, 20f)] private float fotogramasPorSegundo = 12f;
    [SerializeField, Range(0f, .12f)] private float oscilacionCuerpo = .035f;
    private EnemigoMenor enemigo;
    private SpriteRenderer imagen;
    private Animator animador;
    private RuntimeAnimatorController anterior;
    private Vector3 posicionInicial, posicionOriginal, ultimaPosicion;
    private float fase;
    private bool retirado;
    private float transicionHasta;
    public bool UsaFotogramas => animador != null && !retirado;
    public string EstadoActual { get; private set; }

    private void Start()
    {
        enemigo = GetComponent<EnemigoMenor>();
        if (enemigo == null || enemigo.Tipo != EnemigoMenor.TipoAtaque.Volador) { enabled = false; return; }
        var presentacion = GetComponent<PresentacionEnemigoMenor>();
        imagen = presentacion.Imagen;
        animador = presentacion.Animador;
        var recursos = RecursosAnimacionesCombate.Cargar();
        if (recursos == null || recursos.cellRojo == null) { animador = null; return; }
        anterior = animador.runtimeAnimatorController;
        posicionOriginal = imagen.transform.localPosition;
        float centroAnterior = imagen.sprite != null ? imagen.sprite.bounds.center.y : .8f;
        posicionInicial = imagen.transform.localPosition + Vector3.up * centroAnterior;
        animador.runtimeAnimatorController = camisetaMorada ? recursos.cellMorado : recursos.cellRojo;
        animador.applyRootMotion = false;
        animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        ultimaPosicion = transform.position;
        fase = Mathf.Repeat(GetInstanceID() * .618f, Mathf.PI * 2f);
        Reproducir("Reposo");
    }

    private void Reproducir(string nombre)
    {
        if (EstadoActual == nombre) return;
        EstadoActual = nombre;
        animador.Play(nombre, 0, 0f);
        animador.Update(0f);
    }

    private void LateUpdate()
    {
        if (!UsaFotogramas || enemigo == null || !enemigo.isActiveAndEnabled) return;
        // La física avanza a pasos fijos. Una trama de render sin paso físico no significa reposo.
        float rapidez = enemigo.VelocidadVueloActual.magnitude;
        ultimaPosicion = transform.position;
        string nombre;
        switch (enemigo.EstadoActual)
        {
            case EnemigoMenor.EstadoEnemigo.Amago:
            case EnemigoMenor.EstadoEnemigo.PreparandoRafaga: nombre = camisetaMorada ? "PrepararProyectil" : "PrepararGolpe"; break;
            case EnemigoMenor.EstadoEnemigo.Carga:
            case EnemigoMenor.EstadoEnemigo.Disparando: nombre = camisetaMorada ? "Disparar" : "Golpear"; break;
            case EnemigoMenor.EstadoEnemigo.Recuperacion: nombre = "Recuperar"; break;
            default: nombre = rapidez > .5f ? "Desplazar" : "Reposo"; break;
        }
        if (nombre == "Reposo" || nombre == "Desplazar")
        {
            if (Time.time < transicionHasta) nombre = EstadoActual;
            else if (nombre == "Desplazar" && EstadoActual == "Reposo") { nombre = "IniciarVuelo"; transicionHasta = Time.time + .16f; }
            else if (nombre == "Reposo" && EstadoActual == "Desplazar") { nombre = "FinalizarVuelo"; transicionHasta = Time.time + .16f; }
        }
        else transicionHasta = 0f;
        Reproducir(nombre);
        animador.speed = fotogramasPorSegundo / 12f;
        fase += Time.deltaTime * fotogramasPorSegundo / 6f * Mathf.PI * 2f;
        imagen.transform.localPosition = posicionInicial + Vector3.up * Mathf.Sin(fase) * oscilacionCuerpo;
        imagen.forceRenderingOff = false;
    }

    internal void RestaurarSprite()
    {
        retirado = true;
        if (imagen != null) { imagen.forceRenderingOff = false; imagen.transform.localPosition = posicionOriginal; }
        if (animador != null && anterior != null) animador.runtimeAnimatorController = anterior;
    }
    private void OnDisable() => RestaurarSprite();
    private void OnEnable() => retirado = false;
}
