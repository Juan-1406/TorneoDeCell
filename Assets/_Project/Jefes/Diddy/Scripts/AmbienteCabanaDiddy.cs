using UnityEngine;

public sealed class AmbienteCabanaDiddy : MonoBehaviour
{
    [SerializeField] private Sprite[] brindis;
    private SpriteRenderer invitado;
    private void Awake()
    {
        if (brindis != null && brindis.Length > 0)
        {
            invitado = new GameObject("Flaitiano · brindis en el muelle").AddComponent<SpriteRenderer>();
            invitado.transform.SetParent(transform,false);
            invitado.transform.position = new Vector3(4f,-1.8f,0);
            invitado.transform.localScale = Vector3.one*.57f;
            invitado.sortingOrder = -85;
            invitado.color = new Color(.86f,.78f,.75f);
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
    }
}
