using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class EstiloTorneo
{
    internal static readonly Color Tinta = new Color32(10, 15, 27, 255);
    internal static readonly Color Azul = new Color32(24, 36, 59, 255);
    internal static readonly Color Oro = new Color32(250, 180, 67, 255);
    internal static readonly Color Papel = new Color32(255, 236, 194, 255);
    internal static readonly Color Foco = new Color32(173, 222, 255, 255);
    internal static readonly Color Acero = new Color32(97, 120, 151, 255);
    internal static readonly Color Energia = new Color32(94, 235, 207, 255);
    internal static readonly Color Coral = new Color32(255, 121, 86, 255);

    internal static RectTransform Caja(Transform padre, string nombre)
    {
        var caja = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        caja.SetParent(padre, false);
        Ubicar(caja, 0, 0, 1, 1);
        return caja;
    }

    internal static void Anclar(RectTransform rect, Vector2 ancla, Vector2 posicion, Vector2 tamano)
    {
        rect.pivot = rect.anchorMin = rect.anchorMax = ancla;
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
    }

    internal static Image Retrato(RectTransform ventana, Sprite sprite, float ancho, bool reflejar = false)
    {
        if (sprite == null) return null;
        ventana.gameObject.AddComponent<RectMask2D>();
        var imagen = Imagen(ventana, "Retrato", Color.white, (1f - ancho) * .5f, 1f, ancho, 0);
        imagen.sprite = sprite;
        if (reflejar) imagen.rectTransform.localScale = new Vector3(-1, 1, 1);
        imagen.rectTransform.pivot = new Vector2(.5f, 1f);
        var aspecto = imagen.gameObject.AddComponent<AspectRatioFitter>();
        aspecto.aspectRatio = sprite.rect.width / sprite.rect.height;
        aspecto.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
        return imagen;
    }

    // El retrato de diálogo ya es un primer plano, a diferencia del sprite de combate.
    internal static void MostrarPrimerPlano(Image imagen, Sprite sprite)
    {
        if (imagen == null || sprite == null || imagen.sprite == sprite) return;
        imagen.sprite = sprite;
        imagen.rectTransform.pivot = new Vector2(.5f, .5f);
        var ajuste = imagen.GetComponent<AspectRatioFitter>();
        ajuste.aspectRatio = sprite.rect.width / sprite.rect.height;
        ajuste.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
    }

    internal static void Ubicar(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(x + ancho, y + alto);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal static Image Imagen(Transform padre, string nombre, Color color,
        float x, float y, float ancho, float alto)
    {
        var imagen = new GameObject(nombre, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        imagen.transform.SetParent(padre, false);
        Ubicar(imagen.rectTransform, x, y, ancho, alto);
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    internal static TMP_Text Texto(Transform padre, string texto, TMP_FontAsset fuente, float tamano,
        float x, float y, float ancho, float alto, Color color)
    {
        var etiqueta = new GameObject(texto, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        etiqueta.transform.SetParent(padre, false);
        Ubicar(etiqueta.rectTransform, x, y, ancho, alto);
        etiqueta.font = fuente;
        etiqueta.text = texto;
        etiqueta.color = color;
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.fontStyle = FontStyles.Bold;
        etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
        etiqueta.fontSize = tamano;
        etiqueta.enableAutoSizing = true;
        etiqueta.fontSizeMin = tamano * .54f;
        etiqueta.fontSizeMax = tamano;
        etiqueta.raycastTarget = false;
        return etiqueta;
    }

    internal static Image Marco(Transform padre, string nombre, float x, float y, float ancho, float alto)
    {
        Image borde = Imagen(padre, nombre, Oro, x, y, ancho, alto);
        Imagen(borde.transform, "Tinta", Tinta, .009f, .013f, .982f, .974f);
        return Imagen(borde.transform, "Fondo", Azul, .019f, .028f, .962f, .944f);
    }

    internal static void Boton(Button boton, TMP_Text texto, bool principal)
    {
        var imagen = (Image)boton.targetGraphic;
        imagen.sprite = null;
        imagen.color = Color.white;
        boton.transition = Selectable.Transition.ColorTint;
        var colores = boton.colors;
        colores.normalColor = principal ? Oro : Azul;
        colores.highlightedColor = new Color32(255, 214, 137, 255);
        colores.selectedColor = Foco;
        colores.pressedColor = new Color32(220, 131, 48, 255);
        colores.disabledColor = new Color32(70, 77, 91, 255);
        colores.fadeDuration = .09f;
        boton.colors = colores;
        Image centro = Imagen(boton.transform, "Interior del botón", Tinta, .012f, .085f, .976f, .83f);
        centro.transform.SetAsFirstSibling();
        Imagen(boton.transform, "Acento", principal ? Oro : Papel, .035f, .26f, .018f, .48f);
        texto.transform.SetAsLastSibling();
        Ubicar(texto.rectTransform, .08f, .04f, .84f, .92f);
        texto.color = principal ? Oro : Papel;
        texto.fontStyle = FontStyles.Bold;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 16;
        texto.fontSizeMax = 35;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.raycastTarget = false;
    }

    internal static PlacaCombate CrearTecla(RectTransform padre, string etiqueta, TMP_FontAsset fuente,
        float ancho, float alto = 32f, bool esEnter = false)
    {
        var tecla = PlacaCombate.Crear(padre, "Tecla " + etiqueta, new Color32(15, 19, 27, 255),
            new Color32(94, 110, 134, 255), 2, 6);
        tecla.rectTransform.sizeDelta = new Vector2(ancho, alto);

        var cara = PlacaCombate.Crear(tecla.transform, "Cara tecla", new Color32(34, 41, 54, 255), Color.clear, 0, 4);
        cara.rectTransform.offsetMin = new Vector2(2, 4);
        cara.rectTransform.offsetMax = new Vector2(-2, -2);

        if (esEnter)
        {
            var texto = Texto(cara.transform, "Enter", fuente, alto * .52f, .08f, .04f, .84f, .92f, Papel);
            texto.fontStyle = FontStyles.Bold;
            texto.fontSizeMin = 12f;
            texto.fontSizeMax = alto * .52f;
        }
        else
        {
            var texto = Texto(cara.transform, etiqueta, fuente, alto * .62f, .06f, .04f, .88f, .92f, Papel);
            texto.fontStyle = FontStyles.Bold;
            texto.fontSizeMin = 12f;
            texto.fontSizeMax = alto * .62f;
        }
        return tecla;
    }

    internal static RectTransform BarraTeclas(Transform padre, string nombre, TMP_FontAsset fuente,
        float altoTecla, float tamanoTexto, Color colorTexto, params (string[] teclas, string accion)[] grupos)
    {
        var barra = Caja(padre, nombre);
        var grupo = barra.gameObject.AddComponent<HorizontalLayoutGroup>();
        grupo.spacing = 24f;
        grupo.childAlignment = TextAnchor.MiddleCenter;
        grupo.childControlWidth = grupo.childControlHeight = false;
        grupo.childForceExpandWidth = grupo.childForceExpandHeight = false;

        for (int g = 0; g < grupos.Length; g++)
        {
            var item = Caja(barra, "Indicacion " + grupos[g].accion);
            var sub = item.gameObject.AddComponent<HorizontalLayoutGroup>();
            sub.spacing = 6f;
            sub.childAlignment = TextAnchor.MiddleCenter;
            sub.childControlWidth = sub.childControlHeight = false;
            sub.childForceExpandWidth = sub.childForceExpandHeight = false;

            float anchoTotal = 0f;
            string[] teclas = grupos[g].teclas;
            for (int t = 0; t < teclas.Length; t++)
            {
                if (t > 0)
                {
                    var sep = Texto(item, "/", fuente, tamanoTexto * .85f, 0, 0, 0, 0, Acero);
                    sep.rectTransform.sizeDelta = new Vector2(14f, altoTecla);
                    sep.fontStyle = FontStyles.Normal;
                    anchoTotal += 14f + sub.spacing;
                }
                bool esEnter = teclas[t] == "ENTER";
                float anchoTecla = CalcularAnchoControl(teclas[t], altoTecla, tamanoTexto, esEnter);
                CrearControlVisual(item, teclas[t], fuente, anchoTecla, altoTecla);
                anchoTotal += anchoTecla + (t > 0 ? sub.spacing : 0f);
            }

            var desc = Texto(item, grupos[g].accion, fuente, tamanoTexto, 0, 0, 0, 0, colorTexto);
            desc.alignment = TextAlignmentOptions.MidlineLeft;
            desc.fontStyle = FontStyles.Normal;
            float anchoDesc = grupos[g].accion.Length * (tamanoTexto * .56f) + 8f;
            desc.rectTransform.sizeDelta = new Vector2(anchoDesc, altoTecla);
            anchoTotal += sub.spacing + anchoDesc;
            item.sizeDelta = new Vector2(anchoTotal, altoTecla);
        }
        return barra;
    }

    internal static RectTransform BarraControlesAuto(Transform padre, string nombre, TMP_FontAsset fuente,
        float altoTecla, float tamanoTexto, Color colorTexto,
        (string[] teclas, string accion)[] gruposTeclado,
        (string[] teclas, string accion)[] gruposMando)
    {
        var contenedor = Caja(padre, nombre);
        var teclado = BarraTeclas(contenedor, "Teclado", fuente, altoTecla, tamanoTexto, colorTexto, gruposTeclado);
        var mando = BarraTeclas(contenedor, "Mando", fuente, altoTecla, tamanoTexto, colorTexto, gruposMando);
        contenedor.gameObject.AddComponent<BarraControlesDinamica>().Configurar(teclado.gameObject, mando.gameObject);
        return contenedor;
    }

    private static float CalcularAnchoControl(string id, float alto, float tamanoTexto, bool esEnter)
    {
        if (esEnter) return alto * 2.15f;
        if (EsControlRedondo(id) || EsFlechaMando(id)) return alto * 1.08f;
        if (id == "L1" || id == "L2" || id == "R1" || id == "R2") return alto * 1.32f;
        if (id == "Options") return alto * 2.25f;
        return id.Length <= 1 ? alto * 1.1f : Mathf.Max(alto * 1.6f, id.Length * (tamanoTexto * .62f) + 18f);
    }

    private static bool EsControlRedondo(string id) =>
        id == "PAD_X" || id == "PAD_A" || id == "PAD_B" || id == "PAD_O" || id == "PAD_TRI" || id == "PAD_SQR" || id == "PAD_L3" || id == "PAD_R3";

    private static bool EsFlechaMando(string id) =>
        id == "PAD_UP" || id == "PAD_DOWN" || id == "PAD_LEFT" || id == "PAD_RIGHT";

    internal static RectTransform CrearControlVisual(RectTransform padre, string id, TMP_FontAsset fuente,
        float ancho, float alto = 32f)
    {
        if (EsControlRedondo(id)) return CrearBotonMandoRedondo(padre, id, fuente, alto);
        if (EsFlechaMando(id)) return CrearFlechaMando(padre, id, alto);
        return CrearTecla(padre, id, fuente, ancho, alto, id == "ENTER").rectTransform;
    }

    private static RectTransform CrearBotonMandoRedondo(RectTransform padre, string id, TMP_FontAsset fuente, float alto)
    {
        var raiz = Caja(padre, "Boton " + id);
        raiz.sizeDelta = new Vector2(alto, alto);

        var borde = raiz.gameObject.AddComponent<Image>();
        borde.sprite = ObtenerSpriteCirculo();
        borde.color = new Color32(94, 110, 134, 255);
        borde.raycastTarget = false;

        var cara = Imagen(raiz, "Cara redonda", new Color32(28, 34, 46, 255), .07f, .07f, .86f, .86f);
        cara.sprite = ObtenerSpriteCirculo();

        if (id == "PAD_L3" || id == "PAD_R3")
        {
            var aro = Imagen(cara.transform, "Aro stick", new Color32(52, 63, 84, 255), .12f, .12f, .76f, .76f);
            aro.sprite = ObtenerSpriteCirculo();
            var texto = Texto(aro.transform, id == "PAD_L3" ? "L3" : "R3", fuente, alto * .42f, .05f, .05f, .90f, .90f, Papel);
            texto.fontStyle = FontStyles.Bold;
            texto.fontSizeMin = 10f;
            texto.fontSizeMax = alto * .42f;
        }
        else if (id == "PAD_A" || id == "PAD_B")
        {
            var letra = Texto(cara.transform, id == "PAD_A" ? "A" : "B", fuente, alto * .62f, .06f, .04f, .88f, .92f,
                id == "PAD_A" ? new Color32(135, 240, 170, 255) : new Color32(255, 116, 108, 255));
            letra.fontStyle = FontStyles.Bold;
        }
        else if (id == "PAD_X")
        {
            Color azul = new Color32(114, 178, 255, 255);
            for (int r = -1; r <= 1; r += 2)
            {
                var trazo = Imagen(cara.transform, "Cruz", azul, 0, 0, 0, 0);
                trazo.rectTransform.anchorMin = trazo.rectTransform.anchorMax = new Vector2(.5f, .5f);
                trazo.rectTransform.sizeDelta = new Vector2(alto * .50f, Mathf.Max(2.5f, alto * .10f));
                trazo.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f * r);
            }
        }
        else if (id == "PAD_O")
        {
            var anillo = Imagen(cara.transform, "Circulo", new Color32(255, 116, 108, 255), .23f, .23f, .54f, .54f);
            anillo.sprite = ObtenerSpriteAnillo();
        }
        else if (id == "PAD_SQR")
        {
            var marco = Imagen(cara.transform, "Cuadrado", new Color32(229, 140, 224, 255), .26f, .26f, .48f, .48f);
            Imagen(marco.transform, "Hueco", new Color32(28, 34, 46, 255), .19f, .19f, .62f, .62f);
        }
        else if (id == "PAD_TRI")
        {
            var tri = Imagen(cara.transform, "Triangulo", new Color32(94, 224, 165, 255), .22f, .24f, .56f, .54f);
            tri.sprite = ObtenerSpriteTriangulo();
        }
        return raiz;
    }

    private static RectTransform CrearFlechaMando(RectTransform padre, string id, float alto)
    {
        var raiz = Caja(padre, "D-Pad " + id);
        raiz.sizeDelta = new Vector2(alto, alto);

        var fondo = raiz.gameObject.AddComponent<Image>();
        fondo.sprite = ObtenerSpriteFlechaDpad();
        fondo.color = new Color32(34, 41, 54, 255);
        fondo.raycastTarget = false;

        var borde = Imagen(raiz, "Indicador direccion", Papel, .28f, .28f, .44f, .44f);
        borde.sprite = ObtenerSpriteTriangulo();

        float angulo = id == "PAD_UP" ? 0f : id == "PAD_RIGHT" ? -90f : id == "PAD_DOWN" ? 180f : 90f;
        raiz.localRotation = Quaternion.Euler(0, 0, angulo);
        return raiz;
    }

    private static Sprite spriteCirculo, spriteAnillo, spriteTriangulo, spriteFlechaDpad;

    private static Sprite ObtenerSpriteCirculo()
    {
        if (spriteCirculo != null) return spriteCirculo;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float c = (n - 1) * .5f, r = n * .47f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(r - d + .5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        spriteCirculo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        return spriteCirculo;
    }

    private static Sprite ObtenerSpriteAnillo()
    {
        if (spriteAnillo != null) return spriteAnillo;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float c = (n - 1) * .5f, rExt = n * .46f, rInt = n * .29f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(rExt - d + .5f) * Mathf.Clamp01(d - rInt + .5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        spriteAnillo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        return spriteAnillo;
    }

    private static Sprite ObtenerSpriteTriangulo()
    {
        if (spriteTriangulo != null) return spriteTriangulo;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)(n - 1), v = y / (float)(n - 1);
                float halfW = (1f - v) * .46f;
                float dx = Mathf.Abs(u - .5f);
                bool dentro = v >= .08f && v <= .92f && dx <= halfW;
                bool borde = v >= .21f && dx <= (1f - v) * .46f - .13f;
                tex.SetPixel(x, y, new Color(1, 1, 1, dentro && !borde ? 1f : 0f));
            }
        tex.Apply();
        spriteTriangulo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        return spriteTriangulo;
    }

    private static Sprite ObtenerSpriteFlechaDpad()
    {
        if (spriteFlechaDpad != null) return spriteFlechaDpad;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)(n - 1), v = y / (float)(n - 1);
                // Forma clásica de botón direccional (pentágono apuntando abajo hacia el centro del pad o arriba):
                // Rectángulo superior con punta hacia abajo en y < 0.35
                float dx = Mathf.Abs(u - .5f);
                bool enCuerpo = v >= .34f && v <= .92f && dx <= .38f;
                bool enPunta = v >= .08f && v < .34f && dx <= (v - .08f) * (.38f / .26f);
                tex.SetPixel(x, y, new Color(1, 1, 1, (enCuerpo || enPunta) ? 1f : 0f));
            }
        tex.Apply();
        spriteFlechaDpad = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        return spriteFlechaDpad;
    }
}

internal sealed class BarraControlesDinamica : MonoBehaviour
{
    private GameObject teclado, mando;
    internal void Configurar(GameObject barraTeclado, GameObject barraMando)
    {
        teclado = barraTeclado; mando = barraMando;
        Actualizar();
    }
    private void OnEnable() { EntradaJugador.DispositivoCambiado += Actualizar; Actualizar(); }
    private void OnDisable() => EntradaJugador.DispositivoCambiado -= Actualizar;
    private void Actualizar()
    {
        bool usaMando = EntradaJugador.UsaMando;
        if (teclado != null) teclado.SetActive(!usaMando);
        if (mando != null) mando.SetActive(usaMando);
    }
}
