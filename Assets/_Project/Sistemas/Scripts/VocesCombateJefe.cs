using System.Collections.Generic;
using UnityEngine;

// Las voces tienen su propia fuente: los efectos de disparo no cambian su tono.
[DisallowMultipleComponent]
public sealed class VocesCombateJefe : MonoBehaviour
{
    [SerializeField] private RecursosVocesJefe repertorio;
    private AudioSource fuente;
    private Health vida;
    private BossController renato;
    private SegundaFaseRenato segundaFase;
    private CinematicaRenato cinematica;
    private PadrePasta padre;
    private bool pausada;
    private bool narrativa;
    private float siguienteFrase;
    private AudioClip ultimoClip;
    private readonly Dictionary<AudioClip, float> disponibles = new Dictionary<AudioClip, float>();
    private readonly List<AudioClip> candidatos = new List<AudioClip>();

    internal static VocesCombateJefe Asegurar(GameObject jefe, string recurso)
    {
        if (!jefe.TryGetComponent(out VocesCombateJefe voces)) voces = jefe.AddComponent<VocesCombateJefe>();
        if (voces.repertorio == null) voces.repertorio = Resources.Load<RecursosVocesJefe>(recurso);
        return voces;
    }

    private void Awake()
    {
        vida = GetComponent<Health>();
        renato = GetComponent<BossController>();
        segundaFase = GetComponent<SegundaFaseRenato>();
        cinematica = GetComponent<CinematicaRenato>();
        padre = GetComponent<PadrePasta>();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = false;
        fuente.spatialBlend = 0f;
        fuente.pitch = 1f;
        fuente.priority = 64;
    }

    private void OnEnable()
    {
        if (vida == null) return;
        vida.OnDanioRecibido += AlRecibirDanio;
        vida.OnMuerte += Detener;
    }

    private void OnDisable()
    {
        Detener();
        if (vida == null) return;
        vida.OnDanioRecibido -= AlRecibirDanio;
        vida.OnMuerte -= Detener;
    }

    private void AlRecibirDanio() => Reproducir(MomentoVozJefe.Danio);

    private bool CombateBloqueado =>
        renato != null && !renato.isActiveAndEnabled && (segundaFase == null || !segundaFase.CombateTransformado) ||
        segundaFase != null && segundaFase.DurantePresentacion || cinematica != null && cinematica.EnCurso ||
        padre != null && (!padre.isActiveAndEnabled || padre.EnTransicion || padre.FinalizandoPredicador);

    internal bool Reproducir(MomentoVozJefe momento) => Intentar(momento, false);
    internal bool ReproducirPrioritaria(MomentoVozJefe momento) => Intentar(momento, false, true);

    // La aparición y la derrota tienen prioridad sobre las bromas del combate.
    internal bool ReproducirEscena(MomentoVozJefe momento) => Intentar(momento, true);
    internal bool VozDeEscenaActiva => narrativa;

    private bool Intentar(MomentoVozJefe momento, bool escena, bool prioritaria = false)
    {
        if (!Application.isPlaying || !isActiveAndEnabled || repertorio == null || repertorio.frases == null ||
            SesionJuego.EnPausa || SesionJuego.EnReaparicion || Time.timeScale <= 0f || pausada || vida == null ||
            !escena && (CombateBloqueado || vida.VidaActual <= 0 ||
                !prioritaria && (fuente.isPlaying || Time.time < siguienteFrase))) return false;

        foreach (var frase in repertorio.frases)
        {
            if (frase == null || frase.momento != momento || frase.clips == null) continue;
            candidatos.Clear();
            foreach (var clip in frase.clips)
                if (clip != null && (escena || !disponibles.TryGetValue(clip, out float hasta) || Time.time >= hasta) &&
                    !candidatos.Contains(clip)) candidatos.Add(clip);
            if (candidatos.Count == 0 || frase.probabilidad <= 0f ||
                frase.probabilidad < 1f && Random.value >= frase.probabilidad) continue;
            if (candidatos.Count > 1) candidatos.Remove(ultimoClip);
            var elegido = candidatos[Random.Range(0, candidatos.Count)];
            if (escena || prioritaria) Detener();
            narrativa = escena;
            fuente.clip = elegido;
            fuente.volume = repertorio.volumen;
            fuente.Play();
            ultimoClip = elegido;
            siguienteFrase = Time.time + elegido.length + repertorio.silencioEntreFrases;
            // Compartido entre eventos: el único Paaa no se repite al cambiar de ataque.
            disponibles[elegido] = Time.time + elegido.length + frase.descansoDelClip;
            return true;
        }
        return false;
    }

    private void Update()
    {
        bool pausa = SesionJuego.EnPausa || Time.timeScale <= 0f;
        if (pausa && !pausada)
        {
            pausada = fuente.isPlaying;
            if (pausada) fuente.Pause();
        }
        else if (!pausa && pausada)
        {
            pausada = false;
            fuente.UnPause();
        }
        if (narrativa && !pausada && !fuente.isPlaying) narrativa = false;
        if (SesionJuego.EnReaparicion || vida == null || !narrativa && (CombateBloqueado || vida.VidaActual <= 0)) Detener();
    }

    internal void Detener()
    {
        if (fuente != null) fuente.Stop();
        pausada = false;
        narrativa = false;
    }
}
