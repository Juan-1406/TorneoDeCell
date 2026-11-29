using System.Collections.Generic;
using UnityEngine;

// El barrido permite colisionar con enemigos sin cambiar la matriz de capas del juego.
public sealed class ProyectilRenato : MonoBehaviour
{
    private static readonly Color Oro = new Color(1f, 0.7f, 0.12f);
    private static readonly Color RosadoParry = new Color(1f, 0.32f, 0.72f);
    private static readonly Color Devuelto = new Color(0.25f, 1f, 1f);
    private readonly List<RaycastHit2D> impactos = new List<RaycastHit2D>();
    private readonly List<Collider2D> vecinos = new List<Collider2D>();
    private readonly HashSet<Health> alcanzados = new HashSet<Health>();
    private SegundaFaseRenato origen;
    private SpriteRenderer imagen;
    private ContactFilter2D filtro;
    private Vector2 velocidad;
    private float vence, radio;
    private int danio, danioDevuelto, danioEnemigos;
    private bool devuelto, resuelto;
    private RecursosRenatoFinal recursos;
    private SpriteRenderer borde;
    private TrailRenderer estela;
    private EfectosRenatoFinal efectos;
    private float nacimiento, siguienteGota;
    private bool giganteNuevo;
    internal void ConfigurarGigante(){giganteNuevo=true; transform.localScale=Vector3.one*1.8f;}

    internal void Configurar(SegundaFaseRenato jefe, Rigidbody2D rb, SpriteRenderer sprite,
        Vector2 direccion, float rapidez, int danioBase, int retorno, int aEnemigos, float radioExplosion)
    {
        origen = jefe;
        imagen = sprite;
        rb.simulated = false;
        recursos = RecursosRenatoFinal.Cargar(); efectos = jefe.GetComponent<EfectosRenatoFinal>();
        nacimiento = Time.time;
        if (recursos != null && recursos.moco != null && recursos.moco.Length > 0) imagen.sprite = recursos.moco[0];
        imagen.color = Color.white;
        transform.localScale = Vector3.one * .65f;
        borde = new GameObject("Contorno de parry del moco").AddComponent<SpriteRenderer>();
        borde.transform.SetParent(transform, false); borde.transform.localScale = Vector3.one * 1.16f;
        borde.sharedMaterial = imagen.sharedMaterial; borde.sortingLayerID = imagen.sortingLayerID;
        borde.sortingOrder = imagen.sortingOrder - 1; borde.sprite = imagen.sprite;
        borde.color = GetComponent<Bullet>().EsReflejable ? RosadoParry : Oro;
        estela = new GameObject("Estela del moco de Renato").AddComponent<TrailRenderer>();
        estela.transform.SetParent(transform, false); estela.time = .12f; estela.minVertexDistance = .05f;
        estela.startWidth = .13f; estela.endWidth = 0f;
        estela.sharedMaterial = efectos != null ? efectos.MaterialParticulas : imagen.sharedMaterial;
        estela.startColor = borde.color * new Color(1,1,1,.45f); estela.endColor = Color.clear;
        estela.sortingOrder = imagen.sortingOrder - 2;
        filtro.SetLayerMask(LayerMask.GetMask("Player", "Enemy", "Ground"));
        filtro.useTriggers = true;
        velocidad = direccion.normalized * rapidez;
        danio = danioBase;
        danioDevuelto = retorno;
        danioEnemigos = aEnemigos;
        radio = radioExplosion;
        vence = Time.time + 12f;
    }

    internal void Devolver(Vector2 direccion)
    {
        devuelto = true;
        if (direccion.sqrMagnitude < 0.001f) direccion = -velocidad;
        velocidad = direccion.normalized * velocidad.magnitude * 1.45f;
<<<<<<< HEAD
        if (borde != null) borde.color = Devuelto;
        if (estela != null) estela.startColor = new Color(.25f, 1f, 1f, .6f);
        vence = Time.time + 12f;
        // El efecto de parry confirmado lo reproduce Mateo una sola vez.
=======
        imagen.color = Devuelto;
        vence = Time.time + 6f;
        // PlayerParry emite el pulso en el contacto; evita duplicar anillos y chispas.
>>>>>>> 708642cf1bcf7661c7d7159c92a54bd3da63eeb1
    }

    private void FixedUpdate()
    {
        if (resuelto) return;
        if (Time.time >= vence || origen == null || !origen.CombateTransformado)
        {
            Retirar();
            return;
        }

        Vector2 salida = transform.position;
        if (origen.FueraDeArena(salida))
        {
            Retirar();
            return;
        }
        Vector2 avance = velocidad * Time.fixedDeltaTime;
        Physics2D.CircleCast(salida, (giganteNuevo?.55f:.26f), avance.normalized, filtro, impactos, avance.magnitude);
        foreach (RaycastHit2D impacto in impactos)
        {
            Collider2D colision = impacto.collider;
            Health vida = colision.GetComponentInParent<Health>();
            bool esJefe = vida == origen.Vida;
            bool jugador = vida != null && vida.CompareTag("Player");
            bool enemigo = vida != null && vida.TryGetComponent<EnemigoMenor>(out _);
            bool suelo = colision.gameObject.layer == LayerMask.NameToLayer("Ground") && !colision.isTrigger;
            if (esJefe && !devuelto || jugador && devuelto) continue;
            if (!esJefe && !jugador && !enemigo && !suelo) continue;
            if (vida != null && vida.VidaActual <= 0) continue;

            transform.position = impacto.centroid;
            if (jugador && vida.TryGetComponent(out PlayerParry parry) &&
                parry.IntentarParry(GetComponent<Bullet>())) return;

            Vector2 punto = impacto.distance > 0f ? impacto.point : colision.ClosestPoint(salida);
            Explotar(punto, vida);
            return;
        }

        transform.position = salida + avance;
    }

    private void LateUpdate()
    {
        if (resuelto || imagen == null || recursos == null || recursos.moco == null || recursos.moco.Length == 0) return;
        var nuevos=RecursosNeon.Cargar();
        var cuadros=giganteNuevo && nuevos!=null?nuevos.gigantes:recursos.moco;
        imagen.sprite = cuadros[Mathf.FloorToInt((Time.time - nacimiento) * 14f) % cuadros.Length];
        if (borde != null) borde.sprite = imagen.sprite;
        transform.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.left, velocidad));
        if (Time.time >= siguienteGota && !SesionJuego.EnPausa) { efectos?.Gota(transform.position); siguienteGota = Time.time + .12f; }
    }

    private void Explotar(Vector2 punto, Health directo)
    {
        resuelto = true;
        Residuo(punto,true);
        transform.position = punto;
        efectos?.Impactar(punto, false, devuelto ? .035f : .015f);
        if (directo != null)
        {
            alcanzados.Add(directo);
            if (directo == origen.Vida) origen.RecibirEnergiaDevuelta(danioDevuelto);
            else directo.RecibirDanio(directo.CompareTag("Player") ? danio : danioEnemigos);
        }

        if (origen.CombateTransformado)
        {
            Physics2D.OverlapCircle(punto, radio, filtro, vecinos);
            foreach (Collider2D colision in vecinos)
            {
                Health vida = colision.GetComponentInParent<Health>();
                if (vida == null || vida == origen.Vida || !alcanzados.Add(vida)) continue;
                if (vida.TryGetComponent<EnemigoMenor>(out _)) vida.RecibirDanio(danioEnemigos);
                // Mateo solo recibe el contacto directo de un moco pequeño.
                // El daño de área al jugador pertenece al gigante previamente anunciado.
                if (!origen.CombateTransformado) break;
            }
        }
        Retirar();
    }

    private void Residuo(Vector2 punto,bool impacto) {
        var d=RecursosNeon.Cargar();if(d==null)return;
        var go=new GameObject("Residuo sin daño");go.transform.position=punto;
        var r=go.AddComponent<SpriteRenderer>();r.sharedMaterial=imagen.sharedMaterial;r.sortingOrder=imagen.sortingOrder;r.sortingLayerID=imagen.sortingLayerID;
        go.transform.localScale=Vector3.one*(giganteNuevo?2.4f:1f);
        var a=go.AddComponent<Animator>();a.runtimeAnimatorController=d.controladores[giganteNuevo?3:1];a.Play(impacto?"Impacto":"Disipacion",0,0);Destroy(go,.42f);
    }
    private void Retirar()
    {
        if(!resuelto)Residuo(transform.position,false);
        resuelto = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
