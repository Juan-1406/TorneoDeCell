using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarPadrePastaArte
{
    private const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    public static void Run() { PrepararPadrePastaVisuales.Preparar(); Ejecutar("Logs/PadrePastaArte", Recorrido); }
    public static void RunConRecursosDelProyecto() => Ejecutar("Logs/PadrePastaArte", Recorrido);
    private static object Llamar(object o, string nombre, params object[] args) => o.GetType().GetMethod(nombre,F).Invoke(o,args);
    private static T Campo<T>(object o, string nombre) => (T)o.GetType().GetField(nombre,F).GetValue(o);
    private static void Detener(PadrePasta p) { p.StopAllCoroutines(); Llamar(p,"LimpiarAtaques"); }
    private static void Colocar(GameObject jugador, float x, float pies)
    {
        var rb = jugador.GetComponent<Rigidbody2D>(); var c = jugador.GetComponent<Collider2D>();
        rb.position = new Vector2(x,pies-(c.bounds.min.y-rb.position.y)); rb.linearVelocity = Vector2.zero; Physics2D.SyncTransforms();
    }
    internal static IEnumerator Recorrido()
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta");
        SceneManager.LoadScene("Level2_PadrePasta"); yield return null; yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>(); Detener(padre);
        var jugador = GameObject.FindGameObjectWithTag("Player"); jugador.GetComponent<Health>().Invulnerable = true;
        var rb = jugador.GetComponent<Rigidbody2D>();
        var arte = Resources.Load<RecursosPadrePastaVisuales>("PadrePastaVisuales");
        Check(arte != null && new[] {arte.celestes,arte.naranjas,arte.rosadas,arte.plataformas,arte.lateral,arte.suspendido}
            .All(a=>a.Length==8 && a.All(s=>s!=null)), "Los seis atlas tienen sus 48 cuadros importados y referenciados");
        yield return new WaitForSeconds(8.2f);
        var plataformas = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p=>p.name).ToArray();
        var fija = plataformas[0].GetComponent<SpriteRenderer>();
        Llamar(plataformas[0], "Fijar", .4f);
        yield return new WaitForFixedUpdate();
        var spriteFijo = fija.sprite; Bounds apoyo = plataformas[0].GetComponent<Collider2D>().bounds;
        yield return new WaitForSeconds(.18f);
        Check(fija.sprite != spriteFijo && plataformas[0].GetComponent<Collider2D>().bounds == apoyo,
            "El woofer sigue animado cuando se fija temporalmente la superficie física");
        foreach (var p in plataformas.Skip(1))
        {
            Check(p.GetComponent<Rigidbody2D>() != null, "El parlante " + p.name + " tiene movimiento físico");
            Colocar(jugador,p.transform.position.x,p.GetComponent<Collider2D>().bounds.max.y+.02f);
            yield return new WaitForSeconds(.2f);
            float relativo = rb.position.x-p.transform.position.x, error = 0f, minimo = p.transform.position.x, maximo = minimo;
            for (float t=0;t<2f;t+=Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                error=Mathf.Max(error,Mathf.Abs(rb.position.x-p.transform.position.x-relativo));
                minimo=Mathf.Min(minimo,p.transform.position.x);maximo=Mathf.Max(maximo,p.transform.position.x);
            }
            Check(maximo-minimo>.15f && error<.08f, "Mateo viaja sin deriva en " + p.name + "; error=" + error);
        }
        yield return ProbarPoseEnParlante(jugador, plataformas[1]);
        Colocar(jugador,-7.5f,-4.13f); yield return new WaitForSeconds(.15f);
        yield return Capturar("Arena-y-parlantes-apoyados",1280,720);
        yield return ProbarBalaMateo(jugador);

        // Los cuadros solo mueven el dibujo, no el núcleo ni la velocidad de la nota.
        for(int tipo=0;tipo<3;tipo++)
        {
            Sprite referencia = Campo<Sprite>(padre,tipo==1?"notaNaranja":tipo==2?"notaRosada":"notaCeleste");
            var nota=(Bullet)Llamar(padre,"Lanzar",referencia,new Vector2(2f,1f),Vector2.left,4f,1,3f);
            typeof(Bullet).GetProperty("PermiteParry",F).SetValue(nota,tipo==2);
            yield return null;
            var dibujo=nota.transform.Find("Nota animada por cuadros").GetComponent<SpriteRenderer>();
            Sprite anterior=dibujo.sprite; float radio=nota.GetComponent<CircleCollider2D>().radius;
            yield return new WaitForSeconds(.15f);
            Check(dibujo.sprite!=anterior && dibujo.sprite.texture==new[]{arte.celestes,arte.naranjas,arte.rosadas}[tipo][0].texture,
                "El proyectil " + tipo + " anima sus cuadros y conserva su familia de color");
            Check(Mathf.Approximately(nota.GetComponent<CircleCollider2D>().radius,radio) &&
                Vector2.Distance(nota.GetComponent<Rigidbody2D>().linearVelocity,Vector2.left*4f)<.001f,
                "La animación no modifica hitbox ni trayectoria del proyectil " + tipo);
            var pausa=Object.FindFirstObjectByType<PauseManager>();pausa.Pausar();
            Sprite congelado=dibujo.sprite;Vector3 quieta=nota.transform.position;
            yield return new WaitForSecondsRealtime(.12f);
            Check(dibujo.sprite==congelado && nota.transform.position==quieta,"La pausa congela el dibujo y la física de la nota");
            pausa.Reanudar();
            if(tipo==0)yield return Capturar("Nota-celeste-en-vuelo",1280,720);
            Llamar(nota,"Terminar",true);yield return null;
            var impacto=Object.FindFirstObjectByType<ImpactoNotaPadrePasta>();
            Check(impacto!=null && impacto.GetComponent<Collider2D>()==null && impacto.GetComponent<Bullet>()==null,
                "El impacto musical animado no crea daño ni colisiones nuevas");
            if(tipo==1)yield return Capturar("Impacto-musical-naranja",1280,720);
            yield return new WaitForSeconds(.35f);
            Check(Object.FindFirstObjectByType<ImpactoNotaPadrePasta>()==null,"El impacto se retira al terminar sus cuadros");
        }

        var rig=Object.FindFirstObjectByType<VisualParlantesPadrePasta>();
        Check(rig!=null && rig.GetComponentsInChildren<Collider2D>().Length==0,"El montaje de parlantes es presentación y no bloquea al jugador");
        var bases=rig.GetComponentsInChildren<SpriteRenderer>().Where(s=>s.name=="Base con patas sobre el muelle").ToArray();
        Check(bases.Length==2 && bases.All(s=>Mathf.Abs(s.transform.position.y+4.15f)<.001f),"Las dos bases permanecen apoyadas en el muelle");
        Colocar(jugador,plataformas[1].transform.position.x,plataformas[1].GetComponent<Collider2D>().bounds.max.y+.02f);
        yield return new WaitForSeconds(.15f);
        padre.StartCoroutine((IEnumerator)Llamar(padre,"NotaEnPlataforma"));
        yield return new WaitForSeconds(.88f);
        var cajas=rig.GetComponentsInChildren<SpriteRenderer>().Where(s=>s.name=="Woofer animado").ToArray();
        Check(cajas.Any(s=>s.transform.position.y>-2f) && bases.All(s=>Mathf.Abs(s.transform.position.y+4.15f)<.001f),
            "El mástil eleva la caja al carril anunciado y conserva las patas en el suelo");
        Check(rig.GetComponentsInChildren<SpriteRenderer>().Any(s=>s.name=="Columna telescópica" && s.enabled),"La caja elevada tiene una columna visible que la sostiene");
        yield return Capturar("Parlante-lateral-telescopico",1280,720);
        yield return new WaitForSeconds(2f);
        Check(cajas.All(s=>Mathf.Abs(s.transform.position.y+3.79f)<.02f),"Después del disparo las cajas vuelven suavemente a su apoyo bajo");
        Detener(padre);yield return null;

        Colocar(jugador,-7.5f,-4.13f);yield return new WaitForSeconds(.15f);
        padre.StartCoroutine((IEnumerator)Llamar(padre,"CaidaParlante"));
        yield return new WaitForSeconds(.5f);
        var suspension=rig.GetComponentsInChildren<LineRenderer>().Where(l=>l.name.StartsWith("Cable de suspensión")).ToArray();
        Check(suspension.Length==2 && suspension.All(l=>l.enabled && l.GetPosition(0).y>l.GetPosition(1).y),
            "El parlante suspendido cuelga de dos cables sujetos al carro del riel");
        yield return Capturar("Parlante-suspendido-cables",1280,720);
        yield return new WaitForSeconds(Campo<float>(padre,"avisoCaida") + Campo<float>(padre,"duracionCaida") + .08f - .5f);
        yield return Capturar("Parlante-suspendido-impacto",1280,720);
        var dibujoColgado=rig.transform.Find("Caja suspendida animada").GetComponent<SpriteRenderer>();
        Check(arte.suspendido.Skip(4).Contains(dibujoColgado.sprite),"El golpe reproduce los cuadros de compresión y recuperación");
        Detener(padre);yield return null;
        padre.enabled=false;yield return null;yield return null;
        Check(Object.FindFirstObjectByType<VisualParlantesPadrePasta>()==null && Object.FindFirstObjectByType<ImpactoNotaPadrePasta>()==null,
            "Finalizar el combate limpia montajes, cables e impactos animados");
    }

    private static IEnumerator ProbarPoseEnParlante(GameObject jugador, ParlanteFlotante plataforma)
    {
        var acciones = jugador.GetComponent<AnimacionAccionesMateo>();
        var rb = jugador.GetComponent<Rigidbody2D>();
        var caja = jugador.GetComponent<Collider2D>();
        var movimiento = jugador.GetComponent<PlayerMovement>();
        Colocar(jugador, plataforma.transform.position.x, plataforma.GetComponent<Collider2D>().bounds.max.y + .02f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = Camera.main.WorldToScreenPoint(caja.bounds.center + Vector3.right * 9f) });
        yield return new WaitForSeconds(.2f);
        float maxRetroceso = 0f;
        bool quieto = true;
        for (float fin = Time.time + 6.4f; Time.time < fin;)
        {
            maxRetroceso = Mathf.Max(maxRetroceso, -rb.linearVelocity.x);
            quieto &= acciones.EstadoActual == null;
            yield return null;
        }
        Check(maxRetroceso > .3f && quieto, "El parlante lleva a Mateo hacia atrás sin reproducir pasos");
        MantenerTeclas(Key.S);
        yield return new WaitForSeconds(.25f);
        Check(acciones.EstadoActual == "AgachadoReposo", "Mateo permanece agachado en reposo sobre el parlante móvil");
        MantenerTeclas(Key.A);
        yield return new WaitForSeconds(.15f);
        Check(movimiento.DireccionMirada > 0f && acciones.EstadoActual == "CaminarAtras", "Caminar realmente en dirección contraria activa la animación de retroceso");
        MantenerTeclas();
        yield return null;
    }

    private static IEnumerator ProbarBalaMateo(GameObject jugador)
    {
        var caja = jugador.GetComponent<Collider2D>();
        yield return Clic(Camera.main.WorldToScreenPoint(caja.bounds.center + Vector3.right * 9f));
        var visual = Object.FindFirstObjectByType<VisualProyectilNeon>();
        Check(visual != null && visual.Imagen.sprite != null && visual.GetComponent<SpriteRenderer>().forceRenderingOff,
            "El disparo real de Mateo en el nivel 2 usa el dibujo por fotogramas del nivel 1");
        var bala = visual.GetComponent<Bullet>();
        Sprite primero = visual.Imagen.sprite;
        yield return new WaitForSeconds(.12f);
        Check(visual.Imagen.sprite != primero && visual.Imagen.GetComponent<TrailRenderer>() != null &&
            Mathf.Approximately(bala.GetComponent<Rigidbody2D>().linearVelocity.x, 24f),
            "La bala azul anima el vuelo y deja estela con su velocidad original");
        yield return Capturar("Bala-azul-de-Mateo", 1280, 720);

        // El vuelo animado conserva la colisión del nivel y no se apoya en el barrido especial de Renato.
        var imagen = visual.Imagen;
        bala.GetComponent<Rigidbody2D>().position = new Vector2(-8f, -3.5f);
        bala.GetComponent<Rigidbody2D>().linearVelocity = Vector2.down * 24f;
        for (float fin = Time.time + .25f; imagen != null && imagen.transform.parent != null && Time.time < fin;) yield return null;
        Check(imagen != null && imagen.transform.parent == null &&
            imagen.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Impacto"),
            "Al tocar el muelle, la bala azul se convierte en un impacto animado independiente");
        yield return new WaitForSeconds(.45f);
        Check(imagen == null, "El impacto de Mateo se limpia al terminar");
    }
}
