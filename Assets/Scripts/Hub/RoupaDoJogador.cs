using UnityEngine;

// Veste no personagem do Hub o que o perfil escolheu na loja: a cor da camiseta (material 0 do corpo),
// a cor da calça (material 2), a cor do cabelo (o objeto "Cabelo" preso ao osso da cabeça, desde 2026-12-04)
// e os acessórios (presos a um osso, então acompanham a animação): um no alto da cabeça ou nas costas
// (boné, laço, mochila...) e um no rosto (óculos).
public class RoupaDoJogador : MonoBehaviour
{
    public Transform visual;
    public SkinnedMeshRenderer corpo;
    [Tooltip("Qual material do corpo é a camiseta.")]
    public int indiceDaCamiseta;
    [Tooltip("Qual material do corpo é a calça.")]
    public int indiceDaCalca = 2;
    public Transform cabeca;

    private Material camisetaOriginal, calcaOriginal, cabeloOriginal;
    private Renderer cabelo;
    private GameObject acessorio;
    private string acessorioAtual = "";

    private void Awake()
    {
        if (corpo != null)
        {
            camisetaOriginal = corpo.sharedMaterials[indiceDaCamiseta];
            if (indiceDaCalca < corpo.sharedMaterials.Length) calcaOriginal = corpo.sharedMaterials[indiceDaCalca];
        }
        if (cabeca != null)
        {
            Transform c = cabeca.Find("Cabelo");
            if (c != null) cabelo = c.GetComponent<Renderer>();
            if (cabelo != null) cabeloOriginal = cabelo.sharedMaterial;
        }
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
            Material[] mats = corpo.sharedMaterials;
            ItemDaLoja roupa = Loja.RoupaVestida;
            mats[indiceDaCamiseta] = roupa != null && roupa.corDaRoupa != null ? roupa.corDaRoupa : camisetaOriginal;
            if (calcaOriginal != null)
            {
                ItemDaLoja calca = Loja.CalcaVestida;
                mats[indiceDaCalca] = calca != null && calca.corDaRoupa != null ? calca.corDaRoupa : calcaOriginal;
            }
            corpo.sharedMaterials = mats;
        }
        if (cabelo != null)
        {
            ItemDaLoja corDoCabelo = Loja.CabeloVestido;
            cabelo.sharedMaterial = corDoCabelo != null && corDoCabelo.corDaRoupa != null ? corDoCabelo.corDaRoupa : cabeloOriginal;
        }

        Vestir(Loja.AcessorioVestido, ref acessorio, ref acessorioAtual);
        Vestir(Loja.RostoVestido, ref noRosto, ref rostoAtual);
    }

    private GameObject noRosto;
    private string rostoAtual = "";

    private Transform Osso(string nome)
    {
        if (string.IsNullOrEmpty(nome) || nome == "Head") return cabeca;
        foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
            if (t.name == nome) return t;
        return cabeca;
    }

    private void Vestir(ItemDaLoja item, ref GameObject obj, ref string atual)
    {
        string id = item != null ? item.id : "";
        if (id == atual && (obj != null || id == "")) return;
        if (obj != null) Destroy(obj);
        obj = null;
        atual = id;
        if (item == null || item.acessorio == null || cabeca == null) return;
        Transform osso = Osso(item.osso);
        // Posiciona no espaço do personagem (frente = +Z do visual) e prende no osso.
        obj = Instantiate(item.acessorio);
        obj.name = "Acessorio_" + item.id;
        obj.transform.SetPositionAndRotation(osso.position + visual.rotation * item.posicaoNaCabeca, visual.rotation);
        obj.transform.localScale = Vector3.Scale(obj.transform.localScale, visual.lossyScale);
        obj.transform.SetParent(osso, true);
    }

    public string AcessorioNaCabeca => acessorio != null ? acessorioAtual : "";
    public string NoRosto => noRosto != null ? rostoAtual : "";
    public Material CamisetaAgora => corpo != null ? corpo.sharedMaterials[indiceDaCamiseta] : null;
    public Material CalcaAgora => corpo != null && indiceDaCalca < corpo.sharedMaterials.Length ? corpo.sharedMaterials[indiceDaCalca] : null;
    public Material CabeloAgora => cabelo != null ? cabelo.sharedMaterial : null;
}
