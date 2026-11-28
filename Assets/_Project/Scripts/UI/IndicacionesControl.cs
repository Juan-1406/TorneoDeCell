using TMPro;
using UnityEngine;

// Cambia las indicaciones al recibir entrada del dispositivo, sin sondear el HUD cada frame.
internal sealed class IndicacionesControl : MonoBehaviour
{
    private TMP_Text texto;
    private string teclado, mando;
    internal void Configurar(string conTeclado, string conMando)
    {
        texto = GetComponent<TMP_Text>();
        teclado = conTeclado; mando = conMando;
        Actualizar();
    }
    private void OnEnable() { EntradaJugador.DispositivoCambiado += Actualizar; Actualizar(); }
    private void OnDisable() => EntradaJugador.DispositivoCambiado -= Actualizar;
    private void Actualizar()
    {
        if (texto != null) texto.text = EntradaJugador.UsaMando ? EntradaJugador.TextoMando(mando) : teclado;
    }
}
