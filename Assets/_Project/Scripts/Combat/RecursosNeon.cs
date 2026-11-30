using UnityEngine;
[CreateAssetMenu(menuName="Torneo/Proyectiles animados")]
public sealed class RecursosNeon : ScriptableObject {
 public RuntimeAnimatorController[] controladores;
 public Sprite[] iniciales;
 public Sprite[] gigantes, impactoGigante;
 [System.Serializable] public struct Contorno {public Sprite sprite;public Vector2[] puntos;}
 public Contorno[] contornos;
 private readonly System.Collections.Generic.Dictionary<Sprite,Vector2[]> bordes = new System.Collections.Generic.Dictionary<Sprite,Vector2[]>();
 public Vector2[] Silueta(Sprite sprite)
 {
     if (sprite == null) return null;
     if (bordes.Count == 0 && contornos != null)
         foreach (var c in contornos) if (c.sprite != null) bordes[c.sprite] = c.puntos;
     if (!bordes.TryGetValue(sprite, out var puntos)) bordes[sprite] = puntos = sprite.vertices;
     return puntos;
 }
 private static RecursosNeon instancia;
 public static RecursosNeon Cargar()
 {
     if (instancia == null) instancia = Resources.Load<RecursosNeon>("Neon2026");
     return instancia;
 }
}
