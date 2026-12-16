using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Torneo/Cómic narrativo")]
public sealed class ComicNarrativo : ScriptableObject
{
    private static readonly System.Collections.Generic.HashSet<string> vistosEnSesion = new System.Collections.Generic.HashSet<string>();
    // Se ejecuta tambien al entrar en Play con Domain Reload desactivado.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void IniciarSesion() => vistosEnSesion.Clear();
    // Se muestra una vez por apertura del juego, independientemente del guardado anterior.
    public bool DebeReproducir => string.IsNullOrWhiteSpace(identificador) || !vistosEnSesion.Contains(identificador);
    [Serializable]
    public sealed class Vineta
    {
        public string nombre;
        [Min(.1f)] public float segundos = 3f;
        [Tooltip("Polígono convexo en coordenadas 0–1 de la página. Origen: esquina inferior izquierda.")]
        public Vector2[] region;
    }
    [Serializable]
    public sealed class Pagina
    {
        public Texture2D imagen;
        public Vineta[] vinetas;
    }
    [Tooltip("Vacío: reproducir siempre. Un identificador propio permite recordar cada cómic por separado.")]
    public string identificador = "prologo-torneo-cell-v1";
    [Range(0f, .5f)] public float fundido = .2f;
    public AudioClip sonidoRevelar;
    [Range(0f, .5f)] public float volumen = .10f;
    public Pagina[] paginas;
    public string ClaveGuardado => "TorneoDeCell.Comic." + identificador;
    public bool Visto => !string.IsNullOrWhiteSpace(identificador) && PlayerPrefs.GetInt(ClaveGuardado, 0) == 1;
    public bool Valido
    {
        get
        {
            if (paginas == null || paginas.Length == 0) return false;
            foreach (var pagina in paginas)
            {
                if (pagina == null || pagina.imagen == null || pagina.vinetas == null || pagina.vinetas.Length == 0) return false;
                foreach (var vineta in pagina.vinetas)
                    if (vineta == null || vineta.region == null || vineta.region.Length < 3 || vineta.segundos <= 0) return false;
            }
            return true;
        }
    }
    public void MarcarVisto()
    {
        if (string.IsNullOrWhiteSpace(identificador)) return;
        vistosEnSesion.Add(identificador);
        PlayerPrefs.SetInt(ClaveGuardado, 1);
        PlayerPrefs.Save();
    }
    [ContextMenu("Reiniciar sólo el estado visto de este cómic")]
    public void ReiniciarVisto()
    {
        if (string.IsNullOrWhiteSpace(identificador)) return;
        vistosEnSesion.Remove(identificador);
        PlayerPrefs.DeleteKey(ClaveGuardado);
        PlayerPrefs.Save();
    }
}
