using UnityEngine;

public sealed partial class PadrePasta
{
    internal const float ParadaDerechaPredicador = 7.2f;
    private Collider2D muroDerechoProcesion, tarimaProcesion;
    private Vector3 posicionMuroPrimeraFase;
    private Vector2 limitesPrimeraFase;
    private bool arenaProcesionAbierta;
    private Collider2D tarimaOriginalProcesion;
    private bool tarimaOriginalActiva;
    private GameObject accesoTarima;
    private Mesh mallaAccesoTarima;
    private PhysicsMaterial2D contactoAccesoTarima;
    private Vector2[] perfilAccesoTarima;

    private void AbrirArenaPredicador()
    {
        if (arenaProcesionAbierta) return;
        Collider2D suelo = null;
        foreach (var c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (c.gameObject.scene != gameObject.scene) continue;
            if (c.name == "Ground") suelo = c;
            else if (c.name == "MuroDer") muroDerechoProcesion = c;
            else if (c.name == "Escenario de madera") tarimaProcesion = c;
        }
        if (suelo == null || muroDerechoProcesion == null) return;
        limitesPrimeraFase = limitesMuelle;
        posicionMuroPrimeraFase = muroDerechoProcesion.transform.position;
        // Conserva una pared de contención en el borde real del muelle.
        muroDerechoProcesion.transform.position += Vector3.right * (suelo.bounds.max.x - muroDerechoProcesion.bounds.min.x);
        limitesMuelle = new Vector2(limitesMuelle.x, suelo.bounds.max.x - .25f);
        CrearAccesoTarima(suelo.bounds.max.y);
        arenaProcesionAbierta = true;
        Physics2D.SyncTransforms();
    }

    private float SueloEcosPredicador => tarimaProcesion != null ? Mathf.Max(alturaMuelle, tarimaProcesion.bounds.max.y) : alturaMuelle;

    private void CrearAccesoTarima(float piso)
    {
        if (tarimaProcesion == null) return;
        Bounds tarima = tarimaProcesion.bounds;
        float subida = tarima.max.y - piso;
        if (subida <= .01f) return;
        // Por debajo del umbral de impacto lateral del dash: se puede entrar desde suelo plano.
        float inicio = tarima.min.x - Mathf.Max(2.2f, subida / .09f);
        perfilAccesoTarima = new[] { new Vector2(inicio, piso), new Vector2(tarima.min.x, tarima.max.y),
            new Vector2(tarima.max.x, tarima.max.y), new Vector2(tarima.max.x, tarima.min.y), new Vector2(inicio, tarima.min.y) };
        accesoTarima = new GameObject("Acceso continuo a la tarima");
        accesoTarima.transform.SetParent(transform.parent, true);
        accesoTarima.layer = LayerMask.NameToLayer("Ground");
        var superficie = accesoTarima.AddComponent<PolygonCollider2D>(); superficie.points = perfilAccesoTarima;
        contactoAccesoTarima = new PhysicsMaterial2D("Paso de tarima sin fricción lateral") { friction = 0, bounciness = 0 };
        superficie.sharedMaterial = contactoAccesoTarima;
        // Una sola superficie une la pendiente y la tarima, sin una arista vertical entre ambas.
        tarimaOriginalProcesion = tarimaProcesion; tarimaOriginalActiva = tarimaProcesion.enabled;
        tarimaOriginalProcesion.enabled = false; tarimaProcesion = superficie;

        mallaAccesoTarima = new Mesh { name = "Tablones de acceso a la tarima" };
        mallaAccesoTarima.vertices = new[] { new Vector3(inicio, piso), new Vector3(tarima.min.x, tarima.max.y),
            new Vector3(tarima.min.x, piso - .1f), new Vector3(inicio, piso - .1f) };
        mallaAccesoTarima.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mallaAccesoTarima.colors32 = new[] { new Color32(164, 104, 56, 255), new Color32(184, 123, 69, 255),
            new Color32(93, 52, 34, 255), new Color32(93, 52, 34, 255) };
        mallaAccesoTarima.RecalculateBounds();
        accesoTarima.AddComponent<MeshFilter>().sharedMesh = mallaAccesoTarima;
        var dibujo = accesoTarima.AddComponent<MeshRenderer>(); dibujo.sharedMaterial = materialLineas; dibujo.sortingOrder = 5;
        DibujarTablaAcceso(perfilAccesoTarima[0], perfilAccesoTarima[1], .035f, new Color32(242, 184, 100, 255));
        for (int i = 1; i <= 7; i++)
        {
            Vector2 borde = Vector2.Lerp(perfilAccesoTarima[0], perfilAccesoTarima[1], i / 8f);
            DibujarTablaAcceso(new Vector2(borde.x, piso - .09f), borde, .022f, new Color32(91, 54, 36, 255));
        }
    }

    private void DibujarTablaAcceso(Vector2 a, Vector2 b, float ancho, Color color)
    {
        var linea = new GameObject("Borde de tablón").AddComponent<LineRenderer>();
        linea.transform.SetParent(accesoTarima.transform, false); linea.sharedMaterial = materialLineas;
        linea.positionCount = 2; linea.SetPosition(0, a); linea.SetPosition(1, b);
        linea.widthMultiplier = ancho; linea.startColor = linea.endColor = color; linea.sortingOrder = 6;
    }

    private float LimitarContraTarima(Vector2 origen, Vector2 direccion, float alcance)
    {
        if (perfilAccesoTarima == null) return alcance;
        for (int i = 0; i < perfilAccesoTarima.Length; i++)
        {
            Vector2 a = perfilAccesoTarima[i], lado = perfilAccesoTarima[(i + 1) % perfilAccesoTarima.Length] - a;
            float cruz = direccion.x * lado.y - direccion.y * lado.x;
            if (Mathf.Abs(cruz) < .0001f) continue;
            Vector2 diferencia = a - origen;
            float distancia = (diferencia.x * lado.y - diferencia.y * lado.x) / cruz;
            float fraccion = (diferencia.x * direccion.y - diferencia.y * direccion.x) / cruz;
            if (distancia >= 0 && fraccion >= 0 && fraccion <= 1) alcance = Mathf.Min(alcance, distancia);
        }
        return alcance;
    }

    private void CerrarArenaPredicador()
    {
        if (!arenaProcesionAbierta) return;
        if (tarimaOriginalProcesion != null) tarimaOriginalProcesion.enabled = tarimaOriginalActiva;
        if (accesoTarima != null) { accesoTarima.SetActive(false); Destroy(accesoTarima); }
        if (mallaAccesoTarima != null) Destroy(mallaAccesoTarima);
        if (contactoAccesoTarima != null) Destroy(contactoAccesoTarima);
        perfilAccesoTarima = null; tarimaProcesion = tarimaOriginalProcesion;
        if (muroDerechoProcesion != null) muroDerechoProcesion.transform.position = posicionMuroPrimeraFase;
        limitesMuelle = limitesPrimeraFase; arenaProcesionAbierta = false;
    }
}
