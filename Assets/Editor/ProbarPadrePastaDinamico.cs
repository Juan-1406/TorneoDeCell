using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

// Recorrido adicional de la suite de primera fase. Usa física y entradas reales de Unity.
public static class ProbarPadrePastaDinamico
{
    public static void Rutas() => Ejecutar("Logs/PadrePastaRutas", PrepararRutas);
    private static IEnumerator PrepararRutas()
    {
        SesionJuego.Reiniciar();
        PermitirReintento("Level2_PadrePasta");
        UnityEngine.SceneManagement.SceneManager.LoadScene("Level2_PadrePasta");
        yield return null;
        yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        var jugador = GameObject.FindGameObjectWithTag("Player");
        jugador.GetComponent<Health>().Invulnerable = true;
        Detener(padre);
        yield return new WaitForSeconds(8.2f);
        yield return ComprobarCruces(padre, jugador);
    }
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static T Leer<T>(object o, string n) => (T)(o.GetType().GetProperty(n, Flags)?.GetValue(o)
        ?? o.GetType().GetField(n, Flags).GetValue(o));
    private static void Poner(object o, string n, object v) => o.GetType().GetField(n, Flags).SetValue(o, v);
    private static object Invocar(object o, string n, params object[] a) => o.GetType().GetMethod(n, Flags).Invoke(o, a);
    private static Coroutine Ataque(PadrePasta p, string n, params object[] a) => p.StartCoroutine((IEnumerator)Invocar(p, n, a));
    private static Bullet[] Notas() => Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None);
    private static bool EnSuelo(PlayerMovement m) => Leer<bool>(m, "EnSueloVisual");
    private static bool Expuesto(PadrePasta p) => Leer<bool>(p, "Expuesto");
    private static void Detener(PadrePasta p)
    {
        p.StopAllCoroutines();
        Invocar(p, "LimpiarAtaques");
        Poner(p, "expuestoHasta", -1f);
        MantenerTeclas();
    }
    private static IEnumerator Esperar(Func<bool> condicion, string mensaje, float segundos = 6f)
    {
        float limite = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        if (!condicion())
        {
            var jugador = GameObject.FindGameObjectWithTag("Player");
            Debug.Log("Ruta fallida: " + mensaje + "; posición=" + jugador.transform.position +
                "; pies=" + jugador.GetComponent<Collider2D>().bounds.min.y + "; vida=" + jugador.GetComponent<Health>().VidaActual);
            yield return Capturar("Ruta-fallida", 1280, 720);
        }
        Check(condicion(), mensaje);
    }
    private static void Colocar(GameObject jugador, float x, float pies)
    {
        var rb = jugador.GetComponent<Rigidbody2D>();
        var caja = jugador.GetComponent<Collider2D>();
        float desplazamiento = caja.bounds.min.y - rb.position.y;
        rb.position = new Vector2(x, pies - desplazamiento);
        rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }

    private static IEnumerator BajarAlMuelle(GameObject jugador, Action observar = null)
    {
        var movimiento = jugador.GetComponent<PlayerMovement>();
        var caja = jugador.GetComponent<Collider2D>();
        MantenerTeclas(Key.A);
        float limite = Time.time + 2.5f;
        while (!(EnSuelo(movimiento) && caja.bounds.min.y < -4f) && Time.time < limite)
        {
            observar?.Invoke();
            yield return new WaitForFixedUpdate();
        }
        observar?.Invoke();
        MantenerTeclas(Key.S);
        yield return null;
        Check(EnSuelo(movimiento) && caja.bounds.min.y < -4f, "Mateo abandona los apoyos y alcanza el muelle antes de agacharse");
    }

    public static IEnumerator Comprobar(PadrePasta padre, GameObject jugador)
    {
        var plataformas = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p => p.name).ToArray();
        var movil = plataformas[1];
        var salud = jugador.GetComponent<Health>();
        var rb = jugador.GetComponent<Rigidbody2D>();
        var caja = jugador.GetComponent<Collider2D>();
        var movimiento = jugador.GetComponent<PlayerMovement>();
        var vidaJefe = padre.GetComponent<Health>();
        Detener(padre);
        salud.Invulnerable = true;
        Check(Leer<object>(plataformas[0], "Rol").ToString() == "Ascensor" &&
            Leer<object>(movil, "Rol").ToString() == "Movil" &&
            Leer<object>(plataformas[2], "Rol").ToString() == "Sobrecarga", "Los tres parlantes tienen funciones distintas");

        Colocar(jugador, movil.transform.position.x, movil.GetComponent<Collider2D>().bounds.max.y + .03f);
        yield return new WaitForSeconds(.18f);
        Check(EnSuelo(movimiento), "La plataforma móvil admite aterrizaje real");
        float relativo = rb.position.x - movil.transform.position.x;
        float maxError = 0f, minX = movil.transform.position.x, maxX = minX;
        bool apoyoContinuo = true;
        float minAscensor = plataformas[0].transform.position.y, maxAscensor = minAscensor;
        for (float t = 0f; t < 5f; t += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            maxError = Mathf.Max(maxError, Mathf.Abs(rb.position.x - movil.transform.position.x - relativo));
            minX = Mathf.Min(minX, movil.transform.position.x); maxX = Mathf.Max(maxX, movil.transform.position.x);
            minAscensor = Mathf.Min(minAscensor, plataformas[0].transform.position.y);
            maxAscensor = Mathf.Max(maxAscensor, plataformas[0].transform.position.y);
            apoyoContinuo &= EnSuelo(movimiento) && Mathf.Abs(caja.bounds.min.y - movil.GetComponent<Collider2D>().bounds.max.y) < .07f;
        }
        Check(apoyoContinuo, "El pasajero mantiene apoyo durante todo el desplazamiento");
        Check(maxX - minX > .6f && maxError < .08f, "Mateo viaja con el parlante sin deriva horizontal, incluidos los cambios de sentido");
        Check(maxAscensor - minAscensor > .55f, "El ascensor recorre su ruta incluso mientras Mateo ocupa otro parlante");
        float antesCaminar = rb.position.x - movil.transform.position.x;
        MantenerTeclas(Key.D);
        yield return new WaitForSeconds(.08f);
        MantenerTeclas();
        yield return new WaitForSeconds(.04f);
        Check(rb.position.x - movil.transform.position.x > antesCaminar + .25f, "Caminar sobre el parlante suma el movimiento del jugador al transporte");
        Colocar(jugador, movil.transform.position.x, movil.GetComponent<Collider2D>().bounds.max.y + .02f);
        yield return new WaitForSeconds(.12f);
        yield return Tecla(Key.W);
        yield return new WaitForSeconds(.12f);
        Check(caja.bounds.min.y > movil.GetComponent<Collider2D>().bounds.max.y + .4f && !EnSuelo(movimiento), "El salto abandona limpiamente el apoyo móvil");
        yield return Tecla(Key.W);
        Check(Leer<int>(movimiento, "saltosAereosRestantes") == 0, "El transporte conserva el doble salto y no concede saltos infinitos");
        var pausa = Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();
        Vector3 detenida = movil.transform.position;
        yield return new WaitForSecondsRealtime(.15f);
        Check(movil.transform.position == detenida, "La pausa congela el parlante móvil");
        pausa.Reanudar();
        yield return new WaitForSeconds(.8f);

        // Dos avisos dirigidos independientes; el segundo se fija antes de volver a mover a Mateo.
        Colocar(jugador, -7.5f, -4.15f + .02f);
        yield return new WaitForSeconds(.12f);
        Poner(padre, "rafagas", 1);
        Ataque(padre, "RafagaMicrofono", false);
        yield return null;
        var aviso = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono");
        var centro = aviso.GetComponentsInChildren<LineRenderer>().Single(l => l.name == "Trayectoria parry");
        Vector2 primera = ((Vector2)(centro.GetPosition(1) - centro.GetPosition(0))).normalized;
        yield return Esperar(() => Notas().Length >= 3, "Sale el primer abanico");
        int[] primeras = Notas().Select(n => n.GetInstanceID()).ToArray();
        Colocar(jugador, plataformas[2].transform.position.x, plataformas[2].GetComponent<Collider2D>().bounds.max.y + .02f);
        yield return Esperar(() => {
                var siguienteAviso = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono");
                return siguienteAviso != null && siguienteAviso.gameObject.activeSelf;
            },
            "El segundo abanico presenta un aviso independiente");
        aviso = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono");
        centro = aviso.GetComponentsInChildren<LineRenderer>().Single(l => l.name == "Trayectoria parry");
        Vector2 segunda = ((Vector2)(centro.GetPosition(1) - centro.GetPosition(0))).normalized;
        Vector2 origen = centro.GetPosition(0);
        Vector2 esperado = ((Vector2)caja.bounds.center - origen).normalized;
        Check(Vector2.Dot(primera, segunda) < .9999f && Vector2.Dot(esperado, segunda) > .9999f,
            "El segundo abanico recalcula la nueva posición elevada: " + primera + " -> " + segunda);
        Colocar(jugador, -8f, -4.13f);
        yield return Capturar("Segundo-abanico-dirigido", 1280, 720);
        yield return Esperar(() => Notas().Any(n => !primeras.Contains(n.GetInstanceID())), "Sale el segundo abanico");
        var rosa = Notas().Single(n => !primeras.Contains(n.GetInstanceID()) && n.EsReflejable);
        Vector2 delta = (Vector2)rosa.transform.position - origen;
        Check(Vector2.Dot(rosa.GetComponent<Rigidbody2D>().linearVelocity.normalized, segunda) > .9999f &&
            Mathf.Abs(delta.x * segunda.y - delta.y * segunda.x) < .04f, "La segunda nota rosada respeta el aviso y no persigue al jugador");
        Detener(padre);
        yield return null;

        // Reducción visible y recompensa del parry mediante contacto físico, no una llamada remota.
        vidaJefe.RestaurarVida(vidaJefe.VidaMaxima);
        for (int i = 0; i < 4; i++) Invocar(padre, "RecibirDisparo", 10);
        yield return null;
        Check(Leer<bool>(padre, "Protegido") && Leer<SpriteRenderer>(padre, "escudoVisual").enabled, "La reducción de daño tiene un escudo visible");
        Colocar(jugador, -7.5f, -4.13f);
        yield return new WaitForSeconds(.12f);
        Poner(padre, "rafagas", 1);
        Ataque(padre, "RafagaMicrofono", false);
        yield return Esperar(() => Notas().Any(n => n.EsReflejable), "Se ofrece una nota rosada para el parry físico");
        rosa = Notas().Single(n => n.EsReflejable);
        yield return Esperar(() => rosa != null && rosa.transform.position.x - caja.bounds.max.x < 1.05f, "La nota llega a distancia de parry");
        MantenerTeclas(Key.Q);
        yield return Esperar(() => Expuesto(padre), "El contacto con Q devuelve la nota y expone al jefe");
        MantenerTeclas();
        yield return null;
        Check(!Leer<bool>(padre, "Protegido") && !Leer<SpriteRenderer>(padre, "escudoVisual").enabled, "El parry elimina la protección y su señal visual");
        int hp = vidaJefe.VidaActual;
        Invocar(padre, "RecibirDisparo", 10);
        Check(vidaJefe.VidaActual == hp - 10, "La exposición deja pasar el daño completo de los disparos");
        yield return new WaitForSeconds(.7f);
        Check(padre.transform.Find("Ataques de Padre Pasta/Trayectoria del micrófono") == null, "El parry físico cancela el llamado pendiente");
        Detener(padre);
        yield return null;

        // Las caídas usan exactamente la superficie ocupada y fijan el móvil antes de avisar.
        foreach (var p in plataformas)
        {
            Colocar(jugador, p.transform.position.x, p.GetComponent<Collider2D>().bounds.max.y + .02f);
            yield return new WaitForSeconds(.15f);
            Check(ReferenceEquals(Invocar(padre, "ApoyoJugador"), p), "Se reconoce el apoyo ocupado: " + p.name);
            float piso = p.GetComponent<Collider2D>().bounds.max.y;
            Ataque(padre, "CaidaParlante");
            yield return null;
            var trayectorias = padre.transform.Find("Ataques de Padre Pasta/Trayectorias del aterrizaje").GetComponentsInChildren<LineRenderer>();
            Check(trayectorias.Length == 2 && trayectorias.All(l => Mathf.Abs(l.GetPosition(0).y - piso - .65f) < .01f), "La caída anuncia las ondas elevadas desde el apoyo");
            Vector3 posicionFijada = p.transform.position;
            Colocar(jugador, p.transform.position.x - 2.7f, -4.13f);
            yield return new WaitForSeconds(.3f);
            Check(p.transform.position == posicionFijada, "El apoyo marcado no se mueve durante el aviso");
            if (p == movil) yield return Capturar("Caida-sobre-plataforma", 1280, 720);
            yield return Esperar(() => Notas().Length >= 2, "La caída genera las ondas anunciadas");
            Check(Notas().All(n => !n.EsReflejable && Mathf.Abs(n.transform.position.y - piso - .65f) < .03f), "Las ondas conservan altura y condición de esquiva");
            Detener(padre);
            yield return null;
        }
        Colocar(jugador, -8.4f, -4.13f);
        yield return new WaitForSeconds(.15f);
        Ataque(padre, "CaidaParlante");
        yield return null;
        Check(padre.transform.Find("Ataques de Padre Pasta/Trayectorias del aterrizaje").GetComponentsInChildren<LineRenderer>()
            .All(l => Mathf.Abs(l.GetPosition(0).y + 3.85f) < .01f), "La caída al muelle conserva sus ondas a ras del suelo");
        Detener(padre);
        yield return null;

        Colocar(jugador, movil.transform.position.x, movil.GetComponent<Collider2D>().bounds.max.y + .02f);
        yield return new WaitForSeconds(.15f);
        float alturaCarril = movil.GetComponent<Collider2D>().bounds.max.y + Leer<float>(movimiento, "AlturaVulnerableDePie") * .5f;
        Ataque(padre, "NotaEnPlataforma");
        yield return null;
        var carril = padre.transform.Find("Ataques de Padre Pasta/Trayectoria del borde").GetComponentInChildren<LineRenderer>();
        Check(Mathf.Abs(carril.GetPosition(0).y - alturaCarril) < .01f, "La nota naranja anuncia la altura del apoyo ocupado");
        Colocar(jugador, -8.4f, -4.13f);
        yield return Esperar(() => Notas().Length > 0, "Se dispara la nota a altura de plataforma");
        Check(Notas().All(n => Mathf.Abs(n.transform.position.y - alturaCarril) < .02f && !n.EsReflejable), "La nota mantiene la altura fijada aunque Mateo baje al suelo");
        Detener(padre);
        yield return null;

        // Sobrecarga: aviso y pausa, seguida de una salida física sin invulnerabilidad.
        var sobrecarga = plataformas[2];
        Colocar(jugador, sobrecarga.transform.position.x, sobrecarga.GetComponent<Collider2D>().bounds.max.y + .02f);
        salud.RestaurarVida(salud.VidaMaxima);
        yield return new WaitForSeconds(.15f);
        Ataque(padre, "Sobrecargar");
        yield return new WaitForSeconds(.4f);
        Check(Leer<bool>(sobrecarga, "AvisandoSobrecarga") && !Notas().Any(), "Solo el tercer parlante avisa antes de emitir la sobrecarga");
        Check(!Leer<bool>(plataformas[0], "AvisandoSobrecarga") && !Leer<bool>(movil, "AvisandoSobrecarga"), "La sobrecarga deja los otros apoyos disponibles");
        pausa.Pausar();
        Color colorPausa = sobrecarga.GetComponent<SpriteRenderer>().color;
        yield return new WaitForSecondsRealtime(.15f);
        Check(sobrecarga.GetComponent<SpriteRenderer>().color == colorPausa && !Notas().Any(), "La pausa congela también el aviso y el disparo de sobrecarga");
        pausa.Reanudar();
        yield return Capturar("Sobrecarga-anunciada", 1280, 720);
        int maxOndas = 0;
        bool ondasNoReflejables = true;
        Action observarOndas = () => { var activas = Notas(); maxOndas = Mathf.Max(maxOndas, activas.Length);
            ondasNoReflejables &= activas.All(n => !n.EsReflejable); };
        yield return BajarAlMuelle(jugador, observarOndas);
        float limiteOndas = Time.time + 2f;
        while (maxOndas < 2 && Time.time < limiteOndas) { observarOndas(); yield return null; }
        Check(maxOndas == 2, "La sobrecarga emite dos ondas naranjas, incluidas las que salen pronto por el borde");
        Check(ondasNoReflejables, "Las ondas de sobrecarga exigen esquiva");
        yield return new WaitForSeconds(1.6f);
        Check(salud.VidaActual == salud.VidaMaxima, "Bajar y agacharse durante el aviso evita la sobrecarga sin dash ni parry");
        Detener(padre);
        yield return null;

        // Salida a ras del muelle aunque los otros apoyos estén a menor altura.
        foreach (int indice in new[] { 0, 1, 2 })
        {
            var origenCaida = plataformas[indice];
            salud.RestaurarVida(salud.VidaMaxima);
            Colocar(jugador, origenCaida.transform.position.x, origenCaida.GetComponent<Collider2D>().bounds.max.y + .02f);
            yield return new WaitForSeconds(.15f);
            Ataque(padre, "CaidaParlante");
            yield return BajarAlMuelle(jugador);
            yield return Esperar(() => Notas().Any(), "La caída emite sus ondas tras el aviso");
            yield return Esperar(() => !Notas().Any(), "Las ondas elevadas pasan sobre Mateo agachado en el muelle");
            Check(salud.VidaActual == salud.VidaMaxima, "La caída sobre " + origenCaida.name + " tiene salida sin daño ni parry");
            Detener(padre);
            yield return null;
        }

        yield return ComprobarCruces(padre, jugador);

        // La respuesta a permanecer en cada apoyo no depende de acertar una tirada aleatoria.
        Poner(padre, "introduccion", 7);
        Poner(padre, "contrapuntos", 1);
        var edades = Leer<int[]>(padre, "antiguedad");
        foreach (var p in plataformas)
        {
            Colocar(jugador, p.transform.position.x, p.GetComponent<Collider2D>().bounds.max.y + .02f);
            yield return new WaitForSeconds(.15f);
            Poner(padre, "permanenciaAltura", 5f);
            Poner(padre, "estabaElevado", true);
            edades[4] = 4;
            Check(Invocar(padre, "ElegirPatron").ToString() == "Plataforma", "Permanecer en " + p.name + " provoca una respuesta a su altura");
        }
        Detener(padre);
        yield return null;
        salud.Invulnerable = true;
        vidaJefe.RestaurarVida(vidaJefe.VidaMaxima / 2);
        Colocar(jugador, -7.5f, -4.13f);
        Poner(padre, "introduccion", 0);
        Poner(padre, "contrapuntos", 0);
        Poner(padre, "cruces", 0);
        Poner(padre, "permanenciaAltura", 0f);
        Poner(padre, "ultimoPatron", Enum.ToObject(typeof(PadrePasta).GetNestedType("Patron", BindingFlags.NonPublic), -1));
        Poner(padre, "<AtaquesCompletados>k__BackingField", 0);
        UnityEngine.Random.State estadoAleatorio = UnityEngine.Random.state;
        UnityEngine.Random.InitState(83);
        float escalaPrevia = Time.timeScale;
        Time.timeScale = 3f;
        Ataque(padre, "Combate");
        var vistos = new System.Collections.Generic.List<string>();
        int completados = -1;
        bool limiteAmenazas = true;
        float limiteCombate = Time.realtimeSinceStartup + 45f;
        while (Leer<int>(padre, "AtaquesCompletados") < 20 && Time.realtimeSinceStartup < limiteCombate)
        {
            int actual = Leer<int>(padre, "AtaquesCompletados");
            if (actual != completados && Leer<int>(padre, "AmenazasSimultaneas") > 0)
            {
                completados = actual;
                string patron = Leer<object>(padre, "PatronActual").ToString();
                if (vistos.Count >= 7) Check(patron != vistos.Last(), "La selección evita repetir inmediatamente el patrón anterior");
                if (patron == "Cruce") Check(vistos.Count >= 7 && !vistos.Skip(Mathf.Max(0, vistos.Count - 2)).Contains("Cruce"), "El cruce espera el aprendizaje y dos patrones de recuperación");
                vistos.Add(patron);
            }
            limiteAmenazas &= Leer<int>(padre, "AmenazasSimultaneas") <= 2;
            yield return null;
        }
        Time.timeScale = escalaPrevia;
        UnityEngine.Random.state = estadoAleatorio;
        Check(limiteAmenazas, "El director no acumula más de dos amenazas durante la partida");
        Check(vistos.Count >= 20 && vistos.Take(7).SequenceEqual(new[] { "Rafaga", "Baja", "Abanico", "Alta", "Caida", "Plataforma", "Sobrecarga" }),
            "La partida presenta los siete patrones individuales antes de combinarlos, incluso con poca vida");
        Check(vistos.Contains("Cruce") && Leer<int>(padre, "MaximoAmenazas") == 2, "El combate completo introduce cruces al bajar la vida");
        Check(vistos.Contains("Contrapunto"), "El repertorio incorpora la síncopa después del aprendizaje");
        Detener(padre);
        yield return null;
        vidaJefe.RestaurarVida(vidaJefe.VidaMaxima);
        salud.RestaurarVida(salud.VidaMaxima);
        Colocar(jugador, -7.5f, -4.13f);
    }

    private static IEnumerator ComprobarCruces(PadrePasta padre, GameObject jugador)
    {
        var salud = jugador.GetComponent<Health>();
        var rb = jugador.GetComponent<Rigidbody2D>();
        var caja = jugador.GetComponent<Collider2D>();
        var movimiento = jugador.GetComponent<PlayerMovement>();
        // Rutas reales desde ambos extremos y el centro. Sin parry, dash ni asistencia.
        foreach (float x in new[] { -9f, -5f, -2f, 3.8f })
        {
            salud.RestaurarVida(salud.VidaMaxima);
            Colocar(jugador, x, -4.13f);
            yield return new WaitForSeconds(.15f);
            Ataque(padre, "Cruce");
            yield return null;
            Vector2 refugio = Leer<Vector2>(padre, "RefugioCruce");
            bool dobleSalto = refugio.y + 4.15f > 1.5f;
            float inicio = Time.time;
            Key haciaApoyo = rb.position.x < refugio.x ? Key.D : Key.A;
            MantenerTeclas(haciaApoyo);
            // Saltar durante la aproximación evita chocar de costado con un apoyo bajo.
            while (Mathf.Abs(rb.position.x - refugio.x) > 2.2f && Time.time - inicio < .8f) yield return new WaitForFixedUpdate();
            MantenerTeclas(haciaApoyo, Key.W);
            yield return null;
            yield return null;
            MantenerTeclas(haciaApoyo);
            if (dobleSalto)
            {
                yield return new WaitForSeconds(.18f);
                MantenerTeclas(haciaApoyo, Key.W);
                yield return null; yield return null;
                MantenerTeclas(haciaApoyo);
            }
            while (Mathf.Abs(rb.position.x - refugio.x) > .16f && Time.time - inicio < 1f) yield return new WaitForFixedUpdate();
            MantenerTeclas();
            yield return Esperar(() => EnSuelo(movimiento) && Mathf.Abs(caja.bounds.min.y - refugio.y) < .08f,
                "El refugio anunciado se alcanza con movimiento y salto desde x=" + x);
            Check(Time.time - inicio < 1.4f, "Se alcanza el refugio antes de la descarga doble");
            yield return Esperar(() => Notas().Length >= 3, "El cruce ejecuta sus dos amenazas anunciadas");
            if (x == -2f) yield return Capturar("Cruce-ruta-sin-parry", 1280, 720);
            yield return Esperar(() => !Notas().Any(), "Las amenazas del cruce terminan antes del próximo patrón");
            Check(salud.VidaActual == salud.VidaMaxima, "El cruce es evitable sin recibir daño, sin dash y sin parry desde x=" + x);
            Detener(padre);
            yield return null;
        }
    }
}
