using System.Collections.Generic;
using UnityEngine;

// Datos de geometría obtenidos de los píxeles visibles. No modifica las imágenes originales.
public sealed class EnvolventesRobotDiddy : ScriptableObject
{
    public Sprite[] dibujos;
    public Bounds[] siluetas;
    public Bounds[] franjas;
    public const int FranjasPorDibujo = 24;
    private Dictionary<Sprite, Bounds> mapa;
    public Bounds Obtener(Sprite dibujo)
    {
        if (mapa == null)
        {
            mapa = new Dictionary<Sprite, Bounds>();
            for (int i = 0; i < dibujos.Length; i++) mapa[dibujos[i]] = siluetas[i];
        }
        return mapa.TryGetValue(dibujo, out var caja) ? caja : dibujo.bounds;
    }
    public IEnumerable<Bounds> Bandas(Sprite dibujo)
    {
        int indice = System.Array.IndexOf(dibujos, dibujo);
        if (indice < 0 || franjas == null || franjas.Length != dibujos.Length * FranjasPorDibujo)
        { yield return Obtener(dibujo); yield break; }
        for (int i = 0; i < FranjasPorDibujo; i++)
        {
            Bounds franja = franjas[indice * FranjasPorDibujo + i];
            if (franja.size.sqrMagnitude > 0) yield return franja;
        }
    }
}
