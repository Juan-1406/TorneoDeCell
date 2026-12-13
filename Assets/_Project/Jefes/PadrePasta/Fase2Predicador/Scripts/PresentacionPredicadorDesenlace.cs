using TMPro;
using UnityEngine;

public sealed partial class PresentacionPadrePredicador
{
    private readonly Transform[] ruedas = new Transform[4];
    private float ultimoX, giroRueda, velocidadAnterior, frenadaHasta;
    private bool mecanicaLista;
    private TMP_Text tituloFinal, detalleFinal;

    private void CrearMecanica(Material material)
    {
        for (int i = 0; i < ruedas.Length; i++)
        {
            var rueda = Imagen("Rueda motriz " + i, FeedbackCombate.Aro, 12, material);
            rueda.transform.SetParent(carros[i / 2].transform, false);
            // Escala mundial constante: el radio no depende del recorte de cada carro.
            rueda.transform.localPosition = new Vector3(i % 2 == 0 ? -.36f : .36f, .08f);
            rueda.transform.localScale = Vector3.one * .28f; rueda.color = new Color(.76f, .69f, .47f);
            ruedas[i] = rueda.transform;
            var radio = new GameObject("Radio giratorio").AddComponent<LineRenderer>();
            radio.transform.SetParent(rueda.transform, false); radio.useWorldSpace = false;
            radio.sharedMaterial = material; radio.sortingOrder = 13; radio.widthMultiplier = .025f;
            radio.positionCount = 2; radio.SetPosition(0, new Vector3(-.35f, 0)); radio.SetPosition(1, new Vector3(.35f, 0));
            radio.startColor = radio.endColor = new Color(.16f, .23f, .26f);
        }
    }

    private void AnimarMecanica()
    {
        if (montaje == null || Time.deltaTime <= 0 || SesionJuego.EnPausa) return;
        float x = montaje.transform.position.x;
        if (!mecanicaLista) { ultimoX = x; mecanicaLista = true; }
        float desplazamiento = x - ultimoX, velocidad = desplazamiento / Time.deltaTime;
        if (Mathf.Abs(velocidadAnterior) > .3f && Mathf.Abs(velocidad) < .15f) frenadaHasta = Time.time + .32f;
        giroRueda -= desplazamiento / .075f * Mathf.Rad2Deg;
        foreach (var rueda in ruedas) rueda.localRotation = Quaternion.Euler(0, 0, giroRueda);
        float resto = Mathf.Clamp01((frenadaHasta - Time.time) / .32f);
        float asiento = Mathf.Sin((1 - resto) * Mathf.PI * 2) * resto * .025f;
        // Sólo la chapa se asienta; la posición del jefe, los cables y los avisos no oscilan.
        montaje.transform.position += Vector3.up * asiento;
        ultimoX = x; velocidadAnterior = velocidad;
    }

    internal void ComenzarDesenlace()
    {
        OcultarEco();
        var hud = FindFirstObjectByType<HudCombate>();
        if (hud == null) return;
        cine = EstiloTorneo.Caja(hud.GetComponentInParent<Canvas>().transform, "Último versículo").gameObject;
        cineGrupo = cine.AddComponent<CanvasGroup>(); cineGrupo.blocksRaycasts = cineGrupo.interactable = false;
        var area = AreaSeguraCombate.Crear(cine.transform, "Área segura del desenlace");
        var placa = PlacaCombate.Crear(area.Contenido, "Cierre del sermón", EstiloTorneo.Tinta, EstiloTorneo.Oro, 3, 18, true);
        placa.Degradar(EstiloTorneo.Acero, EstiloTorneo.Azul);
        void Distribuir(Vector2 tamano)
        {
            bool vertical = tamano.y > tamano.x * 1.3f;
            var mateo = GameObject.FindGameObjectWithTag("Player");
            bool derecha = !vertical && mateo != null && Camera.main != null &&
                Camera.main.WorldToViewportPoint(mateo.transform.position).x < .5f;
            EstiloTorneo.Anclar(placa.rectTransform, new Vector2(derecha ? 1 : 0, 0),
                new Vector2(derecha ? -48 : 48, Mathf.Max(155, tamano.y * .07f + 30)),
                new Vector2(Mathf.Min(vertical ? 1100 : 740, tamano.x - 96), 175));
        }
        area.CambioDeTamano += Distribuir; Distribuir(area.Contenido.rect.size);
        tituloFinal = EstiloTorneo.Texto(placa.transform, "SE PIERDE EL VERSÍCULO", TMP_Settings.defaultFontAsset, 48,
            .035f, .43f, .93f, .45f, EstiloTorneo.Oro);
        tituloFinal.fontStyle = FontStyles.Bold | FontStyles.Italic; tituloFinal.fontSizeMin = 26;
        detalleFinal = EstiloTorneo.Texto(placa.transform, "Un momento… ¿esta página iba al revés?", TMP_Settings.defaultFontAsset, 28,
            .035f, .14f, .93f, .25f, EstiloTorneo.Papel);
        detalleFinal.fontSizeMin = 24;
    }

    internal void Desenlace(float segundos)
    {
        int paso = segundos < 1.25f ? 0 : segundos < 2.65f ? 1 : 2;
        if (tituloFinal != null)
        {
            tituloFinal.text = paso == 0 ? "SE PIERDE EL VERSÍCULO" : paso == 1 ? "SE ENREDA EL MICRÓFONO" : "FIN DEL SERMÓN";
            detalleFinal.text = paso == 0 ? "Un momento… ¿esta página iba al revés?" : paso == 1 ? "¡Era por el otro brazo!" : "Por hoy… hasta aquí llega la prédica.";
        }
        for (int i = 0; i < paginas.Length; i++)
        {
            var pagina = paginas[i];
            float t = segundos - .18f * i;
            pagina.enabled = i < 5 && t > 0 && t < 2.4f;
            if (!pagina.enabled) continue;
            pagina.transform.position = jefe.transform.position + new Vector3(-.25f - t * .55f + Mathf.Sin(t * 5 + i) * .17f, 1.2f + Mathf.Sin(t * 1.6f) * .65f - t * .25f);
            pagina.transform.localScale = new Vector3(.12f, .18f, 1);
            pagina.transform.rotation = Quaternion.Euler(0, 0, t * 180 + i * 30);
            pagina.color = new Color(1, .96f, .82f, Mathf.Min(1, (2.4f - t) * 2));
        }
    }
}
