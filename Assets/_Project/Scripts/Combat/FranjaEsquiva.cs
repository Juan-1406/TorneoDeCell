using UnityEngine;

// La franja se calcula desde las dos posturas reales; el proyectil no sigue la cabeza al agacharse.
internal static class FranjaEsquiva
{
    internal static float AlturaAlta(float piso, PlayerMovement jugador) => piso +
        (jugador.AlturaVulnerableDePie + jugador.AlturaVulnerableAgachado) * .5f;

    internal static float RadioAlto(PlayerMovement jugador) =>
        (jugador.AlturaVulnerableDePie - jugador.AlturaVulnerableAgachado) * .28f;

    internal static float Piso(Transform jugador)
    {
        foreach (var impacto in Physics2D.RaycastAll(jugador.position, Vector2.down, 40f, LayerMask.GetMask("Ground")))
            if (!impacto.collider.isTrigger) return impacto.point.y;
        return jugador.GetComponent<Collider2D>().bounds.min.y;
    }

    // La circunferencia luminosa muestra el volumen de impacto, incluida su altura máxima.
    internal static void AjustarProyectil(Bullet bala, float radio)
    {
        if (!bala.TryGetComponent(out CircleCollider2D colision) || !bala.TryGetComponent(out SpriteRenderer imagen)) return;
        float diametroVisual = Mathf.Max(imagen.bounds.size.x, imagen.bounds.size.y);
        if (diametroVisual > .001f) bala.transform.localScale *= 2f * radio / diametroVisual;
        colision.offset = Vector2.zero;
        colision.radius = radio / Mathf.Abs(bala.transform.lossyScale.x);
        Transform existente = bala.transform.Find("Contorno del proyectil");
        var borde = existente != null ? existente.GetComponent<SpriteRenderer>() :
            new GameObject("Contorno del proyectil").AddComponent<SpriteRenderer>();
        if (existente == null) borde.transform.SetParent(bala.transform, false);
        borde.sprite = FeedbackCombate.Aro;
        borde.sharedMaterial = imagen.sharedMaterial;
        borde.sortingLayerID = imagen.sortingLayerID;
        borde.sortingOrder = imagen.sortingOrder - 1;
        borde.color = new Color(1f, .83f, .38f, .75f);
        float escala = colision.radius * 64f / 30f;
        borde.transform.localScale = Vector3.one * escala;
    }
}
