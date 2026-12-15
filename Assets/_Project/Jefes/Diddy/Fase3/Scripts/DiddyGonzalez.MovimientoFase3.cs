using UnityEngine;

public sealed partial class DiddyGonzalez
{
    private PlataformaRobotDiddy[] plataformasMovimiento3;
    private float relojMovimiento3;
    private float extremoIzquierdoRobot3, extremoDerechoRobot3;
    private bool movimientoPreparado3;
    private Collider2D sueloMovimiento3;
    private float limitePlataformasMovimiento3;
    private EnvolventesRobotDiddy siluetasRobot3;
    private float izquierdaVisualRobot3, derechaVisualRobot3;
    private float limiteDerechoSeguro3;
    internal Bounds SiluetaRobot3
    {
        get
        {
            Bounds caja = siluetasRobot3 != null ? siluetasRobot3.Obtener(cuerpo.sprite) : cuerpo.sprite.bounds;
            Vector3 a = cuerpo.transform.TransformPoint(caja.min), b = cuerpo.transform.TransformPoint(caja.max);
            return new Bounds((a + b) * .5f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), .1f));
        }
    }

    private void PrepararMovimientoRobot3()
    {
        plataformasMovimiento3 = azotea3.GetComponentsInChildren<PlataformaRobotDiddy>();
        sueloMovimiento3 = GameObject.Find("Ground").GetComponent<Collider2D>();
        limitePlataformasMovimiento3 = float.PositiveInfinity;
        foreach (var plataforma in plataformasMovimiento3)
            limitePlataformasMovimiento3 = Mathf.Min(limitePlataformasMovimiento3, plataforma.EnvolventeMovimiento.min.x);
        siluetasRobot3 = Resources.Load<EnvolventesRobotDiddy>("EnvolventesRobotDiddy");
        izquierdaVisualRobot3 = float.PositiveInfinity; derechaVisualRobot3 = float.NegativeInfinity;
        if (siluetasRobot3 != null)
            foreach (var caja in siluetasRobot3.siluetas)
            {
                izquierdaVisualRobot3 = Mathf.Min(izquierdaVisualRobot3, caja.min.x);
                derechaVisualRobot3 = Mathf.Max(derechaVisualRobot3, caja.max.x);
            }
        else { izquierdaVisualRobot3 = cuerpo.sprite.bounds.min.x; derechaVisualRobot3 = cuerpo.sprite.bounds.max.x; }
        float escalaOriginalRobot = escalaRobot3;
        float limiteIzquierdo = 0, limiteDerecho = 0;
        for (float escala = escalaOriginalRobot; escala >= escalaOriginalRobot * .83f; escala -= .05f)
        {
            limiteIzquierdo = Mathf.Max(posicionRobotX3 - .80f, sueloMovimiento3.bounds.min.x + .12f - izquierdaVisualRobot3 * escala);
            limiteDerecho = Mathf.Min(posicionRobotX3 + .70f, LimiteDerechoMovimiento3(escala));
            escalaRobot3 = escala;
            if (limiteDerecho - limiteIzquierdo >= .55f) break;
        }
        izquierdaVisualRobot3 *= escalaRobot3;
        limiteDerechoSeguro3 = LimiteDerechoMovimiento3(escalaRobot3);
        cuerpo.transform.localScale = Vector3.one * escalaRobot3;
        var baseRobot = transform.Find("Base mecanica solida");
        if (baseRobot != null) baseRobot.localScale = Vector3.one * (escalaRobot3 / escalaOriginalRobot);
        if (limiteDerecho >= limiteIzquierdo)
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, limiteIzquierdo, limiteDerecho), suelo, transform.position.z);
        relojMovimiento3 = 0;
        movimientoPreparado3 = true;
    }

    private float LimiteDerechoMovimiento3(float escala)
    {
        float limite = limitePlataformasMovimiento3 - .55f - derechaVisualRobot3 * escala;
        if (siluetasRobot3 != null)
        {
            limite = float.PositiveInfinity;
            foreach (var plataforma in plataformasMovimiento3)
            {
                Bounds zona = plataforma.EnvolventeMovimiento; zona.Expand(new Vector3(0, .30f, 0));
                foreach (var sprite in siluetasRobot3.dibujos)
                foreach (var franja in siluetasRobot3.Bandas(sprite))
                {
                    float y0 = suelo + franja.min.y * escala, y1 = suelo + franja.max.y * escala;
                    if (y0 <= zona.max.y && y1 >= zona.min.y)
                        limite = Mathf.Min(limite, zona.min.x - .45f - franja.max.x * escala);
                }
            }
        }
        return limite;
    }

    private void ActualizarMovimientoRobot3()
    {
        if (!movimientoPreparado3 || !Fase3Activa || cuerpo.sprite == null || transicionRobot3 || terminando ||
            SesionJuego.EnPausa || SesionJuego.EnReaparicion || Time.deltaTime <= 0) return;
        // Las plataformas conservan toda su trayectoria, incluido su ancho visual.
        var terreno = sueloMovimiento3.bounds;
        extremoIzquierdoRobot3 = Mathf.Max(posicionRobotX3 - .80f, terreno.min.x + .12f - izquierdaVisualRobot3);
        extremoDerechoRobot3 = Mathf.Min(posicionRobotX3 + .70f, limiteDerechoSeguro3);
        if (extremoDerechoRobot3 < extremoIzquierdoRobot3) return;
        bool ascensoFinal = partesRobot3.Count > 3 && !partesRobot3[3].Salud.Invulnerable;
        // No desplazar el origen de un ataque preparado ni el destino del ascenso final.
        if (enAtaqueRobot3 || ascensoFinal || presentandoCabina3 || EstadoRobot3 == "Reaparicion") return;
        relojMovimiento3 += Time.deltaTime;
        float centro = (extremoIzquierdoRobot3 + extremoDerechoRobot3) * .5f;
        float amplitud = (extremoDerechoRobot3 - extremoIzquierdoRobot3) * .5f;
        float destino = centro + Mathf.Sin(relojMovimiento3 * .85f) * amplitud;
        transform.position = new Vector3(Mathf.MoveTowards(transform.position.x, destino, Time.deltaTime * .65f), suelo, transform.position.z);
    }
}
