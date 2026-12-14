using System.Collections.Generic;
using UnityEngine;

// Visual adapter only: the existing boss, Animator, damage and projectile systems remain authoritative.
[DisallowMultipleComponent]
public sealed class VisualModularRobotDiddy : MonoBehaviour
{
    private SpriteRenderer fuente, baseFija, torsoCompuesto;
    private Transform estructura;
    private readonly Dictionary<Sprite, Sprite> superiores = new Dictionary<Sprite, Sprite>();
    private Sprite dibujoBase;
    private float corte;
    private bool activo;
    public Transform Palma { get; private set; }
    public bool BaseSeparada => activo && baseFija != null && baseFija.enabled;

    public void Configurar(SpriteRenderer original, Sprite neutral, float alturaBase)
    {
        if (estructura != null)
        {
            activo = dibujoBase != null;
            estructura.gameObject.SetActive(activo);
            return;
        }
        fuente = original;
        corte = alturaBase;
        estructura = Nodo("RobotDiddy", transform);
        baseFija = Nodo("Base", estructura).gameObject.AddComponent<SpriteRenderer>();
        torsoCompuesto = Nodo("Torso", estructura).gameObject.AddComponent<SpriteRenderer>();
        var cabina = Nodo("Cabina", estructura); Nodo("Diddy", cabina);
        var izquierdo = Nodo("BrazoIzquierdo", estructura); Nodo("ManoIzquierda", izquierdo);
        var derecho = Nodo("BrazoDerecho", estructura); Nodo("ManoDerecha", derecho);
        foreach (string nombre in new[] { "Lanzamisiles", "Tragamonedas", "NucleoEnergia", "Ruleta", "Hitboxes", "EfectosVisuales" })
            Nodo(nombre, estructura);
        Palma = Nodo("PalmaFichas", Nodo("PuntosDeDisparo", estructura));
        // Only the wholly visible mounting plate can be separated without inventing hidden artwork.
        dibujoBase = RecortarGeometria(neutral, false);
        baseFija.sprite = dibujoBase;
        activo = dibujoBase != null;
        estructura.gameObject.SetActive(activo);
    }

    private static Transform Nodo(string nombre, Transform padre)
    {
        var nodo = new GameObject(nombre).transform;
        nodo.SetParent(padre, false);
        return nodo;
    }

    // Copies geometry/UVs, not texture pixels. Original imported sprites and their resolution are untouched.
    private Sprite RecortarGeometria(Sprite original, bool superior)
    {
        if (original == null || original.packed) return null;
        var copia = Sprite.Create(original.texture, original.rect,
            original.pivot / original.rect.size, original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        copia.name = original.name + (superior ? "_TorsoCompuesto" : "_BaseFija");
        var b = original.bounds;
        float limite = Mathf.Clamp(corte, b.min.y + .01f, b.max.y - .01f);
        // One pixel of overlap avoids a transparent seam without completing any hidden surfaces.
        float y0 = superior ? limite - 1f / original.pixelsPerUnit : b.min.y;
        float y1 = superior ? b.max.y : limite;
        copia.OverrideGeometry(new[] { new Vector2(b.min.x, y0), new Vector2(b.max.x, y0),
            new Vector2(b.min.x, y1), new Vector2(b.max.x, y1) }, new ushort[] { 0, 2, 1, 2, 3, 1 });
        return copia;
    }

    public void ActualizarPalma(Vector2 mundo) { if (Palma != null) Palma.position = mundo; }

    public void MostrarCompuesto(bool destruccion)
    {
        if (!activo) return;
        estructura.gameObject.SetActive(!destruccion);
        fuente.enabled = destruccion;
    }

    private void LateUpdate()
    {
        if (!activo || fuente == null || !estructura.gameObject.activeSelf || fuente.sprite == null) return;
        if (!superiores.TryGetValue(fuente.sprite, out var dibujo))
        {
            dibujo = RecortarGeometria(fuente.sprite, true);
            superiores.Add(fuente.sprite, dibujo);
        }
        if (dibujo == null) { fuente.enabled = true; baseFija.enabled = torsoCompuesto.enabled = false; return; }
        fuente.enabled = false;
        torsoCompuesto.sprite = dibujo;
        CopiarApariencia(baseFija); CopiarApariencia(torsoCompuesto);
        // Never animate the root or mounting plate. The remaining artwork retains its authored transforms.
        baseFija.transform.localPosition = Vector3.zero;
        baseFija.transform.localRotation = Quaternion.identity;
        baseFija.transform.localScale = Vector3.one;
    }

    private void CopiarApariencia(SpriteRenderer destino)
    {
        destino.enabled = true; destino.sharedMaterial = fuente.sharedMaterial;
        destino.sortingLayerID = fuente.sortingLayerID; destino.sortingOrder = fuente.sortingOrder;
        destino.color = fuente.color; destino.flipX = fuente.flipX; destino.flipY = fuente.flipY;
    }

    public void Retirar()
    {
        activo = false;
        if (estructura != null) estructura.gameObject.SetActive(false);
        if (fuente != null) fuente.enabled = true;
    }

    private void OnDestroy()
    {
        if (estructura != null) Destroy(estructura.gameObject);
        if (dibujoBase != null) Destroy(dibujoBase);
        foreach (var dibujo in superiores.Values) if (dibujo != null) Destroy(dibujo);
    }
}
