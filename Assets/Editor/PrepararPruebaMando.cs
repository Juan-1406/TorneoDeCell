using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class PrepararPruebaMando
{
    public static void Build()
    {
        string producto = PlayerSettings.productName, compania = PlayerSettings.companyName;
        try
        {
            // Perfil de progreso separado: la prueba física no modifica la partida del usuario.
            PlayerSettings.productName = "TorneoCell - Prueba de mando";
            PlayerSettings.companyName = "TorneoCellPruebas";
            Directory.CreateDirectory("Builds/Mando");
            BuildReport informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/Mando/TorneoCellMando.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (informe.summary.result != BuildResult.Succeeded) throw new Exception("Falló la build de prueba del mando.");
            File.WriteAllText("Logs/Mando-Build.txt", $"OK · {informe.summary.totalSize} bytes · {informe.summary.totalTime}");
        }
        finally
        {
            PlayerSettings.productName = producto; PlayerSettings.companyName = compania;
        }
    }
}
