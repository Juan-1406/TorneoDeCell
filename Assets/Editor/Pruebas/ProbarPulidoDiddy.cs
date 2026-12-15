using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarPulidoDiddy
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static DiddyGonzalez jefe;
    private static Health[] jugadores;
    private static bool terminada;
    private static object Campo(string nombre) => typeof(DiddyGonzalez).GetField(nombre, Privado).GetValue(jefe);
    private static object Invocar(string nombre, params object[] args) => typeof(DiddyGonzalez).GetMethod(nombre, Privado).Invoke(jefe, args);
    private static bool Prop(string nombre) => (bool)typeof(DiddyGonzalez).GetProperty(nombre, Privado).GetValue(jefe);
    private static IEnumerator Rutina(string nombre) => (IEnumerator)Invocar(nombre);
    private static IEnumerator Vigilar(IEnumerator rutina) { terminada = false; yield return rutina; terminada = true; }
    private static IEnumerator Esperar(Func<bool> condicion, string texto, float segundos = 12)
    {
        float fin = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), texto);
    }
    private static MonoBehaviour[] Vistas(string tipo) => Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Where(m => m != null && m.GetType().Name == tipo).ToArray();
    private static TMP_Text[] Textos() => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
    public static void Run()
    {
        Ejecutar("Logs/Diddy-Pulido", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, EditorApplication.timeSinceStartup + 360);
    }

    public static void RunDisparos() => Ejecutar("Logs/Diddy-Disparos-Parry", Disparos);

    private static IEnumerator Disparos()
    {
        var config = typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo");
        config.GetMethod("ReiniciarPorDefecto", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        RuntimeAnimatorController controlador = null;
        float radio = 0;
        foreach (string escena in new[] { "Level1_Renato", "Level2_PadrePasta", "Level3_Diddy" })
        {
            PermitirReintento(escena); SceneManager.LoadScene(escena); yield return null; yield return null;
            jugadores = GameObject.FindGameObjectsWithTag("Player").Select(g => g.GetComponent<Health>()).ToArray();
            foreach (var h in jugadores) h.Invulnerable = true;
            jefe = Object.FindFirstObjectByType<DiddyGonzalez>(); jefe?.StopAllCoroutines();
            var anteriores = Bullet.Activas.ToArray();
            typeof(PlayerMovement).GetMethod("OrientarEntrada", Privado).Invoke(jugadores[0].GetComponent<PlayerMovement>(), new object[] { 1f });
            typeof(PlayerShooting).GetMethod("Disparar", Privado).Invoke(jugadores[0].GetComponent<PlayerShooting>(), null);
            var bala = Bullet.Activas.Except(anteriores).Single(b => b.gameObject.layer == LayerMask.NameToLayer("PlayerBullet"));
            var neon = bala.GetComponent<VisualProyectilNeon>();
            Check(neon != null && bala.GetComponent<SpriteRenderer>().forceRenderingOff, "El disparo real de Mateo utiliza el arte animado en " + escena + ".");
            var animacion = neon.Imagen.GetComponent<Animator>();
            float radioActual = bala.GetComponent<CircleCollider2D>().radius * Mathf.Abs(bala.transform.lossyScale.x);
            if (controlador == null) { controlador = animacion.runtimeAnimatorController; radio = radioActual; }
            Vector3 escalaVisual = neon.Imagen.transform.lossyScale;
            Check(animacion.runtimeAnimatorController == controlador && Mathf.Abs(escalaVisual.x - 2) < .001f && Mathf.Abs(escalaVisual.y - 2) < .001f,
                "El controlador y la escala visual coinciden con el nivel 1 en " + escena + ".");
            Check(Mathf.Abs(radio - radioActual) < .001f && Mathf.Abs(bala.GetComponent<Rigidbody2D>().linearVelocity.magnitude - 24) < .01f &&
                (int)typeof(Bullet).GetField("danio", Privado).GetValue(bala) == 10, "El aspecto conserva tamaño de colisión, velocidad y daño del disparo en " + escena + ".");
            Sprite primero = neon.Imagen.sprite; yield return new WaitForSeconds(.12f);
            Check(neon.Imagen.sprite != primero, "El proyectil cambia de fotograma durante el vuelo en " + escena + ".");
            Object.Destroy(bala.gameObject); yield return null;
        }
        Invocar("ComenzarFase2");
        yield return Esperar(() => !Prop("CambiandoDeFase"), "Se prepara la fase 2 para comprobar el parry de cámaras.", 18);
        jefe.StopAllCoroutines();
        var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar();
        GameObject.Find("BotonControles").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return null;
        var textos = Textos();
        Check(textos.Any(t => t.text == "R1") && textos.Any(t => t.text == "L2") && textos.All(t => !t.text.Contains("RB") && !t.text.Contains("LT")),
            "La ayuda del parry de mando muestra R1 y L2 de PlayStation sin equivalentes de Xbox.");
        yield return Capturar("01-Controles-PlayStation", 1280, 720);
        yield return Capturar("01-Controles-PlayStation", 1080, 2340);
        var menu = Vistas("VistaMenuCombate").First(m => m.gameObject.activeInHierarchy);
        menu.GetType().GetMethod("CerrarControlesSiAbierto", Privado).Invoke(menu, null); pausa.Reanudar();
        yield return null;
        var jugador = jugadores[0]; jugador.RestaurarVida(3); jugador.Invulnerable = false;
        Vector2 centro = jugador.GetComponent<Collider2D>().bounds.center;
        var antes = Bullet.Activas.ToArray();
        Invocar("DispararDron2", centro + Vector2.left * 3f, centro);
        var proyectil = Bullet.Activas.Except(antes).Single();
        Check(proyectil.EsReflejable, "Los proyectiles emitidos por las cámaras de fase 2 aceptan parry.");
        Check(Mathf.Abs(proyectil.GetComponent<SpriteRenderer>().bounds.size.x - .80f) < .01f,
            "El proyectil de cámara tiene un ancho visual de 0,80, mayor que el anterior de 0,65.");
        yield return null;
        Color colorDibujo = proyectil.GetComponent<SpriteRenderer>().color, colorEstela = proyectil.GetComponent<TrailRenderer>().startColor;
        Debug.Log("CAMARA_COLORES dibujo=" + colorDibujo + " estela=" + colorEstela);
        Check(colorDibujo == Color.white && Vector4.Distance(colorEstela, new Color(1f,.65f,.12f) * new Color(1,1,1,.55f)) < .01f,
            "El proyectil de cámara conserva el color original del dibujo y de la estela sin teñirse de rosado.");
        Time.timeScale = 0; yield return Capturar("02-Proyectil-camara-parry", 1280, 720); Time.timeScale = 1;
        Object.Destroy(proyectil.gameObject);
        var parry = jugador.GetComponent<PlayerParry>();
        parry.StartCoroutine((IEnumerator)typeof(PlayerParry).GetMethod("Parry", Privado).Invoke(parry, null));
        antes = Bullet.Activas.ToArray();
        Invocar("DispararDron2", centro + Vector2.left * .9f, centro);
        proyectil = Bullet.Activas.Except(antes).Single();
        yield return Esperar(() => proyectil != null && proyectil.gameObject.layer == LayerMask.NameToLayer("PlayerBullet"),
            "La colisión real durante el parry devuelve el disparo de la cámara.", 1);
        Vector2 haciaDiddy = (Vector2)jefe.GetComponent<Collider2D>().bounds.center - (Vector2)proyectil.transform.position;
        Check(jugador.VidaActual == 3 && !proyectil.EsReflejable && Vector2.Dot(proyectil.GetComponent<Rigidbody2D>().linearVelocity, haciaDiddy) > 0,
            "La devolución protege al jugador y dirige el proyectil hacia Diddy.");
        var vidaJefe = jefe.GetComponent<Health>(); vidaJefe.Invulnerable = false; int hp = vidaJefe.VidaActual;
        yield return Esperar(() => vidaJefe.VidaActual < hp, "El disparo devuelto alcanza a Diddy y le causa daño.", 5);
        Check(vidaJefe.VidaActual == hp - 35, "La devolución aplica una sola vez los 35 puntos de daño configurados para los proyectiles de Diddy.");
        SceneManager.LoadScene("LevelSelect"); yield return null;
    }
    private static IEnumerator Aislado()
    {
        var mando = Gamepad.current;
        var externos = Gamepad.all.Where(g => g != mando && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        try { yield return Recorrido(); }
        finally { foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g); }
    }
    private static IEnumerator Recorrido()
    {
        var config = typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo");
        var estatico = BindingFlags.Static | BindingFlags.NonPublic;
        config.GetMethod("PrepararParaSelector", estatico).Invoke(null, null);
        config.GetMethod("MoverTeclado", estatico).Invoke(null, new object[] { -1 });
        config.GetMethod("MoverMando", estatico).Invoke(null, new object[] { 0, 1 });
        config.GetMethod("ConfirmarAsignacion", estatico).Invoke(null, null);
        PermitirReintento("Level3_Diddy"); SceneManager.LoadScene("Level3_Diddy"); yield return null; yield return null;
        jefe = Object.FindFirstObjectByType<DiddyGonzalez>(); jefe.StopAllCoroutines();
        jugadores = GameObject.FindGameObjectsWithTag("Player").Select(g => g.GetComponent<Health>()).ToArray();
        Check(jugadores.Length == 2, "Mateo y Lucas participan en la validación del pulido.");
        foreach (var h in jugadores) h.Invulnerable = true;
        yield return FaseUno(); yield return FaseDos(); yield return FaseTres();
        config.GetMethod("ReiniciarPorDefecto", estatico).Invoke(null, null);
        SceneManager.LoadScene("LevelSelect"); yield return null; yield return null;
        Check(!Vistas("IndicadorFocoDiddy").Any() && !Vistas("GuiaAscensoDiddy").Any() && !Vistas("EscudoCabinaDiddy").Any(),
            "Salir del nivel limpia los indicadores, escudos y guías del escenario.");
    }
    private static IEnumerator Capturas(string nombre)
    {
        float tiempo = Time.timeScale; Time.timeScale = 0;
        yield return Capturar(nombre, 1280, 720); yield return Capturar(nombre, 2560, 1080); yield return Capturar(nombre, 1080, 2340);
        Time.timeScale = tiempo;
    }
    private static IEnumerator FaseUno()
    {
        var shader = Resources.Load<Shader>("ContornoEstrellaDiddy");
        Check(shader != null && !ShaderUtil.ShaderHasError(shader), "El shader del contorno compila y está incluido en Resources para el ejecutable.");
        var banco = typeof(LevelManager).Assembly.GetType("BancoAudioTorneo");
        var sonidos = new[] { "DiddyAvisoFlashes", "DiddyAvisoFlotador", "DiddyAvisoOla" }.Select(n =>
            (AudioClip)banco.GetProperty(n, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).ToArray();
        Check(sonidos.Distinct().Count() == 3 && sonidos.Select(c => c.length).Distinct().Count() == 3,
            "Flashes, flotador y ola tienen señales con duración y timbre propios.");
        foreach (var clip in sonidos)
        {
            var datos = new float[clip.samples]; clip.GetData(datos, 0);
            Check(datos.Any(v => Mathf.Abs(v) > .05f) && datos.All(v => Mathf.Abs(v) < 1), "El aviso " + clip.name + " es audible y no satura.");
        }
        int antes = jefe.ProyectilesEmitidos;
        jefe.StartCoroutine(Vigilar((IEnumerator)Invocar("Flashes", false)));
        yield return Esperar(() => Bullet.Activas.Any(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")), "La ráfaga lanza sus estrellas.");
        var estrella = Bullet.Activas.First(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet"));
        var imagen = estrella.GetComponent<SpriteRenderer>();
        Check(imagen.sharedMaterial.shader == shader && imagen.sharedMaterial.GetVector("_RectSprite").z > 0,
            "La estrella real usa el contorno y limita su muestreo al cuadro de la animación.");
        float radio = estrella.GetComponent<CircleCollider2D>().radius * Mathf.Abs(estrella.transform.lossyScale.x);
        Check(Mathf.Abs(radio - .0945f) < .002f && Mathf.Abs(estrella.GetComponent<Rigidbody2D>().linearVelocity.magnitude - 8) < .02f,
            "El contorno conserva la colisión y la velocidad de las estrellas.");
        yield return new WaitForSeconds(.18f); yield return Capturas("01-Estrellas-contorno");
        yield return Esperar(() => terminada, "La ráfaga completa su patrón.");
        Check(jefe.ProyectilesEmitidos - antes == 7, "Se conservan los siete proyectiles de la ráfaga original.");
        Invocar("LimpiarFlashes");
    }
    private static IEnumerator FaseDos()
    {
        Invocar("ComenzarFase2"); yield return Esperar(() => !Prop("CambiandoDeFase"), "La transición al centro conserva su funcionamiento.");
        jefe.StopAllCoroutines();
        yield return Rutina("InvocarCamaras2");
        var dron = Object.FindFirstObjectByType<CamaraRoboticaDiddy>();
        int foco = Mathf.Clamp(Mathf.RoundToInt((dron.transform.position.x + 9) / 6), 0, 3);
        dron.GetComponent<Health>().RecibirDanio(1000); yield return null; yield return null;
        Check(Textos().Any(t => t.text.StartsWith("FOCO " + (foco + 1) + " · ")),
            "Destruir una cámara muestra el contador sobre su columna de luz.");
        var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar(); yield return null;
        float restante = (float)Invocar("TiempoFocoApagado2", foco);
        yield return new WaitForSecondsRealtime(.2f);
        Check(Mathf.Abs(restante - (float)Invocar("TiempoFocoApagado2", foco)) < .001f, "La pausa congela la ventaja del foco apagado.");
        pausa.Reanudar(); yield return Capturas("02-Foco-desactivado");
        yield return new WaitForSeconds(6.1f);
        Check(!Textos().Any(t => t.text.StartsWith("FOCO " + (foco + 1) + " · ")), "El contador desaparece al agotarse la desactivación.");
        jefe.GetComponent<Health>().RestaurarVida(500);
        Invocar("LimpiarFlashes");
        jefe.StartCoroutine(Vigilar(Rutina("Focos2"))); yield return new WaitForSeconds(.7f);
        var haz = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).First(r => r.name == "Advertencia amarilla" && r.enabled);
        float suelo = GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        var h = jugadores[0]; h.RestaurarVida(3);
        h.GetComponent<Rigidbody2D>().position = new Vector2(haz.transform.position.x, suelo + 1.05f);
        Physics2D.SyncTransforms(); yield return new WaitForSeconds(.2f);
        Check(h.VidaActual == 3 && Textos().Any(t => t.text == "PREPARA"), "Los corchetes de preparación avisan sin causar daño.");
        yield return Capturas("03-Foco-preparacion");
        yield return Esperar(() => Textos().Any(t => t.text == "X  PELIGRO"), "El foco cambia de forma y etiqueta al activar el daño.");
        yield return Esperar(() => h.VidaActual < 3, "La franja dentada coincide con la zona de daño real.", 2);
        h.Invulnerable = true; yield return Capturas("04-Foco-peligro");
        yield return Esperar(() => terminada, "El ataque de focos termina.");
        yield return null;
        Check(!Vistas("MarcaHazDiddy").Any(), "Al terminar los focos se retiran sus marcas del suelo.");
        Invocar("LimpiarFlashes");
        jefe.StartCoroutine(Vigilar(Rutina("Fotografia2"))); yield return new WaitForSeconds(.2f);
        int antes = jefe.ProyectilesEmitidos;
        Invocar("DispararDron2", new Vector2(0, suelo + 6), Vector2.zero);
        Check(Prop("DronesEnEspera2") && jefe.ProyectilesEmitidos == antes, "Las cámaras suspenden sus disparos durante la fotografía.");
        yield return Esperar(() => terminada, "La fotografía finaliza con su objetivo cooperativo."); yield return new WaitForSeconds(.3f);
        Check(!Prop("DronesEnEspera2"), "Las cámaras vuelven a estar disponibles después de la fotografía.");
        jefe.StartCoroutine(Vigilar(Rutina("Rayo2"))); yield return new WaitForSeconds(1f);
        antes = jefe.ProyectilesEmitidos;
        Invocar("DispararDron2", new Vector2(0, suelo + 6), Vector2.zero);
        Check(Prop("DronesEnEspera2") && jefe.ProyectilesEmitidos == antes, "Durante la preparación del rayo no se añaden disparos de cámaras.");
        yield return Esperar(() => terminada, "El rayo completa la carga, disparo y recuperación.");
        Check(!Prop("DronesEnEspera2"), "Las cámaras recuperan sus disparos tras la carga del rayo.");
        jefe.StopAllCoroutines();
    }
    private static Bullet DisparoReal(Vector3 punto)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jugador/Mateo/Proyectiles/Prefabs/Bala.prefab");
        var bala = Object.Instantiate(prefab, punto, Quaternion.identity).GetComponent<Bullet>(); bala.Disparar(Vector2.zero); return bala;
    }
    private static IEnumerator FaseTres()
    {
        Invocar("ComenzarFase3"); yield return Esperar(() => !Prop("CambiandoDeFase"), "El robot entra manteniendo las mejoras previas.");
        jefe.StopAllCoroutines(); foreach (var h in jugadores) h.Invulnerable = true;
        var partes = jefe.ComponentesRobot3;
        int hp = partes[3].Salud.VidaActual, total = jefe.GetComponent<Health>().VidaActual;
        var bala = DisparoReal(partes[3].GetComponent<Collider2D>().bounds.center);
        yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
        Check(partes[3].Salud.VidaActual == hp && jefe.GetComponent<Health>().VidaActual == total && (bala == null || !bala.GetComponent<Collider2D>().enabled),
            "La bala real rebota en la cabina protegida sin dañar componentes ni atravesarla.");
        Check(Textos().Any(t => t.text == "CABINA PROTEGIDA") && Vistas("EscudoCabinaDiddy").Length == 1,
            "El impacto protegido muestra un escudo hexagonal y un aviso legible.");
        yield return Capturas("05-Cabina-protegida");
        yield return new WaitForSeconds(.5f);
        Check(!Textos().Any(t => t.text == "CABINA PROTEGIDA"), "El aviso de protección se retira sin quedar fijo sobre el robot.");
        hp = partes[0].Salud.VidaActual; DisparoReal(partes[0].GetComponent<Collider2D>().bounds.center);
        yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
        var marca = Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None).Single(i => i.name == "Impacto en LANZAMISILES");
        Check(partes[0].Salud.VidaActual < hp && marca.color.a > .01f, "Un impacto real ilumina la fila del componente alcanzado en el HUD.");
        yield return Capturas("06-Componente-impactado"); yield return new WaitForSeconds(.4f);
        Check(marca.color.a == 0, "El énfasis del HUD se desvanece al terminar el impacto.");
        for (int i = 0; i < 3; i++) partes[i].Salud.RecibirDanio(10000);
        yield return null; yield return null;
        var guia = Vistas("GuiaAscensoDiddy").Single();
        Check(!partes[3].Salud.Invulnerable && guia.GetComponentsInChildren<LineRenderer>().Length == 2,
            "Al exponer la cabina aparecen las dos indicaciones de salto sobre las plataformas.");
        var plataforma = Object.FindFirstObjectByType<PlataformaRobotDiddy>();
        var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar(); yield return null;
        Vector3 posicion = plataforma.transform.position;
        yield return new WaitForSecondsRealtime(.2f);
        Check(plataforma.transform.position == posicion && guia != null, "Pausar conserva las plataformas y la guía de ascenso.");
        pausa.Reanudar(); yield return Capturas("07-Ascenso-final");
        yield return new WaitForSeconds(4.2f);
        Check(guia == null, "Las flechas de ascenso desaparecen automáticamente después de cuatro segundos.");
    }
}
