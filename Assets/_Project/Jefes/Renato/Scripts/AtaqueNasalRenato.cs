using System.Collections;
using UnityEngine;

public sealed class AtaqueNasalRenato : BossAttack
{
    public enum Tipo { Boomerang, Saltarin, Lluvia, Rastrero, Burbuja }
    [SerializeField] private Tipo tipo;
    internal Tipo Patron => tipo;
    [SerializeField, Range(.35f, 1.8f)] private float aviso = .7f;
    [SerializeField, Range(.2f, 1.2f)] private float recuperacion = .4f;
    [SerializeField, Range(1, 3)] private int rebotes = 2;
    [SerializeField, Range(1.1f, 3f)] private float alturaLluvia = 2.2f;
    [SerializeField, Range(4f, 9f)] private float rapidez = 6f;
    private readonly LineRenderer[] marcas = new LineRenderer[3];
    private readonly Vector2[] destinos = new Vector2[3];
    [Header("Lectura del jugador")]
    [SerializeField, Range(0f,.35f)] private float anticipacionMovimiento = .18f;
    [SerializeField, Range(.2f,.5f)] private float tiempoDireccionFija = .28f;
    [SerializeField, Range(.3f,2f)] private float maximoAdelanto = 1.2f;
    private SpriteRenderer carga;
    [Header("Cadencia nasal")]
    [SerializeField, Range(1,4)] private int tirosSaltarin = 2;
    [SerializeField, Range(.25f,.9f)] private float intervaloSaltarin = .48f;
    [SerializeField, Range(3,7)] private int gotasBurbuja = 5;
    [SerializeField, Range(8f,22f)] private float separacionBurbuja = 14f;
    [SerializeField, Range(.03f,.16f)] private float intervaloBurbuja = .065f;
    private LineRenderer direccionAviso;
    private void DibujarDireccion(Vector2 origen, Vector2 rumbo, float progreso, Material material)
    {
        if (direccionAviso == null)
        {
            direccionAviso = new GameObject("Anticipacion nasal").AddComponent<LineRenderer>();
            direccionAviso.transform.SetParent(transform,false);
            direccionAviso.sharedMaterial = material;
            direccionAviso.positionCount = 2;
            direccionAviso.sortingOrder = 20;
        }
        direccionAviso.enabled = true;
        direccionAviso.widthMultiplier = Mathf.Lerp(.025f,.06f,progreso);
        direccionAviso.SetPosition(0,origen);
        direccionAviso.SetPosition(1,origen+rumbo.normalized*2.4f);
        direccionAviso.startColor = new Color(.7f,1f,.3f,.15f+progreso*.5f);
        direccionAviso.endColor = new Color(.7f,1f,.3f,0f);
    }

    internal float Afinidad(bool elevado, bool permaneceEnZona, float distancia)
    {
        switch (tipo)
        {
            case Tipo.Lluvia: return permaneceEnZona ? 2.2f : .75f;
            case Tipo.Rastrero: return elevado ? .25f : 1.7f;
            case Tipo.Boomerang: return distancia > 7f ? 1.8f : .6f;
            case Tipo.Burbuja: return distancia < 4f ? .6f : 1f;
            default: return 1f;
        }
    }

    public override IEnumerator Ejecutar(Transform objetivo)
    {
        if (objetivo == null) yield break;
        var suelo = GameObject.Find("Ground").GetComponent<Collider2D>().bounds;
        var cuerpoObjetivo = objetivo.GetComponent<Collider2D>();
        var inteligencia = GetComponentInParent<BossController>();
        Vector2 blanco = cuerpoObjetivo.bounds.center;
        var efectos = Presentacion.GetComponent<EfectosRenatoFinal>();
        Presentacion.Preparar(this);
        efectos.Preparar();
        if (tipo == Tipo.Lluvia)
        {
            float centro = Mathf.Clamp(blanco.x, suelo.min.x + 4f, suelo.max.x - 4f);
            for (int i = 0; i < 3; i++)
            {
                destinos[i] = new Vector2(centro + (i - 1) * 3.1f, suelo.max.y + .12f);
                marcas[i] = EfectoBaba.Advertir(new Vector2(destinos[i].x, suelo.max.y + .03f), .45f, efectos.MaterialParticulas);
            }
        }
        var arte = RecursosRenatoFinal.Cargar();
        if (carga == null)
        {
            carga = new GameObject("Carga nasal").AddComponent<SpriteRenderer>();
            carga.transform.SetParent(transform, false);
            carga.sortingOrder = 24;
        }
        carga.enabled = true;
        var dibujos = tipo == Tipo.Burbuja ? arte.burbuja : tipo == Tipo.Boomerang ? arte.curva : tipo == Tipo.Rastrero ? arte.charco : arte.gota;
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            float u = Mathf.Clamp01(t / aviso);
            if (tipo != Tipo.Lluvia && t < aviso-tiempoDireccionFija && cuerpoObjetivo != null)
            {
                blanco = cuerpoObjetivo.bounds.center;
                if (inteligencia != null)
                    blanco = inteligencia.AnticiparObjetivo(blanco,anticipacionMovimiento,maximoAdelanto);
                blanco.x = Mathf.Clamp(blanco.x,suelo.min.x+.5f,suelo.max.x-.5f);
                blanco.y = Mathf.Max(suelo.max.y+.35f,blanco.y);
            }
            carga.sprite = dibujos[Mathf.Min((int)(u * dibujos.Length), dibujos.Length-1)];
            Presentacion.SincronizarPuntoDisparo();
            carga.transform.position = OrigenDisparo;
            carga.flipX = blanco.x < OrigenDisparo.x;
            float ancho = Mathf.Lerp(.16f, tipo == Tipo.Burbuja ? 1.25f : .48f, u);
            carga.transform.localScale = Vector3.one * (ancho / carga.sprite.bounds.size.x);
            // The fan is locked to the same target throughout its warning and release.
            if (tipo == Tipo.Burbuja)
                DibujarDireccion(OrigenDisparo,blanco-OrigenDisparo,u,efectos.MaterialParticulas);
            yield return null;
        }
        if (direccionAviso != null) direccionAviso.enabled = false;
        carga.enabled = false;
        int total = tipo == Tipo.Burbuja ? Mathf.Clamp(gotasBurbuja,3,7) : tipo == Tipo.Lluvia ? 3 : tipo == Tipo.Saltarin ? Mathf.Clamp(tirosSaltarin,1,4) : 1;
        for (int i = 0; i < total; i++)
        {
            if (tipo != Tipo.Burbuja || i == 0)
            {
                Presentacion.IniciarAtaque(this);
                yield return Presentacion.EsperarSalida("DisparoExterno", .09f, null);
                Presentacion.SincronizarPuntoDisparo();
            }
            Vector2 nariz = OrigenDisparo;
            if (tipo == Tipo.Burbuja && i == 0)
                Presentacion.GetComponent<VocesCombateJefe>()?.Reproducir(MomentoVozJefe.Ataque);
            float lado = blanco.x < nariz.x ? -1f : 1f;
            float caida = 0f;
            Vector2 salida = (blanco - nariz).normalized * rapidez;
            if (tipo == Tipo.Burbuja) salida = Quaternion.Euler(0, 0, (i-(total-1)*.5f) * separacionBurbuja) * salida;
            if (tipo == Tipo.Boomerang) salida = new Vector2(lado, .13f).normalized * rapidez;
            if (tipo == Tipo.Saltarin || tipo == Tipo.Rastrero)
            {
                caida = 10f;
                salida = new Vector2(lado * rapidez * .78f, tipo == Tipo.Saltarin ? 2f : -3.5f);
            }
            if (tipo == Tipo.Lluvia)
            {
                const float vuelo = 1.4f;
                float altura = Mathf.Max(nariz.y, destinos[i].y) + alturaLluvia;
                float subida = Mathf.Sqrt(altura - nariz.y);
                float bajada = Mathf.Sqrt(altura - destinos[i].y);
                caida = 2f * Mathf.Pow((subida + bajada) / vuelo, 2f);
                salida = new Vector2((destinos[i].x - nariz.x)/vuelo, Mathf.Sqrt(2f * caida * (altura-nariz.y)));
            }
            var bala = DispararDesde(nariz, salida);
            if (bala == null) yield break;
            if (tipo == Tipo.Burbuja && i == 0) efectos.Estornudar(nariz, salida);
            bala.gameObject.AddComponent<VueloMocoEspecial>().Configurar(tipo, salida, caida, rebotes, suelo.max.y,
                tipo == Tipo.Lluvia ? marcas[i] : null);
            if (tipo == Tipo.Lluvia) marcas[i] = null; // El proyectil retira su aviso en impacto o parry.
            if (i+1 < total && tipo == Tipo.Saltarin)
                yield return new WaitForSeconds(Mathf.Max(.25f,intervaloSaltarin));
            if (i+1 < total && tipo == Tipo.Burbuja)
                yield return new WaitForSeconds(Mathf.Max(.03f,intervaloBurbuja));
        }
        Presentacion.Recuperar();
        yield return new WaitForSeconds(recuperacion);
    }

    public override void Cancelar()
    {
        if (direccionAviso != null) direccionAviso.enabled = false;
        if (carga != null) carga.enabled = false;
        for (int i = 0; i < marcas.Length; i++)
            if (marcas[i] != null) { Destroy(marcas[i].gameObject); marcas[i] = null; }
    }
}
