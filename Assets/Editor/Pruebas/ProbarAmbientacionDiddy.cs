using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarAmbientacionDiddy
{
    public static void Run()=>Ejecutar("Logs/Diddy-Ambiente",Pruebas);
    [MenuItem("Torneo de Cell/Diddy/Validar recursos de ambientacion")]
    public static void ValidarRecursos()
    {
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Jefes/Diddy/Resources/AmbienteDiddy.mat");
        if(mat==null || mat.shader==null || ShaderUtil.ShaderHasError(mat.shader))
            throw new System.InvalidOperationException("La ambientacion necesita un shader importado sin errores.");
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jefes/Diddy/Prefabs/DiddyGonzalez.prefab");
        if(prefab.GetComponents<AmbientacionEscenario>().Length!=1)
            throw new System.InvalidOperationException("Debe existir exactamente un componente ambiental.");
        var so=new SerializedObject(prefab.GetComponent<AmbientacionEscenario>());
        foreach(string nombre in new[]{"zonasPiscina","zonasCentro"})
        {
            var zonas=so.FindProperty(nombre);
            if(zonas.arraySize==0 || zonas.arraySize>32) throw new System.InvalidOperationException("Limite de zonas: "+nombre);
            for(int i=0;i<zonas.arraySize;i++)
            {
                Rect r=zonas.GetArrayElementAtIndex(i).FindPropertyRelative("pixeles").rectValue;
                if(r.x<0 || r.y<0 || r.xMax>1672 || r.yMax>941 || r.width<=0 || r.height<=0)
                    throw new System.InvalidOperationException("Region fuera del escenario: "+nombre+"/"+i);
            }
        }
        Debug.Log("AMBIENTE_DIDDY_RECURSOS_VALIDOS");
    }
    private static IEnumerator Pruebas()
    {
        ValidarRecursos(); SesionJuego.Reiniciar(); SceneManager.LoadScene("Level3_Diddy");
        yield return null; yield return new WaitForSeconds(3f);
        var jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        var ambiente=jefe.GetComponent<AmbientacionEscenario>();
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>(); jugador.Invulnerable=true;
        var salud=jefe.GetComponent<Health>();
        Check(ambiente!=null&&ambiente.MaterialesActivos==1,"Un material en piscina, sin objetos por efecto");
        Check(ambiente.FondoActivo.sharedMaterial.shader.name=="Torneo/AmbientacionEscenario","Shader aplicado al fondo actual");
        Check(ambiente.FondoActivo.sharedMaterial.GetInt("_NumeroZonas")==16,"Mascaras de piscina y lago");
        yield return Capturar("01-Piscina",1280,720);
        float reloj=ambiente.RelojAmbiental;
        SesionJuego.EnPausa=true; Time.timeScale=0;
        yield return new WaitForSecondsRealtime(.5f);
        Check(ambiente.RelojAmbiental==reloj,"Pausa congela la ambientacion");
        SesionJuego.EnPausa=false; Time.timeScale=1;
        var ground=GameObject.Find("Ground").transform;
        Vector3 posicionSuelo=ground.position;
        ambiente.EfectosActivos=false; yield return null;
        Check(ground.position==posicionSuelo,"Apagar efectos no mueve el suelo");
        ambiente.EfectosActivos=true;
        salud.RecibirDanio(salud.VidaActual); yield return new WaitForSeconds(1.5f);
        Check(jefe.Fase2Activa&&ambiente.MaterialesActivos==2,"Transicion existente enlaza el segundo fondo sin duplicados");
        Check(ambiente.FondoActivo.sharedMaterial.GetInt("_NumeroZonas")==28,"Zonas del centro de apuestas");
        Check(ambiente.FondoActivo.sharedMaterial.GetInt("_NumeroSimbolos")==3,"Rodillos usan tres simbolos del propio escenario");
        ambiente.Reaccionar(AmbientacionEscenario.ReaccionAmbiental.Alerta,.9f);
        yield return new WaitForSeconds(.4f);
        Check(ambiente.FondoActivo.sharedMaterial.GetFloat("_Alerta")>.5f,"La API reutilizable recibe eventos visuales");
        yield return Capturar("02-Centro",1280,720);
        // Advance three minutes of scaled combat; renderer/material count must remain constant.
        Time.timeScale=8;
        yield return new WaitForSeconds(180f);
        Time.timeScale=1;
        Check(ambiente.MaterialesActivos==2&&jefe.GetComponents<AmbientacionEscenario>().Length==1,"Tres minutos sin duplicar componentes ni materiales");
        int progreso=salud.VidaActual; jugador.Invulnerable=false;
        jugador.RecibirDanio(jugador.VidaActual); yield return new WaitForSecondsRealtime(7f);
        jugador.Invulnerable=true;
        Check(jugador.VidaActual>0&&jefe.Fase2Activa&&salud.VidaActual==progreso,"Reaparicion conserva el combate");
        Check(ambiente.MaterialesActivos==2,"Reaparicion no recrea ambientes");
        posicionSuelo=ground.position;
        ambiente.enabled=false; yield return null;
        Check(ground.position==posicionSuelo,"Desactivar el componente conserva las colisiones");
        ambiente.enabled=true; yield return new WaitForSeconds(.3f);
        Check(ambiente.MaterialesActivos==2,"Reactivar reutiliza materiales");
        yield return Capturar("03-Reaparicion",1280,720);
    }
}
