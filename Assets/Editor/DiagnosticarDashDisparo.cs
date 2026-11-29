using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;

public static class DiagnosticarDashDisparo
{
    private static readonly BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run() => Ejecutar("Logs/DashDisparoDiagnostico", Recorrido);
    private static IEnumerator Recorrido()
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta");
        SceneManager.LoadScene("Level2_PadrePasta"); yield return null; yield return null;
        Object.FindFirstObjectByType<PadrePasta>().enabled=false;
        var jugador=GameObject.FindGameObjectWithTag("Player");
        var mover=jugador.GetComponent<PlayerMovement>();
        var disparo=jugador.GetComponent<PlayerShooting>();
        var visual=jugador.GetComponent<MateoSpriteAnimator>();
        disparo.enabled=false;
        jugador.GetComponent<Rigidbody2D>().position=new Vector2(-3f,-3.14f);
        yield return new WaitForSeconds(.2f);
        typeof(PlayerMovement).GetProperty("DireccionDisparo").SetValue(mover,Vector2.right);
        typeof(PlayerMovement).GetField("direccionMirada",Privado).SetValue(mover,1f);
        typeof(PlayerShooting).GetMethod("Disparar",Privado).Invoke(disparo,null);
        var bala=Object.FindFirstObjectByType<Bullet>();
        var flash=((SpriteRenderer)typeof(MateoSpriteAnimator).GetField("destello",Privado).GetValue(visual)).transform;
        Vector3 origenJugador=jugador.transform.position, origenBala=bala.transform.position, origenFlash=flash.position;
        typeof(PlayerMovement).GetField("direccionDash",Privado).SetValue(mover,1f);
        mover.StartCoroutine("Dash");
        yield return new WaitForSeconds(.08f);
        Vector3 pasoJugador=jugador.transform.position-origenJugador, pasoBala=bala.transform.position-origenBala;
        var parametros=new object[]{Vector2.right,Vector2.zero};
        var pose=(Sprite)typeof(MateoSpriteAnimator).GetMethod("SeleccionarPose",Privado).Invoke(visual,parametros);
        Check(bala.transform.parent==null,"La bala ya es independiente de la jerarquía de Mateo");
        Debug.Log($"DIAGNÓSTICO DASH: velocidad bala={bala.GetComponent<Rigidbody2D>().linearVelocity}, jugador={jugador.GetComponent<Rigidbody2D>().linearVelocity}; delta jugador={pasoJugador}; delta bala={pasoBala}; delta destello={flash.position-origenFlash}; sprite visible={jugador.GetComponent<SpriteRenderer>().sprite.name}; pose base fuera del dash={pose.name}");
        Check((flash.position-origenFlash).sqrMagnitude<.0001f,"El destello permanece en su origen de mundo después de disparar");
        Check(bala.GetComponent<Rigidbody2D>().linearVelocity.x>18f,"La bala mantiene una rapidez fija superior al dash");
        yield return Capturar("Dash-corregido",1280,720);
    }
}
