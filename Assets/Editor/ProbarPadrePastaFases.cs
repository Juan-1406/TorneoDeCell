using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;

public static class ProbarPadrePastaFases
{
    private static readonly BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run() => Ejecutar("Logs/PadrePastaFases", Partida);

    private static IEnumerator Partida()
    {
        SesionJuego.Reiniciar();
        PermitirReintento("Level2_PadrePasta");
        SceneManager.LoadScene("Level2_PadrePasta");
        yield return null;
        yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        // Prueba de regresión del prototipo conservado. El prefab de producción lo desactiva.
        typeof(PadrePasta).GetField("habilitarContratiempo", Privado).SetValue(padre, true);
        typeof(PadrePasta).GetField("factorIntervalos", Privado).SetValue(padre, 1f);
        typeof(PadrePasta).GetField("repeticionesAbanico", Privado).SetValue(padre, 1);
        var jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jugador.Invulnerable = true;
        var vida = padre.GetComponent<Health>();
        Check(!padre.SegundaFaseActiva && !padre.EnTransicion, "Comienza en primera fase");
        Detener(padre);
        typeof(PadrePasta).GetField("rafagas", Privado).SetValue(padre, 1);
        yield return ComprobarDisparo(padre, jugador, 3, 10f, "Primera-fase");

        // El umbral interrumpe y retira incluso una advertencia pendiente.
        Detener(padre);
        padre.StartCoroutine("RafagaMicrofono", false);
        yield return null;
        vida.RestaurarVida(vida.VidaMaxima / 2 + 1);
        yield return null;
        Check(!padre.SegundaFaseActiva, "Un punto sobre el umbral conserva la primera fase");
        vida.RestaurarVida(vida.VidaMaxima / 2);
        yield return null;
        yield return null;
        Check(padre.EnTransicion && padre.SegundaFaseActiva &&
            padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono") == null,
            "El 50% activa una sola transición y elimina los ataques pendientes");
        var pausa = Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        yield return new WaitForSecondsRealtime(.2f);
        Check(padre.EnTransicion, "La transición respeta la pausa");
        pausa.Reanudar();
        yield return new WaitUntil(() => !padre.EnTransicion);
        Check(padre.GetComponent<SpriteRenderer>().color != Color.white, "La segunda fase conserva un tinte diferente");
        Detener(padre);
        yield return null;
        vida.RestaurarVida(vida.VidaMaxima);
        yield return null;
        vida.RestaurarVida(vida.VidaMaxima / 2);
        yield return null;
        Check(!padre.EnTransicion, "Curar y cruzar el umbral de nuevo no repite la transición");
        Check(Mathf.Approximately((float)typeof(PadrePasta).GetProperty("Intervalo", Privado).GetValue(padre), .16f),
            "La cadencia aumenta 50% al dividir el intervalo por 1.5");
        typeof(PadrePasta).GetField("rafagas", Privado).SetValue(padre, 1);
        yield return ComprobarDisparo(padre, jugador, 5, 12.5f, "Segunda-fase");

        padre.StartCoroutine("RafagaMicrofono", true);
        yield return null;
        Transform avisoDirigido = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono");
        Check(avisoDirigido.GetComponentsInChildren<LineRenderer>().Length == 1,
            "La segunda fase alterna el abanico con una ráfaga dirigida");
        jugador.RestaurarVida(jugador.VidaMaxima);
        yield return new WaitUntil(() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length > 0);
        var primera = Object.FindFirstObjectByType<Bullet>();
        yield return new WaitUntil(() => primera != null && primera.transform.position.x - jugador.transform.position.x < 3.5f);
        jugador.GetComponent<PlayerMovement>().SendMessage("Saltar");
        yield return new WaitForSeconds(.26f);
        jugador.GetComponent<PlayerMovement>().SendMessage("Saltar");
        yield return new WaitForSeconds(1.2f);
        Check(jugador.VidaActual == jugador.VidaMaxima,
            "El doble salto esquiva la ráfaga dirigida sin invulnerabilidad ni parry");
        jugador.Invulnerable = true;

        Detener(padre);
        foreach (Bullet bala in Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None)) Object.Destroy(bala.gameObject);
        yield return null;
        padre.StartCoroutine("NotaDelBorde");
        yield return null;
        var linea = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del borde").GetComponentInChildren<LineRenderer>();
        Vector2 inicio = linea.GetPosition(0);
        Vector2 rumbo = (linea.GetPosition(1) - linea.GetPosition(0)).normalized;
        yield return new WaitUntil(() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length > 0);
        var notaBorde = Object.FindFirstObjectByType<Bullet>();
        Check(Vector2.Dot(notaBorde.GetComponent<Rigidbody2D>().linearVelocity.normalized, rumbo) > .9999f &&
            Mathf.Abs(notaBorde.transform.position.y - inicio.y) < .02f,
            "La nota del borde coincide con su línea horizontal");

        SesionJuego.VidasExtra = 2;
        jugador.RestaurarVida(jugador.VidaMaxima);
        jugador.RecibirDanio(999);
        yield return new WaitUntil(() => jugador == null);
        yield return null;
        padre = Object.FindFirstObjectByType<PadrePasta>();
        jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        typeof(PadrePasta).GetField("habilitarContratiempo", Privado).SetValue(padre, true);
        typeof(PadrePasta).GetMethod("RestaurarFase", Privado).Invoke(padre, null);
        Check(padre.SegundaFaseActiva && !padre.EnTransicion,
            "La vida de reserva conserva la segunda fase sin repetir el enfurecimiento");

        // Finalizar durante un ataque detiene las rutinas y retira indicadores y notas.
        SesionJuego.VidasExtra = 1;
        jugador.RestaurarVida(jugador.VidaMaxima);
        jugador.RecibirDanio(999);
        yield return null;
        Check(!padre.enabled && padre.transform.Find("Ataques de Padre Pasta") == null &&
            Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length == 0,
            "La derrota limpia proyectiles, indicadores y corutinas del jefe");
        yield return new WaitUntil(() => Time.timeScale == 0f);
        var revancha = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Single(b => b.GetComponentInChildren<TMP_Text>()?.text == "Revancha");
        revancha.onClick.Invoke();
        yield return null;
        yield return null;
        padre = Object.FindFirstObjectByType<PadrePasta>();
        Check(!padre.SegundaFaseActiva && !padre.EnTransicion &&
            padre.GetComponent<Health>().VidaActual == padre.GetComponent<Health>().VidaMaxima && Time.timeScale == 1f,
            "Revancha restaura la primera fase y toda la vida del jefe");
    }

    private static void Detener(PadrePasta padre)
    {
        padre.StopAllCoroutines();
        typeof(PadrePasta).GetMethod("LimpiarAtaques", Privado).Invoke(padre, null);
    }

    private static IEnumerator ComprobarDisparo(PadrePasta padre, Health jugador, int rayos, float rapidez, string captura)
    {
        padre.StartCoroutine("RafagaMicrofono", padre.SegundaFaseActiva);
        yield return null;
        Transform aviso = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono");
        var lineas = aviso.GetComponentsInChildren<LineRenderer>();
        Check(lineas.Length == rayos, captura + " anticipa cada rayo del abanico");
        Vector2[] origenes = lineas.Select(l => (Vector2)l.GetPosition(0)).ToArray();
        Vector2[] rumbos = lineas.Select(l => (Vector2)(l.GetPosition(1) - l.GetPosition(0)).normalized).ToArray();
        Check(lineas.Count(l => l.name == "Trayectoria parry") == 1, "El centro rosado anticipa la oportunidad de parry");
        jugador.GetComponent<Rigidbody2D>().position += Vector2.left;
        yield return Capturar(captura, 1280, 720);
        yield return new WaitUntil(() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length >= rayos);
        var balas = Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None);
        Check(aviso == null || !aviso.gameObject.activeSelf, "El indicador desaparece al disparar");
        foreach (Bullet bala in balas)
        {
            Vector2 velocidad = bala.GetComponent<Rigidbody2D>().linearVelocity;
            int i = System.Array.FindIndex(rumbos, r => Vector2.Dot(r, velocidad.normalized) > .9999f);
            Vector2 delta = (Vector2)bala.transform.position - origenes[Mathf.Max(i, 0)];
            Check(i >= 0 && Mathf.Abs(delta.x * rumbos[i].y - delta.y * rumbos[i].x) < .025f &&
                Mathf.Abs(velocidad.magnitude - rapidez) < .02f,
                "El proyectil sigue exactamente la línea fijada aunque Mateo cambie de posición");
            Check(bala.GetComponent<TrailRenderer>() != null, "La nota tiene una estela breve");
        }
        var rosada = balas.Single(b => b.EsReflejable);
        var parry = jugador.GetComponent<PlayerParry>();
        int perfectos = 0;
        System.Action contar = () => perfectos++;
        parry.ParryPerfecto += contar;
        parry.StartCoroutine("Parry");
        Check(parry.IntentarParry(rosada) && perfectos == 1 && !rosada.EsReflejable,
            "La nota rosada permite parry perfecto y se devuelve una sola vez");
        parry.ParryPerfecto -= contar;
        Detener(padre);
        foreach (Bullet bala in balas) Object.Destroy(bala.gameObject);
        yield return null;
    }
}
