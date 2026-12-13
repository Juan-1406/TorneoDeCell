using UnityEngine;

[DisallowMultipleComponent]
public sealed class AnimacionAccionesMateo : MonoBehaviour
{
    private Animator animador;
    private SpriteRenderer dibujo, original;
    private PlayerMovement movimiento;
    private Rigidbody2D cuerpo;
    private string estado;
    private float defensaHasta, dobleHasta, posturaDesde = float.NegativeInfinity, dobleVisto = float.NegativeInfinity;
    private string defensa;
    private bool agachadoAnterior;
    private bool dashAnterior;
    private float salidaDashHasta;
    private ParticleSystem fragmentosImpulso;
    private TrailRenderer estelaImpulso;
    private Material materialImpulso;
    private float impulsoHasta;
    private Color tinteJugador = Color.white;
    public string EstadoActual => estado;

    internal void AplicarTinte(Color tinte)
    {
        tinteJugador = tinte;
        if (dibujo != null) dibujo.color = tinte;
    }
    public SpriteRenderer Imagen => dibujo;
    internal void AplicarMaterial(Material material)
    {
        if (dibujo != null) dibujo.sharedMaterial = material;
    }
    public bool Activa => dibujo != null && dibujo.enabled;

    internal void RestaurarTrasDerrota()
    {
        estado = null;
        defensaHasta = dobleHasta = salidaDashHasta = impulsoHasta = 0f;
        dashAnterior = agachadoAnterior = false;
        if (dibujo != null) dibujo.enabled = false;
    }

    private void Awake()
    {
        original = GetComponent<SpriteRenderer>();
        movimiento = GetComponent<PlayerMovement>();
        cuerpo = GetComponent<Rigidbody2D>();
        var recursos = RecursosAnimacionesCombate.Cargar();
        if (recursos == null || recursos.mateo == null) return;
        var objeto = new GameObject("Acciones de Mateo por fotogramas", typeof(SpriteRenderer), typeof(Animator));
        objeto.transform.SetParent(transform, false);
        dibujo = objeto.GetComponent<SpriteRenderer>();
        dibujo.sharedMaterial = original.sharedMaterial;
        dibujo.sortingLayerID = original.sortingLayerID;
        dibujo.sortingOrder = original.sortingOrder;
        dibujo.color = tinteJugador;
        dibujo.enabled = false;
        animador = objeto.GetComponent<Animator>();
        animador.runtimeAnimatorController = recursos.mateo;
        animador.applyRootMotion = false;
        animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        materialImpulso = new Material(Shader.Find("Sprites/Default"));
        var impulso = new GameObject("Impulso del segundo salto");
        impulso.transform.SetParent(transform, false);
        fragmentosImpulso = impulso.AddComponent<ParticleSystem>();
        fragmentosImpulso.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var principal = fragmentosImpulso.main;
        principal.loop = false;
        principal.playOnAwake = false;
        principal.maxParticles = 24;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        var emision = fragmentosImpulso.emission; emision.enabled = false;
        var forma = fragmentosImpulso.shape; forma.enabled = false;
        var renderer = fragmentosImpulso.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = materialImpulso;
        renderer.sortingLayerID = original.sortingLayerID;
        renderer.sortingOrder = original.sortingOrder + 1;
        estelaImpulso = new GameObject("Estela del segundo salto").AddComponent<TrailRenderer>();
        estelaImpulso.transform.SetParent(transform, false);
        estelaImpulso.sharedMaterial = materialImpulso;
        estelaImpulso.sortingLayerID = original.sortingLayerID;
        estelaImpulso.sortingOrder = original.sortingOrder - 1;
        estelaImpulso.time = .1f;
        estelaImpulso.minVertexDistance = .035f;
        estelaImpulso.startWidth = .09f;
        estelaImpulso.endWidth = 0f;
        estelaImpulso.startColor = new Color(.25f, .8f, 1f, .5f);
        estelaImpulso.endColor = Color.clear;
        estelaImpulso.emitting = false;
    }

    internal void Intentar(float duracion)
    {
        defensa = "ParryIntento";
        defensaHasta = Time.time + duracion;
        Reproducir(defensa, duracion, true);
    }

    internal void Confirmar(bool perfecto)
    {
        defensa = perfecto ? "ParryPerfecto" : "ParryNormal";
        float duracion = perfecto ? .38f : .28f;
        defensaHasta = Time.time + duracion;
        Reproducir(defensa, duracion, true);
    }
    internal void CancelarDefensa()
    {
        defensaHasta = 0f;
        if (estado != null && estado.StartsWith("Parry"))
        {
            estado = null;
            if (dibujo != null) dibujo.enabled = false;
            original.forceRenderingOff = false;
        }
    }

    internal bool Actualizar(float lado)
    {
        if (animador == null) return false;
        if (movimiento.InstanteDobleSalto != dobleVisto)
        {
            dobleVisto = movimiento.InstanteDobleSalto;
            if (!float.IsNegativeInfinity(dobleVisto))
            {
                dobleHasta = Time.time + .38f;
                impulsoHasta = Time.time + .24f;
                Vector2 pies = new Vector2(cuerpo.position.x, GetComponent<Collider2D>().bounds.min.y + .08f);
                fragmentosImpulso.Play();
                for (int i = 0; i < 8; i++)
                    fragmentosImpulso.Emit(new ParticleSystem.EmitParams { position = pies,
                        velocity = new Vector2((i - 3.5f) * .12f, -1f - (i % 3) * .3f),
                        startColor = new Color(.25f, .75f, 1f), startSize = .035f + (i % 2) * .02f,
                        startLifetime = .24f + (i % 2) * .04f }, 1);
                estelaImpulso.transform.position = pies;
                estelaImpulso.Clear();
            }
        }
        estelaImpulso.transform.position = new Vector3(cuerpo.position.x, GetComponent<Collider2D>().bounds.min.y + .08f);
        estelaImpulso.emitting = Time.time < impulsoHasta;
        if (agachadoAnterior != movimiento.Agachado)
        {
            agachadoAnterior = movimiento.Agachado;
            posturaDesde = Time.time;
        }
        string siguiente = null;
        if (movimiento.HaciendoDash) dobleHasta = 0f;
        if (dashAnterior && !movimiento.HaciendoDash) salidaDashHasta = Time.time + .08f;
        dashAnterior = movimiento.HaciendoDash;
        if (Time.time < defensaHasta) siguiente = defensa;
        else if (movimiento.HaciendoDash) siguiente = movimiento.SentidoDash * lado >= 0f ? "DashFrontal" : "DashRetroceso";
        else if (Time.time < dobleHasta && !movimiento.EnSueloVisual) siguiente = "DobleSalto";
        else if (Time.time < salidaDashHasta && movimiento.EnSueloVisual) siguiente = "DashSalida";
        else if (movimiento.Agachado)
            siguiente = Time.time - posturaDesde < .15f ? "Agacharse" :
                Mathf.Abs(movimiento.VelocidadVisual.x) > .1f ? "CaminarAgachado" : "AgachadoReposo";
        else if (Time.time - posturaDesde < .12f && movimiento.EnSueloVisual) siguiente = "Levantarse";
        if (siguiente == null && movimiento.EnSueloVisual && movimiento.VelocidadVisual.x * lado < -.1f)
            siguiente = "CaminarAtras";
        if (siguiente == null)
        {
            dibujo.enabled = false;
            estado = null;
            return false;
        }
        if (siguiente != estado)
            Reproducir(siguiente, siguiente.StartsWith("Dash") ? (siguiente == "DashSalida" ? .08f : movimiento.DuracionDash) : siguiente == "Agacharse" ? .15f : siguiente == "Levantarse" ? .12f : 0f);
        dibujo.enabled = original.enabled;
        dibujo.color = original.color;
        dibujo.flipX = lado < 0f;
        original.sprite = dibujo.sprite;
        return true;
    }

    private void Reproducir(string nombre, float duracion, bool reiniciar = false)
    {
        if (animador == null || (!reiniciar && estado == nombre)) return;
        estado = nombre;
        float natural = .4f;
        foreach (var clip in animador.runtimeAnimatorController.animationClips)
            if (clip.name == nombre) { natural = clip.length; break; }
        animador.speed = duracion > 0f ? natural / duracion : 1f;
        animador.Play(nombre, 0, 0f);
        animador.Update(0f);
        dibujo.enabled = original.enabled;
    }

    internal Vector3 PuntaCanon(float lado)
    {
        Bounds b = dibujo.sprite.bounds;
        // Pivotes de pie y PPU comunes. El cañón ocupa el extremo derecho de estas poses.
        float y = movimiento.Agachado ? b.min.y + b.size.y * .46f : b.min.y + b.size.y * .51f;
        return dibujo.transform.TransformPoint(new Vector3((b.max.x - .04f) * lado, y, 0f));
    }

    private void OnDisable()
    {
        defensaHasta = dobleHasta = 0f;
        salidaDashHasta = 0f;
        dashAnterior = false;
        estado = null;
        if (dibujo != null) dibujo.enabled = false;
        if (original != null) original.forceRenderingOff = false;
        if (fragmentosImpulso != null) fragmentosImpulso.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (estelaImpulso != null) { estelaImpulso.emitting = false; estelaImpulso.Clear(); }
    }
    private void OnDestroy() { if (materialImpulso != null) Destroy(materialImpulso); }
}
