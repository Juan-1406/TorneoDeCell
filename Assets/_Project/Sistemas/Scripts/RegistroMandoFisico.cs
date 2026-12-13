using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Diagnóstico voluntario de la build de prueba. Sólo registra acciones procedentes de dispositivos nativos.
internal sealed class RegistroMandoFisico : MonoBehaviour
{
    internal static bool Activo { get; private set; }
    private string archivo;
    private readonly List<string> pendientes = new List<string>();
    private float siguienteEje;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        Activo = false;
#if DEVELOPMENT_BUILD
        string[] argumentos = Environment.GetCommandLineArgs();
        int indice = Array.IndexOf(argumentos, "-registroMando");
        if (Array.IndexOf(argumentos, "-pruebaMando") < 0 || indice < 0 || indice + 1 >= argumentos.Length) return;
        Activo = true;
        UnityEngine.Rendering.DebugManager.instance.enableRuntimeUI = false;
        var objeto = new GameObject("Registro de la prueba física");
        DontDestroyOnLoad(objeto);
        var registro = objeto.AddComponent<RegistroMandoFisico>();
        registro.archivo = argumentos[indice + 1];
        Directory.CreateDirectory(Path.GetDirectoryName(registro.archivo));
        File.WriteAllText(registro.archivo, "PRUEBA FÍSICA · Sólo dispositivos nativos; las pruebas de mando virtual se registran aparte.\n");
        foreach (Gamepad mando in Gamepad.all) registro.AnotarDispositivo(mando);
        InputSystem.onActionChange += registro.AlAccionar;
        InputSystem.onDeviceChange += registro.AlConectar;
        SceneManager.sceneLoaded += registro.AlCargar;
#endif
    }

    private void AnotarDispositivo(Gamepad mando)
    {
        if (mando.native) pendientes.Add($"DISPOSITIVO NATIVO: {mando.displayName}; layout={mando.layout}; producto={mando.description.product}");
    }
    private void AlConectar(InputDevice dispositivo, InputDeviceChange cambio)
    {
        if (dispositivo is Gamepad mando && (cambio == InputDeviceChange.Added || cambio == InputDeviceChange.Reconnected)) AnotarDispositivo(mando);
    }
    private void AlCargar(Scene escena, LoadSceneMode modo) => pendientes.Add("ESCENA: " + escena.name);
    private void AlAccionar(object objeto, InputActionChange cambio)
    {
        if (cambio != InputActionChange.ActionPerformed || !(objeto is InputAction accion) ||
            !(accion.activeControl?.device is Gamepad mando) || !mando.native) return;
        if (accion.actionMap?.name != "Player" && accion.actionMap?.name != "UI") return;
        if (accion.type != InputActionType.Button)
        {
            if (Time.unscaledTime < siguienteEje || accion.ReadValue<Vector2>().sqrMagnitude < .04f) return;
            siguienteEje = Time.unscaledTime + .15f;
        }
        pendientes.Add($"MANDO NATIVO {mando.displayName}: {accion.actionMap?.name}/{accion.name} ({accion.activeControl.name})");
    }
    private void LateUpdate()
    {
        if (pendientes.Count == 0 || string.IsNullOrEmpty(archivo)) return;
        string foco = EventSystem.current?.currentSelectedGameObject?.name ?? "sin control UI seleccionado";
        var jugador = GameObject.FindGameObjectWithTag("Player");
        string postura = jugador != null && jugador.TryGetComponent(out PlayerMovement movimiento)
            ? $"; agachado={movimiento.Agachado}; posición={jugador.transform.position}" : "";
        foreach (string linea in pendientes)
            File.AppendAllText(archivo, $"{DateTime.UtcNow:O} [{SceneManager.GetActiveScene().name}] {linea}; foco={foco}; pausa={SesionJuego.EnPausa}{postura}\n");
        pendientes.Clear();
    }
    private void OnDestroy()
    {
        InputSystem.onActionChange -= AlAccionar;
        InputSystem.onDeviceChange -= AlConectar;
        SceneManager.sceneLoaded -= AlCargar;
    }
}
