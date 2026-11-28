using UnityEngine;

// Se añade únicamente a las notas creadas por Padre Pasta.
[RequireComponent(typeof(Bullet), typeof(SpriteRenderer))]
public sealed class VisualNotaPadrePasta : MonoBehaviour
{
    private Bullet nota;
    private SpriteRenderer imagen;
    private TrailRenderer estela;
    private VisualCombatePadrePasta efectos;
    private Rigidbody2D cuerpo;
    private float intervaloFragmentos, siguienteFragmento;
    private int fotogramaImpacto = -1;
    private Color colorBase;
    private Vector2 ultimaPosicion;
    private Vector3 ultimaEscala;
    private Quaternion ultimaRotacion;
    private Sprite ultimoSprite;
    private Color ultimoColor;
    private bool retirada;

    internal void Configurar(Material material, float duracion, VisualCombatePadrePasta visual, float frecuencia, Color tono)
    {
        nota = GetComponent<Bullet>();
        imagen = GetComponent<SpriteRenderer>();
        cuerpo = GetComponent<Rigidbody2D>();
        efectos = visual;
        colorBase = tono;
        intervaloFragmentos = frecuencia > 0f ? 1f / frecuencia : float.PositiveInfinity;
        siguienteFragmento = Time.time + intervaloFragmentos;
        estela = gameObject.AddComponent<TrailRenderer>();
        estela.sharedMaterial = material;
        estela.sortingOrder = imagen.sortingOrder - 1;
        estela.time = duracion;
        estela.minVertexDistance = .08f;
        estela.startWidth = .12f;
        estela.endWidth = 0f;
        estela.numCapVertices = 2;
        GuardarVisual();
    }

    private void LateUpdate()
    {
        Color color = nota.EsReflejable ? new Color(1f, .32f, .72f) : imagen.color;
        if (!nota.EsReflejable && imagen.color == Color.white) color = colorBase;
        color.a = .38f;
        estela.startColor = color;
        color.a = 0f;
        estela.endColor = color;
        GuardarVisual();
        if (Time.time >= siguienteFragmento)
        {
            siguienteFragmento = Time.time + intervaloFragmentos;
            color.a = .65f;
            efectos.Fragmento(transform.position, cuerpo.linearVelocity, color);
        }
    }

    private void GuardarVisual()
    {
        ultimaPosicion = transform.position;
        ultimaEscala = transform.lossyScale;
        ultimaRotacion = transform.rotation;
        ultimoSprite = imagen.sprite;
        ultimoColor = imagen.color;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (!isActiveAndEnabled) return;
        bool suelo = otro.gameObject.layer == LayerMask.NameToLayer("Ground");
        bool jugador = gameObject.layer == LayerMask.NameToLayer("EnemyBullet") &&
            otro.gameObject.layer == LayerMask.NameToLayer("Player");
        bool devuelta = gameObject.layer == LayerMask.NameToLayer("PlayerBullet") && otro.GetComponent<Health>() != null &&
            otro.gameObject.layer != LayerMask.NameToLayer("Player");
        if (devuelta) retirada = true;
        if (suelo || jugador) fotogramaImpacto = Time.frameCount;
        GuardarVisual();
    }

    private void OnDestroy()
    {
        // Desactivar el árbol del jefe antes de limpiarlo impide efectos al morir o recargar la escena.
        if (retirada || efectos == null || !efectos.Disponible) return;
        if (imagen != null) GuardarVisual();
        efectos.Desvanecer(ultimoSprite, ultimaPosicion, ultimaEscala, ultimaRotacion, ultimoColor);
        if (fotogramaImpacto == Time.frameCount)
            efectos.Impacto(ultimaPosicion, ultimoColor == Color.white ? colorBase : ultimoColor);
    }

    private void OnDisable()
    {
        // Destroy deshabilita el componente; SetActive(false) representa una retirada de combate.
        retirada |= !gameObject.activeSelf;
    }
}
