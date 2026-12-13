using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class PrepararEspectaculoPredicadorV4
{
    internal static Sprite[] ImportarDesenlace()
    {
        const string ruta = "Assets/_Project/Jefes/PadrePasta/Fase2Predicador/Sprites/Predicador_DesenlaceV4.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 210; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None; ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Uncompressed; ti.filterMode = FilterMode.Bilinear;
        var ajustes = new TextureImporterSettings(); ti.ReadTextureSettings(ajustes);
        ajustes.spriteMeshType = SpriteMeshType.FullRect; ajustes.spriteGenerateFallbackPhysicsShape = false; ti.SetTextureSettings(ajustes);
#pragma warning disable 618
        ti.spritesheet = Enumerable.Range(0, 3).Select(i => new SpriteMetaData {
            name = "Desenlace_" + i, rect = new Rect(i * 512, 80, 512, 800), alignment = 9, pivot = new Vector2(.5f, .035f)
        }).ToArray();
#pragma warning restore 618
        ti.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }

    internal static void Audio(RecursosPadrePredicador datos)
    {
        const string dir = "Assets/_Project/Jefes/PadrePasta/Fase2Predicador/Audio/";
        Directory.CreateDirectory(dir);
        // Motivos breves de órgano y percusión de micrófono; sin voces ni muestras externas.
        datos.avisoAmen = Crear("Amen_DosCompases", .65, t => Campana(t, 392) + Campana(t - .24, 523.25));
        datos.avisoCortina = Crear("Cortina_Acorde", .7, t => .45 * (Campana(t, 261.63) + Campana(t, 329.63) + Campana(t, 392)));
        datos.avisoEco = Crear("Eco_Respuesta", .65, t => Campana(t, 659.25) * .65 + Campana(t - .22, 493.88) * .8);
        datos.cierreComico = Crear("FinDelSermon", 3.8, t => Campana(t, 523.25) + Campana(t - .18, 440) + Campana(t - .36, 349.23) +
            .6 * Campana(t - 1.35, 185) + .7 * (Campana(t - 2.7, 261.63) + Campana(t - 2.7, 329.63)));

        AudioClip Crear(string nombre, double duracion, Func<double, double> onda)
        {
            string ruta = dir + nombre + ".wav";
            if (!File.Exists(ruta))
            {
                const int frecuencia = 24000; int n = (int)(duracion * frecuencia);
                using (var w = new BinaryWriter(File.Create(ruta)))
                {
                    w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2);
                    w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                    w.Write(frecuencia); w.Write(frecuencia * 2); w.Write((short)2); w.Write((short)16);
                    w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                    for (int i = 0; i < n; i++) w.Write((short)(Math.Clamp(onda(i / (double)frecuencia), -.95, .95) * 21000));
                }
                AssetDatabase.ImportAsset(ruta);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
        }
    }
    private static double Campana(double t, double hz)
    {
        if (t < 0 || t > .65) return 0;
        double ataque = Math.Min(1, t * 400), cola = Math.Exp(-t * 9);
        return .35 * ataque * cola * (Math.Sin(2 * Math.PI * hz * t) + .28 * Math.Sin(4 * Math.PI * hz * t) + .12 * Math.Sin(6 * Math.PI * hz * t));
    }
}
