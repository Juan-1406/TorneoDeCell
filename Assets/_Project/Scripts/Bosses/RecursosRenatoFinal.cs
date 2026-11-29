using UnityEngine;

[CreateAssetMenu(menuName = "Combate/Recursos finales de Renato")]
public sealed class RecursosRenatoFinal : ScriptableObject
{
    public Sprite[] moco, impacto, residuo, derrotaMateo;
    public AudioClip lanzamiento, traslado, golpeMoco, golpeMano, transformacion, derrota,
        parryNormal, parryPerfecto, ambiente, musica, recogida;
    internal static RecursosRenatoFinal Cargar() => Resources.Load<RecursosRenatoFinal>("RenatoFinal");
}
