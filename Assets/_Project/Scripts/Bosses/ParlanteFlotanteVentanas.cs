using UnityEngine;

public sealed partial class ParlanteFlotante
{
    private SpriteRenderer oportunidad, impactoNota;
    private float oportunidadHasta, impactoHasta, siguienteImpacto;
    private float refugioHasta;
    private System.Func<float, float> pisoProcesion;
    private BoxCollider2D interceptor;
    private LineRenderer franjaCobertura, bordeCobertura, marcaDorada, marcaRefugio;
    private LineRenderer[] siluetaRegreso, avisoSalida;
    private readonly System.Collections.Generic.HashSet<int> impactosRegistrados = new System.Collections.Generic.HashSet<int>();
    private readonly System.Collections.Generic.Queue<int> ordenImpactos = new System.Collections.Generic.Queue<int>();
    internal bool VentanaDeAtaque => Time.time < oportunidadHasta && Disponible;
    internal bool RefugioMarcado => Time.time < refugioHasta && Disponible;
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
        bordeCobertura = TrazoEstado("Contraste de cobertura", new Vector3(-1.02f, .035f), new Vector3(1.02f, .035f), .095f);
        bordeCobertura.sortingOrder--; bordeCobertura.startColor = bordeCobertura.endColor = new Color(.08f, .12f, .18f);
        franjaCobertura = TrazoEstado("Franja celeste de cobertura", new Vector3(-1.02f, .035f), new Vector3(1.02f, .035f), .045f);
        marcaDorada = TrazoEstado("Diamante de oportunidad", new Vector3(-.9f, .2f), new Vector3(-.79f, .32f), .045f);
        marcaDorada.positionCount = 5; marcaDorada.SetPosition(2, new Vector3(-.9f, .44f));
        marcaDorada.SetPosition(3, new Vector3(-1.01f, .32f)); marcaDorada.SetPosition(4, new Vector3(-.9f, .2f));
        marcaRefugio = TrazoEstado("Flecha de refugio móvil", new Vector3(-.24f, .43f), new Vector3(0, .20f), .065f);
        marcaRefugio.positionCount = 3; marcaRefugio.SetPosition(2, new Vector3(.24f, .43f));
        avisoSalida = new LineRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -.7f : .7f;
            avisoSalida[i] = TrazoEstado("Chevron de retirada", new Vector3(x - .12f, .35f), new Vector3(x, .23f), .045f);
            avisoSalida[i].positionCount = 3; avisoSalida[i].SetPosition(2, new Vector3(x + .12f, .35f));
        }
        siluetaRegreso = new LineRenderer[12];
        // Contorno discontinuo: la forma, además del color, indica que todavía es intangible.
        Vector3[] esquinas = { new Vector3(-1.14f, .08f), new Vector3(1.14f, .08f), new Vector3(1.14f, -.85f), new Vector3(-1.14f, -.85f) };
        for (int i = 0; i < 12; i++)
        {
            int lado = i / 3; float p = (i % 3) / 3f;
            siluetaRegreso[i] = TrazoEstado("Silueta intangible " + i, Vector3.Lerp(esquinas[lado], esquinas[(lado + 1) % 4], p),
                Vector3.Lerp(esquinas[lado], esquinas[(lado + 1) % 4], p + .2f), .035f);
        }
    }

    private LineRenderer TrazoEstado(string nombre, Vector3 a, Vector3 b, float ancho)
    {
        var trazo = new GameObject(nombre).AddComponent<LineRenderer>(); trazo.transform.SetParent(transform, false);
        trazo.useWorldSpace = false; trazo.sharedMaterial = imagen.sharedMaterial; trazo.sortingOrder = imagen.sortingOrder + 4;
        trazo.widthMultiplier = ancho; trazo.positionCount = 2; trazo.SetPosition(0, a); trazo.SetPosition(1, b); trazo.enabled = false;
        return trazo;
    }

    private void MostrarEstadoApoyo()
    {
        bool activo = combateActivo && modoProcesion;
        Color c = avisoRetirada ? new Color(1, .57f, .14f) : VentanaDeAtaque ? new Color(1, .82f, .3f) : new Color(.38f, .96f, 1);
        if (franjaCobertura != null)
        { franjaCobertura.enabled = activo && Disponible; franjaCobertura.startColor = franjaCobertura.endColor = c; }
        if (bordeCobertura != null) bordeCobertura.enabled = activo && Disponible;
        if (marcaDorada != null)
        { marcaDorada.enabled = activo && VentanaDeAtaque; marcaDorada.startColor = marcaDorada.endColor = c; }
        if (marcaRefugio != null)
        {
            marcaRefugio.enabled = activo && RefugioMarcado && !VentanaDeAtaque;
            marcaRefugio.startColor = marcaRefugio.endColor = new Color(.48f, 1f, .92f, .8f + .2f * Mathf.Sin(Time.time * 12f));
        }
        if (avisoSalida != null) foreach (var l in avisoSalida)
        { l.enabled = activo && avisoRetirada; l.startColor = l.endColor = c; }
        if (siluetaRegreso != null) foreach (var l in siluetaRegreso)
        { l.enabled = activo && reingresando; l.startColor = l.endColor = new Color(.4f, .95f, 1, .85f); }
    }

    internal void ConfigurarPasoNota(Bullet nota, bool celeste)
    {
        if (interceptor != null) Physics2D.IgnoreCollision(nota.GetComponent<Collider2D>(), interceptor, !celeste);
    }

    private void RestaurarCapasProcesion()
    {
        if (interceptor != null) interceptor.gameObject.SetActive(false);
        if (franjaCobertura != null) franjaCobertura.enabled = false;
        if (bordeCobertura != null) bordeCobertura.enabled = false;
        if (marcaDorada != null) marcaDorada.enabled = false;
        if (marcaRefugio != null) marcaRefugio.enabled = false;
        refugioHasta = 0f;
        if (siluetaRegreso != null) foreach (var l in siluetaRegreso) l.enabled = false;
        if (avisoSalida != null) foreach (var l in avisoSalida) l.enabled = false;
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

    internal void DestacarRefugio(float segundos) => refugioHasta = Time.time + segundos;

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
