using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarMandoEsquivas
{
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static Gamepad mando;
    private static Health jugador;
    private static PlayerMovement movimiento;
    private static BoxCollider2D caja;
    private static PadrePasta padre;
    private static readonly string[] Claves = { "jefe_derrotado_0", "jefe_derrotado_1", "jefe_derrotado_2", "jefe_derrotado_3", "padre_pasta_fase_1_superada", "record_nivel_Level1_Renato", "record_nivel_Level2_PadrePasta" };
    private static bool soloCombate;
    private static bool soloMenus;
    public static void Run() { soloCombate=false; Ejecutar("Logs/MandoEsquivas", Recorrido); }
    public static void RunCombate() { soloCombate=true; Ejecutar("Logs/MandoCombate", Recorrido); }
    public static void RunPresion() => Ejecutar("Logs/PresionPadre", SoloPresion);
    public static void RunTeclado() => Ejecutar("Logs/MandoTeclado", Teclado);
    public static void RunMenus() => Ejecutar("Logs/MandoMenus", RecorridoMenus);
    private static IEnumerator RecorridoMenus()
    {
        soloMenus = true;
        soloCombate = false;
        try { yield return Recorrido(); }
        finally { soloMenus = false; }
    }
    private static IEnumerator Teclado()
    {
        mando=Gamepad.all.Last(g=>!g.native); AislarEntradas();
        try
        {
            yield return Cargar("Level1_Renato");
            MantenerTeclas(Key.D); yield return new WaitForSeconds(.06f);
            float velocidad=jugador.GetComponent<Rigidbody2D>().linearVelocity.x;
            MantenerTeclas(Key.D,Key.W); yield return new WaitForSeconds(.06f);
            Revisar(velocidad>5.9f&&Mathf.Abs(jugador.GetComponent<Rigidbody2D>().linearVelocity.x-velocidad)<.01f,
                "W+D conserva la velocidad horizontal de D al saltar; no introduce una reducción por normalización diagonal.");
            Revisar(jugador.GetComponent<Rigidbody2D>().linearVelocity.y>0f,"W conserva el salto de teclado.");
            MantenerTeclas();yield return new WaitForSeconds(.8f);
            MantenerTeclas(Key.S);yield return null;yield return null;
            Revisar(Agachado,"S sigue agachando después del salto de teclado.");
            MantenerTeclas();yield return null;yield return null;
            Estado(new GamepadState{leftStick=new Vector2(.5f,0)});yield return new WaitForSeconds(.1f);
            float analogica=jugador.GetComponent<Rigidbody2D>().linearVelocity.x;
            Revisar(analogica>.2f&&analogica<5f,"El mando conserva velocidad analógica independiente del teclado digital.");
            Estado(new GamepadState());
        }
        finally { SceneManager.sceneLoaded-=AislarUI; InputSystem.actions.devices=null; }
    }
    private static IEnumerator SoloPresion()
    {
        mando=Gamepad.all.Last(g=>!g.native); AislarEntradas();
        try { yield return PresionSegundaFase(); }
        finally { SceneManager.sceneLoaded-=AislarUI; InputSystem.actions.devices=null; }
    }
    private static InputDevice[] virtuales;
    private static void AislarEntradas()
    {
        virtuales=InputSystem.devices.Where(d=>!d.native).ToArray();
        InputSystem.actions.devices=virtuales;
        SceneManager.sceneLoaded+=AislarUI;
        AislarUI(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }
    private static void AislarUI(Scene escena,LoadSceneMode modo)
    {
        foreach(var modulo in Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None))
            if(modulo.actionsAsset!=null)modulo.actionsAsset.devices=virtuales;
    }
    private static void Revisar(bool ok, string mensaje) { Check(ok, mensaje); Debug.Log("[MandoEsquivas] " + mensaje); }
    private static object Leer(object o, string n) => o.GetType().GetField(n, Flags).GetValue(o);
    private static void Fijar(object o, string n, object valor) => o.GetType().GetField(n, Flags).SetValue(o, valor);
    private static void Llamar(object o, string n) => o.GetType().GetMethod(n, Flags).Invoke(o, null);
    private static bool Agachado => caja.size.y < 1.9f;
    private static void Estado(GamepadState estado) => InputSystem.QueueStateEvent(mando, estado);
    private static IEnumerator Boton(GamepadButton boton)
    {
        Estado(new GamepadState().WithButton(boton)); yield return null; yield return null;
        Estado(new GamepadState()); yield return null; yield return null;
    }
    private static void Vincular()
    {
        jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        movimiento = jugador.GetComponent<PlayerMovement>(); caja = jugador.GetComponent<BoxCollider2D>();
        padre = Object.FindFirstObjectByType<PadrePasta>();
    }
    private static void Limpiar()
    {
        foreach (Bullet bala in Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None)) Object.Destroy(bala.gameObject);
    }
    private static IEnumerator Cargar(string escena)
    {
        SesionJuego.Reiniciar(); PermitirReintento(escena); SceneManager.LoadScene(escena);
        yield return null; yield return null; Vincular();
        if (Object.FindFirstObjectByType<DirectorOleadas>() is DirectorOleadas director) director.enabled = false;
        if (padre != null) { padre.StopAllCoroutines(); Llamar(padre, "LimpiarAtaques"); }
        yield return new WaitForSeconds(.8f);
        Limpiar(); jugador.RestaurarVida(jugador.VidaMaxima);
    }
    private static IEnumerator Recorrido()
    {
        bool[] existian = Claves.Select(PlayerPrefs.HasKey).ToArray(); int[] valores = Claves.Select(k => PlayerPrefs.GetInt(k)).ToArray();
        File.WriteAllLines("Logs/MandoEsquivas/Dispositivos.txt", Gamepad.all.Where(g => g.native)
            .Select(g => $"NATIVO: {g.displayName}; layout={g.layout}; interfaz={g.description.interfaceName}; producto={g.description.product}"));
        mando = Gamepad.all.Last(g => !g.native);
        AislarEntradas();
        try
        {
            foreach (string clave in Claves.Take(5)) PlayerPrefs.SetInt(clave, 0);
            if (!soloCombate) yield return Menus();
            if (!soloMenus)
            {
                yield return Geometria("Level1_Renato");
                yield return Geometria("Level2_PadrePasta");
                yield return PresionSegundaFase();
            }
        }
        finally
        {
            for (int i = 0; i < Claves.Length; i++) if (existian[i]) PlayerPrefs.SetInt(Claves[i], valores[i]); else PlayerPrefs.DeleteKey(Claves[i]);
            PlayerPrefs.Save(); SesionJuego.Reiniciar();
            SceneManager.sceneLoaded-=AislarUI; InputSystem.actions.devices=null;
        }
    }
    private static IEnumerator Menus()
    {
        SesionJuego.Reiniciar(); SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        Revisar(EventSystem.current.currentSelectedGameObject != null, "El selector abre con foco visible.");
        Estado(new GamepadState { leftStick = Vector2.down }); yield return null; yield return null;
        Estado(new GamepadState()); yield return null;
        Revisar(EventSystem.current.currentSelectedGameObject != null, "El stick conserva un foco válido en el selector.");
        yield return Boton(GamepadButton.DpadUp);
        yield return Capturas("Selector");
        yield return Boton(GamepadButton.South);
        Revisar(SceneManager.GetActiveScene().name == "Level1_Renato", "A/Cruz elige Renato sin teclado.");
        Vincular(); jugador.Invulnerable = true;
        Object.FindFirstObjectByType<DirectorOleadas>().enabled = false;
        yield return new WaitForSeconds(.8f);
        float x = jugador.transform.position.x;
        Estado(new GamepadState { leftStick = Vector2.right }); yield return new WaitForSeconds(.15f);
        Estado(new GamepadState()); yield return null;
        Revisar(jugador.transform.position.x > x + .5f, "El stick izquierdo mueve al jugador mediante Player/Move.");
        Estado(new GamepadState { rightStick = Vector2.one.normalized, rightTrigger = 1f });
        yield return new WaitForSeconds(.15f);
        Revisar(movimiento.DireccionDisparo.x > .9f && movimiento.DireccionDisparo.y > .9f &&
            Bullet.Activas.Any(b => b.gameObject.layer == LayerMask.NameToLayer("PlayerBullet")), "El stick derecho apunta en diagonal y R2/RT dispara.");
        Estado(new GamepadState()); yield return null;
        yield return Boton(GamepadButton.South);
        Revisar(jugador.GetComponent<Rigidbody2D>().linearVelocity.y > 0f, "A/Cruz ejecuta el salto de combate.");
        yield return new WaitForSeconds(.85f);
        Estado(new GamepadState().WithButton(GamepadButton.RightShoulder)); yield return null; yield return null;
        Revisar((bool)jugador.GetComponent<PlayerParry>().GetType().GetProperty("EscudoActivo", Flags).GetValue(jugador.GetComponent<PlayerParry>()),
            "R1/RB activa la ventana original del parry.");
        Estado(new GamepadState()); yield return new WaitForSeconds(.25f);
        Estado(new GamepadState().WithButton(GamepadButton.East)); yield return null; yield return null;
        Revisar(Agachado && !SesionJuego.EnPausa, "B/Círculo agacha y no abre la pausa.");
        float alturaMando = caja.bounds.size.y, piesMando = caja.bounds.min.y;
        Estado(new GamepadState()); yield return null; yield return null;
        MantenerTeclas(Key.S); yield return null; yield return null;
        Revisar(Mathf.Abs(caja.bounds.size.y - alturaMando) < .001f && Mathf.Abs(caja.bounds.min.y - piesMando) < .025f,
            $"S y B/Círculo producen la misma hitbox: de 2,00 a {alturaMando:F2} unidades, pies fijos.");
        MantenerTeclas(); yield return null; yield return null;
        yield return Boton(GamepadButton.Start);
        Revisar(SesionJuego.EnPausa && Time.timeScale == 0f && EventSystem.current.currentSelectedGameObject != null,
            "Options/Start pausa y enfoca Continuar.");
        yield return Capturas("Pausa");
        yield return Boton(GamepadButton.East);
        Revisar(!SesionJuego.EnPausa, "B/Círculo continúa desde la pausa.");
        yield return Boton(GamepadButton.Start); yield return Boton(GamepadButton.DpadDown); yield return Boton(GamepadButton.South);
        yield return null; Vincular();
        Revisar(SceneManager.GetActiveScene().name == "Level1_Renato" && SesionJuego.VidasExtra == 3, "Reintentar desde la pausa funciona sólo con mando.");
        Object.FindFirstObjectByType<DirectorOleadas>().enabled = false;
        SesionJuego.VidasExtra = 1; jugador.Invulnerable = false; jugador.RecibirDanio(999);
        yield return new WaitForSecondsRealtime(1.65f);
        Revisar(Time.timeScale == 0f && EventSystem.current.currentSelectedGameObject != null, "Game Over abre con Revancha seleccionado.");
        yield return Capturas("GameOver");
        yield return Boton(GamepadButton.South); yield return null; Vincular();
        Revisar(jugador.VidaActual == jugador.VidaMaxima && SesionJuego.VidasExtra == 3, "A/Cruz reintenta desde Game Over.");
        yield return Boton(GamepadButton.Start); yield return Boton(GamepadButton.DpadDown); yield return Boton(GamepadButton.DpadDown); yield return Boton(GamepadButton.South);
        Revisar(SceneManager.GetActiveScene().name == "LevelSelect", "El mando vuelve al selector desde la pausa.");
        PlayerPrefs.SetInt("jefe_derrotado_0", 1);
        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        yield return Boton(GamepadButton.South); yield return null;
        Revisar(SceneManager.GetActiveScene().name == "Level2_PadrePasta", "El mando también elige Padre Pasta desbloqueado.");
    }
    private static IEnumerator Capturas(string nombre)
    {
        foreach (var formato in new[] { new Vector2Int(1280,720), new Vector2Int(2560,1080), new Vector2Int(1080,2340) })
            yield return Capturar(nombre, formato.x, formato.y, () =>
            {
                GameObject foco = EventSystem.current.currentSelectedGameObject;
                Revisar(foco != null && foco.activeInHierarchy && foco.GetComponent<Button>().IsInteractable(), $"{nombre} {formato}: foco en una opción activa.");
                foreach (TMP_Text texto in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                {
                    texto.ForceMeshUpdate();
                    Revisar(!texto.isTextOverflowing, $"{nombre} {formato}: cabe {texto.name}.");
                }
            });
    }
    private static IEnumerator LanzarAlta(string escena, bool alta)
    {
        if (padre != null) padre.StartCoroutine("NotaHorizontal", alta);
        else
        {
            var ataque = Object.FindObjectsByType<AtaqueExterno>(FindObjectsSortMode.None).First(a => (int)Leer(a,"patron") == 0);
            Fijar(ataque,"laterales",alta ? 0 : 1);
            ataque.StartCoroutine(ataque.Ejecutar(jugador.transform));
        }
        float limite = Time.time + 3f;
        while (!Bullet.Activas.Any(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")) && Time.time < limite) yield return null;
        Revisar(Bullet.Activas.Any(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")), escena + ": el patrón real emite su proyectil.");
    }
    private static IEnumerator Geometria(string escena)
    {
        yield return Cargar(escena);
        float altoPie = caja.bounds.size.y, pies = caja.bounds.min.y;
        Revisar(Mathf.Abs(altoPie - 2f) < .01f, escena + ": altura vulnerable de pie medida en la escena: 2,00.");
        int salud = jugador.VidaActual;
        yield return LanzarAlta(escena, true);
        float limite = Time.time + 3f;
        while (jugador.VidaActual == salud && Time.time < limite) yield return null;
        Revisar(jugador.VidaActual < salud, escena + ": el proyectil alto real golpea estando de pie.");
        if (padre != null) { padre.StopAllCoroutines(); Llamar(padre,"LimpiarAtaques"); }
        foreach (var ataque in Object.FindObjectsByType<AtaqueExterno>(FindObjectsSortMode.None)) { ataque.StopAllCoroutines(); ataque.Cancelar(); }
        Limpiar(); jugador.RestaurarVida(salud); yield return null;
        foreach (bool conMando in new[] { true, false })
        {
            if (conMando) Estado(new GamepadState().WithButton(GamepadButton.East)); else MantenerTeclas(Key.S);
            yield return null; yield return null;
            Revisar(Mathf.Abs(caja.bounds.size.y - altoPie * .72f) < .01f && Mathf.Abs(caja.bounds.min.y-pies)<.025f,
                escena + (conMando ? ": B/Círculo" : ": S") + " baja la hitbox 0,56 unidades sin levantar los pies.");
            yield return LanzarAlta(escena, true);
            Bullet alta = Bullet.Activas.First(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet"));
            var colision = alta.GetComponent<CircleCollider2D>();
            var imagen = alta.GetComponent<SpriteRenderer>();
            Physics2D.SyncTransforms();
            Revisar(colision.bounds.min.y > caja.bounds.max.y + .07f && imagen.bounds.min.y > caja.bounds.max.y + .06f,
                $"{escena}: dibujo y zona de impacto sobre la postura baja. Mínimo impacto {colision.bounds.min.y:F3}, dibujo {imagen.bounds.min.y:F3}, cabeza {caja.bounds.max.y:F3}, pies {caja.bounds.min.y:F3}.");
            yield return Capturar(escena + (conMando ? "-Mando" : "-Teclado"),1280,720);
            yield return new WaitForSeconds(2.4f);
            Revisar(jugador.VidaActual == salud, escena + (conMando ? ": mando" : ": teclado") + " evita el disparo alto por geometría, sin invulnerabilidad ni parry.");
            if (padre != null) { padre.StopAllCoroutines(); Llamar(padre,"LimpiarAtaques"); }
            foreach (var a in Object.FindObjectsByType<AtaqueExterno>(FindObjectsSortMode.None)) { a.StopAllCoroutines(); a.Cancelar(); }
            Limpiar(); Estado(new GamepadState()); MantenerTeclas(); yield return null; yield return null;
        }
        Estado(new GamepadState().WithButton(GamepadButton.East)); yield return null; yield return null;
        yield return LanzarAlta(escena,false);
        limite=Time.time+3f; while(jugador.VidaActual==salud&&Time.time<limite)yield return null;
        Revisar(jugador.VidaActual<salud,escena+": agacharse no evita el proyectil bajo; exige otra respuesta.");
        Estado(new GamepadState()); Limpiar(); jugador.RestaurarVida(salud);
        if(padre!=null){padre.StopAllCoroutines();Llamar(padre,"LimpiarAtaques");}
        yield return null;
    }
    private static IEnumerator PresionSegundaFase()
    {
        yield return Cargar("Level2_PadrePasta");
        padre.GetComponent<Health>().RestaurarVida(padre.GetComponent<Health>().VidaMaxima/2);
        Llamar(padre,"RestaurarFase"); padre.GetComponent<Health>().Invulnerable=true;
        padre.StartCoroutine("Combate");
        float piso=caja.bounds.min.y, fin=Time.time+26f, destino=jugador.transform.position.x;
        int anteriorAviso=0, abanicos=0, altas=0, bajas=0, caidas=0;
        float ultimoSalto=-10f, saltoHasta=-1f;
        float segundoSaltoEn=-1f;
        bool anteriorAlta=false, microAgachado=false, microSalto=false;
        var diagnostico=new System.Collections.Generic.List<string>();
        Action registrarDanio=()=>diagnostico.Add($"DAÑO t={Time.time:F3}; cuerpo={caja.bounds}; balas="+
            string.Join(";",Bullet.Activas.Where(b=>b!=null&&b.gameObject.layer==LayerMask.NameToLayer("EnemyBullet"))
                .Select(b=>$"{b.transform.position}, v={b.GetComponent<Rigidbody2D>().linearVelocity}")));
        jugador.OnDanioRecibido+=registrarDanio;
        while(Time.time<fin&&jugador.VidaActual==jugador.VidaMaxima)
        {
            var avisos=padre.GetComponentsInChildren<LineRenderer>().Where(l=>l.enabled&&l.gameObject.activeInHierarchy&&l.name!="Cable del parlante").ToArray();
            var micro=avisos.FirstOrDefault(l=>l.transform.parent.name=="Trayectoria del micrófono");
            if(micro!=null&&micro.transform.parent.GetInstanceID()!=anteriorAviso)
            {
                anteriorAviso=micro.transform.parent.GetInstanceID(); abanicos++;
                var lineas=avisos.Where(l=>l.transform.parent==micro.transform.parent).ToArray();
                destino=ElegirHueco(lineas,piso,out microAgachado,out microSalto);
                diagnostico.Add($"Micrófono {abanicos}: desde {jugador.transform.position} hacia x={destino}; agachar={microAgachado}; salto={microSalto}; trayectorias="+
                    string.Join(";",lineas.Select(l=>$"{l.GetPosition(0)} -> {l.GetPosition(1)}")));
            }
            var borde=avisos.FirstOrDefault(l=>l.transform.parent.name=="Trayectoria del borde");
            if(borde!=null&&borde.transform.parent.GetInstanceID()!=anteriorAviso)
            {anteriorAviso=borde.transform.parent.GetInstanceID();anteriorAlta=borde.GetPosition(0).y>piso+1f;if(anteriorAlta)altas++;else bajas++;destino=jugador.transform.position.x;microAgachado=false;microSalto=false;}
            var ondas=avisos.FirstOrDefault(l=>l.transform.parent.name=="Trayectorias del aterrizaje");
            if(ondas!=null&&ondas.transform.parent.GetInstanceID()!=anteriorAviso)
            {anteriorAviso=ondas.transform.parent.GetInstanceID();caidas++;float xCaida=ondas.GetPosition(0).x;destino=Mathf.Clamp(xCaida+(xCaida> -2f?-2.8f:2.8f),-8.5f,3.4f);microSalto=false;microAgachado=false;}
            bool agachar=false, saltar=false;
            foreach(Bullet bala in Bullet.Activas)
            {
                if(bala==null||bala.gameObject.layer!=LayerMask.NameToLayer("EnemyBullet"))continue;
                Vector2 velocidad=bala.GetComponent<Rigidbody2D>().linearVelocity;
                float dx=jugador.transform.position.x-bala.transform.position.x;
                bool acercandose=dx*velocidad.x>0f;
                if(microSalto&&acercandose&&Mathf.Abs(dx)<3.5f&&Time.time-ultimoSalto>.9f)
                {saltar=true;ultimoSalto=Time.time;saltoHasta=Time.time+.04f;segundoSaltoEn=Time.time+.26f;}
                if(Mathf.Abs(velocidad.y)<.01f&&bala.transform.position.y>piso+1f&&bala.transform.position.y<piso+2.1f&&
                    ((acercandose&&Mathf.Abs(dx)<3.5f)||Mathf.Abs(dx)<1.1f))agachar=true;
                if(Mathf.Abs(velocidad.y)<.01f&&bala.transform.position.y<piso+.7f&&acercandose&&Mathf.Abs(dx)<2.5f&&Time.time-ultimoSalto>.45f)
                {saltar=true;ultimoSalto=Time.time;saltoHasta=Time.time+.04f;}
            }
            agachar|=borde!=null&&anteriorAlta;
            agachar|=microAgachado&&Mathf.Abs(destino-jugador.transform.position.x)<.2f;
            if(segundoSaltoEn>0f&&Time.time>=segundoSaltoEn){saltar=true;saltoHasta=Time.time+.04f;segundoSaltoEn=-1f;}
            var estado=new GamepadState{leftStick=new Vector2(Mathf.Abs(destino-jugador.transform.position.x)>.12f?Mathf.Sign(destino-jugador.transform.position.x):0f,0),rightStick=Vector2.right,rightTrigger=1f};
            if(agachar)estado=estado.WithButton(GamepadButton.East);
            if(saltar||Time.time<saltoHasta)estado=estado.WithButton(GamepadButton.South);
            Estado(estado);yield return null;
        }
        Estado(new GamepadState());
        jugador.OnDanioRecibido-=registrarDanio;
        diagnostico.Add($"Final: {jugador.transform.position}; destino {destino}; salud {jugador.VidaActual}/{jugador.VidaMaxima}");
        File.WriteAllLines("Logs/PresionPadre-Diagnostico.txt",diagnostico);
        yield return Capturar("Secuencia-exigente",1280,720);
        Revisar(jugador.VidaActual==jugador.VidaMaxima,$"La secuencia exigente de fase 2 se esquiva con movimiento, salto y agachado, sin dash/parry/invulnerabilidad. Salud {jugador.VidaActual}/{jugador.VidaMaxima}; micrófono {abanicos}, altas {altas}, bajas {bajas}, caídas {caidas}.");
        Revisar(abanicos>=2&&altas>=1&&bajas>=1&&caidas>=1,"La comprobación incluye todos los patrones y el abanico ampliado de la segunda fase.");
    }
    private static float ElegirHueco(LineRenderer[] lineas,float piso,out bool agachar,out bool salto)
    {
        float actual=jugador.transform.position.x, mejor=actual, mejorMargen=float.NegativeInfinity;
        agachar=false;salto=true;
        for(float x=Mathf.Max(-8.5f,actual-3.2f);x<=Mathf.Min(3.4f,actual+3.2f);x+=.2f)
        {
            foreach(bool bajo in new[]{false,true})
            {
            float alto=bajo?1.44f:2f;
            float margen=float.PositiveInfinity;
            foreach(var l in lineas)
            {
                Vector2 origen=l.GetPosition(0), dir=(l.GetPosition(1)-l.GetPosition(0)).normalized;
                if(Mathf.Abs(dir.x)<.01f)continue;
                float y=origen.y+(x-origen.x)*dir.y/dir.x;
                float separacion=Mathf.Abs(y-(piso+alto*.5f))-(alto*.5f+.19f+.7f*Mathf.Abs(dir.y/dir.x));
                margen=Mathf.Min(margen,separacion);
            }
            float puntuacion=margen-Mathf.Abs(x-actual)*.03f-(bajo?.03f:0f);
            if(puntuacion>mejorMargen){mejorMargen=puntuacion;mejor=x;agachar=bajo;salto=margen<.04f;}
            }
        }
        if(salto){mejor=Mathf.Max(-8.5f,actual-3.2f);agachar=false;}
        return mejor;
    }
}
