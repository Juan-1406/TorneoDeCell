using UnityEngine;
// Barrido de la silueta visible contra Ground; no modifica las hitboxes de combate.
public static class ContactoSueloProyectil {
 private static readonly RaycastHit2D[] impactos=new RaycastHit2D[16];
 public static bool Barrer(SpriteRenderer imagen,Vector2 avance,out RaycastHit2D contacto){
  contacto=default;if(imagen==null||imagen.sprite==null||avance.sqrMagnitude<.000001f)return false;
  var datos=RecursosNeon.Cargar();if(datos==null)return false;var puntos=datos.Silueta(imagen.sprite);if(puntos==null)return false;
  float menor=float.PositiveInfinity;int mask=LayerMask.GetMask("Ground");
  foreach(var punto in puntos){Vector2 local=punto;if(imagen.flipX)local.x=-local.x;if(imagen.flipY)local.y=-local.y;Vector2 origen=imagen.transform.TransformPoint(local);
   int cantidad=Physics2D.RaycastNonAlloc(origen,avance.normalized,impactos,avance.magnitude+.001f,mask);
   for(int k=0;k<cantidad;k++){var hit=impactos[k];
    if(hit.collider.isTrigger||Vector2.Dot(hit.normal,avance)>=0||hit.distance>=menor)continue;
    menor=hit.distance;contacto=hit;
   }
  }return contacto.collider!=null;
 }
}
