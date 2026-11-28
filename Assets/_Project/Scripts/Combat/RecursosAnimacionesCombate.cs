using UnityEngine;

[CreateAssetMenu(menuName = "Combate/Animaciones por fotogramas")]
public sealed class RecursosAnimacionesCombate : ScriptableObject
{
    public RuntimeAnimatorController mateo;
    public RuntimeAnimatorController parry;
    public RuntimeAnimatorController cellRojo;
    public RuntimeAnimatorController cellMorado;
    public static RecursosAnimacionesCombate Cargar() => Resources.Load<RecursosAnimacionesCombate>("AnimacionesCombate");
}
