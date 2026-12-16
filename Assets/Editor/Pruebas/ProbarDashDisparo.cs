using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarDashDisparo
{
    private static readonly BindingFlags Privado = BindingFlags.NonPublic | BindingFlags.Instance;
    private static GameObject jugador;
    private static PlayerMovement mover;
    private static PlayerShooting tirador;
    private static Rigidbody2D rb;
    private static AnimacionAccionesMateo acciones;
    private static SondaDashDisparo sonda;
    private static readonly List<Registro> disparos = new List<Registro>();
    private sealed class Registro { public Bullet bala; public int id; public Vector3 origen; public Vector2 velocidad, velocidadJugador; public float instante; public bool dash, flip; public string pose; }
    private static T Leer<T>(object objeto, string nombre) => (T)objeto.GetType().GetField(nombre, Privado).GetValue(objeto);
    private static void Poner(object objeto, string nombre, object valor) => objeto.GetType().GetField(nombre, Privado).SetValue(objeto, valor);
    private static bool Dash => (bool)typeof(PlayerMovement).GetProperty("HaciendoDash", Privado).GetValue(mover);
    public static void Run() => Ejecutar("Logs/DashDisparo", Recorrido);
    private static void Teclas(params Key[] teclas) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(teclas));
    private static void Raton(bool fuego = false, bool parry = false, float lado = 1f)
    {
        Vector3 mundo = jugador != null ? jugador.GetComponent<SpriteRenderer>().bounds.center : Vector3.zero;
        var estado = new MouseState { position = Camera.main.WorldToScreenPoint(mundo + Vector3.right * lado * 8f) };
        if (fuego) estado = estado.WithButton(MouseButton.Left);
        if (parry) estado = estado.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(Mouse.current, estado);
    }
    private static IEnumerator Esperar(Func<bool> condicion, string nombre, float segundos = 3f)
    {
        float hasta = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < hasta) yield return null;
        Check(condicion(), nombre);
    }
    private static void Vincular()
    {
        var boss = Object.FindFirstObjectByType<PadrePasta>();
        if (boss != null) { boss.StopAllCoroutines(); boss.enabled = false; }
        var director = Object.FindFirstObjectByType<DirectorOleadas>();
        if (director != null) director.SendMessage("Detener");
        jugador = GameObject.FindGameObjectWithTag("Player");
        mover = jugador.GetComponent<PlayerMovement>(); tirador = jugador.GetComponent<PlayerShooting>();
        rb = jugador.GetComponent<Rigidbody2D>(); acciones = jugador.GetComponent<AnimacionAccionesMateo>();
        sonda = jugador.AddComponent<SondaDashDisparo>();
        var evento = typeof(PlayerShooting).GetEvent("DisparoCreado", Privado);
        evento.GetAddMethod(true).Invoke(tirador, new object[] { (Action<Bullet, Vector3>)Registrar });
        SesionJuego.EnPausa = false; Time.timeScale = 1f;
    }
    private static void Registrar(Bullet bala, Vector3 origen)
    {
        Check(bala.transform.parent == null, "El disparo nace sin padre y con posición propia en el mundo");
        Check(Vector3.Distance(bala.transform.position, origen) < .001f &&
            Vector3.Distance(jugador.transform.Find("Punto de disparo Mateo").position, origen) < .001f,
            "La bala se instancia exactamente en el FirePoint resuelto para ese fotograma");
        if (acciones.Activa)
        {
            var mapa = Resources.Load<PuntosDisparoMateo>("PuntosDisparoMateo");
            Check(mapa.Intentar(acciones.Imagen.sprite, out Vector2 boca), "La pose activa tiene una boca de pistola calibrada");
            if (acciones.Imagen.flipX) boca.x *= -1f;
            Check(Vector3.Distance(acciones.Imagen.transform.TransformPoint(boca), origen) < .001f,
                "El FirePoint coincide con la pistola visible, incluida su orientación");
        }
        disparos.Add(new Registro { bala = bala, id = bala.GetInstanceID(), origen = origen, velocidad = bala.GetComponent<Rigidbody2D>().linearVelocity,
            instante = Time.time, dash = Dash, velocidadJugador = rb.linearVelocity, flip = acciones.Imagen.flipX, pose = acciones.EstadoActual });
    }
    private static IEnumerator Preparar(float lado = 1f, bool suelo = false)
    {
        Teclas(); Raton(false, false, lado);
        yield return new WaitForSeconds(1.2f);
        foreach (var bala in Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None)) Object.Destroy(bala.gameObject);
        disparos.Clear();
        rb.position = new Vector2(0f, suelo ? -3.14f : -.2f); rb.linearVelocity = Vector2.zero;
        rb.gravityScale = suelo ? 3f : 0f;
        Physics2D.SyncTransforms(); Raton(false, false, lado);
        yield return new WaitForSeconds(.1f);
    }
    private static IEnumerator PulsarDash(float lado = 1f, bool mantenerFuego = false)
    {
        Raton(mantenerFuego, false, lado);
        Teclas(lado > 0f ? Key.D : Key.A, Key.Space);
        yield return Esperar(() => Dash, "Espacio activa el dash " + (lado > 0 ? "derecho" : "izquierdo"));
        Teclas();
        yield return new WaitForFixedUpdate();
        yield return null; // Observar la pose después de su primer LateUpdate.
    }
    private static IEnumerator Foto(string nombre)
    {
        bool tomada = false;
        sonda.Observar = () => { sonda.Observar = null; sonda.Foto(nombre); tomada = true; };
        yield return new WaitUntil(() => tomada);
    }
    private static IEnumerator Lineal(Registro disparo, float segundos)
    {
        var cuerpoBala = disparo.bala.GetComponent<Rigidbody2D>();
        Vector2 desde = cuerpoBala.position; float comienzo = Time.fixedTime;
        yield return new WaitForSeconds(segundos);
        Check(disparo.bala != null, "El proyectil sigue vivo durante la observación física");
        Vector2 esperado = desde + disparo.velocidad * (Time.fixedTime - comienzo);
        Check(Vector2.Distance(cuerpoBala.position, esperado) < .035f && cuerpoBala.linearVelocity == disparo.velocidad,
            "La trayectoria y velocidad de la bala permanecen constantes durante el dash (sin adelantos)");
    }
    private static IEnumerator Recorrido()
    {
        // Comprobación sincrónica aislada; siempre restaura las claves, incluso si falla.
        string[] clavesAcceso = { "jefe_derrotado_0", "jefe_derrotado_1" };
        bool[] existian = clavesAcceso.Select(PlayerPrefs.HasKey).ToArray();
        int[] valores = clavesAcceso.Select(c => PlayerPrefs.GetInt(c)).ToArray();
        try
        {
            PlayerPrefs.SetInt(clavesAcceso[0], 0); PlayerPrefs.SetInt(clavesAcceso[1], 0);
            Check(!ProgresoJuego.JefeDerrotado(0) && ProgresoJuego.PuedeJugarNivel(1) && ProgresoJuego.PuedeCargarEscena("Level2_PadrePasta"),
                "Padre Pasta se habilita explícitamente sin una victoria de Renato");
            PlayerPrefs.SetInt(clavesAcceso[1], 1);
            Check(!ProgresoJuego.PuedeJugarNivel(1), "Completar Padre Pasta conserva la regla normal de reiniciar el progreso para repetir");
        }
        finally
        {
            for (int i = 0; i < clavesAcceso.Length; i++)
                if (existian[i]) PlayerPrefs.SetInt(clavesAcceso[i], valores[i]); else PlayerPrefs.DeleteKey(clavesAcceso[i]);
            PlayerPrefs.Save();
        }
        Check(ProgresoJuego.NivelDesbloqueado(1) && ProgresoJuego.PuedeJugarNivel(1),
            "Padre Pasta está disponible directamente, sin configuración de pruebas ni borrado de progreso");
        int[] progreso = Enumerable.Range(0, 4).Select(i => PlayerPrefs.GetInt("jefe_derrotado_" + i, -1)).ToArray();
        int[] records = new[] { PlayerPrefs.GetInt("record_nivel_Level1_Renato", -1), PlayerPrefs.GetInt("record_nivel_Level2_PadrePasta", -1) };
        var entrada = ((LevelSelectUI.NivelEntrada[])typeof(LevelSelectUI).GetField("niveles", Privado)
            .GetValue(Object.FindFirstObjectByType<LevelSelectUI>()))[1];
        Check(entrada.boton.interactable && !entrada.selloCandado.activeSelf, "El selector permite entrar a Padre Pasta y oculta el candado");
        entrada.boton.onClick.Invoke(); yield return null; yield return null;
        Check(SceneManager.GetActiveScene().name == "Level2_PadrePasta", "La tarjeta de Padre Pasta carga el nivel directamente");
        Vincular();
        Check(Leer<float>(mover, "velocidadDash") == 18f && Leer<float>(mover, "duracionDash") == .15f && Leer<float>(mover, "recargaDash") == 1f,
            "La velocidad, duración y recarga originales del dash se conservan");
        var controller = acciones.Imagen.GetComponent<Animator>().runtimeAnimatorController;
        foreach (var clip in controller.animationClips.Where(c => c.name.StartsWith("Dash")))
            Check(AnimationUtility.GetCurveBindings(clip).Length == 0 &&
                AnimationUtility.GetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite")).Select(k => k.value).Distinct().Count() == 6,
                clip.name + " tiene seis fotogramas y no deforma ningún Transform");

        yield return Combinaciones();

        // Revancha real mediante el botón de derrota.
        yield return Preparar(1f, true);
        SesionJuego.VidasExtra = 1; jugador.GetComponent<Health>().RecibirDanio(999);
        yield return Esperar(() => Time.timeScale == 0f, "La derrota abre la pantalla Revancha");
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.GetComponentInChildren<TMP_Text>()?.text == "Revancha").onClick.Invoke();
        yield return null; yield return null; Vincular();
        Check(jugador.GetComponent<Health>().VidaActual == jugador.GetComponent<Health>().VidaMaxima && !Dash &&
            Object.FindObjectsByType<VisualDashMateo>(FindObjectsSortMode.None).Length == 1,
            "Revancha restaura vida y dash y crea un único sistema visual");
        Check(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "Destello de Mateo") == 0,
            "La recarga elimina el destello independiente del intento anterior");
        yield return Combinaciones();
        yield return Preparar(); yield return PulsarDash(); Raton(true);
        yield return Esperar(() => disparos.Count == 1, "Después de Revancha se puede disparar durante el dash"); Raton();
        Check(disparos[0].dash && disparos[0].velocidad.x == 24f && acciones.EstadoActual == "DashFrontal",
            "Tras Revancha se conservan independencia, pose y velocidad del disparo");
        yield return new WaitForSeconds(.2f); Raton(false, true); yield return null; yield return null; Raton();
        Check(acciones.EstadoActual == "ParryIntento", "El parry posterior al dash también funciona tras Revancha");
        Check(SceneManager.GetActiveScene().GetRootGameObjects().All(r => r.GetComponentsInChildren<Component>(true).All(c => c != null)),
            "La escena reiniciada no tiene componentes ni referencias de script faltantes");
        Check(progreso.SequenceEqual(Enumerable.Range(0, 4).Select(i => PlayerPrefs.GetInt("jefe_derrotado_" + i, -1))) &&
            records.SequenceEqual(new[] { PlayerPrefs.GetInt("record_nivel_Level1_Renato", -1), PlayerPrefs.GetInt("record_nivel_Level2_PadrePasta", -1) }),
            "La habilitación de pruebas y Revancha conservan victorias y récords originales");
    }
    private static IEnumerator Combinaciones()
    {
        yield return Preparar(1f, true);
        float desdeSuelo = rb.position.x;
        yield return PulsarDash(); yield return new WaitForSeconds(.2f);
        float recorridoSuelo = rb.position.x - desdeSuelo;
        Check(recorridoSuelo > 2.2f && recorridoSuelo < 3.1f && Mathf.Abs(rb.linearVelocity.x) < .01f,
            "El dash desde el suelo conserva su recorrido libre y no deja velocidad residual: " + recorridoSuelo);
        // Disparo anterior al dash: mide tanto la bala como el destello en coordenadas de mundo.
        yield return Preparar();
        Raton(true); yield return Esperar(() => disparos.Count == 1, "El clic izquierdo real produce el disparo anterior al dash");
        Raton();
        var antes = disparos[0];
        var flash = Leer<SpriteRenderer>(jugador.GetComponent<MateoSpriteAnimator>(), "destello");
        Vector3 posicionFlash = flash.transform.position;
        yield return PulsarDash();
        yield return Lineal(antes, .06f);
        Check(flash.transform.parent == null && Vector3.Distance(flash.transform.position, posicionFlash) < .001f,
            "El destello del disparo anterior queda fijo en el mundo cuando Mateo avanza");
        Check(antes.velocidad.magnitude == 24f && antes.velocidad.magnitude > rb.linearVelocity.magnitude,
            "La bala usa velocidad fija 24 y supera al dash sin heredar su velocidad");
        yield return Foto("01-Dash-y-bala-independiente");
        yield return new WaitForSeconds(.25f);
        Check(!flash.enabled && !Dash && (acciones.EstadoActual == null || !acciones.EstadoActual.StartsWith("Dash")),
            "El destello expira y la animación sale del dash sin quedar bloqueada");

        // Disparo durante el dash, con la postura visible ya aplicada en LateUpdate.
        yield return Preparar(); yield return PulsarDash();
        Raton(true); yield return Esperar(() => disparos.Count == 1, "Se puede disparar durante el dash"); Raton();
        Check(disparos[0].dash && acciones.EstadoActual == "DashFrontal" && acciones.Imagen.sprite.texture.name == "Mateo_Dash2026",
            "El disparo durante el dash usa su nueva pose corporal con pistola");
        Check(acciones.Imagen.transform.localScale == Vector3.one, "El sprite del dash conserva su proporción original");
        var cuadro = acciones.Imagen.sprite;
        yield return new WaitForSeconds(.035f);
        Check(acciones.Imagen.sprite != cuadro, "Cabello, chaqueta y piernas avanzan por fotogramas durante el dash");
        var residuos = jugador.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.StartsWith("Residuo dash") && r.enabled).ToArray();
        Check(residuos.Length >= 2 && residuos.All(r => r.color.a > 0f && r.color.a < .5f), "El dash deja imágenes residuales semitransparentes");
        var residuo = residuos[0];
        var trail = jugador.transform.Find("Estela azul dash").GetComponent<TrailRenderer>();
        Check(trail.emitting && trail.positionCount > 0 && jugador.transform.Find("Fragmentos dash").GetComponent<ParticleSystem>().particleCount > 0,
            "La estela azul y las partículas de inicio acompañan al dash real");
        bool observado = false, fijo = true; int muestras = 0; Vector3 posicionResiduo = Vector3.zero;
        sonda.Observar = () => {
            if (muestras++ == 0) posicionResiduo = residuo.transform.position;
            else { fijo = !residuo.enabled || Vector3.Distance(residuo.transform.position, posicionResiduo) < .001f; observado = true; sonda.Observar = null; }
        };
        yield return new WaitUntil(() => observado);
        Check(fijo, "Los residuos permanecen en el mundo y no son arrastrados por Mateo al renderizar");
        yield return Foto("02-Dash-fotogramas-estela");
        yield return Esperar(() => !Dash, "El dash finaliza en su duración original");
        int cantidad = disparos.Count;
        Raton(true); yield return Esperar(() => disparos.Count == cantidad + 1, "Disparar después del dash conserva el intervalo de disparo"); Raton();
        Check(disparos.Last().instante - disparos[0].instante >= tirador.CadenciaActual - .001f && !disparos.Last().dash,
            "No se duplica un disparo al salir del dash ni se reinicia la cadencia");

        // Fuego sostenido: situar el dash sobre el siguiente plazo normal de disparo.
        yield return Preparar(); Raton(true);
        yield return Esperar(() => disparos.Count == 1, "Mantener clic inicia el fuego continuo");
        yield return new WaitForSeconds(tirador.CadenciaActual - .06f);
        yield return PulsarDash(1f, true);
        yield return new WaitForSeconds(.65f); Raton();
        Check(disparos.Count >= 3 && disparos.Any(d => d.dash), "El fuego mantenido continúa antes, durante y después del dash");
        Check(disparos.Select(d => d.id).Distinct().Count() == disparos.Count &&
            disparos.Zip(disparos.Skip(1), (a, b) => b.instante - a.instante >= tirador.CadenciaActual - .001f).All(v => v),
            "Cada disparo tiene una sola instancia y respeta la cadencia, sin ráfagas artificiales");

        yield return Preparar(-1f); yield return PulsarDash(-1f); Raton(true, false, -1f);
        yield return Esperar(() => disparos.Count == 1, "Disparar durante dash izquierdo sigue permitido"); Raton(false, false, -1f);
        Check(disparos[0].velocidadJugador.x < 0f && disparos[0].velocidad.x == -24f && disparos[0].flip && disparos[0].dash,
            $"Dash y disparo izquierdos reflejan la pose y la dirección correcta: v={disparos[0].velocidadJugador}, bala={disparos[0].velocidad}, flip={disparos[0].flip}, dash={disparos[0].dash}");
        yield return Lineal(disparos[0], .04f); yield return Foto("03-Dash-izquierdo");

        yield return Preparar();
        Teclas(Key.A, Key.Space); Raton();
        yield return Esperar(() => Dash, "El dash permite desplazarse de espaldas al apuntado");
        Teclas(); yield return new WaitForFixedUpdate(); yield return null; Raton(true);
        yield return Esperar(() => disparos.Count == 1, "Se puede disparar de frente mientras el dash retrocede"); Raton();
        Check(disparos[0].velocidadJugador.x < 0f && disparos[0].velocidad.x == 24f && disparos[0].pose == "DashRetroceso" && !disparos[0].flip,
            $"El dash de retroceso conserva el apuntado y utiliza su clip específico: v={disparos[0].velocidadJugador}, bala={disparos[0].velocidad}, pose={disparos[0].pose}, flip={disparos[0].flip}");
        yield return Foto("05-Dash-retroceso");

        // Salto y doble salto con controles reales, luego parry con contacto físico real.
        yield return Preparar(1f, true);
        Teclas(Key.W); yield return null; yield return null; Teclas();
        yield return new WaitForSeconds(.06f);
        Check(rb.linearVelocity.y > 0f, "El salto normal conserva su impulso");
        yield return PulsarDash();
        Check(Dash && !((bool)typeof(PlayerMovement).GetProperty("EnSueloVisual", Privado).GetValue(mover)), "El dash aéreo sigue disponible tras el primer salto");
        yield return new WaitForSeconds(.2f);
        Teclas(Key.W); yield return null; yield return null; Teclas();
        Check(rb.linearVelocity.y > 0f && acciones.EstadoActual == "DobleSalto", "El doble salto responde inmediatamente después del dash aéreo");
        yield return new WaitForSeconds(1.1f);
        yield return Preparar(1f, true);
        Teclas(Key.W); yield return null; yield return null; Teclas(); yield return new WaitForSeconds(.08f);
        Teclas(Key.W); yield return null; yield return null; Teclas();
        Check(acciones.EstadoActual == "DobleSalto", "El segundo salto activa su animación antes del dash");
        yield return PulsarDash();
        Check(acciones.EstadoActual == "DashFrontal", "El dash toma la pose corporal durante el doble salto");
        yield return new WaitForSeconds(.17f);
        rb.gravityScale = 0f; rb.linearVelocity = Vector2.zero;
        Raton(false, true); yield return null; yield return null;
        Check(acciones.EstadoActual == "ParryIntento", "El clic derecho activa parry inmediatamente después del dash");
        var enemigo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jefes/Renato/Proyectiles/Prefabs/BalaEnemigoMenor.prefab");
        var balaParry = Object.Instantiate(enemigo, jugador.GetComponent<Collider2D>().bounds.center + Vector3.right * .65f, Quaternion.identity).GetComponent<Bullet>();
        balaParry.Disparar(Vector2.left); yield return new WaitForSeconds(.055f); Raton();
        Check(balaParry != null && !balaParry.EsReflejable && acciones.EstadoActual == "ParryPerfecto",
            "El contacto físico tras el dash confirma parry perfecto y su animación dorada");
        yield return Foto("04-Parry-despues-del-dash");

        // Barrido con la hitbox real frente a paredes finas de ambos lados.
        foreach (float lado in new[] { 1f, -1f })
        {
            yield return Preparar(lado);
            var pared = new GameObject("Pared fina de prueba");
            int capa = LayerMask.NameToLayer("Ground"); pared.layer = capa < 0 ? 10 : capa;
            pared.transform.position = rb.position + Vector2.right * lado * 1.6f;
            var colPared = pared.AddComponent<BoxCollider2D>(); colPared.size = new Vector2(.05f, 5f);
            Physics2D.SyncTransforms();
            yield return PulsarDash(lado); yield return new WaitForSeconds(.2f);
            var caja = jugador.GetComponent<Collider2D>();
            Check(!caja.Distance(colPared).isOverlapped && (lado > 0f ? caja.bounds.max.x <= colPared.bounds.min.x + .01f : caja.bounds.min.x >= colPared.bounds.max.x - .01f),
                "El dash " + lado + " no atraviesa una pared de solo 0,05 unidades");
            Object.Destroy(pared); yield return null;
        }

        yield return Preparar();
        Bounds limites = GameObject.Find("Ground").GetComponent<Collider2D>().bounds;
        var cuerpo = jugador.GetComponent<Collider2D>();
        rb.position = new Vector2(limites.max.x - cuerpo.bounds.extents.x - .04f, -.2f); Physics2D.SyncTransforms(); Raton();
        yield return PulsarDash(); yield return new WaitForSeconds(.2f);
        Check(cuerpo.bounds.max.x <= limites.max.x + .005f, "El dash respeta el límite derecho del escenario sin paredes añadidas");

        yield return Preparar(-1f);
        rb.position = new Vector2(limites.min.x + cuerpo.bounds.extents.x + .04f, -.2f); Physics2D.SyncTransforms(); Raton(false, false, -1f);
        yield return PulsarDash(-1f); yield return new WaitForSeconds(.2f);
        Check(cuerpo.bounds.min.x >= limites.min.x - .005f, "El dash respeta también el límite izquierdo del escenario");

        yield return Preparar();
        var plataforma = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).Select(p => p.GetComponent<BoxCollider2D>())
            .Where(p => p.enabled).OrderByDescending(p => p.bounds.max.y).First();
        Check(plataforma.usedByEffector && plataforma.GetComponent<PlatformEffector2D>().useOneWay, "La plataforma original conserva su colisión de un sentido");
        float yPlataforma = plataforma.bounds.max.y + cuerpo.bounds.extents.y + .015f;
        rb.position = new Vector2(plataforma.bounds.center.x, yPlataforma); rb.linearVelocity = Vector2.zero; Physics2D.SyncTransforms(); Raton();
        float xPlataforma = rb.position.x;
        yield return PulsarDash(); yield return new WaitForSeconds(.04f);
        // Distance incluye el margen de contacto redondeado de Box2D. Los pies
        // deben permanecer sobre la superficie; ese margen no es penetración del cuerpo.
        Check(rb.position.x > xPlataforma + .5f && cuerpo.bounds.min.y >= plataforma.bounds.max.y - .02f && cuerpo.Distance(plataforma).distance >= -Physics2D.defaultContactOffset * 2f,
            $"El dash se desplaza sobre una plataforma real sin atravesar su superficie ni quedar atrapado: dx={rb.position.x-xPlataforma}, pies={cuerpo.bounds.min.y}, superficie={plataforma.bounds.max.y}, distancia={cuerpo.Distance(plataforma).distance}");
        yield return Preparar();
        plataforma = Object.FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None).Select(p => p.GetComponent<BoxCollider2D>())
            .Where(p => p.enabled).OrderByDescending(p => p.bounds.max.y).First();
        // Las plataformas originales están a menos de un cuerpo sobre el suelo.
        // Se parte del espacio real disponible, sin colocar artificialmente a Mateo bajo la cancha.
        float yInferior = Mathf.Max(plataforma.bounds.min.y - cuerpo.bounds.extents.y - .03f,
            limites.max.y + cuerpo.bounds.extents.y + .015f);
        rb.position = new Vector2(plataforma.bounds.center.x, yInferior);
        rb.linearVelocity = Vector2.zero; Physics2D.SyncTransforms(); Raton();
        float xDebajo = rb.position.x;
        yield return PulsarDash(); yield return new WaitForSeconds(.17f);
        Check(rb.position.x > xDebajo + .5f && cuerpo.bounds.min.y >= limites.max.y - .02f,
            $"El dash bajo una plataforma de un sentido respeta el suelo y no queda atrapado: dx={rb.position.x-xDebajo}, pies={cuerpo.bounds.min.y}, suelo={limites.max.y}");

        yield return Preparar();
        rb.gravityScale = 3f;
        yield return PulsarDash();
        mover.enabled = false;
        Check(!Dash && rb.gravityScale == 3f && !jugador.GetComponent<Health>().Invulnerable,
            "Deshabilitar a Mateo durante el dash restaura gravedad e invulnerabilidad");
        mover.enabled = true;

    }

}

[DefaultExecutionOrder(2000)]
public sealed class SondaDashDisparo : MonoBehaviour
{
    public Action Observar;
    private void LateUpdate() => Observar?.Invoke();
    public void Foto(string nombre)
    {
        var camara = Camera.main;
        var target = RenderTexture.GetTemporary(1280, 720, 24);
        var antes = camara.targetTexture; var activa = RenderTexture.active; float aspecto = camara.aspect;
        try
        {
            camara.targetTexture = target; camara.aspect = 16f / 9f;
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camara,
                new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            var imagen = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            imagen.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); imagen.Apply();
            File.WriteAllBytes("Logs/DashDisparo/" + nombre + ".png", imagen.EncodeToPNG()); Object.Destroy(imagen);
        }
        finally { camara.targetTexture = antes; camara.aspect = aspecto; RenderTexture.active = activa; RenderTexture.ReleaseTemporary(target); }
    }
}
