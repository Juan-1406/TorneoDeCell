using UnityEngine;

[CreateAssetMenu(menuName = "Combate/Arte animado de Padre Pasta")]
public sealed class RecursosPadrePastaVisuales : ScriptableObject
{
    public Sprite[] celestes, naranjas, rosadas, plataformas, lateral, suspendido;
    internal static RecursosPadrePastaVisuales Cargar() => Resources.Load<RecursosPadrePastaVisuales>("PadrePastaVisuales");
    internal Sprite[] Notas(int tipo) => tipo == 1 ? naranjas : tipo == 2 ? rosadas : celestes;
}
