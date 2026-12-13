using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class PrepararAnimaciones2026
{
    private const string Base = "Assets/_Project/Jugador/Mateo/Animaciones";
    [MenuItem("Torneo/Preparar animaciones 2026")]
    public static void Run()
    {
        AssetDatabase.Refresh();
        Directory.CreateDirectory(Base);
        var referencia = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jugador/Mateo/Sprites/Mateo_Reposo.png").OfType<Sprite>().First();
        Sprite[] mateo = Cortar("Assets/_Project/Jugador/Mateo/Sprites/Mateo_Acciones2026.png", 6, 4, referencia.bounds.size.y, referencia.bounds.min.y, true);
        Sprite[] cell = Cortar("Assets/_Project/Enemigos/CellJunior/Sprites/CellJunior_Vuelo2026.png", 6, 6, 1.5857f, 0f, false);
        Sprite[] parry = Cortar("Assets/_Project/Compartido/Efectos/Sprites/Parry_Estados.png", 8, 3, 1.8f, 0f, false, true);
        Sprite[] Fila(Sprite[] hoja, int fila, int columnas) => hoja.Skip(fila * columnas).Take(columnas).ToArray();
        var agacharse = Fila(mateo, 0, 6);
        var defensa = Fila(mateo, 3, 6);
        var controladorMateo = Controlador("Mateo", new[] {
            Clip("Agacharse", agacharse, 40f), Clip("Levantarse", agacharse.Reverse().ToArray(), 50f),
            Clip("AgachadoReposo", agacharse.Skip(4).ToArray(), 4f, true),
            Clip("CaminarAgachado", Fila(mateo, 1, 6), 12f, true),
            Clip("DobleSalto", Fila(mateo, 2, 6), 16f),
            Clip("ParryIntento", defensa, 30f), Clip("ParryNormal", defensa, 6f / .28f),
            Clip("ParryPerfecto", defensa, 6f / .38f) });
        var controladorParry = Controlador("Parry", new[] {
            Clip("Intento", Fila(parry,0,8).Skip(1).ToArray(), 35f),
            Clip("Normal", Fila(parry,1,8), 8f / .28f), Clip("Perfecto", Fila(parry,2,8), 8f / .38f) });
        AnimatorController ControllerCell(string nombre, int fila)
        {
            var vuelo = Fila(cell, fila + 1, 6);
            var ataque = Fila(cell, fila + 2, 6);
            return Controlador(nombre, new[] { Clip(nombre+"_Reposo", Fila(cell,fila,6),12f,true),
                Clip(nombre+"_Desplazar",vuelo,12f,true), Clip(nombre+"_PrepararGolpe",ataque.Take(2).ToArray(),8f,true),
                Clip(nombre+"_IniciarVuelo",new[]{ataque[0],ataque[1],vuelo[0]},18f),
                Clip(nombre+"_FinalizarVuelo",new[]{vuelo[5],ataque[5],cell[fila*6]},18f),
                Clip(nombre+"_PrepararProyectil",ataque.Take(2).ToArray(),8f,true),
                Clip(nombre+"_Golpear",ataque.Skip(2).Take(2).ToArray(),12f),
                Clip(nombre+"_Disparar",ataque.Skip(2).Take(2).ToArray(),12f),
                Clip(nombre+"_Recuperar",ataque.Skip(4).ToArray(),10f) }, nombre+"_");
        }
        var rojo = ControllerCell("CellRojo",0);
        var morado = ControllerCell("CellMorado",3);
        string recurso = "Assets/_Project/Resources/AnimacionesCombate.asset";
        var datos = AssetDatabase.LoadAssetAtPath<RecursosAnimacionesCombate>(recurso);
        if (datos == null) { datos = ScriptableObject.CreateInstance<RecursosAnimacionesCombate>(); AssetDatabase.CreateAsset(datos,recurso); }
        datos.mateo = controladorMateo; datos.parry = controladorParry;
        datos.cellRojo = rojo; datos.cellMorado = morado; EditorUtility.SetDirty(datos);
        PrepararVarianteMorada();
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("Animaciones preparadas: 24 Mateo, 36 Cell, 24 VFX; clips y controladores conectados a Resources.");
    }

    private static Sprite[] Cortar(string ruta, int columnas, int filas, float alturaReferencia, float pies, bool humano, bool efecto = false)
    {
        var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Multiple;
        importador.isReadable = true; importador.mipmapEnabled = false;
        importador.alphaIsTransparency = true; importador.alphaSource = TextureImporterAlphaSource.FromInput;
        importador.filterMode = FilterMode.Point; importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.maxTextureSize = 4096; importador.npotScale = TextureImporterNPOTScale.None;
        importador.SaveAndReimport();
        var textura = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        Color32[] pixeles = textura.GetPixels32();
        int ancho = textura.width, alto = textura.height;
        Rect Celda(int x, int y) { int x0 = Mathf.RoundToInt(x * ancho / (float)columnas), x1 = Mathf.RoundToInt((x+1)*ancho/(float)columnas);
            int y0 = Mathf.RoundToInt((filas-y-1)*alto/(float)filas), y1 = Mathf.RoundToInt((filas-y)*alto/(float)filas);
            return new Rect(x0,y0,x1-x0,y1-y0); }
        int MinY(Rect rect) { for (int y=(int)rect.yMin; y<rect.yMax; y++) for(int x=(int)rect.xMin;x<rect.xMax;x++)
            if(pixeles[y*ancho+x].a>140) return y-(int)rect.yMin; return 0; }
        int MaxY(Rect rect) { for (int y=(int)rect.yMax-1;y>=rect.yMin;y--) for(int x=(int)rect.xMin;x<rect.xMax;x++)
            if(pixeles[y*ancho+x].a>140) return y-(int)rect.yMin; return (int)rect.height; }
        Rect primera=Celda(0,0);
        float ppu = efecto ? primera.width / 1.8f : (MaxY(primera)-MinY(primera)+1) / alturaReferencia;
        importador.spritePixelsPerUnit = ppu;
        var cortes = new SpriteMetaData[columnas*filas];
        for(int y=0;y<filas;y++) for(int x=0;x<columnas;x++)
        {
            Rect rect=Celda(x,y);
            float pivotY = humano ? ((y==2 ? MinY(primera) : MinY(rect)) - pies*ppu) / rect.height : .5f;
            cortes[y*columnas+x] = new SpriteMetaData { name=$"Cuadro_{y:D2}_{x:D2}", rect=rect,
                alignment=(int)SpriteAlignment.Custom, pivot=new Vector2(.5f,pivotY) };
        }
#pragma warning disable 618
        importador.spritesheet=cortes;
#pragma warning restore 618
        importador.SaveAndReimport();
        importador.isReadable=false;
        importador.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    }

    private static AnimationClip Clip(string nombre, Sprite[] cuadros, float fps, bool repetir = false)
    {
        string ruta=(nombre.StartsWith("Cell") ? "Assets/_Project/Enemigos/CellJunior/Animaciones" : Base)+"/"+nombre+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
        if(clip==null) { clip=new AnimationClip(); AssetDatabase.CreateAsset(clip,ruta); }
        clip.name=nombre; clip.frameRate=fps;
        var claves=new ObjectReferenceKeyframe[cuadros.Length+1];
        for(int i=0;i<claves.Length;i++) claves[i]=new ObjectReferenceKeyframe {time=i/fps,value=cuadros[Mathf.Min(i,cuadros.Length-1)]};
        AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),claves);
        var ajustes=AnimationUtility.GetAnimationClipSettings(clip); ajustes.loopTime=repetir; AnimationUtility.SetAnimationClipSettings(clip,ajustes);
        EditorUtility.SetDirty(clip); return clip;
    }
    private static AnimatorController Controlador(string nombre, AnimationClip[] clips, string quitar = "")
    {
        string ruta=(nombre.StartsWith("Cell") ? "Assets/_Project/Enemigos/CellJunior/Animaciones" : Base)+"/"+nombre+".controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
        if(controller==null) controller=AnimatorController.CreateAnimatorControllerAtPath(ruta);
        var maquina=controller.layers[0].stateMachine;
        foreach(var clip in clips)
        {
            string estado=clip.name.StartsWith(quitar) ? clip.name.Substring(quitar.Length) : clip.name;
            var existente=maquina.states.FirstOrDefault(s=>s.state.name==estado).state;
            if(existente==null) existente=maquina.AddState(estado);
            existente.motion=clip; existente.writeDefaultValues=false;
        }
        EditorUtility.SetDirty(controller); return controller;
    }
    private static void PrepararVarianteMorada()
    {
        const string rojo="Assets/_Project/Enemigos/CellJunior/Prefabs/CellVolador.prefab";
        const string ruta="Assets/_Project/Enemigos/CellJunior/Prefabs/CellVoladorMorado.prefab";
        if(AssetDatabase.LoadAssetAtPath<GameObject>(ruta)!=null) { AjustarReposoMorado(ruta); RepararReferenciaMorada(ruta); return; }
        var copia=PrefabUtility.LoadPrefabContents(rojo);
        try
        {
            copia.name="CellVoladorMorado";
            var visual=new SerializedObject(copia.GetComponent<AnimacionVueloCellJunior>());
            visual.FindProperty("camisetaMorada").boolValue=true; visual.ApplyModifiedPropertiesWithoutUndo();
            var enemigo=new SerializedObject(copia.GetComponent<EnemigoMenor>());
            var tirador=new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Enemigos/CellJunior/Prefabs/EnemigoMenorDistancia.prefab").GetComponent<EnemigoMenor>());
            enemigo.FindProperty("proyectilesEnVuelo").boolValue=true;
            enemigo.FindProperty("proyectilPrefab").objectReferenceValue=tirador.FindProperty("proyectilPrefab").objectReferenceValue;
            enemigo.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(copia,ruta);
        }
        finally { PrefabUtility.UnloadPrefabContents(copia); }
        AjustarReposoMorado(ruta);
        // Una aparición aérea existente pasa a la variante morada. Se conservan cupos, recompensas y tiempos.
        string escena="Assets/_Project/Escenas/Level1_Renato.unity";
        string texto=File.ReadAllText(escena), guidRojo=AssetDatabase.AssetPathToGUID(rojo), guidMorado=AssetDatabase.AssetPathToGUID(ruta);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(AssetDatabase.LoadAssetAtPath<GameObject>(ruta).GetComponent<EnemigoMenor>(), out string _, out long identificador);
        var coincidencias=Regex.Matches(texto,@"prefab: \{fileID: [-\d]+, guid: "+guidRojo+@", type: 3\}");
        if(coincidencias.Count>1)
        {
            var coincidencia=coincidencias[1];
            texto=texto.Remove(coincidencia.Index,coincidencia.Length).Insert(coincidencia.Index,$"prefab: {{fileID: {identificador}, guid: {guidMorado}, type: 3}}");
            File.WriteAllText(escena,texto);
        }
    }
    private static void RepararReferenciaMorada(string ruta)
    {
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(AssetDatabase.LoadAssetAtPath<GameObject>(ruta).GetComponent<EnemigoMenor>(), out string guid, out long id);
        string escena="Assets/_Project/Escenas/Level1_Renato.unity";
        string texto=File.ReadAllText(escena);
        string reparado=Regex.Replace(texto,@"prefab: \{fileID: [-\d]+, guid: "+guid+@", type: 3\}", $"prefab: {{fileID: {id}, guid: {guid}, type: 3}}");
        if(reparado!=texto) File.WriteAllText(escena,reparado);
    }
    private static void AjustarReposoMorado(string ruta)
    {
        var copia=PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            var referencia=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Enemigos/CellJunior/Prefabs/EnemigoMenorDistancia.prefab").GetComponent<PresentacionEnemigoMenor>();
            var presentacion=copia.GetComponent<PresentacionEnemigoMenor>();
            presentacion.Animador.runtimeAnimatorController=referencia.Animador.runtimeAnimatorController;
            presentacion.Imagen.sprite=referencia.Imagen.sprite;
            PrefabUtility.SaveAsPrefabAsset(copia,ruta);
        }
        finally { PrefabUtility.UnloadPrefabContents(copia); }
    }
}
