using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarRobotCompletoDiddy
{
    private const BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    private const string Nuevo="Assets/_Project/Jefes/Diddy/Fase3/RobotNuevo/Sprites/";
    public static void Run()=>Ejecutar("Logs/Diddy-RobotCompleto",Pruebas);
    private static SpriteRenderer Cuerpo(DiddyGonzalez jefe)=>(SpriteRenderer)typeof(DiddyGonzalez).GetField("cuerpo",Privado).GetValue(jefe);
    private static void Invocar(DiddyGonzalez jefe,string nombre,params object[] args)=>typeof(DiddyGonzalez).GetMethod(nombre,Privado).Invoke(jefe,args);
    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        SceneManager.LoadScene("Level3_Diddy");yield return null;yield return null;
        Sprite deOtraFase=Cuerpo(Object.FindFirstObjectByType<DiddyGonzalez>()).sprite;
        yield return Tecla(Key.L);yield return null;yield return null;
        var jefe=Object.FindFirstObjectByType<DiddyGonzalez>();var cuerpo=Cuerpo(jefe);
        Check(jefe.Fase3Activa&&cuerpo.enabled&&AssetDatabase.GetAssetPath(cuerpo.sprite).StartsWith(Nuevo),"Entrada directa muestra el robot nuevo completo");
        Check(jefe.GetComponentInChildren<VisualModularRobotDiddy>()==null,"No se crea el adaptador modular");
        jefe.StopAllCoroutines();Invocar(jefe,"LimpiarPeligrosRobot3");
        var animador=cuerpo.GetComponent<Animator>();Vector3 posicion=jefe.transform.position,escala=cuerpo.transform.localScale;
        string[] estados={"Idle","Encendido","PrepararPunio","Punio","Manos","Misiles","Cargar","Disparar","Recuperar","Tragamonedas","Fichas","Drones","Danio","Sobrecarga","Averiado","Critico","Destruccion","AbrirLanzador","CerrarLanzador"};
        foreach(string estado in estados)
        {
            Invocar(jefe,"Pose3",estado,0f);
            foreach(float t in new[]{0f,.5f,.95f})
            {
                animador.Play("Fase3"+estado,0,t);animador.Update(0f);
                Check(cuerpo.enabled&&AssetDatabase.GetAssetPath(cuerpo.sprite).StartsWith(Nuevo),"Robot correcto en "+estado+"/"+t);
                Check(jefe.transform.position==posicion&&cuerpo.transform.localPosition==Vector3.zero&&cuerpo.transform.localScale==escala,"Transformacion de base fija en "+estado);
            }
        }
        // Regression: the legacy adapter could clone a different phase's sprite.
        // Retire that representation and recover from the authoritative robot resource.
        Invocar(jefe,"Pose3","Idle",0f);var neutral=cuerpo.sprite;cuerpo.sprite=deOtraFase;
        var viejo=cuerpo.gameObject.AddComponent<VisualModularRobotDiddy>();viejo.Configurar(cuerpo,neutral,.48f);viejo.MostrarCompuesto(false);
        Invocar(jefe,"PrepararVisualCompletoRobot3");yield return null;
        Check(cuerpo.enabled&&AssetDatabase.GetAssetPath(cuerpo.sprite).StartsWith(Nuevo),"Se elimina la representacion heredada sin sprite de respaldo de otra fase");
        Check(cuerpo.transform.Find("RobotDiddy")==null,"Sin hijos mecanicos superpuestos del montaje anterior");
        var nivel=Object.FindFirstObjectByType<LevelManager>();var campo=typeof(LevelManager).GetField("estadisticas",Privado);
        var estadisticas=campo.GetValue(nivel);var segundos=estadisticas.GetType().GetProperty("Segundos",Privado);
        segundos.SetValue(estadisticas,12.5f);string datos=EditorJsonUtility.ToJson(nivel);
        campo.SetValue(nivel,null);EditorJsonUtility.FromJsonOverwrite(datos,nivel);
        Check(campo.GetValue(nivel)!=null&&(float)segundos.GetValue(campo.GetValue(nivel))==12.5f,"Estadisticas se conservan por serializacion, sin ocultar excepcion de reloj");
        var dash=GameObject.FindGameObjectWithTag("Player").GetComponent<VisualDashMateo>();
        var residuos=typeof(VisualDashMateo).GetField("residuos",Privado);string visual=EditorJsonUtility.ToJson(dash);
        residuos.SetValue(dash,new SpriteRenderer[6]);EditorJsonUtility.FromJsonOverwrite(visual,dash);
        Check(((SpriteRenderer[])residuos.GetValue(dash)).All(r=>r!=null),"Referencias de residuos sobreviven serializacion de recarga");
        Check(jefe.ComponentesRobot3.Count==4,"Cuatro componentes destructibles conservados");
        Check(Object.FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None).Length==2,"Dos plataformas conservadas");
        yield return Capturar("RobotCompletoRestaurado",1280,720);
        yield return Tecla(Key.I);yield return Tecla(Key.T);yield return new WaitForSeconds(1.3f);
        Check(jefe.RafagaFichasEnCurso3&&jefe.FichasPatronEmitidas3==0,"Se conserva anticipacion con robot completo");
        Check(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r=>r.name=="Preparacion dorada de la palma"),"Brillo dorado independiente");
        yield return Tecla(Key.P);yield return null;Check(jefe.LluviaEnCurso3,"P conserva acceso a la lluvia");
    }
}
