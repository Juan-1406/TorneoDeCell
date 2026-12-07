using System.Collections;
using UnityEngine;

public class AtaqueRafaga : BossAttack
{
    [SerializeField] private int cantidad = 3;
    [SerializeField] private float intervalo = 0.3f;
    [Header("Reapuntado de Renato")]
    [SerializeField, Range(2,5)] private int tirosPorLectura = 3;
    [SerializeField, Range(.25f,.6f)] private float avisoReapuntar = .3f;
    [SerializeField, Range(0f,.3f)] private float anticipacion = .16f;

    public override IEnumerator Ejecutar(Transform objetivo)
    {
        if (objetivo == null) yield break;
        var colision = objetivo.GetComponent<Collider2D>();
        var inteligencia = Presentacion != null ? Presentacion.GetComponent<BossController>() : null;
        Vector2 destino = inteligencia != null && colision != null ? (Vector2)colision.bounds.center : (Vector2)objetivo.position;
        if (inteligencia != null) destino = inteligencia.AnticiparObjetivo(destino,anticipacion,1f);
        float paso = Random.Range(-8f, 8f);
        for (int i = 0; i < cantidad; i++)
        {
            if (objetivo == null) yield break;

            if (inteligencia != null && i > 0 && i % Mathf.Max(2,tirosPorLectura) == 0)
            {
                destino = colision != null ? (Vector2)colision.bounds.center : (Vector2)objetivo.position;
                destino = inteligencia.AnticiparObjetivo(destino,anticipacion,1f);
                // Cada grupo conserva su blanco durante la preparación y todos sus tiros.
                float preparacion = Presentacion.Preparar(this);
                yield return new WaitForSeconds(Mathf.Max(avisoReapuntar,preparacion));
                if (objetivo == null) yield break;
            }

            if (Presentacion != null)
            {
                Presentacion.IniciarAtaque(this);
                yield return Presentacion.EsperarSalida("DisparoRafaga", .09f, null);
                Presentacion.SincronizarPuntoDisparo();
            }
            Disparar(Quaternion.Euler(0f, 0f, (i - (cantidad-1)*.5f)*paso) * (destino - OrigenDisparo));
            yield return new WaitForSeconds(Mathf.Max(.1f, intervalo-.09f));
        }
    }
}
