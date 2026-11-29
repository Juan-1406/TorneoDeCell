using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Combate/Puntos de disparo de Mateo")]
public sealed class PuntosDisparoMateo : ScriptableObject
{
    [Serializable] public struct Cuadro { public Sprite sprite; public Vector2 boca; }
    public Cuadro[] cuadros;
    public bool Intentar(Sprite sprite, out Vector2 boca)
    {
        if (cuadros != null)
            foreach (var cuadro in cuadros)
                if (cuadro.sprite == sprite) { boca = cuadro.boca; return true; }
        boca = Vector2.zero; return false;
    }
}
