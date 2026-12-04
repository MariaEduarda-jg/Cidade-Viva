using UnityEngine;

// Veste no personagem do Hub o que o perfil escolheu na loja: a cor da camiseta (material 0 do corpo)
// e um acessório na cabeça (preso ao osso "Head", então acompanha a animação).
public class RoupaDoJogador : MonoBehaviour
{
    public Transform visual;
    public SkinnedMeshRenderer corpo;
    [Tooltip("Qual material do corpo é a camiseta.")]
    public int indiceDaCamiseta;
    public Transform cabeca;

    private Material camisetaOriginal;
    private GameObject acessorio;
    private string acessorioAtual = "";

    private void Awake()
    {
        if (corpo != null) camisetaOriginal = corpo.sharedMaterials[indiceDaCamiseta];
    }

    private void OnEnable()
    {
        Loja.Mudou += Aplicar;
    }

    private void OnDisable()
    {
        Loja.Mudou -= Aplicar;
    }

    private void Start()
    {
        Aplicar();
    }

    public void Aplicar()
    {
        if (corpo != null)
        {
            ItemDaLoja roupa = Loja.RoupaVestida;
            Material[] mats = corpo.sharedMaterials;
            mats[indiceDaCamiseta] = roupa != null && roupa.corDaRoupa != null ? roupa.corDaRoupa : camisetaOriginal;
            corpo.sharedMaterials = mats;
        }

        Vestir(Loja.AcessorioVestido, ref acessorio, ref acessorioAtual);
        Vestir(Loja.RostoVestido, ref noRosto, ref rostoAtual);
    }

    private GameObject noRosto;
    private string rostoAtual = "";

    private void Vestir(ItemDaLoja item, ref GameObject obj, ref string atual)
    {
        string id = item != null ? item.id : "";
        if (id == atual && (obj != null || id == "")) return;
        if (obj != null) Destroy(obj);
        obj = null;
        atual = id;
        if (item == null || item.acessorio == null || cabeca == null) return;
        // Posiciona no espaço do personagem (frente = +Z do visual) e prende no osso da cabeça.
        obj = Instantiate(item.acessorio);
        obj.name = "Acessorio_" + item.id;
        obj.transform.SetPositionAndRotation(cabeca.position + visual.rotation * item.posicaoNaCabeca, visual.rotation);
        obj.transform.localScale = Vector3.Scale(obj.transform.localScale, visual.lossyScale);
        obj.transform.SetParent(cabeca, true);
    }

    public string AcessorioNaCabeca => acessorio != null ? acessorioAtual : "";
    public string NoRosto => noRosto != null ? rostoAtual : "";
    public Material CamisetaAgora => corpo != null ? corpo.sharedMaterials[indiceDaCamiseta] : null;
}
