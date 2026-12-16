using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    private sealed class ControlParticipante
    {
        public Health salud;
        public PlayerMovement movimiento;
        public PlayerShooting disparo;
        public PlayerParry parry;
        public Rigidbody2D rb;
        public bool mover, bloquear, defender, simular, invulnerable;
    }
    private readonly List<ControlParticipante> controlesTransicion = new List<ControlParticipante>();
    private TransicionFaseDiddy vistaTransicion;
    private CanvasGroup hudPresentacion;
    private float opacidadHudAnterior;
    private AudioClip sonidoCambio2, sonidoCambio3;
    private float volumenAntesCambio;
    private bool musicaAtenuada;
    internal bool CambiandoDeFase => transicionFase2 || transicionRobot3;

    private void BloquearParticipantes()
    {
        if (controlesTransicion.Count > 0) return;
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (!h.CompareTag("Player") || h.gameObject.scene != gameObject.scene) continue;
            var c = new ControlParticipante { salud = h, movimiento = h.GetComponent<PlayerMovement>(),
                disparo = h.GetComponent<PlayerShooting>(), parry = h.GetComponent<PlayerParry>(), rb = h.GetComponent<Rigidbody2D>() };
            c.mover = c.movimiento != null && c.movimiento.enabled;
            c.bloquear = c.disparo != null && c.disparo.BloqueadoPorDialogo;
            c.defender = c.parry != null && c.parry.enabled;
            c.invulnerable = h.Invulnerable && !(c.movimiento != null && c.movimiento.HaciendoDash);
            c.simular = c.rb != null && c.rb.simulated;
            if (c.movimiento != null) c.movimiento.enabled = false;
            if (c.disparo != null) c.disparo.BloqueadoPorDialogo = true;
            if (c.parry != null) c.parry.enabled = false;
            if (c.rb != null) { c.rb.linearVelocity = Vector2.zero; c.rb.simulated = false; }
            h.Invulnerable = true;
            controlesTransicion.Add(c);
        }
        controlesTransicion.Sort((a, b) => (a.movimiento != null ? a.movimiento.IndiceJugador : 0)
            .CompareTo(b.movimiento != null ? b.movimiento.IndiceJugador : 0));
    }

    private void LiberarParticipantes()
    {
        foreach (var c in controlesTransicion)
        {
            if (c.salud == null) continue;
            c.salud.GetComponent<MateoSpriteAnimator>()?.TerminarPoseTransicion();
            if (c.movimiento != null) { c.movimiento.RestaurarTrasReaparicion(); c.movimiento.enabled = c.mover; }
            if (c.disparo != null) c.disparo.BloqueadoPorDialogo = c.bloquear;
            if (c.parry != null) { c.parry.enabled = c.defender; c.parry.IgnorarClicDeMenu(); }
            if (c.rb != null) c.rb.simulated = c.simular;
            c.salud.Invulnerable = c.invulnerable;
        }
        controlesTransicion.Clear();
        SesionJuego.SoltarEntradaDeMenu = true;
    }

    private void PresentacionCambio(int fase)
    {
        BloquearParticipantes();
        animador.speed = 0;
        var salud = new StringBuilder("CORAZONES");
        foreach (var c in controlesTransicion)
        {
            string nombre = c.movimiento != null && c.movimiento.IndiceJugador == 1 ? "LUCAS" : "MATEO";
            salud.Append("   ·   ").Append(nombre).Append(' ').Append(c.salud.VidaActual).Append("/3");
        }
        var hud = FindFirstObjectByType<HudCombate>();
        if (hud != null)
        {
            hudPresentacion = hud.Contenido.GetComponent<CanvasGroup>();
            if (hudPresentacion == null) hudPresentacion = hud.Contenido.gameObject.AddComponent<CanvasGroup>();
            opacidadHudAnterior = hudPresentacion.alpha;
            hudPresentacion.alpha = 0;
        }
        vistaTransicion = TransicionFaseDiddy.Crear(fase, fase == 2 ? arenaFase2 : DibujosFase3("Azotea")[0],
            fase == 2 ? DibujosFase2("Idle")[0] : DibujosFase3("Idle")[0], hud != null ? hud.Fuente : aviso.font, salud.ToString());
        volumenAntesCambio = audioMusica.volume; musicaAtenuada = true;
        StartCoroutine(VolumenCambio(.35f, .6f));
        audioEfectos.Stop();
        if (fase == 2 && sonidoCambio2 == null) sonidoCambio2 = CrearSonidoCambio(false);
        if (fase == 3 && sonidoCambio3 == null) sonidoCambio3 = CrearSonidoCambio(true);
        audioEfectos.PlayOneShot(fase == 2 ? sonidoCambio2 : sonidoCambio3, .7f);
    }

    private void CambiarTemaCombate(AudioClip tema)
    {
        if (audioMusica == null || tema == null || audioMusica.clip == tema) return;
        audioMusica.Stop();
        audioMusica.clip = tema;
        audioMusica.pitch = 1f;
        audioMusica.Play();
        if (audioPausado) audioMusica.Pause();
    }

    private IEnumerator VolumenCambio(float factor, float duracion)
    {
        float desde = audioMusica.volume;
        for (float t = 0; t < duracion; t += Time.deltaTime)
        { audioMusica.volume = Mathf.Lerp(desde, volumenAntesCambio * factor, Mathf.SmoothStep(0, 1, t / duracion)); yield return null; }
        audioMusica.volume = volumenAntesCambio * factor;
    }

    private void FinalizarCambio()
    {
        FindFirstObjectByType<LevelManager>()?.ActualizarReloj();
        LiberarParticipantes();
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
            if (h.CompareTag("Player") && h.gameObject.scene == gameObject.scene && h.VidaActual > 0) h.DarInvulnerabilidad(1.5f);
        transicionFase2 = transicionRobot3 = false;
        CerrarPresentacionCambio();
    }

    private void CerrarPresentacionCambio()
    {
        if (vistaTransicion != null) { vistaTransicion.gameObject.SetActive(false); Destroy(vistaTransicion.gameObject); }
        vistaTransicion = null;
        if (hudPresentacion != null) hudPresentacion.alpha = opacidadHudAnterior;
        hudPresentacion = null;
        if (musicaAtenuada && audioMusica != null) audioMusica.volume = volumenAntesCambio;
        musicaAtenuada = false;
    }

    private void CancelarCambioDeFase()
    {
        LiberarParticipantes(); CerrarPresentacionCambio();
        transicionFase2 = transicionRobot3 = false;
    }

    private static AudioClip CrearSonidoCambio(bool robot)
    {
        const int hz = 22050;
        var muestras = new float[hz];
        float[] notas = robot ? new[] { 164.81f, 246.94f, 329.63f } : new[] { 261.63f, 329.63f, 392f };
        for (int i = 0; i < muestras.Length; i++)
        {
            float t = (float)i / hz;
            for (int n = 0; n < notas.Length; n++)
            {
                float local = t - n * .15f;
                if (local < 0) continue;
                float envolvente = Mathf.Min(1, local / .025f) * Mathf.Exp(-local * 5) * Mathf.Clamp01((1 - t) / .15f);
                float a = local * notas[n] * 2 * Mathf.PI;
                muestras[i] += (Mathf.Sin(a) + .22f * Mathf.Sin(a * 2)) * envolvente * .16f;
            }
        }
        var clip = AudioClip.Create("Cambio de fase de Diddy", muestras.Length, 1, hz, false);
        clip.SetData(muestras, 0); return clip;
    }

    private void ConfigurarEntradaParticipante(Health salud, Transform punto, Collider2D sueloSeguro, float direccion)
    {
        if (!salud.CompareTag("Player") || salud.gameObject.scene != gameObject.scene) return;
        Transform entrada = punto;
        if (salud.TryGetComponent(out PlayerMovement movimiento) && movimiento.IndiceJugador == 1)
        {
            entrada = new GameObject("Entrada separada de Lucas").transform;
            entrada.SetParent(punto, false); entrada.localPosition = Vector3.right * (1.3f * direccion);
        }
        var reap = salud.GetComponent<ReaparicionMateo>();
        if (reap != null) { reap.ConfigurarPuntoSeguro(entrada, sueloSeguro); reap.ValidarAparicionInicial(); }
        movimiento?.OrientarEntrada(direccion);
        if (CambiandoDeFase) salud.GetComponent<MateoSpriteAnimator>()?.PosarEnTransicion(direccion);
    }
}
