using UnityEngine;

[DisallowMultipleComponent]
public sealed class VisualParryMateo : MonoBehaviour
{
    public enum EstadoParry { Inactivo, Intento, Normal, Perfecto }
    public EstadoParry Estado { get; private set; }
    public bool Activo => Estado != EstadoParry.Inactivo;
    public bool Perfecto => Estado == EstadoParry.Perfecto;
    public SpriteRenderer Imagen => imagen;
    private Animator animador;
    private SpriteRenderer imagen;
    private ParticleSystem particulas;
    private Material material;
    private float fin;
    private Vector2 contacto;
    private PlayerMovement movimiento;

    private void Awake()
    {
        movimiento = GetComponent<PlayerMovement>();
        var recursos = RecursosAnimacionesCombate.Cargar();
        if (recursos == null || recursos.parry == null) return;
        var objeto = new GameObject("Parry azul verde dorado", typeof(SpriteRenderer), typeof(Animator));
        objeto.transform.SetParent(transform, false);
        imagen = objeto.GetComponent<SpriteRenderer>();
        imagen.sharedMaterial = GetComponent<SpriteRenderer>().sharedMaterial;
        imagen.sortingLayerID = GetComponent<SpriteRenderer>().sortingLayerID;
        imagen.sortingOrder = 40;
        imagen.enabled = false;
        animador = objeto.GetComponent<Animator>();
        animador.runtimeAnimatorController = recursos.parry;
        animador.applyRootMotion = false;
        animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        particulas = new GameObject("Fragmentos de parry confirmado").AddComponent<ParticleSystem>();
        particulas.transform.SetParent(transform, false);
        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particulas.main;
        main.loop = false; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;
        var emision = particulas.emission; emision.enabled = false;
        var forma = particulas.shape; forma.enabled = false;
        material = new Material(Shader.Find("Sprites/Default"));
        var renderer = particulas.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material; renderer.sortingOrder = 41;
    }

    internal void Intentar(float duracion) => Reproducir(EstadoParry.Intento, duracion);

    internal void Mostrar(Vector2 punto, bool esPerfecto)
    {
        contacto = punto;
        Reproducir(esPerfecto ? EstadoParry.Perfecto : EstadoParry.Normal, esPerfecto ? .38f : .28f);
        if (particulas == null) return;
        particulas.Play(true);
        Color color = esPerfecto ? new Color(1f, .82f, .2f) : new Color(.25f, 1f, .4f);
        int cantidad = esPerfecto ? 18 : 8;
        Vector2 centro = GetComponent<Collider2D>().bounds.center;
        if (Vector2.Distance(punto, centro) > 2f) punto = centro;
        for (int i = 0; i < cantidad; i++)
        {
            Vector2 direccion = Quaternion.Euler(0f, 0f, i * 360f / cantidad) * Vector2.right;
            particulas.Emit(new ParticleSystem.EmitParams { position = punto,
                velocity = direccion * (esPerfecto ? 3.5f : 2f), startColor = color,
                startLifetime = .22f + i % 3 * .035f, startSize = esPerfecto ? .065f : .045f }, 1);
        }
    }

    private void Reproducir(EstadoParry estado, float duracion)
    {
        Estado = estado;
        fin = Time.time + duracion;
        if (animador == null) return;
        string nombre = estado == EstadoParry.Intento ? "Intento" : estado == EstadoParry.Normal ? "Normal" : "Perfecto";
        float natural = .4f;
        foreach (var clip in animador.runtimeAnimatorController.animationClips)
            if (clip.name == nombre) { natural = clip.length; break; }
        animador.speed = natural / Mathf.Max(.01f, duracion);
        animador.Play(nombre, 0, 0f);
        animador.Update(0f);
        imagen.enabled = true;
        Posicionar();
    }

    private void Posicionar()
    {
        Vector2 centro = GetComponent<Collider2D>().bounds.center;
        float lado = movimiento != null ? movimiento.DireccionMirada : 1f;
        Vector2 origen = centro + Vector2.right * lado * .6f;
        if (Estado != EstadoParry.Intento && Vector2.Distance(contacto, centro) < 2f) origen = contacto;
        imagen.transform.position = origen;
        imagen.flipX = lado < 0f;
    }

    private void LateUpdate()
    {
        if (!Activo) return;
        if (Time.time >= fin) { Limpiar(); return; }
        if (imagen != null) Posicionar();
    }

    internal void Limpiar()
    {
        Estado = EstadoParry.Inactivo;
        if (imagen != null) imagen.enabled = false;
        if (particulas != null) particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void OnDisable() => Limpiar();
    private void OnDestroy() { if (material != null) Destroy(material); }
}
