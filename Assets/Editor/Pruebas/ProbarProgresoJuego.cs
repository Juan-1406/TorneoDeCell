using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Dos ejecuciones separadas verifican que el progreso sobreviva al cierre de Unity.
public static class ProbarProgresoJuego
{
    const string Carpeta = "Logs/ProgresoJuego";
    const string Respaldo = Carpeta + "/PreferenciasOriginales.json";
    const string AjusteAjeno = "prueba_progreso_ajuste_ajeno";
    const string RecordRenato = "record_nivel_Level1_Renato";
    const string RecordPadrePasta = "record_nivel_Level2_PadrePasta";
    static readonly string[] Claves =
    {
        "jefe_derrotado_0", "jefe_derrotado_1", "jefe_derrotado_2", "jefe_derrotado_3",
        "padre_pasta_fase_1_superada", AjusteAjeno, RecordRenato, RecordPadrePasta
    };
    static readonly List<string> checks = new List<string>();
    static readonly BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    static bool terminado, verificarPersistencia, soloProgresoYPuntuacion;
    static double inicio;

    [Serializable]
    public class Preferencias
    {
        public bool[] existen;
        public int[] valores;
    }

    public static void Run() => PrepararPartida(false);

    public static void ProbarPuntuacion() => PrepararPartida(true);

    static void PrepararPartida(bool omitirPruebaDeAtaques)
    {
        ExigirBatch();
        soloProgresoYPuntuacion = omitirPruebaDeAtaques;
        Directory.CreateDirectory(Carpeta);
        if (File.Exists(Respaldo))
            throw new InvalidOperationException("Hay un respaldo pendiente. Ejecutar VerificarPersistencia o RestaurarPreferencias.");
        var copia = new Preferencias { existen = new bool[Claves.Length], valores = new int[Claves.Length] };
        for (int i = 0; i < Claves.Length; i++)
        {
            copia.existen[i] = PlayerPrefs.HasKey(Claves[i]);
            copia.valores[i] = PlayerPrefs.GetInt(Claves[i]);
        }
        File.WriteAllText(Respaldo, JsonUtility.ToJson(copia, true));
        ProgresoJuego.Borrar();
        PlayerPrefs.DeleteKey(RecordRenato);
        PlayerPrefs.SetInt(RecordPadrePasta, 5000);
        PlayerPrefs.SetInt(AjusteAjeno, 73);
        PlayerPrefs.Save();
        Iniciar(false);
    }

    public static void VerificarPersistencia()
    {
        ExigirBatch();
        if (!File.Exists(Respaldo)) throw new InvalidOperationException("Ejecutar Run primero.");
        Iniciar(true);
    }

    public static void RestaurarPreferencias()
    {
        ExigirBatch();
        Restaurar();
        EditorApplication.Exit(0);
    }

    static void ExigirBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Usar Unity en batchmode.");
    }

    static void Iniciar(bool persistencia)
    {
        verificarPersistencia = persistencia;
        checks.Clear();
        terminado = false;
        inicio = EditorApplication.timeSinceStartup;
        EditorSceneManager.OpenScene(persistencia ? "Assets/_Project/Escenas/LevelSelect.unity" :
            "Assets/_Project/Escenas/MainMenu.unity");
        Application.logMessageReceived += Log;
        EditorApplication.update += Vigilar;
        EditorApplication.playModeStateChanged += AlEntrar;
        EditorApplication.isPlaying = true;
    }

    static void AlEntrar(PlayModeStateChange cambio)
    {
        if (cambio != PlayModeStateChange.EnteredPlayMode) return;
        var go = new GameObject("Pruebas de progreso");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Health>().StartCoroutine(verificarPersistencia ? Persistencia() : Partida());
    }

    static LevelSelectUI Selector() => UnityEngine.Object.FindFirstObjectByType<LevelSelectUI>();
    static LevelSelectUI.NivelEntrada[] Entradas() =>
        (LevelSelectUI.NivelEntrada[])typeof(LevelSelectUI).GetField("niveles", Privado).GetValue(Selector());
    static SceneLoader Cargador() => UnityEngine.Object.FindFirstObjectByType<SceneLoader>();
    static LevelManager Gestor() => UnityEngine.Object.FindFirstObjectByType<LevelManager>();
    static Health VidaJefe() => (Health)typeof(LevelManager).GetField("jefe", Privado).GetValue(Gestor());
    static Health VidaJugador() => GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
    static float SegundosDePartida()
    {
        object estadisticas = typeof(LevelManager).GetField("estadisticas", Privado).GetValue(Gestor());
        return (float)estadisticas.GetType().GetProperty("Segundos", Privado).GetValue(estadisticas);
    }

    static void PulsarRevancha(GameObject pantalla)
    {
        pantalla.GetComponentsInChildren<Button>()
            .Single(b => b.GetComponentInChildren<TMPro.TMP_Text>().text == "Revancha").onClick.Invoke();
    }
    static bool FocoEn(Button boton) =>
        UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == boton.gameObject;

    static void VolverDesdePausa()
    {
        Button boton = GameObject.Find("PanelPausa").GetComponentsInChildren<Button>()
            .Single(b => b.GetComponentInChildren<TMPro.TMP_Text>().text == "Volver al menú de niveles");
        boton.onClick.Invoke();
    }

    static void PulsarReinicio()
    {
        Button boton = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Single(b => Enumerable.Range(0, b.onClick.GetPersistentEventCount())
                .Any(i => b.onClick.GetPersistentMethodName(i) == "ReiniciarProgreso"));
        boton.onClick.Invoke();
    }
    static void PrepararSesion()
    {
        SesionJuego.VidasExtra = 1;
        SesionJuego.EnPausa = true;
        SesionJuego.GuardarProgresoOleadas("Level1_Renato", 2);
        SesionJuego.GuardarVidaJefe("Level1_Renato", 55);
    }
    static void ComprobarReinicio()
    {
        Check(Enumerable.Range(0, 4).All(i => !ProgresoJuego.JefeDerrotado(i)) &&
            !ProgresoJuego.PadrePastaFaseUnoSuperada, "Reiniciar borra todos los jefes y la fase de Padre Pasta");
        Check(SesionJuego.VidasExtra == SesionJuego.VidasIniciales && !SesionJuego.EnPausa,
            "Reiniciar restaura las vidas y limpia la pausa");
        Check(SesionJuego.ProgresoOleadas("Level1_Renato") == 0 &&
            !SesionJuego.IntentarRestaurarVidaJefe("Level1_Renato", out _),
            "Reiniciar elimina las oleadas y la vida pendiente del jefe");
        Check(Entradas()[0].boton.interactable && Entradas()[1].boton.interactable,
            "Reiniciar habilita a Renato y mantiene Padre Pasta disponible sin victorias previas");
        Check(PlayerPrefs.GetInt(AjusteAjeno) == 73, "Reiniciar conserva preferencias ajenas al progreso");
    }

    static IEnumerator Partida()
    {
        yield return null;
        UnityEngine.Object.FindFirstObjectByType<MenuAfiche>().Jugar.onClick.Invoke();
        yield return Esperar(() => Selector() != null && !TransicionPapelAfiche.EnCurso, "selector desde Jugar");
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "Jugar abre el selector desde el afiche inicial");
        CapturarInterfaz("Selector");
        Check(Entradas()[1].estado.text == "Disponible" &&
            Entradas()[1].requisito.text == "" && !Entradas()[1].selloCandado.activeSelf,
            "Padre Pasta aparece disponible, sin candado ni requisito de derrotar a Renato");
        Check(Entradas()[2].estado.text == "Bloqueado" && Entradas()[3].estado.text == "En memoria",
            "El selector mantiene Diddy bloqueado hasta completar ambos niveles y JBL La Voz como En memoria");
        Check(Entradas()[0].boton.interactable && Entradas()[1].boton.interactable,
            "Una partida nueva permite jugar tanto Renato como Padre Pasta");
        Check(!Entradas()[2].boton.interactable && Entradas()[3].boton.interactable,
            "Diddy permanece bloqueado y la carta conmemorativa de JBL La Voz es interactiva");
        Check(!ProgresoJuego.JefeDerrotado(0), "La prueba entra con Renato sin derrotar");
        Entradas()[1].boton.onClick.Invoke();
        yield return null; yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta" && !ProgresoJuego.JefeDerrotado(0),
            "El botón del selector carga Padre Pasta sin haber vencido a Renato");
        Check(VidaJugador().GetComponent<PlayerMovement>().enabled && VidaJefe().GetComponent<PadrePasta>().enabled && Time.timeScale == 1f,
            "Padre Pasta está en gameplay con jugador y jefe activos, sin rebote al selector");
        Gestor().ReintentarJuego();
        yield return null; yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta" && !ProgresoJuego.JefeDerrotado(0),
            "Revancha mantiene Padre Pasta jugable incluso con Renato sin derrotar");
        Gestor().VolverASeleccion();
        yield return null; yield return null;
        PrepararSesion();
        Cargador().CargarEscena("Level4_Diddy");
        yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect" && SesionJuego.VidasExtra == 1,
            "El cargador rechaza niveles bloqueados sin alterar la partida");
        PulsarReinicio();
        ComprobarReinicio();

        // Comprueba tambien los jefes futuros sin requerir sus escenas aun inexistentes.
        for (int i = 0; i < 4; i++)
        {
            ProgresoJuego.MarcarDerrotado(i);
            Check(!ProgresoJuego.PuedeJugarNivel(i),
                "El jefe " + i + " queda completado y requiere reiniciar el progreso para repetir");
        }
        ProgresoJuego.MarcarPadrePastaFaseUnoSuperada();
        PulsarReinicio();
        ComprobarReinicio();

        Entradas()[0].boton.onClick.Invoke();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Level1_Renato", "El boton de Renato abre una partida nueva");
        var pausa = UnityEngine.Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        VolverDesdePausa();
        yield return Esperar(() => Selector() != null, "selector desde la pausa de Renato");
        Check(FocoEn(Entradas()[0].boton) && Time.timeScale == 1f && !SesionJuego.EnPausa,
            "Renato vuelve al selector con la partida fuera de pausa y su tarjeta enfocada");
        Entradas()[0].boton.onClick.Invoke();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Level1_Renato" && SesionJuego.VidasExtra == SesionJuego.VidasIniciales,
            "Desde el selector se inicia otra partida de Renato con las vidas completas");
        var jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        pausa = UnityEngine.Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        yield return new WaitForSecondsRealtime(.2f);
        CapturarInterfaz("Pausa");
        Check(SesionJuego.EnPausa && Time.timeScale == 0f &&
            UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name == "BotonContinuar",
            "La pausa congela el juego y enfoca Continuar");
        pausa.Reanudar();
        pausa.Reanudar();
        Check(!SesionJuego.EnPausa && Time.timeScale == 1f, "Continuar restaura el tiempo");

        jugador.Invulnerable = true;
        PrepararSesion();
        pausa.Pausar();
        pausa.Reintentar();
        pausa.VolverASeleccion();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Level1_Renato" &&
            !ProgresoJuego.JefeDerrotado(0) && SesionJuego.ProgresoOleadas("Level1_Renato") == 0 &&
            Time.timeScale == 1f && !SesionJuego.EnPausa && SesionJuego.VidasExtra == SesionJuego.VidasIniciales &&
            jugador == null && VidaJefe().VidaActual == VidaJefe().VidaMaxima,
            "Reintentar desde pausa repone jugador, jefe, vidas y oleadas e ignora una segunda accion");

        // La muerte definitiva publica OnMuerte despues de las dos fases y el dialogo.
        Health jefe = VidaJefe();
        typeof(Health).GetProperty("AplazarMuerte", Privado).SetValue(jefe, null);
        jefe.Invulnerable = false;
        jefe.RecibirDanio(jefe.VidaMaxima);
        Check(ProgresoJuego.JefeDerrotado(0), "La muerte definitiva del jefe guarda la victoria inmediatamente");
        Check(GameObject.Find("Resultados del combate") != null, "La victoria de Renato muestra el marcador");
        int puntosRenato = PlayerPrefs.GetInt(RecordRenato);
        Check(puntosRenato > 0 && PlayerPrefs.GetInt(RecordPadrePasta) == 5000,
            "Renato registra su puntaje sin modificar el récord de Padre Pasta");
        CapturarInterfaz("Resultados");
        Gestor().VolverASeleccion();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "La victoria regresa al selector");
        Check(!Entradas()[0].boton.interactable && Entradas()[1].boton.interactable,
            "La victoria bloquea Renato y desbloquea Padre Pasta");
        Check(Entradas()[0].estado.text == "COMPLETADO" &&
            Entradas()[0].requisito.text.Contains("Reinicia"), "El nivel completado explica como volver a jugar");
        Cargador().CargarEscena("Level1_Renato");
        Entradas()[0].boton.onClick.Invoke();
        yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "Ni el cargador ni un evento de boton repiten Renato completado");
        SceneManager.LoadScene("Level1_Renato");
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "La entrada directa a un nivel completado vuelve al selector");

        Cargador().CargarEscena("MainMenu");
        yield return null;
        yield return null;
        Check(ProgresoJuego.JefeDerrotado(0), "Volver al menu conserva la victoria");
        TransicionPapelAfiche.Cargar("LevelSelect");
        yield return new WaitForSeconds(1.2f);
        Check(!Entradas()[0].boton.interactable, "Volver del menu conserva el bloqueo");

        Entradas()[1].boton.onClick.Invoke();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta", "Padre Pasta se puede jugar tras vencer a Renato");
        if (!soloProgresoYPuntuacion) yield return ProbarMuellePadrePasta();
        pausa = UnityEngine.Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        VolverDesdePausa();
        yield return Esperar(() => Selector() != null, "selector desde la pausa de Padre Pasta");
        Check(FocoEn(Entradas()[1].boton) && Time.timeScale == 1f &&
            !SesionJuego.EnPausa && ProgresoJuego.JefeDerrotado(0),
            "Padre Pasta vuelve al selector con su tarjeta enfocada y conserva la victoria de Renato");
        Entradas()[1].boton.onClick.Invoke();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta" && SesionJuego.VidasExtra == SesionJuego.VidasIniciales,
            "Desde el selector se inicia otra partida de Padre Pasta con las vidas completas");
        yield return ProbarEstadisticasDePartida();
        var ataquesPasta = UnityEngine.Object.FindFirstObjectByType<PadrePasta>()
            .transform.Find("Ataques de Padre Pasta");
        yield return Esperar(() => ataquesPasta.GetComponentInChildren<Bullet>() != null, "nota activa antes de la victoria");
        var notaActiva = ataquesPasta.GetComponentInChildren<Bullet>();
        jefe = VidaJefe();
        jefe.Invulnerable = false;
        jefe.RecibirDanio(jefe.VidaMaxima);
        var padreTransicion = UnityEngine.Object.FindFirstObjectByType<PadrePasta>();
        Check(padreTransicion.EnTransicion && GameObject.Find("Resultados del combate") == null,
            "Vencer la primera barra de Padre Pasta inicia la procesión sin registrar victoria");
        yield return Esperar(() => padreTransicion.SegundaFaseActiva && !padreTransicion.EnTransicion, "entrada de Padre Predicador");
        yield return Esperar(() => UnityEngine.Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Any(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")), "nota de la segunda fase antes de la victoria");
        notaActiva = UnityEngine.Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).First(b => b.gameObject.layer == LayerMask.NameToLayer("EnemyBullet"));
        jefe.RecibirDanio(jefe.VidaMaxima);
        Check(!ataquesPasta.gameObject.activeInHierarchy && !notaActiva.gameObject.activeInHierarchy,
            "La victoria desactiva las notas y los avisos al instante");
        yield return null;
        Check(ataquesPasta == null && notaActiva == null, "La victoria elimina los ataques desactivados");
        Check(ProgresoJuego.PadrePastaFaseUnoSuperada && ProgresoJuego.JefeDerrotado(1),
            "La victoria de Padre Pasta registra el combate completo y conserva el indicador anterior");
        var pantalla = GameObject.Find("Resultados del combate");
        string[] textos = pantalla.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).ToArray();
        Check(new[] { "Parrys perfectos", "1", "Daño recibido", "4", "Vidas extra usadas", "TIEMPO",
                "PUNTUACIÓN FINAL", "4.467", "RÉCORD PERSONAL", "5.000", "CLASIFICACIÓN", "D" }.All(textos.Contains) &&
            PlayerPrefs.GetInt(RecordPadrePasta) == 5000,
            "El marcador desglosa la partida y conserva un récord superior al puntaje actual");
        float tiempoFinal = SegundosDePartida();
        yield return new WaitForSecondsRealtime(.1f);
        Check(Mathf.Approximately(tiempoFinal, SegundosDePartida()), "El cronómetro se detiene con la victoria");
        CapturarInterfaz("Resultados-PadrePasta");
        yield return new WaitForSecondsRealtime(.2f);
        PulsarRevancha(pantalla);
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta" &&
            VidaJefe().VidaActual == VidaJefe().VidaMaxima && VidaJugador().VidaActual == VidaJugador().VidaMaxima &&
            SesionJuego.VidasExtra == SesionJuego.VidasIniciales && SegundosDePartida() < tiempoFinal &&
            ProgresoJuego.PadrePastaFaseUnoSuperada,
            "Revancha repone jugador, jefe, vidas y tiempo en la misma escena y conserva el logro");
        jefe = VidaJefe();
        jefe.Invulnerable = false;
        jefe.RecibirDanio(jefe.VidaMaxima);
        var revanchaPredicador = UnityEngine.Object.FindFirstObjectByType<PadrePasta>();
        yield return Esperar(() => revanchaPredicador.SegundaFaseActiva && !revanchaPredicador.EnTransicion, "segunda barra en Revancha");
        jefe.RecibirDanio(jefe.VidaMaxima);
        Check(PlayerPrefs.GetInt(RecordPadrePasta) == 6000 && PlayerPrefs.GetInt(RecordRenato) == puntosRenato,
            "La revancha parte sin parrys ni daño acumulados y reemplaza solo el récord que supera");
        Gestor().VolverASeleccion();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect" && !Entradas()[1].boton.interactable,
            "Padre Pasta queda bloqueado después de completarlo hasta reiniciar el progreso");
        Check(Entradas()[1].estado.text == "COMPLETADO" && Entradas()[1].requisito.text.Contains("Reinicia"),
            "El selector muestra el combate de Padre Pasta completado con el aviso de reinicio");
        Terminar(null);
    }

    static IEnumerator ProbarEstadisticasDePartida()
    {
        Health jugador = VidaJugador();
        var pausa = UnityEngine.Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        float tiempoEnPausa = SegundosDePartida();
        yield return new WaitForSecondsRealtime(.15f);
        Check(Mathf.Approximately(tiempoEnPausa, SegundosDePartida()), "El cronómetro excluye la pausa");
        pausa.Reanudar();
        yield return new WaitForSecondsRealtime(.15f);
        Check(SegundosDePartida() > tiempoEnPausa, "El cronómetro avanza al reanudar");

        var parry = jugador.GetComponent<PlayerParry>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Jefes/Renato/Proyectiles/Prefabs/BalaEnemigoMenor.prefab").GetComponent<Bullet>();
        foreach (bool perfecto in new[] { false, true })
        {
            parry.StopAllCoroutines();
            parry.StartCoroutine("Parry");
            if (!perfecto) typeof(PlayerParry).GetField("inicioParry", Privado).SetValue(parry, Time.time - .15f);
            var bala = UnityEngine.Object.Instantiate(prefab, new Vector3(0, 10, 0), Quaternion.identity);
            bala.Disparar(Vector2.left);
            Check(parry.IntentarParry(bala), perfecto ? "El parry perfecto devuelve el proyectil" :
                "El parry normal también devuelve el proyectil");
            UnityEngine.Object.Destroy(bala.gameObject);
        }

        jugador.RestaurarVida(jugador.VidaMaxima);
        Check(jugador.RecibirDanio(1) && jugador.Curar(1), "Una curación recupera salud después de un impacto");
        jugador.Invulnerable = true;
        Check(!jugador.RecibirDanio(1), "Un golpe bloqueado por invulnerabilidad no aplica daño");
        jugador.RestaurarVida(jugador.VidaMaxima);
        float tiempoAntesDeMorir = SegundosDePartida();
        jugador.RecibirDanio(999);
        yield return Esperar(() => jugador == null, "recarga automática de una vida de reserva");
        yield return null;
        Check(SesionJuego.VidasExtra == SesionJuego.VidasIniciales - 1 && SegundosDePartida() >= tiempoAntesDeMorir,
            "La recarga automática conserva las estadísticas del intento");
        VidaJugador().Invulnerable = true;
    }

    static IEnumerator ProbarMuellePadrePasta()
    {
        var jefe = UnityEngine.Object.FindFirstObjectByType<PadrePasta>();
        var pausa = UnityEngine.Object.FindFirstObjectByType<PauseManager>();
        var mateo = GameObject.FindGameObjectWithTag("Player");
        var salud = mateo.GetComponent<Health>();
        var cuerpo = mateo.GetComponent<Rigidbody2D>();
        var movimiento = mateo.GetComponent<PlayerMovement>();
        var disparos = mateo.GetComponent<PlayerShooting>();
        var senalBorde = (GameObject)typeof(PadrePasta).GetField("senalesHorizontales", Privado).GetValue(jefe);
        var senalCaida = (GameObject)typeof(PadrePasta).GetField("senalesVerticales", Privado).GetValue(jefe);
        var efectos = jefe.transform.Find("Ataques de Padre Pasta");
        Check(efectos != null && jefe.transform.position.x > cuerpo.position.x, "Padre Pasta arranca fijo a la derecha");

        // Invoca el disparo normal en suelo y con la física del salto activa.
        cuerpo.position = new Vector2(2.25f, -3.14f);
        yield return new WaitForFixedUpdate();
        int vidaInicial = VidaJefe().VidaActual;
        var disparar = typeof(PlayerShooting).GetMethod("Disparar", Privado);
        // El test invoca el disparo directamente: fija también su apuntado, independiente del mouse del editor.
        typeof(PlayerMovement).GetProperty("DireccionDisparo").SetValue(movimiento, Vector2.right);
        typeof(PlayerMovement).GetField("direccionMirada", Privado).SetValue(movimiento, 1f);
        disparar.Invoke(disparos, null);
        yield return new WaitForSeconds(0.35f);
        Check(VidaJefe().VidaActual < vidaInicial, "Mateo alcanza al jefe con el disparo horizontal desde el muelle");
        vidaInicial = VidaJefe().VidaActual;
        typeof(PlayerMovement).GetMethod("Saltar", Privado).Invoke(movimiento, null);
        yield return new WaitForFixedUpdate();
        Check(cuerpo.linearVelocity.y > 0f, "Mateo puede saltar desde la superficie del muelle");
        typeof(PlayerMovement).GetProperty("DireccionDisparo").SetValue(movimiento, Vector2.right);
        typeof(PlayerMovement).GetField("direccionMirada", Privado).SetValue(movimiento, 1f);
        disparar.Invoke(disparos, null);
        yield return new WaitForSeconds(0.36f);
        Check(VidaJefe().VidaActual < vidaInicial, "Mateo puede acertar mientras está saltando");

        yield return Esperar(() => efectos.Find("Trayectoria del micrófono") != null, "aviso del micrófono");
        Check(!senalBorde.activeSelf && !senalCaida.activeSelf, "El primer aviso frontal aparece solo");
        pausa.Pausar();
        yield return new WaitForSecondsRealtime(0.55f);
        Check(efectos.Find("Trayectoria del micrófono") != null && !efectos.GetComponentInChildren<Bullet>(),
            "Pausar congela el aviso y la salida de notas");
        pausa.Reanudar();
        int vidaMateo = salud.VidaActual;
        cuerpo.position += Vector2.left * 4.25f;
        yield return Esperar(() => efectos.GetComponentInChildren<Bullet>() != null, "nota del micrófono");
        yield return Esperar(() => senalCaida.activeSelf, "aviso del parlante suspendido");
        Check(!senalBorde.activeSelf && efectos.Find("Trayectoria del micrófono") == null,
            "La caída se presenta por separado");
        Check(salud.VidaActual == vidaMateo, "Salir de la trayectoria anunciada esquiva la ráfaga frontal");
        cuerpo.position += Vector2.left * 2.5f;
        yield return Esperar(() => !senalCaida.activeSelf, "impacto del parlante");
        Check(salud.VidaActual == vidaMateo, "Salir de la columna evita el impacto");
        // La caída también lanza ondas bajas. Se saltan antes de esperar el siguiente aviso.
        typeof(PlayerMovement).GetMethod("Saltar", Privado).Invoke(movimiento, null);
        yield return Esperar(() => senalBorde.activeSelf, "aviso del borde");
        Check(salud.VidaActual == vidaMateo, "Saltar la onda deja una salida segura antes del ataque del borde");
        Check(!senalCaida.activeSelf, "El parlante del borde anuncia la nota baja por separado");
        // Junto al parlante, se responde al aviso antes de que nazca la nota.
        // Usa suelo libre, sin teletransportar el cuerpo dentro de la plataforma recuperada.
        cuerpo.position = new Vector2(-8f, -3.14f);
        yield return new WaitForFixedUpdate();
        float avisoBajo = (float)typeof(PadrePasta).GetField("avisoBorde", Privado).GetValue(jefe);
        yield return new WaitForSeconds(Mathf.Max(.1f, avisoBajo - .22f));
        typeof(PlayerMovement).GetMethod("Saltar", Privado).Invoke(movimiento, null);
        Check(cuerpo.linearVelocity.y > 0f, "Mateo responde al aviso de la nota baja con un salto real");
        yield return Esperar(() => !senalBorde.activeSelf, "salida de la nota baja");
        yield return new WaitForSeconds(0.5f);
        Check(salud.VidaActual == vidaMateo, "El salto normal anticipado esquiva la nota baja junto al parlante");

        VidaJefe().RestaurarVida(VidaJefe().VidaMaxima / 2);
        yield return new WaitForSeconds(.2f);
        Check(!jefe.SegundaFaseActiva && !jefe.EnTransicion,
            "Padre Pasta conserva la primera fase al cruzar el 50% de vida");

        pausa.Pausar();
        pausa.Reintentar();
        yield return null;
        yield return null;
        Check(jefe == null && efectos == null && VidaJefe().VidaActual == VidaJefe().VidaMaxima &&
            !SesionJuego.EnPausa && Time.timeScale == 1f, "Reintentar limpia los ataques y restaura la arena");
        pausa = UnityEngine.Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        pausa.VolverASeleccion();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect" && Entradas()[1].boton.interactable,
            "Elegir nivel mantiene desbloqueado a Padre Pasta");
        Entradas()[1].boton.onClick.Invoke();
        yield return null;
        yield return null;
    }

    static IEnumerator Esperar(Func<bool> condicion, string descripcion)
    {
        float limite = Time.realtimeSinceStartup + 10f;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        if (!condicion()) throw new InvalidOperationException("Tiempo agotado esperando " + descripcion);
    }

    static void CapturarInterfaz(string nombre)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Camera.main == null) return;
        Camera camara = Camera.main;
        Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay && c.isRootCanvas).ToArray();
        var capas = canvases.Select(c => c.sortingLayerID).ToArray();
        var ordenes = canvases.Select(c => c.sortingOrder).ToArray();
        var previo = camara.targetTexture;
        var activo = RenderTexture.active;
        float aspecto = camara.aspect;
        foreach (int ancho in new[] {1920, 1280})
        {
            int alto = ancho * 9 / 16;
            var destino = RenderTexture.GetTemporary(ancho, alto, 24);
            try
            {
                camara.targetTexture = destino;
                camara.aspect = ancho / (float)alto;
                for (int i = 0; i < canvases.Length; i++)
                {
                    var canvas = canvases[i];
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camara;
                    canvas.planeDistance = camara.nearClipPlane + .1f;
                    canvas.sortingLayerID = SortingLayer.layers.Last().id;
                    canvas.sortingOrder = 1000 + ordenes[i];
                }
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camara, new UniversalRenderPipeline.SingleCameraRequest { destination = destino });
                RenderTexture.active = destino;
                var imagen = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
                imagen.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
                imagen.Apply();
                File.WriteAllBytes($"{Carpeta}/{nombre}-{ancho}x{alto}.png", imagen.EncodeToPNG());
                UnityEngine.Object.Destroy(imagen);
            }
            finally
            {
                for (int i = 0; i < canvases.Length; i++)
                {
                    var canvas = canvases[i];
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.worldCamera = null;
                    canvas.sortingLayerID = capas[i];
                    canvas.sortingOrder = ordenes[i];
                }
                camara.targetTexture = previo;
                camara.aspect = aspecto;
                RenderTexture.active = activo;
                RenderTexture.ReleaseTemporary(destino);
                Canvas.ForceUpdateCanvases();
            }
        }
    }

    static IEnumerator Persistencia()
    {
        yield return null;
        Check(ProgresoJuego.JefeDerrotado(0) && ProgresoJuego.PadrePastaFaseUnoSuperada,
            "Las victorias de ambos niveles sobreviven al cierre y reapertura de Unity");
        Check(PlayerPrefs.GetInt(RecordRenato) > 0 && PlayerPrefs.GetInt(RecordPadrePasta) == 6000,
            "Los dos récords sobreviven al cierre y reapertura de Unity");
        Check(!Entradas()[0].boton.interactable && !Entradas()[1].boton.interactable,
            "Al abrir el juego Padre Pasta y Renato conservan su bloqueo de completado");
        SceneManager.LoadScene("Level2_PadrePasta");
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "La entrada directa a Padre Pasta completado vuelve al selector");
        PrepararSesion();
        PulsarReinicio();
        ComprobarReinicio();
        Entradas()[0].boton.onClick.Invoke();
        yield return null;
        yield return null;
        Check(SceneManager.GetActiveScene().name == "Level1_Renato" && VidaJefe().VidaActual == VidaJefe().VidaMaxima,
            "Tras reiniciar se puede volver a jugar desde cero con el jefe a vida completa");
        Terminar(null);
    }

    static void Check(bool condicion, string mensaje)
    {
        if (!condicion) throw new Exception(mensaje);
        checks.Add("PASS: " + mensaje);
    }
    static void Vigilar()
    {
        if (!terminado && EditorApplication.timeSinceStartup - inicio > 120) Terminar("Tiempo agotado");
    }
    static void Log(string mensaje, string traza, LogType tipo)
    {
        // El índice de búsqueda del Editor puede fallar en copias recién importadas.
        if (traza.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup")) return;
        if (!terminado && (tipo == LogType.Error || tipo == LogType.Exception)) Terminar(mensaje + "\n" + traza);
    }
    static void Restaurar()
    {
        if (!File.Exists(Respaldo)) return;
        var copia = JsonUtility.FromJson<Preferencias>(File.ReadAllText(Respaldo));
        for (int i = 0; i < Math.Min(Claves.Length, copia.existen.Length); i++)
        {
            if (copia.existen[i]) PlayerPrefs.SetInt(Claves[i], copia.valores[i]);
            else PlayerPrefs.DeleteKey(Claves[i]);
        }
        PlayerPrefs.Save();
        File.Delete(Respaldo);
    }
    static void Terminar(string error)
    {
        if (terminado) return;
        terminado = true;
        checks.Add(error == null ? "OK: " + checks.Count + " comprobaciones." : "FAIL: " + error);
        File.WriteAllLines(Carpeta + (verificarPersistencia ? "/Persistencia.txt" : "/Partida.txt"), checks);
        Application.logMessageReceived -= Log;
        EditorApplication.update -= Vigilar;
        EditorApplication.playModeStateChanged -= AlEntrar;
        if (error != null || verificarPersistencia) Restaurar();
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += () => EditorApplication.Exit(error == null ? 0 : 1);
    }
}
