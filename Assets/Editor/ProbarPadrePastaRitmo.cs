using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarPadrePastaRitmo
{
    private const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    public static void Run() { PrepararPadrePastaVisuales.Preparar(); Ejecutar("Logs/PadrePastaRitmo", Recorrido); }
    public static void RunConRecursosDelProyecto() => Ejecutar("Logs/PadrePastaCompases", Recorrido);
    private static T Leer<T>(object o,string n)=>(T)(o.GetType().GetProperty(n,F)?.GetValue(o)??o.GetType().GetField(n,F).GetValue(o));
    private static object Llamar(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
    private static void Detener(PadrePasta p){p.StopAllCoroutines();Llamar(p,"LimpiarAtaques");MantenerTeclas();}
    private static Bullet[] Notas()=>Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None);
    private static void Colocar(GameObject jugador,float x,float pies)
    {
        var rb=jugador.GetComponent<Rigidbody2D>();var c=jugador.GetComponent<Collider2D>();
        rb.position=new Vector2(x,pies-(c.bounds.min.y-rb.position.y));rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
    }
    private static IEnumerator Esperar(Func<bool> condicion,string mensaje,float segundos=6f)
    {
        float limite=Time.realtimeSinceStartup+segundos;
        while(!condicion()&&Time.realtimeSinceStartup<limite)yield return null;
        if(!condicion())yield return Capturar("Fallo-ritmo",1280,720);
        Check(condicion(),mensaje);
    }
    private static IEnumerator Recorrido()
    {
        SesionJuego.Reiniciar();PermitirReintento("Level2_PadrePasta");SceneManager.LoadScene("Level2_PadrePasta");
        yield return null;yield return null;
        var padre=Object.FindFirstObjectByType<PadrePasta>();Detener(padre);
        var jugador=GameObject.FindGameObjectWithTag("Player");var salud=jugador.GetComponent<Health>();salud.Invulnerable=true;
        var rb=jugador.GetComponent<Rigidbody2D>();var caja=jugador.GetComponent<Collider2D>();var movimiento=jugador.GetComponent<PlayerMovement>();
        Colocar(jugador,-9f,-4.13f);
        yield return new WaitForSeconds(8.2f);
        var plataformas=Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p=>p.name).ToArray();
        foreach(var p in plataformas)
        {
            Colocar(jugador,p.transform.position.x,p.GetComponent<Collider2D>().bounds.max.y+.02f);
            yield return new WaitForSeconds(.18f);
            float relativo=rb.position.x-p.transform.position.x,errorX=0,errorY=0,minY=p.transform.position.y,maxY=minY;
            bool apoyo=true;
            for(float t=0;t<4.4f;t+=Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                errorX=Mathf.Max(errorX,Mathf.Abs(rb.position.x-p.transform.position.x-relativo));
                errorY=Mathf.Max(errorY,Mathf.Abs(caja.bounds.min.y-p.GetComponent<Collider2D>().bounds.max.y));
                minY=Mathf.Min(minY,p.transform.position.y);maxY=Mathf.Max(maxY,p.transform.position.y);
                apoyo &= Leer<bool>(movimiento,"EnSueloVisual");
            }
            if(maxY-minY<=.28f || !apoyo || errorY>=.08f)
            {
                Debug.Log("APOYO_VERTICAL: "+p.name+" min="+minY+" max="+maxY+" pies="+caja.bounds.min.y+
                    " superficie="+p.GetComponent<Collider2D>().bounds.max.y+" apoyo="+typeof(PlayerMovement).GetProperty("PlataformaActual",F).GetValue(movimiento)+
                    " activo="+movimiento.isActiveAndEnabled+" jugadorPlataforma="+Leer<PlayerMovement>(p,"jugador")+" error="+errorX+","+errorY);
                yield return Capturar("Apoyo-vertical-fallido",1280,720);
            }
            Check(maxY-minY>.28f,"La plataforma cambia realmente de altura: "+p.name+"; recorrido="+(maxY-minY));
            Check(apoyo&&errorX<.08f&&errorY<.08f,"Mateo conserva apoyo horizontal y vertical en "+p.name+"; errores="+errorX+","+errorY);
            Llamar(p,"Fijar",.6f);
            yield return new WaitForSeconds(.15f);
            Check(Leer<bool>(movimiento,"EnSueloVisual"),"Detener el apoyo antes de un aviso no provoca un salto involuntario");
            yield return Tecla(Key.W);yield return new WaitForSeconds(.12f);
            Check(!Leer<bool>(movimiento,"EnSueloVisual"),"El salto abandona el apoyo vertical sin volver a pegarse");
            yield return Tecla(Key.W);
            Check(Leer<int>(movimiento,"saltosAereosRestantes")==0,"Se conserva exactamente un salto aéreo en "+p.name);
            Colocar(jugador,-9f,-4.13f);yield return new WaitForSeconds(.2f);
        }
        yield return Esperar(() => plataformas[0].transform.position.y < -2.95f,
            "El ascensor vuelve a pasar por el nivel bajo sin pasajero", 7f);
        var sobrecarga=plataformas[2];
        Colocar(jugador,sobrecarga.transform.position.x,sobrecarga.GetComponent<Collider2D>().bounds.max.y+.02f);
        yield return new WaitForSeconds(2.65f);
        Check(Leer<bool>(sobrecarga,"SolicitaSobrecarga"),"Permanecer sobre el apoyo derecho solicita una sobrecarga al director");
        Colocar(jugador,-7.5f,-4.13f);yield return new WaitForSeconds(.15f);
        yield return Capturar("Plataformas-en-recorridos",1280,720);

        float radioAntes=.19f;
        var celeste=(Bullet)Llamar(padre,"Lanzar",Leer<Sprite>(padre,"notaCeleste"),new Vector2(2,1),Vector2.left,10f,1,2f);
        typeof(Bullet).GetProperty("PermiteParry",F).SetValue(celeste,false);
        yield return null;
        float radioReal=celeste.GetComponent<CircleCollider2D>().radius*Mathf.Abs(celeste.transform.lossyScale.x);
        Check(Mathf.Abs(radioReal-radioAntes*.8f)<.002f,"Las notas y su núcleo se reducen un 20%, manteniendo el arte animado");
        yield return Capturar("Tamano-intermedio-notas",1280,720);
        Detener(padre);yield return null;
        padre.StartCoroutine((IEnumerator)Llamar(padre,"NotaHorizontal",false));
        yield return Esperar(()=>Notas().Length>0,"Sale la nota lateral acelerada");
        Check(Notas().All(n=>Mathf.Abs(n.GetComponent<Rigidbody2D>().linearVelocity.magnitude-12f)<.01f),"Las notas laterales viajan a 12 unidades/s");
        Detener(padre);yield return null;
        Colocar(jugador,-7.5f,-4.13f);yield return new WaitForSeconds(.15f);
        padre.StartCoroutine((IEnumerator)Llamar(padre,"CaidaParlante"));
        float inicio=Time.time;
        yield return Esperar(()=>Notas().Length>0,"El parlante suspendido aterriza y libera ondas");
        Check(Time.time-inicio<1.3f&&Notas().All(n=>Mathf.Abs(n.GetComponent<Rigidbody2D>().linearVelocity.magnitude-9f)<.01f),
            "La caída tarda 1,2 s con aviso y sus ondas viajan a 9 unidades/s");
        Detener(padre);yield return null;

        // Respuesta completa al nuevo patrón mediante teclado real, con Mateo vulnerable.
        salud.RestaurarVida(salud.VidaMaxima);Colocar(jugador,-9f,-4.13f);yield return new WaitForSeconds(.15f);
        padre.StartCoroutine((IEnumerator)Llamar(padre,"Contrapunto"));
        yield return Esperar(()=>Notas().Any(),"La síncopa anuncia y lanza su primera nota baja");
        var baja=Notas().Single();int primera=baja.GetInstanceID();
        yield return Esperar(()=>baja!=null&&baja.transform.position.x-caja.bounds.max.x<3.8f,"La primera nota llega a distancia de salto");
        yield return Tecla(Key.W);
        yield return Esperar(()=>Leer<bool>(movimiento,"EnSueloVisual"),"Mateo aterriza antes de la nota alta");
        MantenerTeclas(Key.S);
        yield return Esperar(()=>Notas().Any(n=>n.GetInstanceID()!=primera&&n.transform.position.y>-3f),"La segunda nota cruza a la altura anunciada de agacharse");
        var alta=Notas().First(n=>n.GetInstanceID()!=primera&&n.transform.position.y>-3f);
        yield return Esperar(()=>alta==null||alta.transform.position.x<caja.bounds.min.x-.3f,"La nota alta pasa sobre Mateo agachado");
        yield return Esperar(()=>Notas().Any(n=>n.transform.position.y<-3.5f&&n.GetInstanceID()!=primera),"Llega el tercer tiempo bajo de la síncopa");
        var ultima=Notas().First(n=>n.transform.position.y<-3.5f&&n.GetInstanceID()!=primera);
        yield return Esperar(()=>ultima!=null&&ultima.transform.position.x-caja.bounds.max.x<3.8f,"La última nota llega a distancia de salto");
        yield return Tecla(Key.W);
        yield return Capturar("Sincopa-baja-alta-baja",1280,720);
        yield return Esperar(()=>!Notas().Any(),"Termina la síncopa completa");
        Check(salud.VidaActual==salud.VidaMaxima,"La secuencia baja-alta-baja se esquiva sin daño, dash ni parry");
        Detener(padre);
        salud.Invulnerable = true;
        Colocar(jugador, -7.5f, -4.13f);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "RedobleMicrofono"));
        var notasRedoble = new System.Collections.Generic.HashSet<int>();
        int rosas = 0;
        for (float fin = Time.time + 6f; Time.time < fin;)
        {
            foreach (var nota in Notas())
                if (notasRedoble.Add(nota.GetInstanceID()) && nota.EsReflejable) rosas++;
            if (notasRedoble.Count >= 3) break;
            yield return null;
        }
        Check(notasRedoble.Count == 3 && rosas == 1, "El redoble emite tres notas y solo la última admite parry");
        Detener(padre); yield return null;
        padre.StartCoroutine((IEnumerator)Llamar(padre, "ReboteDeBorde"));
        yield return Esperar(() => Notas().Any(), "El ida y vuelta emite desde el primer borde");
        float sentido = Mathf.Sign(Notas().First().GetComponent<Rigidbody2D>().linearVelocity.x);
        yield return Esperar(() => Notas().Any(n => n.GetComponent<Rigidbody2D>().linearVelocity.x * sentido < 0),
            "El segundo golpe del ida y vuelta sale en sentido opuesto");
        Detener(padre);
    }
}
