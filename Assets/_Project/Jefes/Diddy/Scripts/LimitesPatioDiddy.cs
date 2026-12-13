using UnityEngine;

[DefaultExecutionOrder(20), DisallowMultipleComponent]
public sealed class LimitesPatioDiddy : MonoBehaviour
{
    private Rigidbody2D cuerpo;
    private Collider2D silueta, patio;
    private void Awake()
    {
        cuerpo=GetComponent<Rigidbody2D>();
        silueta=GetComponent<Collider2D>();
        patio=GameObject.Find("Ground").GetComponent<Collider2D>();
    }
    private void FixedUpdate()
    {
        if(!cuerpo.simulated || SesionJuego.EnPausa)return;
        Bounds limites=patio.bounds, jugador=silueta.bounds;
        float paso=cuerpo.linearVelocity.x*Time.fixedDeltaTime;
        float permitido=Mathf.Clamp(paso,limites.min.x-jugador.min.x,limites.max.x-jugador.max.x);
        cuerpo.linearVelocity=new Vector2(permitido/Time.fixedDeltaTime,cuerpo.linearVelocity.y);
    }
}
