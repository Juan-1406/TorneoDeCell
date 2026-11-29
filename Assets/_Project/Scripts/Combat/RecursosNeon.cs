using UnityEngine;
[CreateAssetMenu(menuName="Torneo/Proyectiles animados")]
public sealed class RecursosNeon : ScriptableObject {
 public RuntimeAnimatorController[] controladores;
 public Sprite[] iniciales;
 public Sprite[] gigantes, impactoGigante;
 public static RecursosNeon Cargar()=>Resources.Load<RecursosNeon>("Neon2026");
}
