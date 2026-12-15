using UnityEngine;

public sealed class AmbienteCabanaDiddy : MonoBehaviour
{
    [SerializeField] private Sprite[] brindis;
    private SpriteRenderer invitado;
    private static Sprite spriteMadera;

    private void Awake()
    {
        if (brindis != null && brindis.Length > 0)
        {
            invitado = new GameObject("Flaitiano · brindis en el muelle").AddComponent<SpriteRenderer>();
            invitado.transform.SetParent(transform,false);
            invitado.transform.position = new Vector3(4f,-1.8f,0);
            invitado.transform.localScale = Vector3.one*.57f;
            invitado.sortingOrder = -85;
            invitado.color = new Color(.86f,.78f,.75f);
        }
        CrearPlataformasFase1();
    }

    private void CrearPlataformasFase1()
    {
        var ground = GameObject.Find("Ground");
        if (ground == null || !ground.TryGetComponent(out Collider2D colSuelo)) return;
        float suelo = colSuelo.bounds.max.y;
        PlataformaMadera("Plataforma madera izquierda", -4.6f, suelo + 2.15f, 3.3f, new Vector2(.75f, .18f), .72f, 0f);
        PlataformaMadera("Plataforma madera centro", 0.0f, suelo + 3.70f, 3.5f, new Vector2(1.05f, .22f), .65f, Mathf.PI * .5f);
        PlataformaMadera("Plataforma madera derecha", 4.7f, suelo + 2.15f, 3.3f, new Vector2(.75f, .18f), .72f, Mathf.PI);
    }

    private void PlataformaMadera(string nombre, float x, float y, float ancho, Vector2 amplitud, float frecuencia, float fase)
    {
        Sprite s = ObtenerSpriteMadera();
        var go = new GameObject(nombre);
        go.layer = LayerMask.NameToLayer("Ground");
        float factor = ancho / s.bounds.size.x;
        float alto = s.bounds.size.y * factor;
        go.transform.position = new Vector3(x, y - alto * .5f, 0f);
        go.transform.localScale = new Vector3(factor, factor, 1f);
        go.transform.SetParent(transform, true);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = -2;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(s.bounds.size.x * .94f, .22f / factor);
        col.offset = new Vector2(0f, s.bounds.size.y * .5f - (.11f / factor));
        col.usedByEffector = true;

        var ef = go.AddComponent<PlatformEffector2D>();
        ef.useOneWay = true;
        ef.useOneWayGrouping = true;
        ef.surfaceArc = 165f;

        var comp = go.AddComponent<PlataformaRobotDiddy>();
        comp.ConfigurarMovimiento(amplitud, frecuencia, fase);
    }

    private static Sprite ObtenerSpriteMadera()
    {
        if (spriteMadera != null) return spriteMadera;
        const int w = 64, h = 14;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color borde = new Color32(42, 22, 13, 255);
        Color luz = new Color32(228, 166, 92, 255);
        Color medio = new Color32(186, 118, 52, 255);
        Color sombra = new Color32(118, 66, 28, 255);
        Color soporte = new Color32(84, 44, 18, 255);
        Color clavo = new Color32(246, 206, 132, 255);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = Color.clear;
                bool tabla = y >= 5 && y <= 13;
                bool viga = (x >= 7 && x <= 11 || x >= 52 && x <= 56) && y >= 1 && y < 5;
                if (tabla)
                {
                    if (y == 13 || y == 5 || x == 0 || x == w - 1) c = borde;
                    else if (y >= 11) c = luz;
                    else if (y <= 6) c = sombra;
                    else c = ((x / 8 + y) % 5 == 0) ? sombra : medio;

                    if (y == 9 && (x == 9 || x == 54 || x == 31 || x == 32)) c = clavo;
                    if (y == 8 && (x == 21 || x == 42)) c = borde;
                }
                else if (viga)
                {
                    c = (y == 1 || x == 7 || x == 11 || x == 52 || x == 56) ? borde : soporte;
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        spriteMadera = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 20f);
        return spriteMadera;
    }
    private void Update()
    {
        if (invitado != null)
        {
            float t = Time.time % 6f;
            int frame = t < 2f ? Mathf.FloorToInt(t*4f) : 0;
            invitado.sprite = brindis[Mathf.Clamp(frame > 4 ? 8-frame : frame,0,brindis.Length-1)];
        }
    }
}
