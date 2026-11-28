using UnityEngine;

// Tinte de silueta, sin instanciar efectos ni modificar transformaciones.
[DisallowMultipleComponent, DefaultExecutionOrder(200)]
public sealed class ReaccionDanioEnemigo : MonoBehaviour
{
    [SerializeField, Range(.08f, .15f)] private float duracion = .12f;
    [SerializeField, Range(.35f, .85f)] private float luminosidad = .58f;
    private Health vida;
    private SpriteRenderer[] objetivos;
    private Color[] anteriores, aplicados;
    private float hasta;
    private bool aplicado;

    private void Awake() => vida = GetComponent<Health>();
    private void OnEnable() { if (vida != null) vida.OnDanioRecibido += AlRecibir; }
    private void Start()
    {
        if (TryGetComponent(out PresentacionRenato renato)) objetivos = new[] { renato.Cuerpo };
        else if (TryGetComponent(out PresentacionEnemigoMenor cell)) objetivos = new[] { cell.Imagen };
        else objetivos = new[] { GetComponent<SpriteRenderer>() };
        anteriores = new Color[objetivos.Length + 1];
        aplicados = new Color[anteriores.Length];
    }
    private void AlRecibir() => hasta = Time.time + duracion;
    private void Update() => Restaurar();
    private void Restaurar()
    {
        if (!aplicado || objetivos == null) return;
        for (int i = 0; i < objetivos.Length; i++)
            if (objetivos[i] != null && objetivos[i].color == aplicados[i]) objetivos[i].color = anteriores[i];
        aplicado = false;
    }
    private void LateUpdate()
    {
        if (objetivos == null || Time.time >= hasta) return;
        // Padre Pasta presenta una copia gráfica; incluye esa silueta, no su pool de efectos.
        SpriteRenderer copia = GetComponentInChildren<VisualCombatePadrePasta>()?.CuerpoVisual;
        for (int i = 0; i < objetivos.Length; i++)
        {
            var imagen = objetivos[i];
            if (imagen == null) continue;
            anteriores[i] = imagen.color;
            Color color = imagen.color;
            color.r *= luminosidad; color.g *= luminosidad; color.b *= luminosidad;
            imagen.color = aplicados[i] = color;
            if (copia != null) copia.color = color;
        }
        aplicado = true;
    }
    private void OnDisable()
    {
        Restaurar();
        if (vida != null) vida.OnDanioRecibido -= AlRecibir;
        hasta = 0f;
    }
}
