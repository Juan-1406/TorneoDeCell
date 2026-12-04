using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarRenatoFinal
{
    private static readonly BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    private static Health jugador,vida;
    private static BossController jefe;
    private static SegundaFaseRenato fase;
    private static AtaqueMocoGiganteRenato gigante;
    private static PresentacionRenato vista;
    private static SondaRenatoFinal sonda;
    public static void Ataques()=>Ejecutar("Logs/RenatoFinal/Ataques",RecorridoAtaques);
    public static void ControlesYDerrota()=>Ejecutar("Logs/RenatoFinal/Controles",RecorridoControles);
    public static void Justicia()=>Ejecutar("Logs/RenatoFinal/Justicia",RecorridoJusticia);
    private static string[] clavesRespaldo={"jefe_derrotado_0","record_nivel_Level1_Renato"};
    [Serializable] private sealed class CopiaPreferencias { public bool[] existen;public int[] valores; }
    public static void Estornudos()
    {
        RespaldarPreferencias();
        Directory.CreateDirectory("Logs/RenatoFinal");
        Ejecutar("Logs/EstornudosRenato", ComprobarRepertorio);
        typeof(ProbarMenuPausa).GetField("limite", BindingFlags.Static|BindingFlags.NonPublic)
            .SetValue(null, EditorApplication.timeSinceStartup+850d);
    }

    private static IEnumerator ComprobarRepertorio()
    {
        yield return Cargar();
        Time.timeScale = 1f;
        var cuerpo = jugador.GetComponent<Rigidbody2D>();
        float piso = GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        var especiales = jefe.GetComponentsInChildren<AtaqueNasalRenato>();
        Check(especiales.Length==5,"Los cinco patrones viscosos están en el prefab de combate");
        foreach (var ataque in especiales)
        {
            var tiros = new List<Bullet>();
            ataque.ProyectilEmitido += tiros.Add;
            cuerpo.position = new Vector2(vista.OrigenDisparo.x>0?-5:5,piso+1.05f);
            Physics2D.SyncTransforms();
            bool fin=false;
            IEnumerator Atacar(){yield return ataque.Ejecutar(jugador.transform); fin=true;}
            sonda.StartCoroutine(Atacar());
            yield return Esperar(()=>tiros.Count>0,"Sale el patrón "+ataque.name);
            cuerpo.position = new Vector2(0,piso+8);
            if (ataque.name=="Burbuja")
            {
                var bala=tiros[0];
                bala.Reflejar();
                Check(!bala.EsReflejable && bala.GetComponentInChildren<Animator>().enabled,
                    "La burbuja reflejada cambia de dueño y vuelve a animar su vuelo");
            }
            int rebotes=0; bool retorno=false, rasante=false;
            var primera = tiros[0];
            float signo = Mathf.Sign(primera.GetComponent<Rigidbody2D>().linearVelocity.x);
            float limite = Time.time + 4.5f;
            while(Time.time<limite && (!fin || tiros.Any(t=>t!=null)))
            {
                if (primera!=null)
                {
                    var vuelo = primera.GetComponent<VueloMocoEspecial>();
                    if(vuelo!=null) rebotes=Mathf.Max(rebotes,vuelo.RebotesRealizados);
                    var rb=primera.GetComponent<Rigidbody2D>();
                    retorno |= rb.linearVelocity.x*signo < -1f;
                    rasante |= Mathf.Abs(rb.linearVelocity.y)<.02f && Mathf.Abs(rb.position.y-piso)<.55f;
                }
                yield return null;
            }
            Check(fin && tiros.Count == (ataque.name=="Burbuja"?5:ataque.name=="Lluvia"?3:1),
                ataque.name+" completa aviso, lanzamiento y recuperación");
            if(ataque.name=="Boomerang")Check(retorno,"El boomerang cambia de calle y regresa");
            if(ataque.name=="Saltarin")Check(rebotes>=2,"El moco pequeño rebota dos veces con pérdida de energía");
            if(ataque.name=="Rastrero")Check(rasante,"El rastrero llega al suelo y continúa horizontalmente");
            ataque.ProyectilEmitido -= tiros.Add;
            foreach(var tiro in tiros) if(tiro!=null) Object.Destroy(tiro.gameObject);
            yield return null;
        }
        yield return Dorado();
        var perfiles = Leer<Array>(fase,"repertorio");
        var cuerpoJugador=jugador.GetComponent<Collider2D>();
        foreach(var perfil in perfiles)
        {
            foreach(var otro in perfiles)
            {
                otro.GetType().GetField("peso").SetValue(otro,otro==perfil?1f:0f);
                otro.GetType().GetField("disponible").SetValue(otro,0f);
            }
            string nombre=perfil.GetType().GetField("trayectoria").GetValue(perfil).ToString();
            cuerpo.position=new Vector2(0,piso+1.02f);
            jugador.Invulnerable=true;
            var inicio = fase.PatronesCompletados;
            fase.StartCoroutine((IEnumerator)Invocar(fase,"CombatirTransformado"));
            if(nombre=="Emergencia")
            {
                yield return Esperar(()=>vista.Cuerpo.sprite!=null && vista.Cuerpo.sprite.name.StartsWith("EstornudoCell"),
                    "El Cell queda atascado y el Animator reproduce el dibujo combinado");
                yield return Foto("Emergencia-atasco");
            }
            yield return Esperar(()=>fase.PatronesCompletados>inicio,"Lanzamiento real: "+nombre,10f);
            fase.StopAllCoroutines();
            var moco=Object.FindFirstObjectByType<ProyectilRenato>();
            Check(moco!=null && moco.GetComponent<Bullet>().EsReflejable && Leer<bool>(moco,"giganteNuevo"),nombre+" ofrece un gigante reflejable");
            cuerpo.position=new Vector2(0,piso+8f);
            if(nombre=="Globo")
            {
                Check(GameObject.Find("Zona de caída de moco")!=null,"El meteoro anuncia el aterrizaje");
                moco.GetComponent<Bullet>().Reflejar();
                yield return null;yield return null;
                Check(GameObject.Find("Zona de caída de moco")==null,"Devolver el meteoro retira inmediatamente su aviso");
            }
            if(nombre=="Globo")
            {
                if(moco!=null)Object.Destroy(moco.gameObject);
                yield return null;
                perfil.GetType().GetField("disponible").SetValue(perfil,0f);
                cuerpo.position=new Vector2(0,piso+1.02f);
                inicio=fase.PatronesCompletados;
                fase.StartCoroutine((IEnumerator)Invocar(fase,"CombatirTransformado"));
                yield return Esperar(()=>fase.PatronesCompletados>inicio,"Segundo meteoro para medir el impacto");
                fase.StopAllCoroutines();
                moco=Object.FindFirstObjectByType<ProyectilRenato>();
                var aviso=GameObject.Find("Zona de caída de moco").GetComponent<LineRenderer>();
                float maxX=aviso.GetPosition(0).x, minX=aviso.GetPosition(aviso.positionCount/2).x;
                cuerpo.position = new Vector2(0,piso+9f);
                yield return Esperar(()=>moco==null,"El meteoro completa su parábola");
                var residuo=GameObject.Find("Residuo sin daño");
                Check(residuo!=null && Mathf.Abs(residuo.transform.position.y-piso)<.02f &&
                    residuo.transform.position.x>=minX && residuo.transform.position.x<=maxX,"El meteoro salpica el suelo dentro del anillo anunciado");
            }
            if(nombre=="Guiado"){yield return new WaitForSeconds(.48f);Check(moco!=null && moco.DireccionFijada,"El guiado suelta el objetivo antes del impacto");}
            if(nombre=="Saltarin")
                yield return Esperar(()=>moco!=null && moco.RebotesRealizados>=1,"El gigante salpica y rebota en la superficie");
            if(nombre=="Pendulo")
            {
                Vector2 v=Leer<Vector2>(moco,"velocidad");yield return new WaitForSeconds(.24f);
                Check(moco!=null&&Vector2.Angle(v,Leer<Vector2>(moco,"velocidad"))>4f,"El péndulo cambia su tangente durante el vuelo");
            }
            if(nombre=="Nube"){Check(Leer<SpriteRenderer>(moco,"imagen").sprite.name.StartsWith("Nube"),"La nube es una sola masa animada");yield return Foto("Nube-viscosa");}
            if(nombre=="Emergencia")
            {
                int saludAntes = vida.VidaActual;
                moco.GetComponent<Bullet>().Reflejar();
                yield return Esperar(()=>vida.VidaActual<saludAntes,"El estornudo devuelto alcanza a Renato");
                var actor=GameObject.Find("Caída del Cell Junior").GetComponent<SpriteRenderer>();
                Check(actor.sprite.name.EndsWith("07") && actor.GetComponent<Collider2D>()==null,"El Cell expulsado cae sin una segunda hitbox");
                yield return Esperar(()=>actor!=null && actor.sprite.name.EndsWith("10"),"El Cell aterriza y queda aturdido");
                Check(Mathf.Abs(actor.bounds.min.y-piso)<.03f,"El Cell descansa exactamente en la cancha");
                yield return Foto("Emergencia-aterrizaje");
                yield return Esperar(()=>actor!=null && actor.sprite.name.EndsWith("11"),"El Cell se reincorpora");
                yield return Esperar(()=>actor==null,"La secuencia del Cell se retira completamente");
                // Cubre la retirada por límite de arena, que no pasa por Explotar.
                var cancha=GameObject.Find("Ground").GetComponent<Collider2D>().bounds;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Proyectiles/Renato Puente/BalaEnemigaAbanico.prefab");
                var fuera=Object.Instantiate(prefab,new Vector2(cancha.max.x+3f,piso+3f),Quaternion.identity).GetComponent<Bullet>();
                Invocar(fuera,"DispararEnergia",fase,Vector2.left,7f,75,12,0f);
                var invitado=fuera.GetComponent<ProyectilRenato>();
                Invocar(invitado,"ConfigurarGigante");
                var tipoVuelo=invitado.GetType().GetMethod("ConfigurarVuelo",Privado).GetParameters()[0].ParameterType;
                Invocar(invitado,"ConfigurarVuelo",Enum.Parse(tipoVuelo,"Emergencia"),0f,null,true);
                yield return Esperar(()=>fuera==null,"El límite de arena retira el moco de emergencia");
                actor=GameObject.Find("Caída del Cell Junior").GetComponent<SpriteRenderer>();
                yield return Esperar(()=>actor!=null && actor.sprite.name.EndsWith("10"),"El Cell también aterriza tras retirar un moco fuera de la cancha");
                Check(actor.bounds.min.x>=cancha.min.x && actor.bounds.max.x<=cancha.max.x && Mathf.Abs(actor.bounds.min.y-piso)<.03f,
                    "La caída del Cell fuera de la arena termina dentro de los límites jugables");
                yield return Esperar(()=>actor==null,"El invitado retirado tampoco deja efectos acumulados");
            }
            if(moco!=null)Object.Destroy(moco.gameObject);
            Invocar(fase,"CancelarAtaques");
            yield return null;
        }
        yield return VerificarContactoGigante(cuerpo,piso);
        foreach(int semilla in new[]{37,824})
        {
            UnityEngine.Random.InitState(semilla);
            Debug.Log("Combate con semilla "+semilla);
            yield return RecorridoCompleto(semilla == 824);
        }
    }

    private static IEnumerator VerificarContactoGigante(Rigidbody2D rb,float piso)
    {
        var cuerpo = jugador.GetComponent<Collider2D>();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Proyectiles/Renato Puente/BalaEnemigaAbanico.prefab");
        rb.position=new Vector2(jefe.transform.position.x>0?-5:5,piso+3f);
        Physics2D.SyncTransforms();
        jugador.RestaurarVida(3);
        Bullet Crear(float distancia,float rapidez,Vector2 direccion)
        {
            var p=new Vector2(cuerpo.bounds.max.x+distancia,cuerpo.bounds.center.y);
            var b=Object.Instantiate(prefab,p,Quaternion.identity).GetComponent<Bullet>();
            Invocar(b,"DispararEnergia",fase,direccion,rapidez,75,12,0f);
            Invocar(b.GetComponent<ProyectilRenato>(),"ConfigurarGigante");return b;
        }
        int normales=0,perfectos=0;
        jugador.GetComponent<PlayerParry>().BloqueoConfirmado+=(p,perfecto)=>{if(perfecto)perfectos++;else normales++;};
        Mouse();yield return new WaitForSeconds(.7f);
        Mouse(false,true);yield return null;yield return null;
        Check(jugador.GetComponent<VisualParryMateo>().Estado==VisualParryMateo.EstadoParry.Intento&&normales+perfectos==0,
            "El clic vacío muestra el intento azul sin puntuación");
        var cola=Crear(1.12f,.08f,Vector2.right);
        yield return new WaitForSeconds(.08f);
        Check(cola!=null&&cola.EsReflejable&&jugador.VidaActual==3,"La cola superpuesta a Mateo no daña ni otorga parry");
        Object.Destroy(cola.gameObject);Mouse();yield return new WaitForSeconds(.7f);
        Mouse(false,true);yield return null;yield return null;yield return new WaitForSeconds(.108f);
        var borde=Crear(.61f,.06f,Vector2.left);
        yield return Esperar(()=>normales==1,"El margen de defensa concede un parry normal con Mateo vulnerable",1f);
        Check(!borde.EsReflejable&&jugador.VidaActual==3&&perfectos==0,"El bloqueo normal transfiere el proyectil y conserva la vida");
        Object.Destroy(borde.gameObject);Mouse();yield return new WaitForSeconds(.7f);
        int salud=vida.VidaActual;
        Mouse(false,true);yield return null;yield return null;
        Crear(1.7f,115f,Vector2.left);
        yield return Esperar(()=>perfectos==1,"Un parry perfecto intercepta el cruce de 2.3 unidades por paso de física");
        yield return Esperar(()=>vida.VidaActual<salud,"El jefe recibe el proyectil devuelto");
        Check(vida.VidaActual==salud-75&&jugador.VidaActual==3,"El retorno aplica daño una vez al jefe y conserva a Mateo ileso");
        Mouse();yield return new WaitForSeconds(.7f);
        Crear(1.7f,115f,Vector2.left);
        yield return Esperar(()=>jugador.VidaActual==2,"El mismo cruce sin escudo sí causa daño");
        Check(!jefe.RecibirDisparoRenato(100)&&vida.VidaActual==salud-75,"La segunda barra rechaza el disparo normal");
        Mouse(); yield return new WaitForSeconds(.7f);
        var nube = Crear(3f, .05f, Vector2.left);
        var masa = nube.GetComponent<ProyectilRenato>();
        var tipo = masa.GetType().GetMethod("ConfigurarVuelo", Privado).GetParameters()[0].ParameterType;
        Invocar(masa, "ConfigurarVuelo", Enum.Parse(tipo, "Nube"), 0f, null, false);
        float extension = Leer<float>(masa, "extensionNube");
        float alcance = Leer<float>(masa, "radioDanio") + Leer<float>(fase, "margenParry");
        Check(extension > .05f, "La nube tiene lóbulos fuera del núcleo de daño");
        nube.transform.position = new Vector2(cuerpo.bounds.max.x + alcance + extension * .5f, cuerpo.bounds.center.y);
        Mouse(false,true);
        yield return Esperar(()=>!nube.EsReflejable,"El clic devuelve el costado visible de la nube fuera del alcance del núcleo");
        Check(jugador.VidaActual==2,"El contacto lateral de la nube respeta la prioridad de la defensa");
        Object.Destroy(nube.gameObject);
        Mouse();
        Check(vista.Animador.runtimeAnimatorController.animationClips.All(clip=> clip!=null &&
            AnimationUtility.GetObjectReferenceCurveBindings(clip).All(b=>AnimationUtility.GetObjectReferenceCurve(clip,b).All(k=>k.value!=null))),
            "Todos los dibujos de los clips del jefe resuelven en Unity");
    }

    public static void Flujo()
    {
        RespaldarPreferencias();
        Ejecutar("Logs/RenatoFinal/Flujo",RecorridoFlujo);
        typeof(ProbarMenuPausa).GetField("limite",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,EditorApplication.timeSinceStartup+320d);
    }
    public static void Suite()
    {
        RespaldarPreferencias();
        Ejecutar("Logs/RenatoFinal/Suite",RecorridoSuite);
        typeof(ProbarMenuPausa).GetField("limite",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,EditorApplication.timeSinceStartup+440d);
    }
    private static IEnumerator RecorridoSuite()
    {
        yield return RecorridoJusticia();
        yield return RecorridoAtaques();
        yield return RecorridoControles();
        yield return RecorridoFlujo();
    }
    private static void RespaldarPreferencias()
    {
        const string ruta="Logs/RenatoFinal/Preferencias.json";Directory.CreateDirectory("Logs/RenatoFinal");
        if(File.Exists(ruta))throw new InvalidOperationException("Hay preferencias de prueba por restaurar: "+ruta);
        File.WriteAllText(ruta,JsonUtility.ToJson(new CopiaPreferencias{existen=clavesRespaldo.Select(PlayerPrefs.HasKey).ToArray(),valores=clavesRespaldo.Select(c=>PlayerPrefs.GetInt(c)).ToArray()}));
        foreach(string c in clavesRespaldo)PlayerPrefs.DeleteKey(c);PlayerPrefs.Save();
        EditorApplication.quitting+=RestaurarPreferencias;
    }
    public static void RestaurarPreferencias()
    {
        const string ruta="Logs/RenatoFinal/Preferencias.json";if(!File.Exists(ruta))return;
        var copia=JsonUtility.FromJson<CopiaPreferencias>(File.ReadAllText(ruta));
        for(int i=0;i<clavesRespaldo.Length;i++)if(copia.existen[i])PlayerPrefs.SetInt(clavesRespaldo[i],copia.valores[i]);else PlayerPrefs.DeleteKey(clavesRespaldo[i]);
        PlayerPrefs.Save();File.Delete(ruta);
    }
    private static object Invocar(object objeto,string metodo,params object[] args)=>objeto.GetType().GetMethod(metodo,Privado|BindingFlags.Public).Invoke(objeto,args);
    private static T Leer<T>(object objeto,string campo)=>(T)objeto.GetType().GetField(campo,Privado).GetValue(objeto);
    private static void Poner(object objeto,string campo,object valor)=>objeto.GetType().GetField(campo,Privado).SetValue(objeto,valor);
    private static bool Segunda=>(bool)typeof(SegundaFaseRenato).GetProperty("CombateTransformado",Privado).GetValue(fase);
    private static IEnumerator Esperar(Func<bool> condicion,string texto,float limite=12f)
    {
        float fin=Time.realtimeSinceStartup+limite;while(!condicion()&&Time.realtimeSinceStartup<fin)yield return null;
        Check(condicion(),texto);
    }
    private static IEnumerator Cargar(bool irAlJefe=true)
    {
        SesionJuego.Reiniciar();PermitirReintento("Level1_Renato");
        if(irAlJefe)SesionJuego.GuardarProgresoOleadas("Level1_Renato",3);
        SceneManager.LoadScene("Level1_Renato");yield return null;yield return null;
        // El confinador debe simular con la misma proporción que la captura.
        Camera.main.aspect = 16f / 9f;
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jefe=Object.FindFirstObjectByType<BossController>();vida=jefe.GetComponent<Health>();
        fase=jefe.GetComponent<SegundaFaseRenato>();gigante=jefe.GetComponent<AtaqueMocoGiganteRenato>();vista=jefe.GetComponent<PresentacionRenato>();
        sonda=jugador.gameObject.AddComponent<SondaRenatoFinal>();
        jugador.Invulnerable=true;jugador.GetComponent<PlayerShooting>().enabled=false;
        if(irAlJefe)
        {
            yield return Esperar(()=>jefe.enabled,"Renato entra tras las oleadas");
            yield return null;yield return null; // Start puede ejecutarse después del cambio de enabled.
        }
        jefe.StopAllCoroutines();jefe.GetComponent<SeguirCamaraX>().enabled=false;
        vista.Reposo();Invocar(vista,"SincronizarPuntoDisparo");
        jugador.GetComponent<PlayerMovement>().enabled=false;
        var rb=jugador.GetComponent<Rigidbody2D>();rb.gravityScale=0;rb.linearVelocity=Vector2.zero;
    }
    private static IEnumerator Foto(string nombre)
    {
        bool tomada=false;sonda.Observar=()=>{sonda.Observar=null;sonda.Foto(nombre);tomada=true;};
        yield return new WaitUntil(()=>tomada);
    }
    private static IEnumerator Dorado()
    {
        vida.Invulnerable=false;vida.RecibirDanio(vida.VidaMaxima);
        Check(!jefe.GetComponent<Collider2D>().enabled,"La transición retira la hitbox y detiene los ataques de la primera barra");
        yield return null;
        Check(!Bullet.Activas.Any(b=>b!=null&&b.gameObject.scene==jefe.gameObject.scene),"No sobreviven proyectiles de la primera barra");
        yield return Foto("04-Transformacion");
        yield return Esperar(()=>Segunda,"La segunda barra comienza solo después de la transformación",8f);
        fase.StopAllCoroutines();jefe.StopAllCoroutines();jefe.GetComponent<SeguirCamaraX>().enabled=false;
        Object.FindFirstObjectByType<DirectorOleadas>().SendMessage("Detener");
        Check(vida.VidaActual==375&&vida.VidaMaxima==375&&vida.Invulnerable,"La segunda barra se inicializa a 375 y mantiene la mecánica de devolución");
        jugador.GetComponent<PlayerMovement>().enabled=false;
        var rb=jugador.GetComponent<Rigidbody2D>();rb.gravityScale=0;rb.linearVelocity=Vector2.zero;
    }
    private static IEnumerator RecorridoAtaques()
    {
        Directory.CreateDirectory("Logs/RenatoFinal");yield return Cargar();
        Check(vida.VidaMaxima==1000,"Se conserva la primera barra actual de 1000");
        var recursos=Resources.Load<RecursosRenatoFinal>("RenatoFinal");
        Check(recursos!=null&&recursos.moco.Length==6&&recursos.impacto.Length==6&&recursos.residuo.Length==6&&recursos.derrotaMateo.Length==6,
            "Los recursos de vuelo, impacto, residuo y derrota están conectados");
        Check(new[]{recursos.lanzamiento,recursos.traslado,recursos.golpeMoco,recursos.golpeMano,recursos.transformacion,recursos.derrota,recursos.parryNormal,recursos.parryPerfecto,recursos.ambiente,recursos.musica}.All(c=>c!=null&&c.length>0),
            "Los diez recursos sonoros están importados y conectados");
        foreach(var clip in vista.Animador.runtimeAnimatorController.animationClips)
        {
            Check(AnimationUtility.GetCurveBindings(clip).Length==0,clip.name+" anima dibujos sin estirar, comprimir ni girar el sprite");
            Check(AnimationUtility.GetObjectReferenceCurveBindings(clip).All(b=>AnimationUtility.GetObjectReferenceCurve(clip,b).All(k=>k.value!=null)),clip.name+" no tiene fotogramas faltantes");
        }
        vista.Animador.Play("Reposo");yield return null;Sprite reposo=vista.Cuerpo.sprite;
        yield return new WaitForSeconds(.2f);
        Check(vista.Cuerpo.sprite!=reposo && vista.Cuerpo.sprite.texture.name=="Renato_Busto" &&
            vista.Cuerpo.sprite.rect.width >= 350f,"El reposo cambia de gesto con el busto original detallado durante el gameplay");
        yield return Foto("01-Reposo");
        bool oscuro=false;sonda.Observar=()=>oscuro|=vista.Cuerpo.color.r<.8f;
        vida.Invulnerable=false;vida.RecibirDanio(1);yield return null;yield return null;
        Check(oscuro,"Renato conserva el oscurecimiento temporal de daño");sonda.Observar=null;yield return new WaitForSeconds(.2f);
        Check(vista.Cuerpo.color.r>.95f,"El tinte de daño se recupera sin círculos genéricos");

        // Tres tiros reales por cada una de las dos llegadas del patrón existente.
        var externo=jefe.GetComponentsInChildren<AtaqueExterno>().First();
        var tiempos=new List<float>();var posiciones=new List<Vector2>();bool desdeNariz=true,quieto=true;
        Action<Bullet> registrar=b=>{tiempos.Add(Time.time);posiciones.Add(b.transform.position);
            desdeNariz&=Vector2.Distance(b.transform.position,vista.OrigenDisparo)<.02f;
            quieto&=!jefe.GetComponent<SeguirCamaraX>().Trasladando;};
        externo.ProyectilEmitido+=registrar;bool completo=false;
        sonda.StartCoroutine(Rutina());IEnumerator Rutina(){yield return (IEnumerator)Invocar(externo,"Ejecutar",jugador.transform);completo=true;}
        yield return Esperar(()=>tiempos.Count>=2,"El traslado desemboca en una ráfaga real");yield return Foto("02-Triple-traslado");
        yield return Esperar(()=>completo,"El patrón de desplazamientos termina con recuperación",18f);
        Check(tiempos.Count==6&&desdeNariz&&quieto,$"Cada una de las dos llegadas dispara tres mocos desde la nariz, tras finalizar el movimiento: cantidad={tiempos.Count}, nariz={desdeNariz}, quieto={quieto}");
        Check(Enumerable.Range(0,2).All(g=>tiempos[g*3+1]-tiempos[g*3]>=.28f&&tiempos[g*3+2]-tiempos[g*3+1]>=.28f),
            "Los tres mocos conservan separación temporal suficiente y no aparecen juntos");
        externo.ProyectilEmitido-=registrar;
        foreach(var b in Bullet.Activas.ToArray())if(b!=null)Object.Destroy(b.gameObject);yield return null;

        // Reacción sobre el cuerpo: advertencia, impacto y cooldown independiente.
        Bounds cuerpo=vista.Cuerpo.bounds;
        var rb=jugador.GetComponent<Rigidbody2D>();rb.position=new Vector2(cuerpo.center.x,cuerpo.min.y+cuerpo.size.y*.6f);rb.linearVelocity=Vector2.zero;
        jugador.RestaurarVida(3);Physics2D.SyncTransforms();
        Check((bool)Invocar(jefe,"PuedeDarManotazo"),"La zona superior detecta a Mateo sobre Renato");
        int salud=jugador.VidaActual;bool terminoMano=false;
        sonda.StartCoroutine(Mano());IEnumerator Mano(){yield return (IEnumerator)Invocar(jefe,"DarManotazo");terminoMano=true;}
        yield return new WaitForSeconds(.4f);
        Check(jugador.VidaActual==salud&&jefe.GetComponentsInChildren<LineRenderer>().Any(l=>l.name=="Aviso del manotazo superior"&&l.enabled),
            "El manotazo superior anuncia la zona y todavía no daña durante la preparación");
        yield return Foto("03-Brazo-levantado");
        var fondo = GameObject.Find("FondoMapaRenato").GetComponent<SpriteRenderer>().bounds;
        var camara = Camera.main;
        float semiancho = camara.orthographicSize * camara.aspect;
        Check(camara.transform.position.x - semiancho >= fondo.min.x &&
              camara.transform.position.x + semiancho <= fondo.max.x,
            "Durante el manotazo ambos bordes de cámara quedan dentro del fondo de la cancha");
        yield return Esperar(()=>terminoMano,"El brazo termina el golpe y vuelve a su postura");
        Check(jugador.VidaActual==salud-1&&jefe.ManotazosSuperiores==1,$"El manotazo aplica una sola hitbox al contacto de la palma: vida={jugador.VidaActual}, inicial={salud}, golpes={jefe.ManotazosSuperiores}");
        rb.position=new Vector2(cuerpo.center.x,cuerpo.min.y+cuerpo.size.y*.6f);rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
        Check(!(bool)Invocar(jefe,"PuedeDarManotazo"),"Permanecer encima no dispara otro manotazo durante su cooldown");
        yield return new WaitForSeconds(.2f);
        Poner(jefe,"siguienteManotazoSuperior",0f);Poner(jefe,"siguienteManotazo",0f);
        salud=jugador.VidaActual;terminoMano=false;sonda.StartCoroutine(Mano());
        yield return new WaitForSeconds(.3f);rb.position+=Vector2.right*7f;rb.linearVelocity=Vector2.zero;
        yield return Esperar(()=>terminoMano,"El segundo manotazo completa su animación");
        Check(jugador.VidaActual==salud,"Abandonar la zona anunciada esquiva el manotazo");

        jugador.Invulnerable=true;yield return Dorado();
        float piso=GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        rb.position=new Vector2(0,piso+1.01f);rb.linearVelocity=Vector2.zero;jugador.RestaurarVida(3);
        int danioRegistrado=0;jugador.OnDanioRecibido+=Contar;void Contar()=>danioRegistrado++;
        bool termino=false;sonda.StartCoroutine(Gigante());IEnumerator Gigante(){yield return (IEnumerator)Invocar(gigante,"Ejecutar",jugador);termino=true;}
        yield return new WaitForSeconds(.45f);
        Check(gigante.Activo&&!gigante.EnVuelo&&jugador.VidaActual==3,"El círculo se ve antes del vuelo y no causa daño");
        Vector2 destino=gigante.Destino;
        yield return Foto("05-Aviso-gigante");
        yield return Esperar(()=>gigante.EnVuelo,"El moco gigante abandona a Renato y entra en vuelo");
        Check(vista.Cuerpo.bounds.Contains(gigante.OrigenLanzamiento),"El gigante nace dentro de la pose nasal de Renato");
        var vuelo=jefe.transform.Find("Moco gigante en vuelo").GetComponent<SpriteRenderer>();
        Vector3 inicial=vuelo.transform.position;yield return new WaitForSeconds(.25f);
        Check(vuelo.enabled&&Vector3.Distance(inicial,vuelo.transform.position)>.2f&&jugador.VidaActual==3,"El proyectil recorre el arco visiblemente antes de aplicar daño");
        yield return Foto("06-Gigante-en-vuelo");
        rb.position+=Vector2.right*6f;rb.linearVelocity=Vector2.zero;
        yield return Esperar(()=>gigante.Impactos==1,"El moco llega al punto anunciado");
        Check(Vector2.Distance(gigante.UltimoImpacto,destino)<.0001f&&!vuelo.enabled&&!jefe.transform.Find("Destino anunciado del moco gigante").GetComponent<SpriteRenderer>().enabled,
            "Impacto y marcador coinciden exactamente y el aviso se retira al aterrizar");
        Check(jugador.VidaActual==3&&danioRegistrado==0,"Salir del círculo durante el vuelo evita el daño");yield return Foto("07-Salpicadura");
        yield return Esperar(()=>termino,"La salpicadura se disipa y termina la recuperación");
        Check(!(bool)typeof(AtaqueMocoGiganteRenato).GetProperty("Disponible",Privado).GetValue(gigante),"El gigante respeta su recarga entre ataques");
        Poner(gigante,"siguiente",0f);rb.position=new Vector2(0,piso+1.01f);rb.linearVelocity=Vector2.zero;
        termino=false;sonda.StartCoroutine(Gigante());yield return new WaitForSeconds(.7f);
        Check(jugador.VidaActual==3,"Permanecer en el aviso no daña antes del lanzamiento");
        yield return Esperar(()=>gigante.Impactos==2,"El segundo gigante alcanza la cancha");
        Check(jugador.VidaActual==2&&danioRegistrado==1,"Quedarse en el área recibe daño exactamente una vez al impacto");
        yield return Esperar(()=>termino,"El segundo impacto termina sin daño residual");
        jugador.OnDanioRecibido-=Contar;
        Poner(gigante,"siguiente",0f);sonda.StartCoroutine(Gigante());yield return new WaitForSeconds(.25f);
        Invocar(fase,"RecibirEnergiaDevuelta",375);
        Check(!gigante.Activo&&!gigante.EnVuelo&&jefe.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name.Contains("gigante")).All(r=>!r.enabled),
            "La derrota del jefe cancela aviso, vuelo y salpicadura pendientes");
        yield return new WaitForSeconds(.5f);
        Check(!Bullet.Activas.Any(b=>b!=null&&b.gameObject.scene==jefe.gameObject.scene),"La despedida no conserva proyectiles activos");
        Object.FindFirstObjectByType<LevelManager>().ReintentarJuego();yield return null;yield return null;
        var nuevo=Object.FindFirstObjectByType<AtaqueMocoGiganteRenato>();
        Check(nuevo!=null&&!nuevo.Activo&&nuevo.Impactos==0&&Object.FindObjectsByType<EfectosRenatoFinal>(FindObjectsSortMode.None).Length==1,
            "Reintentar reinicia el gigante y conserva un único conjunto de efectos");
    }

    private static void Teclas(params Key[] teclas)=>InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(teclas));
    private static IEnumerator RecorridoJusticia()
    {
        Directory.CreateDirectory("Logs/RenatoFinal");yield return Cargar();
        var mover=jugador.GetComponent<PlayerMovement>();var rb=jugador.GetComponent<Rigidbody2D>();
        Bounds cuerpo=vista.Cuerpo.bounds;
        rb.position=new Vector2(cuerpo.center.x,cuerpo.min.y+cuerpo.size.y*.6f);rb.linearVelocity=Vector2.zero;
        jugador.RestaurarVida(3);Physics2D.SyncTransforms();yield return new WaitForFixedUpdate();yield return null;
        float piesAlGolpe=float.NaN,techoGolpe=float.NaN;
        Action medirGolpe=()=>{piesAlGolpe=jugador.GetComponent<Collider2D>().bounds.min.y;techoGolpe=Leer<Bounds>(jefe,"zonaSuperiorAnunciada").max.y;};
        jugador.OnDanioRecibido+=medirGolpe;
        bool termino=false;
        sonda.StartCoroutine(Mano());IEnumerator Mano(){yield return (IEnumerator)Invocar(jefe,"DarManotazo");termino=true;}
        yield return new WaitForSeconds(.34f);
        mover.enabled=true;rb.gravityScale=3f;
        Poner(mover,"enSuelo",false);Poner(mover,"saltosAereosRestantes",1);
        Teclas(Key.W);yield return null;yield return null;Teclas();
        Check(jugador.GetComponent<AnimacionAccionesMateo>().EstadoActual=="DobleSalto"&&rb.linearVelocity.y>0,
            "La salida vertical usa el doble salto real, sin invulnerabilidad ni teletransporte");
        yield return Esperar(()=>termino,"El manotazo superior termina después del salto");
        jugador.OnDanioRecibido-=medirGolpe;
        Check(jugador.VidaActual==3,"El doble salto temporizado supera la hitbox superior y evita el golpe"+
            (jugador.VidaActual<3?$": pies={piesAlGolpe}, techo={techoGolpe}":""));
        mover.enabled=false;rb.gravityScale=0f;rb.linearVelocity=Vector2.zero;
        jugador.Invulnerable=true;yield return Dorado();jugador.RestaurarVida(3);
        float piso=GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        rb.position=new Vector2(0,piso+1.01f);rb.linearVelocity=Vector2.zero;
        bool terminoGigante=false;
        sonda.StartCoroutine(Gigante());IEnumerator Gigante(){yield return (IEnumerator)Invocar(gigante,"Ejecutar",jugador);terminoGigante=true;}
        yield return Esperar(()=>gigante.EnVuelo,"El gigante está en vuelo antes de pausar");
        var dibujo=jefe.transform.Find("Moco gigante en vuelo");
        var pausa=Object.FindFirstObjectByType<PauseManager>();pausa.Pausar();
        Check(Time.timeScale==0f&&SesionJuego.EnPausa,"La pausa puede abrirse durante el ataque gigante");
        // Termina el frame de apertura antes de comparar dos posiciones bajo pausa.
        yield return null;
        Vector3 posicion=dibujo.position;int impactos=gigante.Impactos;
        yield return new WaitForSecondsRealtime(.18f);
        Check(Time.timeScale==0f&&Vector3.Distance(posicion,dibujo.position)<.001f&&gigante.Impactos==impactos&&jugador.VidaActual==3,
            $"La pausa congela vuelo, aviso e impacto sin daño diferido (tiempo={Time.timeScale}, distancia={Vector3.Distance(posicion,dibujo.position)}, vida={jugador.VidaActual})");
        pausa.Reanudar();rb.position+=Vector2.right*6f;rb.linearVelocity=Vector2.zero;
        yield return Esperar(()=>terminoGigante,"Reanudar completa y limpia el ataque pesado");

        rb.position=new Vector2(-2,piso+1.01f);rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();yield return null;
        var pared=new GameObject("Pared de prueba de moco regular");pared.layer=LayerMask.NameToLayer("Ground");
        pared.transform.position=rb.position+Vector2.right*.95f;
        var caja=pared.AddComponent<BoxCollider2D>();caja.size=new Vector2(.1f,3f);Physics2D.SyncTransforms();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Proyectiles/Renato Puente/BalaEnemigaAbanico.prefab");
        Bullet Moco(float distancia)
        {
            var b=Object.Instantiate(prefab,(Vector2)jugador.GetComponent<Collider2D>().bounds.center+Vector2.right*distancia,Quaternion.identity).GetComponent<Bullet>();
            Invocar(b,"DispararEnergia",fase,Vector2.left,8f,25,12,2.2f);return b;
        }
        int salud=jugador.VidaActual;var moco=Moco(2.2f);float ultimoX=moco.transform.position.x;
        float fin=Time.realtimeSinceStartup+2f;
        while(moco!=null&&Time.realtimeSinceStartup<fin){ultimoX=moco.transform.position.x;yield return null;}
        Check(moco==null&&ultimoX>=caja.bounds.min.x-.1f,"El barrido del moco regular impacta contra la pared sin atravesarla");
        Check(jugador.VidaActual==salud,"Una explosión pequeña al otro lado de la pared no aplica área invisible al jugador");
        Object.Destroy(pared);yield return null;
        moco=Moco(1.5f);yield return Esperar(()=>moco==null,"El moco regular llega al contacto directo");
        Check(jugador.VidaActual==salud-1,"Un contacto directo del moco sigue aplicando su daño una sola vez");
        yield return new WaitForSeconds(.15f);jugador.RestaurarVida(3);
        Mouse();yield return null;yield return null;
        object datos=Leer<object>(Object.FindFirstObjectByType<LevelManager>(),"estadisticas");
        int perfectosAntes=(int)datos.GetType().GetProperty("ParrysPerfectos",Privado).GetValue(datos);
        Mouse(false,true);yield return null;yield return null;yield return new WaitForSeconds(.105f);
        moco=Moco(.9f);yield return new WaitForSeconds(.04f);Mouse();
        Check(moco!=null&&!moco.EsReflejable&&jugador.GetComponent<VisualParryMateo>().Activo&&!jugador.GetComponent<VisualParryMateo>().Perfecto,
            "El contacto tardío dentro de la ventana devuelve el moco como parry normal");
        Check((int)datos.GetType().GetProperty("ParrysPerfectos",Privado).GetValue(datos)==perfectosAntes,
            "El parry normal no incrementa los perfectos en el nivel de Renato");
        foreach(var b in Bullet.Activas.ToArray())if(b!=null)Object.Destroy(b.gameObject);yield return null;
        var fx=jefe.GetComponent<EfectosRenatoFinal>();var recursos=Resources.Load<RecursosRenatoFinal>("RenatoFinal");
        Invocar(fx,"Impactar",(Vector2)vista.Cuerpo.bounds.center,false,0f);
        Invocar(fase,"RecibirEnergiaDevuelta",375);
        Check((AudioClip)typeof(EfectosRenatoFinal).GetProperty("UltimoSonido",Privado).GetValue(fx)==recursos.derrota,
            "El sonido de derrota tiene prioridad aunque el último impacto ocurra en el mismo frame");
    }
    private static IEnumerator RecorridoFlujo() => RecorridoCompleto(false);

    private static IEnumerator RecorridoCompleto(bool segundaVulnerable)
    {
        int recordAntes = PlayerPrefs.GetInt("record_nivel_Level1_Renato");
        SesionJuego.Reiniciar();
        PermitirReintento("Level1_Renato");
        yield return SceneManager.LoadSceneAsync("Level1_Renato");
        yield return null;
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jefe=Object.FindFirstObjectByType<BossController>();vida=jefe.GetComponent<Health>();fase=jefe.GetComponent<SegundaFaseRenato>();
        gigante=jefe.GetComponent<AtaqueMocoGiganteRenato>();vista=jefe.GetComponent<PresentacionRenato>();sonda=jugador.gameObject.AddComponent<SondaRenatoFinal>();
        var director=Object.FindFirstObjectByType<DirectorOleadas>();
        Check(!jefe.enabled&&vida.VidaActual==1000&&jugador.VidaActual==3,"El recorrido completo comienza con oleadas, jugador a vida completa y Renato todavía fuera de combate");
        Check(jugador.GetComponent<Collider2D>().bounds.min.y>=GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y-.1f,
            "Mateo aparece sobre la superficie jugable");
        // Asistencia explícita del recorrido: invulnerabilidad para observar todo el flujo,
        // sin tocar vida de enemigos ni del jefe. Los daños salen de balas/parrys reales.
        jugador.Invulnerable=true;Time.timeScale=2f;
        float fin=Time.realtimeSinceStartup+230f,siguienteSalto=Time.time+1f,saltoHasta=0f,parryHasta=0f,ultimoParry=-99f;
        bool vioFase2=false,vioOleadas=false;int perfectos=0,bloqueos=0;var patrones=new HashSet<string>();
        jugador.GetComponent<PlayerParry>().BloqueoConfirmado+=(p,perfecto)=>{bloqueos++;if(perfecto)perfectos++;};
        int ultimoNumero=1000;float ultimoCambio=Time.time;
        while(Time.realtimeSinceStartup<fin)
        {
            bool dialogo=(bool)typeof(SegundaFaseRenato).GetProperty("EnDialogo",Privado).GetValue(fase);
            if (Segunda && !vioFase2)
            {
                vioFase2 = true;
                if (segundaVulnerable) { jugador.Invulnerable = false; Time.timeScale = 1f; }
            }
            if (jugador.VidaActual <= 0) break;
            if(vioFase2&&vida.VidaActual==0)break;
            Vector3 destino=vida.GetComponent<Collider2D>().bounds.center;
            if(!jefe.enabled || Segunda && segundaVulnerable)
            {
                var enemigos=Object.FindObjectsByType<EnemigoMenor>(FindObjectsSortMode.None).Where(e=>e.Vida!=null&&e.Vida.VidaActual>0&&!e.Entrando).OrderBy(e=>Vector2.Distance(e.transform.position,jugador.transform.position)).ToArray();
                if(enemigos.Length>0){destino=enemigos[0].GetComponent<Collider2D>().bounds.center;vioOleadas=true;}
            }
            bool derecho=false;
            if(Segunda)
            {
                patrones.Add(fase.PatronActual??"");
                bool amenaza = false;
                var cuerpo = jugador.GetComponent<Collider2D>();
                foreach (var b in Bullet.Activas)
                {
                    if (b==null || !b.EsReflejable || !b.TryGetComponent(out ProyectilRenato moco)) continue;
                    Vector2 centro = b.transform.position;
                    float distancia = Vector2.Distance(cuerpo.ClosestPoint(centro), centro);
                    float radio = b.GetComponent<CircleCollider2D>().radius * Mathf.Abs(b.transform.lossyScale.x);
                    float avance = Leer<Vector2>(moco,"velocidad").magnitude * .052f;
                    if (distancia <= radio + .28f + avance) { amenaza = true; break; }
                }
                if(amenaza&&Time.time-ultimoParry>.66f){ultimoParry=Time.time;parryHasta=Time.time+.075f;}
                derecho=Time.time<parryHasta;
            }
            else if(!dialogo&&Time.time>=siguienteSalto)
            {
                saltoHasta=Time.time+.06f;siguienteSalto=Time.time+1.25f;
            }
            var ms=new MouseState{position=Camera.main.WorldToScreenPoint(destino)};
            if(!dialogo)ms=ms.WithButton(MouseButton.Left);if(derecho)ms=ms.WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current,ms);
            Teclas(!dialogo&&!Segunda&&Time.time<saltoHasta?new[]{Key.W}:Array.Empty<Key>());
            if(vida.VidaActual!=ultimoNumero){ultimoNumero=vida.VidaActual;ultimoCambio=Time.time;}
            if(vioFase2&&Time.time-ultimoCambio>45f){Debug.Log("Flujo: esperando devoluciones; vida="+vida.VidaActual+", bloqueos="+bloqueos+", patrón="+fase.PatronActual);ultimoCambio=Time.time;}
            yield return null;
        }
        Teclas();Mouse();Time.timeScale=1f;
        Check(vioOleadas&&director.JefeActivo,"Las oleadas terminan mediante disparos de Mateo y dan paso al jefe");
        Check(vioFase2,"Los disparos de Mateo agotan realmente la primera barra y activan la segunda");
        Check(vida.VidaActual==0&&bloqueos>0&&perfectos>0,"Los proyectiles devueltos por parry real agotan la segunda barra: bloqueos="+bloqueos+", perfectos="+perfectos);
        if (segundaVulnerable) Check(!jugador.Invulnerable && jugador.VidaActual>0,
            "Segunda barra completa con los refuerzos activos y Mateo vulnerable a velocidad normal. Vida restante: "+jugador.VidaActual);
        patrones.Remove("");
        Check(patrones.Count >= 2,
            "Variantes observadas durante el combate: " + string.Join(", ", patrones));
        Check(!gigante.Activo&&!Bullet.Activas.Any(b=>b!=null&&b.gameObject.scene==jefe.gameObject.scene),"La derrota definitiva cancela áreas y limpia todos los proyectiles");
        Check((AudioClip)typeof(EfectosRenatoFinal).GetProperty("UltimoSonido",Privado).GetValue(jefe.GetComponent<EfectosRenatoFinal>())==Resources.Load<RecursosRenatoFinal>("RenatoFinal").derrota,
            "La última devolución reproduce realmente el evento sonoro de derrota");
        yield return Foto("09-Renato-derrotado");
        yield return new WaitForSecondsRealtime(1.25f);
        for(int i=0;i<3;i++){yield return Tecla(Key.Enter);yield return null;}
        yield return Esperar(()=>GameObject.Find("Resultados del combate")!=null,"La despedida completa conduce a los resultados");
        var gestor=Object.FindFirstObjectByType<LevelManager>();object datos=Leer<object>(gestor,"estadisticas");
        var formula=Leer<object>(gestor,"puntuacion");object puntos=formula.GetType().GetMethod("Calcular",Privado).Invoke(formula,new[]{datos});
        int total=new[]{"Parry","Danio","Tiempo"}.Sum(n=>(int)puntos.GetType().GetField(n,Privado).GetValue(puntos));
        int registrado=(int)puntos.GetType().GetProperty("Total",Privado).GetValue(puntos);
        int recordEsperado = Mathf.Max(recordAntes, total);
        Check(total==registrado&&total>=0&&total<=10000&&PlayerPrefs.GetInt("record_nivel_Level1_Renato")==recordEsperado,
            "Resultados suma las categorías y conserva el récord de esta victoria: "+total);
        string rango=(string)formula.GetType().GetMethod("Clasificar",Privado).Invoke(formula,new object[]{total});
        Check(GameObject.Find("Resultados del combate").GetComponentsInChildren<TMP_Text>().Any(t=>t.text==rango),
            "Los resultados muestran la clasificación calculada: "+rango);
        int pEstadisticas=(int)datos.GetType().GetProperty("ParrysPerfectos",Privado).GetValue(datos);
        Check(pEstadisticas==perfectos,"Las estadísticas registran cada parry perfecto confirmado y ninguno de los intentos vacíos");
        float tFinal=(float)datos.GetType().GetProperty("Segundos",Privado).GetValue(datos);yield return new WaitForSecondsRealtime(.15f);
        Check(Mathf.Approximately(tFinal,(float)datos.GetType().GetProperty("Segundos",Privado).GetValue(datos)),"El reloj permanece detenido en resultados");
        yield return Capturar("Victoria",1280,720);
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.GetComponentInChildren<TMP_Text>()?.text=="Revancha").onClick.Invoke();
        yield return null;yield return null;
        gestor=Object.FindFirstObjectByType<LevelManager>();object nuevos=Leer<object>(gestor,"estadisticas");
        Check((int)nuevos.GetType().GetProperty("ParrysPerfectos",Privado).GetValue(nuevos)==0&&
            (int)nuevos.GetType().GetProperty("DanioRecibido",Privado).GetValue(nuevos)==0&&PlayerPrefs.GetInt("record_nivel_Level1_Renato")==recordEsperado,
            "Revancha desde victoria reinicia las estadísticas y conserva el récord");
        Check(!Object.FindFirstObjectByType<BossController>().enabled&&Object.FindFirstObjectByType<AtaqueMocoGiganteRenato>().Impactos==0,
            "La revancha completa reinicia oleadas, patrones y fase inicial");
        gestor.VolverASeleccion();yield return null;yield return null;
        Check(SceneManager.GetActiveScene().name=="LevelSelect"&&ProgresoJuego.PuedeJugarNivel(1),"Volver al selector conserva Padre Pasta disponible");
    }
    private static void Mouse(bool izquierdo=false,bool derecho=false)
    {
        var s=new MouseState{position=Camera.main.WorldToScreenPoint(jugador.transform.position+Vector3.right*8f)};
        if(izquierdo)s=s.WithButton(MouseButton.Left);if(derecho)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current,s);
    }
    private static bool Dash=>(bool)typeof(PlayerMovement).GetProperty("HaciendoDash",Privado).GetValue(jugador.GetComponent<PlayerMovement>());
    private static IEnumerator RecorridoControles()
    {
        Directory.CreateDirectory("Logs/RenatoFinal");yield return Cargar();
        var rb=jugador.GetComponent<Rigidbody2D>();var mover=jugador.GetComponent<PlayerMovement>();
        mover.enabled=true;jugador.GetComponent<PlayerShooting>().enabled=true;
        // Quitar sólo el apoyo de prueba reproduce el primer paso físico al salir del borde.
        var apoyo = new GameObject("Apoyo temporal de prueba");
        apoyo.layer = LayerMask.NameToLayer("Ground");
        var plataforma = apoyo.AddComponent<BoxCollider2D>();
        plataforma.size = new Vector2(2f,.2f);
        apoyo.transform.position = new Vector2(0, GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y + 3f);
        rb.position = new Vector2(0, apoyo.transform.position.y + 1.11f);
        rb.gravityScale = 3f;
        Physics2D.SyncTransforms();
        yield return new WaitForSeconds(.18f);
        Check(Leer<bool>(mover,"enSuelo"),"Mateo se apoya en la plataforma de prueba");
        plataforma.enabled = false;
        yield return new WaitForFixedUpdate();
        Teclas(Key.W);yield return null;yield return null;Teclas();
        Check(rb.linearVelocity.y > 0 && Leer<int>(mover,"saltosAereosRestantes")==1,
            "Saltar justo al perder el apoyo conserva la carga de doble salto");
        Object.Destroy(apoyo);
        rb.linearVelocity = Vector2.zero;
        rb.position=new Vector2(0,GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y+1.01f);rb.gravityScale=3;
        Mouse();yield return new WaitForSeconds(.2f);
        Teclas(Key.W);yield return null;yield return null;Teclas();yield return new WaitForSeconds(.08f);
        Check(rb.linearVelocity.y>0,"W conserva el salto físico en Renato");
        Teclas(Key.W);yield return null;yield return null;Teclas();
        Check(jugador.GetComponent<AnimacionAccionesMateo>().EstadoActual=="DobleSalto","W nuevamente activa el doble salto");
        bool disparoDuranteDash=false;
        Action<Bullet,Vector3> registrar=(b,p)=>disparoDuranteDash|=Dash&&b.transform.parent==null;
        var evento=typeof(PlayerShooting).GetEvent("DisparoCreado",Privado);
        evento.GetAddMethod(true).Invoke(jugador.GetComponent<PlayerShooting>(),new object[]{registrar});
        Teclas(Key.D,Key.Space);Mouse(true,true);
        yield return Esperar(()=>Dash,"El dash se inicia durante el doble salto");Teclas();
        yield return new WaitForFixedUpdate();
        Check(jugador.GetComponent<VisualParryMateo>().Activo,"El clic derecho abre parry durante el dash");
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Proyectiles/Renato Puente/BalaEnemigoMenor.prefab");
        bool bloqueoReal=false; jugador.GetComponent<PlayerParry>().BloqueoConfirmado+=(p,perfecto)=>bloqueoReal|=perfecto;
        var bala=Object.Instantiate(prefab,jugador.GetComponent<Collider2D>().bounds.center+Vector3.right*.9f,Quaternion.identity).GetComponent<Bullet>();
        bala.Disparar(Vector2.left);yield return new WaitForSeconds(.04f);
        Check(bloqueoReal&&jugador.GetComponent<VisualParryMateo>().Perfecto,"El contacto físico durante dash confirma un parry perfecto");
        Check(disparoDuranteDash,
            "Mantener disparo durante el dash crea un proyectil independiente");
        evento.GetRemoveMethod(true).Invoke(jugador.GetComponent<PlayerShooting>(),new object[]{registrar});
        Mouse(false,true);yield return new WaitForSeconds(.22f);Teclas(Key.Space);yield return null;yield return null;Teclas();
        Check(!Dash,"La recarga impide repetir dash inmediatamente");
        yield return new WaitForSeconds(.7f);
        Check(!jugador.GetComponent<VisualParryMateo>().Activo,"Mantener el botón derecho no reactiva el parry ni permite spam defensivo");
        Mouse();jugador.GetComponent<PlayerShooting>().enabled=false;jugador.Invulnerable=false;
        SesionJuego.VidasExtra=1;jugador.RecibirDanio(999);
        yield return new WaitForSeconds(.3f);
        var derrota=jugador.GetComponent<DerrotaMateoRenato>();
        Sprite primerCuadro=jugador.GetComponent<AnimacionAccionesMateo>().Imagen.sprite;
        Check(derrota.Reproduciendo&&primerCuadro.texture.name=="Mateo_DerrotaRenato2026","La derrota de Mateo reproduce sus nuevos dibujos");
        yield return new WaitForSeconds(.4f);
        Check(primerCuadro!=jugador.GetComponent<AnimacionAccionesMateo>().Imagen.sprite,"La caída de Mateo cambia de fotograma antes de Game Over");
        yield return Foto("08-Derrota-Mateo");
        yield return Esperar(()=>Time.timeScale==0,"La derrota termina en su pantalla de opciones");
        var boton=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.GetComponentInChildren<TMP_Text>()?.text=="Revancha");
        boton.onClick.Invoke();yield return null;yield return null;
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        Check(jugador.VidaActual==3&&Time.timeScale==1&&!jugador.GetComponent<DerrotaMateoRenato>().Reproduciendo,"Revancha restaura vida, controles y la pose normal");
        Check(Object.FindObjectsByType<AtaqueMocoGiganteRenato>(FindObjectsSortMode.None).Length==1&&
            SceneManager.GetActiveScene().GetRootGameObjects().All(r=>r.GetComponentsInChildren<Component>(true).All(c=>c!=null)),
            "El nivel repetido no duplica componentes ni contiene scripts faltantes");
        SesionJuego.VidasExtra=1;jugador.RecibirDanio(999);
        yield return Esperar(()=>Time.timeScale==0f,"Una segunda derrota sigue mostrando las opciones correctamente");
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount())
            .Any(i=>b.onClick.GetPersistentMethodName(i)=="CargarEscena")).onClick.Invoke();
        yield return null;yield return null;
        Check(SceneManager.GetActiveScene().name=="MainMenu"&&Time.timeScale==1f&&!SesionJuego.EnPausa,
            "Menú principal desde derrota vuelve al inicio y restablece el tiempo");
    }
}

[DefaultExecutionOrder(2000)]
public sealed class SondaRenatoFinal:MonoBehaviour
{
    public Action Observar;
    private void LateUpdate()=>Observar?.Invoke();
    public void Foto(string nombre)
    {
        var camara=Camera.main;var destino=RenderTexture.GetTemporary(1280,720,24);
        var previo=camara.targetTexture;var activo=RenderTexture.active;float aspecto=camara.aspect;
        try
        {
            camara.targetTexture=destino;camara.aspect=16f/9f;
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camara,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=destino});
            RenderTexture.active=destino;var textura=new Texture2D(1280,720,TextureFormat.RGB24,false);
            textura.ReadPixels(new Rect(0,0,1280,720),0,0);textura.Apply();
            File.WriteAllBytes("Logs/RenatoFinal/"+nombre+".png",textura.EncodeToPNG());Object.Destroy(textura);
        }
        finally{camara.targetTexture=previo;camara.aspect=aspecto;RenderTexture.active=activo;RenderTexture.ReleaseTemporary(destino);}
    }
}
