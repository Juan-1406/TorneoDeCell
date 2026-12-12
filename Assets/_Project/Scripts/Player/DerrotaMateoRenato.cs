using UnityEngine;

// Se instala únicamente en Level1_Renato. La muerte no cambia controles ni hitboxes en vida.
[DisallowMultipleComponent, DefaultExecutionOrder(300)]
public sealed class DerrotaMateoRenato : MonoBehaviour
{
    private Health vida;
    private SpriteRenderer original, dibujo;
    private float sueloY;
    private bool tieneSuelo;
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
        var col = GetComponent<Collider2D>();
        Vector2 origen = col != null ? col.bounds.center : transform.position;
        var suelo = Physics2D.Raycast(origen, Vector2.down, 50f, LayerMask.GetMask("Ground"));
        tieneSuelo = suelo.collider != null && suelo.normal.y > .7f;
        sueloY = suelo.point.y + .015f;
        Reproduciendo = true;
    }
    private void LateUpdate()
    {
        if (!Reproduciendo || original == null || dibujo == null) return;
        foreach (var imagen in GetComponentsInChildren<SpriteRenderer>())
            if (imagen != dibujo) imagen.enabled = false;
        original.forceRenderingOff = true; dibujo.enabled = true;
        // La derrota puede dispararse en el aire. Apoya únicamente el dibujo, nunca la física del jugador.
        if (tieneSuelo && dibujo.sprite != null)
            dibujo.transform.position += Vector3.up * (sueloY - dibujo.bounds.min.y);
    }
}
