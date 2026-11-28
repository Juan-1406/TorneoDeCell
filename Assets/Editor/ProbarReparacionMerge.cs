using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using static ProbarMenuPausa;

// Reutiliza los recorridos reales de ambas versiones para comprobar su integración.
public static class ProbarReparacionMerge
{
    private static bool soloRestantes;
    public static void Run()
    {
        soloRestantes = false;
        // El commit trae el generador actualizado, pero faltaban sus clips de entrada/salida.
        // Actualiza los assets existentes conservando sus GUID.
        PrepararAnimaciones2026.Run();
        Ejecutar("Logs/ReparacionMerge", Pruebas);
    }

    public static void RunRestantes()
    {
        soloRestantes = true;
        Ejecutar("Logs/ReparacionMerge-Restantes", Pruebas);
    }

    private static IEnumerator Recorrido(System.Type tipo, string metodo) =>
        (IEnumerator)tipo.GetMethod(metodo, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

    private static IEnumerator Pruebas()
    {
        string[] claves = { "jefe_derrotado_0", "jefe_derrotado_1", "jefe_derrotado_2", "jefe_derrotado_3",
            "padre_pasta_fase_1_superada", "record_nivel_Level1_Renato", "record_nivel_Level2_PadrePasta" };
        bool[] existian = claves.Select(PlayerPrefs.HasKey).ToArray();
        int[] valores = claves.Select(k => PlayerPrefs.GetInt(k)).ToArray();
        try
        {
            var recursos = RecursosAnimacionesCombate.Cargar();
            foreach (var controlador in new[] { recursos.cellRojo, recursos.cellMorado })
                foreach (string estado in new[] { "IniciarVuelo", "FinalizarVuelo" })
                    Check(controlador.animationClips.Any(c => c.name.EndsWith("_" + estado)),
                        controlador.name + " contiene el clip " + estado);
            if (!soloRestantes)
            {
                Directory.CreateDirectory("Logs/MandoEsquivas");
                yield return Recorrido(typeof(ProbarMandoEsquivas), "RecorridoMenus");
                yield return Recorrido(typeof(ProbarMandoEsquivas), "Teclado");
                yield return Recorrido(typeof(ProbarMejorasRenato), "PuntosDeControl");
                yield return Recorrido(typeof(ProbarMejorasRenato), "FinDePartida");
            }
            yield return Recorrido(typeof(ProbarEntradaParryYLimites), "Pruebas");
            yield return Recorrido(typeof(ProbarPadrePastaPrimeraFase), "Partida");
        }
        finally
        {
            for (int i = 0; i < claves.Length; i++)
                if (existian[i]) PlayerPrefs.SetInt(claves[i], valores[i]); else PlayerPrefs.DeleteKey(claves[i]);
            PlayerPrefs.Save();
            SesionJuego.Reiniciar();
        }
    }
}
