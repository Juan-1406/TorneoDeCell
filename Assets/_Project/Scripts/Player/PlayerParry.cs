using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-5)]
public class PlayerParry : MonoBehaviour
{
    [SerializeField] private GameObject escudo;
    [SerializeField] private float ventanaParry = 0.2f;
    [SerializeField] private float recargaParry = 0.6f;
    [SerializeField, Min(0f)] private float ventanaPerfecta = 0.1f;
    public event Action ParryPerfecto;
    public event Action<Vector2, bool> BloqueoConfirmado;
    internal event Action ProyectilDevuelto;
    private float inicioParry;
    private bool premioNotificado;

    private bool parryActivo;
    internal bool EscudoActivo => parryActivo;
    private float siguienteParry;
    private VisualParryMateo visual;
    private bool esperandoSoltarMenu;

    private static bool BotonDerechoMantenido
    {
        get
        {
            bool pulsado = Mouse.current != null && Mouse.current.rightButton.isPressed;
#if ENABLE_LEGACY_INPUT_MANAGER
            pulsado |= Input.GetMouseButton(1);
#endif
            return pulsado;
        }
    }

    private void OnEnable() => esperandoSoltarMenu = BotonDerechoMantenido;

    private static bool EntradaParry()
    {
        bool pulsado = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#if ENABLE_LEGACY_INPUT_MANAGER
        pulsado |= Input.GetButtonDown("Fire2");
#endif
        return pulsado;
    }

    internal void IgnorarClicDeMenu() => esperandoSoltarMenu = true;

    private void Awake()
    {
        if (escudo != null) escudo.SetActive(false);
        visual = GetComponent<VisualParryMateo>();
        if (visual == null) visual = gameObject.AddComponent<VisualParryMateo>();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        parryActivo = false;
        if (escudo != null) escudo.SetActive(false);
        if (visual != null) visual.Limpiar();
        GetComponent<AnimacionAccionesMateo>()?.CancelarDefensa();
    }

    private void Update()
    {
        if (SesionJuego.EnPausa || Time.timeScale == 0f)
        {
            esperandoSoltarMenu = true;
            return;
        }
        if (esperandoSoltarMenu)
        {
            esperandoSoltarMenu = BotonDerechoMantenido;
            if (esperandoSoltarMenu) return;
        }
        // El parry usa el clic derecho: se ignora el clic con el que se cerró el menú de pausa.
        if (EntradaParry() && Time.time >= siguienteParry)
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
        // El intento es visible aunque no haya proyectiles. El premio exige un bloqueo confirmado.
        visual.Intentar(ventanaParry);
        GetComponent<MateoSpriteAnimator>()?.IntentarParry(ventanaParry);
        if (escudo != null)
            foreach (SpriteRenderer imagen in escudo.GetComponentsInChildren<SpriteRenderer>(true)) imagen.enabled = false;

        yield return new WaitForSeconds(ventanaParry);

        if (escudo != null) escudo.SetActive(false);
        parryActivo = false;
    }

    public bool IntentarParry(Bullet bala)
    {
        if (!isActiveAndEnabled || !parryActivo || SesionJuego.EnPausa || Time.timeScale == 0f ||
            bala == null || !bala.EsReflejable) return false;

        Vector2 direccion = Vector2.zero;
        if (bala.EsProyectilRenato && Camera.main != null && Mouse.current != null)
            direccion = (Vector2)Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()) - (Vector2)bala.transform.position;
        Vector2 contacto = bala.transform.position;
        bool perfecto = Time.time - inicioParry <= Mathf.Min(ventanaPerfecta, ventanaParry);
        bala.Reflejar(direccion);
        BloqueoConfirmado?.Invoke(contacto, perfecto);
        visual.Mostrar(contacto, perfecto);
        GetComponent<MateoSpriteAnimator>()?.ConfirmarParry(perfecto);
        ProyectilDevuelto?.Invoke();
        if (!premioNotificado && perfecto)
        {
            premioNotificado = true;
            ParryPerfecto?.Invoke();
        }
        return true;
    }
}
