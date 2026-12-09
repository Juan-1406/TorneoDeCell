using UnityEngine;

[CreateAssetMenu(menuName = "Combate/Padre Predicador")]
public sealed class RecursosPadrePredicador : ScriptableObject
{
    public Sprite[] poses;
    public Sprite montaje, atardecer, retrato;
    internal bool Listo => poses != null && poses.Length == 4 && montaje != null && atardecer != null && retrato != null;
}
