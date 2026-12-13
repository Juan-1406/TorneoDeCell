using UnityEngine;

// Gestos y señales locales de la fase 2; no desplaza hitboxes ni recalcula avisos.
[DefaultExecutionOrder(60)]
public sealed class VisualPredicadorEspectaculo : MonoBehaviour
{
    private PadrePasta jefe;
    private VisualCombatePadrePasta cuerpo;
    private RecursosPadrePredicador arte;
    private AudioSource sonido;
    private SpriteRenderer origen;
    private readonly LineRenderer[] sello = new LineRenderer[4];
    private readonly SpriteRenderer[] pulsos = new SpriteRenderer[4];
    private LineRenderer abertura;
    private float inicio, duracion, hasta, expuestoHasta, totalExpuesto;
    private int familia;
    private int marcas;
    private bool pausado;
    internal int Familia => familia;
    internal bool Avisando => Time.time < hasta;
    internal bool MostrandoExposicion => Time.time < expuestoHasta;

    internal void Configurar(PadrePasta padre, VisualCombatePadrePasta visual, RecursosPadrePredicador recursos, Material material)
    {
        jefe = padre; cuerpo = visual; arte = recursos;
        sonido = gameObject.AddComponent<AudioSource>(); sonido.playOnAwake = false; sonido.spatialBlend = 0;
        origen = Imagen("Pulso del origen anunciado", FeedbackCombate.Aro, material, 20);
        for (int i = 0; i < pulsos.Length; i++) pulsos[i] = Imagen("Compás del aviso " + i, FeedbackCombate.Punto, material, 21);
        for (int i = 0; i < sello.Length; i++)
        {
            sello[i] = new GameObject("Esquina de exposición " + i).AddComponent<LineRenderer>();
            sello[i].transform.SetParent(transform, false); sello[i].sharedMaterial = material;
            sello[i].positionCount = 3; sello[i].widthMultiplier = .045f; sello[i].sortingOrder = 17; sello[i].enabled = false;
        }
        abertura = new GameObject("Abertura de la cortina").AddComponent<LineRenderer>();
        abertura.transform.SetParent(transform, false); abertura.sharedMaterial = material;
        abertura.positionCount = 3; abertura.widthMultiplier = .045f; abertura.sortingOrder = 16; abertura.enabled = false;
        origen.enabled = false;
    }

    private SpriteRenderer Imagen(string nombre, Sprite sprite, Material material, int orden)
    {
        var imagen = new GameObject(nombre).AddComponent<SpriteRenderer>(); imagen.transform.SetParent(transform, false);
        imagen.sprite = sprite; imagen.sharedMaterial = material; imagen.sortingOrder = orden; imagen.enabled = false; return imagen;
    }

    internal void Avisar(int tipo, Vector2 punto, Vector2 direccion, float segundos, int compases = 0)
    {
        familia = tipo; inicio = Time.time; duracion = segundos; hasta = Time.time + segundos;
        marcas = compases > 0 ? compases : tipo == 1 ? 4 : 2;
        origen.transform.position = punto; abertura.enabled = tipo == 1;
        if (tipo == 1)
        {
            Vector2 centro = punto + direccion * 2.2f, costado = new Vector2(-direccion.y, direccion.x);
            abertura.SetPosition(0, centro - direccion * .22f + costado * .2f);
            abertura.SetPosition(1, centro); abertura.SetPosition(2, centro - direccion * .22f - costado * .2f);
        }
        sonido.pitch = tipo == 0 ? 1.05f : tipo == 1 ? .85f : 1.2f;
        var clip = tipo == 0 ? arte.avisoAmen : tipo == 1 ? arte.avisoCortina : arte.avisoEco;
        if (clip != null) sonido.PlayOneShot(clip, .28f);
    }

    internal void Exponer(float segundos, bool parry = true)
    {
        expuestoHasta = Time.time + segundos; totalExpuesto = segundos; hasta = 0;
        sonido.pitch = 1; if (parry && arte.premioParry != null) sonido.PlayOneShot(arte.premioParry, .3f);
    }

    internal void Cerrar(AudioClip cierre)
    {
        hasta = expuestoHasta = 0; sonido.Stop(); sonido.pitch = 1;
        origen.enabled = abertura.enabled = false;
        foreach (var p in pulsos) p.enabled = false;
        foreach (var s in sello) s.enabled = false;
        if (cierre != null) sonido.PlayOneShot(cierre, .4f);
    }

    private void LateUpdate()
    {
        if (SesionJuego.EnPausa || Time.timeScale == 0)
        { if (!pausado) { sonido.Pause(); pausado = true; } return; }
        if (pausado) { sonido.UnPause(); pausado = false; }
        bool aviso = Avisando && !jefe.EnTransicion;
        origen.enabled = aviso; abertura.enabled = aviso && familia == 1;
        Color color = familia == 2 ? new Color(1, .63f, .18f) : familia == 1 ? new Color(.66f, .9f, 1) : new Color(1, .75f, .91f);
        float p = Mathf.Clamp01((Time.time - inicio) / Mathf.Max(.01f, duracion));
        if (aviso)
        {
            origen.transform.localScale = Vector3.one * Mathf.Lerp(.62f, .23f, p);
            origen.color = new Color(color.r, color.g, color.b, .6f + .3f * Mathf.Sin(p * Mathf.PI * 4));
            abertura.startColor = abertura.endColor = new Color(.55f, 1, .8f, .45f + p * .45f);
        }
        int cantidad = marcas;
        for (int i = 0; i < pulsos.Length; i++)
        {
            var pulso = pulsos[i]; pulso.enabled = aviso && i < cantidad;
            if (!pulso.enabled) continue;
            pulso.transform.position = origen.transform.position + new Vector3((i - (cantidad - 1) * .5f) * .12f, .35f);
            pulso.transform.localScale = new Vector3(.07f, .09f + .07f * Mathf.Sin(p * Mathf.PI * 4 + i), 1);
            pulso.color = color;
        }
        if (cuerpo != null && cuerpo.CuerpoVisual != null && !jefe.EnTransicion)
        {
            var visible = cuerpo.CuerpoVisual.transform;
            float golpe = aviso ? Mathf.Sin(p * Mathf.PI * (familia == 0 ? 4 : 2)) : 0;
            visible.localScale = new Vector3(1 + Mathf.Abs(golpe) * .025f, 1 - Mathf.Abs(golpe) * .02f, 1);
            visible.localRotation *= Quaternion.Euler(0, 0, golpe * (familia == 2 ? 1.8f : .8f));
        }
        for (int i = 0; i < sello.Length; i++)
        {
            sello[i].enabled = MostrandoExposicion && !jefe.EnTransicion;
            if (!sello[i].enabled) continue;
            Vector3 centro = jefe.GetComponent<Collider2D>().bounds.center;
            float x = i % 2 == 0 ? -1 : 1, y = i < 2 ? -1 : 1;
            Vector3 esquina = centro + new Vector3(x * .78f, y * 1.22f);
            sello[i].SetPosition(0, esquina - Vector3.right * (x * .2f)); sello[i].SetPosition(1, esquina);
            sello[i].SetPosition(2, esquina - Vector3.up * (y * .22f));
            sello[i].startColor = sello[i].endColor = new Color(1, .83f, .4f, .45f + .45f * Mathf.Clamp01((expuestoHasta - Time.time) / totalExpuesto));
        }
    }
}
