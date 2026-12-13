using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

// Pruebas de integración en Play Mode: escena real, física y recargas reales, a velocidad normal.
public static class ProbarMejorasRenato
{
    private const string Escena = "Level1_Renato";
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.Public | BindingFlags.NonPublic;
    private static Health jugador, jefe;
    private static LevelManager nivel;
    private static DirectorOleadas director;
    private static SegundaFaseRenato fase;
    private static int transformaciones;

    public static void Run() => Ejecutar("Logs/MejorasRenato", Pruebas);
    public static void RunVisuales() => Ejecutar("Logs/MejorasRenatoVisuales", Visuales);
    private static IEnumerator Visuales()
    {
        yield return Nueva(false);
        yield return Parry();
        yield return Vuelo();
        SesionJuego.Reiniciar();
    }
    private static void Check(bool condicion, string mensaje)
    {
        ProbarMenuPausa.Check(condicion, mensaje);
        Debug.Log("[MejorasRenato] " + mensaje);
    }
    private static object Leer(object objeto, string nombre) => objeto.GetType().GetField(nombre, Flags).GetValue(objeto);
    private static void Fijar(object objeto, string nombre, object valor) => objeto.GetType().GetField(nombre, Flags).SetValue(objeto, valor);
    private static object Llamar(object objeto, string nombre, params object[] valores) =>
        objeto.GetType().GetMethod(nombre, Flags).Invoke(objeto, valores);
    private static bool Dorado => (bool)typeof(SegundaFaseRenato).GetProperty("CombateTransformado", Flags).GetValue(fase);
    private static bool PuntoControl => (bool)typeof(SesionJuego).GetMethod("TienePuntoControlRenato", Flags).Invoke(null, new object[] { Escena });

    private static void Vincular()
    {
        jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jefe = GameObject.FindGameObjectWithTag("Boss").GetComponent<Health>();
        nivel = Object.FindFirstObjectByType<LevelManager>();
        director = Object.FindFirstObjectByType<DirectorOleadas>();
        fase = jefe.GetComponent<SegundaFaseRenato>();
        jugador.Invulnerable = true;
    }

    private static IEnumerator Nueva(bool saltarOleadas = true)
    {
        SesionJuego.Reiniciar();
        PermitirReintento(Escena);
        if (saltarOleadas) SesionJuego.GuardarProgresoOleadas(Escena, 3);
        SceneManager.LoadScene(Escena);
        yield return null;
        yield return null;
        Vincular();
        if (saltarOleadas) yield return new WaitUntil(() => director.JefeActivo);
    }

    private static IEnumerator Transformar()
    {
        jugador.Invulnerable = true;
        jefe.Invulnerable = false;
        Check(jefe.RecibirDanio(jefe.VidaActual), "La primera fase recibe el golpe final.");
        transformaciones++;
        Check(PuntoControl && !Dorado && !jefe.RecibirDanio(999),
            "El punto de control se activa al vencer la primera fase; los golpes repetidos no repiten la transición.");
        yield return new WaitUntil(() => Dorado);
        yield return null;
        Check(jefe.VidaActual == 375 && jefe.VidaMaxima == 375, "La fase dorada comienza con 375/375 de salud.");
    }

    private static IEnumerator MorirYReaparecer()
    {
        LevelManager anterior = nivel;
        jugador.Invulnerable = false;
        Check(jugador.RecibirDanio(999), "La muerte usa Health y descuenta una vida por la ruta de combate.");
        yield return new WaitUntil(() => anterior == null);
        yield return null;
        yield return null;
        Vincular();
    }

    private static IEnumerator Pruebas()
    {
        // Conserva los valores permanentes incluso al probar la victoria y los resultados.
        string[] claves = { "jefe_derrotado_0", "record_nivel_" + Escena };
        bool[] existian = claves.Select(PlayerPrefs.HasKey).ToArray();
        int[] valores = claves.Select(k => PlayerPrefs.GetInt(k)).ToArray();
        try
        {
            yield return PuntosDeControl();
            yield return Parry();
            yield return Vuelo();
            yield return FinDePartida();
        }
        finally
        {
            for (int i = 0; i < claves.Length; i++)
                if (existian[i]) PlayerPrefs.SetInt(claves[i], valores[i]); else PlayerPrefs.DeleteKey(claves[i]);
            PlayerPrefs.Save();
            SesionJuego.Reiniciar();
        }
    }

    private static IEnumerator PuntosDeControl()
    {
        yield return Nueva();
        Check(!PuntoControl && !Dorado && SesionJuego.VidasExtra == 3, "Una partida nueva comienza en la primera fase con tres vidas.");
        int saludPrimera = jefe.VidaMaxima;
        jefe.RecibirDanio(50);
        int saludAntes = jefe.VidaActual;
        yield return MorirYReaparecer();
        yield return new WaitUntil(() => director.JefeActivo);
        Check(SesionJuego.VidasExtra == 2 && !PuntoControl && !Dorado && jefe.VidaActual == saludAntes,
            "Morir en fase 1 conserva su comportamiento: vuelve a fase 1 con la salud guardada y dos vidas.");
        yield return Transformar();
        Vector3 inicioJefe = jefe.transform.position;
        yield return new WaitForSeconds(.1f);
        Vector3 inicioJugador = jugador.transform.position;
        Llamar(fase, "RecibirEnergiaDevuelta", 75);
        Check(jefe.VidaActual == 300, "El intento de fase 2 puede perder salud antes de morir Mateo.");
        jugador.transform.position += Vector3.right * 4f;
        jefe.transform.position += Vector3.left * 2f;
        Bullet anterior = CrearBala(jugador.transform.position + Vector3.up * 3f, Vector2.left);
        anterior.name = "Proyectil del intento anterior";
        FeedbackCombate.Emitir(jugador, Color.cyan);
        FeedbackCombate efectosAnteriores = Object.FindFirstObjectByType<FeedbackCombate>();
        yield return MorirYReaparecer();
        Check(SesionJuego.VidasExtra == 1 && PuntoControl && Dorado && jefe.VidaActual == 375 && jefe.VidaMaxima == 375,
            "Con una vida restante reaparece directamente en fase 2 y restaura 375, no los 300 del intento fallido.");
        Check(director.JefeActivo && director.IndiceOleada == 3 && transformaciones == 1 &&
            !Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == "¡La pelea sigue!"),
            "La recarga no repite oleadas, cuenta atrás ni transición de fase 1.");
        Check(anterior == null && efectosAnteriores == null && !Bullet.Activas.Any() && director.EnemigosActivos == 0,
            "Los proyectiles, efectos y refuerzos del intento anterior desaparecen al recargar.");
        yield return new WaitForSeconds(.1f);
        Check(Vector3.Distance(jefe.transform.position, inicioJefe) < .01f &&
            Vector3.Distance(jugador.transform.position, inicioJugador) < .12f && jugador.VidaActual == jugador.VidaMaxima,
            $"Mateo y Renato vuelven a sus posiciones iniciales; Mateo recupera su salud. Mateo {inicioJugador} → {jugador.transform.position}, Renato {inicioJefe} → {jefe.transform.position}, salud {jugador.VidaActual}/{jugador.VidaMaxima}.");
        Check(jefe.GetComponent<PresentacionRenato>().Visible && !jefe.GetComponent<SeguirCamaraX>().enabled &&
            jugador.GetComponent<PlayerMovement>().enabled && jugador.GetComponent<Rigidbody2D>().simulated,
            "El jefe dorado es visible y Mateo recupera controles y física.");
        yield return Capturar("01-reaparicion-fase-2", 1280, 720);
        float limiteDisparo = Time.time + 4.5f;
        while (Time.time < limiteDisparo && !Bullet.Activas.Any(b => b.GetComponent<ProyectilRenato>() != null)) yield return null;
        Check(Bullet.Activas.Any(b => b.GetComponent<ProyectilRenato>() != null),
            $"Renato vuelve a atacar después del punto de control. Origen {jefe.GetComponent<PresentacionRenato>().OrigenDisparo}, animación {jefe.GetComponent<PresentacionRenato>().Animador.GetCurrentAnimatorStateInfo(0).shortNameHash}.");
        jugador.Invulnerable = false;
        jugador.RecibirDanio(999);
        Check(SesionJuego.VidasExtra == 0 && !PuntoControl, "Al perder la última vida se elimina el punto de control.");
        LevelManager ultimo = nivel;
        yield return new WaitForSecondsRealtime(1.6f);
        Check(ultimo == nivel && Time.timeScale == 0f && ((GameObject)Leer(nivel, "panelGameOver")).activeInHierarchy,
            "La última muerte en fase 2 muestra el Game Over existente y no recarga la escena.");
        yield return Capturar("02-game-over-fase-2", 1280, 720);
        nivel.ReintentarJuego();
        yield return null;
        yield return null;
        Vincular();
        Check(!PuntoControl && !Dorado && jefe.VidaMaxima == saludPrimera && director.IndiceOleada == 0 && SesionJuego.VidasExtra == 3,
            "Reintentar desde Game Over inicia otra partida desde oleada 1 y primera fase.");
    }

    private static Bullet CrearBala(Vector2 posicion, Vector2 direccion)
    {
        Bullet prefab = AssetDatabase.LoadAssetAtPath<Bullet>(
            "Assets/_Project/Jefes/Renato/Proyectiles/Prefabs/BalaEnemigaAbanico.prefab");
        Bullet bala = Object.Instantiate(prefab, posicion, Quaternion.identity);
        bala.Disparar(direccion);
        return bala;
    }

    private static IEnumerator Parry()
    {
        director.enabled = false;
        PlayerParry parry = jugador.GetComponent<PlayerParry>();
        GameObject escudo = (GameObject)Leer(parry, "escudo");
        SpriteRenderer burbuja = escudo.GetComponent<SpriteRenderer>();
        float ventana = (float)Leer(parry, "ventanaParry");
        float recarga = (float)Leer(parry, "recargaParry");
        Check(Mathf.Approximately(ventana, .2f) && Mathf.Approximately(recarga, .6f), "El parry mantiene ventana de 0,2 s y recarga de 0,6 s.");
        Check(burbuja.sprite.name == "Burbuja parry facetada" && burbuja.sprite.texture.GetPixel(64, 64).a == 0f,
            "La nueva silueta tiene el centro transparente para dejar visible a Mateo.");
        int perfectos = 0;
        parry.ParryPerfecto += () => perfectos++;
        parry.StartCoroutine((IEnumerator)Llamar(parry, "Parry"));
        yield return Capturar("03-burbuja-parry", 1280, 720);
        yield return new WaitForSeconds(.3f);
        parry.StartCoroutine((IEnumerator)Llamar(parry, "Parry"));
        Bullet bala = CrearBala((Vector2)jugador.transform.position + Vector2.right * 1.1f, Vector2.left);
        float rapidez = bala.GetComponent<Rigidbody2D>().linearVelocity.magnitude;
        int salud = jugador.VidaActual;
        yield return new WaitUntil(() => bala == null || bala.gameObject.layer == LayerMask.NameToLayer("PlayerBullet"));
        Check(bala != null && perfectos == 1 && jugador.VidaActual == salud &&
            Mathf.Approximately(bala.GetComponent<Rigidbody2D>().linearVelocity.magnitude, rapidez * 1.5f),
            "Una colisión real devuelve el proyectil en la ventana perfecta sin alterar daño ni velocidad del parry.");
        SpriteRenderer anillo = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
            .FirstOrDefault(r => r.name == "Anillo parry exitoso" && r.gameObject.activeInHierarchy);
        Check(anillo != null && Vector2.Distance(anillo.transform.position, jugador.transform.position) < 1.2f,
            "El parry exitoso genera un anillo en el contacto y cinco chispas.");
        float escalaInicial = anillo.transform.localScale.x;
        float alphaInicial = anillo.color.a;
        yield return Capturar("04-contacto-parry", 1280, 720);
        yield return new WaitForSeconds(.06f);
        Check(anillo.transform.localScale.x > escalaInicial && anillo.color.a < alphaInicial,
            "El anillo se expande y pierde opacidad inmediatamente.");
        yield return new WaitForSeconds(.25f);
        Check((!anillo.gameObject.activeSelf || anillo.name != "Anillo parry exitoso") && !escudo.activeSelf,
            "El pulso desaparece en 0,22 s (el pool puede reutilizarlo para recompensas) y el escudo respeta su ventana.");
        Object.Destroy(bala.gameObject);
        Bullet fuera = CrearBala((Vector2)jugador.transform.position + Vector2.up * 2f, Vector2.up);
        Check(!parry.IntentarParry(fuera), "Fuera de la ventana no se devuelve el proyectil ni se genera éxito.");
        parry.StartCoroutine((IEnumerator)Llamar(parry, "Parry"));
        typeof(Bullet).GetProperty("PermiteParry", Flags).SetValue(fuera, false);
        Check(!parry.IntentarParry(fuera), "Los proyectiles no reflejables conservan sus reglas.");
        typeof(Bullet).GetProperty("PermiteParry", Flags).SetValue(fuera, true);
        yield return new WaitForSeconds(.125f);
        for (int i = 0; i < 200; i++) FeedbackCombate.Emitir(jugador, Color.cyan, 0);
        Check(parry.IntentarParry(fuera) && perfectos == 1, "Un éxito tardío también tiene feedback sin conceder parry perfecto.");
        Check(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r =>
                r.name == "Anillo parry exitoso" && r.gameObject.activeInHierarchy),
            "El anillo de éxito permanece visible incluso con el pool de efectos saturado.");
        Object.Destroy(fuera.gameObject);
        yield return new WaitForSeconds(.3f);
    }

    private static IEnumerator Vuelo()
    {
        Check(Time.timeScale == 1f, "La revisión del vuelo se ejecuta a velocidad normal.");
        var prefab = AssetDatabase.LoadAssetAtPath<EnemigoMenor>("Assets/_Project/Enemigos/CellJunior/Prefabs/CellVolador.prefab");
        var enemigo = Object.Instantiate(prefab, jugador.transform.position + new Vector3(-3.4f, 3.6f), Quaternion.identity);
        enemigo.Configurar(jugador, -12f, 12f);
        Fijar(enemigo, "siguienteAtaque", Time.time + 1000f);
        yield return new WaitUntil(() => !enemigo.Entrando);
        yield return new WaitForSeconds(1f);
        var presentacion = enemigo.GetComponent<PresentacionEnemigoMenor>();
        Check(presentacion.Imagen.enabled && presentacion.Imagen.bounds.size.y > .8f,
            "La malla animada del volador se crea y se dibuja con el tamaño previsto.");
        Transform aleteo = presentacion.Imagen.transform.parent;
        Vector3 escalaRaiz = enemigo.transform.localScale;
        float radio = enemigo.GetComponent<CircleCollider2D>().radius;
        Sprite malla = presentacion.Imagen.sprite;
        Vector2[] vertices = malla.vertices;
        Vector2[] uv = malla.uv;
        bool alasCambian = false;
        float minimoY = float.PositiveInfinity, maximoY = float.NegativeInfinity;
        float hasta = Time.time + .65f;
        // Muestra cada frame a velocidad normal; el render de PNG no fija la cadencia de muestreo.
        while (Time.time < hasta)
        {
            minimoY = Mathf.Min(minimoY, aleteo.localPosition.y);
            maximoY = Mathf.Max(maximoY, aleteo.localPosition.y);
            Vector2[] siguientes = malla.vertices;
            alasCambian |= siguientes.Length == vertices.Length && siguientes.Where((v, n) => Vector2.Distance(v, vertices[n]) > .07f).Any();
            yield return null;
        }
        bool cuerpoOscila = maximoY - minimoY > .12f;
        for (int i = 0; i < 6; i++)
        {
            yield return Capturar("05-vuelo-suspension-" + i, 1280, 720);
            yield return new WaitForSeconds(.04f);
        }
        Check(enemigo.Tipo == EnemigoMenor.TipoAtaque.Volador && alasCambian && cuerpoOscila && presentacion.AnimacionActual == "Reposo",
            $"El CellVolador aletea y balancea el cuerpo suspendido; no reproduce una caminata. Alas {alasCambian}, cuerpo {cuerpoOscila}, estado {presentacion.AnimacionActual}.");
        Vector2[] uvFinal = malla.uv;
        float errorUV = uv.Length == uvFinal.Length ? uv.Select((v, i) => Vector2.Distance(v, uvFinal[i])).Max() : float.PositiveInfinity;
        Check(errorUV < .00001f, $"El aleteo deforma las alas conservando los UV del dibujo original. Desvío máximo {errorUV:G6}.");
        jugador.GetComponent<Rigidbody2D>().position += Vector2.right * 5f;
        yield return new WaitForSeconds(.5f);
        Check(enemigo.VelocidadHorizontal > 1f && Mathf.Abs(Mathf.DeltaAngle(0, aleteo.localEulerAngles.z)) > 5f,
            "Al desplazarse, el cuerpo se inclina en la dirección del esfuerzo y continúa el aleteo.");
        yield return Capturar("06-vuelo-desplazamiento", 1280, 720);
        Check(enemigo.transform.localScale == escalaRaiz && enemigo.GetComponent<CircleCollider2D>().radius == radio &&
            enemigo.GetComponent<Rigidbody2D>().bodyType == RigidbodyType2D.Kinematic,
            "La animación modifica sólo la gráfica; escala física, collider y Rigidbody siguen iguales.");
        Fijar(enemigo, "siguienteAtaque", Time.time);
        yield return new WaitUntil(() => enemigo.EstadoActual == EnemigoMenor.EstadoEnemigo.Amago);
        yield return new WaitUntil(() => enemigo.EstadoActual == EnemigoMenor.EstadoEnemigo.Carga);
        Check(presentacion.AnimacionActual == "Golpear" || presentacion.AnimacionActual == "PrepararGolpe",
            "La picada conserva la anticipación y el gesto de ataque existentes.");
        yield return new WaitUntil(() => enemigo.EstadoActual == EnemigoMenor.EstadoEnemigo.Recuperacion);
        Check(enemigo.transform.localScale == escalaRaiz, "La picada termina sin alterar la raíz física.");
        enemigo.Vida.RecibirDanio(999);
        yield return new WaitForSeconds(.4f);
    }

    private static IEnumerator FinDePartida()
    {
        yield return Nueva();
        yield return Transformar();
        nivel.VolverASeleccion();
        yield return null;
        Check(!PuntoControl && SceneManager.GetActiveScene().name == "LevelSelect", "Abandonar la partida elimina el punto de control.");
        yield return Nueva();
        Check(!Dorado && !PuntoControl, "Volver a jugar después de abandonar comienza en fase 1.");
        yield return Transformar();
        Llamar(fase, "RecibirEnergiaDevuelta", 375);
        yield return new WaitForSecondsRealtime(1.25f);
        yield return Tecla(UnityEngine.InputSystem.Key.Enter);
        yield return Tecla(UnityEngine.InputSystem.Key.Enter);
        yield return Tecla(UnityEngine.InputSystem.Key.Enter);
        Check(!PuntoControl && GameObject.Find("Resultados del combate") != null,
            "La victoria final conserva los resultados actuales y elimina el punto de control.");
    }
}
