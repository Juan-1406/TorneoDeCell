using System.Collections;
using UnityEngine;

public class AtaqueRafaga : BossAttack
{
    [SerializeField] private int cantidad = 3;
    [SerializeField] private float intervalo = 0.3f;

    public override IEnumerator Ejecutar(Transform objetivo)
    {
        if (objetivo == null) yield break;
        Vector2 destino = objetivo.position;
        float paso = Random.Range(-8f, 8f);
        for (int i = 0; i < cantidad; i++)
        {
            if (objetivo == null) yield break;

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
