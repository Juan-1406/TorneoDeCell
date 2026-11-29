using UnityEngine;
[CreateAssetMenu(menuName="Torneo/Proyectiles animados")]
public sealed class RecursosNeon : ScriptableObject {
 public RuntimeAnimatorController[] controladores;
 public Sprite[] iniciales;
 public Sprite[] gigantes, impactoGigante;
 [System.Serializable] public struct Contorno {public Sprite sprite;public Vector2[] puntos;}
 public Contorno[] contornos;
 public Vector2[] Silueta(Sprite sprite){if(contornos!=null)foreach(var c in contornos)if(c.sprite==sprite)return c.puntos;return null;}
 public static RecursosNeon Cargar()=>Resources.Load<RecursosNeon>("Neon2026");
}
