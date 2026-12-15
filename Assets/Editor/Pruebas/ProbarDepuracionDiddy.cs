using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarDepuracionDiddy
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run() => Ejecutar("Logs/Diddy-Depuracion", Pruebas);
    private static DiddyGonzalez Jefe => Object.FindFirstObjectByType<DiddyGonzalez>();
    private static Health Mateo => GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
    private static void Limpiar()
    {
        Jefe.StopAllCoroutines();
        typeof(DiddyGonzalez).GetMethod("LimpiarFlashes", Privado).Invoke(Jefe, null);
    }
    private static IEnumerator Cambiar(Key tecla, int fase)
    {
        int anterior = Jefe.GetInstanceID();
        yield return Tecla(tecla);
        float limite = Time.realtimeSinceStartup + 12f;
        while (Time.realtimeSinceStartup < limite &&
            (Jefe == null || Jefe.GetInstanceID() == anterior ||
             !(bool)typeof(DepuracionDiddyEditor).GetProperty("Lista", Privado).GetValue(Jefe.GetComponent<DepuracionDiddyEditor>())))
            yield return null;
        Check(Jefe != null && Jefe.GetInstanceID() != anterior, tecla + " recarga limpiamente la escena");
        Check(fase == 3 ? Jefe.Fase3Activa && !Jefe.Fase2Activa : fase == 2 ? Jefe.Fase2Activa && !Jefe.Fase3Activa : !Jefe.Fase2Activa && !Jefe.Fase3Activa,
            tecla + " inicia directamente fase " + fase);
        Check(Object.FindObjectsByType<DiddyGonzalez>(FindObjectsSortMode.None).Length == 1, "Un solo controlador de Diddy");
        var salud = Jefe.GetComponent<Health>();
        Check(salud.VidaActual == salud.VidaMaxima && !salud.EsInvulnerable, "Barra del jefe restaurada y vulnerable");
        Check(!SesionJuego.EnReaparicion && !SesionJuego.EnPausa && Time.timeScale == 1f, "Sin bloqueo de pausa/reaparicion");
        Check(Mateo.GetComponent<PlayerMovement>().enabled && Mateo.GetComponent<Rigidbody2D>().simulated, "Mateo tiene movimiento y fisica");
        Check(Object.FindObjectsByType<CamaraRoboticaDiddy>(FindObjectsSortMode.None).Length == 0 &&
            Object.FindObjectsByType<DadoRobotDiddy>(FindObjectsSortMode.None).Length == 0 &&
            Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length == 0, "Sin peligros heredados");
        if (fase == 3)
        {
            Check(Jefe.ComponentesRobot3.Count == 4 && Jefe.ComponentesRobot3.All(p => !p.Destruido && p.Salud.VidaActual == p.Salud.VidaMaxima), "Cuatro componentes nuevos y sanos");
            Check(Jefe.ComponentesRobot3.Take(3).All(p => !p.Salud.EsInvulnerable) && Jefe.ComponentesRobot3[3].Salud.EsInvulnerable, "Solo cabina protegida");
            Check(Jefe.ComponentesRobot3.Sum(p => p.Salud.VidaActual) == salud.VidaActual && Jefe.EtapaRobot3 == 1, "Vida agregada y etapa inicial restauradas");
            Check(Object.FindObjectsByType<PlatformEffector2D>(FindObjectsSortMode.None).Length == 2, "Plataformas sin duplicados");
            Check((bool)typeof(DiddyGonzalez).GetMethod("DisponibleRobot3", Privado).Invoke(Jefe, new object[] { 0 }) &&
                (bool)typeof(DiddyGonzalez).GetMethod("DisponibleRobot3", Privado).Invoke(Jefe, new object[] { 6 }), "Lanzador y tragamonedas vuelven a habilitar ataques");
            Check(Mateo.transform.position.x > 8f, "Spawn derecho de azotea");
        }
        else Check(Jefe.ComponentesRobot3.Count == 0 && Object.FindObjectsByType<PlatformEffector2D>(FindObjectsSortMode.None).Length == 0,
            "Sin componentes ni plataformas residuales de robot");
    }

    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar(); ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        SceneManager.LoadScene("Level3_Diddy"); yield return null; yield return null;
        var depuracion = Jefe.GetComponent<DepuracionDiddyEditor>();
        Check(depuracion != null && depuracion.isActiveAndEnabled, "Controlador presente desde el inicio sin derrotar al jefe");
        typeof(DepuracionDiddyEditor).GetMethod("Asegurar", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { Jefe });
        Check(Jefe.GetComponents<DepuracionDiddyEditor>().Length == 1, "Registro idempotente sin duplicar controlador");
        depuracion.enabled = false;
        yield return new WaitForSecondsRealtime(.8f);
        Check(depuracion.enabled, "Editor recupera el controlador desactivado");
        yield return Tecla(Key.I);
        int hp = Mateo.VidaActual;
        Mateo.Invulnerable = false; // Simulates dash/respawn releasing their own flag.
        Check(!Mateo.RecibirDanio(1) && Mateo.VidaActual == hp, "I protege incluso si dash libera Invulnerable");
        yield return Cambiar(Key.L, 3);
        Check(Mateo.EsInvulnerable, "Invulnerabilidad de pruebas persiste al cambiar fase");
        Jefe.ComponentesRobot3[0].Salud.RecibirDanio(Jefe.ComponentesRobot3[0].Salud.VidaActual);
        Jefe.ComponentesRobot3[1].Salud.RecibirDanio(Jefe.ComponentesRobot3[1].Salud.VidaActual);
        yield return Cambiar(Key.O, 3);
        yield return new WaitForSeconds(2f);
        Check(Jefe.AtaqueRobot3Actual >= 0, "El robot vuelve a atacar tras F6");
        Limpiar();
        yield return Tecla(Key.I);
        Check(Mateo.RecibirDanio(1), "I desactiva la proteccion de pruebas");
        SesionJuego.VidasExtra = 1;
        yield return Tecla(Key.U);
        Check(Mateo.VidaActual == Mateo.VidaMaxima && SesionJuego.VidasExtra == SesionJuego.VidasIniciales, "U restaura salud y vidas");
        var nivel = Object.FindFirstObjectByType<LevelManager>();
        var texto = (TMP_Text)typeof(LevelManager).GetField("textoVidas", Privado).GetValue(nivel);
        Check(texto.text.Contains(SesionJuego.VidasIniciales.ToString()), "HUD de vidas actualizado");
        yield return Tecla(Key.I);
        yield return Cambiar(Key.J, 1);
        yield return new WaitForSeconds(.2f);
        Check(!Jefe.GetComponent<Health>().EsInvulnerable, "J omite introduccion narrativa");
        yield return Cambiar(Key.O, 1);
        yield return Cambiar(Key.K, 2);
        yield return Cambiar(Key.O, 2);
        yield return Cambiar(Key.L, 3);
        yield return Cambiar(Key.K, 2);
        yield return Cambiar(Key.L, 3);
        // A change is also valid during the normal phase-three narrative transition.
        yield return Cambiar(Key.K, 2);
        Jefe.GetComponent<Health>().RecibirDanio(Jefe.GetComponent<Health>().VidaActual);
        yield return null;
        yield return Cambiar(Key.J, 1);
        Limpiar(); yield return Tecla(Key.I);
        Mateo.RecibirDanio(Mateo.VidaActual);
        yield return Tecla(Key.U); yield return null; yield return null;
        Check(Mateo.VidaActual == Mateo.VidaMaxima && SesionJuego.VidasExtra == SesionJuego.VidasIniciales && !SesionJuego.EnReaparicion,
            "U durante muerte restaura con reinicio limpio");
        yield return Capturar("Diddy-Atajos-Editor", 1280, 720);
    }
}
