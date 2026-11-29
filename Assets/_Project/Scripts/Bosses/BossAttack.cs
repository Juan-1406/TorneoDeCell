using System.Collections;
using UnityEngine;

public abstract class BossAttack : MonoBehaviour
{
    [SerializeField] protected GameObject balaPrefab;
    [Header("Selección de patrón")]
    [SerializeField, Min(0f)] private float peso = 1f;
    [SerializeField, Min(0f)] private float recarga = 1.5f;
    internal float Peso => peso;
    internal float Disponible { get; private set; }
    internal void Completado() => Disponible = Time.time + recarga;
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
        else proyectil.DispararMoco(direccion);
        GetComponentInParent<EfectosRenatoFinal>()?.Lanzar(origen, direccion);
        ProyectilEmitido?.Invoke(proyectil);
        return proyectil;
    }
}
