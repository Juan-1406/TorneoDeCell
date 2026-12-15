using UnityEngine;

public static class ProgresoJuego
{
    // Independent of PlayerPrefs and scene/session resets: expires when the game closes.
    public static bool DesbloqueoPruebasActivo { get; private set; }
    public static event System.Action AlCambiarDesbloqueoPruebas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void IniciarDesbloqueoPruebas()
    {
        DesbloqueoPruebasActivo = false;
        AlCambiarDesbloqueoPruebas = null;
    }

    public static void EstablecerDesbloqueoPruebas(bool activo)
    {
        if (DesbloqueoPruebasActivo == activo) return;
        DesbloqueoPruebasActivo = activo;
        AlCambiarDesbloqueoPruebas?.Invoke();
    }
    private const string Prefijo = "jefe_derrotado_";
    private const int TotalJefes = 4;
    private const string FaseUnoPadrePasta = "padre_pasta_fase_1_superada";
    private const string PrefijoRecord = "record_nivel_";
    private const string PrefijoRecordCooperativo = "record_coop_nivel_";

    internal static int RecordNivel(string escena) => Mathf.Clamp(PlayerPrefs.GetInt(PrefijoRecord + escena, 0), 0, PuntuacionNivel.Maximo);

    internal static int GuardarRecordNivel(string escena, int puntos) => GuardarRecord(PrefijoRecord + escena, puntos);
    internal static int GuardarRecordCooperativo(string escena, int puntos) => GuardarRecord(PrefijoRecordCooperativo + escena, puntos);
    private static int GuardarRecord(string clave, int puntos)
    {
        int guardado = PlayerPrefs.GetInt(clave, -1);
        int record = Mathf.Max(Mathf.Clamp(guardado, 0, PuntuacionNivel.Maximo), Mathf.Clamp(puntos, 0, PuntuacionNivel.Maximo));
        if (DesbloqueoPruebasActivo) return record;
        if (guardado == record) return record;

        PlayerPrefs.SetInt(clave, record);
        PlayerPrefs.Save();
        return record;
    }

    public static bool PadrePastaFaseUnoSuperada => PlayerPrefs.GetInt(FaseUnoPadrePasta, 0) == 1;

    public static void MarcarPadrePastaFaseUnoSuperada()
    {
        if (DesbloqueoPruebasActivo) return;
        PlayerPrefs.SetInt(FaseUnoPadrePasta, 1);
        PlayerPrefs.Save();
    }

    public static bool JefeDerrotado(int id)
    {
        return PlayerPrefs.GetInt(Prefijo + id, 0) == 1;
    }

    public static void MarcarDerrotado(int id)
    {
        if (DesbloqueoPruebasActivo) return;
        PlayerPrefs.SetInt(Prefijo + id, 1);
        PlayerPrefs.Save();
    }

    public static bool NivelCompletado(int id)
    {
        // También reconoce victorias guardadas cuando solo existía la primera fase.
        return JefeDerrotado(id) || (id == 1 && PadrePastaFaseUnoSuperada);
    }

    public static bool PuedeJugarNivel(int id)
    {
        if (DesbloqueoPruebasActivo) return id >= 0;
        if (RegistroMandoFisico.Activo) return (id == 0 || id == 1) && !NivelCompletado(id);
        return id >= 0 && id < TotalJefes && NivelDesbloqueado(id) && !NivelCompletado(id);
    }

    public static bool PuedeCargarEscena(string escena)
    {
        if (DesbloqueoPruebasActivo) return true;
        if (SesionJuego.EscenaRepeticion == escena) return true;
        switch (escena)
        {
            case "Level1_Renato": return PuedeJugarNivel(0);
            case "Level2_PadrePasta": return PuedeJugarNivel(1);
            case "Level3_Diddy": return PuedeJugarNivel(2);
            case "Level3_JBL": return PuedeJugarNivel(3);
            case "Level4_Diddy": return PuedeJugarNivel(3);
            default: return true;
        }
    }

    public static bool NivelDesbloqueado(int id)
    {
        if (DesbloqueoPruebasActivo) return id >= 0;
        if (id == 0) return true;
        if (id == 1) return JefeDerrotado(0);
        if (id == 2) return JefeDerrotado(0) && JefeDerrotado(1);
        return false;
    }

    public static void Borrar()
    {
        if (DesbloqueoPruebasActivo) return;
        PlayerPrefs.DeleteKey(FaseUnoPadrePasta);
        for (int i = 0; i < TotalJefes; i++)
        {
            PlayerPrefs.DeleteKey(Prefijo + i);
        }
        foreach (string escena in new[] { "Level1_Renato", "Level2_PadrePasta", "Level3_Diddy", "Level4_Diddy", "Level3_JBL", "Level4_JBL" })
        {
            PlayerPrefs.DeleteKey(PrefijoRecord + escena);
            PlayerPrefs.DeleteKey(PrefijoRecordCooperativo + escena);
        }
        PlayerPrefs.Save();
        SesionJuego.Reiniciar();
    }
}
