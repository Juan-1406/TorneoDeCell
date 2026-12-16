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
    public static void AtaquesNuevos() => Ejecutar("Logs/RenatoYPadre", PruebasAtaquesNuevos);
    private static bool Decir(VocesCombateJefe voces, MomentoVozJefe momento) =>
        (bool)typeof(VocesCombateJefe).GetMethod("Reproducir", F).Invoke(voces, new object[] { momento });
    private static AudioSource Fuente(VocesCombateJefe voces) =>
        (AudioSource)typeof(VocesCombateJefe).GetField("fuente", F).GetValue(voces);
    private static void Detener(VocesCombateJefe voces) =>
        typeof(VocesCombateJefe).GetMethod("Detener", F).Invoke(voces, null);
    private static AudioSource Musica(MonoBehaviour jefe) =>
        (AudioSource)jefe.GetType().GetField("audioMusica", F).GetValue(jefe);
    private static bool TemaActivo(AudioSource fuente, string nombre) =>
        fuente.clip != null && fuente.clip.name == nombre && fuente.isPlaying && fuente.loop && fuente.pitch == 1f && fuente.timeSamples > 0;

    private static IEnumerator Hasta(Func<bool> condicion, string mensaje)
    {
        float fin = Time.realtimeSinceStartup + 18f;
        while (!condicion() && Time.realtimeSinceStartup < fin) yield return null;
        Check(condicion(), mensaje);
    }

    private static IEnumerator PruebasAtaquesNuevos()
    {
        yield return ProbarPrimeraAparicion();
        SesionJuego.Reiniciar();
        PermitirReintento("Level1_Renato");
        SesionJuego.GuardarProgresoOleadas("Level1_Renato", 3);
        SceneManager.LoadScene("Level1_Renato");
        yield return null; yield return null;
        var cine = Object.FindFirstObjectByType<CinematicaRenato>();
        var jugador = GameObject.FindGameObjectWithTag("Player");
        jugador.GetComponent<Health>().Invulnerable = true;
        yield return Hasta(() => cine.EnCurso, "Renato llega al combate.");
        var jefe = Object.FindFirstObjectByType<BossController>();
        var vocesRenato = jefe.GetComponent<VocesCombateJefe>();
        var vozRenato = Fuente(vocesRenato);
        yield return Hasta(() => vozRenato.isPlaying && vozRenato.clip.name == "QueriToo",
            "Renato dice Queri too en la entrada después de los Cells.");
        yield return Hasta(() => vozRenato.isPlaying && vozRenato.clip.name == "RisaTrasLosCells",
            "La risa adjunta suena después de Queri too.");
        yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Dialogo, "Aparece el diálogo posterior a los Cells.");
        yield return ConfirmarDialogo(cine);
        yield return Hasta(() => !cine.EnCurso && jefe.enabled, "La primera barra de Renato está activa.");
        Check(!vozRenato.isPlaying, "La cinemática deja sonar la risa antes de devolver el control.");
        var objetivo = typeof(BossController).GetField("objetivo", F);
        yield return Hasta(() => (Transform)objetivo.GetValue(jefe) == jugador.transform, "Renato tiene a Mateo como objetivo.");
        jefe.StopAllCoroutines();
        var efectos = jefe.GetComponent<EfectosRenatoFinal>();
        var recursos = Resources.Load<RecursosRenatoFinal>("RenatoFinal");
        var musica = (AudioSource)typeof(EfectosRenatoFinal).GetField("musica", F).GetValue(efectos);
        Check(musica.isPlaying && musica.loop && musica.clip == recursos.musicaCombate,
            "La primera barra arranca con el tema de combate en bucle.");
        int impactosAntes = efectos.ImpactosEmitidos;
        jefe.StartCoroutine((IEnumerator)typeof(BossController).GetMethod("DarManotazo", F).Invoke(jefe, null));
        Check(!vozRenato.isPlaying, "La preparación del manotazo todavía no dispara la frase.");
        yield return Hasta(() => efectos.ImpactosEmitidos > impactosAntes, "La mano toca la cancha.");
        Check(vozRenato.isPlaying && vozRenato.clip.name == "MeRioToaLaNocheCorto",
            "Me río toa la noxe suena con el impacto del manotazo.");
        yield return new WaitForSeconds(.6f);

        var burbuja = jefe.GetComponentsInChildren<AtaqueNasalRenato>(true).Single(a =>
            (AtaqueNasalRenato.Tipo)typeof(AtaqueNasalRenato).GetField("tipo", F).GetValue(a) == AtaqueNasalRenato.Tipo.Burbuja);
        foreach (var clip in new[] { recursos.carraspeo, recursos.escupitajo })
        {
            Check(clip != null && clip.samples > 0, "El efecto de Renato está referenciado e importado.");
            clip.LoadAudioData();
            yield return Hasta(() => clip.loadState == AudioDataLoadState.Loaded, "Audio cargado: " + clip.name);
            var muestras = new float[clip.samples * clip.channels];
            Check(clip.GetData(muestras, 0) && muestras.Any(v => Mathf.Abs(v) > .005f), "El audio se decodifica: " + clip.name);
        }
        var ultimo = typeof(EfectosRenatoFinal).GetProperty("UltimoSonido", F);
        jefe.StartCoroutine(burbuja.Ejecutar(jugador.transform));
        Check((AudioClip)ultimo.GetValue(efectos) == recursos.carraspeo && !Bullet.Activas.Any(),
            "Renato carraspea durante la preparación.");
        yield return Hasta(() => (AudioClip)ultimo.GetValue(efectos) == recursos.escupitajo && Bullet.Activas.Any(),
            "El escupitajo coincide con la salida del ataque.");

        var repertorioRenato = Resources.Load<RecursosVocesJefe>("VocesJefes/VocesRenato");
        var fraseTransformacion = repertorioRenato.frases.Single(f => f.momento == MomentoVozJefe.Transformacion).clips.Single();
        Check(fraseTransformacion.name == "MeRioToaLaNoche" && fraseTransformacion.length < 4.4f,
            "La voz adjunta cabe en la transformación de Renato.");
        jefe.StopAllCoroutines();
        Check(jefe.GetComponent<Health>().RecibirDanio(100000), "Se agota la primera barra de Renato.");
        var faseRenato = jefe.GetComponent<SegundaFaseRenato>();
        yield return Hasta(() => Fuente(vocesRenato).clip == fraseTransformacion && Fuente(vocesRenato).isPlaying,
            "La transformación reproduce el audio adjunto.");
        Check((bool)typeof(SegundaFaseRenato).GetProperty("DurantePresentacion", F).GetValue(faseRenato),
            "El audio sale antes de la segunda barra.");
        var combateTransformado = typeof(SegundaFaseRenato).GetProperty("CombateTransformado", F);
        yield return Hasta(() => (bool)combateTransformado.GetValue(faseRenato), "Renato termina la transformación.");
        Check(!Fuente(vocesRenato).isPlaying || Fuente(vocesRenato).clip != fraseTransformacion,
            "La voz de transición termina antes del combate.");
        Check(musica.isPlaying && musica.loop && musica.clip == recursos.musicaCombateDorado && musica.pitch == 1f,
            "La segunda barra cambia al tema Climax en su tempo original.");
        jugador.GetComponent<Health>().Invulnerable = true;
        yield return ProbarSalidaDorada(faseRenato, efectos, "Directa", recursos.escupitajoDorado);
        yield return ProbarSalidaDorada(faseRenato, efectos, "Emergencia", recursos.tosExpulsionCell);

        SesionJuego.Reiniciar();
        PermitirReintento("Level2_PadrePasta");
        SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        var padre = Object.FindFirstObjectByType<PadrePasta>();
        var mateo = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        mateo.Invulnerable = true;
        padre.StopAllCoroutines();
        var vocesPadre = padre.GetComponent<VocesCombateJefe>();
        var repertorioPadre = Resources.Load<RecursosVocesJefe>("VocesJefes/VocesPadrePasta");
        yield return Hasta(() => !Fuente(vocesPadre).isPlaying, "Termina la voz de entrada de Papi Micky.");
        yield return new WaitForSeconds(repertorioPadre.silencioEntreFrases + .1f);
        padre.StartCoroutine((IEnumerator)typeof(PadrePasta).GetMethod("AcordePartido", F).Invoke(padre, null));
        yield return ComprobarDescarga("Aviso del acorde partido", 0);
        var vocesPotentesPadre = repertorioPadre.frases.Single(f => f.momento == MomentoVozJefe.AtaquePotente).clips;
        Check(Fuente(vocesPadre).isPlaying && vocesPotentesPadre.Contains(Fuente(vocesPadre).clip),
            "Papi Micky reproduce una voz de ataque fuerte al disparar el acorde.");
        padre.StopAllCoroutines();
        padre.GetComponent<Health>().RecibirDanio(100000);
        yield return Hasta(() => padre.SegundaFaseActiva && !padre.EnTransicion, "Papi Micky llega a Predicador.");
        padre.StopAllCoroutines();
        padre.StartCoroutine((IEnumerator)typeof(PadrePasta).GetMethod("CanonInclinado", F).Invoke(padre, null));
        float sentidoCanon = 0f;
        yield return ComprobarDescarga("Aviso del canon inclinado", 0, sentido => sentidoCanon = sentido);
        yield return ComprobarDescarga("Aviso del canon inclinado", -sentidoCanon);
    }

    private static IEnumerator ProbarSalidaDorada(SegundaFaseRenato fase, EfectosRenatoFinal efectos, string patron, AudioClip esperado)
    {
        var repertorio = (Array)typeof(SegundaFaseRenato).GetField("repertorio", F).GetValue(fase);
        foreach (var perfil in repertorio)
        {
            var tipo = perfil.GetType();
            bool seleccionado = tipo.GetField("trayectoria").GetValue(perfil).ToString() == patron;
            tipo.GetField("peso").SetValue(perfil, seleccionado ? 1f : 0f);
            tipo.GetField("disponible").SetValue(perfil, 0f);
        }

        int lanzamientos = fase.PatronesCompletados;
        yield return Hasta(() => fase.PatronActual == patron && fase.PatronesCompletados > lanzamientos,
            "Se lanza el proyectil dorado del patrón " + patron);
        var ultimo = typeof(EfectosRenatoFinal).GetProperty("UltimoSonido", F);
        var fuente = (AudioSource)typeof(EfectosRenatoFinal).GetField("sonidos", F).GetValue(efectos);
        Check(esperado != null && (AudioClip)ultimo.GetValue(efectos) == esperado && fuente.isPlaying,
            "La grabación suena al salir el proyectil del patrón " + patron);
    }

    private static IEnumerator ProbarPrimeraAparicion()
    {
        SesionJuego.Reiniciar();
        PermitirReintento("Level1_Renato");
        SceneManager.LoadScene("Level1_Renato");
        yield return null; yield return null;
        var cine = Object.FindFirstObjectByType<CinematicaRenato>();
        var voz = Fuente(cine.GetComponent<VocesCombateJefe>());
        var efectos = cine.GetComponent<EfectosRenatoFinal>();
        var musica = (AudioSource)typeof(EfectosRenatoFinal).GetField("musica", F).GetValue(efectos);
        yield return Hasta(() => cine.EnCurso && TemaActivo(musica, "Renato_Prepelea_HitTheStreets"),
            "El mirador tiene su propio tema de prepelea en bucle.");
        yield return Hasta(() => voz.isPlaying && voz.clip.name == "QueriToo", "La primera aparición conserva Queri too.");
        yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Dialogo, "Renato anuncia el combate desde el mirador.");
        yield return ConfirmarDialogo(cine);
        yield return Hasta(() => cine.Etapa == CinematicaRenato.Momento.Retirada && voz.isPlaying &&
            voz.clip.name == "MeRioToaLaNocheCorto", "Me río toa la noxe suena al retirarse del mirador.");
        var audioEntrada = (AudioSource)typeof(CinematicaRenato).GetField("audioEntrada", F).GetValue(cine);
        Check(audioEntrada.isPlaying, "La retirada tiene un efecto sincronizado con la voz.");
        yield return Hasta(() => !cine.EnCurso, "La presentación termina y arranca la oleada.");
        var director = Object.FindFirstObjectByType<DirectorOleadas>();
        var recursos = Resources.Load<RecursosRenatoFinal>("RenatoFinal");
        var ultimoSonido = typeof(EfectosRenatoFinal).GetProperty("UltimoSonido", F);
        var sonidos = (AudioSource)typeof(EfectosRenatoFinal).GetField("sonidos", F).GetValue(efectos);
        yield return Hasta(() => director.Estado == DirectorOleadas.EstadoOleadas.Combate && sonidos.isPlaying &&
            (AudioClip)ultimoSonido.GetValue(efectos) == recursos.golpeMano, "El primer grupo de Cells entra con señal sonora.");
        Check(TemaActivo(musica, "Renato_Prepelea_HitTheStreets"), "La percusión sigue durante la oleada.");
    }

    private static IEnumerator ConfirmarDialogo(CinematicaRenato cine)
    {
        yield return null;
        yield return Tecla(UnityEngine.InputSystem.Key.Enter);
        if (cine.Etapa != CinematicaRenato.Momento.Dialogo) yield break;
        var dialogo = typeof(CinematicaRenato).GetField("dialogo", F).GetValue(cine);
        var area = (RectTransform)dialogo.GetType().GetField("areaClic", F).GetValue(dialogo);
        yield return Clic(RectTransformUtility.WorldToScreenPoint(null, area.TransformPoint(area.rect.center)));
    }

    private static IEnumerator ComprobarDescarga(string nombreGuia, float sentidoEsperado, Action<float> registrarSentido = null)
    {
        int capaEnemiga = LayerMask.NameToLayer("EnemyBullet");
        var anteriores = Bullet.Activas.ToArray();
        Transform guia = null;
        yield return Hasta(() => (guia = GameObject.Find(nombreGuia)?.transform) != null, "Visible: " + nombreGuia);
        var lineas = guia.GetComponentsInChildren<LineRenderer>().Where(l => l.name.StartsWith("Trayectoria")).ToArray();
        Check(lineas.Length == 2, "Cada nota tiene su propia línea de aviso.");
        Vector2[] origenes = lineas.Select(l => (Vector2)l.GetPosition(0)).ToArray();
        Vector2[] rumbos = lineas.Select(l => ((Vector2)(l.GetPosition(1) - l.GetPosition(0))).normalized).ToArray();
        Bullet[] disparadas = Array.Empty<Bullet>();
        yield return Hasta(() =>
        {
            disparadas = Bullet.Activas.Where(n => n.gameObject.layer == capaEnemiga && !anteriores.Contains(n)).ToArray();
            return disparadas.Length == 2;
        }, "Disparan las dos notas del compás.");
        Check(guia == null || !guia.gameObject.activeInHierarchy, "El aviso desaparece al disparar.");
        Check(disparadas.Count(n => n.EsReflejable) == 1, "Solo una de las dos notas admite parry.");
        Check(disparadas.All(n => Enumerable.Range(0, 2).Any(i =>
            Vector2.Dot(n.GetComponent<Rigidbody2D>().linearVelocity.normalized, rumbos[i]) > .9999f &&
            Mathf.Abs(Vector2.Dot((Vector2)n.transform.position - origenes[i], Vector2.Perpendicular(rumbos[i]))) < .025f)),
            "Las notas viajan por las trayectorias anunciadas.");
        float sentido = Mathf.Sign(rumbos[0].x);
        if (sentidoEsperado != 0f) Check(sentido == sentidoEsperado, "El segundo compás invierte el barrido.");
        registrarSentido?.Invoke(sentido);
    }

    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();
        var renato = Resources.Load<RecursosVocesJefe>("VocesJefes/VocesRenato");
        var padre = Resources.Load<RecursosVocesJefe>("VocesJefes/VocesPadrePasta");
        Check(renato != null && padre != null, "Ambos repertorios se cargan desde Resources para las builds.");
        var clips = renato.frases.Concat(padre.frases).SelectMany(f => f.clips).Distinct().ToArray();
        Check(clips.All(c => c != null), "Todos los clips de los repertorios tienen una referencia válida.");
        var vocesDeAtaque = padre.frases.Single(f => f.momento == MomentoVozJefe.Ataque).clips;
        Check(vocesDeAtaque.Any(c => c.name == "MeRegalaronEstasPapas"), "Los disparos pueden usar la nueva frase de Papi Micky.");
        Check(vocesDeAtaque.Any(c => c.name == "QueQuieres"), "Las notas normales también pueden activar Que quieres.");
        var vocesPotentesPadre = padre.frases.Single(f => f.momento == MomentoVozJefe.AtaquePotente).clips;
        Check(vocesPotentesPadre.Length >= 3 && vocesPotentesPadre.Any(c => c.name == "LevanteLaMano"),
            "El modo de ataque fuerte incluye Levante la mano y otras dos voces.");
        var vozPredicador = padre.frases.Single(f => f.momento == MomentoVozJefe.Transformacion).clips.Single();
        Check(vozPredicador.name == "LlegoLaHora", "La entrada del Predicador tiene su propia frase.");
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
        yield return new WaitForSeconds(fuente.clip.length + padre.silencioEntreFrases + .1f);
        Check(Decir(voces, MomentoVozJefe.AtaquePotente), "Papi Micky puede hablar en el primer ataque fuerte.");
        var primerAtaque = fuente.clip;
        yield return new WaitForSeconds(primerAtaque.length + padre.silencioEntreFrases + .1f);
        Check(Decir(voces, MomentoVozJefe.AtaquePotente) && fuente.clip != primerAtaque,
            "El siguiente ataque fuerte puede sonar antes de que se recargue la misma frase.");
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
        var musicaPadre = Musica(jefePadre);
        yield return Hasta(() => TemaActivo(musicaPadre, "PadrePasta_LatinIndustries"),
            "Padre Pasta reproduce Latin Industries en bucle.");
        GameObject.FindGameObjectWithTag("Player").GetComponent<Health>().Invulnerable = true;
        var efectosPadre = (AudioSource)typeof(PadrePasta).GetField("audioAtaques", F).GetValue(jefePadre);
        yield return Hasta(() => efectosPadre.isPlaying,
            "La primera ráfaga del muelle tiene sonido propio durante la recarga de Paaa.");
        jefePadre.GetComponent<Health>().RecibirDanio(100000);
        yield return null;
        Check(jefePadre.EnTransicion && Fuente(voces).isPlaying && Fuente(voces).clip == vozPredicador && !efectosPadre.isPlaying,
            "La entrada del Predicador reproduce Llegó la hora y detiene la descarga de la primera barra.");
        yield return Hasta(() => jefePadre.GetComponent<Health>().VidaActual > 0,
            "La segunda barra de Padre Pasta se inicia con las voces integradas.");
        Check(!Fuente(voces).isPlaying || Fuente(voces).clip != vozPredicador,
            "La voz de entrada termina antes del primer ataque del Predicador.");
        yield return Hasta(() => TemaActivo(musicaPadre, "Predicador_RavingEnergy"),
            "El Predicador cambia a Raving Energy en bucle después de su entrada.");
        yield return Hasta(() => efectosPadre.isPlaying && Bullet.Activas.Any(),
            "El primer amén del Predicador suena al viajar sus notas.");

        yield return ProbarPrimeraAparicion();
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
        var vozTransformacion = renato.frases.Single(f => f.momento == MomentoVozJefe.Transformacion).clips.Single();
        Check(!Fuente(voces).isPlaying || Fuente(voces).clip == vozTransformacion,
            "La transformación corta la voz anterior y da prioridad a su propia frase.");
        yield return Hasta(() => jefeRenato.GetComponent<Health>().VidaActual > 0,
            "La segunda barra de Renato se inicia correctamente.");
        var vocesPotentes = renato.frases.Single(f => f.momento == MomentoVozJefe.AtaquePotente).clips;
        yield return Hasta(() => vocesPotentes.Contains(Fuente(voces).clip) && Fuente(voces).isPlaying,
            "El lanzamiento del gigante activa una frase del repertorio de ataques potentes.");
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
        var musicaDiddy = Musica(diddy);
        var vidaDiddy = diddy.GetComponent<Health>();
        GameObject.FindGameObjectWithTag("Player").GetComponent<Health>().Invulnerable = true;
        yield return Hasta(() => TemaActivo(musicaDiddy, "Diddy_Patio_DiscoConTutti"),
            "La primera fase usa Disco con Tutti en bucle.");
        yield return Hasta(() => !vidaDiddy.EsInvulnerable, "Termina la presentación del patio.");
        diddy.StopAllCoroutines();
        var efectosDiddy = (AudioSource)typeof(DiddyGonzalez).GetField("audioEfectos", F).GetValue(diddy);
        efectosDiddy.Stop();
        var objetoLanzado = typeof(DiddyGonzalez).GetMethod("Objeto", F).Invoke(diddy,
            new object[] { new Vector2(0, 2), Vector2.right * 6f, 3, false, 6f, .65f });
        Check(objetoLanzado is Bullet && efectosDiddy.isPlaying,
            "Los lanzamientos de utilería de Diddy reproducen un efecto desde su fuente de combate.");
        Check(vidaDiddy.RecibirDanio(100000), "Se agota la primera barra de Diddy.");
        yield return Hasta(() => !vidaDiddy.EsInvulnerable && TemaActivo(musicaDiddy, "Diddy_Apuestas_FastTalkin"),
            "El centro de apuestas cambia a Fast Talkin en bucle.");
        SesionJuego.EnPausa = true; Time.timeScale = 0f;
        yield return null; yield return null;
        int muestraMusica = musicaDiddy.timeSamples;
        yield return new WaitForSecondsRealtime(.15f);
        Check(!musicaDiddy.isPlaying && musicaDiddy.timeSamples == muestraMusica, "Pausar congela el tema del centro de apuestas.");
        SesionJuego.EnPausa = false; Time.timeScale = 1f;
        yield return Hasta(() => musicaDiddy.isPlaying && musicaDiddy.timeSamples > muestraMusica,
            "Continuar reanuda el tema desde la misma posición.");
        Check(vidaDiddy.RecibirDanio(100000), "Se agota la segunda barra de Diddy.");
        yield return Hasta(() => !vidaDiddy.EsInvulnerable && TemaActivo(musicaDiddy, "Diddy_Azotea_VolatileReaction"),
            "El robot de la azotea usa Volatile Reaction en bucle.");
    }
}
