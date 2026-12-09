using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Herramienta de arte: solo crea composiciones estáticas fuera del recorrido del juego.
// No añade componentes de combate, animadores, colisiones ni transiciones de fase.
public static partial class CrearMuestrasPadrePredicador
{
    private const string Arte = "Assets/_Project/Art/Conceptos/PadrePredicador/";
    private const string Escenas = "Assets/_Project/Scenes/Conceptos/";
    private const string Salida = "Documentacion/PadrePredicador/";
    private static readonly string[] Nombres = { "PadrePredicador_02_Pulpito", "PadrePredicador_03_Procesion", "PadrePredicador_Poses" };
    private static string[] escenasCaptura = Nombres;
    private static string carpetaCaptura = Salida;
    private static readonly Color Tinta = new Color(.055f, .065f, .13f, .94f);
    private static readonly Color Crema = new Color(1f, .94f, .8f);
    private static readonly Color Naranja = new Color(1f, .6f, .16f);
    private static readonly Color Celeste = new Color(.26f, .9f, 1f);
    private static Sprite blanco;
    private static Material material;
    private static Sprite[] poses;
    private static RecursosPadrePastaVisuales notas;
    private static Transform raiz;
    private static int captura, fotogramas;

    [MenuItem("Herramientas/Padre Predicador/Crear escenas de diseño (sin combate)")]
    public static void Crear()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PrepararArte();
        CrearArena(false);
        CrearArena(true);
        CrearPoses();
        Validar();
        EditorSceneManager.OpenScene(Escenas + Nombres[0] + ".unity");
        Selection.activeGameObject = GameObject.Find("Padre Predicador (estudio visual)");
        Debug.Log("PADRE_PREDICADOR_DISENO: tres escenas estáticas; el nivel y el prototipo antiguo no se modifican.");
    }

    public static void Run()
    {
        try
        {
            Crear();
            escenasCaptura = Nombres; carpetaCaptura = Salida;
            captura = 0; fotogramas = 0;
            EditorApplication.update += CapturarAlEstarListo;
        }
        catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
    }

    private static void PrepararArte()
    {
        Directory.CreateDirectory(Arte); Directory.CreateDirectory(Escenas); Directory.CreateDirectory(Salida);
        AssetDatabase.Refresh();
        poses = Importar("PadrePredicador_Poses", true);
        Importar("Pulpito_Parlantes", false); Importar("Gondola_Parlantes", false);
        notas = AssetDatabase.LoadAssetAtPath<RecursosPadrePastaVisuales>("Assets/_Project/Resources/PadrePastaVisuales.asset");
        if (notas == null || poses.Length != 4) throw new InvalidOperationException("Falta el arte de referencia o las cuatro poses.");
        material = AssetDatabase.LoadAssetAtPath<Material>(Arte + "TintaMuestra.mat");
        if (material == null)
        {
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, Arte + "TintaMuestra.mat");
        }
        blanco = AssetDatabase.LoadAllAssetsAtPath(Arte + "PanelMuestra.asset").OfType<Sprite>().FirstOrDefault();
        if (blanco == null)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Blanco para las guías de diseño" };
            tex.SetPixels(Enumerable.Repeat(Color.white, 4).ToArray()); tex.Apply();
            AssetDatabase.CreateAsset(tex, Arte + "PanelMuestra.asset");
            blanco = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.one * .5f, 2);
            blanco.name = "Panel"; AssetDatabase.AddObjectToAsset(blanco, tex);
        }
        AssetDatabase.SaveAssets();
    }

    private static Sprite[] Importar(string nombre, bool hoja, string directorio = Arte)
    {
        string ruta = directorio + nombre + ".png";
        var original = new Texture2D(2, 2);
        original.LoadImage(File.ReadAllBytes(ruta));
        var pixeles = original.GetPixels32();
        int ancho = original.width, alto = original.height;
        var cuadros = new List<SpriteMetaData>();
        int cantidad = hoja ? 4 : 1;
        for (int i = 0; i < cantidad; i++)
        {
            int w = hoja ? ancho / 2 : ancho, h = hoja ? alto / 2 : alto;
            int x = hoja ? i % 2 * w : 0, y = hoja ? (1 - i / 2) * h : 0;
            int minX = x + w, maxX = x, minY = y + h, maxY = y;
            for (int py = y; py < y + h; py++)
                for (int px = x; px < x + w; px++)
                    if (pixeles[py * ancho + px].a > 32)
                    { minX = Math.Min(minX, px); maxX = Math.Max(maxX, px); minY = Math.Min(minY, py); maxY = Math.Max(maxY, py); }
            if (maxX <= minX) throw new InvalidOperationException("Sprite vacío: " + nombre);
            // Recorte de importación; no modifica los píxeles del PNG generado.
            var rect = Rect.MinMaxRect(Math.Max(x, minX - 2), Math.Max(y, minY - 2), Math.Min(x + w, maxX + 3), Math.Min(y + h, maxY + 3));
            cuadros.Add(new SpriteMetaData { name = nombre + "_" + i.ToString("00"), rect = rect, alignment = 9, pivot = new Vector2(.5f, 0f) });
        }
        Object.DestroyImmediate(original);
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = hoja ? 140 : 256;
        ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.npotScale = TextureImporterNPOTScale.None; ti.maxTextureSize = 4096;
        ti.filterMode = FilterMode.Bilinear;
        var ajustes = new TextureImporterSettings(); ti.ReadTextureSettings(ajustes);
        ajustes.spriteMeshType = SpriteMeshType.FullRect; ajustes.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(ajustes);
#pragma warning disable 618
        ti.spritesheet = cuadros.ToArray();
#pragma warning restore 618
        ti.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }

    private static void Nueva(string titulo, string subtitulo)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        raiz = new GameObject("Muestra de diseño · SIN JUGABILIDAD").transform;
        var cam = new GameObject("Cámara de muestra", typeof(Camera)).GetComponent<Camera>();
        cam.tag = "MainCamera"; cam.transform.position = new Vector3(0, 0, -10);
        cam.orthographic = true; cam.orthographicSize = 5.625f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Tinta;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        Panel("Cabecera", new Vector2(0, 4.93f), new Vector2(20, 1.39f), Tinta, 90);
        Texto(titulo, new Vector2(-9.35f, 5.25f), new Vector2(19, .65f), .47f, Crema, FontStyles.Bold);
        Texto(subtitulo, new Vector2(-9.35f, 4.6f), new Vector2(19, .45f), .23f, Color.white);
        Panel("Notas de diseño", new Vector2(0, -5.02f), new Vector2(20, 1.2f), Tinta, 90);
    }

    private static void CrearArena(bool procesion)
    {
        Nueva(procesion ? "03 / PROCESIÓN DEL MUELLE" : "02 / PÚLPITO DE PARLANTES",
            "PADRE PREDICADOR · Estudio visual de fase 2 · Escena estática: trayectorias y movimientos propuestos");
        var fondo = Imagen("Muelle y costa actuales", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/PadrePasta/MuellePadrePasta.png"), Vector2.zero, -100);
        fondo.transform.localScale = Vector3.one * (20f / fondo.sprite.bounds.size.x);
        fondo.color = procesion ? new Color(.74f, .8f, .94f) : new Color(1f, .96f, .9f);
        var mateo = Imagen("Mateo (solo referencia de escala)", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Sprites/Player/Mateo_Reposo.png").OfType<Sprite>().First(), new Vector2(-8.25f, -4.15f), 12);
        Alto(mateo, 1.85f); mateo.transform.position -= Vector3.up * mateo.bounds.min.y;
        mateo.transform.position += Vector3.down * 4.15f;
        Vector2[] puntos = procesion ? new[] { new Vector2(-5.6f, -3.1f), new Vector2(-1.7f, -1.6f), new Vector2(1.9f, -2.75f) }
            : new[] { new Vector2(-5.6f, -3.25f), new Vector2(-1.7f, -2.3f), new Vector2(1.9f, -1.35f) };
        for (int i = 0; i < puntos.Length; i++)
        {
            var p = Imagen("Apoyo " + (i + 1) + " (sin colisión ni movimiento)", notas.plataformas[i], puntos[i], 15);
            p.transform.localScale = Vector3.one * .86f;
        }
        var jefe = Imagen("Padre Predicador (estudio visual)", poses[procesion ? 2 : 1], new Vector2(procesion ? 5.45f : 6.5f, procesion ? -.85f : -3.2f), 18);
        Alto(jefe, procesion ? 3.7f : 4.25f);
        if (procesion)
        {
            var gondola = Imagen("Góndola (estructura de muestra)", SpriteNuevo("Gondola_Parlantes"), new Vector2(5.4f, -1.65f), 22);
            Ancho(gondola, 4.2f);
            Linea("Riel propuesto", new[] { new Vector2(-9.45f, 3.65f), new Vector2(9.55f, 3.65f) }, .15f, new Color(.16f, .17f, .23f), 7);
            Linea("Canto del riel", new[] { new Vector2(-9.45f, 3.72f), new Vector2(9.55f, 3.72f) }, .035f, Naranja, 8);
            for (int lado = -1; lado <= 1; lado += 2)
                Linea("Columna izquierda " + lado, new[] { new Vector2(-9.45f + lado * .12f, -4.15f), new Vector2(-9.45f + lado * .12f, 3.65f) }, .075f, new Color(.26f, .28f, .36f), 7);
            for (float y = -4f; y < 3.4f; y += .65f)
                Linea("Arriostramiento " + y, new[] { new Vector2(-9.57f, y), new Vector2(-9.33f, y + .32f), new Vector2(-9.57f, y + .64f) }, .035f, new Color(.54f, .57f, .65f), 8);
            var pie = Imagen("Pie del soporte izquierdo", notas.lateral[4], new Vector2(-9.45f, -4.15f), 8);
            Ancho(pie, .65f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = 5.4f + lado * 1.54f;
                Imagen("Carro de suspensión " + lado, notas.lateral[7], new Vector2(x, 3.57f), 23);
                Linea("Cable de suspensión " + lado, new[] { new Vector2(x, 3.52f), new Vector2(x, -.12f) }, .06f, new Color(.12f, .11f, .16f), 17);
            }
            var guias = Grupo("Guías de propuesta (se pueden ocultar)");
            Flecha("Recorrido propuesto del jefe", new Vector2(3.3f, 3.15f), new Vector2(-.1f, 3.15f), Crema, guias);
            Flecha("Desnivel central", puntos[1] + new Vector2(0, -.85f), puntos[1] + new Vector2(0, -1.5f), Celeste, guias);
            Flecha("Desnivel derecho", puntos[2] + new Vector2(0, -.8f), puntos[2] + new Vector2(0, -.15f), Celeste, guias);
            Abanico(new Vector2(4.15f, 1.95f), new Vector2(-2.1f, -2.3f), guias);
            Cartela("FRENA → FIJA EL AVISO → DISPARA", new Vector2(-5.4f, 2.05f), 7.4f);
            Pie("MOVIMIENTO", "El jefe cambia de estación; apunta después de frenar.", -9.35f);
            Pie("PLATAFORMAS", "Una ruta cambia de altura; el muelle sigue disponible.", -2.95f);
            Pie("PARRY", "La devolución propone frenar al jefe y cortar el eco.", 3.45f);
        }
        else
        {
            var pulpito = Imagen("Púlpito (estructura de muestra)", SpriteNuevo("Pulpito_Parlantes"), new Vector2(6.65f, -4.15f), 22);
            Ancho(pulpito, 4.65f);
            var guias = Grupo("Guías de propuesta (se pueden ocultar)");
            Abanico(new Vector2(5.35f, -.4f), new Vector2(-1.7f, -2.05f), guias);
            Flecha("Onda baja anunciada", new Vector2(4.5f, -3.78f), new Vector2(-6.5f, -3.78f), new Color(1f, .6f, .16f, .5f), guias);
            Nota(1, new Vector2(-3.4f, -3.78f), Vector2.left).transform.SetParent(guias, true);
            Flecha("Escalón que sube", puntos[1] + Vector2.down * .9f, puntos[1] + Vector2.down * .3f, Celeste, guias);
            Cartela("LLAMADO → RESPUESTA → SILENCIO", new Vector2(-5.1f, 2.1f), 8f);
            Cartela("LIBRO ARRIBA = AVISO", new Vector2(6.45f, 2.1f), 5.1f);
            Pie("LLAMADO", "La onda baja invita a subir por los parlantes.", -9.35f);
            Pie("RESPUESTA", "El abanico anunciado vuelve a disputar la altura.", -2.95f);
            Pie("SILENCIO / PARRY", "Libro cerrado y conos apagados: apertura propuesta.", 3.45f);
        }
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Escenas + Nombres[procesion ? 1 : 0] + ".unity");
    }

    private static void CrearPoses()
    {
        Nueva("PADRE PREDICADOR / ESTUDIO DEL JEFE", "Rostro y gorra de Padre Pasta · Camisa clara, camiseta amarilla, pantalón morado y libro gastado · Cuatro poses de diseño");
        string[] titulos = { "01 / REPOSO", "02 / ANUNCIO", "03 / PRÉDICA", "04 / INTERRUPCIÓN" };
        string[] textos = { "Micrófono cerca de la boca.\nLibro y hombros en reposo.", "Levanta el libro y toma aire.\nGesto previo a la descarga.", "Cuerpo inclinado y voz abierta.\nLa frase sale del micrófono.", "Pierde el hilo y recoge el libro.\nReacción propuesta al parry." };
        for (int i = 0; i < 4; i++)
        {
            float x = -7.35f + i * 4.9f;
            Panel("Ficha " + i, new Vector2(x, .05f), new Vector2(4.62f, 7.85f), new Color(.1f, .12f, .21f), 0);
            var p = Imagen(titulos[i], poses[i], new Vector2(x, -2.3f), 10); Alto(p, 4.65f);
            Texto(titulos[i], new Vector2(x - 2.1f, -2.8f), new Vector2(4.25f, .6f), .26f, Naranja, FontStyles.Bold);
            Texto(textos[i], new Vector2(x - 2.1f, -3.4f), new Vector2(4.25f, .9f), .22f, Crema);
        }
        Pie("IDENTIDAD", "Misma cara, gorra, camiseta y gestos exagerados.", -9.35f);
        Pie("LECTURA", "Ropa clara y contorno oscuro sobre el mar.", -2.95f);
        Pie("ALCANCE", "Estudios de pose; todavía no son animaciones.", 3.45f);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Escenas + Nombres[2] + ".unity");
    }

    private static Sprite SpriteNuevo(string nombre) => AssetDatabase.LoadAllAssetsAtPath(Arte + nombre + ".png").OfType<Sprite>().First();
    private static Transform Grupo(string nombre) { var t = new GameObject(nombre).transform; t.SetParent(raiz); return t; }
    private static SpriteRenderer Imagen(string nombre, Sprite sprite, Vector2 pos, int orden)
    {
        if (sprite == null) throw new InvalidOperationException("Sprite sin referencia: " + nombre);
        var sr = new GameObject(nombre, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        sr.transform.SetParent(raiz); sr.transform.position = pos;
        sr.sprite = sprite; sr.sharedMaterial = material; sr.sortingOrder = orden; return sr;
    }
    private static void Alto(SpriteRenderer sr, float alto) => sr.transform.localScale = Vector3.one * (alto / sr.sprite.bounds.size.y);
    private static void Ancho(SpriteRenderer sr, float ancho) => sr.transform.localScale = Vector3.one * (ancho / sr.sprite.bounds.size.x);
    private static void Panel(string nombre, Vector2 pos, Vector2 tamano, Color color, int orden)
    { var sr = Imagen(nombre, blanco, pos, orden); sr.transform.localScale = new Vector3(tamano.x, tamano.y, 1); sr.color = color; }
    private static void Texto(string texto, Vector2 pos, Vector2 tamano, float alto, Color color, FontStyles estilo = FontStyles.Normal)
    {
        var tmp = new GameObject(texto.Split('\n')[0], typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        tmp.transform.SetParent(raiz); tmp.transform.position = pos;
        tmp.rectTransform.pivot = new Vector2(0, 1); tmp.rectTransform.sizeDelta = tamano;
        tmp.font = TMP_Settings.defaultFontAsset; tmp.fontSize = alto * 10; tmp.fontStyle = estilo;
        tmp.color = color; tmp.text = texto; tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal; tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.GetComponent<MeshRenderer>().sortingOrder = 110; tmp.ForceMeshUpdate();
    }
    private static void Pie(string titulo, string texto, float x)
    { Texto(titulo, new Vector2(x, -4.65f), new Vector2(6.05f, .35f), .24f, Naranja, FontStyles.Bold); Texto(texto, new Vector2(x, -5.02f), new Vector2(6.05f, .5f), .21f, Crema); }
    private static void Cartela(string texto, Vector2 centro, float ancho)
    { Panel(texto, centro, new Vector2(ancho, .6f), Tinta, 90); Texto(texto, centro + new Vector2(-ancho / 2 + .2f, .18f), new Vector2(ancho - .4f, .45f), .25f, Crema, FontStyles.Bold); }
    private static LineRenderer Linea(string nombre, Vector2[] puntos, float ancho, Color color, int orden)
    {
        var lr = new GameObject(nombre, typeof(LineRenderer)).GetComponent<LineRenderer>();
        lr.transform.SetParent(raiz); lr.sharedMaterial = material; lr.useWorldSpace = true;
        lr.startWidth = lr.endWidth = ancho; lr.startColor = lr.endColor = color;
        lr.numCapVertices = 3; lr.sortingOrder = orden; lr.positionCount = puntos.Length;
        lr.SetPositions(puntos.Select(p => (Vector3)p).ToArray()); return lr;
    }
    private static void Flecha(string nombre, Vector2 desde, Vector2 hasta, Color color, Transform grupo)
    {
        Linea(nombre, new[] { desde, hasta }, .035f, color, 28).transform.SetParent(grupo, true);
        Vector2 d = (hasta - desde).normalized, n = new Vector2(-d.y, d.x);
        Linea(nombre + " punta", new[] { hasta - d * .22f + n * .13f, hasta, hasta - d * .22f - n * .13f }, .045f, color, 28).transform.SetParent(grupo, true);
    }
    private static SpriteRenderer Nota(int tipo, Vector2 pos, Vector2 rumbo)
    {
        Sprite[] familia = tipo == 1 ? notas.naranjas : tipo == 2 ? notas.rosadas : notas.celestes;
        var sr = Imagen(tipo == 2 ? "Nota rosada (muestra de parry)" : "Nota (solo dibujo)", familia[0], pos, 32);
        sr.transform.localScale = Vector3.one * (tipo == 2 ? .39f : tipo == 1 ? .62f : .5f);
        sr.transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(rumbo.y, Mathf.Abs(rumbo.x)) * Mathf.Rad2Deg);
        sr.flipX = rumbo.x > 0; return sr;
    }
    private static void Abanico(Vector2 origen, Vector2 blanco, Transform grupo)
    {
        Vector2 centro = (blanco - origen).normalized;
        for (int i = -1; i <= 1; i++)
        {
            Vector2 d = Quaternion.Euler(0, 0, i * 20) * centro;
            Flecha("Trayectoria propuesta " + i, origen, origen + d * 7.3f, new Color(.26f, .9f, 1f, .28f), grupo);
            Nota(i == 0 ? 2 : 0, origen + d * (3.3f + Mathf.Abs(i) * .45f), d).transform.SetParent(grupo, true);
        }
    }

    private static void Validar(string[] nombres = null, string carpetaSalida = Salida)
    {
        var resultados = new List<string>();
        foreach (string nombre in nombres ?? Nombres)
        {
            var escena = EditorSceneManager.OpenScene(Escenas + nombre + ".unity");
            var objetos = escena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToArray();
            if (objetos.Any(g => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g) != 0)) throw new InvalidOperationException("Script faltante en " + nombre);
            if (objetos.Any(g => g.GetComponent<Collider2D>() != null || g.GetComponent<Rigidbody2D>() != null || g.GetComponent<Animator>() != null)) throw new InvalidOperationException("La muestra contiene física o animación jugable: " + nombre);
            if (objetos.SelectMany(g => g.GetComponents<MonoBehaviour>()).Any(c => !(c is TextMeshPro) && !(c is UniversalAdditionalCameraData))) throw new InvalidOperationException("La muestra contiene comportamiento ajeno a presentación: " + nombre);
            if (objetos.SelectMany(g => g.GetComponents<SpriteRenderer>()).Any(sr => sr.sprite == null)) throw new InvalidOperationException("Sprite faltante en " + nombre);
            if (EditorBuildSettings.scenes.Any(s => s.path == escena.path)) throw new InvalidOperationException("La muestra se añadió a Build Settings.");
            resultados.Add("OK " + nombre + ": referencias presentes, sin física, combate, animadores ni inclusión en Build Settings.");
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Bosses/PadrePasta.prefab");
        if (new SerializedObject(prefab.GetComponent<PadrePasta>()).FindProperty("habilitarContratiempo").boolValue) throw new InvalidOperationException("El prototipo antiguo debe seguir apagado.");
        resultados.Add("OK El prototipo de fase 2 del prefab de producción permanece desactivado.");
        File.WriteAllLines(carpetaSalida + "Validacion.txt", resultados);
    }

    private static void CapturarAlEstarListo()
    {
        if (++fotogramas < 15) return;
        try
        {
            Camera cam = Camera.main;
            var destino = RenderTexture.GetTemporary(1600, 900, 24);
            var anterior = RenderTexture.active;
            float aspecto = cam.aspect;
            try
            {
                cam.aspect = 1600f / 900;
                RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = destino });
                RenderTexture.active = destino;
                var imagen = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                imagen.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); imagen.Apply();
                File.WriteAllBytes(carpetaCaptura + escenasCaptura[captura] + ".png", imagen.EncodeToPNG());
                Object.DestroyImmediate(imagen);
            }
            finally { cam.aspect = aspecto; RenderTexture.active = anterior; RenderTexture.ReleaseTemporary(destino); }
            if (++captura < escenasCaptura.Length)
            { EditorSceneManager.OpenScene(Escenas + escenasCaptura[captura] + ".unity"); fotogramas = 0; return; }
            EditorApplication.update -= CapturarAlEstarListo;
            Debug.Log("PADRE_PREDICADOR_MUESTRAS_OK: " + escenasCaptura.Length + " escenas y capturas de 1600x900 en " + carpetaCaptura + "; sin activar jugabilidad.");
            EditorApplication.Exit(0);
        }
        catch (Exception ex) { EditorApplication.update -= CapturarAlEstarListo; Debug.LogException(ex); EditorApplication.Exit(1); }
    }
}
