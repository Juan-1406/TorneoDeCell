using UnityEngine;

// Volumen independiente del suelo de un sentido: no altera el apoyo ni el transporte de Mateo.
public sealed class IntercepcionNotaPredicador : MonoBehaviour
{
    private ParlanteFlotante apoyo;
    internal void Configurar(ParlanteFlotante plataforma) => apoyo = plataforma;
    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (apoyo == null || !apoyo.Disponible || !otro.TryGetComponent<Bullet>(out var nota)) return;
        if (otro.gameObject.layer != LayerMask.NameToLayer("EnemyBullet") || nota.EsReflejable) return;
        apoyo.NotificarIntercepcion(nota, otro.bounds.center); nota.Terminar(true);
    }
}
