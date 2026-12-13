using UnityEngine;

public sealed class ImpactoSpriteDiddy : MonoBehaviour
{
    private Sprite[] cuadros;
    private SpriteRenderer imagen;
    private float inicio, fps;
    private int primerCuadro;
    public static void Crear(Vector3 punto, Sprite[] cuadros, int orden, float fps, int primerCuadro = 0)
    {
        if (cuadros == null || primerCuadro >= cuadros.Length) return;
        fps = Mathf.Max(1f,fps);
        var go = new GameObject("Ruptura del objeto del reality");
        go.transform.position = punto;
        var efecto = go.AddComponent<ImpactoSpriteDiddy>();
        efecto.cuadros = cuadros;
        efecto.fps = fps;
        efecto.primerCuadro = primerCuadro;
        efecto.inicio = Time.time;
        efecto.imagen = go.AddComponent<SpriteRenderer>();
        efecto.imagen.sortingOrder = orden;
        efecto.imagen.sprite = cuadros[primerCuadro];
        go.transform.localScale = Vector3.one*(.95f/cuadros[primerCuadro].bounds.size.x);
        Destroy(go,(cuadros.Length-primerCuadro)/fps);
    }
    private void Update()
    {
        int cuadro = Mathf.Min(cuadros.Length-1,primerCuadro+Mathf.FloorToInt((Time.time-inicio)*fps));
        imagen.sprite = cuadros[cuadro];
    }
}
