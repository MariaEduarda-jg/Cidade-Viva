using UnityEngine;

// Carros passando pela via de um problema das Obras da Cidade (a via corre em X).
// Com "Parado", os carros que ainda não chegaram na faixa esperam antes dela; os que já estão em
// cima terminam de passar. É o "quando o veículo para" da definição de faixa de pedestre.
public class ObraTransito : MonoBehaviour
{
    public Transform[] carros = new Transform[0];
    [Tooltip("+1 = anda pra +X, -1 = anda pra -X (um por carro).")]
    public float[] sentidos = new float[0];
    public float velocidade = 4f;
    [Tooltip("O carro some numa ponta e volta na outra, a esta distância do meio (fora da tela).")]
    public float meiaLargura = 10f;
    [Tooltip("Metade da largura da faixa de pedestre, mais a folga pro carro parar antes.")]
    public float zonaDaFaixa = 4.6f;

    [Tooltip("Distância mínima até o carro da frente quando a fila para.")]
    public float distanciaNaFila = 5.5f;

    public bool Parado { get; set; }

    // true quando nenhum carro está em cima da travessia.
    public bool FaixaLivre
    {
        get
        {
            foreach (Transform c in carros)
            {
                if (Mathf.Abs(c.localPosition.x) < zonaDaFaixa - 0.3f)
                {
                    return false;
                }
            }
            return true;
        }
    }

    private bool CarroNaFrente(int eu, float x, float sentido)
    {
        for (int j = 0; j < carros.Length; j++)
        {
            if (j == eu || sentidos[j] != sentido)
            {
                continue;
            }
            float frente = (carros[j].localPosition.x - x) * sentido;
            if (frente > 0f && frente < distanciaNaFila)
            {
                return true;
            }
        }
        return false;
    }

    private void Update()
    {
        for (int i = 0; i < carros.Length; i++)
        {
            Vector3 p = carros[i].localPosition;
            float sentido = sentidos[i];
            float novo = p.x + sentido * velocidade * Time.deltaTime;
            bool indoPraFaixa = sentido * p.x < 0f;
            if (Parado && indoPraFaixa && Mathf.Abs(p.x) >= zonaDaFaixa && Mathf.Abs(novo) < zonaDaFaixa)
            {
                continue;
            }
            // Fila: não encosta no carro da frente que está parado (mesma mão).
            if (Parado && CarroNaFrente(i, p.x, sentido))
            {
                continue;
            }
            if (novo > meiaLargura)
            {
                novo -= meiaLargura * 2f;
            }
            else if (novo < -meiaLargura)
            {
                novo += meiaLargura * 2f;
            }
            p.x = novo;
            carros[i].localPosition = p;
        }
    }
}
