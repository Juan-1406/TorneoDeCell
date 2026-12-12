using UnityEngine;

// El mirador reutiliza la pared y la reja continuas del propio fondo, con sus píxeles,
// perspectiva e iluminación. No genera un panel rectangular ni una baranda ajena al escenario.
public sealed class BalconRenato : MonoBehaviour
{
    private GameObject decorado;
    private Sprite concreto;
    private SpriteMask mascara;
    public Vector3 Apoyo { get; private set; }
    public int OrdenBaranda { get; private set; }
    public bool Retirado { get; private set; }

    internal void Preparar(SpriteRenderer fondo, SpriteRenderer jefe)
    {
        if (decorado != null || fondo == null || fondo.sprite == null) return;
        Bounds b = fondo.bounds;
        // Coronación del muro, detrás de la reja existente; la pared lo conecta con la cancha.
        Apoyo = new Vector3(Mathf.Clamp(jefe.transform.position.x, b.min.x + b.size.x * .2f,
            b.max.x - b.size.x * .2f), b.min.y + b.size.y * .56f, jefe.transform.position.z);
        decorado = new GameObject("Mirador sobre el muro original");
        decorado.transform.SetParent(fondo.transform, false);
        Sprite original = fondo.sprite;
        Rect r = original.rect;
        concreto = Sprite.Create(original.texture, new Rect(r.x, r.y, r.width, r.height * .605f),
            new Vector2(.5f, 0), original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        concreto.name = "Muro y reja continuos originales";

        OrdenBaranda = jefe.sortingOrder + 1;
        var frente = new GameObject("Reja y muro del escenario", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        frente.transform.SetParent(decorado.transform, false);
        frente.transform.localPosition = new Vector3(original.bounds.center.x, original.bounds.min.y, 0);
        frente.sprite = concreto; frente.color = fondo.color; frente.sharedMaterial = fondo.sharedMaterial;
        frente.sortingLayerID = jefe.sortingLayerID; frente.sortingOrder = OrdenBaranda;

        var ventana = new GameObject("Oclusión de retirada detrás del muro", typeof(SpriteMask));
        ventana.transform.SetParent(decorado.transform, false);
        ventana.transform.position = new Vector3(b.center.x, Apoyo.y, Apoyo.z);
        mascara = ventana.GetComponent<SpriteMask>(); mascara.sprite = concreto;
        // La máscara sólo afecta al actor por encima del muro; no recorta otros personajes.
        ventana.transform.localScale = new Vector3(1, 2, 1);
        mascara.isCustomRangeActive = true;
        mascara.frontSortingLayerID = mascara.backSortingLayerID = jefe.sortingLayerID;
        mascara.frontSortingOrder = jefe.sortingOrder; mascara.backSortingOrder = jefe.sortingOrder - 1;
        Retirado = false;
    }
    internal void OcultarContacto() { Retirado = true; if (mascara != null) mascara.enabled = false; }
    internal void MostrarContacto()
    {
        if (decorado != null) decorado.SetActive(true);
        Retirado = false; if (mascara != null) mascara.enabled = true;
    }
    internal void RetirarDelCombate()
    {
        OcultarContacto();
        if (decorado != null) decorado.SetActive(false);
    }
    private void OnDestroy()
    {
        if (decorado != null) Destroy(decorado);
        if (concreto != null) Destroy(concreto);
    }
}
