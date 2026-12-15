using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarAspectoCooperativo
{
    private const BindingFlags Interno = BindingFlags.NonPublic | BindingFlags.Instance;
    private static Type Configuracion => typeof(LevelManager).Assembly.GetType("ConfiguracionCooperativo");
    private static void Reiniciar() => Configuracion.GetMethod("ReiniciarPorDefecto", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
    public static void Run() => Ejecutar("Logs/AspectoCooperativo", Recorrido);
    public static void RunColores() => Ejecutar("Logs/Colores-Mateo-Lucas", Colores);
    private static object C(string metodo, params object[] args) => Configuracion.GetMethod(metodo,
        BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);

    private static IEnumerator Colores()
    {
        var externos = Gamepad.all.Where(g => g != Gamepad.current && g.enabled).ToArray();
        foreach (var g in externos) InputSystem.DisableDevice(g);
        try
        {
            var aspecto = AspectoCooperativo.Cargar();
            Check(aspecto.rojo != null && aspecto.proyectilRojo != null && !ShaderUtil.ShaderHasError(aspecto.rojo.shader) &&
                !ShaderUtil.ShaderHasError(aspecto.proyectilRojo.shader), "La ropa y el proyectil rojos están incluidos y ambos shaders compilan.");
            yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
            Reiniciar(); PermitirReintento("Level3_Diddy");
            var selector = Object.FindFirstObjectByType<LevelSelectUI>();
            typeof(LevelSelectUI).GetMethod("ElegirNivel", Interno).Invoke(selector, new object[] { "Level3_Diddy" });
            yield return null; yield return null;
            var menu = (MonoBehaviour)typeof(LevelSelectUI).GetField("menuElegirLado", Interno).GetValue(selector);
            var etiquetas = menu.GetComponentsInChildren<TMP_Text>();
            Check(etiquetas.Any(t => t.text == "JUGADOR 1 · AZUL") && etiquetas.Any(t => t.text == "JUGADOR 2 · ROJO"),
                "El selector identifica a Mateo como azul y a Lucas como rojo.");
            var vistas = menu.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Vista Mateo")).ToArray();
            Check(vistas.Single(i => i.name == "Vista Mateo 2").material == aspecto.rojo &&
                vistas.Single(i => i.name == "Vista Mateo").material != aspecto.rojo, "Solo Lucas recibe la ropa roja en el selector.");
            yield return Capturar("01-Selector-colores", 1280, 720);
            yield return Capturar("01-Selector-colores", 2560, 1080);
            yield return Capturar("01-Selector-colores", 1080, 2340);
            yield return EstadoMando(new GamepadState());
            C("MoverTeclado", -1); C("MoverMando", 0, 1); yield return null; yield return null;
            yield return Capturar("02-Dispositivos-asignados", 1280, 720);
            C("ConfirmarAsignacion");
            foreach (string escena in new[] { "Level1_Renato", "Level2_PadrePasta", "Level3_Diddy" })
            {
                PermitirReintento(escena); SceneManager.LoadScene(escena); yield return null; yield return null;
                var jugadores = GameObject.FindGameObjectsWithTag("Player").OrderBy(g => g.name == IdentidadJugadores.Cooperativo ? 1 : 0).ToArray();
                Check(jugadores.Length == 2, "Se comprueban ambos jugadores en " + escena + ".");
                foreach (var j in jugadores) j.GetComponent<Health>().Invulnerable = true;
                Object.FindFirstObjectByType<DiddyGonzalez>()?.StopAllCoroutines();
                Object.FindFirstObjectByType<PadrePasta>()?.StopAllCoroutines();
                Object.FindFirstObjectByType<BossController>()?.StopAllCoroutines();
                Check(jugadores[1].GetComponent<SpriteRenderer>().sharedMaterial == aspecto.rojo &&
                    jugadores[0].GetComponent<SpriteRenderer>().sharedMaterial != aspecto.rojo &&
                    jugadores[1].GetComponent<AnimacionAccionesMateo>().Imagen.sharedMaterial == aspecto.rojo,
                    "Lucas conserva la ropa roja en reposo y en acciones; Mateo mantiene su ropa original en " + escena + ".");
                var barras = Object.FindObjectsByType<HealthBarUI>(FindObjectsSortMode.None);
                var azul = barras.Single(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "MATEO")).GetComponentsInChildren<Image>().Single(i => i.name == "Vida actual").color;
                var rojo = barras.Single(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "LUCAS")).GetComponentsInChildren<Image>().Single(i => i.name == "Vida actual").color;
                Check(azul.b > azul.r && rojo.r > rojo.b,
                    "El HUD mantiene los acentos azul de Mateo y rojo de Lucas en " + escena + ".");
                var balas = new Bullet[2]; var dibujos = new SpriteRenderer[2];
                for (int i = 0; i < 2; i++)
                {
                    var anteriores = Bullet.Activas.ToArray();
                    typeof(PlayerMovement).GetMethod("OrientarEntrada", Interno).Invoke(jugadores[i].GetComponent<PlayerMovement>(), new object[] { 1f });
                    typeof(PlayerShooting).GetMethod("Disparar", Interno).Invoke(jugadores[i].GetComponent<PlayerShooting>(), null);
                    balas[i] = Bullet.Activas.Except(anteriores).Single();
                    dibujos[i] = balas[i].GetComponent<VisualProyectilNeon>().Imagen;
                }
                Check(dibujos[0].sprite == dibujos[1].sprite && dibujos[0].GetComponent<Animator>().runtimeAnimatorController == dibujos[1].GetComponent<Animator>().runtimeAnimatorController &&
                    Vector3.Distance(dibujos[0].transform.lossyScale, dibujos[1].transform.lossyScale) < .001f,
                    "Ambos disparos usan los mismos fotogramas, animación y escala en " + escena + ".");
                Check(dibujos[1].sharedMaterial == aspecto.proyectilRojo && dibujos[0].sharedMaterial != aspecto.proyectilRojo,
                    "El disparo real aplica la variante roja solo a Lucas en " + escena + ".");
                Check(balas.All(b => (int)typeof(Bullet).GetField("danio", Interno).GetValue(b) == 10 && Mathf.Abs(b.GetComponent<Rigidbody2D>().linearVelocity.magnitude - 24) < .01f) &&
                    Mathf.Abs(balas[0].GetComponent<CircleCollider2D>().bounds.size.x - balas[1].GetComponent<CircleCollider2D>().bounds.size.x) < .001f,
                    "La identidad de color conserva daño, velocidad y colisiones en " + escena + ".");
                var estela = dibujos[1].GetComponent<TrailRenderer>().startColor;
                var particulas = dibujos[1].GetComponent<ParticleSystem>().main.startColor.color;
                Check(estela.r > estela.b && particulas.r > particulas.b &&
                    ((SpriteRenderer)typeof(MateoSpriteAnimator).GetField("destello", Interno).GetValue(jugadores[1].GetComponent<MateoSpriteAnimator>())).sharedMaterial == aspecto.proyectilRojo,
                    "La estela, las partículas y la salida del arma de Lucas acompañan su disparo rojo en " + escena + ".");
                if (escena == "Level3_Diddy")
                {
                    CompararPixelesDisparo(dibujos[0], dibujos[1]);
                    Time.timeScale = 0; yield return Capturar("03-Combate-disparos", 1280, 720); Time.timeScale = 1;
                    yield return CompararPaletas(aspecto);
                }
                for (int i = 0; i < 2; i++) typeof(Bullet).GetMethod("Terminar", Interno).Invoke(balas[i], new object[] { i == 1 });
                yield return null;
                Check(dibujos.All(d => d != null && d.transform.parent == null && d.GetComponent<Collider2D>() == null) && dibujos[1].sharedMaterial == aspecto.proyectilRojo,
                    "Impacto y disipación conservan la identidad del proyectil sin dejar colisiones en " + escena + ".");
            }
            Reiniciar(); SceneManager.LoadScene("LevelSelect"); yield return null;
        }
        finally { foreach (var g in externos) if (g.added && !g.enabled) InputSystem.EnableDevice(g); }
    }

    private static void CompararPixelesDisparo(SpriteRenderer mateo, SpriteRenderer lucas)
    {
        Color32[] azul = RenderizarProyectil(mateo, "Mateo"), rojo = RenderizarProyectil(lucas, "Lucas");
        int diferenciasAlfa = 0, azules = 0, rojos = 0, blancosAntes = 0, blancosDespues = 0;
        for (int i = 0; i < azul.Length; i++)
        {
            if (Mathf.Abs(azul[i].a - rojo[i].a) > 1) diferenciasAlfa++;
            if (azul[i].a > 32 && azul[i].b > azul[i].r + 20) azules++;
            if (rojo[i].a > 32 && rojo[i].r > rojo[i].b + 20) rojos++;
            if (azul[i].r > 235 && azul[i].g > 235 && azul[i].b > 235) blancosAntes++;
            if (rojo[i].r > 235 && rojo[i].g > 235 && rojo[i].b > 235) blancosDespues++;
        }
        Check(azules > 100 && rojos > 100 && diferenciasAlfa == 0 && Mathf.Abs(blancosAntes - blancosDespues) < 20,
            "El render de Lucas cambia azul por rojo manteniendo exactamente la silueta y el núcleo blanco del mismo diseño.");
    }

    private static Color32[] RenderizarProyectil(SpriteRenderer original, string nombre)
    {
        var cam = new GameObject("Muestra de proyectil", typeof(Camera)).GetComponent<Camera>();
        var dibujo = new GameObject("Dibujo de muestra", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        var destino = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32);
        var anterior = RenderTexture.active;
        var textura = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        try
        {
            dibujo.gameObject.layer = 31; dibujo.sprite = original.sprite; dibujo.sharedMaterial = original.sharedMaterial;
            cam.enabled = false; cam.orthographic = true; cam.aspect = 1;
            cam.orthographicSize = Mathf.Max(dibujo.bounds.size.x, dibujo.bounds.size.y) * .55f;
            cam.transform.position = dibujo.bounds.center + Vector3.back * 10;
            cam.cullingMask = 1 << 31; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
            RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = destino });
            RenderTexture.active = destino; textura.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); textura.Apply();
            System.IO.File.WriteAllBytes("Logs/Colores-Mateo-Lucas/Proyectil-" + nombre + ".png", textura.EncodeToPNG());
            return textura.GetPixels32();
        }
        finally
        {
            RenderTexture.active = anterior; RenderTexture.ReleaseTemporary(destino);
            dibujo.gameObject.SetActive(false); Object.Destroy(dibujo.gameObject); Object.Destroy(cam.gameObject); Object.Destroy(textura);
        }
    }

    private static IEnumerator Esperar(Func<bool> condicion, string mensaje)
    {
        float limite = Time.realtimeSinceStartup + 15;
        while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        Check(condicion(), mensaje);
    }

    private static IEnumerator Recorrido()
    {
        var aspecto = AspectoCooperativo.Cargar();
        Check(aspecto != null && aspecto.pose != null && aspecto.rojo != null, "Pose y paleta cooperativa incluidas en Resources.");
        Check(!ShaderUtil.ShaderHasError(aspecto.rojo.shader), "El shader de la ropa roja compila.");
        // Activa el mando de prueba por el mismo evento de entrada que usa el juego.
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        Reiniciar();
        PermitirReintento("Level2_PadrePasta");
        var selector = Object.FindFirstObjectByType<LevelSelectUI>();
        GameObject focoAnterior = EventSystem.current.currentSelectedGameObject;
        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState().WithButton(GamepadButton.South));
        typeof(LevelSelectUI).GetMethod("ElegirNivel", Interno).Invoke(selector, new object[] { "Level2_PadrePasta" });
        yield return null; yield return null;
        var menu = selector.GetType().GetField("menuElegirLado", Interno).GetValue(selector) as MonoBehaviour;
        Check(menu != null && menu.gameObject.activeSelf, "Un mando activo abre la asignación de lados.");
        Check(SceneManager.GetActiveScene().name == "LevelSelect", "Mantener la confirmación al abrir no inicia el nivel accidentalmente.");
        InputSystem.QueueStateEvent(Gamepad.current, new GamepadState());
        yield return null; yield return null;
        yield return ComprobarAislamiento(selector, menu, focoAnterior);
        Check(Convert.ToInt32(Configuracion.GetProperty("LadoTeclado", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)) == 0 &&
            Convert.ToInt32(Configuracion.GetMethod("ObtenerLadoMando", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { 0 })) == 0,
            "Cada apertura deja teclado y mando en el centro sin elegir personaje automáticamente.");
        Check(menu.GetComponentsInChildren<CanvasGroup>().Where(g => g.name.StartsWith("Ficha ")).All(g => Mathf.Approximately(((RectTransform)g.transform).anchoredPosition.x, 0)),
            "Las tres fichas de dispositivos aparecen centradas al abrir Elegir lado.");
        Check(menu.GetComponentsInChildren<Graphic>().Count(g => g.GetType().Name == "IconoDispositivo") == 3,
            "Teclado y ambos mandos tienen iconos geométricos independientes de la fuente.");
        Check(menu.GetComponentsInChildren<TMP_Text>().All(t => !t.text.Contains("🎮") && !t.text.Contains("⌨")),
            "Las fichas no contienen los glifos que aparecían como cuadrados.");
        var textosSelector = menu.GetComponentsInChildren<TMP_Text>();
        Check(textosSelector.Any(t => t.text.Replace("\n", " ") == "MATEO") &&
            textosSelector.Any(t => t.text.Replace("\n", " ") == "LUCAS"),
            "El selector presenta a Mateo y Lucas con sus nombres completos.");
        var teclasDelIcono = menu.GetComponentsInChildren<Graphic>()
            .Single(g => g.GetType().Name == "IconoDispositivo" && g.transform.parent.name == "Icono teclado")
            .GetComponentsInChildren<TMP_Text>();
        Check(new[] { "W", "A", "S", "D" }.All(letra => teclasDelIcono.Count(t => t.text == letra) == 1),
            "El teclado muestra únicamente las cuatro teclas WASD de la referencia.");
        var vistas = menu.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Vista Mateo")).ToArray();
        Check(vistas.Length == 2 && vistas.All(i => i.sprite == aspecto.pose), "Ambos lados muestran la misma identidad y silueta de Mateo.");
        Check(vistas.Single(i => i.name == "Vista Mateo 2").material == aspecto.rojo &&
            vistas.Single(i => i.name == "Vista Mateo").material != aspecto.rojo,
            "El selector aplica la ropa roja únicamente al jugador 2.");
        yield return Capturar("Selector-un-mando", 1280, 720);
        yield return Capturar("Selector-panoramico", 2560, 1080);
        yield return Capturar("Selector-vertical", 1080, 2340);

        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.South));
        Check(menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "Confirmar sin asignar ningún dispositivo no inicia una partida.");
        yield return Tecla(Key.LeftArrow);
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        Check((bool)Configuracion.GetProperty("EsCooperativo", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null),
            "La cruceta asigna el mando a Mateo 2 y mantiene el teclado en Mateo.");
        yield return Capturar("Selector-cooperativo", 1920, 1080, () => {
            foreach (var vista in vistas)
            {
                Rect retrato = RectEnPantalla(vista.rectTransform, Camera.main);
                foreach (var ficha in menu.GetComponentsInChildren<CanvasGroup>().Where(g => g.name.StartsWith("Ficha ")))
                    Check(!retrato.Overlaps(RectEnPantalla((RectTransform)ficha.transform, Camera.main)),
                        "Las fichas asignadas dejan visible la apariencia de " + vista.name + ".");
            }
        });
        yield return Tecla(Key.Enter);
        Check(menu.gameObject.activeSelf, "Mateo listo espera la confirmación independiente de Lucas.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.South));
        yield return Esperar(() => SceneManager.GetActiveScene().name == "Level2_PadrePasta" &&
            GameObject.FindGameObjectsWithTag("Player").Length == 2, "Confirmar inicia un nivel con ambos jugadores.");
        yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        padre.StopAllCoroutines();
        typeof(PadrePasta).GetMethod("LimpiarAtaques", Interno).Invoke(padre, null);
        var segundo = GameObject.Find(IdentidadJugadores.Cooperativo);
        var primero = GameObject.FindGameObjectsWithTag("Player").Single(p => p != segundo);
        Check(segundo.GetComponent<SpriteRenderer>().sharedMaterial == aspecto.rojo &&
            primero.GetComponent<SpriteRenderer>().sharedMaterial != aspecto.rojo,
            "El personaje cooperativo lleva su paleta y el primer jugador conserva la original.");
        Check(segundo.GetComponent<SpriteRenderer>().color == Color.white, "La piel y el pelo no reciben el antiguo tinte azul global.");
        var nombresHud = Object.FindFirstObjectByType<HudCombate>().GetComponentsInChildren<TMP_Text>();
        Check(nombresHud.Any(t => t.text == "MATEO") && nombresHud.Any(t => t.text == "LUCAS"),
            "Ambas barras de vida muestran los nombres nuevos.");
        var barra = GameObject.Find("Barra " + IdentidadJugadores.Cooperativo).GetComponent<HealthBarUI>();
        var estado = barra.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Estado");
        segundo.GetComponent<Health>().RestaurarVida(2);
        Check(estado.text == "" && estado.color.r > estado.color.b,
            "El HUD conserva la identidad del jugador 2 y su acento rojo al actualizar la vida.");
        segundo.GetComponent<Health>().RestaurarVida(1);
        Check(estado.text == "¡CRÍTICA!", "La vida crítica conserva su aviso prioritario.");
        segundo.GetComponent<Health>().RestaurarVida(3);
        var acciones = segundo.GetComponent<AnimacionAccionesMateo>();
        Check(acciones.Imagen.sharedMaterial == aspecto.rojo, "Las animaciones de acciones usan la misma ropa roja.");
        typeof(AnimacionAccionesMateo).GetMethod("Intentar", Interno).Invoke(acciones, new object[] { .5f });
        yield return null; yield return null;
        Check(acciones.Activa && acciones.Imagen.sharedMaterial == aspecto.rojo, "El parry conserva el aspecto del jugador 2.");
        yield return Capturar("Combate-dos-jugadores", 1920, 1080);
        yield return CompararPaletas(aspecto);

        Reiniciar();
        SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        Check(GameObject.FindGameObjectsWithTag("Player").Length == 1 &&
            GameObject.FindGameObjectWithTag("Player").GetComponent<SpriteRenderer>().sharedMaterial != aspecto.rojo,
            "Una partida individual sigue mostrando al Mateo original.");
        Check(!ShaderUtil.ShaderHasError(aspecto.rojo.shader), "El shader no presenta errores tras renderizar sprites, retratos y máscaras.");
    }

    private static IEnumerator ComprobarAislamiento(LevelSelectUI selector, MonoBehaviour menu, GameObject focoAnterior)
    {
        var grupo = (CanvasGroup)typeof(LevelSelectUI).GetField("interaccionNiveles", Interno).GetValue(selector);
        var abrir = typeof(LevelSelectUI).GetMethod("ElegirNivel", Interno);
        var escenaPendiente = menu.GetType().GetField("escenaPendiente", Interno);
        Check(!grupo.interactable && !grupo.blocksRaycasts && grupo.GetComponentsInChildren<Button>().All(b => !b.IsInteractable()),
            "El diálogo bloquea la navegación, los clics y las acciones de todos los botones del selector.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadDown));
        yield return EstadoMando(new GamepadState { leftStick = Vector2.up });
        yield return Tecla(Key.DownArrow);
        Check(EventSystem.current.currentSelectedGameObject == menu.gameObject,
            "Cruceta, palanca y teclado conservan el foco en Elegir lado.");
        abrir.Invoke(selector, new object[] { "Level1_Renato" });
        selector.AbrirCartaConmemorativa();
        var carta = (GameObject)typeof(LevelSelectUI).GetField("cartaConmemorativa", Interno).GetValue(selector);
        Check((string)escenaPendiente.GetValue(menu) == "Level2_PadrePasta" && !carta.activeSelf,
            "Los eventos del fondo no cambian el nivel pendiente ni abren otra pantalla.");
        var volver = (Button)typeof(LevelSelectUI).GetField("botonVolver", Interno).GetValue(selector);
        yield return Clic(RectTransformUtility.WorldToScreenPoint(null, volver.transform.position));
        Check(menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "El clic sobre Volver detrás del diálogo no atraviesa el bloqueo.");
        yield return Tecla(Key.LeftArrow);
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.DpadRight));
        yield return Tecla(Key.Escape);
        Check(menu.gameObject.activeSelf && !grupo.interactable && !grupo.blocksRaycasts &&
            EventSystem.current.currentSelectedGameObject == menu.gameObject,
            "El primer Escape libera el lado del teclado y mantiene el bloqueo y el foco dentro del diálogo.");
        yield return Tecla(Key.Escape);
        Check(!menu.gameObject.activeSelf && grupo.interactable && grupo.blocksRaycasts &&
            SceneManager.GetActiveScene().name == "LevelSelect", "Sin personajes elegidos, Escape cierra Elegir lado y reactiva el selector.");
        Check(EventSystem.current.currentSelectedGameObject == focoAnterior,
            "Cancelar devuelve el foco al botón que estaba seleccionado antes de abrir.");
        abrir.Invoke(selector, new object[] { "Level2_PadrePasta" });
        yield return null; yield return null;
        Check(!(bool)Configuracion.GetProperty("EsCooperativo", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) &&
            Convert.ToInt32(Configuracion.GetProperty("LadoTeclado", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)) == 0 &&
            Convert.ToInt32(Configuracion.GetMethod("ObtenerLadoMando", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { 0 })) == 0,
            "Cancelar una selección y reabrirla devuelve todos los dispositivos al centro.");
        yield return EstadoMando(new GamepadState().WithButton(GamepadButton.East));
        Check(!menu.gameObject.activeSelf && SceneManager.GetActiveScene().name == "LevelSelect",
            "El botón Volver del mando no se propaga al menú principal.");
        abrir.Invoke(selector, new object[] { "Level2_PadrePasta" });
        yield return null; yield return null;
        Check(menu.gameObject.activeSelf && !grupo.interactable,
            "Se puede reabrir el diálogo y recuperar el bloqueo del fondo.");
    }

    private static IEnumerator CompararPaletas(AspectoCooperativo aspecto)
    {
        // Escenario temporal para revisar ambos trajes al mismo tamaño, sin tocar escenas del proyecto.
        var camara = Camera.main;
        var camaraMuestra = new GameObject("Cámara comparación cooperativa", typeof(Camera)).GetComponent<Camera>();
        var lienzos = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled).ToArray();
        var muestras = new GameObject[2];
        try
        {
            foreach (var c in lienzos) c.enabled = false;
            camara.tag = "Untagged";
            camaraMuestra.tag = "MainCamera";
            camaraMuestra.transform.position = new Vector3(0, .1f, -10);
            camaraMuestra.orthographic = true;
            camaraMuestra.orthographicSize = 1.35f;
            camaraMuestra.cullingMask = 1 << 31;
            camaraMuestra.clearFlags = CameraClearFlags.SolidColor;
            camaraMuestra.backgroundColor = new Color32(14, 20, 34, 255);
            for (int i = 0; i < 2; i++)
            {
                muestras[i] = new GameObject("Muestra " + i, typeof(SpriteRenderer));
                muestras[i].layer = 31;
                muestras[i].transform.position = new Vector3(i == 0 ? -.8f : .8f, 0, 0);
                var dibujo = muestras[i].GetComponent<SpriteRenderer>();
                dibujo.sprite = aspecto.pose;
                if (i == 1) dibujo.sharedMaterial = aspecto.rojo;
            }
            yield return Capturar("Comparacion-Mateo-y-Lucas", 1280, 720);
        }
        finally
        {
            foreach (var go in muestras) if (go != null) Object.Destroy(go);
            foreach (var c in lienzos) if (c != null) c.enabled = true;
            camara.tag = "MainCamera";
            Object.Destroy(camaraMuestra.gameObject);
        }
    }
}
