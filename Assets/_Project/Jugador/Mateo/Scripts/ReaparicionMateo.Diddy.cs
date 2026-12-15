using System.Collections;
using UnityEngine;

public sealed partial class ReaparicionMateo
{
    private sealed class ControlRegreso
    {
        private readonly PlayerMovement movimiento;
        private readonly PlayerShooting disparo;
        private readonly PlayerParry parry;
        private readonly Rigidbody2D cuerpo;
        private readonly bool mover, bloquear, defender, simular;
        internal ControlRegreso(ReaparicionMateo jugador)
        {
            movimiento = jugador.GetComponent<PlayerMovement>(); disparo = jugador.GetComponent<PlayerShooting>();
            parry = jugador.GetComponent<PlayerParry>(); cuerpo = jugador.GetComponent<Rigidbody2D>();
            mover = movimiento != null && movimiento.enabled; bloquear = disparo != null && disparo.BloqueadoPorDialogo;
            defender = parry != null && parry.enabled; simular = cuerpo != null && cuerpo.simulated;
        }
        internal void Bloquear()
        {
            if (movimiento != null) movimiento.enabled = false;
            if (disparo != null) disparo.BloqueadoPorDialogo = true;
            if (parry != null) parry.enabled = false;
            if (cuerpo != null) { cuerpo.linearVelocity = Vector2.zero; cuerpo.simulated = false; }
        }
        internal void Restaurar()
        {
            if (movimiento != null) { movimiento.RestaurarTrasReaparicion(); movimiento.enabled = mover; }
            if (disparo != null) disparo.BloqueadoPorDialogo = bloquear;
            if (parry != null) { parry.enabled = defender; parry.IgnorarClicDeMenu(); }
            if (cuerpo != null) cuerpo.simulated = simular;
        }
    }
    private RegresoJugadorDiddy vistaRegresoDiddy;
    private ControlRegreso controlRegresoDiddy;

    private void ColocarRegresoDiddy(Vector3 posicion, DiddyGonzalez jefe)
    {
        derrota.Restaurar();
        Colocar(posicion);
        vida.RestaurarVida(vida.VidaMaxima); vida.Invulnerable = true;
        float lado = jefe.transform.position.x < posicion.x ? -1 : 1;
        GetComponent<PlayerMovement>()?.OrientarEntrada(lado);
        GetComponent<MateoSpriteAnimator>()?.PosarEnTransicion(lado);
        gameObject.SetActive(true);
        Physics2D.SyncTransforms();
    }
    private void TerminarRegresoDiddy()
    {
        GetComponent<MateoSpriteAnimator>()?.TerminarPoseTransicion();
        if (controlRegresoDiddy != null) controlRegresoDiddy.Restaurar();
        controlRegresoDiddy = null;
        if (vistaRegresoDiddy != null) { vistaRegresoDiddy.gameObject.SetActive(false); Destroy(vistaRegresoDiddy.gameObject); }
        vistaRegresoDiddy = null;
    }
    private void CancelarRegresoDiddy() => TerminarRegresoDiddy();

    private IEnumerator EjecutarRegresoDiddy(float espera)
    {
        if (enCurso) yield break;
        var jefe = FindFirstObjectByType<DiddyGonzalez>();
        if (jefe == null) yield break;
        enCurso = SesionJuego.EnReaparicion = true;
        escalaPrevia = Time.timeScale; Time.timeScale = 0;
        controlRegresoDiddy = new ControlRegreso(this); controlRegresoDiddy.Bloquear();
        vida.Invulnerable = true;
        jefe.PrepararRegresoJugador();
        bool completado = false;
        try
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0, espera));
            Vector3 preferida = puntoAparicion != null ? puntoAparicion.position : inicio;
            if (!IntentarBuscarPosicionSegura(preferida, out Vector3 posicion))
            { Debug.LogError("Diddy necesita un punto seguro para el regreso del jugador.", this); yield break; }
            vistaRegresoDiddy = RegresoJugadorDiddy.Crear(vida, jefe, false, posicion);
            yield return vistaRegresoDiddy.Cerrar();
            ColocarRegresoDiddy(posicion, jefe);
            yield return vistaRegresoDiddy.Abrir();
            completado = true;
        }
        finally
        {
            TerminarRegresoDiddy();
            if (completado && vida != null) { vida.Invulnerable = false; vida.DarInvulnerabilidad(Mathf.Max(2f, invulnerabilidad)); }
            SesionJuego.EnReaparicion = enCurso = false;
            SesionJuego.SoltarEntradaDeMenu = true; Time.timeScale = escalaPrevia;
            if (completado && jefe != null && jefe.isActiveAndEnabled) jefe.ReanudarTrasRegresoJugador();
        }
    }

    internal IEnumerator EjecutarRegresoCooperativoDiddy(Health companero, float espera)
    {
        var control = new ControlRegreso(this);
        var nivel = FindFirstObjectByType<LevelManager>();
        gameObject.SetActive(false);
        yield return new WaitForSeconds(Mathf.Max(0, espera));
        if (vida == null || vida.VidaActual > 0 || nivel == null || !nivel.PermiteReaparicionJugador) yield break;
        var jefe = FindFirstObjectByType<DiddyGonzalez>();
        if (jefe == null || !jefe.isActiveAndEnabled) yield break;
        Vector3 preferida = companero != null && companero.VidaActual > 0 ? companero.transform.position :
            puntoAparicion != null ? puntoAparicion.position : inicio;
        preferida.x += GetComponent<PlayerMovement>().IndiceJugador == 0 ? -1.3f : 1.3f;
        if (!IntentarBuscarPosicionSegura(preferida, out Vector3 posicion)) yield break;
        controlRegresoDiddy = control; control.Bloquear();
        try
        {
            ColocarRegresoDiddy(posicion, jefe);
            var suelo = ResolverSuelo();
            Vector3 pies = new Vector3(posicion.x, suelo.bounds.max.y, posicion.z);
            vistaRegresoDiddy = RegresoJugadorDiddy.Crear(vida, jefe, true, pies);
            yield return vistaRegresoDiddy.Materializar();
        }
        finally
        {
            bool continuar = nivel != null && nivel.PermiteReaparicionJugador;
            // Un resultado puede cerrar el combate durante la materialización.
            if (!continuar) controlRegresoDiddy = null;
            TerminarRegresoDiddy();
            if (continuar && vida != null && vida.VidaActual > 0) { vida.Invulnerable = false; vida.DarInvulnerabilidad(2f); }
            if (continuar) SesionJuego.SoltarEntradaDeMenu = true;
        }
    }
}
