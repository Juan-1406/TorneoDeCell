using System.Collections;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    [Header("Dibujos adjuntos - fase 1")]
    [SerializeField] private Sprite[] fase1AguaFX, fase1SalpicaduraFX, fase1SalpicaduraSuaveFX,
        fase1FlashFX, fase1ReticulaFX, fase1FlotadorFX, fase1OlaFX;
    private string estadoFase1 = "Idle";
    private float finVisualFase1, proximaReaccionFase1, inicioReticula;
    private bool enfadoFase1Pendiente, enfadoFase1Mostrado;
    private bool fotoFase1Sostenida;
    private bool accionFase1EnCurso;
    private SpriteRenderer reticulaFase1;
    private AvisoDisparoDiddy avisoDisparoFase1;
    private float aperturaAvisoFase1, huecoAvisoFase1;
    [Header("Lectura y esquiva - fase 1")]
    [SerializeField, Range(.25f, .65f)] private float anchoEstrellasFase1 = .45f;

    private void AnunciarTrayectoriaFase1(Vector2 origen, Vector2 blanco, float apertura, float hueco, float duracion)
    {
        if (avisoDisparoFase1 == null) avisoDisparoFase1 = AvisoDisparoDiddy.Crear(marca.transform, material, marca);
        avisoDisparoFase1.Configurar(origen, blanco, apertura, hueco, duracion);
        marca.startColor = marca.endColor = Color.clear;
    }
    private bool Fase1Activa => !SegundaToma && fase1AguaFX != null && fase1AguaFX.Length > 0;
    public string AnimacionFase1 => estadoFase1;
    private Vector2 SalidaAguaFase1 => (Vector2)transform.position + new Vector2(2f,2.4f);
    private IEnumerator PrepararFotografiaFase1(float duracion)
    {
        yield return new WaitForSeconds(Mathf.Max(0f,duracion-.5f));
        IniciarVisualFase1("Fotografia");
        yield return new WaitForSeconds(.5f);
    }
    private void SostenerFotoFase1()
    {
        if (!Fase1Activa || estadoFase1 != "Fotografia") return;
        fotoFase1Sostenida = true;
        animador.Play("Fase1Fotografia",0,5f/8f);
        animador.speed = 0f;
        finVisualFase1 = float.PositiveInfinity;
    }
    private void RecuperarFotoFase1()
    {
        if (!fotoFase1Sostenida) return;
        fotoFase1Sostenida = false;
        animador.speed = 1f;
        finVisualFase1 = Time.time+.3f;
    }
    private void PrepararVisualFase1()
    {
        if (!Fase1Activa) return;
        // Position only Diddy: leave the ground, scenery, player and colliders untouched.
        transform.position = new Vector3(-8f, transform.position.y, transform.position.z);
        cuerpo.flipX = false;
        IniciarVisualFase1("Idle");
    }
    private float DuracionVisual(string nombre) => nombre == "Idle" ? 1f : nombre == "Risa" ? .75f :
        nombre == "Danio" ? 4f/12f : nombre == "Balde" || nombre == "Flotador" ? 8f/12f : .8f;
    private void IniciarVisualFase1(string nombre, float velocidad = 1f, float normalizado = 0f)
    {
        estadoFase1 = nombre;
        fotoFase1Sostenida = false;
        poseDelSet = null;
        cuerpo.transform.localScale = escalaOriginal;
        animador.speed = velocidad;
        animador.Play("Fase1"+nombre, 0, normalizado);
        finVisualFase1 = Time.time + DuracionVisual(nombre)*(1f-normalizado)/velocidad;
    }
    private bool PoseFase1(string estado)
    {
        if (!Fase1Activa) return false;
        if (estado == "Recuperar" && fotoFase1Sostenida) { RecuperarFotoFase1(); return true; }
        if (estado == "Derrota") { IniciarVisualFase1("Danio"); return true; }
        // Repeated hit/pose requests cannot restart an attack already being drawn.
        if (estadoFase1 != "Idle" && Time.time < finVisualFase1) return true;
        string dibujo = estado == "LanzarFlotador" ? "Flotador" : estado == "Cubetazo" ? "Balde" :
            estado == "Apuntar" || estado == "Disparar" || estado == "Selfie" ? "Fotografia" :
            estado == "Celebrar" ? "Risa" : estado == "Enfado" ? "Enfado" : "Idle";
        if (estadoFase1 != dibujo || dibujo != "Idle") IniciarVisualFase1(dibujo);
        return true;
    }
    private void ActualizarVisualFase1()
    {
        poseDelSet = null;
        cuerpo.flipX = false;
        cuerpo.transform.localScale = escalaOriginal;
        if (!terminando && estadoFase1 != "Idle" && Time.time >= finVisualFase1) IniciarVisualFase1("Idle");
        if (reticulaFase1 != null && reticulaFase1.enabled)
        {
            if (!isActiveAndEnabled || !marca.enabled) OcultarReticula();
            else reticulaFase1.sprite = fase1ReticulaFX[Mathf.Min(fase1ReticulaFX.Length-1,
                Mathf.FloorToInt((Time.time-inicioReticula)*10f))];
        }
    }
    private void ReaccionFase1()
    {
        if (!Fase1Activa || terminando) return;
        if (!enfadoFase1Mostrado && vida.VidaActual <= vida.VidaMaxima*.8f) enfadoFase1Pendiente = true;
        if (accionFase1EnCurso || estadoFase1 != "Idle" || Time.time < proximaReaccionFase1) return;
        proximaReaccionFase1 = Time.time+1.2f;
        IniciarVisualFase1("Danio");
    }
    private IEnumerator TerminarVisualFase1()
    {
        while (Time.time < finVisualFase1 && estadoFase1 != "Idle") yield return null;
        if (enfadoFase1Pendiente)
        {
            enfadoFase1Pendiente = false;
            enfadoFase1Mostrado = true;
            IniciarVisualFase1("Enfado");
            yield return new WaitForSeconds(.8f);
        }
        else if (AtaqueActual == Ataque.Flotador)
        {
            IniciarVisualFase1("Risa");
            yield return new WaitForSeconds(.75f);
        }
    }
    private void MostrarReticula(Bounds zona)
    {
        if (!Fase1Activa || fase1ReticulaFX.Length == 0) return;
        if (reticulaFase1 == null)
        {
            reticulaFase1 = new GameObject("Reticula fotografica fase 1").AddComponent<SpriteRenderer>();
            reticulaFase1.transform.SetParent(marca.transform, false);
            reticulaFase1.sortingOrder = 25;
        }
        if (!reticulaFase1.enabled || reticulaFase1.sprite == null) inicioReticula = Time.time;
        reticulaFase1.enabled = true;
        reticulaFase1.sprite = fase1ReticulaFX[0];
        reticulaFase1.transform.position = zona.center;
        reticulaFase1.transform.localScale = new Vector3(zona.size.x/reticulaFase1.sprite.bounds.size.x,
            zona.size.y/reticulaFase1.sprite.bounds.size.y,1);
    }
    private void OcultarReticula()
    {
        if (reticulaFase1 != null) reticulaFase1.enabled = false;
        if (avisoDisparoFase1 != null) avisoDisparoFase1.Ocultar();
    }
    private void DestelloFase1()
    {
        if (Fase1Activa) ImpactoSpriteDiddy.Crear(Origen,fase1FlashFX,25,12f,0,1.6f);
    }
    internal void SalpicarFase1(Vector3 punto)
    {
        if (Fase1Activa) ImpactoSpriteDiddy.Crear(punto,fase1SalpicaduraSuaveFX,24,12f,0,1.2f);
    }
}
