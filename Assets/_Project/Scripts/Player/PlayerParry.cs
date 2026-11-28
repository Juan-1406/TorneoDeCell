using System;
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-5)]
public class PlayerParry : MonoBehaviour
{
    [SerializeField] private GameObject escudo;
    [SerializeField] private float ventanaParry = 0.2f;
    [SerializeField] private float recargaParry = 0.6f;
    [SerializeField, Min(0f)] private float ventanaPerfecta = 0.1f;
    public event Action ParryPerfecto;
    internal event Action ProyectilDevuelto;
    private float inicioParry;
    private bool premioNotificado;
    private SpriteRenderer imagenEscudo;
    private Vector3 escalaEscudo;
    private Quaternion rotacionEscudo;

    private bool parryActivo;
    internal bool EscudoActivo => parryActivo;
    private float siguienteParry;

    private void Awake()
    {
        if (escudo != null)
        {
            imagenEscudo = escudo.GetComponent<SpriteRenderer>();
            escalaEscudo = escudo.transform.localScale;
            rotacionEscudo = escudo.transform.localRotation;
            if (imagenEscudo != null)
            {
                imagenEscudo.sprite = FeedbackCombate.BurbujaParry;
                imagenEscudo.color = Color.white;
            }
            escudo.SetActive(false);
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        parryActivo = false;
        if (escudo != null) escudo.SetActive(false);
    }

    private void Update()
    {
        if (SesionJuego.EnPausa) return;
        // El parry usa el clic derecho: se ignora el clic con el que se cerró el menú de pausa.
        if (!SesionJuego.SoltarEntradaDeMenu && EntradaJugador.Pulsada("Parry") && Time.time >= siguienteParry)
        {
            StartCoroutine(Parry());
        }
    }

    private IEnumerator Parry()
    {
        parryActivo = true;
        inicioParry = Time.time;
        premioNotificado = false;
        siguienteParry = Time.time + recargaParry;
        if (escudo != null) escudo.SetActive(true);

        yield return new WaitForSeconds(ventanaParry);

        if (escudo != null) escudo.SetActive(false);
        parryActivo = false;
    }

    private void LateUpdate()
    {
        if (!parryActivo || escudo == null || SesionJuego.EnPausa || Time.timeScale == 0f) return;
        float t = Mathf.Clamp01((Time.time - inicioParry) / Mathf.Max(.001f, ventanaParry));
        escudo.transform.localScale = escalaEscudo * Mathf.Lerp(.9f, 1.04f, Mathf.Sin(t * Mathf.PI * .5f));
        escudo.transform.localRotation = rotacionEscudo * Quaternion.Euler(0f, 0f, Mathf.Lerp(-6f, 6f, t));
        if (imagenEscudo != null) imagenEscudo.color = new Color(1f, 1f, 1f, 1f - .3f * t);
    }

    public bool IntentarParry(Bullet bala)
    {
        if (!isActiveAndEnabled || !parryActivo || SesionJuego.EnPausa || Time.timeScale == 0f ||
            bala == null || !bala.EsReflejable) return false;

        Vector2 direccion = Vector2.zero;
        if (bala.EsProyectilRenato)
        {
            if (EntradaJugador.UsaMando && TryGetComponent(out PlayerMovement movimiento))
                direccion = movimiento.DireccionParry;
            else if (Camera.main != null)
                direccion = (Vector2)Camera.main.ScreenToWorldPoint(EntradaJugador.Puntero) - (Vector2)bala.transform.position;
        }
        Vector2 contacto = bala.TryGetComponent(out Collider2D colision)
            ? colision.ClosestPoint(transform.position) : (Vector2)bala.transform.position;
        bool perfecto = Time.time - inicioParry <= Mathf.Min(ventanaPerfecta, ventanaParry);
        bala.Reflejar(direccion);
        FeedbackCombate.ParryExitoso(this, contacto, perfecto);
        ProyectilDevuelto?.Invoke();
        if (!premioNotificado && Time.time - inicioParry <= Mathf.Min(ventanaPerfecta, ventanaParry))
        {
            premioNotificado = true;
            ParryPerfecto?.Invoke();
        }
        return true;
    }
}
