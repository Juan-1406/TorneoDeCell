using UnityEngine;

public sealed class AmbienteCabanaDiddy : MonoBehaviour
{
    private readonly SpriteRenderer[] reflejos = new SpriteRenderer[12];
    private Material material;
    private void Awake()
    {
        material=new Material(Shader.Find("Sprites/Default"));
        for(int i=0;i<reflejos.Length;i++)
        {
            var r=new GameObject("Reflejo de piscina").AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform,false);
            r.sprite=FeedbackCombate.Punto;
            r.sharedMaterial=material;
            r.sortingOrder=-90;
            r.transform.position=new Vector3(-10f+(i%6)*4f,-2.7f+(i/6)*1.1f,0);
            reflejos[i]=r;
        }
    }
    private void Update()
    {
        for(int i=0;i<reflejos.Length;i++)
        {
            float brillo=.5f+.5f*Mathf.Sin(Time.time*1.6f+i*1.7f);
            reflejos[i].color=new Color(.65f,1f,1f,brillo*.16f);
            reflejos[i].transform.localScale=new Vector3(.25f+brillo*.35f,.018f,1f);
        }
    }
    private void OnDestroy(){if(material!=null)Destroy(material);}
}
