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
    private Material materialAccesoTarima;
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

        DibujarAccesoPintado(inicio, piso, tarima.min.x, tarima.max.y);
    }

    private void DibujarAccesoPintado(float inicio, float piso, float final, float alto)
    {
        var madera = artePredicador.atardecer;
        materialAccesoTarima = new Material(materialLineas) { name = "Madera pintada del muelle", mainTexture = madera.texture };
        var puntos = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var indices = new System.Collections.Generic.List<int>();
        // Las muestras proceden del propio fondo: misma veta, iluminación, contorno y paleta.
        Cara(new[] { new Vector3(inicio, piso), new Vector3(final, alto),
            new Vector3(final, piso), new Vector3(inicio, piso) }, new Rect(760, 82, 325, 42));
        Cara(new[] { new Vector3(inicio, piso + .006f), new Vector3(final, alto + .006f),
            new Vector3(final, alto - .065f), new Vector3(inicio, piso - .006f) }, new Rect(760, 116, 325, 7));
        mallaAccesoTarima = new Mesh { name = "Acceso con madera y remate pintados" };
        mallaAccesoTarima.SetVertices(puntos); mallaAccesoTarima.SetUVs(0, uv); mallaAccesoTarima.SetTriangles(indices, 0);
        var colores = new Color32[puntos.Count]; for (int i = 0; i < colores.Length; i++) colores[i] = Color.white;
        mallaAccesoTarima.colors32 = colores; mallaAccesoTarima.RecalculateBounds();
        accesoTarima.AddComponent<MeshFilter>().sharedMesh = mallaAccesoTarima;
        var dibujo = accesoTarima.AddComponent<MeshRenderer>(); dibujo.sharedMaterial = materialAccesoTarima; dibujo.sortingOrder = 5;

        void Cara(Vector3[] vertices, Rect muestra)
        {
            int primero = puntos.Count; puntos.AddRange(vertices);
            Rect region = madera.textureRect;
            Vector2 Normalizar(float x, float y) => new Vector2((region.x + x * region.width / 1672f) / madera.texture.width,
                (region.y + y * region.height / 941f) / madera.texture.height);
            uv.Add(Normalizar(muestra.xMin, muestra.yMax)); uv.Add(Normalizar(muestra.xMax, muestra.yMax));
            uv.Add(Normalizar(muestra.xMax, muestra.yMin)); uv.Add(Normalizar(muestra.xMin, muestra.yMin));
            indices.AddRange(new[] { primero, primero + 1, primero + 2, primero, primero + 2, primero + 3 });
        }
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
        if (materialAccesoTarima != null) Destroy(materialAccesoTarima);
        if (contactoAccesoTarima != null) Destroy(contactoAccesoTarima);
        perfilAccesoTarima = null; tarimaProcesion = tarimaOriginalProcesion;
        if (muroDerechoProcesion != null) muroDerechoProcesion.transform.position = posicionMuroPrimeraFase;
        limitesMuelle = limitesPrimeraFase; arenaProcesionAbierta = false;
    }
}
