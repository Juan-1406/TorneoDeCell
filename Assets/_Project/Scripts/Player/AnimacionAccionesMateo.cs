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
    public string EstadoActual => estado;
    public SpriteRenderer Imagen => dibujo;
    public bool Activa => dibujo != null && dibujo.enabled;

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
        dibujo.enabled = false;
        animador = objeto.GetComponent<Animator>();
        animador.runtimeAnimatorController = recursos.mateo;
        animador.applyRootMotion = false;
        animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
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
            if (!float.IsNegativeInfinity(dobleVisto)) dobleHasta = Time.time + .38f;
        }
        if (agachadoAnterior != movimiento.Agachado)
        {
            agachadoAnterior = movimiento.Agachado;
            posturaDesde = Time.time;
        }
        string siguiente = null;
        if (Time.time < defensaHasta) siguiente = defensa;
        else if (Time.time < dobleHasta && !movimiento.EnSueloVisual) siguiente = "DobleSalto";
        else if (movimiento.Agachado)
            siguiente = Time.time - posturaDesde < .15f ? "Agacharse" :
                Mathf.Abs(cuerpo.linearVelocity.x) > .1f ? "CaminarAgachado" : "AgachadoReposo";
        else if (Time.time - posturaDesde < .12f && movimiento.EnSueloVisual) siguiente = "Levantarse";
        if (siguiente == null)
        {
            dibujo.enabled = false;
            estado = null;
            return false;
        }
        if (siguiente != estado)
            Reproducir(siguiente, siguiente == "Agacharse" ? .15f : siguiente == "Levantarse" ? .12f : 0f);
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
        estado = null;
        if (dibujo != null) dibujo.enabled = false;
        if (original != null) original.forceRenderingOff = false;
    }
}
