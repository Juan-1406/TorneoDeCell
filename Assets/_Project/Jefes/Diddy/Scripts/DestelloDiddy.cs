using UnityEngine;

// Efecto breve independiente de colisiones y del ciclo de vida del proyectil.
public sealed class DestelloDiddy : MonoBehaviour
{
    private Material material;
    internal static void Emitir(Vector3 posicion, Color color, int cantidad)
    {
        var objeto = new GameObject("Chispas de película");
        objeto.transform.position = posicion;
        var efecto = objeto.AddComponent<DestelloDiddy>();
        efecto.material = new Material(Shader.Find("Sprites/Default"));
        var sistema = objeto.AddComponent<ParticleSystem>();
        sistema.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var principal = sistema.main;
        principal.loop = false;
        principal.playOnAwake = false;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(.14f,.32f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(.6f,2f);
        principal.startSize = new ParticleSystem.MinMaxCurve(.025f,.065f);
        principal.startColor = color;
        principal.maxParticles = 12;
        var emision = sistema.emission;
        emision.enabled = false;
        var forma = sistema.shape;
        forma.shapeType = ParticleSystemShapeType.Circle;
        forma.radius = .04f;
        var tamano = sistema.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,1,1,0));
        var render = sistema.GetComponent<ParticleSystemRenderer>();
        render.sharedMaterial = efecto.material;
        render.sortingOrder = 26;
        sistema.Play();
        sistema.Emit(cantidad);
        Destroy(objeto,.4f);
    }
    private void OnDestroy() { if(material != null) Destroy(material); }
}
