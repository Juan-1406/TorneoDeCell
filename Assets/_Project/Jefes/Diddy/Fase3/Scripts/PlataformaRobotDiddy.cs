using System.Collections.Generic;
using UnityEngine;

// Only these phase-three platforms ignore bullets; Ground and other levels retain
// their existing matrix. Players still stand/jump through the one-way effector.
[DisallowMultipleComponent]
public sealed class PlataformaRobotDiddy : MonoBehaviour
{
    private Collider2D plataforma;
    private readonly HashSet<Bullet> registrados=new HashSet<Bullet>();
    public void Configurar(Collider2D caja)=>plataforma=caja;
    private void FixedUpdate()
    {
        registrados.RemoveWhere(b=>b==null||!b.gameObject.activeInHierarchy);
        foreach(var bala in Bullet.Activas)
        {
            if(bala==null||bala.gameObject.scene!=gameObject.scene||!registrados.Add(bala))continue;
            foreach(var caja in bala.GetComponentsInChildren<Collider2D>(true))
                if(caja.enabled&&caja.gameObject.activeInHierarchy)Physics2D.IgnoreCollision(plataforma,caja,true);
        }
    }
}
