using Unity.Cinemachine;
using UnityEngine;

// Cambia únicamente el objetivo: Cinemachine conserva su suavizado, encuadre y límites.
[DisallowMultipleComponent, DefaultExecutionOrder(-5)]
internal sealed class SeguimientoCamaraCooperativo : MonoBehaviour
{
    private CinemachineCamera camara;
    private Health mateo, lucas;
    private Transform original, ultimo;

    internal static void Iniciar(Health principal, Health companero)
    {
        foreach (var vista in FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // Las cámaras fijas o dedicadas a otra puesta en escena conservan su funcionamiento.
            if (vista.gameObject.scene != principal.gameObject.scene || vista.Target.TrackingTarget != principal.transform) continue;
            var seguimiento = vista.GetComponent<SeguimientoCamaraCooperativo>();
            if (seguimiento == null) seguimiento = vista.gameObject.AddComponent<SeguimientoCamaraCooperativo>();
            seguimiento.camara = vista; seguimiento.mateo = principal; seguimiento.lucas = companero;
            seguimiento.original = seguimiento.ultimo = vista.Target.TrackingTarget;
        }
    }

    private static bool Vivo(Health jugador) => jugador != null && jugador.VidaActual > 0 && jugador.gameObject.activeInHierarchy;

    private void Update()
    {
        if (camara == null || !ConfiguracionCooperativo.EsCooperativo) return;
        var actual = camara.Target.TrackingTarget;
        // Una cinemática puede tomar el objetivo temporalmente; no se lo quitamos.
        if (actual != ultimo && actual != original) return;
        Transform siguiente = Vivo(mateo) ? original : Vivo(lucas) ? lucas.transform : null;
        if (actual == siguiente) return;
        // Sin supervivientes, el compositor deja de desplazarse hasta que alguien reaparece.
        // No se invalida el estado de Cinemachine: el cambio y el regreso conservan su amortiguación.
        camara.Target.TrackingTarget = ultimo = siguiente;
    }

    private void OnDisable()
    {
        if (camara != null && camara.Target.TrackingTarget == ultimo)
            camara.Target.TrackingTarget = original;
    }
}
