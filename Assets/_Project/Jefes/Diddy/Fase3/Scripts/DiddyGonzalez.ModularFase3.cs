using System.Collections;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    // Modular rendering is suspended until complete, independently drawn parts exist.
    // This historical partial file keeps the working whole-robot chip anticipation.
    [Header("Fichas - anticipacion de la mano")]
    [SerializeField, Min(.15f)] private float levantarManoFichas3 = .35f;
    [SerializeField, Range(.05f, .2f)] private float avisoSalvaFichas3 = .1f;
    private SpriteRenderer brilloPalma3;
    private float intensidadPalma3;

    private void PrepararVisualCompletoRobot3()
    {
        // Retire a legacy runtime adapter if this scene survived a script reload.
        var anterior=cuerpo.GetComponent<VisualModularRobotDiddy>();
        if(anterior!=null){anterior.Retirar();anterior.enabled=false;Destroy(anterior);}
        var montajeViejo=cuerpo.transform.Find("RobotDiddy");
        if(montajeViejo!=null){montajeViejo.gameObject.SetActive(false);Destroy(montajeViejo.gameObject);}
        cuerpo.enabled=true;cuerpo.transform.localPosition=Vector3.zero;
        animador.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        Pose3("Idle");
    }

    private IEnumerator PrepararManoFichas3()
    {
        // Use the existing complete robot's open-palm sheet and an independent glow.
        Pose3("Manos", levantarManoFichas3 * 3f);
        yield return EsperarPatronFichas3(levantarManoFichas3);
        animador.Play("Fase3Manos", 0, 2f / 6f); animador.speed = 0f; animador.Update(0f);
        brilloPalma3 = Visual3("Preparacion dorada de la palma", ManoRobot3,
            DibujosFase3("Fogonazo")[0], .65f, cuerpo.sortingOrder + 5);
        brilloPalma3.transform.SetParent(azotea3, true);
        intensidadPalma3 = .35f;
        // This is a real hold AFTER opening the hand, not the duration of the whole raise animation.
        yield return EsperarPatronFichas3(preparacionPatronesFichas3);
    }

    private IEnumerator AvisarSalvaFichas3()
    {
        intensidadPalma3 = 1f;
        yield return EsperarPatronFichas3(avisoSalvaFichas3);
        intensidadPalma3 = .45f;
    }

    private void ActualizarBrilloPalma3()
    {
        if (brilloPalma3 == null) return;
        Vector2 palma = ManoRobot3;
        brilloPalma3.transform.position = palma;
        brilloPalma3.color = new Color(1f, .78f, .12f, intensidadPalma3 * (.85f + .15f * Mathf.Sin(Time.time * 9f)));
        float ancho = Mathf.Lerp(.5f, .8f, intensidadPalma3);
        brilloPalma3.transform.localScale = Vector3.one * (ancho / brilloPalma3.sprite.bounds.size.x);
    }

    private IEnumerator RecuperarManoFichas3()
    {
        RetirarBrilloPalma3();
        Pose3("Manos", recuperacionFichas3 * 3f); animador.Play("Fase3Manos", 0, 4f / 6f); animador.Update(0f);
        yield return EsperarPatronFichas3(recuperacionFichas3);
    }

    private void RetirarBrilloPalma3()
    {
        if (brilloPalma3 != null) { brilloPalma3.enabled = false; Destroy(brilloPalma3.gameObject); }
        brilloPalma3 = null;
    }
}
