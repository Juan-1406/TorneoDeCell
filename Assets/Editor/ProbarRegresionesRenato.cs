using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarRegresionesRenato
{
    private const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static string salida;
    private static Health Mateo => GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
    private static CinematicaRenato Cine => Object.FindFirstObjectByType<CinematicaRenato>();
    private static float Suelo => GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
    private static float Separacion => Mateo.GetComponent<Collider2D>().bounds.min.y - Suelo;
    private static T Campo<T>(object o, string n) => (T)o.GetType().GetField(n,F).GetValue(o);
    private static bool Transformado(SegundaFaseRenato f) => (bool)f.GetType().GetProperty("CombateTransformado",F).GetValue(f);
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-resultadosRegresiones");
        salida = i >= 0 ? a[i+1] : "Logs/RegresionesRenato";
        Ejecutar(salida, Pruebas);
    }
    private static IEnumerator Hasta(Func<bool> c, string nombre, float limite = 15)
    {
        float fin = Time.realtimeSinceStartup + limite;
        while (!c() && Time.realtimeSinceStartup < fin) yield return null;
        Check(c(),nombre);
    }
    private static void Elevar()
    {
        var rb = Mateo.GetComponent<Rigidbody2D>();
        rb.position += Vector2.up * 2f;
        Mateo.transform.position = rb.position;
        rb.linearVelocity = new Vector2(0,4);
        Physics2D.SyncTransforms();
    }
    private static IEnumerator Cargar(bool entrada, bool enAire = false)
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level1_Renato");
        if (entrada) SesionJuego.GuardarProgresoOleadas("Level1_Renato",3);
        SceneManager.LoadScene("Level1_Renato");
        if (enAire) Elevar();
        yield return null; yield return null;
        Mateo.Invulnerable = true;
        yield return Hasta(() => Cine != null && Cine.EnCurso, "La cinemática comienza en la escena real.");
    }
    private static void Apoyado(string nombre)
    {
        File.AppendAllText(Path.Combine(salida,"apoyo.txt"), nombre + ": separacion=" + Separacion + "\n");
        Check(Mathf.Abs(Separacion) < .065f, nombre + ": collider apoyado en el suelo.");
        Check(!Mateo.GetComponent<Rigidbody2D>().simulated, nombre + ": física suspendida sólo después del aterrizaje.");
        var pose = Mateo.transform.Find("Pose anclada de Mateo");
        Check(pose != null && pose.GetComponent<SpriteRenderer>().enabled, nombre + ": postura de reposo, sin pose aérea congelada.");
    }
    private static IEnumerator Pruebas()
    {
        yield return Cargar(false);
        yield return Hasta(() => Cine.Etapa == CinematicaRenato.Momento.Dialogo, "Mirador y diálogo inicial disponibles.");
        Apoyado("Primera presentación");
        var bal = Cine.GetComponent<BalconRenato>();
        var decorado = Campo<GameObject>(bal,"decorado");
        Check(decorado.activeSelf && decorado.GetComponentsInChildren<MeshRenderer>().Length == 0,
            "El mirador utiliza el muro y la reja originales, sin baranda sintética flotante.");
        var reja = decorado.GetComponentInChildren<SpriteRenderer>();
        var fondo = Object.FindFirstObjectByType<PrimerPlanoArenaRenato>().GetComponent<SpriteRenderer>();
        Check(Mathf.Abs(reja.bounds.size.x-fondo.bounds.size.x)<.01f && reja.sprite.texture == fondo.sprite.texture,
            "Oclusión de ancho continuo con exactamente la textura del escenario.");
        yield return Capturar("Mirador-integrado",1280,720);
        Cine.Omitir();
        yield return Hasta(() => !Cine.EnCurso,"Omitir devuelve el nivel a las oleadas.");
        Check(!decorado.activeSelf && Mateo.GetComponent<Rigidbody2D>().simulated,"Sin estructura residual y física restaurada.");

        yield return Cargar(true,true);
        float gravedad = Mateo.GetComponent<Rigidbody2D>().gravityScale;
        Check(Mateo.GetComponent<Rigidbody2D>().simulated && Separacion>.1f,"El jugador en el aire sigue cayendo con su física normal.");
        yield return Hasta(() => Cine.Etapa == CinematicaRenato.Momento.Grito,"Entrada con aterrizaje llega al grito.");
        float zoomGrito = Camera.main.orthographicSize;
        yield return new WaitForSeconds(.8f);
        Check(Camera.main.orthographicSize < zoomGrito-.1f,"El límite de nitidez conserva un acercamiento real durante el grito.");
        yield return Hasta(() => Cine.Etapa == CinematicaRenato.Momento.Dialogo,"Entrada completa tras aterrizar, con caída y grito.");
        Apoyado("Segunda presentación");
        var vista=Cine.GetComponent<PresentacionRenato>();
        var spriteAntes=Campo<Sprite>(vista,"spriteAntesCinematica");
        var escalaAntes=Campo<Vector3>(vista,"escalaCuerpoCinematica");
        File.WriteAllText(Path.Combine(salida,"nitidez.txt"),
            $"Combate: {spriteAntes.name}, recorte={spriteAntes.rect}, PPU={spriteAntes.pixelsPerUnit}\n" +
            $"Cinemática: {vista.Cuerpo.sprite.name}, recorte={vista.Cuerpo.sprite.rect}, PPU={vista.Cuerpo.sprite.pixelsPerUnit}\n");
        Check(Vector3.Distance(vista.Cuerpo.transform.localScale,escalaAntes)<.001f,
            "Las escalas de los sprites originales permanecen intactas en la cinemática.");
        Check(Camera.main.orthographicSize >= Campo<float>(Cine,"ortografica")*.8f-.01f,
            "El acercamiento limita la ampliación excesiva de las poses de menor resolución.");
        yield return Capturar("Entrada-apoyada",1280,720);
        Cine.Omitir();
        yield return Hasta(() => !Cine.EnCurso && Object.FindFirstObjectByType<DirectorOleadas>().JefeActivo,"Primera fase activa después de omitir.");
        Check(Vector3.Distance(vista.Cuerpo.transform.localScale,escalaAntes)<.001f && Mateo.GetComponent<Rigidbody2D>().gravityScale==gravedad,
            "Escala y gravedad originales restauradas al combatir.");
        yield return Capturar("Combate-sin-reja",1280,720);
        Elevar();
        vista.GetComponent<Health>().RecibirDanio(9999);
        Check(Mateo.GetComponent<Rigidbody2D>().simulated,"La transformación tampoco congela un salto en el aire.");
        yield return Hasta(() => !Mateo.GetComponent<Rigidbody2D>().simulated,"La transformación espera el apoyo antes de suspender la física.");
        yield return null;
        Apoyado("Transformación");
        yield return Capturar("Transformacion-apoyada",1280,720);
        var fase= vista.GetComponent<SegundaFaseRenato>();
        yield return Hasta(() => Transformado(fase),"La segunda fase mantiene su funcionamiento.");
        Check(Mathf.Abs(Separacion)<.065f && Mateo.GetComponent<Rigidbody2D>().simulated,
            "El reinicio de posición de fase dos utiliza el suelo real, sin el spawn aéreo.");
        yield return Capturar("Fase-dos-apoyada",1280,720);

        Elevar(); SesionJuego.VidasExtra=1; Mateo.Invulnerable=false; Mateo.RecibirDanio(9999);
        yield return null; yield return null;
        var derrota=Mateo.GetComponent<DerrotaMateoRenato>();
        Check(derrota.Reproduciendo,"La animación original de derrota se conserva.");
        var dibujo=Campo<SpriteRenderer>(derrota,"dibujo");
        Check(Mathf.Abs(dibujo.bounds.min.y-Suelo)<.065f,"La derrota aérea apoya el objeto visual en el suelo sin mover hitboxes.");
        foreach (var imagen in Mateo.GetComponentsInChildren<SpriteRenderer>())
            Check(imagen == dibujo || !imagen.enabled || imagen.forceRenderingOff, "No queda una pose anterior flotando durante la derrota.");
        yield return Capturar("Derrota-apoyada",1280,720);

        yield return Cargar(true,true);
        Cine.Omitir();
        yield return Hasta(() => !Cine.EnCurso,"Omitir antes del aterrizaje no bloquea la secuencia.");
        Check(Mateo.GetComponent<Rigidbody2D>().simulated && Mateo.GetComponent<PlayerMovement>().enabled,
            "Omitir en el aire restaura física y controles.");
        yield return Hasta(() => Mathf.Abs(Separacion)<.065f,"El jugador aterriza normalmente después de omitir.");
        yield return Cargar(false);
        yield return Hasta(() => Cine.Etapa==CinematicaRenato.Momento.Dialogo,"Reiniciar reconstruye la primera cinemática y el mirador.");
        Apoyado("Reinicio");
        Cine.Omitir();
    }
}
