using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Segunda revisión artística de la alternativa elegida. Todo permanece estático.
public static partial class CrearMuestrasPadrePredicador
{
    private const string ArteV2 = Arte + "ProcesionV2/";
    private const string SalidaV2 = Salida + "ProcesionV2/";
    private static readonly string[] NombresV2 = { "PadrePredicador_03_ProcesionV2", "PadrePredicador_PosesV2" };
    private static Sprite[] posesV2;
    private static Sprite rigV2, fondoV2;

    [MenuItem("Herramientas/Padre Predicador/Crear procesión V2 y traje cómico (sin combate)")]
    public static void CrearProcesionV2()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PrepararArte();
        Directory.CreateDirectory(SalidaV2);
        posesV2 = Importar("Predicador_TrajeComico", true, ArteV2);
        rigV2 = Importar("Pulpito_Ambulante", false, ArteV2).Single();
        fondoV2 = Importar("Muelle_Atardecer", false, ArteV2).Single();
        if (posesV2.Length != 4) throw new InvalidOperationException("Faltan poses del nuevo traje.");
        CrearArenaV2();
        CrearPosesV2();
        Validar(NombresV2, SalidaV2);
        EditorSceneManager.OpenScene(Escenas + NombresV2[0] + ".unity");
        Selection.activeGameObject = GameObject.Find("Padre Predicador V2 (solo diseño)");
        Debug.Log("PADRE_PREDICADOR_PROCESION_V2: vestuario nuevo, montaje y fondo de muestra; producción sin cambios.");
    }

    public static void RunProcesionV2()
    {
        try
        {
            CrearProcesionV2();
            escenasCaptura = NombresV2; carpetaCaptura = SalidaV2;
            captura = 0; fotogramas = 0;
            EditorApplication.update += CapturarAlEstarListo;
        }
        catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
    }

    private static void CabeceraV2(string titulo, string subtitulo)
    {
        Nueva(titulo, subtitulo);
        var cabecera = GameObject.Find("Cabecera");
        cabecera.transform.position = new Vector2(0, 5.15f);
        cabecera.transform.localScale = new Vector3(20, .95f, 1);
        foreach (var texto in UnityEngine.Object.FindObjectsByType<TextMeshPro>(FindObjectsSortMode.None))
        {
            if (texto.text == titulo) { texto.transform.position = new Vector2(-9.35f, 5.37f); texto.fontSize = 4.1f; }
            if (texto.text == subtitulo) { texto.transform.position = new Vector2(-9.35f, 4.86f); texto.fontSize = 2.05f; }
        }
    }

    private static void CrearArenaV2()
    {
        CabeceraV2("PROCESIÓN V2 / EL SERMÓN SOBRE RIELES", "DISEÑO ESTÁTICO · Tres paradas, un púlpito ambulante y el mismo Padre Pasta con vestuario completamente nuevo");
        var fondo = Imagen("Atardecer del muelle (variante de diseño)", fondoV2, new Vector2(0, -5.625f), -100);
        Ancho(fondo, 20);
        // El pivote del nuevo fondo está abajo, a diferencia del recurso original.
        var mateo = Imagen("Mateo (referencia de escala)", UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Sprites/Player/Mateo_Reposo.png").OfType<Sprite>().First(), Vector2.zero, 12);
        Alto(mateo, 1.85f);
        mateo.transform.position = new Vector2(-8.25f, -4.15f - mateo.bounds.min.y);

        Vector2[] puntos = { new Vector2(-5.6f, -3.12f), new Vector2(-1.9f, -1.72f), new Vector2(1.65f, -2.7f) };
        for (int i = 0; i < puntos.Length; i++)
        {
            string[] roles = { "Entrada baja", "Ascensor por peso", "Traslado diagonal" };
            var p = Imagen(roles[i] + " (propuesta estática)", notas.plataformas[i], puntos[i], 15);
            p.transform.localScale = Vector3.one * .86f;
        }

        // El montaje completo es arte: los carros, frenos y cables están dibujados en el PNG.
        var montaje = Imagen("Púlpito ambulante V2 (sin movimiento)", rigV2, new Vector2(5.1f, -1.85f), 22);
        Ancho(montaje, 4.4f);
        var jefe = Imagen("Padre Predicador V2 (solo diseño)", posesV2[2], new Vector2(5.22f, -.85f), 18);
        Alto(jefe, 3.45f);

        var metal = new Color(.23f, .24f, .31f);
        Linea("Riel: acero oscuro", new[] { new Vector2(-9.45f, 3.22f), new Vector2(9.55f, 3.22f) }, .16f, metal, 9);
        Linea("Riel: canto de rodadura", new[] { new Vector2(-9.45f, 3.28f), new Vector2(9.55f, 3.28f) }, .035f, new Color(.7f, .64f, .54f), 10);
        for (int lado = -1; lado <= 1; lado += 2)
            Linea("Soporte izquierdo " + lado, new[] { new Vector2(-9.45f + lado * .12f, -4.15f), new Vector2(-9.45f + lado * .12f, 3.22f) }, .075f, metal, 7);
        for (float y = -4f; y < 3f; y += .65f)
            Linea("Arriostramiento V2 " + y, new[] { new Vector2(-9.57f, y), new Vector2(-9.33f, y + .32f), new Vector2(-9.57f, y + .64f) }, .035f, new Color(.58f, .59f, .64f), 8);
        var pie = Imagen("Pie del riel izquierdo", notas.lateral[4], new Vector2(-9.45f, -4.15f), 8); Ancho(pie, .65f);

        float[] estaciones = { -5.3f, -.3f, 5.1f };
        string[] nombres = { "I / LLAMADO", "II / ECO", "III / RESPUESTA" };
        for (int i = 0; i < estaciones.Length; i++)
        {
            float x = estaciones[i];
            Panel("Tope de estación " + i, new Vector2(x, 3.22f), new Vector2(.11f, .26f), i == 2 ? Crema : metal, 11);
            Panel("Placa de estación " + i, new Vector2(x, 3.97f), new Vector2(2.65f, .4f), Tinta, 90);
            Texto(nombres[i], new Vector2(x - 1.15f, 4.11f), new Vector2(2.4f, .35f), .2f, i == 2 ? Crema : new Color(.8f, .81f, .85f), FontStyles.Bold);
        }

        var guias = Grupo("Guías V2 (ocultar para revisar solo arte)");
        Flecha("Viaje entre paradas", new Vector2(-4.8f, 2.85f), new Vector2(-.85f, 2.85f), Crema, guias);
        Flecha("Subida por peso", puntos[1] + new Vector2(1.1f, -.9f), puntos[1] + new Vector2(1.1f, .05f), Celeste, guias);
        Flecha("Trayecto diagonal", puntos[2] + new Vector2(-.5f, -1.1f), puntos[2] + new Vector2(.65f, -.6f), Celeste, guias);
        Abanico(new Vector2(4.28f, 1.86f), new Vector2(-2.1f, -2.1f), guias);

        // Segunda fuente dibujada: eco de una parada anterior, con aviso de altura.
        var baseEco = Imagen("Base del eco (solo decorado)", notas.lateral[4], new Vector2(-.3f, -4.15f), 12);
        Ancho(baseEco, .8f);
        var eco = Imagen("Parlante de la parada anterior", notas.lateral[2], new Vector2(-.3f, -3.67f), 16);
        eco.transform.localScale = Vector3.one * .95f;
        Flecha("Carril anunciado del eco", new Vector2(-.72f, -3.76f), new Vector2(-7.15f, -3.76f), new Color(1, .6f, .16f, .55f), guias);
        Nota(1, new Vector2(-3.95f, -3.76f), Vector2.left).transform.SetParent(guias, true);
        Cartela("VIAJA / FRENA / ANUNCIA / PREDICA", new Vector2(-5.1f, 1.48f), 8f);
        Pie("TRES PARADAS", "Cada parada cambia el ángulo; primero frena y avisa.", -9.35f);
        Pie("RUTA INTERACTIVA", "Entrada baja, ascensor por peso y traslado diagonal.", -2.95f);
        Pie("PARRY CON HUMOR", "Pierde el versículo, mira el libro al revés y se expone.", 3.45f);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Escenas + NombresV2[0] + ".unity");
    }

    private static void CrearPosesV2()
    {
        CabeceraV2("PADRE PREDICADOR / TRAJE CÓMICO V2", "MISMA CARA · Traje grande, corbata torcida, pantalón de bastilla corta y zapatos enormes · Sin ropa de la fase anterior");
        string[] titulos = { "01 / MUY SOLEMNE", "02 / TOMA AIRE", "03 / SE EMBALA", "04 / ¿DÓNDE IBA?" };
        string[] textos = { "Sonrisa y rasgos reconocibles.\nTraje demasiado grande.", "Libro arriba y cejas levantadas.\nLa corbata empieza a volar.", "Se inclina y predica con todo.\nUn zapato casi pierde apoyo.", "Se queda con el libro al revés.\nGesto propuesto tras el parry." };
        for (int i = 0; i < 4; i++)
        {
            float x = -7.35f + i * 4.9f;
            Panel("Ficha V2 " + i, new Vector2(x, .05f), new Vector2(4.62f, 7.85f), new Color(.11f, .12f, .2f), 0);
            var p = Imagen(titulos[i], posesV2[i], new Vector2(x, -2.3f), 10); Alto(p, 4.65f);
            Texto(titulos[i], new Vector2(x - 2.1f, -2.8f), new Vector2(4.3f, .6f), .25f, Naranja, FontStyles.Bold);
            Texto(textos[i], new Vector2(x - 2.1f, -3.4f), new Vector2(4.25f, .9f), .22f, Crema);
        }
        Pie("MISMA IDENTIDAD", "Nariz larga, orejas, ojos y sonrisa de Padre Pasta.", -9.35f);
        Pie("VESTUARIO NUEVO", "Sin gorra, camiseta deportiva ni zapatillas amarillas.", -2.95f);
        Pie("ACTUACIÓN", "Cuatro estudios de pose; animación aún por definir.", 3.45f);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Escenas + NombresV2[1] + ".unity");
    }
}
