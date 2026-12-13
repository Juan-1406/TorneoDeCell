using UnityEngine;

[CreateAssetMenu(menuName = "Combate/Padre Predicador")]
public sealed class RecursosPadrePredicador : ScriptableObject
{
    public Sprite[] poses;
    public Sprite[] gestos;
    public Sprite[] desenlace;
    public Sprite reposoMateoCierre;
    public AudioClip cierreComico;
    public AudioClip avisoAmen, avisoCortina, avisoEco, premioParry;
    public Sprite montaje, atardecer, retrato;
    public Sprite cabina, carroIzquierdo, carroDerecho, cuerda;
    internal bool Listo => poses != null && poses.Length == 4 && montaje != null && atardecer != null && retrato != null &&
        cabina != null && carroIzquierdo != null && carroDerecho != null && cuerda != null && gestos != null && gestos.Length == 4;
}
