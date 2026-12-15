using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarVocesJefes
{
    private const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run() => Ejecutar("Logs/VocesJefes", Pruebas);
    private static bool Decir(VocesCombateJefe voces, MomentoVozJefe momento) =>
        (bool)typeof(VocesCombateJefe).GetMethod("Reproducir", F).Invoke(voces, new object[] { momento });
    private static AudioSource Fuente(VocesCombateJefe voces) =>
        (AudioSource)typeof(VocesCombateJefe).GetField("fuente", F).GetValue(voces);
    private static void Detener(VocesCombateJefe voces) =>
        typeof(VocesCombateJefe).GetMethod("Detener", F).Invoke(voces, null);

    private static IEnumerator Hasta(Func<bool> condicion, string mensaje)
    {
        float fin = Time.realtimeSinceStartup + 18f;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), mensaje);
    }

    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();
        var renato = Resources.Load<RecursosVocesJefe>("VocesJefes/VocesRenato");
        var padre = Resources.Load<RecursosVocesJefe>("VocesJefes/VocesPadrePasta");
        Check(renato != null && padre != null, "Ambos repertorios se cargan desde Resources para las builds.");
        var clips = renato.frases.Concat(padre.frases).SelectMany(f => f.clips).Distinct().ToArray();
        Check(clips.Length == 4 && clips.All(c => c != null), "Los cuatro audios del ZIP están referenciados.");
        foreach (var clip in clips)
        {
            clip.LoadAudioData();
            yield return Hasta(() => clip.loadState == AudioDataLoadState.Loaded, "Audio importado: " + clip.name);
            var muestras = new float[clip.samples * clip.channels];
            Check(clip.length > .1f && clip.GetData(muestras, 0) && muestras.Any(v => Mathf.Abs(v) > .005f),
                "El clip contiene sonido decodificable: " + clip.name);
            File.AppendAllText("Logs/VocesJefes/Clips.txt", $"{clip.name}: {clip.length:F3}s, {clip.channels} canal, pico {muestras.Max(v => Mathf.Abs(v)):F3}\n");
        }

        var objeto = new GameObject("Prueba de pausas y repetición", typeof(Health), typeof(VocesCombateJefe));
        var voces = objeto.GetComponent<VocesCombateJefe>();
        typeof(VocesCombateJefe).GetField("repertorio", F).SetValue(voces, padre);
        Check(Decir(voces, MomentoVozJefe.Entrada), "Padre Pasta inicia su Paaa.");
        var fuente = Fuente(voces);
        yield return new WaitForSeconds(.12f);
        Check(fuente.isPlaying && fuente.pitch == 1f && fuente.spatialBlend == 0f,
            "La voz suena en una fuente propia, con el tono original y en 2D.");
        Check(!Decir(voces, MomentoVozJefe.AtaquePotente), "Un ataque no superpone otra voz.");
        SesionJuego.EnPausa = true; Time.timeScale = 0;
        yield return null; yield return null;
        int muestraPausa = fuente.timeSamples;
        yield return new WaitForSecondsRealtime(.25f);
        Check(!fuente.isPlaying && fuente.timeSamples == muestraPausa && !Decir(voces, MomentoVozJefe.Entrada),
            "La pausa congela la voz y bloquea nuevos clips.");
        SesionJuego.EnPausa = false; Time.timeScale = 1;
        yield return null;
        yield return new WaitForSeconds(.12f);
        Check(fuente.isPlaying && fuente.timeSamples > muestraPausa, "Continuar reanuda la misma frase.");
        Detener(voces);
        Time.timeScale = 20;
        yield return new WaitForSeconds(padre.silencioEntreFrases + fuente.clip.length + .2f);
        Check(!Decir(voces, MomentoVozJefe.Entrada), "El mismo Paaa mantiene su recarga aunque cambie de evento.");
        yield return new WaitForSeconds(25f);
        Time.timeScale = 1;
        Check(Decir(voces, MomentoVozJefe.Entrada), "Paaa vuelve a estar disponible después del descanso.");
        voces.enabled = false;
        Check(!fuente.isPlaying, "Desactivar el componente termina la voz.");
        voces.enabled = true;
        Check(!Decir(voces, MomentoVozJefe.Entrada), "Reactivar no reinicia la recarga del clip.");
        Object.Destroy(objeto);
        yield return null;

        SesionJuego.Reiniciar();
        PermitirReintento("Level2_PadrePasta");
        SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        var jefePadre = Object.FindFirstObjectByType<PadrePasta>();
        voces = jefePadre.GetComponent<VocesCombateJefe>();
        Check(voces != null && Fuente(voces).clip == padre.frases[0].clips[0],
            "La escena real de Padre Pasta reproduce Paaa al empezar.");
        GameObject.FindGameObjectWithTag("Player").GetComponent<Health>().Invulnerable = true;
        var efectosPadre = (AudioSource)typeof(PadrePasta).GetField("audioAtaques", F).GetValue(jefePadre);
        yield return Hasta(() => efectosPadre.isPlaying,
            "La primera ráfaga del muelle tiene sonido propio durante la recarga de Paaa.");
        jefePadre.GetComponent<Health>().RecibirDanio(100000);
        yield return null;
        Check(!Fuente(voces).isPlaying && !efectosPadre.isPlaying,
            "Cambiar a Predicador detiene tanto la voz como la descarga de la primera barra.");
        yield return Hasta(() => jefePadre.GetComponent<Health>().VidaActual > 0,
            "La segunda barra de Padre Pasta se inicia con las voces integradas.");
        yield return Hasta(() => efectosPadre.isPlaying && Bullet.Activas.Any(),
            "El primer amén del Predicador suena al viajar sus notas.");

        SesionJuego.Reiniciar();
        PermitirReintento("Level1_Renato");
        SceneManager.LoadScene("Level1_Renato");
        yield return null; yield return null;
        var jefeRenato = Object.FindFirstObjectByType<BossController>();
        voces = jefeRenato.GetComponent<VocesCombateJefe>();
        Check(voces != null && !Decir(voces, MomentoVozJefe.Acierto),
            "Renato guarda silencio durante las oleadas y la presentación.");
        var primeraCine = Object.FindFirstObjectByType<CinematicaRenato>();
        yield return Hasta(() => Fuente(voces).clip != null, "La primera aparición activa una frase durante la cinemática.");
        Check(primeraCine.EnCurso && Fuente(voces).clip.name == "QueriToo",
            "QueriToo acompaña la primera aparición en el mirador.");
        primeraCine.Omitir();
        yield return null; yield return null;
        Check(!Fuente(voces).isPlaying, "Omitir la presentación detiene su voz.");

        SesionJuego.Reiniciar();
        PermitirReintento("Level1_Renato");
        SesionJuego.GuardarProgresoOleadas("Level1_Renato", 3);
        SceneManager.LoadScene("Level1_Renato");
        yield return null; yield return null;
        var cine = Object.FindFirstObjectByType<CinematicaRenato>();
        GameObject.FindGameObjectWithTag("Player").GetComponent<Health>().Invulnerable = true;
        yield return Hasta(() => cine.EnCurso, "La entrada de Renato está disponible.");
        cine.Omitir();
        jefeRenato = Object.FindFirstObjectByType<BossController>();
        voces = jefeRenato.GetComponent<VocesCombateJefe>();
        yield return Hasta(() => !cine.EnCurso && jefeRenato.enabled, "La entrada devuelve el control al combate.");
        jefeRenato.GetComponent<Health>().RecibirDanio(1);
        Check(Fuente(voces).clip != null && Fuente(voces).clip.name == "Miau",
            "Un golpe no letal activa la reacción Miau en el instante del daño.");
        jefeRenato.GetComponent<Health>().RecibirDanio(100000);
        yield return null;
        Check(!Fuente(voces).isPlaying, "La transformación de Renato corta el audio del combate anterior.");
        yield return Hasta(() => jefeRenato.GetComponent<Health>().VidaActual > 0,
            "La segunda barra de Renato se inicia correctamente.");
        yield return Hasta(() => Fuente(voces).clip != null && Fuente(voces).clip.name == "QueriToo" && Fuente(voces).isPlaying,
            "El lanzamiento real del gigante activa QueriToo.");
        var segunda = jefeRenato.GetComponent<SegundaFaseRenato>();
        typeof(SegundaFaseRenato).GetMethod("RecibirEnergiaDevuelta", F).Invoke(segunda, new object[] { 100000 });
        yield return Hasta(() => Fuente(voces).clip != null && Fuente(voces).clip.name == "Miau" && Fuente(voces).isPlaying,
            "La pose abatida reproduce Miau con prioridad sobre el ataque y la recarga.");
        Check(jefeRenato.GetComponent<Health>().VidaActual == 0, "La frase de derrota puede sonar con la barra agotada.");

        SesionJuego.Reiniciar();
        PermitirReintento("Level3_Diddy");
        SceneManager.LoadScene("Level3_Diddy");
        yield return null; yield return null;
        var diddy = Object.FindFirstObjectByType<DiddyGonzalez>();
        diddy.StopAllCoroutines();
        var efectosDiddy = (AudioSource)typeof(DiddyGonzalez).GetField("audioEfectos", F).GetValue(diddy);
        efectosDiddy.Stop();
        var objetoLanzado = typeof(DiddyGonzalez).GetMethod("Objeto", F).Invoke(diddy,
            new object[] { new Vector2(0, 2), Vector2.right * 6f, 3, false, 6f, .65f });
        Check(objetoLanzado is Bullet && efectosDiddy.isPlaying,
            "Los lanzamientos de utilería de Diddy reproducen un efecto desde su fuente de combate.");
    }
}
