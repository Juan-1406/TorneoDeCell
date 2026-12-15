using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

// Brief selector/scene smoke test. Does not create or erase saved progress.
public static class ProbarDesbloqueoNiveles
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run() => Ejecutar("Logs/DesbloqueoNiveles",Pruebas);
    private static LevelSelectUI.NivelEntrada[] Entradas(LevelSelectUI ui) =>
        (LevelSelectUI.NivelEntrada[])typeof(LevelSelectUI).GetField("niveles",Privado).GetValue(ui);
    private static Button Boton(string nombre) => GameObject.Find(nombre).GetComponent<Button>();

    private static IEnumerator Pruebas()
    {
        bool modoOriginal=ProgresoJuego.DesbloqueoPruebasActivo;
        var claves=Enumerable.Range(0,4).Select(i=>"jefe_derrotado_"+i)
            .Concat(new[]{"padre_pasta_fase_1_superada","record_nivel_Level1_Renato",
                "record_nivel_Level2_PadrePasta","record_nivel_Level3_Diddy"}).ToArray();
        var valores=claves.Select(k=>(existe:PlayerPrefs.HasKey(k),valor:PlayerPrefs.GetInt(k))).ToArray();
        try
        {
            ProgresoJuego.EstablecerDesbloqueoPruebas(false);
            yield return null;
            var ui=Object.FindFirstObjectByType<LevelSelectUI>();
            var entradas=Entradas(ui);
            bool[] disponibles=entradas.Select(n=>n.boton.interactable).ToArray();
            bool[] candados=entradas.Select(n=>n.selloCandado.activeSelf).ToArray();
            string[] estados=entradas.Select(n=>n.estado.text).ToArray();
            string[] escenas=entradas.Where(n=>Application.CanStreamedLevelBeLoaded(n.escena))
                .Select(n=>n.escena).ToArray();
            Boton("BotonDesbloquearPruebas").onClick.Invoke();
            Check(ProgresoJuego.DesbloqueoPruebasActivo&&entradas.All(n=>n.boton.interactable),
                "Desbloqueo inmediato de todos los niveles disponibles, incluidos los completados");
            Check(entradas.Where(n=>Application.CanStreamedLevelBeLoaded(n.escena)).All(n=>!n.selloCandado.activeSelf),
                "Los candados desaparecen inmediatamente");
            Check(ProgresoJuego.PuedeJugarNivel(1000)&&ProgresoJuego.NivelDesbloqueado(1000),
                "Los futuros niveles no dependen de un máximo fijo");
            Boton("BotonRestaurarProgresion").onClick.Invoke();
            Check(entradas.Select(n=>n.boton.interactable).SequenceEqual(disponibles)&&
                entradas.Select(n=>n.selloCandado.activeSelf).SequenceEqual(candados)&&
                entradas.Select(n=>n.estado.text).SequenceEqual(estados),"Restauración inmediata del estado real del selector");
            Boton("BotonDesbloquearPruebas").onClick.Invoke();
            foreach(string escena in escenas)
            {
                Check(Object.FindFirstObjectByType<SceneLoader>().IntentarCargarEscena(escena),"Carga directa autorizada: "+escena);
                yield return null; yield return null;
                Check(SceneManager.GetActiveScene().name==escena&&ProgresoJuego.DesbloqueoPruebasActivo,
                    "Entrada al nivel conserva el desbloqueo temporal: "+escena);
                SceneManager.LoadScene("LevelSelect");
                yield return null; yield return null;
            }
            ui=Object.FindFirstObjectByType<LevelSelectUI>();
            typeof(LevelSelectUI).GetField("mostrarBotonesPruebas",Privado).SetValue(ui,false);
            yield return null;
            Check(!ProgresoJuego.DesbloqueoPruebasActivo&&GameObject.Find("BotonDesbloquearPruebas")==null&&
                GameObject.Find("BotonRestaurarProgresion")==null,"Ocultar desde Inspector restaura progresión y oculta ambos botones");
            Check(claves.Select(k=>(existe:PlayerPrefs.HasKey(k),valor:PlayerPrefs.GetInt(k))).SequenceEqual(valores),
                "El progreso y los récords reales permanecen intactos");
        }
        finally { ProgresoJuego.EstablecerDesbloqueoPruebas(modoOriginal); }
    }
}
