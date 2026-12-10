using UnityEngine;

public sealed partial class ParlanteFlotante
{
    private SpriteRenderer oportunidad, impactoNota;
    private float oportunidadHasta, impactoHasta, siguienteImpacto;
    private System.Func<float, float> pisoProcesion;
    private BoxCollider2D interceptor;
    private readonly System.Collections.Generic.HashSet<int> impactosRegistrados = new System.Collections.Generic.HashSet<int>();
    private readonly System.Collections.Generic.Queue<int> ordenImpactos = new System.Collections.Generic.Queue<int>();
    internal bool VentanaDeAtaque => Time.time < oportunidadHasta && Disponible;
    internal int ProyectilesInterceptados { get; private set; }
    internal void ConfigurarSueloProcesion(System.Func<float, float> piso)
    {
        pisoProcesion = piso;
        if (sombra != null) sombra.sprite = SombraSuaveMuelle.Sprite;
        if (interceptor != null) { interceptor.gameObject.SetActive(true); return; }
        var cobertura = new GameObject("Cobertura de notas celestes"); cobertura.transform.SetParent(transform, false);
        interceptor = cobertura.AddComponent<BoxCollider2D>(); interceptor.isTrigger = true;
        interceptor.size = superficie.size; interceptor.offset = superficie.offset;
        interceptor.includeLayers = 1 << LayerMask.NameToLayer("EnemyBullet");
        interceptor.excludeLayers = ~(1 << LayerMask.NameToLayer("EnemyBullet")); interceptor.layerOverridePriority = 2;
        cobertura.AddComponent<IntercepcionNotaPredicador>().Configurar(this);
    }

    internal void ConfigurarPasoNota(Bullet nota, bool celeste)
    {
        if (interceptor != null) Physics2D.IgnoreCollision(nota.GetComponent<Collider2D>(), interceptor, !celeste);
    }

    private void RestaurarCapasProcesion()
    {
        if (interceptor != null) interceptor.gameObject.SetActive(false);
    }

    internal void DestacarOportunidad(float segundos)
    {
        oportunidadHasta = Time.time + segundos;
        if (oportunidad != null) return;
        oportunidad = new GameObject("Apoyo dorado para disparar").AddComponent<SpriteRenderer>();
        oportunidad.transform.SetParent(transform, false); oportunidad.sprite = FeedbackCombate.Aro;
        oportunidad.sharedMaterial = imagen.sharedMaterial; oportunidad.sortingOrder = imagen.sortingOrder + 3;
        oportunidad.transform.localPosition = new Vector3(0, .12f); oportunidad.transform.localScale = new Vector3(2.3f, .28f, 1);
    }

    internal void NotificarIntercepcion(Bullet nota, Vector2 punto)
    {
        if (!modoProcesion || !Disponible || !impactosRegistrados.Add(nota.GetInstanceID())) return;
        ordenImpactos.Enqueue(nota.GetInstanceID());
        if (ordenImpactos.Count > 64) impactosRegistrados.Remove(ordenImpactos.Dequeue());
        ProyectilesInterceptados++;
        if (Time.time < siguienteImpacto) return;
        siguienteImpacto = Time.time + .1f; impactoHasta = Time.time + .16f;
        if (impactoNota == null)
        {
            impactoNota = new GameObject("Destello de nota interceptada").AddComponent<SpriteRenderer>();
            impactoNota.transform.SetParent(transform, false); impactoNota.sprite = FeedbackCombate.Aro;
            impactoNota.sharedMaterial = imagen.sharedMaterial; impactoNota.sortingOrder = imagen.sortingOrder + 4;
        }
        impactoNota.transform.position = superficie.ClosestPoint(punto);
        impactoNota.color = new Color(.5f, .9f, 1);
        FeedbackCombate.Emitir(impactoNota, impactoNota.color, 4, 1.2f);
    }

    private void MostrarVentanasProcesion()
    {
        if (sombra != null && pisoProcesion != null)
        {
            sombra.transform.position = new Vector3(transform.position.x, pisoProcesion(transform.position.x) + .03f, .1f);
            float pendiente = Mathf.Atan2(pisoProcesion(transform.position.x + .1f) - pisoProcesion(transform.position.x - .1f), .2f) * Mathf.Rad2Deg;
            sombra.transform.rotation = Quaternion.Euler(0, 0, pendiente);
        }
        if (oportunidad != null)
        {
            oportunidad.enabled = combateActivo && VentanaDeAtaque;
            oportunidad.color = new Color(1, .79f, .28f, .6f + .2f * Mathf.Sin(Time.time * 7));
        }
        if (impactoNota != null)
        {
            impactoNota.enabled = combateActivo && Time.time < impactoHasta;
            impactoNota.transform.localScale = Vector3.one * Mathf.Lerp(.5f, .12f, Mathf.Clamp01((impactoHasta - Time.time) / .16f));
        }
    }
}
