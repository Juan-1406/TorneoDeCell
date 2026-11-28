using UnityEngine;

[DisallowMultipleComponent]
public sealed class VisualTrasladoRenato : MonoBehaviour
{
    private readonly SpriteRenderer[] ecos = new SpriteRenderer[8];
    private readonly float[] nacimientos = new float[8];
    private readonly Vector3[] anclas = new Vector3[8];
    private readonly Quaternion[] rotaciones = new Quaternion[8];
    private Material material;
    private SpriteRenderer cuerpo;
    private TrailRenderer estela;
    private ParticleSystem particulas;
    private bool activo;
    private float siguiente;
    private int indice;
    private void Awake()
    {
        cuerpo = GetComponent<PresentacionRenato>().Cuerpo;
        material = new Material(Shader.Find("Sprites/Default"));
        var objeto = new GameObject("Estela rápida de Renato");
        objeto.transform.SetParent(transform, false);
        estela = objeto.AddComponent<TrailRenderer>();
        estela.sharedMaterial = material; estela.time = .16f;
        estela.startWidth = .2f; estela.endWidth = 0f; estela.minVertexDistance = .1f;
        estela.startColor = new Color(.45f, 1f, .5f, .28f); estela.endColor = Color.clear;
        estela.sortingOrder = cuerpo.sortingOrder - 1; estela.emitting = false;
        for (int i = 0; i < ecos.Length; i++)
        {
            ecos[i] = new GameObject("Imagen residual de Renato").AddComponent<SpriteRenderer>();
            ecos[i].transform.SetParent(transform, false);
            ecos[i].sharedMaterial = cuerpo.sharedMaterial;
            ecos[i].sortingLayerID = cuerpo.sortingLayerID;
            ecos[i].sortingOrder = cuerpo.sortingOrder - 1;
            ecos[i].enabled = false;
        }
        particulas = new GameObject("Salida nasal de mocos").AddComponent<ParticleSystem>();
        particulas.transform.SetParent(transform, false);
        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particulas.main;
        main.loop = true; main.playOnAwake = false; main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emision = particulas.emission; emision.enabled = false;
        var forma = particulas.shape; forma.enabled = false;
        var renderer = particulas.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material; renderer.sortingOrder = cuerpo.sortingOrder + 1;
        particulas.Play();
    }
    internal void Comenzar() { activo = true; siguiente = 0f; estela.Clear(); estela.emitting = true; }
    internal void Terminar() { activo = false; if (estela != null) estela.emitting = false; }
    internal void Lanzar(Vector2 origen, Vector2 direccion)
    {
        for (int i = 0; i < 5; i++) particulas.Emit(new ParticleSystem.EmitParams {
            position = origen, velocity = direccion * (1.2f + i * .2f) + Random.insideUnitCircle * .4f,
            startColor = new Color(.65f, 1f, .3f), startSize = .06f, startLifetime = .18f }, 1);
    }
    private void LateUpdate()
    {
        if (cuerpo == null) return;
        estela.transform.position = cuerpo.bounds.center;
        if (activo && Time.time >= siguiente && !SesionJuego.EnPausa)
        {
            siguiente = Time.time + .045f;
            var eco = ecos[indice];
            eco.sprite = cuerpo.sprite;
            eco.transform.SetPositionAndRotation(cuerpo.transform.position, cuerpo.transform.rotation);
            anclas[indice] = cuerpo.transform.position;
            rotaciones[indice] = cuerpo.transform.rotation;
            // Compensa el padre: conserva el tamaño real del sprite, sin deformación.
            eco.transform.localScale = new Vector3(cuerpo.transform.lossyScale.x / transform.lossyScale.x,
                cuerpo.transform.lossyScale.y / transform.lossyScale.y, 1f);
            eco.flipX = cuerpo.flipX; eco.enabled = true;
            nacimientos[indice] = Time.time;
            indice = (indice + 1) % ecos.Length;
        }
        for (int i = 0; i < ecos.Length; i++)
        {
            if (!ecos[i].enabled) continue;
            float t = (Time.time - nacimientos[i]) / .18f;
            ecos[i].transform.SetPositionAndRotation(anclas[i], rotaciones[i]);
            ecos[i].color = new Color(.55f, .9f, .65f, .23f * (1f - Mathf.Clamp01(t)));
            if (t >= 1f) ecos[i].enabled = false;
        }
    }
    private void OnDisable()
    {
        Terminar();
        if (estela != null) estela.Clear();
        foreach (var eco in ecos) if (eco != null) eco.enabled = false;
        if (particulas != null) particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void OnDestroy() { if (material != null) Destroy(material); }
}
