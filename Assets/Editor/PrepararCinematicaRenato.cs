using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PrepararCinematicaRenato
{
    [MenuItem("Torneo/Configurar cinemáticas de René")]
    public static void Run()
    {
        const string ruta = "Assets/_Project/Prefabs/Bosses/BossRenato.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            var componente = prefab.GetComponent<CinematicaRenato>();
            if (componente == null) componente = prefab.AddComponent<CinematicaRenato>();
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Sprites/Bosses/RenatoExpresivo/Renato_Final2026.png").OfType<Sprite>().ToArray();
            Sprite Pose(int fila, int columna) => sprites.Single(s => s.name == $"RenatoFinal_{fila:00}_{columna:00}");
            var datos = new SerializedObject(componente);
            void Asignar(string propiedad, Object valor) => datos.FindProperty(propiedad).objectReferenceValue = valor;
            Asignar("agachado", Pose(3, 0)); Asignar("dePie", Pose(0, 0));
            Asignar("lentes", Pose(3, 1)); Asignar("orden", Pose(2, 3));
            Asignar("retrato", Pose(0, 0));
            var grito = datos.FindProperty("grito"); grito.arraySize = 2;
            grito.GetArrayElementAtIndex(0).objectReferenceValue = Pose(5, 0);
            grito.GetArrayElementAtIndex(1).objectReferenceValue = Pose(5, 1);
            var recursos = Resources.Load<RecursosRenatoFinal>("RenatoFinal");
            if (recursos != null)
            {
                Asignar("impactoAterrizaje", recursos.golpeMano);
                Asignar("energia", recursos.traslado);
            }
            // No reutilizar la transformación como grito: se reserva para la fase dorada.
            datos.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab, ruta);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        AssetDatabase.SaveAssets();
        Debug.Log("Cinemáticas conectadas al prefab original de René. Grito y risa opcionales en el Inspector.");
    }
}
