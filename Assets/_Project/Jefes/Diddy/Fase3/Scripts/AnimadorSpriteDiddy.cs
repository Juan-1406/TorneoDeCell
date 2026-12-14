using UnityEngine;

// Lightweight playback for imported projectiles/decorations; the robot uses its existing Animator.
[DisallowMultipleComponent]
public sealed class AnimadorSpriteDiddy : MonoBehaviour
{
    private SpriteRenderer imagen;
    private Sprite[] cuadros;
    private float fps, reloj;
    private bool bucle;
    public void Configurar(SpriteRenderer imagen,Sprite[] cuadros,float fps=12f,bool bucle=true)
    {
        this.imagen=imagen; this.cuadros=cuadros; this.fps=fps; this.bucle=bucle; reloj=0;
        if(cuadros!=null&&cuadros.Length>0) imagen.sprite=cuadros[0];
    }
    private void Update()
    {
        if(imagen==null||cuadros==null||cuadros.Length==0||SesionJuego.EnPausa) return;
        reloj+=Time.deltaTime;
        int frame=Mathf.FloorToInt(reloj*fps);
        var siguiente=cuadros[bucle?frame%cuadros.Length:Mathf.Min(frame,cuadros.Length-1)];
        if(imagen.sprite!=siguiente)imagen.sprite=siguiente;
    }
}
