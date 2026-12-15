using System.Collections.Generic;
using UnityEngine;

// Only these phase-three platforms ignore bullets; Ground and other levels retain
// their existing matrix. Players still stand/jump through the one-way effector.
[DisallowMultipleComponent]
public sealed class PlataformaRobotDiddy : MonoBehaviour
{
    private Collider2D plataforma;
    private readonly HashSet<Bullet> registrados = new HashSet<Bullet>();
    private Vector3 origen;
    private Vector2 amplitud;
    private float frecuencia;
    private float fase;
    private bool conMovimiento;
    private Vector3 ultimaPosicion;
    public Bounds EnvolventeMovimiento
    {
        get
        {
            Bounds caja = plataforma != null ? plataforma.bounds : GetComponent<Collider2D>().bounds;
            var imagenes = GetComponentsInChildren<SpriteRenderer>();
            foreach (var imagen in imagenes)
                if (imagen.transform != transform || imagenes.Length == 1) caja.Encapsulate(imagen.bounds);
            caja.center += origen - transform.position;
            caja.Expand(new Vector3(Mathf.Abs(amplitud.x) * 2, Mathf.Abs(amplitud.y) * 2, 0));
            return caja;
        }
    }

    public void Configurar(Collider2D caja)
    {
        plataforma = caja;
        origen = transform.position;
        ultimaPosicion = origen;
    }

    public void ConfigurarMovimiento(Vector2 nuevaAmplitud, float nuevaFrecuencia, float nuevaFase = 0f)
    {
        origen = transform.position;
        ultimaPosicion = origen;
        amplitud = nuevaAmplitud;
        frecuencia = Mathf.Max(0f, nuevaFrecuencia);
        fase = nuevaFase;
        conMovimiento = amplitud.sqrMagnitude > 0.0001f && frecuencia > 0f;
    }

    private void FixedUpdate()
    {
        if (conMovimiento && !SesionJuego.EnPausa && Time.timeScale > 0f)
        {
            float t = Time.time * frecuencia + fase;
            Vector3 destino = origen + new Vector3(
                Mathf.Sin(t) * amplitud.x,
                Mathf.Cos(t * 1.4f) * amplitud.y,
                0f);
            Vector3 delta = destino - ultimaPosicion;
            transform.position = destino;
            ultimaPosicion = destino;

            if (plataforma == null) return;
            if (delta.sqrMagnitude > 0f)
                ArrastrarJugadoresEncima(delta);
        }

        registrados.RemoveWhere(b => b == null || !b.gameObject.activeInHierarchy);
        foreach (var bala in Bullet.Activas)
        {
            if (bala == null || bala.gameObject.scene != gameObject.scene || !registrados.Add(bala)) continue;
            foreach (var caja in bala.GetComponentsInChildren<Collider2D>(true))
                if (caja.enabled && caja.gameObject.activeInHierarchy) Physics2D.IgnoreCollision(plataforma, caja, true);
        }
    }

    private void ArrastrarJugadoresEncima(Vector3 delta)
    {
        Bounds sup = plataforma.bounds;
        foreach (var go in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (go == null || !go.activeInHierarchy || go.scene != gameObject.scene) continue;
            if (!go.TryGetComponent(out Collider2D col) || !go.TryGetComponent(out Rigidbody2D rb)) continue;
            if (!rb.simulated || rb.linearVelocity.y > 0.4f) continue;
            Bounds pj = col.bounds;
            bool sobreX = pj.max.x >= sup.min.x + .05f && pj.min.x <= sup.max.x - .05f;
            bool sobreY = Mathf.Abs(pj.min.y - sup.max.y) <= .16f;
            if (sobreX && sobreY)
                go.transform.position += new Vector3(delta.x, Mathf.Max(0f, delta.y), 0f);
        }
    }
}
