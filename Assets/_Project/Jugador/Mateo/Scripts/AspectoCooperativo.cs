using UnityEngine;

// Una sola paleta para el personaje animado, el selector y el retrato del HUD.
[CreateAssetMenu(menuName = "Torneo/Aspecto cooperativo")]
public sealed class AspectoCooperativo : ScriptableObject
{
    public Sprite pose;
    public Material rojo;
    public Material proyectilRojo;
    public Material victoriaRoja;
    public static AspectoCooperativo Cargar() => Resources.Load<AspectoCooperativo>("AspectoCooperativo");
}
