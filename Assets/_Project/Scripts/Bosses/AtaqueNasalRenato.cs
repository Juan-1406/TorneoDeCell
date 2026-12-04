using System.Collections;
using UnityEngine;

public sealed class AtaqueNasalRenato : BossAttack
{
    public enum Tipo { Boomerang, Saltarin, Lluvia, Rastrero, Burbuja }
    [SerializeField] private Tipo tipo;
    [SerializeField, Range(.35f, 1.8f)] private float aviso = .7f;
    [SerializeField, Range(.2f, 1.2f)] private float recuperacion = .4f;
    [SerializeField, Range(1, 3)] private int rebotes = 2;
    [SerializeField, Range(1.1f, 3f)] private float alturaLluvia = 2.2f;
    [SerializeField, Range(4f, 9f)] private float rapidez = 6f;
    private readonly LineRenderer[] marcas = new LineRenderer[3];
    private readonly Vector2[] destinos = new Vector2[3];
    private SpriteRenderer carga;

    internal float Afinidad(bool elevado, bool permaneceEnZona, float distancia)
    {
        switch (tipo)
        {
            case Tipo.Lluvia: return permaneceEnZona ? 1.55f : .85f;
            case Tipo.Rastrero: return elevado ? .55f : 1.25f;
            case Tipo.Boomerang: return distancia > 7f ? 1.3f : .8f;
            case Tipo.Burbuja: return distancia < 4f ? .6f : 1f;
            default: return 1f;
        }
    }

    public override IEnumerator Ejecutar(Transform objetivo)
    {
        if (objetivo == null) yield break;
        var suelo = GameObject.Find("Ground").GetComponent<Collider2D>().bounds;
        Vector2 blanco = objetivo.GetComponent<Collider2D>().bounds.center;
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
            carga.sprite = dibujos[Mathf.Min((int)(u * dibujos.Length), dibujos.Length-1)];
            Presentacion.SincronizarPuntoDisparo();
            carga.transform.position = OrigenDisparo;
            carga.flipX = blanco.x < OrigenDisparo.x;
            float ancho = Mathf.Lerp(.16f, tipo == Tipo.Burbuja ? 1.25f : .48f, u);
            carga.transform.localScale = Vector3.one * (ancho / carga.sprite.bounds.size.x);
            yield return null;
        }
        carga.enabled = false;
        int total = tipo == Tipo.Burbuja ? 5 : tipo == Tipo.Lluvia ? 3 : 1;
        for (int i = 0; i < total; i++)
        {
            if (tipo != Tipo.Burbuja || i == 0)
            {
                Presentacion.IniciarAtaque(this);
                yield return Presentacion.EsperarSalida("DisparoExterno", .09f, null);
                Presentacion.SincronizarPuntoDisparo();
            }
            Vector2 nariz = OrigenDisparo;
            float lado = blanco.x < nariz.x ? -1f : 1f;
            float caida = 0f;
            Vector2 salida = (blanco - nariz).normalized * rapidez;
            if (tipo == Tipo.Burbuja) salida = Quaternion.Euler(0, 0, (i-2) * 14f) * salida;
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
        }
        Presentacion.Recuperar();
        yield return new WaitForSeconds(recuperacion);
    }

    public override void Cancelar()
    {
        if (carga != null) carga.enabled = false;
        for (int i = 0; i < marcas.Length; i++)
            if (marcas[i] != null) { Destroy(marcas[i].gameObject); marcas[i] = null; }
    }
}
