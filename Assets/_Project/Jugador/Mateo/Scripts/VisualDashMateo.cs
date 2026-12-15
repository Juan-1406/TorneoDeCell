using UnityEngine;

// Solo representación: no modifica el cuerpo, sus colisiones ni la velocidad.
[DisallowMultipleComponent, DefaultExecutionOrder(40)]
public sealed class VisualDashMateo : MonoBehaviour
{
    [SerializeField, Range(.08f, .3f)] private float duracionResiduo = .14f;
    [SerializeField, Range(.015f, .06f)] private float intervaloResiduo = .03f;
    [SerializeField, Range(.1f, .5f)] private float opacidadResiduo = .26f;
    // These runtime children already exist after a script reload. Readonly managed
    // arrays were reset to null entries because Awake is not run again then.
    [SerializeField, HideInInspector] private SpriteRenderer[] residuos = new SpriteRenderer[6];
    [SerializeField, HideInInspector] private Vector3[] posiciones = new Vector3[6];
    [SerializeField, HideInInspector] private float[] nacimientos = new float[6];
    private PlayerMovement movimiento;
    private AnimacionAccionesMateo acciones;
    private SpriteRenderer original;
    private TrailRenderer estela;
    private ParticleSystem fragmentos;
    private Material material;
    private bool anterior;
    private float proximo;
    private int indice;

    internal void AplicarMaterial(Material aspecto)
    {
        foreach (var residuo in residuos)
            if (residuo != null) residuo.sharedMaterial = aspecto;
    }

    private void Awake()
    {
        movimiento = GetComponent<PlayerMovement>();
        acciones = GetComponent<AnimacionAccionesMateo>();
        original = GetComponent<SpriteRenderer>();
        material = new Material(Shader.Find("Sprites/Default"));
        for (int i = 0; i < residuos.Length; i++)
        {
            residuos[i] = new GameObject("Residuo dash " + i).AddComponent<SpriteRenderer>();
            residuos[i].transform.SetParent(transform, false);
            residuos[i].sharedMaterial = original.sharedMaterial;
            residuos[i].sortingLayerID = original.sortingLayerID;
            residuos[i].sortingOrder = original.sortingOrder - 2;
            residuos[i].enabled = false;
            nacimientos[i] = float.NegativeInfinity;
        }
        estela = new GameObject("Estela azul dash").AddComponent<TrailRenderer>();
        estela.transform.SetParent(transform, false);
        estela.sharedMaterial = material;
        estela.sortingLayerID = original.sortingLayerID;
        estela.sortingOrder = original.sortingOrder - 1;
        estela.time = .12f;
        estela.minVertexDistance = .04f;
        estela.startWidth = .13f;
        estela.endWidth = 0f;
        estela.startColor = new Color(.15f, .7f, 1f, .55f);
        estela.endColor = Color.clear;
        estela.emitting = false;
        fragmentos = new GameObject("Fragmentos dash").AddComponent<ParticleSystem>();
        fragmentos.transform.SetParent(transform, false);
        fragmentos.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = fragmentos.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 32;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emision = fragmentos.emission; emision.enabled = false;
        var forma = fragmentos.shape; forma.enabled = false;
        var fade = fragmentos.colorOverLifetime; fade.enabled = true;
        var gradiente = new Gradient();
        gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(.1f, .65f, 1f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradiente;
        var renderer = fragmentos.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = original.sortingLayerID;
        renderer.sortingOrder = original.sortingOrder + 1;
    }

    private void LateUpdate()
    {
        bool activo = movimiento.HaciendoDash;
        if (activo != anterior)
        {
            if (activo) { estela.Clear(); proximo = Time.time; }
            Emitir(activo);
        }
        estela.transform.position = transform.position + Vector3.up * -.12f;
        estela.emitting = activo;
        if (activo && Time.time >= proximo)
        {
            var fuente = acciones != null && acciones.Activa ? acciones.Imagen : original;
            var residuo = residuos[indice];
            residuo.sprite = fuente.sprite;
            residuo.flipX = fuente.flipX;
            residuo.transform.rotation = fuente.transform.rotation;
            posiciones[indice] = fuente.transform.position;
            nacimientos[indice] = Time.time;
            indice = (indice + 1) % residuos.Length;
            proximo = Time.time + intervaloResiduo;
        }
        for (int i = 0; i < residuos.Length; i++)
        {
            float edad = (Time.time - nacimientos[i]) / duracionResiduo;
            residuos[i].enabled = edad < 1f;
            if (!residuos[i].enabled) continue;
            // Anclados al mundo aunque el objeto propietario se desplace.
            residuos[i].transform.position = posiciones[i];
            residuos[i].color = movimiento.IndiceJugador == 1
                ? new Color(1f, .75f, .75f, opacidadResiduo * (1f - edad))
                : new Color(.35f, .75f, 1f, opacidadResiduo * (1f - edad));
        }
        anterior = activo;
    }

    private void Emitir(bool inicio)
    {
        fragmentos.Play();
        for (int i = 0; i < 8; i++)
            fragmentos.Emit(new ParticleSystem.EmitParams {
                position = transform.position + new Vector3(0f, -.5f + (i % 4) * .25f),
                velocity = new Vector2(-movimiento.SentidoDash * (inicio ? 1.8f : .8f), (i - 3.5f) * .35f),
                startSize = .025f + (i % 3) * .012f, startLifetime = .16f + (i % 3) * .03f,
                startColor = new Color(.3f, .85f, 1f) }, 1);
    }

    private void OnDisable()
    {
        anterior = false;
        for (int i = 0; i < residuos.Length; i++)
        {
            nacimientos[i] = float.NegativeInfinity;
            if (residuos[i] != null) residuos[i].enabled = false;
        }
        if (estela != null) { estela.emitting = false; estela.Clear(); }
        if (fragmentos != null) fragmentos.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void OnDestroy() { if (material != null) Destroy(material); }
}
