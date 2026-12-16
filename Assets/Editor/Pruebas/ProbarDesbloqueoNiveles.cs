using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarDesbloqueoNiveles
{
    private const BindingFlags P = BindingFlags.Instance | BindingFlags.NonPublic;
    private static LevelSelectUI Ui => Object.FindFirstObjectByType<LevelSelectUI>();
    private static LevelSelectUI.NivelEntrada[] Entradas => (LevelSelectUI.NivelEntrada[])typeof(LevelSelectUI).GetField("niveles", P).GetValue(Ui);
    private static Button Accion(string nombre) => (Button)typeof(LevelSelectUI).GetField(nombre, P).GetValue(Ui);
    public static void Run() => Ejecutar("Logs/Progresion-Normal", Pruebas);
    private static void Estado(bool renato, bool padre)
    {
        PlayerPrefs.SetInt("jefe_derrotado_0", renato ? 1 : 0);
        PlayerPrefs.SetInt("jefe_derrotado_1", padre ? 1 : 0);
        PlayerPrefs.SetInt("jefe_derrotado_2", 0);
        PlayerPrefs.SetInt("padre_pasta_fase_1_superada", 0);
        PlayerPrefs.Save();
    }
    private static IEnumerator Selector()
    {
        Time.timeScale = 1; SesionJuego.Reiniciar(); SceneManager.LoadScene("LevelSelect");
        yield return null; yield return null;
    }
    private static void SinHerramientas()
    {
        Check(Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .All(b => b.name != "BotonDesbloquearPruebas" && b.name != "BotonRestaurarProgresion"), "Los dos botones se eliminan también de la jerarquía inactiva.");
        Check(Ui.GetComponentsInChildren<TMP_Text>(true).All(t => !t.text.Contains("Pruebas") && !t.text.Contains("Restaurar progresión normal")),
            "El selector no conserva etiquetas del modo de pruebas.");
        foreach (var boton in Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.interactable))
            foreach (var destino in new[] { boton.navigation.selectOnDown, boton.navigation.selectOnUp, boton.navigation.selectOnLeft, boton.navigation.selectOnRight })
                Check(destino == null || destino.IsActive() && destino.IsInteractable(), "Los enlaces de " + boton.name + " apuntan a controles disponibles.");
    }
    private static IEnumerator Pruebas()
    {
        var virtualPad = Gamepad.current;
        var habilitados = Gamepad.all.Where(g => g.enabled).ToArray();
        foreach (var pad in habilitados) InputSystem.DisableDevice(pad);
        try
        {
            Estado(false, false);
            PlayerPrefs.SetInt("record_nivel_Level1_Renato", 1234);
            PlayerPrefs.SetInt("record_coop_nivel_Level1_Renato", 4321);
            yield return Selector();
            Check(Entradas[0].boton.interactable && Entradas[1].boton.interactable && !Entradas[2].boton.interactable,
                "Desde cero, Renato y Padre Pasta están disponibles y Diddy permanece bloqueado.");
            Check(!Entradas[0].selloCandado.activeSelf && !Entradas[1].selloCandado.activeSelf && Entradas[2].selloCandado.activeSelf &&
                Entradas[1].requisito.text == "" && Entradas[2].requisito.text.Contains("Renato") && Entradas[2].requisito.text.Contains("Padre Pasta"),
                "Los candados y requisitos visuales coinciden con la progresión normal.");
            Check(Entradas[3].boton.interactable && Entradas[3].estado.text == "En memoria", "La carta conmemorativa mantiene su acceso.");
            Check(typeof(ProgresoJuego).GetMethod("EstablecerDesbloqueoPruebas") == null &&
                typeof(ProgresoJuego).GetProperty("DesbloqueoPruebasActivo") == null && typeof(LevelSelectUI).GetField("mostrarBotonesPruebas", P) == null,
                "El desbloqueo temporal y su ajuste del Inspector ya no existen en el código del juego.");
            Check(typeof(LevelSelectUI).Assembly.GetType("RespaldoProgresoPruebas") == null, "El respaldo de las pruebas pertenece únicamente al Editor.");
            foreach (var formato in new[] { new Vector2Int(1280, 720), new Vector2Int(2560, 1080), new Vector2Int(1080, 2340) })
                yield return Capturar("01-Selector-sin-pruebas", formato.x, formato.y, SinHerramientas);
            yield return null;
            EventSystem.current.SetSelectedGameObject(Entradas[0].boton.gameObject);
            yield return Tecla(Key.DownArrow);
            Check(EventSystem.current.currentSelectedGameObject == Accion("botonVolver").gameObject, "Flecha abajo lleva de Renato a Menú principal.");
            yield return Tecla(Key.RightArrow);
            Check(EventSystem.current.currentSelectedGameObject == Accion("botonProgreso").gameObject, "Flecha derecha conecta las acciones normales sin pasar por botones retirados.");
            InputSystem.EnableDevice(virtualPad); yield return null; yield return null;
            yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadLeft));
            Check(EventSystem.current.currentSelectedGameObject == Accion("botonVolver").gameObject, "La cruceta navega entre las acciones normales.");
            InputSystem.DisableDevice(virtualPad);
            Check(!Object.FindFirstObjectByType<SceneLoader>().IntentarCargarEscena("Level3_Diddy") && SceneManager.GetActiveScene().name == "LevelSelect",
                "La carga directa de Diddy tampoco evita el bloqueo.");

            foreach (var victorias in new[] { (renato: true, padre: false), (renato: false, padre: true), (renato: true, padre: true) })
            {
                Estado(victorias.renato, victorias.padre); yield return Selector();
                bool ambos = victorias.renato && victorias.padre;
                Check(ProgresoJuego.NivelDesbloqueado(2) == ambos && Entradas[2].boton.interactable == ambos && Entradas[2].selloCandado.activeSelf != ambos,
                    "Diddy exige ambas victorias: Renato=" + victorias.renato + ", Padre Pasta=" + victorias.padre + ".");
            }
            Check(PlayerPrefs.GetInt("record_nivel_Level1_Renato") == 1234 && PlayerPrefs.GetInt("record_coop_nivel_Level1_Renato") == 4321,
                "Actualizar el selector y volver a abrirlo conserva los récords individual y cooperativo.");

            // Comprobar el guardado por el flujo de victoria real, sin ningún modo que lo omita.
            Estado(false, false); yield return Selector();
            for (int i = 0; i < 2; i++)
            {
                string escena = i == 0 ? "Level1_Renato" : "Level2_PadrePasta";
                Entradas[i].boton.onClick.Invoke(); yield return null; yield return null;
                Check(SceneManager.GetActiveScene().name == escena, "La tarjeta carga " + escena + " con la progresión normal.");
                var nivel = Object.FindFirstObjectByType<LevelManager>();
                typeof(LevelManager).GetMethod("AlVencerJefe", P).Invoke(nivel, null); yield return null;
                Check(ProgresoJuego.JefeDerrotado(i) && PlayerPrefs.GetInt("record_nivel_" + escena) > 0,
                    "La victoria guarda el jefe completado y su récord en " + escena + ".");
                nivel.VolverASeleccion(); yield return null; yield return null;
                Check(Entradas[2].boton.interactable == (i == 1), "Diddy se habilita únicamente después de la segunda victoria.");
            }
            yield return Selector();
            Check(Entradas[2].boton.interactable && ProgresoJuego.PuedeCargarEscena("Level3_Diddy"), "Las victorias guardadas conservan el desbloqueo al reiniciar la sesión.");
            Entradas[2].boton.onClick.Invoke(); yield return null; yield return null;
            Check(SceneManager.GetActiveScene().name == "Level3_Diddy", "Diddy puede jugarse tras completar Renato y Padre Pasta.");
            yield return Selector(); Ui.ReiniciarProgreso();
            Check(Entradas[0].boton.interactable && Entradas[1].boton.interactable && !Entradas[2].boton.interactable &&
                !ProgresoJuego.JefeDerrotado(0) && !ProgresoJuego.JefeDerrotado(1), "Reiniciar progreso vuelve a dejar los dos primeros niveles disponibles y Diddy bloqueado.");
            SinHerramientas();
        }
        finally { foreach (var pad in habilitados) if (pad.added && !pad.enabled) InputSystem.EnableDevice(pad); }
    }
}
