using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Balance de combate independiente de la importación de arte o de otros niveles.
public static class AjustarCombateDiddy
{
    public static void Run() { Preparar(); EditorApplication.Exit(0); }
    public static void Probar() { Preparar(); ProbarNivelDiddy.Run(); }
    public static void ProbarPresion() { Preparar(); ProbarNivelDiddy.RunPresion(); }
    private static void Preparar()
    {
        const string ruta = "Assets/_Project/Jefes/Diddy/Prefabs/DiddyGonzalez.prefab";
        var raiz = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            CrearNivelDiddy.Valor(raiz.GetComponent<Health>(),"vidaMaxima",1800);
            var jefe = raiz.GetComponent<DiddyGonzalez>();
            CrearNivelDiddy.Valor(jefe,"preparacion",.7f);
            CrearNivelDiddy.Valor(jefe,"descanso",.4f);
            CrearNivelDiddy.Valor(jefe,"intervaloRafaga",.17f);
            CrearNivelDiddy.Valor(jefe,"umbralSegundaToma",.65f);
            PrefabUtility.SaveAsPrefabAsset(raiz,ruta);
        }
        finally { PrefabUtility.UnloadPrefabContents(raiz); }
        var escena = EditorSceneManager.OpenScene("Assets/_Project/Escenas/Level3_Diddy.unity");
        var manager = Object.FindFirstObjectByType<LevelManager>();
        var datos = new SerializedObject(manager);
        var puntos = datos.FindProperty("puntuacion");
        puntos.FindPropertyRelative("parrysParaMaximo").intValue=12;
        puntos.FindPropertyRelative("tiempoObjetivo").floatValue=150f;
        puntos.FindPropertyRelative("tiempoParaCero").floatValue=300f;
        datos.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(escena);
        const string flashRuta = "Assets/_Project/Jefes/Diddy/Proyectiles/Prefabs/FlashDiddy.prefab";
        const string matRuta = "Assets/_Project/Jefes/Diddy/Materiales/FlashLegible.mat";
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Jefes/Diddy/Materiales/FlashDiddy.shader");
        if(shader==null||ShaderUtil.ShaderHasError(shader))throw new System.Exception("El material de flash no compila.");
        var material=AssetDatabase.LoadAssetAtPath<Material>(matRuta);
        if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,matRuta);}
        var proyectil=PrefabUtility.LoadPrefabContents(flashRuta);
        try
        {
            proyectil.GetComponent<SpriteRenderer>().sharedMaterial=material;
            proyectil.transform.localScale=Vector3.one*1.3f;
            // El sprite se lee mejor; el radio físico conserva sus 0,1625 unidades.
            proyectil.GetComponent<CircleCollider2D>().radius=.125f;
            PrefabUtility.SaveAsPrefabAsset(proyectil,flashRuta);
        }
        finally{PrefabUtility.UnloadPrefabContents(proyectil);}
        AssetDatabase.SaveAssets();
        Debug.Log("DIDDY_COMBATE_INTENSO_PREPARADO");
    }
}
