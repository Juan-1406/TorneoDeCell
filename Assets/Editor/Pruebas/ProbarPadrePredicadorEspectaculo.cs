using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static partial class ProbarPadrePredicador
{
    public static void Espectaculo()
    {
        PrepararPadrePredicadorJugable.Preparar();
        Ejecutar("Logs/PadrePredicadorEspectaculo", ProbarEspectaculo);
    }

    private static IEnumerator ProbarEspectaculo()
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta"); SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>(); Llamar(padre, "RestaurarProcesion", 600); Detener(padre);
        var vida = padre.GetComponent<Health>();
        var jugador = GameObject.FindGameObjectWithTag("Player"); var salud = jugador.GetComponent<Health>();
        var caja = jugador.GetComponent<Collider2D>(); var rb = jugador.GetComponent<Rigidbody2D>();
        var arte = Resources.Load<RecursosPadrePredicador>("PadrePredicador");
        var visual = Object.FindFirstObjectByType<VisualPredicadorEspectaculo>();
        salud.Invulnerable = true; Colocar(jugador, -8, -4.13f); yield return new WaitForSeconds(1.5f);
        Check(arte.gestos.Length == 4 && arte.gestos.Select(s => s.GetInstanceID()).Distinct().Count() == 4 &&
            arte.avisoAmen != null && arte.avisoCortina != null && arte.avisoEco != null, "Se cargan cuatro gestos distintos y tres señales sonoras existentes");
        var antiguos = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(s => s.name == "Carro sujeto al riel" || s.name == "Caja suspendida animada");
        Check(antiguos.Any() && antiguos.All(s => !s.enabled) && Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)
            .Where(l => l.name == "Riel del cabrestante" || l.name == "Canto metálico del riel").All(l => !l.enabled),
            "El carro, el parlante suspendido y su riel antiguo quedan ocultos exclusivamente en fase 2");

        bool viajeTerminado = false;
        IEnumerator Viaje() { yield return (IEnumerator)Llamar(padre, "ViajarPredicador"); viajeTerminado = true; }
        padre.StartCoroutine(Viaje()); yield return new WaitForSeconds(.25f);
        var rueda = GameObject.Find("Rueda motriz 0").transform;
        Quaternion antesGiro = rueda.rotation; float yJefe = padre.transform.position.y;
        yield return new WaitForSeconds(.13f);
        Check(Quaternion.Angle(antesGiro, rueda.rotation) > 1 && Mathf.Abs(padre.transform.position.y - yJefe) < .001f,
            "Las ruedas giran durante el viaje sin añadir temblores a la hitbox del jefe");
        var pausaRuedas = Object.FindFirstObjectByType<PauseManager>(); pausaRuedas.Pausar(); antesGiro = rueda.rotation;
        yield return new WaitForSecondsRealtime(.15f);
        Check(Quaternion.Angle(antesGiro, rueda.rotation) < .001f, "La pausa congela las ruedas y el movimiento del montaje"); pausaRuedas.Reanudar();
        yield return Esperar(() => viajeTerminado, "La góndola frena antes de la siguiente descarga");
        padre.transform.position = new Vector3(7.2f, 1.38f); yield return null;

        for (int tramo = 0; tramo < 3; tramo++)
        {
            vida.RestaurarVida(tramo == 0 ? 600 : tramo == 1 ? 350 : 150); Poner(padre, "frasesPredicador", 4);
            Check(Leer<int>(padre, "TramoPredicador") == tramo, "La vida activa el tramo de progresión " + tramo);
            if (tramo > 0)
            {
                padre.StartCoroutine((IEnumerator)Llamar(padre, "AnunciarProgresion")); yield return new WaitForSeconds(.15f);
                Check(Leer<int>(padre, "tramoEnCurso") == tramo - 1 && !Notas().Any(), "El tramo nuevo espera su presentación sin introducir disparos sorpresa");
                yield return new WaitForSeconds(1f);
                Check(Leer<int>(padre, "tramoEnCurso") == tramo, "El tramo anunciado se activa antes de la siguiente descarga");
            }
            padre.StartCoroutine((IEnumerator)Llamar(padre, "DescargaPredicador", true, .95f)); yield return new WaitForSeconds(.2f);
            var guia = padre.transform.Find("Ataques de Padre Pasta/Aviso de cortina con abertura");
            var lineas = guia.GetComponentsInChildren<LineRenderer>();
            Vector2 eje = ((Vector2)caja.bounds.center - (Vector2)Leer<Transform>(padre, "bocaMicrofono").position).normalized;
            Vector2 hueco = (Direccion(lineas[1]) + Direccion(lineas[2])).normalized;
            float giro = Vector2.SignedAngle(eje, hueco);
            Check(tramo == 2 ? giro > 7 && giro <= 11.2f : Mathf.Abs(giro - (tramo == 0 ? 0 : 7)) < .2f,
                "El aviso muestra la abertura real del tramo " + tramo);
            Check(Leer<int>(visual, "Familia") == 1 && Leer<bool>(visual, "Avisando") && padre.GetComponent<SpriteRenderer>().sprite == arte.gestos[1],
                "La cortina anuncia con libro alto, compás y abertura visibles");
            yield return Capturar("Cortina-tramo-" + tramo, 1280, 720); Detener(padre); yield return new WaitForSeconds(1f);
        }

        foreach (float extremo in new[] { 9f, -9f })
        {
            Colocar(jugador, extremo, (float)Llamar(padre, "PisoProcesion", extremo) + .02f);
            yield return new WaitForSeconds(.2f); salud.Invulnerable = false; salud.RestaurarVida(salud.VidaMaxima);
            Poner(padre, "frasesPredicador", extremo > 0 ? 4 : 5);
            padre.StartCoroutine((IEnumerator)Llamar(padre, "DescargaPredicador", true, .95f)); yield return new WaitForSeconds(.15f);
            var rayos = padre.transform.Find("Ataques de Padre Pasta/Aviso de cortina con abertura").GetComponentsInChildren<LineRenderer>();
            Vector2 centro = (Direccion(rayos[1]) + Direccion(rayos[2])).normalized;
            Vector2 punto = rayos[1].GetPosition(0);
            float xSeguro = punto.x + centro.x * (caja.bounds.center.y - punto.y) / centro.y;
            Vector2 arena = Leer<Vector2>(padre, "limitesMuelle");
            Check(xSeguro > arena.x + caja.bounds.extents.x && xSeguro < arena.y - caja.bounds.extents.x && Mathf.Abs(xSeguro - rb.position.x) <= 4.51f,
                "La abertura junto al borde " + extremo + " queda dentro de una zona alcanzable");
            float plazo = Time.time + .65f;
            while (Mathf.Abs(rb.position.x - xSeguro) > .1f && Time.time < plazo)
            { MantenerTeclas(rb.position.x < xSeguro ? Key.D : Key.A); yield return null; }
            MantenerTeclas();
            yield return Esperar(() => Notas().Any(), "La cortina del borde dispara después del aviso");
            yield return Esperar(() => !Notas().Any(), "La cortina del borde termina sin balas residuales");
            Check(salud.VidaActual == salud.VidaMaxima, "Mateo vulnerable resuelve la cortina junto al borde " + extremo + " sin parry ni dash");
            salud.Invulnerable = true; Detener(padre); yield return null;
        }
        padre.StartCoroutine((IEnumerator)Llamar(padre, "AmenPredicador")); yield return new WaitForSeconds(.15f);
        Check(Leer<int>(visual, "marcas") == 1, "El amén de combinación anuncia una sola llamada"); Detener(padre); yield return new WaitForSeconds(1f);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "PredicaDoble")); yield return new WaitForSeconds(.15f);
        Check(Leer<int>(visual, "marcas") == 2, "La prédica doble anuncia dos llamadas"); Detener(padre); yield return new WaitForSeconds(1f);

        // El orden del eco cambia, con un aviso nuevo por cada altura.
        vida.RestaurarVida(350); Poner(padre, "frasesPredicador", 4); Poner(padre, "tramoEnCurso", 1);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "EcosEscalera", false));
        yield return new WaitForSeconds(.15f);
        var primera = padre.transform.Find("Ataques de Padre Pasta/Aviso del eco fijado");
        float alta = primera.GetComponentInChildren<LineRenderer>().GetPosition(0).y;
        Check(Leer<int>(visual, "Familia") == 2 && padre.GetComponent<SpriteRenderer>().sprite == arte.gestos[2], "Los ecos usan el gesto de libro y su propia señal de origen");
        yield return Esperar(() => padre.transform.Find("Ataques de Padre Pasta/Aviso del eco fijado") != null &&
            padre.transform.Find("Ataques de Padre Pasta/Aviso del eco fijado") != primera, "El segundo eco tiene un aviso independiente");
        float baja = padre.transform.Find("Ataques de Padre Pasta/Aviso del eco fijado").GetComponentInChildren<LineRenderer>().GetPosition(0).y;
        Check(alta - baja > 1, "El tramo intermedio introduce la respuesta alta seguida de baja");
        Detener(padre); yield return new WaitForSeconds(1f);

        var apoyo = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).OrderBy(p => p.name).ElementAt(1);
        Llamar(apoyo, "Fijar", 2f); int interceptadas = Leer<int>(apoyo, "ProyectilesInterceptados");
        var nota = (Bullet)Llamar(padre, "Lanzar", Leer<Sprite>(padre, "notaCeleste"), (Vector2)Leer<Bounds>(apoyo, "Superficie").center + Vector2.up * .65f, Vector2.down, 4f, 1, 2f);
        nota.GetType().GetProperty("PermiteParry", F).SetValue(nota, false);
        yield return Esperar(() => Leer<int>(apoyo, "ProyectilesInterceptados") > interceptadas, "Una nota que toca el parlante produce la señal de intercepción");
        Check(nota == null || !nota.gameObject.activeSelf, "La plataforma conserva la colisión real del proyectil interceptado");
        yield return Capturar("Intercepcion-visible", 1280, 720); Detener(padre); yield return null;
        foreach (var sprite in new[] { Leer<Sprite>(padre, "notaNaranja"), Leer<Sprite>(padre, "notaRosada") })
        {
            Llamar(apoyo, "Fijar", 1.5f); int antes = Leer<int>(apoyo, "ProyectilesInterceptados");
            var paso = (Bullet)Llamar(padre, "Lanzar", sprite, (Vector2)Leer<Bounds>(apoyo, "Superficie").center + Vector2.up * .65f, Vector2.down, 4f, 1, 2f);
            yield return Esperar(() => paso != null && paso.transform.position.y < Leer<Bounds>(apoyo, "Superficie").min.y - .2f,
                "La nota " + sprite.name + " atraviesa el apoyo sin perder su función");
            Check(Leer<int>(apoyo, "ProyectilesInterceptados") == antes, "La cobertura no confunde notas naranjas o rosadas con celestes");
            Detener(padre); yield return null;
        }

        // Se prueba el beneficio del apoyo con un disparo real, sin aumentar el daño del arma.
        vida.RestaurarVida(600); Colocar(jugador, apoyo.transform.position.x, -4.13f); yield return new WaitForSeconds(.2f);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "RecuperacionConApoyo"));
        yield return null;
        var dorado = Leer<ParlanteFlotante>(padre, "ApoyoOportunidad");
        Check(dorado != null && Leer<bool>(dorado, "VentanaDeAtaque") && Leer<bool>(dorado, "MovimientoFijado"), "El apoyo elegido se señala y mantiene estable durante la oportunidad");
        // Desde aquí sólo entradas reales: la recompensa debe permitir subir desde el muelle.
        yield return Tecla(Key.W); yield return new WaitForSeconds(.18f); yield return Tecla(Key.W);
        yield return Esperar(() => Leer<ParlanteFlotante>(jugador.GetComponent<PlayerMovement>(), "PlataformaActual") == dorado,
            "Mateo llega al apoyo dorado con salto y doble salto, sin teletransporte", 3f);
        yield return Esperar(() => Leer<bool>(padre, "RecuperandoPredicador"), "La recuperación comienza después del viaje al apoyo dorado");
        Check(Leer<float>(padre, "expuestoHasta") - Time.time > 1.4f, "Aterrizar deja disponible el tiempo de ataque completo");
        Check(padre.GetComponent<SpriteRenderer>().color.g > .98f && padre.GetComponent<SpriteRenderer>().color.b > .98f,
            "La exposición conserva el traje claro y la cara legible");
        float diferenciaX = Mathf.Abs(padre.GetComponent<Collider2D>().bounds.center.x - caja.bounds.center.x);
        float diferenciaY = Mathf.Abs(padre.GetComponent<Collider2D>().bounds.center.y - caja.bounds.center.y);
        Check(Mathf.Abs(diferenciaX - diferenciaY) < .5f, "El ángulo real desde el apoyo coincide con el apuntado diagonal de Mateo");
        InputSystem.QueueStateEvent(Mouse.current, new MouseState()); yield return null; yield return null;
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = Camera.main.WorldToScreenPoint(padre.GetComponent<Collider2D>().bounds.center) }.WithButton(MouseButton.Left));
        yield return Esperar(() => vida.VidaActual < 600, "Un disparo normal desde el apoyo alcanza al jefe durante su recuperación", 1.1f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState()); yield return Capturar("Oportunidad-dorada", 1280, 720);
        yield return Esperar(() => !Leer<bool>(padre, "RecuperandoPredicador"), "La ventana termina y permite reanudar el repertorio"); Detener(padre); yield return new WaitForSeconds(.8f);

        // El tiempo extra de parry cubre el viaje desde un extremo de la arena.
        Colocar(jugador, -8.5f, -4.13f); yield return new WaitForSeconds(.2f);
        int version = Leer<int>(padre, "devoluciones"); MantenerTeclas(Key.Q);
        yield return Esperar(() => Leer<bool>(jugador.GetComponent<PlayerParry>(), "EscudoActivo"), "Q activa el escudo para la prueba de exposición a distancia", .5f);
        Llamar(padre, "Lanzar", Leer<Sprite>(padre, "notaRosada"), (Vector2)caja.bounds.center + Vector2.right * .65f, Vector2.left, 6f, 1, 2f);
        yield return Esperar(() => Leer<int>(padre, "devoluciones") > version, "El parry físico activa la exposición ampliada"); MantenerTeclas();
        float restante = Leer<float>(padre, "expuestoHasta") - Time.time;
        Check(restante > 1.8f && Leer<bool>(visual, "MostrandoExposicion"), "La exposición a distancia conserva tiempo útil y un sello visible");
        var pausa = Object.FindFirstObjectByType<PauseManager>(); pausa.Pausar();
        yield return new WaitForSecondsRealtime(.2f);
        Check(Mathf.Abs(Leer<float>(padre, "expuestoHasta") - Time.time - restante) < .03f, "Pausar no consume la recompensa del parry"); pausa.Reanudar();
        yield return Capturar("Parry-a-distancia", 1280, 720); Detener(padre);
        yield return new WaitForSeconds(restante + .1f);

        // La combinación final tiene una salida vulnerable: entrar al hueco y saltar el eco después.
        vida.RestaurarVida(150); salud.Invulnerable = false; salud.RestaurarVida(salud.VidaMaxima);
        Poner(padre, "tramoEnCurso", 2);
        padre.transform.position = new Vector3(7.2f, 1.38f); Colocar(jugador, -8, -4.13f); Poner(padre, "frasesPredicador", 4);
        padre.StartCoroutine((IEnumerator)Llamar(padre, "CombinacionPredicador", false)); yield return new WaitForSeconds(.12f);
        var cortina = padre.transform.Find("Ataques de Padre Pasta/Aviso de cortina con abertura").GetComponentsInChildren<LineRenderer>();
        Vector2 salida = (Direccion(cortina[1]) + Direccion(cortina[2])).normalized;
        Vector2 origen = cortina[1].GetPosition(0);
        float destino = origen.x + salida.x * (caja.bounds.center.y - origen.y) / salida.y;
        float limite = Time.time + .75f;
        while (Mathf.Abs(rb.position.x - destino) > .12f && Time.time < limite)
        { MantenerTeclas(rb.position.x < destino ? Key.D : Key.A); yield return null; }
        MantenerTeclas();
        yield return Esperar(() => Notas().Any(n => n.GetComponent<SpriteRenderer>().sprite == Leer<Sprite>(padre, "notaNaranja")), "La combinación final incorpora el eco después de su aviso");
        var naranja = Notas().First(n => n.GetComponent<SpriteRenderer>().sprite == Leer<Sprite>(padre, "notaNaranja"));
        yield return Esperar(() => naranja != null && Mathf.Abs(naranja.transform.position.x - rb.position.x) < 3.5f, "El eco final llega a distancia de salto");
        yield return Tecla(Key.W); yield return Esperar(() => !Notas().Any(), "La combinación final termina sin proyectiles residuales");
        Check(salud.VidaActual == salud.VidaMaxima, "La cortina desplazada y el eco se resuelven con movimiento y salto, sin parry obligatorio");
        yield return Capturar("Remate-esquivado", 1280, 720); Detener(padre);

        Vector2 Direccion(LineRenderer l) => ((Vector2)(l.GetPosition(1) - l.GetPosition(0))).normalized;
    }
}
