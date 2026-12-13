using UnityEngine;

// Un sistema de partículas y un pool fijo para toda la pelea; ninguna hitbox visual.
[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
public sealed class VisualCombatePadrePasta : MonoBehaviour
{
    private sealed class Eco
    {
        internal SpriteRenderer imagen;
        internal Vector3 escala;
        internal Color color;
        internal float inicio, duracion;
    }
    private readonly Eco[] ecos = new Eco[24];
    private ParticleSystem particulas;
    private SpriteRenderer original, presentacion;
    private PadrePasta jefe;
    private PlayerParry parry;
    private bool ocultabaOriginal;
    private float retroceso, disparoHasta, cargaHasta, proximaCarga;
    private Vector2 empuje;
    private int cantidadImpacto;

    internal bool Disponible => jefe != null && jefe.isActiveAndEnabled && isActiveAndEnabled;
    internal SpriteRenderer CuerpoVisual => presentacion;

    internal void Configurar(PadrePasta padre, SpriteRenderer cuerpo, Material material,
        PlayerParry bloqueo, float desplazamiento, int cantidad)
    {
        jefe = padre;
        original = cuerpo;
        retroceso = desplazamiento;
        cantidadImpacto = cantidad;
        parry = bloqueo;
        if (parry != null) parry.BloqueoConfirmado += AlBloquear;
        ocultabaOriginal = original.forceRenderingOff;
        original.forceRenderingOff = true;
        presentacion = new GameObject("Pose animada sin colisiones").AddComponent<SpriteRenderer>();
        presentacion.transform.SetParent(transform, false);
        presentacion.sharedMaterial = original.sharedMaterial;
        presentacion.sortingLayerID = original.sortingLayerID;
        presentacion.sortingOrder = original.sortingOrder;
        particulas = new GameObject("Fragmentos de energía").AddComponent<ParticleSystem>();
        particulas.transform.SetParent(transform, false);
        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particulas.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 128;
        main.startSize = .045f;
        var emision = particulas.emission; emision.enabled = false;
        var forma = particulas.shape; forma.enabled = false;
        var vidaColor = particulas.colorOverLifetime;
        vidaColor.enabled = true;
        var gradiente = new Gradient();
        gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        vidaColor.color = gradiente;
        var renderer = particulas.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = 24;
        for (int i = 0; i < ecos.Length; i++)
        {
            var imagen = new GameObject("Destello reutilizable").AddComponent<SpriteRenderer>();
            imagen.transform.SetParent(transform, false);
            imagen.sharedMaterial = material;
            imagen.sortingOrder = 23;
            imagen.enabled = false;
            ecos[i] = new Eco { imagen = imagen };
        }
        particulas.Play();
        LateUpdate();
    }

    internal void Cargar(Vector2 origen, float progreso)
    {
        cargaHasta = Time.time + .05f;
        if (Time.time < proximaCarga) return;
        proximaCarga = Time.time + .045f;
        Vector2 radio = Random.insideUnitCircle.normalized * Mathf.Lerp(.48f, .23f, progreso);
        Emitir(origen + radio, -radio / .18f, new Color(.45f, .9f, 1f), .18f, .035f);
        if (progreso > .86f)
            EcoVisual(FeedbackCombate.Punto, origen, new Vector3(.22f, .035f, 1f), 45f, Color.white, .07f);
    }

    internal void Disparo(Vector2 origen, Vector2 direccion, Color color, bool moverCuerpo = true)
    {
        if (moverCuerpo)
        {
            empuje = -direccion.normalized;
            disparoHasta = Time.time + .14f;
        }
        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
        EcoVisual(FeedbackCombate.Punto, origen, new Vector3(.5f, .055f, 1f), angulo, Color.white, .09f);
        EcoVisual(FeedbackCombate.Punto, origen, new Vector3(.24f, .035f, 1f), angulo + 90f, color, .13f);
        for (int i = 0; i < 5; i++)
            Emitir(origen, direccion * Random.Range(.8f, 2f) + Random.insideUnitCircle, color, .2f, .045f);
    }

    internal void Fragmento(Vector2 posicion, Vector2 direccion, Color color)
    {
        if (Disponible) Emitir(posicion, -direccion.normalized * .35f + Random.insideUnitCircle * .3f, color, .2f, .035f);
    }

    internal void Impacto(Vector2 posicion, Color color)
    {
        if (!Disponible) return;
        for (int i = 0; i < cantidadImpacto; i++)
            Emitir(posicion, Random.insideUnitCircle.normalized * Random.Range(.8f, 2.5f), color, .24f, .055f);
        EcoVisual(FeedbackCombate.Punto, posicion, new Vector3(.42f, .045f, 1f), 30f, Color.white, .1f);
        EcoVisual(FeedbackCombate.Punto, posicion, new Vector3(.32f, .045f, 1f), -60f, color, .16f);
    }

    internal void Desvanecer(Sprite sprite, Vector2 posicion, Vector3 escala, Quaternion rotacion, Color color)
    {
        if (Disponible) EcoVisual(sprite, posicion, escala, rotacion.eulerAngles.z, color, .18f);
    }

    private void AlBloquear(Vector2 posicion, bool perfecto)
    {
        // Mateo ya produce su animación. Este acento dorado marca el contacto con las notas del jefe.
        if (!perfecto || !Disponible) return;
        for (int i = 0; i < 6; i++)
            Emitir(posicion, Quaternion.Euler(0, 0, i * 60f) * Vector2.right * 2.2f,
                new Color(1f, .82f, .25f), .22f, .04f);
    }

    private void Emitir(Vector2 posicion, Vector2 velocidad, Color color, float duracion, float tamano)
    {
        if (particulas == null) return;
        particulas.Emit(new ParticleSystem.EmitParams { position = posicion, velocity = velocidad,
            startColor = color, startLifetime = duracion, startSize = tamano,
            rotation = Random.Range(0f, 180f) }, 1);
    }

    private void EcoVisual(Sprite sprite, Vector2 posicion, Vector3 escala, float angulo, Color color, float duracion)
    {
        foreach (Eco eco in ecos)
        {
            if (eco == null || eco.imagen.enabled) continue;
            eco.imagen.sprite = sprite;
            eco.imagen.transform.SetPositionAndRotation(posicion, Quaternion.Euler(0f, 0f, angulo));
            eco.imagen.transform.localScale = eco.escala = escala;
            eco.imagen.color = eco.color = color;
            eco.inicio = Time.time;
            eco.duracion = duracion;
            eco.imagen.enabled = true;
            return;
        }
    }

    private void LateUpdate()
    {
        if (presentacion == null) return;
        presentacion.sprite = original.sprite;
        presentacion.color = original.color;
        presentacion.flipX = original.flipX;
        presentacion.flipY = original.flipY;
        float golpe = Mathf.Clamp01((disparoHasta - Time.time) / .14f);
        presentacion.transform.localPosition = (Vector3)empuje * (retroceso * Mathf.Sin(golpe * Mathf.PI));
        float preparacion = Time.time < cargaHasta ? Mathf.Sin(Time.time * 18f) * .6f : 0f;
        presentacion.transform.localRotation = Quaternion.Euler(0, 0, preparacion + golpe * -1.5f);
        foreach (Eco eco in ecos)
        {
            if (eco == null || !eco.imagen.enabled) continue;
            float avance = Mathf.Clamp01((Time.time - eco.inicio) / eco.duracion);
            Color color = eco.color; color.a *= 1f - avance;
            eco.imagen.color = color;
            eco.imagen.transform.localScale = eco.escala * (1f + avance * .25f);
            if (avance >= 1f) eco.imagen.enabled = false;
        }
    }

    private void OnDisable()
    {
        if (parry != null) parry.BloqueoConfirmado -= AlBloquear;
        if (original != null) original.forceRenderingOff = ocultabaOriginal;
        if (particulas != null) particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
