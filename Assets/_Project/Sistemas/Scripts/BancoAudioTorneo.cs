using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Banco central de efectos de sonido y música procedural para combate, proyectiles,
/// movimientos del jugador, enemigos menores, jefes y menús.
/// </summary>
internal static class BancoAudioTorneo
{
    private const int Hz = 22050;
    private static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private static AudioSource fuenteGlobal;
    private static AudioSource fuenteMusicaMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        cache.Clear();
        fuenteGlobal = null;
        fuenteMusicaMenu = null;
    }

    internal static AudioClip DisparoJugador => Obtener("DisparoJugador", .11f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(960f, 320f, t / d) * t) +
         .3f * Mathf.Sin(4 * Mathf.PI * Mathf.Lerp(960f, 320f, t / d) * t)) *
        Mathf.Exp(-t * 28f) * Mathf.Min(1f, t * 400f) * .32f);

    internal static AudioClip GolpeJefe => Obtener("GolpeJefe", .09f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(240f, 75f, t / d) * t) * .55f +
         Ruido(t) * .28f * Mathf.Exp(-t * 45f)) *
        Mathf.Exp(-t * 24f) * Mathf.Min(1f, t * 500f) * .45f);

    internal static AudioClip GolpeJugador => Obtener("GolpeJugador", .18f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(190f, 58f, t / d) * t) * .7f +
         Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 110f * t)) * .15f +
         Ruido(t) * .25f * Mathf.Exp(-t * 25f)) *
        Mathf.Exp(-t * 14f) * Mathf.Min(1f, t * 350f) * .52f);

    internal static AudioClip Salto => Obtener("Salto", .12f, (t, d) =>
        Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(290f, 620f, Mathf.Sqrt(t / d)) * t) *
        Mathf.Exp(-t * 16f) * Mathf.Min(1f, t * 300f) * .30f);

    internal static AudioClip DobleSalto => Obtener("DobleSalto", .13f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(450f, 920f, Mathf.Sqrt(t / d)) * t) +
         .25f * Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(680f, 1300f, t / d) * t)) *
        Mathf.Exp(-t * 18f) * Mathf.Min(1f, t * 320f) * .28f);

    internal static AudioClip Agachar => Obtener("Agachar", .07f, (t, d) =>
        Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(145f, 75f, t / d) * t) *
        Mathf.Exp(-t * 36f) * Mathf.Min(1f, t * 400f) * .24f);

    internal static AudioClip Dash => Obtener("Dash", .15f, (t, d) =>
        (Ruido(t) * .45f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(540f, 180f, t / d) * t) * .35f) *
        Mathf.Sin(Mathf.PI * (t / d)) * Mathf.Exp(-t * 11f) * .36f);

    internal static AudioClip ParryIntento => Obtener("ParryIntento", .09f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * 1080f * t) + .35f * Mathf.Sin(2 * Mathf.PI * 1620f * t)) *
        Mathf.Exp(-t * 32f) * Mathf.Min(1f, t * 600f) * .28f);

    internal static AudioClip ParryExito => Obtener("ParryExito", .22f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * 880f * t) + .6f * Mathf.Sin(2 * Mathf.PI * 1318.5f * t)) *
        Mathf.Exp(-t * 12f) * Mathf.Min(1f, t * 500f) * .35f);

    internal static AudioClip ParryPerfecto => Obtener("ParryPerfecto", .32f, (t, d) =>
    {
        float f = t < .07f ? 880f : t < .14f ? 1108.73f : 1318.51f;
        return (Mathf.Sin(2 * Mathf.PI * f * t) + .4f * Mathf.Sin(4 * Mathf.PI * f * t)) *
               Mathf.Exp(-t * 8f) * Mathf.Min(1f, t * 500f) * .36f;
    });

    internal static AudioClip MocoLanzamiento => Obtener("MocoLanzamiento", .16f, (t, d) =>
    {
        float f = 220f + Mathf.Sin(t * 95f) * 85f + (t / d) * 140f;
        return (Mathf.Sin(2 * Mathf.PI * f * t) * .6f + Ruido(t) * .25f) *
               Mathf.Exp(-t * 15f) * Mathf.Min(1f, t * 250f) * .34f;
    });

    internal static AudioClip MocoImpacto => Obtener("MocoImpacto", .14f, (t, d) =>
        (Ruido(t) * .55f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(260f, 95f, t / d) * t) * .45f) *
        Mathf.Exp(-t * 22f) * Mathf.Min(1f, t * 400f) * .36f);

    internal static AudioClip NotaLanzamiento => Obtener("NotaLanzamiento", .14f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(587.33f, 880f, t / d) * t) * .65f +
         .35f * Mathf.Sin(4 * Mathf.PI * 587.33f * t)) *
        Mathf.Exp(-t * 18f) * Mathf.Min(1f, t * 350f) * .25f);

    internal static AudioClip CellDisparo => Obtener("CellDisparo", .12f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(1320f, 480f, t / d) * t) +
         .3f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(660f, 240f, t / d) * t))) *
        Mathf.Exp(-t * 24f) * Mathf.Min(1f, t * 450f) * .26f);

    internal static AudioClip CellCarga => Obtener("CellCarga", .18f, (t, d) =>
        (Ruido(t) * .35f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(320f, 640f, t / d) * t) * .45f) *
        Mathf.Exp(-t * 12f) * Mathf.Min(1f, t * 300f) * .28f);

    internal static AudioClip CellMuerte => Obtener("CellMuerte", .18f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(480f, 110f, t / d) * t) * .55f + Ruido(t) * .4f) *
        Mathf.Exp(-t * 18f) * Mathf.Min(1f, t * 400f) * .36f);

    internal static AudioClip DronDisparo => Obtener("DronDisparo", .13f, (t, d) =>
    {
        float f = Mathf.Lerp(820f, 360f, t / d);
        return (Mathf.Sin(2 * Mathf.PI * f * t) * .6f + Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * .22f) *
               Mathf.Exp(-t * 22f) * Mathf.Min(1f, t * 450f) * .28f;
    });

    internal static AudioClip DronDestruido => Obtener("DronDestruido", .28f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(540f, 80f, t / d) * t) * .5f + Ruido(t) * .5f) *
        Mathf.Exp(-t * 10f) * Mathf.Min(1f, t * 400f) * .40f);

    internal static AudioClip RobotMisil => Obtener("RobotMisil", .24f, (t, d) =>
        (Ruido(t) * .45f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(210f, 590f, t / d) * t) * .5f) *
        Mathf.Exp(-t * 9f) * Mathf.Min(1f, t * 220f) * .36f);

    internal static AudioClip RobotRayo => Obtener("RobotRayo", .35f, (t, d) =>
    {
        float f = 180f + Mathf.Sin(t * 60f) * 35f;
        return (Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * .3f +
                Mathf.Sin(2 * Mathf.PI * f * 2f * t) * .45f + Ruido(t) * .25f) *
               Mathf.Exp(-t * 5.5f) * Mathf.Min(1f, t * 200f) * .38f;
    });

    internal static AudioClip RobotExplosion => Obtener("RobotExplosion", .40f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(130f, 36f, t / d) * t) * .7f + Ruido(t) * .6f) *
        Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 450f) * .48f);

    internal static AudioClip DiddyEmbestidaAviso => Obtener("DiddyEmbestidaAviso", .26f, (t, d) =>
    {
        float f = Mathf.PingPong(t * 14f, 1f) > .5f ? 780f : 580f;
        return Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 5f) * Mathf.Min(1f, t * 300f) * .32f;
    });

    internal static AudioClip DiddyAvisoFlashes => Obtener("DiddyAvisoFlashes", .24f, (t, d) =>
    {
        float pulso = t < .075f ? t : t > .12f && t < .195f ? t - .12f : -1;
        return pulso < 0 ? 0 : Mathf.Sin(2 * Mathf.PI * 1160f * pulso) * Mathf.Sin(Mathf.PI * pulso / .075f) * .28f;
    });
    internal static AudioClip DiddyAvisoFlotador => Obtener("DiddyAvisoFlotador", .32f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * (440f * t + 360f * t * t)) + .2f * Mathf.Sin(2 * Mathf.PI * 880f * t)) *
        Mathf.Sin(Mathf.PI * t / d) * .25f);
    internal static AudioClip DiddyAvisoOla => Obtener("DiddyAvisoOla", .48f, (t, d) =>
        (Ruido(t) * .5f + Mathf.Sin(2 * Mathf.PI * (150f * t - 70f * t * t)) * .6f) *
        Mathf.Sin(Mathf.PI * t / d) * .30f);
    internal static AudioClip DiddyEscudo => Obtener("DiddyEscudo", .15f, (t, d) =>
        (Mathf.Sin(2 * Mathf.PI * 1380f * t) + .4f * Mathf.Sin(2 * Mathf.PI * 2070f * t)) *
        Mathf.Exp(-t * 27f) * Mathf.Min(1, t * 400) * .22f);

    internal static AudioClip VidaExtra => Obtener("VidaExtra", .44f, (t, d) =>
    {
        float f = t < .10f ? 523.25f : t < .20f ? 659.25f : t < .30f ? 783.99f : 1046.50f;
        return (Mathf.Sin(2 * Mathf.PI * f * t) + .25f * Mathf.Sin(4 * Mathf.PI * f * t)) *
               Mathf.Exp(-Mathf.Max(0f, t - .28f) * 9f) * Mathf.Min(1f, t * 350f) * .36f;
    });

    internal static AudioClip MusicaMenu() => Obtener("MusicaMenu", (60f / 124f) * 16f, (t, d) =>
        SintetizarBucleArcade(t, d, 124f, new[] { 45, 48, 52, 43 },
            new[] { 69, 0, 72, 76, 0, 72, 74, 72, 69, 0, 67, 69, 72, 0, 76, 74 }, .16f));

    internal static AudioClip MusicaPadrePasta() => Obtener("MusicaPadrePasta", (60f / 128f) * 16f, (t, d) =>
        SintetizarBucleArcade(t, d, 128f, new[] { 48, 53, 55, 50 },
            new[] { 72, 75, 79, 0, 77, 75, 72, 0, 74, 77, 81, 0, 79, 77, 74, 72 }, .17f));

    internal static AudioClip MusicaDiddy(bool robot) => Obtener(robot ? "MusicaDiddyRobot" : "MusicaDiddy",
        (60f / (robot ? 142f : 132f)) * 16f, (t, d) =>
            robot
                ? SintetizarBucleArcade(t, d, 142f, new[] { 40, 43, 45, 42 },
                    new[] { 64, 67, 71, 76, 74, 71, 67, 64, 67, 71, 74, 79, 76, 74, 71, 69 }, .18f)
                : SintetizarBucleArcade(t, d, 132f, new[] { 46, 50, 53, 48 },
                    new[] { 70, 0, 74, 77, 79, 0, 77, 74, 72, 0, 75, 79, 77, 74, 72, 70 }, .17f));

    private static float SintetizarBucleArcade(float t, float d, float bpm, int[] raices, int[] melodia, float ganancia)
    {
        float beat = 60f / bpm;
        float b = t / beat;
        int pulso = (int)b;
        float f = b - pulso;
        int raiz = raices[(pulso / 4) % raices.Length];
        float salida = 0f;

        // Bajo arcade pulsante
        float fBajo = MidiHz(raiz - 12);
        salida += .34f * (Mathf.Sin(2 * Mathf.PI * fBajo * t) + .25f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * fBajo * t))) *
                  Mathf.Exp(-f * 5.5f) * Mathf.Min(1f, f * 50f);

        // Bombo y caja rítmica
        if (pulso % 2 == 0)
            salida += .32f * Mathf.Sin(2 * Mathf.PI * (52f * f * beat + 4f * (1f - Mathf.Exp(-f * 20f)))) * Mathf.Exp(-f * 15f);
        else
            salida += .14f * Ruido(t) * Mathf.Exp(-f * 18f);

        float hihat = (b * 2f) - Mathf.Floor(b * 2f);
        salida += .05f * Ruido(t * 1.3f) * Mathf.Exp(-hihat * 34f);

        // Melodía principal
        int nota = melodia[((int)(b * 2f)) % melodia.Length];
        if (nota > 0)
        {
            float fm = (b * 2f) - Mathf.Floor(b * 2f);
            float hzNota = MidiHz(nota);
            salida += .16f * (Mathf.Sin(2 * Mathf.PI * hzNota * t) + .22f * Mathf.Sin(4 * Mathf.PI * hzNota * t)) *
                      Mathf.Exp(-fm * 4.5f) * Mathf.Min(1f, fm * 60f);
        }

        float bordeFin = Mathf.Clamp01((d - t) * 40f);
        return salida * ganancia * Mathf.Min(1f, t * 40f) * bordeFin;
    }

    internal static void Reproducir(AudioClip clip, float volumen = .45f, float pitchMin = .96f, float pitchMax = 1.04f)
    {
        if (clip == null || !Application.isPlaying) return;
        if (fuenteGlobal == null)
        {
            var go = new GameObject("AudioGlobalTorneo");
            UnityEngine.Object.DontDestroyOnLoad(go);
            fuenteGlobal = go.AddComponent<AudioSource>();
            fuenteGlobal.playOnAwake = false;
            fuenteGlobal.spatialBlend = 0f;
        }
        fuenteGlobal.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
        fuenteGlobal.PlayOneShot(clip, volumen);
    }

    internal static void AsegurarMusicaMenu(AudioClip clip, float volumen = .22f)
    {
        if (!Application.isPlaying) return;
        if (fuenteMusicaMenu == null)
        {
            var go = new GameObject("MusicaMenusTorneo");
            UnityEngine.Object.DontDestroyOnLoad(go);
            fuenteMusicaMenu = go.AddComponent<AudioSource>();
            fuenteMusicaMenu.playOnAwake = false;
            fuenteMusicaMenu.loop = true;
            fuenteMusicaMenu.spatialBlend = 0f;
        }
        if (fuenteMusicaMenu.clip != clip)
        {
            fuenteMusicaMenu.clip = clip;
            fuenteMusicaMenu.volume = volumen;
            if (clip != null) fuenteMusicaMenu.Play();
        }
        else if (!fuenteMusicaMenu.isPlaying && clip != null)
        {
            fuenteMusicaMenu.volume = volumen;
            fuenteMusicaMenu.Play();
        }
    }

    internal static void DetenerMusicaMenu()
    {
        if (fuenteMusicaMenu != null && fuenteMusicaMenu.isPlaying)
            fuenteMusicaMenu.Stop();
    }

    private static AudioClip Obtener(string nombre, float duracion, Func<float, float, float> generador)
    {
        if (cache.TryGetValue(nombre, out AudioClip existente) && existente != null) return existente;
        int muestras = Mathf.Max(256, Mathf.CeilToInt(Hz * duracion));
        var datos = new float[muestras];
        for (int i = 0; i < muestras; i++)
        {
            float t = (float)i / Hz;
            datos[i] = Mathf.Clamp(generador(t, duracion), -.95f, .95f);
        }
        var clip = AudioClip.Create("SFX_" + nombre, muestras, 1, Hz, false);
        clip.SetData(datos, 0);
        cache[nombre] = clip;
        return clip;
    }

    private static float MidiHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    private static float Ruido(float t)
    {
        float n = Mathf.Sin(Mathf.Floor(t * Hz) * 12.9898f) * 43758.5453f;
        return (n - Mathf.Floor(n)) * 2f - 1f;
    }
}
