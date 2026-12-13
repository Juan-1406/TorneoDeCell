using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class PrepararPrologoComic
{
    private const string Ruta = "Assets/_Project/Resources/PrologoTorneoCell.asset";
    [MenuItem("Torneo/Configurar prólogo de cómic")]
    public static void Run()
    {
        var comic = AssetDatabase.LoadAssetAtPath<ComicNarrativo>(Ruta);
        if (comic == null) { comic = ScriptableObject.CreateInstance<ComicNarrativo>(); AssetDatabase.CreateAsset(comic, Ruta); }
        comic.identificador = "prologo-torneo-cell-v1";
        comic.fundido = .2f;
        comic.sonidoRevelar = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Interfaz/MenuPrincipal/Audio/Papel.wav");
        comic.volumen = .08f;
        Texture2D Imagen(int n)
        {
            string ruta = $"Assets/_Project/Narrativa/Prologo/Imagenes/{n}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(ruta);
            if (importer == null) throw new FileNotFoundException(ruta);
            importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048; importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }
        Vector2 P(float x, float y) => new Vector2(x / 1672f, 1f - y / 941f);
        ComicNarrativo.Vineta V(string nombre, float segundos, params Vector2[] puntos) =>
            new ComicNarrativo.Vineta { nombre = nombre, segundos = segundos, region = puntos };
        ComicNarrativo.Vineta Fila(string nombre, float segundos, float arriba, float abajo) =>
            V(nombre, segundos, P(0, arriba), P(1672, arriba), P(1672, abajo), P(0, abajo));
        comic.paginas = new[] {
            new ComicNarrativo.Pagina { imagen = Imagen(1), vinetas = new[] {
                Fila("El torneo clandestino", 6.75f, 0, 342),
                V("Mateo descubre el torneo", 4.5f, P(0,342),P(860,342),P(826,633),P(0,633)),
                V("Bienvenida de JBL", 6f, P(860,342),P(1672,342),P(1672,633),P(826,633)),
                V("Diddy detrás del negocio", 4.5f, P(0,633),P(919,633),P(921,941),P(0,941)),
                V("Mateo a punto de descubrirlo", 3.75f, P(919,633),P(1672,633),P(1672,941),P(921,941)) } },
            new ComicNarrativo.Pagina { imagen = Imagen(2), vinetas = new[] {
                Fila("Diddy dirige las apuestas",6.75f,0,255),Fila("Renato mantiene el orden",4.5f,255,508),
                Fila("Padre Pasta atrae al público",4.5f,508,723),Fila("JBL conduce el evento",4.5f,723,941) } },
            new ComicNarrativo.Pagina { imagen = Imagen(3), vinetas = new[] {
                Fila("La gente apuesta y pierde",5.25f,0,316),
                V("Más ruido y apuestas",5.25f,P(0,316),P(859,316),P(829,610),P(0,610)),
                V("Mateo cuestiona el negocio",3.75f,P(859,316),P(1672,316),P(1672,610),P(829,610)),
                V("La primera barrera: Renato",6.75f,P(0,610),P(941,610),P(888,941),P(0,941)),
                V("La siguiente barrera: Padre Pasta",3.75f,P(941,610),P(1672,610),P(1672,941),P(888,941)) } },
            new ComicNarrativo.Pagina { imagen = Imagen(4), vinetas = new[] {
                Fila("Diddy desafía a Mateo",6f,0,303),
                V("Primero Renato Puentes",5.25f,P(0,303),P(885,303),P(854,570),P(0,570)),
                V("Después Padre Pasta",3.75f,P(885,303),P(1672,303),P(1672,570),P(854,570)),
                V("La decisión de Mateo",4.5f,P(0,570),P(630,570),P(606,941),P(0,941)),
                V("Comienza la misión",6.75f,P(630,570),P(1672,570),P(1672,941),P(606,941)) } }
        };
        EditorUtility.SetDirty(comic); AssetDatabase.SaveAssets();
        Debug.Log("Prólogo configurado: cuatro PNG originales, 19 regiones y tiempos individuales. No se modificó ninguna escena.");
    }
    [MenuItem("Torneo/Prólogo/Reproducir de prueba (Play Mode)")]
    public static void ReproducirPrueba()
    {
        var menu = UnityEngine.Object.FindFirstObjectByType<MenuAfiche>();
        if (menu != null) menu.ProbarPrologo();
    }
    [MenuItem("Torneo/Prólogo/Reproducir de prueba (Play Mode)", true)]
    private static bool PuedeProbar() => EditorApplication.isPlaying &&
        UnityEngine.Object.FindFirstObjectByType<MenuAfiche>() is MenuAfiche menu && !menu.EnTransicion;

    [MenuItem("Torneo/Prólogo/Consultar estado guardado")]
    public static void ConsultarEstado()
    {
        var comic = AssetDatabase.LoadAssetAtPath<ComicNarrativo>(Ruta);
        Debug.Log(comic == null ? "Falta PrologoTorneoCell." :
            $"Prólogo: configurado={comic.Valido}, visto={comic.Visto}. Usa Reproducir de prueba en Play Mode para verlo sin alterar el progreso.");
    }
    [MenuItem("Torneo/Prólogo/Reiniciar estado visto (sólo prólogo)")]
    public static void ReiniciarVisto()
    {
        var comic = AssetDatabase.LoadAssetAtPath<ComicNarrativo>(Ruta);
        if (comic != null) comic.ReiniciarVisto();
        Debug.Log("Prólogo disponible de nuevo al pulsar Jugar; progreso de combate intacto.");
    }
}
