using UnityEngine;

[CreateAssetMenu(menuName = "Combate/Recursos finales de Renato")]
public sealed class RecursosRenatoFinal : ScriptableObject
{
    public Sprite[] moco, impacto, residuo, derrotaMateo;
    public Sprite[] gota, curva, nube, charco, burbuja, salpicar, cellRojo, cellMorado;
    public AudioClip lanzamiento, traslado, golpeMoco, golpeMano, transformacion, derrota,
        parryNormal, parryPerfecto, ambiente, musica, recogida;
    public AudioClip carraspeo, escupitajo;
    internal static RecursosRenatoFinal Cargar() => Resources.Load<RecursosRenatoFinal>("RenatoFinal");
}
