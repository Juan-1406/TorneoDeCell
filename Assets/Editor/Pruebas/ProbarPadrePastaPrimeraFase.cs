using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarPadrePastaPrimeraFase
{
    private static readonly BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run() { PrepararPadrePastaVisuales.Preparar(); Ejecutar("Logs/PadrePastaPrimeraFase", Partida); }
    private static void Poner(object objeto, string campo, object valor) => objeto.GetType().GetField(campo, Privado).SetValue(objeto, valor);
    private static void Detener(PadrePasta padre)
    {
        padre.StopAllCoroutines();
        typeof(PadrePasta).GetMethod("LimpiarAtaques", Privado).Invoke(padre, null);
    }
    private static IEnumerator Esperar(Func<bool> condicion, string mensaje)
    {
        float limite = Time.realtimeSinceStartup + 15f;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        Check(condicion(), mensaje);
    }

    private static IEnumerator Partida()
    {
        SesionJuego.Reiniciar();
        PermitirReintento("Level2_PadrePasta");
        SceneManager.LoadScene("Level2_PadrePasta");
        yield return null;
        yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        var vida = padre.GetComponent<Health>();
        var jugador = GameObject.FindGameObjectWithTag("Player");
        var salud = jugador.GetComponent<Health>();
        var cuerpo = jugador.GetComponent<Rigidbody2D>();
        var hitbox = jugador.GetComponent<Collider2D>();
        var movimiento = jugador.GetComponent<PlayerMovement>();
        salud.Invulnerable = true;
        Detener(padre);
        Check(Mathf.Abs((float)typeof(PadrePasta).GetProperty("Intervalo", Privado).GetValue(padre) - .156f) < .0001f,
            "El intervalo efectivo baja exactamente un 35%: 0.24 a 0.156 segundos");
        Check((int)typeof(PadrePasta).GetField("notasPorRafaga", Privado).GetValue(padre) == 5,
            "La ráfaga aumenta de tres a cinco proyectiles");
        foreach (int hp in new[] {vida.VidaMaxima / 2, 1})
        {
            vida.RestaurarVida(hp);
            typeof(PadrePasta).GetMethod("RestaurarFase", Privado).Invoke(padre, null);
            yield return null;
            Check(!padre.SegundaFaseActiva && !padre.EnTransicion, "La vida reducida y su restauración conservan la primera fase: " + hp);
        }
        vida.RestaurarVida(vida.VidaMaxima);

        yield return new WaitForSeconds(8.2f);
        var plataformas = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p => p.name).ToArray();
        Vector2[] posiciones = { new Vector2(-6.15f, -3.05f), new Vector2(-3.25f, -1.9f), new Vector2(.55f, -2.75f) };
        Check(plataformas.Length == 3, "Se recuperan los tres parlantes originales");
        for (int i = 0; i < plataformas.Length; i++)
        {
            var plataforma = plataformas[i];
            var superficie = plataforma.GetComponent<BoxCollider2D>();
            var paso = plataforma.GetComponent<PlatformEffector2D>();
            Check(Mathf.Abs(plataforma.transform.position.y - posiciones[i].y) < .8f &&
                Mathf.Abs(plataforma.transform.position.x - posiciones[i].x) < 1.25f && superficie.enabled &&
                !superficie.isTrigger && superficie.usedByEffector && paso.useOneWay && plataforma.GetComponent<SpriteRenderer>().sprite != null,
                "Plataforma original activa, dentro de su recorrido y con superficie de un sentido: " + plataforma.name);
            float desplazamientoCentro = hitbox.bounds.center.y - cuerpo.position.y;
            cuerpo.position = new Vector2(plataforma.transform.position.x, superficie.bounds.max.y - .45f + hitbox.bounds.extents.y - desplazamientoCentro);
            cuerpo.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Poner(movimiento, "saltosAereosRestantes", 1);
            movimiento.SendMessage("Saltar");
            yield return new WaitForSeconds(.2f);
            Check(hitbox.bounds.min.y > superficie.bounds.max.y, "El salto atraviesa la plataforma desde abajo: " + plataforma.name);
            yield return Esperar(() => (bool)typeof(PlayerMovement).GetProperty("EnSueloVisual", Privado).GetValue(movimiento) && Mathf.Abs(hitbox.bounds.min.y - superficie.bounds.max.y) < .07f,
                "Mateo aterriza y puede permanecer sobre " + plataforma.name);
        }
        yield return Capturar("Plataformas-recuperadas", 1280, 720);

        cuerpo.position = new Vector2(-4.5f, -3.14f);
        yield return new WaitForFixedUpdate();
        Poner(padre, "rafagas", 1);
        padre.StartCoroutine("RafagaMicrofono", false);
        yield return null;
        var aviso = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono");
        var lineas = aviso.GetComponentsInChildren<LineRenderer>();
        Check(lineas.Length == 3 && lineas.Count(l => l.name == "Trayectoria parry") == 1,
            "Cada abanico conserva tres trayectorias y el centro rosado permite parry");
        Vector2 origen = lineas[0].GetPosition(0);
        Vector2[] rumbos = lineas.Select(l => (Vector2)(l.GetPosition(1) - l.GetPosition(0)).normalized).ToArray();
        float alfa = lineas[0].startColor.a;
        yield return new WaitForSeconds(.55f);
        Check(lineas[0].startColor.a > alfa && lineas.All(l => l.GetComponentsInChildren<SpriteRenderer>().Length == 3),
            "El aviso gana intensidad y tiene pulsos que recorren cada trayectoria");
        var pausa = Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        Color detenido = lineas[0].startColor;
        yield return new WaitForSecondsRealtime(.15f);
        Check(lineas[0].startColor == detenido && !Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Any(),
            "La pausa congela carga, indicadores y salida de notas");
        pausa.Reanudar();
        cuerpo.position += Vector2.left;
        yield return Capturar("Abanico-anticipacion", 1280, 720);
        yield return Esperar(() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length >= 3, "Se emiten tres notas simultáneas");
        var notas = Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None);
        Check(aviso == null || !aviso.gameObject.activeSelf, "El aviso se oculta al ejecutar el disparo");
        foreach (Bullet nota in notas)
        {
            Vector2 velocidad = nota.GetComponent<Rigidbody2D>().linearVelocity;
            int rayo = Array.FindIndex(rumbos, r => Vector2.Dot(r, velocidad.normalized) > .9999f);
            Vector2 delta = (Vector2)nota.transform.position - origen;
            Check(rayo >= 0 && Mathf.Abs(delta.x * rumbos[rayo].y - delta.y * rumbos[rayo].x) < .03f &&
                Mathf.Abs(velocidad.magnitude - 10f) < .02f,
                "La nota conserva 10 unidades/s y sigue exactamente su aviso fijado antes de mover a Mateo");
            Check(nota.GetComponent<TrailRenderer>() != null && nota.GetComponents<VisualNotaPadrePasta>().Length == 1,
                "Cada nota tiene una sola presentación y estela luminosa");
        }
        var parry = jugador.GetComponent<PlayerParry>();
        var rosada = notas.Single(n => n.EsReflejable);
        int perfectos = 0;
        Action perfecto = () => perfectos++;
        parry.ParryPerfecto += perfecto;
        parry.StartCoroutine("Parry");
        Check(parry.IntentarParry(rosada) && perfectos == 1 && !rosada.EsReflejable,
            "El centro rosado se devuelve y confirma un solo parry perfecto");
        parry.ParryPerfecto -= perfecto;
        Check(jugador.GetComponent<VisualParryMateo>().Perfecto, "El parry perfecto mantiene la animación especial de Mateo");
        yield return Capturar("Abanico-disparo-parry", 1280, 720);
        Check((bool)typeof(PadrePasta).GetProperty("Expuesto", Privado).GetValue(padre),
            "Devolver la nota interrumpe el micrófono y expone al jefe");
        yield return new WaitForSeconds(.7f);
        Check(padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono") == null,
            "El parry cancela el segundo llamado pendiente");
        Detener(padre);
        yield return null;

        // Ráfaga y recuperación: el patrón puede terminar con notas todavía en vuelo.
        cuerpo.position = new Vector2(-8.5f, -3.14f);
        yield return new WaitForFixedUpdate();
        Poner(padre, "rafagas", 0);
        bool finalizo = false;
        padre.StartCoroutine(Seguir());
        IEnumerator Seguir()
        {
            yield return padre.StartCoroutine("RafagaMicrofono", false);
            finalizo = true;
        }
        int maximo = 0;
        float limite = Time.realtimeSinceStartup + 8f;
        while (!finalizo && Time.realtimeSinceStartup < limite)
        {
            maximo = Mathf.Max(maximo, Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length);
            yield return null;
        }
        Check(finalizo && maximo >= 4, "La ráfaga permite varias notas simultáneas sin esperar una a una");
        Check(Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length > 0, "La recuperación termina mientras aún hay notas en vuelo");
        Detener(padre);
        yield return null;
        salud.RestaurarVida(salud.VidaMaxima);
        cuerpo.position = new Vector2(-7.5f, -3.14f);
        yield return new WaitForSeconds(.2f);
        Poner(padre, "rafagas", 0);
        padre.StartCoroutine("RafagaMicrofono", false);
        yield return Esperar(() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length > 0, "Comienza la prueba de esquiva de la ráfaga");
        var frontal = Object.FindFirstObjectByType<Bullet>();
        yield return Esperar(() => frontal != null && frontal.transform.position.x - cuerpo.position.x < 3.5f, "La ráfaga se acerca a distancia de reacción");
        movimiento.SendMessage("Saltar");
        yield return new WaitForSeconds(.42f);
        movimiento.SendMessage("Saltar");
        yield return new WaitForSeconds(1.2f);
        Check(salud.VidaActual == salud.VidaMaxima, "El doble salto esquiva las cinco notas sin invulnerabilidad ni parry");
        salud.Invulnerable = true;
        Detener(padre);
        yield return null;
        var visual = Object.FindFirstObjectByType<VisualCombatePadrePasta>();
        var particulas = visual.GetComponentInChildren<ParticleSystem>();
        Check(particulas.main.maxParticles == 128 && visual.GetComponentsInChildren<Collider2D>().Length == 0,
            "Los efectos usan un sistema limitado a 128 partículas y no añaden colisiones");
        var posicionJefe = padre.GetComponent<Collider2D>().bounds;
        typeof(VisualCombatePadrePasta).GetMethod("Disparo", Privado).Invoke(visual,
            new object[] { (Vector2)padre.transform.position, Vector2.left, Color.cyan, true });
        yield return new WaitForSeconds(.05f);
        Check(padre.GetComponent<Collider2D>().bounds == posicionJefe &&
            visual.transform.Find("Pose animada sin colisiones").localPosition.sqrMagnitude > 0f,
            "El retroceso anima la imagen sin mover la hitbox del jefe");

        // Desvanecimiento sin conservar un proyectil activo.
        padre.StartCoroutine("NotaDelBorde");
        yield return null;
        var avisoBorde = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del borde").GetComponentInChildren<LineRenderer>();
        Vector2 origenBorde = avisoBorde.GetPosition(0);
        Vector2 rumboBorde = ((Vector2)avisoBorde.GetPosition(1) - origenBorde).normalized;
        yield return Esperar(() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length > 0, "El borde vuelve a emitir su nota");
        var borde = Object.FindFirstObjectByType<Bullet>();
        Check(!borde.EsReflejable && Vector2.Distance(borde.GetComponent<Rigidbody2D>().linearVelocity, rumboBorde * 12f) < .01f &&
            Mathf.Abs(borde.transform.position.y - origenBorde.y) < .01f,
            "El borde alcanza 12 unidades/s y respeta trayectoria y condición de esquiva");
        yield return null;
        Color estelaBorde = borde.GetComponent<TrailRenderer>().startColor;
        Check(estelaBorde.r > .9f && estelaBorde.b < .3f, "Las notas naranjas conservan una estela ámbar, distinta de las celestes y rosadas");
        Object.Destroy(borde.gameObject);
        yield return null;
        Check(visual.GetComponentsInChildren<SpriteRenderer>().Any(s => s.name == "Destello reutilizable" && s.enabled && s.sprite != FeedbackCombate.Punto),
            "Desaparecer deja un eco del sprite que se desvanece sin collider ni Bullet");
        Detener(padre);

        yield return ProbarPadrePastaDinamico.Comprobar(padre, jugador);

        vida.RestaurarVida(1);
        SesionJuego.VidasExtra = 2;
        salud.RestaurarVida(salud.VidaMaxima);
        salud.RecibirDanio(999);
        var movilFinal = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).Single(p =>
            typeof(ParlanteFlotante).GetProperty("Rol", Privado).GetValue(p).ToString() == "Movil");
        yield return new WaitForFixedUpdate();
        Vector3 posicionFinal = movilFinal.transform.position;
        yield return new WaitForSeconds(.15f);
        Check(movilFinal.transform.position == posicionFinal &&
            Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).All(p =>
                !(bool)typeof(ParlanteFlotante).GetProperty("AvisandoSobrecarga", Privado).GetValue(p)),
            "La derrota detiene el transporte y elimina todos los avisos de sobrecarga");
        yield return Esperar(() => padre == null, "La vida de reserva recarga el nivel");
        yield return null;
        padre = Object.FindFirstObjectByType<PadrePasta>();
        Check(padre.GetComponent<Health>().VidaActual == 1 && !padre.SegundaFaseActiva && !padre.EnTransicion,
            "Una reserva conserva la vida restante y mantiene desactivado el prototipo al 50%");
        SesionJuego.VidasExtra = 1;
        salud = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        salud.RestaurarVida(salud.VidaMaxima);
        salud.RecibirDanio(999);
        yield return null;
        Check(!padre.enabled && padre.transform.Find("Ataques de Padre Pasta") == null &&
            Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Length == 0 &&
            Object.FindObjectsByType<AvisoDisparoPadrePasta>(FindObjectsSortMode.None).Length == 0,
            "La derrota elimina notas, indicadores, pool y corutinas");
        yield return Esperar(() => Time.timeScale == 0f, "Se muestra la pantalla de derrota");
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Single(b => b.GetComponentInChildren<TMP_Text>()?.text == "Revancha").onClick.Invoke();
        yield return null;
        yield return null;
        padre = Object.FindFirstObjectByType<PadrePasta>();
        Check(padre.GetComponent<Health>().VidaActual == padre.GetComponent<Health>().VidaMaxima && !padre.SegundaFaseActiva &&
            Object.FindObjectsByType<VisualCombatePadrePasta>(FindObjectsSortMode.None).Length == 1 && Time.timeScale == 1f,
            "Revancha restaura toda la vida y una sola presentación de primera fase");
        Check(Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).Length == 3,
            "Revancha recupera también las tres plataformas y su entrada");
        Check(SceneManager.GetActiveScene().GetRootGameObjects().All(raiz => raiz.GetComponentsInChildren<Component>(true).All(c => c != null)),
            "La escena no contiene componentes ni scripts faltantes");
        yield return ProbarPadrePastaArte.Recorrido();
    }
}
