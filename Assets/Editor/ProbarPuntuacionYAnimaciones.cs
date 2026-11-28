using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarPuntuacionYAnimaciones
{
    private static readonly BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Assembly Runtime = typeof(LevelManager).Assembly;
    public static void Run() => Ejecutar("Logs/PuntuacionYAnimaciones", Pruebas);

    private static object Estadisticas(int parrys, int danio, float segundos)
    {
        var datos = Activator.CreateInstance(Runtime.GetType("EstadisticasNivel"), true);
        Poner(datos, "ParrysPerfectos", parrys);
        Poner(datos, "DanioRecibido", danio);
        Poner(datos, "Segundos", segundos);
        return datos;
    }
    private static void Poner(object datos, string propiedad, object valor) =>
        datos.GetType().GetProperty(propiedad, Privado).SetValue(datos, valor);
    private static T Leer<T>(object datos, string propiedad) => (T)datos.GetType().GetProperty(propiedad, Privado).GetValue(datos);
    private static object Datos() => typeof(LevelManager).GetField("estadisticas", Privado).GetValue(Object.FindFirstObjectByType<LevelManager>());
    private static int[] Calcular(object formula, int p, int d, float t)
    {
        object resultado = formula.GetType().GetMethod("Calcular", Privado).Invoke(formula, new[] { Estadisticas(p,d,t) });
        return new[] { "Parry", "Danio", "Tiempo" }.Select(n => (int)resultado.GetType().GetField(n, Privado).GetValue(resultado)).ToArray();
    }
    private static void Matematicas()
    {
        var formula = Activator.CreateInstance(Runtime.GetType("PuntuacionNivel"), true);
        foreach (var caso in new[] {
            new[] {8,0,180,4000,3500,2500}, new[] {0,0,0,0,3500,2500},
            new[] {4,3,270,2000,1750,1250}, new[] {8,6,360,4000,0,0},
            new[] {999,999,999,4000,0,0}, new[] {-5,-5,-5,0,3500,2500} })
            Check(Calcular(formula,caso[0],caso[1],caso[2]).SequenceEqual(caso.Skip(3)),
                $"Caso matemático P={caso[0]} D={caso[1]} T={caso[2]} produce {caso[3]} + {caso[4]} + {caso[5]}");
        foreach (var limite in new[] { (0,"D"),(4999,"D"),(5000,"C"),(6499,"C"),(6500,"B"),
            (7999,"B"),(8000,"A"),(8999,"A"),(9000,"S"),(10000,"S") })
            Check((string)formula.GetType().GetMethod("Clasificar", Privado).Invoke(formula,new object[]{limite.Item1}) == limite.Item2,
                $"Clasificación en {limite.Item1} puntos corresponde a {limite.Item2}");
        bool acotado = true, monotono = true;
        for (int p = 0; p <= 12; p++) for (int d = 0; d <= 9; d++)
        {
            int anterior = int.MaxValue;
            foreach (int t in new[]{0,180,270,360,999})
            {
                int[] puntos = Calcular(formula,p,d,t);
                acotado &= puntos.All(x=>x>=0) && puntos.Sum()<=10000;
                monotono &= puntos.Sum()<=anterior;
                anterior=puntos.Sum();
                if (p>0) monotono &= puntos.Sum()>=Calcular(formula,p-1,d,t).Sum();
                if (d>0) monotono &= puntos.Sum()<=Calcular(formula,p,d-1,t).Sum();
            }
        }
        Check(acotado && monotono,"650 escenarios respetan límites y monotonía de parrys, daño y tiempo");
        Check(Calcular(formula,8,0,float.NaN)[2]==0 && Calcular(formula,8,0,float.PositiveInfinity)[2]==0,
            "Un tiempo inválido no concede puntos de tiempo");
        Check(Calcular(formula,int.MaxValue,int.MaxValue,float.MaxValue).SequenceEqual(new[]{4000,0,0}) &&
            Calcular(formula,int.MinValue,int.MinValue,-1).SequenceEqual(new[]{0,3500,2500}),
            "Los extremos numéricos conservan puntos acotados y no desbordan");
        JsonUtility.FromJsonOverwrite("{\"pesoParry\":0,\"pesoDanio\":0,\"pesoTiempo\":0}",formula);
        Check(Calcular(formula,8,0,180).Sum()==10000,"Pesos vacíos recuperan la distribución 40/35/25");
        JsonUtility.FromJsonOverwrite("{\"pesoParry\":1,\"pesoDanio\":1,\"pesoTiempo\":1,\"tiempoParaCero\":100}",formula);
        Check(Calcular(formula,8,0,0).Sum()==10000 && Calcular(formula,8,0,200)[2]==0,
            "La normalización mantiene exactamente 10.000 y corrige un límite de tiempo invertido");
        const string escena = "prueba_revision_puntuacion";
        string clave = "record_nivel_"+escena;
        bool existia=PlayerPrefs.HasKey(clave);
        int previo=PlayerPrefs.GetInt(clave);
        try
        {
            PlayerPrefs.DeleteKey(clave);
            var guardar=typeof(ProgresoJuego).GetMethod("GuardarRecordNivel",BindingFlags.Static|BindingFlags.NonPublic);
            guardar.Invoke(null,new object[]{escena,7500});
            guardar.Invoke(null,new object[]{escena,3000});
            Check(PlayerPrefs.GetInt(clave)==7500,"Un resultado inferior conserva el récord personal");
            guardar.Invoke(null,new object[]{escena,100000});
            Check(PlayerPrefs.GetInt(clave)==10000,"El récord también respeta el máximo de 10.000");
        }
        finally { if(existia) PlayerPrefs.SetInt(clave,previo); else PlayerPrefs.DeleteKey(clave); PlayerPrefs.Save(); }
    }

    public static void ProbarMatematicas() => Ejecutar("Logs/Matematicas2026", SoloMatematicas);
    private static IEnumerator SoloMatematicas() { Matematicas(); yield break; }
    private static IEnumerator Pruebas()
    {
        Matematicas();
        yield return ProbarActualizacion2026.Recorrido();
    }
}
