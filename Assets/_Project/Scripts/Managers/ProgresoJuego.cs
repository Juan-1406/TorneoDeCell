using UnityEngine;

public static class ProgresoJuego
{
    private const string Prefijo = "jefe_derrotado_";
    private const int TotalJefes = 4;
    private const string FaseUnoPadrePasta = "padre_pasta_fase_1_superada";
    private const string PrefijoRecord = "record_nivel_";

    internal static int GuardarRecordNivel(string escena, int puntos)
    {
        string clave = PrefijoRecord + escena;
        int guardado = PlayerPrefs.GetInt(clave, -1);
        int record = Mathf.Max(Mathf.Clamp(guardado, 0, PuntuacionNivel.Maximo), Mathf.Clamp(puntos, 0, PuntuacionNivel.Maximo));
        if (guardado == record) return record;

        PlayerPrefs.SetInt(clave, record);
        PlayerPrefs.Save();
        return record;
    }

    public static bool PadrePastaFaseUnoSuperada => PlayerPrefs.GetInt(FaseUnoPadrePasta, 0) == 1;

    public static void MarcarPadrePastaFaseUnoSuperada()
    {
        PlayerPrefs.SetInt(FaseUnoPadrePasta, 1);
        PlayerPrefs.Save();
    }

    public static bool JefeDerrotado(int id)
    {
        return PlayerPrefs.GetInt(Prefijo + id, 0) == 1;
    }

    public static void MarcarDerrotado(int id)
    {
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
<<<<<<< HEAD
        // Padre Pasta es jugable y repetible sin exigir victorias previas ni un asset de pruebas.
        return id >= 0 && id < TotalJefes && (id == 1 ||
            (NivelDesbloqueado(id) && !NivelCompletado(id)));
=======
        if (RegistroMandoFisico.Activo) return id == 0 || id == 1;
        return id >= 0 && id < TotalJefes && NivelDesbloqueado(id) && !NivelCompletado(id);
>>>>>>> 708642cf1bcf7661c7d7159c92a54bd3da63eeb1
    }

    public static bool PuedeCargarEscena(string escena)
    {
        if (SesionJuego.EscenaRepeticion == escena) return true;
        switch (escena)
        {
            case "Level1_Renato": return PuedeJugarNivel(0);
            case "Level2_PadrePasta": return PuedeJugarNivel(1);
            case "Level3_JBL": return PuedeJugarNivel(2);
            case "Level4_Diddy": return PuedeJugarNivel(3);
            default: return true;
        }
    }

    public static bool NivelDesbloqueado(int id)
    {
<<<<<<< HEAD
        if (id == 1) return true;
=======
        if (RegistroMandoFisico.Activo && (id == 0 || id == 1)) return true;
        if (id == 1) return JefeDerrotado(0);
>>>>>>> 708642cf1bcf7661c7d7159c92a54bd3da63eeb1
        if (id < TotalJefes - 1) return true;

        for (int i = 0; i < TotalJefes - 1; i++)
        {
            if (!JefeDerrotado(i)) return false;
        }
        return true;
    }

    public static void Borrar()
    {
        PlayerPrefs.DeleteKey(FaseUnoPadrePasta);
        for (int i = 0; i < TotalJefes; i++)
        {
            PlayerPrefs.DeleteKey(Prefijo + i);
        }
        PlayerPrefs.Save();
        SesionJuego.Reiniciar();
    }
}
