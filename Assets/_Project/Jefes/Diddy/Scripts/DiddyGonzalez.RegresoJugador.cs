using UnityEngine;

public sealed partial class DiddyGonzalez
{
    internal void PrepararRegresoJugador()
    {
        if (CambiandoDeFase || terminando) return;
        StopAllCoroutines(); LimpiarFlashes(); marca.enabled = false; OcultarReticula();
        aturdidoPorFlotador1 = accionFase1EnCurso = presentandoCabina3 = enAtaqueRobot3 = false;
        if (Fase3Activa) { LimpiarPeligrosRobot3(); Pose3(IdleRobot3); EstadoRobot3 = "Reaparicion"; }
        else if (Fase2Activa) { LimpiarFase2(); Pose2("Idle"); }
        else IniciarVisualFase1("Idle");
    }
    internal void ReanudarTrasRegresoJugador()
    {
        if (CambiandoDeFase || terminando) return;
        BuscarParticipanteActivo();
        StopAllCoroutines();
        audioMusica.UnPause(); audioEfectos.UnPause(); audioPausado = false;
        if (Fase3Activa) StartCoroutine(CombateRobot3());
        else if (Fase2Activa) StartCoroutine(CombateFase2());
        else StartCoroutine(Combate());
    }
}
