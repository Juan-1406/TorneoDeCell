using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Sólo pertenece al Editor: las pruebas usan la progresión real y restauran sus preferencias al salir.
internal static class RespaldoProgresoPruebas
{
    private static readonly Dictionary<string, int?> originales = new Dictionary<string, int?>();
    internal static void Iniciar()
    {
        if (!Application.isBatchMode || originales.Count > 0) return;
        for (int i = 0; i < 4; i++) Guardar("jefe_derrotado_" + i);
        Guardar("padre_pasta_fase_1_superada");
        foreach (string escena in new[] { "Level1_Renato", "Level2_PadrePasta", "Level3_Diddy", "Level4_Diddy", "Level3_JBL", "Level4_JBL" })
        { Guardar("record_nivel_" + escena); Guardar("record_coop_nivel_" + escena); }
        EditorApplication.playModeStateChanged += AlSalir;
        EditorApplication.quitting += Restaurar;
        AssemblyReloadEvents.beforeAssemblyReload += Restaurar;
    }
    private static void Guardar(string clave) => originales[clave] = PlayerPrefs.HasKey(clave) ? PlayerPrefs.GetInt(clave) : (int?)null;
    private static void AlSalir(PlayModeStateChange estado) { if (estado == PlayModeStateChange.ExitingPlayMode) Restaurar(); }
    private static void Restaurar()
    {
        foreach (var dato in originales)
            if (dato.Value.HasValue) PlayerPrefs.SetInt(dato.Key, dato.Value.Value); else PlayerPrefs.DeleteKey(dato.Key);
        PlayerPrefs.Save(); originales.Clear();
        EditorApplication.playModeStateChanged -= AlSalir;
        EditorApplication.quitting -= Restaurar;
        AssemblyReloadEvents.beforeAssemblyReload -= Restaurar;
    }
}
