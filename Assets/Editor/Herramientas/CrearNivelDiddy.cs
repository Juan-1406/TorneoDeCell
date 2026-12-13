using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CrearNivelDiddy
{
    private const string Arte = "Assets/_Project/Jefes/Diddy/Sprites/";
    private const string Animaciones = "Assets/_Project/Jefes/Diddy/Animaciones/";
    private const string Escena = "Assets/_Project/Escenas/Level3_Diddy.unity";
    internal static void Valor(Object objeto, string nombre, object valor)
    {
        var datos = new SerializedObject(objeto);
        var campo = datos.FindProperty(nombre);
        if (valor is string texto) campo.stringValue = texto;
        else if (valor is int entero) campo.intValue = entero;
        else if (valor is float numero) campo.floatValue = numero;
        else campo.objectReferenceValue = (Object)valor;
        datos.ApplyModifiedPropertiesWithoutUndo();
    }
    public static void Run()
    {
        if (File.Exists(Escena)) throw new InvalidOperationException("El nivel ya existe. Conserva su edición manual.");
        AssetDatabase.Refresh();
        Sprite[] cuadros = ImportarPersonaje();
        var fondoImportador = (TextureImporter)AssetImporter.GetAtPath(Arte+"CanchaRodaje.png");
        fondoImportador.textureType = TextureImporterType.Sprite;
        fondoImportador.spritePixelsPerUnit = 100;
        fondoImportador.filterMode = FilterMode.Point;
        fondoImportador.mipmapEnabled = false;
        fondoImportador.textureCompression = TextureImporterCompression.Uncompressed;
        fondoImportador.maxTextureSize = 4096;
        fondoImportador.SaveAndReimport();
        var fondo = AssetDatabase.LoadAssetAtPath<Sprite>(Arte+"CanchaRodaje.png");
        Directory.CreateDirectory(Animaciones);
        var controlador = AnimatorController.CreateAnimatorControllerAtPath(Animaciones+"Diddy.controller");
        void Clip(string nombre, int[] indices, float duracion, bool bucle)
        {
            var clip = new AnimationClip { name = nombre, frameRate = 12 };
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),
                indices.Select((indice,i)=>new ObjectReferenceKeyframe { time=i*duracion/indices.Length,value=cuadros[indice] }).ToArray());
            var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
            ajustes.loopTime = bucle;
            ajustes.stopTime = duracion;
            AnimationUtility.SetAnimationClipSettings(clip,ajustes);
            AssetDatabase.CreateAsset(clip,Animaciones+nombre+".anim");
            var estado = controlador.layers[0].stateMachine.AddState(nombre);
            estado.motion = clip;
            estado.writeDefaultValues = false;
        }
        Clip("Reposo",new[]{0,1,0,2,0,3},1.6f,true);
        Clip("Preparar",new[]{0,4,5},.85f,false);
        Clip("Apuntar",new[]{5},.24f,false);
        Clip("Disparar",new[]{6,7},.38f,false);
        Clip("Recuperar",new[]{7,4,0},.42f,false);
        Clip("Dirigir",new[]{8,9,9},.7f,false);
        Clip("Enfado",new[]{8,9,8},1f,true);
        Clip("Derrota",new[]{10,11,11},1.6f,false);
        var obturador = CrearSonido();
        EditorSceneManager.OpenScene("Assets/_Project/Escenas/Level1_Renato.unity");
        var director = Object.FindFirstObjectByType<DirectorOleadas>();
        var datosDirector = new SerializedObject(director);
        var aviso = (TMP_Text)datosDirector.FindProperty("textoOleadas").objectReferenceValue;
        var barra = ((GameObject)datosDirector.FindProperty("barraJefe").objectReferenceValue).GetComponent<HealthBarUI>();
        var hud = Object.FindFirstObjectByType<HudCombate>();
        var datosHud = new SerializedObject(hud);
        var recompensa = (TMP_Text)datosHud.FindProperty("recompensas").objectReferenceValue;
        if (recompensa != null) recompensa.gameObject.SetActive(false);
        Valor(hud,"recompensas",null);
        Object.DestroyImmediate(director.gameObject);
        Object.DestroyImmediate(GameObject.FindGameObjectWithTag("Boss"));
        var camaraVirtual = Object.FindFirstObjectByType<CinemachineCamera>();
        if (camaraVirtual != null) Object.DestroyImmediate(camaraVirtual.gameObject);
        Camera.main.transform.position = new Vector3(0,0,-10);
        Camera.main.orthographicSize = 7.5f;
        var fondoRenderer = GameObject.Find("FondoMapaRenato").GetComponent<SpriteRenderer>();
        fondoRenderer.sprite = fondo;
        fondoRenderer.gameObject.name = "Cancha del rodaje";
        fondoRenderer.transform.localScale = Vector3.one * (27f/fondo.bounds.size.x);
        fondoRenderer.transform.localPosition = new Vector3(0,0,10);
        Valor(fondoRenderer.GetComponent<PrimerPlanoArenaRenato>(),"bordeY",-3.5f);
        var go = new GameObject("Diddy González");
        go.tag = "Boss";
        go.layer = LayerMask.NameToLayer("Enemy");
        go.transform.position = new Vector3(8,-3.5f);
        var vida = go.AddComponent<Health>();
        Valor(vida,"vidaMaxima",1800);
        var collider = go.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.offset = new Vector2(0,2.6f);
        collider.size = new Vector2(3.4f,4.6f);
        var cuerpo = new GameObject("Actuación dibujada").AddComponent<SpriteRenderer>();
        cuerpo.transform.SetParent(go.transform,false);
        cuerpo.transform.localScale = Vector3.one * 1.65f;
        cuerpo.sprite = cuadros[0];
        cuerpo.flipX = true;
        cuerpo.sortingOrder = 10;
        var animador = cuerpo.gameObject.AddComponent<Animator>();
        animador.runtimeAnimatorController = controlador;
        var comportamiento = go.AddComponent<DiddyGonzalez>();
        Valor(comportamiento,"animador",animador);
        Valor(comportamiento,"cuerpo",cuerpo);
        Valor(comportamiento,"obturador",obturador);
        Valor(comportamiento,"musica",Resources.Load<RecursosRenatoFinal>("RenatoFinal").musica);
        var plantilla = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jefes/Renato/Proyectiles/Prefabs/BalaEnemigoMenor.prefab");
        var bala = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(plantilla));
        Bullet flash;
        try
        {
            bala.name = "Flash de cámara";
            var tiro = bala.GetComponent<Bullet>();
            Valor(tiro,"danioReflejado",35);
            Valor(tiro,"velocidad",8f);
            var rb = bala.GetComponent<Rigidbody2D>();
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.gravityScale = 0;
            bala.GetComponent<CircleCollider2D>().radius = .25f;
            flash = PrefabUtility.SaveAsPrefabAsset(bala,"Assets/_Project/Jefes/Diddy/Proyectiles/Prefabs/FlashDiddy.prefab").GetComponent<Bullet>();
        }
        finally { PrefabUtility.UnloadPrefabContents(bala); }
        var estrella = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Compartido/Proyectiles/Sprites/NeonFuente.png")
            .OfType<Sprite>().First(s=>s.name=="ImpactoAzul1");
        Valor(comportamiento,"flashPrefab",flash);
        Valor(comportamiento,"flash",estrella);
        PrefabUtility.SaveAsPrefabAssetAndConnect(go,"Assets/_Project/Jefes/Diddy/Prefabs/DiddyGonzalez.prefab",InteractionMode.AutomatedAction);
        var jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        Valor(comportamiento,"jugador",jugador);
        Valor(comportamiento,"aviso",aviso);
        Valor(barra,"objetivo",vida);
        barra.gameObject.SetActive(true);
        Valor(hud,"nombreJefe","Diddy González");
        Valor(hud,"retratoJefe",cuadros[0]);
        var manager = Object.FindFirstObjectByType<LevelManager>();
        Valor(manager,"jefe",vida);
        Valor(manager,"idJefe",2);
        Valor(manager,"nombreJefeResultados","Diddy González");
        var ajustes = new SerializedObject(manager);
        ajustes.FindProperty("puntuacion").FindPropertyRelative("parrysParaMaximo").intValue=12;
        ajustes.FindProperty("puntuacion").FindPropertyRelative("tiempoObjetivo").floatValue=150f;
        ajustes.FindProperty("puntuacion").FindPropertyRelative("tiempoParaCero").floatValue=300f;
        ajustes.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(go.scene,Escena);
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(Escena,true)}).ToArray();
        ConectarSelector(cuadros[0],fondo);
        AssetDatabase.SaveAssets();
        Debug.Log("DIDDY_NIVEL_CREADO");
        EditorApplication.Exit(0);
    }
    private static Sprite[] ImportarPersonaje()
    {
        string ruta = Arte+"DiddyActuacion.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType=TextureImporterType.Sprite;
        ti.spriteImportMode=SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit=100;
        ti.filterMode=FilterMode.Bilinear;
        ti.textureCompression=TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled=false;
        ti.alphaIsTransparency=true;
        ti.maxTextureSize=4096;
        var lectura=new Texture2D(2,2);
        lectura.LoadImage(File.ReadAllBytes(ruta));
        var px=lectura.GetPixels32();
        int w=lectura.width,h=lectura.height;
        var cortes=new List<SpriteMetaData>();
        for(int fila=0;fila<3;fila++) for(int col=0;col<4;col++)
        {
            int iz=w,de=0,bajo=h,alto=0;
            for(int y=(2-fila)*h/3;y<(3-fila)*h/3;y++) for(int x=col*w/4;x<(col+1)*w/4;x++)
                if(px[y*w+x].a>160){iz=Math.Min(iz,x);de=Math.Max(de,x);bajo=Math.Min(bajo,y);alto=Math.Max(alto,y);}
            cortes.Add(new SpriteMetaData { name="Diddy"+(fila*4+col).ToString("D2"),
                rect=new Rect(iz,bajo,de-iz+1,alto-bajo+1),alignment=9,pivot=new Vector2(.5f,0) });
        }
        Object.DestroyImmediate(lectura);
        PrepararIntegracionFinal.Aplicar(ti,cortes.ToArray());
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    }
    private static AudioClip CrearSonido()
    {
        const int hz=22050;
        var muestras=new short[hz/5];
        var azar=new System.Random(71);
        for(int i=0;i<muestras.Length;i++)
        {
            double t=(double)i/hz;
            double golpe=Math.Exp(-t*45)*(azar.NextDouble()*2-1);
            muestras[i]=(short)(golpe*14000+Math.Sin(t*1700)*Math.Exp(-t*60)*5000);
        }
        string ruta="Assets/_Project/Jefes/Diddy/Audio/Obturador.wav";
        using(var f=new BinaryWriter(File.Create(ruta)))
        {
            f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));f.Write(36+muestras.Length*2);
            f.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));f.Write(16);f.Write((short)1);f.Write((short)1);
            f.Write(hz);f.Write(hz*2);f.Write((short)2);f.Write((short)16);
            f.Write(System.Text.Encoding.ASCII.GetBytes("data"));f.Write(muestras.Length*2);
            foreach(var m in muestras) f.Write(m);
        }
        AssetDatabase.ImportAsset(ruta);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
    }
    private static void ConectarSelector(Sprite retrato, Sprite fondo)
    {
        EditorSceneManager.OpenScene("Assets/_Project/Escenas/LevelSelect.unity");
        var selector=Object.FindFirstObjectByType<LevelSelectUI>();
        var datos=new SerializedObject(selector);
        var niveles=datos.FindProperty("niveles");
        // Conserva los botones y sus referencias. Sólo cambia la identidad de las tarjetas futuras.
        var diddy=niveles.GetArrayElementAtIndex(2);
        diddy.FindPropertyRelative("nombre").stringValue="Diddy González";
        diddy.FindPropertyRelative("escena").stringValue="Level3_Diddy";
        diddy.FindPropertyRelative("retrato").objectReferenceValue=retrato;
        diddy.FindPropertyRelative("escenario").objectReferenceValue=fondo;
        var jbl=niveles.GetArrayElementAtIndex(3);
        jbl.FindPropertyRelative("nombre").stringValue="JBL La Voz";
        jbl.FindPropertyRelative("escena").stringValue="Level4_JBL";
        jbl.FindPropertyRelative("retrato").objectReferenceValue=null;
        jbl.FindPropertyRelative("escenario").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Interfaz/MenuPrincipal/Arte/TarjetaJBL.png");
        datos.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(selector.gameObject.scene);
    }
}
