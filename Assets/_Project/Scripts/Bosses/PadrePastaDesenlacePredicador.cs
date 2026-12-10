using System.Collections;
using UnityEngine;

public sealed partial class PadrePasta
{
    internal bool FinalizandoPredicador { get; private set; }
    private MateoSpriteAnimator animadorFinal;
    private AnimacionAccionesMateo accionesFinal;
    private SpriteRenderer reposoFinal;
    private bool imagenFinalAntes;
    private bool animadorFinalAntes, accionesFinalAntes, mateoAsentadoFinal;

    private bool ComenzarFinalPredicador()
    {
        if (FinalizandoPredicador) return true;
        if (!SegundaFaseActiva || presentacionProcesion == null) return false;
        FinalizandoPredicador = EnTransicion = true;
        StopAllCoroutines(); LimpiarAtaques(); escudo.Reiniciar();
        expuestoHasta = 0; RecuperandoPredicador = false; ApoyoOportunidad = null;
        AmenazasSimultaneas = 0; cambiandoApoyos = fraseEnCurso = false;
        vida.Invulnerable = true; GetComponent<Collider2D>().enabled = false;
        foreach (var p in plataformas) p.DetenerCombate();
        // Incluye las balas del jugador para que no atraviesen al personaje durante el gag.
        foreach (var bala in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            if (bala.gameObject.scene == gameObject.scene) { bala.gameObject.SetActive(false); Destroy(bala.gameObject); }
        var rb = jugador.GetComponent<Rigidbody2D>(); float vertical = rb.linearVelocity.y;
        BloquearDuranteCambio(); AvisoPatron?.Invoke("");
        // Conserva la caída física: un último disparo en el aire no congela a Mateo sobre el muelle.
        rb.simulated = simulacionAntes; rb.linearVelocity = new Vector2(0, vertical);
        presentacionProcesion.ComenzarDesenlace();
        espectaculo.Cerrar(artePredicador.cierreComico);
        StartCoroutine(FinalPredicador());
        return true;
    }

    private IEnumerator FinalPredicador()
    {
        const float duracion = 4.2f;
        for (float t = 0; t < duracion; t += Time.deltaTime)
        {
            if (SesionJuego.EnPausa || Time.timeScale == 0) { yield return null; continue; }
            AsentarMateoDesenlace();
            int paso = t < 1.25f ? 0 : t < 2.65f ? 1 : 2;
            pose = artePredicador.desenlace != null && artePredicador.desenlace.Length == 3 ? artePredicador.desenlace[paso] : artePredicador.gestos[3];
            presentacionProcesion.Desenlace(t);
            yield return null;
        }
        // LevelManager recibe una sola muerte y conserva la autoridad sobre resultados y Revancha.
        // No restaurar controles aquí: FinalizarCombate los deja desactivados.
        EnTransicion = false;
        vida.ConfirmarMuerte();
    }

    private void AsentarMateoDesenlace()
    {
        if (mateoAsentadoFinal || jugador == null) return;
        var rb = jugador.GetComponent<Rigidbody2D>(); var caja = jugador.GetComponent<Collider2D>();
        var suelo = Physics2D.Raycast(new Vector2(caja.bounds.center.x, caja.bounds.min.y + .03f), Vector2.down, .07f,
            1 << LayerMask.NameToLayer("Ground"));
        if (rb.simulated && (Mathf.Abs(rb.linearVelocity.y) > .05f || suelo.collider == null || suelo.point.y > caja.bounds.min.y + .02f)) return;
        rb.linearVelocity = Vector2.zero; rb.simulated = false; mateoAsentadoFinal = true;
        if (artePredicador.reposoMateoCierre == null) return;
        animadorFinal = jugador.GetComponent<MateoSpriteAnimator>(); animadorFinalAntes = animadorFinal.enabled;
        animadorFinal.enabled = false;
        accionesFinal = jugador.GetComponent<AnimacionAccionesMateo>();
        if (accionesFinal != null) { accionesFinalAntes = accionesFinal.enabled; accionesFinal.enabled = false; }
        var imagen = jugador.GetComponent<SpriteRenderer>(); imagen.sprite = artePredicador.reposoMateoCierre;
        imagen.flipX = transform.position.x < jugador.transform.position.x;
        // La pose de reposo tiene otro recorte: alinear sus suelas con el contacto físico.
        reposoFinal = new GameObject("Mateo en reposo al cierre").AddComponent<SpriteRenderer>();
        reposoFinal.transform.SetParent(jugador.transform, false); reposoFinal.sprite = imagen.sprite;
        reposoFinal.sharedMaterial = imagen.sharedMaterial; reposoFinal.sortingLayerID = imagen.sortingLayerID;
        reposoFinal.sortingOrder = imagen.sortingOrder; reposoFinal.flipX = imagen.flipX;
        float piesLocales = (caja.bounds.min.y - jugador.transform.position.y) / jugador.transform.lossyScale.y;
        reposoFinal.transform.localPosition = Vector3.up * (piesLocales - imagen.sprite.bounds.min.y);
        imagenFinalAntes = imagen.enabled; imagen.enabled = false;
    }

    private void RestaurarActorDesenlace()
    {
        if (reposoFinal != null)
        {
            if (jugador != null) jugador.GetComponent<SpriteRenderer>().enabled = imagenFinalAntes;
            Destroy(reposoFinal.gameObject); reposoFinal = null;
        }
        if (animadorFinal != null) animadorFinal.enabled = animadorFinalAntes;
        if (accionesFinal != null) accionesFinal.enabled = accionesFinalAntes;
        animadorFinal = null; accionesFinal = null; mateoAsentadoFinal = false;
    }
}
