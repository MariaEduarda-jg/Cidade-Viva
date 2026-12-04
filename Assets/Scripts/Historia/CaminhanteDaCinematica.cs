using UnityEngine;

// Figurante da abertura e do final: anda (ou corre) por uma lista de pontos, com a animação de andar do
// Animator (float "Velocidade": 0,5 andando, 1 correndo). Espera o bonequinho verde antes de atravessar
// as pistas de um cruzamento e avisa os carros que está ali (TrafegoDaCidade.pedestres).
public class CaminhanteDaCinematica : MonoBehaviour
{
    public Vector3[] pontos = new Vector3[0];
    public float velocidade = 1.3f;
    public bool voltaAoComeco = true;
    [Tooltip("Segundos antes de começar a andar.")]
    public float espera;

    public TrafegoDaCidade trafego;
    public bool Chegou { get; private set; }

    Animator animator;
    int indice = 1;
    float esperou;
    Vector3 posicaoInicial;
    Quaternion giroInicial;
    static readonly int Velocidade = Animator.StringToHash("Velocidade");

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        posicaoInicial = transform.position;
        giroInicial = transform.rotation;
    }

    void OnEnable()
    {
        if (!TrafegoDaCidade.pedestres.Contains(transform)) TrafegoDaCidade.pedestres.Add(transform);
    }

    void OnDisable()
    {
        TrafegoDaCidade.pedestres.Remove(transform);
    }

    public void Recomecar()
    {
        transform.SetPositionAndRotation(posicaoInicial, giroInicial);
        indice = 1; esperou = 0f; Chegou = false;
    }

    // Muda o caminho (ex.: corre pra baixo da Rodoviária quando começa a chover).
    public void IrPara(Vector3[] caminho, float novaVelocidade)
    {
        var lista = new Vector3[caminho.Length + 1];
        lista[0] = transform.position;
        caminho.CopyTo(lista, 1);
        pontos = lista;
        indice = 1;
        velocidade = novaVelocidade;
        voltaAoComeco = false;
        Chegou = false;
        espera = 0f;
    }

    void Update()
    {
        esperou += Time.deltaTime;
        float v = 0f;
        if (esperou >= espera && pontos.Length >= 2 && !Chegou)
        {
            Vector3 alvo = pontos[indice];
            Vector3 d = alvo - transform.position; d.y = 0f;
            float passo = velocidade * Time.deltaTime;
            Vector3 proximo = transform.position + (d.magnitude > 0.001f ? d.normalized * Mathf.Min(passo, d.magnitude) : Vector3.zero);
            bool podeAndar = true;
            if (trafego != null && trafego.Ligado && NaPista(proximo) && !NaPista(transform.position))
                podeAndar = trafego.PedestrePodeAtravessar(proximo);
            if (podeAndar)
            {
                v = velocidade;
                transform.position = proximo;
                if (d.sqrMagnitude > 0.0004f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Mathf.Min(1f, 8f * Time.deltaTime));
                if (d.magnitude <= passo + 0.01f)
                {
                    indice++;
                    if (indice >= pontos.Length)
                    {
                        if (voltaAoComeco) { transform.position = pontos[0]; indice = 1; }
                        else { Chegou = true; indice = pontos.Length - 1; }
                    }
                }
            }
        }
        if (animator != null) animator.SetFloat(Velocidade, v <= 0.01f ? 0f : v > 2.4f ? 1f : 0.5f, 0.15f, Time.deltaTime);
    }

    // Pistas norte-sul (Eixão e as do leste), onde fica a faixa de pedestre dos cruzamentos.
    static bool NaPista(Vector3 p)
    {
        return p.x > -129.4f && p.x < -121.4f || p.x > -108.2f && p.x < -100.2f || p.x > 88.4f && p.x < 96.4f || p.x > 107.9f && p.x < 115.9f;
    }
}
