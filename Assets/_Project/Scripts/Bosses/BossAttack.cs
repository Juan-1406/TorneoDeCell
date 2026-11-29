using System.Collections;
using UnityEngine;

public abstract class BossAttack : MonoBehaviour
{
    [SerializeField] protected GameObject balaPrefab;
    public event System.Action<Bullet> ProyectilEmitido;
    private PresentacionRenato presentacion;
    protected PresentacionRenato Presentacion => presentacion != null ? presentacion : presentacion = GetComponentInParent<PresentacionRenato>();
    protected Vector2 OrigenDisparo => Presentacion != null ? Presentacion.OrigenDisparo : (Vector2)transform.position;

    public abstract IEnumerator Ejecutar(Transform objetivo);

    public virtual void Cancelar() { }

    protected void Disparar(Vector2 direccion)
    {
        DispararDesde(OrigenDisparo, direccion);
    }

    protected Bullet DispararDesde(Vector2 origen, Vector2 direccion)
    {
        if (balaPrefab == null || direccion.sqrMagnitude < 0.001f) return null;

        if (Presentacion != null)
        {
            if (!(this is AtaqueExterno)) Presentacion.PulsoDisparo(true);
            Presentacion.SincronizarPuntoDisparo();
            origen = OrigenDisparo;
        }

        GameObject bala = Instantiate(balaPrefab, origen, Quaternion.identity);
        var proyectil = bala.GetComponent<Bullet>();
        var segunda = GetComponentInParent<SegundaFaseRenato>();
        if (segunda != null && segunda.CombateTransformado) segunda.ConfigurarMocoRafaga(proyectil, direccion);
        else {proyectil.Disparar(direccion);proyectil.VisualMoco();}
        GetComponentInParent<EfectosRenatoFinal>()?.Lanzar(origen, direccion);
        ProyectilEmitido?.Invoke(proyectil);
        return proyectil;
    }
}
