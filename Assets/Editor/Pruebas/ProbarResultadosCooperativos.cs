using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarResultadosCooperativos
{
    private const BindingFlags P = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic;
    private static LevelManager nivel;
    private static Health[] jugadores;
    private static object Datos => typeof(LevelManager).GetField("estadisticas", P).GetValue(nivel);
    private static object DatosJugador(int i) => Datos.GetType().GetMethod("Jugador", P).Invoke(Datos, new object[] { i });
    private static int Leer(object datos, string campo) => (int)datos.GetType().GetProperty(campo, P).GetValue(datos);
    private static object C(string metodo, params object[] args) => typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo").GetMethod(metodo, S).Invoke(null, args);
    private static GameObject Resultado => (GameObject)typeof(LevelManager).GetField("resultados", P).GetValue(nivel);
    private static readonly Dictionary<string, int?> Preferencias = new Dictionary<string, int?>();

    public static void Run()
    {
        Ejecutar("Logs/Resultados-Cooperativos", Aislado);
        typeof(ProbarMenuPausa).GetField("limite", S).SetValue(null, EditorApplication.timeSinceStartup + 500);
    }
    private static IEnumerator Aislado()
    {
        var externos = Gamepad.all.Where(g => g != Gamepad.current && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        bool desbloqueo = ProgresoJuego.DesbloqueoPruebasActivo;
        try
        {
            ProgresoJuego.EstablecerDesbloqueoPruebas(false); ProbarRecords();
            ProgresoJuego.EstablecerDesbloqueoPruebas(true);
            GuardarPreferencia("record_nivel_Level1_Renato", 9900);
            GuardarPreferencia("record_coop_nivel_Level1_Renato", 6500);
            yield return Recorrido();
        }
        finally
        {
            foreach (var pref in Preferencias)
                if (pref.Value.HasValue) PlayerPrefs.SetInt(pref.Key, pref.Value.Value); else PlayerPrefs.DeleteKey(pref.Key);
            PlayerPrefs.Save(); ProgresoJuego.EstablecerDesbloqueoPruebas(desbloqueo);
            foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g);
        }
    }
    private static void GuardarPreferencia(string clave, int valor)
    {
        if (!Preferencias.ContainsKey(clave)) Preferencias[clave] = PlayerPrefs.HasKey(clave) ? PlayerPrefs.GetInt(clave) : (int?)null;
        PlayerPrefs.SetInt(clave, valor);
    }
    private static void ProbarRecords()
    {
        const string escena = "prueba_resultados_coop";
        string solo = "record_nivel_" + escena, coop = "record_coop_nivel_" + escena;
        GuardarPreferencia(solo, 0); GuardarPreferencia(coop, 0);
        var individual = typeof(ProgresoJuego).GetMethod("GuardarRecordNivel", S);
        var equipo = typeof(ProgresoJuego).GetMethod("GuardarRecordCooperativo", S);
        individual.Invoke(null, new object[] { escena, 6500 }); equipo.Invoke(null, new object[] { escena, 4500 });
        Check(PlayerPrefs.GetInt(solo) == 6500 && PlayerPrefs.GetInt(coop) == 4500, "Los récords individual y cooperativo se guardan por separado.");
        equipo.Invoke(null, new object[] { escena, 3000 });
        Check(PlayerPrefs.GetInt(coop) == 4500, "Una puntuación cooperativa inferior conserva su récord.");
        equipo.Invoke(null, new object[] { escena, 15000 });
        Check(PlayerPrefs.GetInt(coop) == 10000 && PlayerPrefs.GetInt(solo) == 6500, "El récord cooperativo respeta 10.000 puntos y no modifica el individual.");
    }
    private static IEnumerator Esperar(Func<bool> condicion, string mensaje, float maximo = 20)
    {
        float fin = Time.realtimeSinceStartup + maximo;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), mensaje);
    }
    private static void ObtenerJugadores()
    {
        nivel = Object.FindFirstObjectByType<LevelManager>();
        jugadores = GameObject.FindGameObjectsWithTag("Player").OrderBy(g => g.name == IdentidadJugadores.Cooperativo ? 1 : 0).Select(g => g.GetComponent<Health>()).ToArray();
        foreach (var h in jugadores) h.Invulnerable = true;
        typeof(LevelManager).GetField("retardo", P).SetValue(nivel, .05f);
    }
    private static IEnumerator Cargar(string escena, bool coop)
    {
        SesionJuego.Reiniciar(); C("ReiniciarPorDefecto");
        if (coop) { C("PrepararParaSelector"); C("MoverTeclado", -1); C("MoverMando", 0, 1); C("ConfirmarAsignacion"); }
        SesionJuego.RegistrarCinematica(escena, "renato.introduccion"); SesionJuego.RegistrarCinematica(escena, "renato.entrada");
        PermitirReintento(escena); SceneManager.LoadScene(escena); yield return null; yield return null; ObtenerJugadores();
        yield return Esperar(() => jugadores.All(h => h.GetComponent<PlayerMovement>().enabled &&
            !(bool)typeof(PlayerShooting).GetProperty("BloqueadoPorDialogo", P).GetValue(h.GetComponent<PlayerShooting>())), "Se prepara el combate para comprobar los resultados.");
        Object.FindFirstObjectByType<BossController>()?.StopAllCoroutines();
        Object.FindFirstObjectByType<PadrePasta>()?.StopAllCoroutines();
        Object.FindFirstObjectByType<DiddyGonzalez>()?.StopAllCoroutines();
    }
    private static IEnumerator Parry(int indice)
    {
        var defensa = jugadores[indice].GetComponent<PlayerParry>();
        defensa.StartCoroutine((IEnumerator)typeof(PlayerParry).GetMethod("Parry", P).Invoke(defensa, null));
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jugador/Mateo/Proyectiles/Prefabs/Bala.prefab");
        var bala = Object.Instantiate(prefab, jugadores[indice].transform.position + Vector3.right, Quaternion.identity).GetComponent<Bullet>();
        bala.gameObject.layer = LayerMask.NameToLayer("EnemyBullet"); bala.Disparar(Vector2.left);
        Check(defensa.IntentarParry(bala), "El parry real se confirma para " + jugadores[indice].name + ".");
        Object.Destroy(bala.gameObject); yield return new WaitForSeconds(.25f);
    }
    private static void Golpe(int i, int danio)
    {
        jugadores[i].RestaurarVida(3); Check(jugadores[i].RecibirDanio(danio), "Se registra daño real de " + jugadores[i].name + ".");
    }
    private static IEnumerator GastarVida(int i)
    {
        Golpe(i, 3);
        yield return Esperar(() => jugadores[i].gameObject.activeInHierarchy && jugadores[i].VidaActual > 0 && !SesionJuego.EnReaparicion,
            "El jugador vuelve tras consumir una vida extra propia.");
        jugadores[i].Invulnerable = true;
    }
    private static void Ganar() => typeof(LevelManager).GetMethod("AlVencerJefe", P).Invoke(nivel, null);
    private static TMP_Text Valor(string tarjeta, string fila) => Resultado.GetComponentsInChildren<Transform>().Single(t => t.name == tarjeta)
        .GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Valor de " + fila);
    private static Button Boton(string nombre) => Resultado.GetComponentsInChildren<Button>().Single(b => b.name == nombre);

    private static IEnumerator Recorrido()
    {
        yield return Cargar("Level1_Renato", true);
        yield return ProbarRecompensas();
        for (int i = 0; i < 3; i++) yield return Parry(0);
        yield return Parry(1);
        yield return GastarVida(0); yield return GastarVida(1); yield return GastarVida(1);
        foreach (int d in new[] { 2, 2, 2, 1 }) Golpe(0, d);
        foreach (int d in new[] { 2, 2, 2, 2 }) Golpe(1, d);
        Check(Leer(DatosJugador(0), "ParrysPerfectos") == 3 && Leer(DatosJugador(1), "ParrysPerfectos") == 1 && Leer(Datos, "ParrysPerfectos") == 4,
            "Los parrys se atribuyen a su jugador y el total del equipo coincide con la suma.");
        Check(Leer(DatosJugador(0), "DanioRecibido") == 10 && Leer(DatosJugador(1), "DanioRecibido") == 14 && Leer(Datos, "DanioRecibido") == 24,
            "El daño se atribuye a su jugador y el total del equipo coincide con la suma.");
        Check(Leer(DatosJugador(0), "VidasExtraUsadas") == 1 && Leer(DatosJugador(1), "VidasExtraUsadas") == 2,
            "Las vidas usadas reflejan los consumos reales de cada reserva.");
        string serializado = JsonUtility.ToJson(Datos);
        var copia = Activator.CreateInstance(Datos.GetType(), true); JsonUtility.FromJsonOverwrite(serializado, copia);
        var copiaLucas = copia.GetType().GetMethod("Jugador", P).Invoke(copia, new object[] { 1 });
        Check(Leer(copiaLucas, "DanioRecibido") == 14 && Leer(copiaLucas, "VidasExtraUsadas") == 2, "Las estadísticas individuales sobreviven a la serialización del intento.");
        Datos.GetType().GetProperty("Segundos", P).SetValue(Datos, 123.08f); Ganar(); yield return null;
        Check(Resultado != null && Resultado.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "¡VICTORIA EN EQUIPO!"), "El modo cooperativo abre el nuevo diseño de victoria.");
        Check(Valor("Resultados de Mateo", "Parrys perfectos").text == "3" && Valor("Resultados de Lucas", "Parrys perfectos").text == "1" &&
            Valor("Resultados de Mateo", "Daño recibido").text == "10" && Valor("Resultados de Lucas", "Daño recibido").text == "14" &&
            Valor("Resultados de Mateo", "Vidas extra usadas").text == "1" && Valor("Resultados de Lucas", "Vidas extra usadas").text == "2",
            "Las dos tarjetas muestran los datos propios de Mateo y Lucas.");
        Check(Resultado.GetComponentsInChildren<TMP_Text>().Any(t => t.name == "Valor de PUNTUACIÓN DEL EQUIPO" && t.text == "4.500") &&
            Resultado.GetComponentsInChildren<TMP_Text>().Any(t => t.name == "Valor de RÉCORD COOPERATIVO" && t.text == "6.500") && PlayerPrefs.GetInt("record_nivel_Level1_Renato") == 9900,
            "El equipo conserva la fórmula de puntuación y utiliza su récord exclusivo.");
        Check(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Resources/LucasVictoriaRojo.mat") != null &&
            !ShaderUtil.ShaderHasError(AspectoCooperativo.Cargar().victoriaRoja.shader), "La celebración roja de Lucas está incluida y su shader compila.");
        foreach (var formato in new[] { new Vector2Int(1280, 720), new Vector2Int(2560, 1080), new Vector2Int(1080, 2340) })
            yield return Capturar("01-Victoria-cooperativa", formato.x, formato.y, () => RevisarDiseno(formato));
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "Revancha recibe el foco inicial.");
        yield return ProbarFocoYRaton();
        yield return Tecla(Key.RightArrow);
        Check(EventSystem.current.currentSelectedGameObject == Boton("Elegir nivel").gameObject, "El teclado navega hacia Elegir nivel.");
        yield return Tecla(Key.LeftArrow);
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "El teclado vuelve a Revancha.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        Check(EventSystem.current.currentSelectedGameObject == Boton("Elegir nivel").gameObject, "El mando navega entre las dos acciones.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadLeft));
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.South)); yield return null;
        ObtenerJugadores();
        Check(SceneManager.GetActiveScene().name == "Level1_Renato" && Resultado == null && Leer(Datos, "ParrysPerfectos") == 0 &&
            Leer(DatosJugador(0), "DanioRecibido") == 0 && Leer(DatosJugador(1), "VidasExtraUsadas") == 0 && SesionJuego.VidasExtra == 3 && SesionJuego.VidasExtraLucas == 3,
            "Revancha inicia otro combate con ambas reservas y estadísticas individuales reiniciadas.");
        // La confirmación que se mantiene desde el combate no debe activar la revancha.
        MantenerTeclas(Key.Enter); yield return null; yield return null;
        Ganar(); yield return new WaitForSecondsRealtime(.3f);
        Check(Resultado != null && Boton("Revancha").interactable, "Mantener Enter al ganar deja los resultados abiertos.");
        MantenerTeclas(); yield return null; yield return null;
        yield return Tecla(Key.RightArrow); yield return Tecla(Key.Enter); yield return null;
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "Elegir nivel regresa a la selección.");
        Check(EventSystem.current.sendNavigationEvents, "Se restaura la navegación normal al salir de los resultados.");
        yield return Cargar("Level2_PadrePasta", false); Ganar(); yield return null;
        Check(Resultado.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "RÉCORD PERSONAL") &&
            Resultado.GetComponentsInChildren<Transform>().All(t => t.name != "Victoria en equipo"), "El modo individual conserva su pantalla de resultados habitual.");
        yield return Cargar("Level3_Diddy", true);
        var diddy = Object.FindFirstObjectByType<DiddyGonzalez>();
        typeof(DiddyGonzalez).GetMethod("ComenzarFase2", P).Invoke(diddy, null);
        yield return Esperar(() => !(bool)typeof(DiddyGonzalez).GetProperty("CambiandoDeFase", P).GetValue(diddy), "Diddy cambia a la fase 2.");
        diddy.StopAllCoroutines(); typeof(DiddyGonzalez).GetMethod("ComenzarFase3", P).Invoke(diddy, null);
        yield return Esperar(() => !(bool)typeof(DiddyGonzalez).GetProperty("CambiandoDeFase", P).GetValue(diddy), "Diddy cambia a la fase 3.");
        diddy.StopAllCoroutines(); Ganar(); yield return null;
        Check(Resultado.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "¡VICTORIA FINAL EN EQUIPO!") && Boton("Menú principal") != null,
            "La victoria final de Diddy conserva su título y la acción de volver al menú principal.");
        yield return Capturar("02-Victoria-final-Diddy", 1280, 720, () => RevisarDiseno(new Vector2Int(1280, 720)));
        yield return Esperar(() => Boton("Menú principal").interactable, "La pantalla final termina de preparar sus botones.");
        yield return null; Canvas.ForceUpdateCanvases();
        yield return Clic(RectEnPantalla((RectTransform)Boton("Menú principal").transform, null).center); yield return null;
        Check(SceneManager.GetActiveScene().name == "MainMenu", "La acción final abre el menú principal.");
        yield return ProbarDosMandos();
    }

    private static RecogibleCombate Premio(RecompensasCombate director, string prefab, Health destino)
    {
        var plantilla = (RecogibleCombate)typeof(RecompensasCombate).GetField(prefab, P).GetValue(director);
        var item = director.IntentarCrear(plantilla, 1, destino.transform.position);
        Check(item != null, "Se genera una recompensa real del combate.");
        typeof(RecogibleCombate).GetField("demora", P).SetValue(item, 0f);
        typeof(RecogibleCombate).GetField("volando", P).SetValue(item, false);
        typeof(RecogibleCombate).GetField("reboto", P).SetValue(item, false);
        item.transform.position = destino.GetComponent<Collider2D>().bounds.center;
        Physics2D.SyncTransforms();
        return item;
    }
    private static IEnumerator ProbarRecompensas()
    {
        var director = Object.FindFirstObjectByType<RecompensasCombate>();
        jugadores[0].transform.position += Vector3.left * 3;
        jugadores[0].GetComponent<Rigidbody2D>().position = jugadores[0].transform.position;
        jugadores[0].RestaurarVida(2); jugadores[1].RestaurarVida(2);
        var cura = Premio(director, "curacionPrefab", jugadores[1]);
        yield return null; yield return null;
        Check(jugadores[1].VidaActual == 3 && jugadores[0].VidaActual == 2 && cura == null,
            "Lucas recoge el corazón al tocarlo y solo él recupera vida.");
        var tiros = jugadores.Select(h => h.GetComponent<PlayerShooting>()).ToArray();
        float cadenciaMateo = tiros[0].CadenciaActual, cadenciaLucas = tiros[1].CadenciaActual;
        var mejora = Premio(director, "cadenciaPrefab", jugadores[1]);
        yield return null; yield return null;
        Check(mejora == null && tiros[1].CadenciaActual < cadenciaLucas && tiros[0].CadenciaActual == cadenciaMateo,
            "Lucas recoge el disparo rápido y el beneficio no se aplica a Mateo.");
        var texto = (TMP_Text)typeof(RecompensasCombate).GetField("textoRecompensas", P).GetValue(director);
        Check(texto.text.Contains("Lucas") && texto.text.Contains("Disparo rápido"), "El indicador identifica el disparo rápido de Lucas y su duración.");
        var mejoraMateo = Premio(director, "cadenciaPrefab", jugadores[0]);
        yield return null; yield return null;
        Check(mejoraMateo == null && tiros.All(t => t.SegundosMejora > 0) && texto.text.Contains("Mateo") && texto.text.Contains("Lucas") && texto.text.Split('\n').Length <= 2,
            "Ambos pueden tener su mejora independiente en un indicador compacto de dos líneas.");
        Time.timeScale = 0;
        yield return Capturar("03-Recompensas-Lucas", 1280, 720);
        Time.timeScale = 1;
        foreach (var tiro in tiros) tiro.LimpiarMejora();
        var lleno = Premio(director, "curacionPrefab", jugadores[1]);
        yield return null; yield return null;
        Check(lleno != null && lleno.gameObject.activeSelf, "El corazón permanece si Lucas ya tiene la vida completa.");
        jugadores[1].RestaurarVida(2); SesionJuego.EnPausa = true;
        yield return null; yield return null;
        Check(lleno != null && jugadores[1].VidaActual == 2, "La pausa impide consumir la recompensa.");
        SesionJuego.EnPausa = false; yield return null; yield return null;
        Check(lleno == null && jugadores[1].VidaActual == 3, "Lucas puede recoger la recompensa al continuar.");
        jugadores[1].transform.position = jugadores[0].transform.position;
        jugadores[1].GetComponent<Rigidbody2D>().position = jugadores[1].transform.position;
        jugadores[0].RestaurarVida(3); jugadores[1].RestaurarVida(2);
        var juntos = Premio(director, "curacionPrefab", jugadores[0]);
        yield return null; yield return null;
        Check(juntos == null && jugadores.All(h => h.VidaActual == 3), "Si ambos tocan el corazón, lo recibe quien puede curarse y se consume una sola vez.");
        jugadores[1].transform.position += Vector3.right * 3;
        jugadores[1].GetComponent<Rigidbody2D>().position = jugadores[1].transform.position;
        jugadores[0].RestaurarVida(2);
        Premio(director, "curacionPrefab", jugadores[0]); yield return null; yield return null;
        Check(jugadores[0].VidaActual == 3, "Mateo conserva la recogida de sus recompensas.");
        yield return (IEnumerator)typeof(ProbarAspectoCooperativo).GetMethod("CompararPaletas", S).Invoke(null, new object[] { AspectoCooperativo.Cargar() });
        Check(AspectoCooperativo.Cargar().rojo.GetFloat("_EnergiaRoja") == 1 && !ShaderUtil.ShaderHasError(AspectoCooperativo.Cargar().rojo.shader),
            "La pistola roja de Lucas está activada en su material de juego y compila.");
    }

    private static IEnumerator ProbarFocoYRaton()
    {
        EventSystem.current.SetSelectedGameObject(null); yield return null; yield return null;
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "Si se pierde el foco, los resultados lo recuperan.");
        yield return Clic(new Vector2(2, 2));
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "Un clic en el fondo no deja el mando sin selección.");
        var posicion = RectEnPantalla((RectTransform)Boton("Elegir nivel").transform, null).center;
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = posicion }); yield return null; yield return null;
        Check(EventSystem.current.currentSelectedGameObject == Boton("Elegir nivel").gameObject, "Pasar el ratón por Elegir nivel actualiza el foco visible.");
        yield return Tecla(Key.LeftArrow);
        Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "Se puede continuar con teclado después de usar el ratón.");
    }

    private static IEnumerator Mando(Gamepad pad, GamepadState estado)
    {
        InputSystem.QueueStateEvent(pad, estado); yield return null; yield return null;
        InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield return null;
    }
    private static IEnumerator ProbarDosMandos()
    {
        var primero = Gamepad.current; var segundo = InputSystem.AddDevice<Gamepad>();
        try
        {
            yield return null; SesionJuego.Reiniciar(); C("ReiniciarPorDefecto"); C("PrepararParaSelector");
            C("MoverMando", 0, -1); C("MoverMando", 1, 1); C("ConfirmarAsignacion");
            PermitirReintento("Level1_Renato"); SceneManager.LoadScene("Level1_Renato"); yield return null; yield return null; ObtenerJugadores();
            Object.FindFirstObjectByType<BossController>()?.StopAllCoroutines();
            InputSystem.QueueStateEvent(primero, new GamepadState().WithButton(GamepadButton.South));
            yield return null; yield return null; Ganar(); yield return new WaitForSecondsRealtime(.3f);
            Check(Resultado != null && Boton("Revancha").interactable, "Mantener Cruz al ganar con dos mandos no activa una revancha accidental.");
            InputSystem.QueueStateEvent(primero, new GamepadState()); yield return null; yield return null;
            yield return Tecla(Key.RightArrow); yield return Tecla(Key.Enter);
            Check(Resultado != null && EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "Con dos mandos, el teclado no interfiere en los resultados.");
            yield return Mando(primero, new GamepadState().WithButton(GamepadButton.DpadRight));
            Check(EventSystem.current.currentSelectedGameObject == Boton("Elegir nivel").gameObject, "El primer mando puede elegir la salida.");
            yield return Mando(segundo, new GamepadState { leftStick = Vector2.left });
            Check(EventSystem.current.currentSelectedGameObject == Boton("Revancha").gameObject, "El segundo mando puede cambiar la selección con su stick.");
            yield return Mando(segundo, new GamepadState().WithButton(GamepadButton.DpadRight));
            yield return Mando(segundo, new GamepadState().WithButton(GamepadButton.South)); yield return null;
            Check(SceneManager.GetActiveScene().name == "LevelSelect" && EventSystem.current.sendNavigationEvents,
                "El segundo mando confirma Elegir nivel y se restaura la navegación del selector.");
        }
        finally { if (segundo.added) InputSystem.RemoveDevice(segundo); }
    }
    private static void RevisarDiseno(Vector2Int formato)
    {
        var cartel = Resultado.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Victoria en equipo");
        Rect limites = RectEnPantalla(cartel, Camera.main);
        Check(limites.xMin >= 0 && limites.xMax <= formato.x && limites.yMin >= 0 && limites.yMax <= formato.y,
            "El diseño cooperativo cabe completo en " + formato + ".");
        var mateo = Resultado.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Resultados de Mateo");
        var lucas = Resultado.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Resultados de Lucas");
        Check(!RectEnPantalla(mateo, Camera.main).Overlaps(RectEnPantalla(lucas, Camera.main)), "Las tarjetas de ambos jugadores permanecen separadas.");
        foreach (var texto in cartel.GetComponentsInChildren<TMP_Text>())
        {
            texto.ForceMeshUpdate();
            Check(!texto.isTextOverflowing, "Se muestra completo «" + texto.text + "» en " + formato + ".");
        }
    }
}
