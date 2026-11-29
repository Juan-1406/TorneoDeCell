using UnityEngine;

// Se instala únicamente en Level1_Renato. La muerte no cambia controles ni hitboxes en vida.
[DisallowMultipleComponent, DefaultExecutionOrder(300)]
public sealed class DerrotaMateoRenato : MonoBehaviour
{
    private Health vida;
    private SpriteRenderer original, dibujo;
    public bool Reproduciendo { get; private set; }
    private void Awake() => vida = GetComponent<Health>();
    private void OnEnable() { if (vida != null) vida.OnMuerte += Mostrar; }
    private void OnDisable() { if (vida != null) vida.OnMuerte -= Mostrar; }
    private void Mostrar()
    {
        var acciones = GetComponent<AnimacionAccionesMateo>();
        if (acciones == null || acciones.Imagen == null) return;
        var visual = GetComponent<MateoSpriteAnimator>();
        if (visual != null) visual.enabled = false;
        acciones.enabled = false;
        original = GetComponent<SpriteRenderer>(); dibujo = acciones.Imagen;
        dibujo.flipX = original.flipX; dibujo.enabled = true; dibujo.color = Color.white;
        original.forceRenderingOff = true;
        var animador = dibujo.GetComponent<Animator>();
        animador.speed = 1f; animador.Play("DerrotaMateo", 0, 0f); animador.Update(0f);
        Reproduciendo = true;
    }
    private void LateUpdate()
    {
        if (!Reproduciendo || original == null || dibujo == null) return;
        original.forceRenderingOff = true; dibujo.enabled = true;
    }
}
