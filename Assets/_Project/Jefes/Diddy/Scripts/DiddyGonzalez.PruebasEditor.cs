#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    private int siguienteVigilanciaEditor3;
    internal bool ProbarVigilanciaEditor()
    {
        if(!Fase3Activa||transicionRobot3||terminando||vida.VidaActual<=0||jugador.VidaActual<=0||SesionJuego.EnReaparicion||SesionJuego.EnPausa)
        {
            Debug.LogWarning("[Diddy pruebas] H: entra a fase 3 y reanuda el combate para probar drones.",this);return false;
        }
        var variante=(VarianteVigilanciaDiddy)(siguienteVigilanciaEditor3++%3);
        StopAllCoroutines();LimpiarPeligrosRobot3();enAtaqueRobot3=true;AtaqueRobot3Actual=5;
        Debug.Log("[Diddy pruebas] H: drones "+(char)('A'+(int)variante)+" - "+variante,this);
        StartCoroutine(EnsayarVigilanciaEditor3(variante));return true;
    }
    private IEnumerator EnsayarVigilanciaEditor3(VarianteVigilanciaDiddy variante)
    {
        yield return EjecutarVigilancia3(variante);
        enAtaqueRobot3=false;Pose3(IdleRobot3);EstadoRobot3="Idle";yield return CombateRobot3();
    }
    private int siguienteRayoEditor3;
    internal bool ProbarRayoEditor()
    {
        if(!Fase3Activa||transicionRobot3||terminando||vida.VidaActual<=0||jugador.VidaActual<=0||SesionJuego.EnReaparicion||SesionJuego.EnPausa)
        {
            Debug.LogWarning("[Diddy pruebas] Y: entra a la fase 3 y reanuda el combate para probar el rayo.",this);return false;
        }
        if(!ParteViva3(2))
        {
            Debug.LogWarning("[Diddy pruebas] Nucleo destruido: pulsa O para restaurarlo antes de usar Y.",this);return false;
        }
        var variante=(VarianteRayoDiddy)(siguienteRayoEditor3++%3);
        StopAllCoroutines();LimpiarPeligrosRobot3();enAtaqueRobot3=true;AtaqueRobot3Actual=2;
        Debug.Log("[Diddy pruebas] Y: rayo "+(char)('A'+(int)variante)+" - "+variante,this);
        StartCoroutine(EnsayarRayoEditor3(variante));return true;
    }
    private IEnumerator EnsayarRayoEditor3(VarianteRayoDiddy variante)
    {
        yield return EjecutarRayoPortales3(variante);
        enAtaqueRobot3=false;Pose3(IdleRobot3);EstadoRobot3="Idle";
        yield return CombateRobot3();
    }
    private int siguienteFichasEditor3;
    internal bool ProbarFichasEditor()
    {
        if(!Fase3Activa||transicionRobot3||terminando||vida.VidaActual<=0||jugador.VidaActual<=0||SesionJuego.EnReaparicion||SesionJuego.EnPausa)
        {
            Debug.LogWarning("[Diddy pruebas] T: entra a la fase 3 y reanuda el combate para probar las fichas.",this);return false;
        }
        var variante=(VarianteFichasDiddy)(siguienteFichasEditor3++%3);
        StopAllCoroutines();LimpiarPeligrosRobot3();enAtaqueRobot3=true;AtaqueRobot3Actual=3;
        Debug.Log("[Diddy pruebas] T: fichas "+(char)('A'+(int)variante)+" - "+variante,this);
        StartCoroutine(EnsayarFichasEditor3(variante));return true;
    }
    private IEnumerator EnsayarFichasEditor3(VarianteFichasDiddy variante)
    {
        yield return EjecutarPatronFichas3(variante);
        enAtaqueRobot3=false;Pose3(IdleRobot3);EstadoRobot3="Recuperacion";
        yield return new WaitForSeconds(Mathf.Max(0,recuperacionFichas3-1f));yield return CombateRobot3();
    }
    private int siguienteLluviaEditor3;
    internal bool ProbarLluviaEditor()
    {
        if(!Fase3Activa||transicionRobot3||terminando||vida.VidaActual<=0||jugador.VidaActual<=0||SesionJuego.EnReaparicion||SesionJuego.EnPausa)
        {
            Debug.LogWarning("[Diddy pruebas] P: entra a la fase 3 y reanuda el combate para probar la lluvia.",this);return false;
        }
        if(!ParteViva3(0))
        {
            Debug.LogWarning("[Diddy pruebas] Lanzador destruido: pulsa O para restaurar la fase antes de usar P.",this);return false;
        }
        var variante=(VarianteLluviaDiddy)(siguienteLluviaEditor3++%3);
        StopAllCoroutines();LimpiarPeligrosRobot3();enAtaqueRobot3=true;AtaqueRobot3Actual=0;
        Debug.Log("[Diddy pruebas] P: lluvia "+(char)('A'+(int)variante)+" - "+variante,this);
        StartCoroutine(EnsayarLluviaEditor3(variante));return true;
    }
    private IEnumerator EnsayarLluviaEditor3(VarianteLluviaDiddy variante)
    {
        yield return EjecutarLluvia3(variante);
        enAtaqueRobot3=false;Pose3(IdleRobot3);EstadoRobot3="Recuperacion";
        yield return new WaitForSeconds(Mathf.Max(0,recuperacionLluvia3-1f));
        yield return CombateRobot3();
    }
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
