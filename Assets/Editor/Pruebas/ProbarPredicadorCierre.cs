using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static partial class ProbarPadrePredicador
{
    public static void Cierre()
    {
        PrepararPadrePredicadorJugable.Preparar();
        existian = claves.Select(PlayerPrefs.HasKey).ToArray(); valores = claves.Select(c => PlayerPrefs.GetInt(c)).ToArray();
        Application.logMessageReceived += RestaurarAnteError;
        Ejecutar("Logs/PadrePredicadorCierre", ProbarCierre);
    }

    private static IEnumerator ProbarCierre()
    {
        foreach (float x in new[] { -5f, 5f })
        {
            SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta"); SceneManager.LoadScene("Level2_PadrePasta");
            yield return null; yield return null;
            var padre = Object.FindFirstObjectByType<PadrePasta>(); var vida = padre.GetComponent<Health>();
            var mateo = GameObject.FindGameObjectWithTag("Player"); mateo.GetComponent<Health>().Invulnerable = true;
            Detener(padre); yield return new WaitForSeconds(7.8f);
            Llamar(padre, "RestaurarProcesion", 1); Detener(padre);
            Colocar(mateo, x, (float)Llamar(padre, "PisoProcesion", x) + .02f);
            yield return new WaitForSeconds(.2f); vida.RecibirDanio(1);
            yield return new WaitForSeconds(2.8f);
            var reposo = GameObject.Find("Mateo en reposo al cierre").GetComponent<SpriteRenderer>();
            Check(Mathf.Abs(reposo.bounds.min.y - mateo.GetComponent<Collider2D>().bounds.min.y) < .015f,
                "La pose de reposo apoya las suelas sobre el contacto físico del muelle o de la tarima");
            yield return Capturar("Fin-del-sermon-" + x, 1280, 720, Comprobar);
            yield return Capturar("Fin-ultrapanoramico-" + x, 2560, 1080, Comprobar);
            yield return Capturar("Fin-vertical-" + x, 1080, 2340, Comprobar);
            yield return Esperar(() => GameObject.Find("Resultados del combate") != null, "El cierre compacto conserva la entrega de la victoria");

            void Comprobar()
            {
                ValidarCierre();
                var placa = GameObject.Find("Cierre del sermón").GetComponent<RectTransform>();
                Vector3 centro = Camera.main.WorldToScreenPoint(mateo.GetComponent<Collider2D>().bounds.center);
                var canvas = placa.GetComponentInParent<Canvas>();
                Check(!RectTransformUtility.RectangleContainsScreenPoint(placa, centro, canvas.worldCamera),
                    "La tarjeta deja visible a Mateo en el lado " + x + " y en esta resolución");
            }
        }
        RestaurarPreferencias();
    }
}
