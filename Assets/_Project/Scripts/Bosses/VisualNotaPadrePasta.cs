using UnityEngine;

// Se añade únicamente a las notas creadas por Padre Pasta.
[RequireComponent(typeof(Bullet), typeof(SpriteRenderer))]
public sealed class VisualNotaPadrePasta : MonoBehaviour
{
    private Bullet nota;
    private SpriteRenderer imagen;
    private TrailRenderer estela;
    private bool impactoEmitido;

    internal void Configurar(Material material, float duracion)
    {
        nota = GetComponent<Bullet>();
        imagen = GetComponent<SpriteRenderer>();
        estela = gameObject.AddComponent<TrailRenderer>();
        estela.sharedMaterial = material;
        estela.sortingOrder = imagen.sortingOrder - 1;
        estela.time = duracion;
        estela.minVertexDistance = .08f;
        estela.startWidth = .12f;
        estela.endWidth = 0f;
        estela.numCapVertices = 2;
    }

    private void LateUpdate()
    {
        Color color = nota.EsReflejable ? new Color(1f, .32f, .72f) : imagen.color;
        if (!nota.EsReflejable && imagen.color == Color.white) color = new Color(.35f, .85f, 1f);
        color.a = .38f;
        estela.startColor = color;
        color.a = 0f;
        estela.endColor = color;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (impactoEmitido || !isActiveAndEnabled) return;
        bool suelo = otro.gameObject.layer == LayerMask.NameToLayer("Ground");
        bool jugador = gameObject.layer == LayerMask.NameToLayer("EnemyBullet") &&
            otro.gameObject.layer == LayerMask.NameToLayer("Player");
        if (!suelo && !jugador) return;
        impactoEmitido = true;
        FeedbackCombate.Emitir(this, nota.EsReflejable ? new Color(1f, .32f, .72f) : new Color(.35f, .85f, 1f), 3, .8f);
    }
}
