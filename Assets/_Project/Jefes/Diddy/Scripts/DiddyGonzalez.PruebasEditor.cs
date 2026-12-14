#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    private bool PrepararDepuracionEditor()
    {
        var depuracion = DepuracionDiddyEditor.Asegurar(this);
        if (!depuracion.ConsumirDestino(out int fase)) return false;
        // Wait for LevelManager.Start (including the optional second player and HUD).
        StartCoroutine(IniciarFasePruebasEditor(fase, depuracion));
        return true;
    }

    private IEnumerator IniciarFasePruebasEditor(int fase, DepuracionDiddyEditor depuracion)
    {
        yield return null;
        if (fase == 1)
        {
            SesionJuego.RegistrarCinematica(gameObject.scene.name, "diddy.introduccion");
            vida.RestaurarVida(vida.VidaMaxima);
            PrepararVisualFase1();
        }
        else if (fase == 2)
        {
            Fase2Activa = true; SegundaToma = true;
            vida.IniciarEtapa(vidaFase2);
            PrepararArenaFase2(); Pose2("Idle");
        }
        else
        {
            Fase3Activa = true; SegundaToma = true; ListaTerceraFase = true;
            vida.IniciarEtapa(vidaLanzador3 + vidaRodillos3 + vidaNucleo3 + vidaCabina3);
            hurtbox.enabled = false;
            foreach (var ambiente in FindObjectsByType<AmbienteCabanaDiddy>(FindObjectsSortMode.None))
                if (ambiente.gameObject.scene == gameObject.scene) ambiente.gameObject.SetActive(false);
            PrepararAzotea3(); Pose3("Idle");
            for (int i = 0; i < partesRobot3.Count; i++) partesRobot3[i].Salud.Invulnerable = i == 3;
        }
        // IniciarEtapa notifies the existing health bar; no duplicate HUD or controller.
        vida.Invulnerable = false;
        Mensaje("PRUEBAS DEL EDITOR — FASE " + fase);
        audioMusica.Play();
        depuracion.RestaurarParticipantes();
        StartCoroutine(fase == 3 ? CombateRobot3() : fase == 2 ? CombateFase2() : Combate());
        depuracion.Lista = true;
        Debug.Log("[Diddy pruebas] Fase " + fase + " lista, sin cinematica. Vida del jefe: " + vida.VidaActual + "/" + vida.VidaMaxima +
            (fase == 3 ? "; componentes restaurados: " + partesRobot3.Count : ""), this);
    }

    internal bool TieneFasePruebasEditor(int fase) => fase == 1 ||
        fase == 2 && Fase2Preparada || fase == 3 && Fase3Preparada;
}
#endif
