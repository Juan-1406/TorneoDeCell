using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarCinematicasRenato
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    public static void Run()
    {
        string[] argumentos = Environment.GetCommandLineArgs();
        int indice = Array.IndexOf(argumentos, "-resultadosCinematicas");
        string salida = indice >= 0 && indice + 1 < argumentos.Length ? argumentos[indice + 1] : "Logs/CinematicasRenato";
        Ejecutar(salida, Pruebas);
    }
    private static T Campo<T>(object objeto, string nombre) => (T)objeto.GetType().GetField(nombre, Privado).GetValue(objeto);
    private static bool Propiedad(object objeto, string nombre) => (bool)objeto.GetType().GetProperty(nombre, Privado).GetValue(objeto);
    private static CinematicaRenato Cine => Object.FindFirstObjectByType<CinematicaRenato>();
    private static DirectorOleadas Director => Object.FindFirstObjectByType<DirectorOleadas>();
    private static Health Mateo => GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
    private static IEnumerator Hasta(Func<bool> condicion, string mensaje, float maximo = 12f)
    {
        float limite = Time.realtimeSinceStartup + maximo;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        Check(condicion(), mensaje);
    }
    private static IEnumerator Cargar(bool soloJefe = false)
    {
        SesionJuego.Reiniciar();
        PermitirReintento("Level1_Renato");
        if (soloJefe) SesionJuego.GuardarProgresoOleadas("Level1_Renato", 3);
        SceneManager.LoadScene("Level1_Renato");
        yield return null; yield return null;
        yield return Hasta(() => Cine != null && Cine.EnCurso, "Cinemática iniciada al cargar.");
    }
    private static void Restauracion(CinematicaRenato cine)
    {
        Check(!cine.EnCurso && !Propiedad(cine.GetComponent<PresentacionRenato>(), "EnCinematica"), "La pose cinematográfica se libera.");
        Check(Mateo.GetComponent<PlayerMovement>().enabled && Mateo.GetComponent<PlayerParry>().enabled && Mateo.GetComponent<Rigidbody2D>().simulated,
            "Movimiento, parry y física de Mateo restaurados.");
        Check(!Propiedad(Mateo.GetComponent<PlayerShooting>(), "BloqueadoPorDialogo"), "El disparo recupera su estado anterior.");
        Check(Mathf.Approximately(Camera.main.orthographicSize, Campo<float>(cine, "ortografica")) &&
            Quaternion.Angle(Camera.main.transform.rotation, Campo<Quaternion>(cine, "rotacionCamara")) < .01f &&
            Vector3.Distance(Camera.main.transform.position, Campo<Vector3>(cine, "posicionCamara")) < .03f,
            "Cámara sin zoom, giro ni desplazamiento residual.");
        Check(Camera.main.GetComponent<CinemachineBrain>().enabled, "Cinemachine recupera el control.");
        Check(Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).All(l => !l.name.Contains("impacto de René") || !l.enabled), "Sin líneas de energía después de la cinemática.");
        Check(Object.FindObjectsByType<CinematicaRenato>(FindObjectsSortMode.None).Length == 1, "No hay jefe ni controlador duplicado.");
    }
    private static IEnumerator Pruebas()
    {
        yield return Cargar();
        var cine = Cine; var director = Director;
        Check(director.EnemigosActivos == 0 && director.EntradasEnCurso == 0 && !director.JefeActivo, "La presentación inicial precede a todos los enemigos.");
        foreach(string campo in new[]{"risaClip","ordenClip","retiradaClip","caidaClip","aterrizajeClip","incorporacionClip","gritoClip","lentesClip"})
        {
            var clip=Campo<AnimationClip>(cine,campo);
            Check(clip!=null,"Clip conectado: "+campo);
            var curva=UnityEditor.AnimationUtility.GetObjectReferenceCurve(clip,
                new UnityEditor.EditorCurveBinding {path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"});
            Check(curva!=null && curva.Select(k=>k.value).Distinct().Count()>1,
                "El clip cambia sprites originales, no sólo Transform: "+campo);
        }
        var balcon=cine.GetComponent<BalconRenato>();
        Check(balcon!=null && balcon.OrdenBaranda>cine.GetComponent<PresentacionRenato>().Cuerpo.sortingOrder,
            "La reja se dibuja por delante del mismo sprite del jefe.");
        yield return new WaitForSeconds(1.1f);
        yield return Capturar("Balcon-risa",1280,720);
        yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Dialogo, "Primera conversación abierta.");
        Check(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains("¡Primero tendrás que derrotar a mis súbditos!")), "Texto inicial dentro del cuadro original.");
        Check(!Propiedad(Object.FindFirstObjectByType<HudCombate>(), "ControlesVisibles"), "La ayuda de combate no tapa el diálogo.");
        Check(cine.GetComponent<PresentacionRenato>().Cuerpo.maskInteraction==SpriteMaskInteraction.VisibleInsideMask,
            "La máscara del balcón oculta el cuerpo debajo de la plataforma.");
        yield return Capturar("Dialogo-inicial", 1280, 720);
        yield return Capturar("Dialogo-inicial-vertical", 1080, 1920);
        var pausa = Object.FindFirstObjectByType<PauseManager>();
        yield return Tecla(Key.Escape);
        Check(SesionJuego.EnPausa && cine.EnCurso, "Escape conserva la pausa durante la cinemática.");
        yield return new WaitForSecondsRealtime(.15f);
        Check(cine.Etapa == CinematicaRenato.Momento.Dialogo && director.EnemigosActivos == 0, "La pausa no avanza el diálogo ni las oleadas.");
        yield return Tecla(Key.Escape);
        Check(!SesionJuego.EnPausa && pausa.enabled, "La pausa reanuda sin perder la cinemática.");
        yield return Tecla(Key.Enter);
        yield return new WaitForSeconds(.95f);
        yield return Capturar("Balcon-retirada",1280,720);
        yield return Hasta(() => !cine.EnCurso, "La confirmación manual permite terminar la presentación inicial.");
        Restauracion(cine);
        Check(balcon.Retirado && cine.GetComponent<PresentacionRenato>().Cuerpo.maskInteraction==SpriteMaskInteraction.None,
            "La retirada libera la máscara y conserva el decorado sin interferir en el combate.");
        Check(!cine.GetComponent<BossController>().enabled && !Campo<GameObject>(director, "barraJefe").activeSelf, "René permanece fuera del combate y sin barra durante las oleadas.");
        Mateo.Invulnerable = true;
        float limite = Time.realtimeSinceStartup + 55f;
        while (!cine.EnCurso && Time.realtimeSinceStartup < limite)
        {
            foreach (var enemigo in Object.FindObjectsByType<EnemigoMenor>(FindObjectsSortMode.None)) enemigo.Vida.RecibirDanio(9999);
            yield return null;
        }
        Check(cine.EnCurso && director.IndiceOleada == 3 && director.EnemigosActivos == 0 && director.EntradasEnCurso == 0,
            "La segunda secuencia sólo comienza después de superar las tres oleadas.");
        yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Grito, "Entrada con caída, aterrizaje e incorporación llega al grito.");
        Check(!cine.GetComponent<BossController>().enabled && !cine.GetComponent<Collider2D>().enabled && !director.JefeActivo,
            "Sin ataques, colisiones ni combate durante la intimidación.");
        Check(!Propiedad(cine.GetComponent<SegundaFaseRenato>(), "CombateTransformado"), "El grito no activa la transformación de fase dos.");
        yield return new WaitForSeconds(.55f);
        yield return Capturar("Grito", 1280, 720);
        yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Dialogo, "Diálogo después del grito y los lentes.");
        yield return new WaitForSeconds(.3f);
        Check(cine.Etapa == CinematicaRenato.Momento.Dialogo && !director.JefeActivo, "El diálogo espera confirmación sin iniciar el combate por tiempo.");
        yield return Tecla(Key.Escape);
        yield return Tecla(Key.Enter);
        Check(!SesionJuego.EnPausa && cine.Etapa == CinematicaRenato.Momento.Dialogo,
            "Confirmar Continuar en la pausa no consume también el diálogo.");
        yield return Capturar("Dialogo-entrada", 1280, 720);
        yield return Tecla(Key.Enter);
        yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Nombre, "Cartel RENATO PUENTE después del diálogo.");
        yield return new WaitForSeconds(.25f);
        yield return Capturar("Nombre-jefe", 1280, 720);
        yield return Hasta(() => director.JefeActivo && !cine.EnCurso, "Primera fase habilitada sólo al terminar el regreso de cámara.");
        Restauracion(cine);
        Check(cine.GetComponent<BossController>().enabled && cine.GetComponent<Collider2D>().enabled && Campo<GameObject>(director, "barraJefe").activeSelf,
            "Combate con barra, colisiones y ataques originales.");
        var fase = cine.GetComponent<SegundaFaseRenato>();
        cine.GetComponent<Health>().RecibirDanio(9999);
        yield return Hasta(() => Propiedad(fase, "CombateTransformado"), "La transformación y el combate de segunda fase siguen funcionando.");
        yield return Victoria(fase);

        foreach (var momento in new[] { CinematicaRenato.Momento.Caida, CinematicaRenato.Momento.Aterrizaje,
            CinematicaRenato.Momento.Incorporacion, CinematicaRenato.Momento.Grito, CinematicaRenato.Momento.Dialogo,
            CinematicaRenato.Momento.Nombre, CinematicaRenato.Momento.Regreso })
        {
            yield return Cargar(true); cine = Cine; director = Director;
            if (momento == CinematicaRenato.Momento.Nombre || momento == CinematicaRenato.Momento.Regreso)
            {
                yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Dialogo, "Diálogo previo al cartel.");
                yield return Tecla(Key.Enter);
            }
            yield return Hasta(() => cine.Etapa == momento, "Llegada a punto de omisión: " + momento);
            yield return Tecla(Key.Tab);
            yield return Hasta(() => director.JefeActivo && !cine.EnCurso, "Tab omite " + momento + " y comienza la primera fase.");
            Restauracion(cine);
        }
        yield return Cargar(); cine = Cine;
        yield return Tecla(Key.Tab);
        yield return Hasta(() => !cine.EnCurso, "También se puede omitir la primera cinemática.");
        Restauracion(cine);
        yield return Cargar(true); cine = Cine;
        cine.enabled = false;
        Check(!cine.EnCurso && Camera.main.GetComponent<CinemachineBrain>().enabled && Mateo.GetComponent<PlayerMovement>().enabled,
            "Interrumpir el componente restaura cámara y controles inmediatamente.");
    }

    private static IEnumerator Victoria(SegundaFaseRenato fase)
    {
        string[] claves = { "jefe_derrotado_0", "record_nivel_Level1_Renato" };
        bool[] existian = claves.Select(PlayerPrefs.HasKey).ToArray();
        int[] valores = claves.Select(k => PlayerPrefs.GetInt(k)).ToArray();
        try
        {
            var vida = fase.GetComponent<Health>();
            vida.Invulnerable = false; vida.RecibirDanio(9999);
            yield return new WaitForSecondsRealtime(1.3f);
            for (int pagina = 0; pagina < 3; pagina++) yield return Tecla(Key.Enter);
            yield return Hasta(() => Campo<object>(fase, "etapa").ToString() == "Victoria", "La despedida y victoria originales terminan tras confirmar sus tres páginas.");
            Check(!Cine.EnCurso, "La victoria no vuelve a disparar las introducciones.");
        }
        finally
        {
            for (int i = 0; i < claves.Length; i++)
                if (existian[i]) PlayerPrefs.SetInt(claves[i], valores[i]); else PlayerPrefs.DeleteKey(claves[i]);
            PlayerPrefs.Save();
        }
    }
}
