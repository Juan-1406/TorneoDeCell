using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EfectosRenatoFinal : MonoBehaviour
{
    [SerializeField, Range(0f, .5f)] private float volumenEfectos = .24f;
    [SerializeField, Range(0f, .3f)] private float volumenMusica = .12f;
    [SerializeField, Range(0f, .3f)] private float volumenPrepelea = .18f;
    [SerializeField, Range(0f, .15f)] private float volumenAmbiente = .035f;
    private RecursosRenatoFinal recursos;
    private AudioSource sonidos, musica, ambiente;
    private ParticleSystem gotas, polvo;
    private Material material;
    private Health jugador;
    private PlayerParry parry;
    private CinemachineImpulseSource impulso;
    private bool pausado, cerrado;
    private VocesCombateJefe voces;
    private float siguienteLanzamiento;
    private float ultimoSonido = -1f, ultimoShake = -1f;
    public int ImpactosEmitidos { get; private set; }
    internal AudioClip UltimoSonido { get; private set; }
    internal Material MaterialParticulas => material;

    private void Awake()
    {
        recursos = RecursosRenatoFinal.Cargar();
        sonidos = CrearAudio(false); musica = CrearAudio(true); ambiente = CrearAudio(true);
        material = new Material(Shader.Find("Sprites/Default"));
        gotas = CrearParticulas("Gotas de Renato", 96); polvo = CrearParticulas("Polvo de la cancha", 48);
    }
    private AudioSource CrearAudio(bool loop)
    {
        var fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.loop = loop; fuente.spatialBlend = 0f;
        return fuente;
    }
    private ParticleSystem CrearParticulas(string nombre, int maximo)
    {
        var go = new GameObject(nombre); go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.maxParticles = maximo;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emision = ps.emission; emision.enabled = false;
        var forma = ps.shape; forma.enabled = false;
        var color = ps.colorOverLifetime; color.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); color.color = g;
        var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = material; r.sortingOrder = 22;
        return ps;
    }
    private void Start()
    {
        voces = GetComponent<VocesCombateJefe>();
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            jugador = player.GetComponent<Health>(); parry = player.GetComponent<PlayerParry>();
            impulso = player.GetComponent<CinemachineImpulseSource>();
            if (parry != null) parry.BloqueoConfirmado += AlParry;
            if (jugador != null) jugador.OnMuerte += AlMorirJugador;
        }
        if (recursos != null && gameObject.scene.name == "Level1_Renato")
        {
            if (musica.clip == null) CambiarMusica(recursos.musica);
            ambiente.clip = recursos.ambiente; ambiente.volume = volumenAmbiente; if (ambiente.clip != null) ambiente.Play();
        }
    }
    private void AlParry(Vector2 punto, bool perfecto)
    {
        if (recursos != null) Sonar(perfecto ? recursos.parryPerfecto : recursos.parryNormal, perfecto ? 1f : .7f);
        if (perfecto) Emitir(punto, false, 8, new Color(1f, .82f, .2f), 2f);
    }
    internal void Lanzar(Vector2 origen, Vector2 direccion, bool potente = false, bool escupitajo = false) =>
        LanzarConAudio(origen, direccion, escupitajo ? recursos?.escupitajo : null, potente, false);

    internal void LanzarDorado(Vector2 origen, Vector2 direccion, bool expulsaCell = false)
    {
        AudioClip tos = expulsaCell ? recursos?.tosExpulsionCell : null;
        LanzarConAudio(origen, direccion, tos ?? recursos?.escupitajoDorado, true, true);
    }

    private void LanzarConAudio(Vector2 origen, Vector2 direccion, AudioClip salida, bool potente, bool mezclarConMoco)
    {
        Emitir(origen, false, 5, new Color(.55f, .95f, .2f), 1.6f, direccion);
        if (Time.time < siguienteLanzamiento) return;
        siguienteLanzamiento = Time.time + .09f;
        AudioClip moco = recursos?.lanzamiento ?? BancoAudioTorneo.MocoLanzamiento;
        if (mezclarConMoco && salida != null) Sonar(moco, .38f, true);
        Sonar(salida ?? moco, potente ? 1f : .85f, true);
        if (potente && voces?.Reproducir(MomentoVozJefe.AtaquePotente) == true) return;
        voces?.Reproducir(MomentoVozJefe.Ataque);
    }
    internal void Estornudar(Vector2 nariz, Vector2 direccion)
    {
        Emitir(nariz, false, 12, new Color(.65f, .95f, .22f), 3f, direccion);
        Sacudir(.045f);
    }
    internal void Preparar(bool escupitajo = false)
    {
        if (escupitajo && recursos?.carraspeo != null) Sonar(recursos.carraspeo, .85f, true);
        else Sonar(recursos?.traslado, .28f);
    }
    internal void Recoger() { if (recursos != null) Sonar(recursos.recogida, .75f, true); }
    internal void Traslado() { if (recursos != null) Sonar(recursos.traslado, .7f); }
    internal void PolvoEntrada(Vector2 punto)
    {
        polvo.Play();
        for (int i = 0; i < 24; i++)
            polvo.Emit(new ParticleSystem.EmitParams { position = punto,
                velocity = new Vector2((i % 2 == 0 ? -1 : 1) * Random.Range(1.4f, 3f), Random.Range(.4f, 1.8f)),
                startColor = new Color(.73f, .59f, .4f), startSize = Random.Range(.1f, .2f),
                startLifetime = Random.Range(.25f, .5f) }, 1);
    }
    internal void LimpiarPolvoEntrada()
    {
        if (polvo != null) polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    internal void MezclarMusicaEntrada(float progreso)
    {
        if (musica != null) musica.volume = VolumenTema * Mathf.Lerp(.35f, 1f, Mathf.Clamp01(progreso));
    }
    internal void AvisarOleada(bool superada)
    {
        if (cerrado || pausado || SesionJuego.EnPausa || Time.timeScale <= 0f) return;
        Sonar(superada ? recursos?.recogida : recursos?.golpeMano, .85f, true);
    }
    internal void Transicion(bool suenaVoz)
    {
        if (recursos != null) Sonar(recursos.transformacion, suenaVoz ? .48f : 1f, true);
        musica.volume = volumenMusica * .4f; Sacudir(.06f);
        Emitir(GetComponent<PresentacionRenato>().Cuerpo.bounds.center, false, 24, new Color(1f, .78f, .2f), 2.8f);
    }
    internal void MusicaPrimeraFase() => CambiarMusica(recursos?.musicaCombate);

    internal void SegundaFase()
    {
        AudioClip tema = recursos?.musicaCombateDorado;
        CambiarMusica(tema);
        musica.pitch = tema != null ? 1f : 1.07f;
        musica.volume = volumenMusica;
    }

    private float VolumenTema => musica.clip == recursos?.musica ? volumenPrepelea : volumenMusica;

    private void CambiarMusica(AudioClip tema)
    {
        if (tema == null || cerrado || musica.clip == tema) return;
        musica.Stop();
        musica.clip = tema;
        musica.pitch = 1f;
        musica.volume = VolumenTema;
        musica.Play();
    }
    internal void Impactar(Vector2 punto, bool mano, float fuerza)
    {
        ImpactosEmitidos++;
        Emitir(punto, mano, mano ? 18 : 22, mano ? new Color(.73f, .59f, .4f) : new Color(.48f, .87f, .12f), mano ? 3f : 4f);
        Sacudir(fuerza);
        bool suenaVoz = mano && voces?.ReproducirPrioritaria(MomentoVozJefe.Manotazo) == true;
        if (recursos != null) Sonar(mano ? recursos.golpeMano : recursos.golpeMoco, suenaVoz ? .75f : 1f);
    }
    internal void Gota(Vector2 punto) => Emitir(punto, false, 1, new Color(.55f, 1f, .18f, .7f), .35f);
    private void Emitir(Vector2 punto, bool tierra, int cantidad, Color tono, float fuerza, Vector2 direccion = default)
    {
        var ps = tierra ? polvo : gotas; ps.Play();
        for (int i = 0; i < cantidad; i++)
        {
            Vector2 v = direccion == Vector2.zero ? Random.insideUnitCircle * fuerza : direccion.normalized * fuerza + Random.insideUnitCircle * .5f;
            if (tierra) v.y = Mathf.Abs(v.y);
            ps.Emit(new ParticleSystem.EmitParams { position = punto, velocity = v, startColor = tono,
                startSize = tierra ? Random.Range(.08f, .15f) : Random.Range(.035f, .08f), startLifetime = Random.Range(.18f, .4f) }, 1);
        }
    }
    private void Sacudir(float intensidad)
    {
        if (impulso == null || Time.time < ultimoShake + .12f) return;
        ultimoShake = Time.time; impulso.GenerateImpulse(Mathf.Clamp(intensidad, 0f, .1f));
    }
    private void Sonar(AudioClip clip, float nivel, bool prioritario = false)
    {
        if (clip == null || !prioritario && Time.unscaledTime < ultimoSonido + .055f) return;
        ultimoSonido = Time.unscaledTime; UltimoSonido = clip;
        sonidos.PlayOneShot(clip, volumenEfectos * nivel);
    }
    internal void Victoria()
    {
        Cerrar(); sonidos.Stop();
        if (recursos != null) Sonar(recursos.derrota, .9f, true);
    }
    private void Cerrar() { cerrado = true; musica.Stop(); ambiente.Stop(); }
    private void Update()
    {
        bool pausa = SesionJuego.EnPausa || Time.timeScale == 0;
        if (pausa == pausado) return;
        pausado = pausa;
        if (pausa) { sonidos.Pause(); musica.Pause(); ambiente.Pause(); }
        else { sonidos.UnPause(); if (!cerrado) { musica.UnPause(); ambiente.UnPause(); } }
    }
    private void AlMorirJugador()
    {
        if (!jugador.MuerteTemporal && !ConfiguracionCooperativo.HayOtroJugadorVivo(jugador) &&
            !ConfiguracionCooperativo.HayOtroJugadorReapareciendo(jugador)) Cerrar();
    }
    private void OnDisable()
    {
        if (parry != null) parry.BloqueoConfirmado -= AlParry;
        if (jugador != null) jugador.OnMuerte -= AlMorirJugador;
        if (sonidos != null) sonidos.Stop(); if (musica != null) musica.Stop(); if (ambiente != null) ambiente.Stop();
        if (gotas != null) gotas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (polvo != null) polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void OnDestroy() { if (material != null) Destroy(material); }
}
