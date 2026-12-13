using UnityEngine;

public sealed class AmbienteCabanaDiddy : MonoBehaviour
{
    private readonly SpriteRenderer[] reflejos = new SpriteRenderer[12];
    [SerializeField] private Sprite[] brindis;
    private SpriteRenderer invitado;
    private Material material;
    private void Awake()
    {
        material=new Material(Shader.Find("Sprites/Default"));
        if (brindis != null && brindis.Length > 0)
        {
            invitado = new GameObject("Flaitiano · brindis en el muelle").AddComponent<SpriteRenderer>();
            invitado.transform.SetParent(transform,false);
            invitado.transform.position = new Vector3(4f,-1.8f,0);
            invitado.transform.localScale = Vector3.one*.57f;
            invitado.sortingOrder = -85;
            invitado.color = new Color(.86f,.78f,.75f);
        }
        for(int i=0;i<reflejos.Length;i++)
        {
            var r=new GameObject("Reflejo de piscina").AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform,false);
            r.sprite=FeedbackCombate.Punto;
            r.sharedMaterial=material;
            r.sortingOrder=-90;
            r.transform.position=new Vector3(-2f+(i%6)*.8f,.62f+(i/6)*.18f,0);
            reflejos[i]=r;
        }
    }
    private void Update()
    {
        if (invitado != null)
        {
            float t = Time.time % 6f;
            int frame = t < 2f ? Mathf.FloorToInt(t*4f) : 0;
            invitado.sprite = brindis[Mathf.Clamp(frame > 4 ? 8-frame : frame,0,brindis.Length-1)];
        }
        for(int i=0;i<reflejos.Length;i++)
        {
            float brillo=.5f+.5f*Mathf.Sin(Time.time*1.6f+i*1.7f);
            reflejos[i].color=new Color(.65f,1f,1f,brillo*.16f);
            reflejos[i].transform.localScale=new Vector3(.25f+brillo*.35f,.018f,1f);
        }
    }
    private void OnDestroy(){if(material!=null)Destroy(material);}
}
