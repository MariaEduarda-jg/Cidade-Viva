using UnityEngine;
using UnityEngine.UI;

// Interface da Central de Sinais (os dois modos). Só apresentação.
public class SinaisHUD : MonoBehaviour
{
    [Header("Nível e estrelas")]
    public Text textoDoNivel;
    public Image[] estrelasDosCriterios;
    public Text[] rotulosDosCriterios;
    public Text textoDosErros;
    public Color corGanha = Color.white;
    public Color corPerdida = new Color(0.4f, 0.45f, 0.5f, 0.3f);

    [Header("Recado, dica, tempo e balão")]
    public Text textoDoRecado;
    public GameObject painelDaDica;
    public Text textoDaDica;
    public GameObject painelDoTempo;
    public RectTransform barraDeTempo;
    public GameObject balao;
    public Text textoDoBalao;

    [Header("Abas dos dois modos (só na seleção de níveis)")]
    public GameObject abasDosModos;
    public Image[] frentesDasAbas;
    public Color corDaAba = Color.white;
    public Color corDaAbaEscolhida = Color.yellow;

    [Header("Motorista Mirim")]
    public GameObject controlesDoMotorista;
    public RectTransform barraDeVelocidade;
    [Tooltip("Marca na barra até onde é \"devagar\".")]
    public RectTransform marcaDeDevagar;
    public Image[] luzesDoPainel;
    public Color[] coresDasLuzes = new Color[3];
    public Color corDaLuzApagada = new Color(0.2f, 0.22f, 0.25f, 1f);

    [Header("Sinaleiro")]
    public GameObject controlesDoSinaleiro;
    public Text textoDoContador;
    [Tooltip("Um grupo por via (A, B) e um pros pedestres: somem nos níveis que não usam.")]
    public GameObject[] gruposDoPainel;
    [Tooltip("Botões de cada grupo, na ordem verde, amarelo, vermelho (pedestres: verde, vermelho).")]
    public BotaoDeSinal[] botoesDeSinal;

    private Image imagemDaVelocidade;
    private Color corDaVelocidade;

    public void Modos(bool visivel, int atual)
    {
        abasDosModos.SetActive(visivel);
        for (int i = 0; i < frentesDasAbas.Length; i++)
        {
            frentesDasAbas[i].color = i == atual ? corDaAbaEscolhida : corDaAba;
        }
    }

    // Mostra só os controles do modo em jogo (-1 = nenhum).
    public void Controles(int modo)
    {
        controlesDoMotorista.SetActive(modo == 0);
        controlesDoSinaleiro.SetActive(modo == 1);
    }

    public void Nivel(string texto)
    {
        textoDoNivel.text = texto;
    }

    public void Criterios(bool semErros, bool noTempo, string[] rotulos, string erros)
    {
        bool[] ganhos = { semErros, noTempo };
        for (int i = 0; i < estrelasDosCriterios.Length; i++)
        {
            estrelasDosCriterios[i].color = ganhos[i] ? corGanha : corPerdida;
            rotulosDosCriterios[i].text = i < rotulos.Length ? rotulos[i] : "";
        }
        textoDosErros.text = erros;
    }

    public void Recado(string texto)
    {
        textoDoRecado.text = texto ?? "";
    }

    public void Dica(string texto)
    {
        painelDaDica.SetActive(!string.IsNullOrEmpty(texto));
        textoDaDica.text = texto ?? "";
    }

    // fracao = quanto do tempo ainda resta (0 a 1); negativo esconde.
    public void Tempo(float fracao)
    {
        painelDoTempo.SetActive(fracao >= 0f);
        if (fracao >= 0f)
        {
            barraDeTempo.anchorMax = new Vector2(Mathf.Clamp01(fracao), 1f);
        }
    }

    public void Balao(string texto)
    {
        balao.SetActive(!string.IsNullOrEmpty(texto));
        textoDoBalao.text = texto ?? "";
    }

    // ---- Motorista Mirim

    // No amarelo a barra diz se já está devagar: verde = pode cruzar, vermelha = ainda rápido demais.
    public void Velocidade(float fracao, float fracaoDevagar, bool noAmarelo, bool devagar)
    {
        if (imagemDaVelocidade == null)
        {
            imagemDaVelocidade = barraDeVelocidade.GetComponent<Image>();
            corDaVelocidade = imagemDaVelocidade.color;
        }
        imagemDaVelocidade.color = !noAmarelo ? corDaVelocidade : devagar ? coresDasLuzes[2] : coresDasLuzes[0];
        barraDeVelocidade.anchorMax = new Vector2(Mathf.Clamp01(fracao), 1f);
        marcaDeDevagar.anchorMin = new Vector2(fracaoDevagar, 0f);
        marcaDeDevagar.anchorMax = new Vector2(fracaoDevagar, 1f);
    }

    // Repete na tela, bem grande, a luz do próximo semáforo (ordem das luzes: vermelha, amarela, verde).
    public void LuzDoProximo(CorDoSinal cor, bool temSemaforo)
    {
        int acesa = !temSemaforo ? -1 : cor == CorDoSinal.Vermelho ? 0 : cor == CorDoSinal.Amarelo ? 1 : 2;
        for (int i = 0; i < luzesDoPainel.Length; i++)
        {
            luzesDoPainel[i].color = i == acesa ? coresDasLuzes[i] : corDaLuzApagada;
        }
    }

    // ---- Sinaleiro

    public void Contador(string texto)
    {
        textoDoContador.text = texto;
    }

    public void GruposDoPainel(bool viaA, bool viaB, bool pedestres)
    {
        gruposDoPainel[0].SetActive(viaA);
        gruposDoPainel[1].SetActive(viaB);
        gruposDoPainel[2].SetActive(pedestres);
    }

    // Destaca no painel a luz acesa de cada semáforo (grupo 0 = via A, 1 = via B, 2 = pedestres).
    // Seta amarela pulsando em cima do botão que a criança deveria apertar (criada na hora, 2026-12-04).
    private RectTransform setaDoBotao;
    private BotaoDeSinal botaoApontado;
    public BotaoDeSinal BotaoApontado => botaoApontado;

    public void ApontarBotao(BotaoDeSinal botao)
    {
        if (botaoApontado != null && botaoApontado != botao) botaoApontado.transform.localScale = Vector3.one * (botaoApontado.aro.activeSelf ? 1.12f : 0.92f);
        botaoApontado = botao;
        if (setaDoBotao == null)
        {
            var go = new GameObject("Seta_Do_Botao", typeof(RectTransform), typeof(Image));
            setaDoBotao = (RectTransform)go.transform;
            setaDoBotao.SetParent(controlesDoSinaleiro.transform, false);
            setaDoBotao.sizeDelta = new Vector2(90f, 80f);
            var img = go.GetComponent<Image>();
            img.sprite = Triangulo();
            img.color = new Color(1f, .84f, .15f);
            img.raycastTarget = false;
            var sombra = go.AddComponent<Outline>();
            sombra.effectColor = new Color(.16f, .18f, .2f);
            sombra.effectDistance = new Vector2(3f, -3f);
        }
        setaDoBotao.gameObject.SetActive(botao != null && botao.gameObject.activeInHierarchy);
    }

    private static Sprite triangulo;

    private static Sprite Triangulo()
    {
        if (triangulo != null) return triangulo;
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Ponta pra baixo.
                float meia = (y / (float)(n - 1)) * (n / 2f);
                bool dentro = Mathf.Abs(x - n / 2f) <= meia;
                px[y * n + x] = dentro ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        t.SetPixels32(px);
        t.Apply();
        triangulo = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        return triangulo;
    }

    private void LateUpdate()
    {
        if (setaDoBotao == null || botaoApontado == null || !setaDoBotao.gameObject.activeSelf) return;
        var rb = (RectTransform)botaoApontado.transform;
        float pulo = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 18f;
        Vector3[] cantos = new Vector3[4];
        rb.GetWorldCorners(cantos);
        Vector3 topo = (cantos[1] + cantos[2]) / 2f;
        float escala = setaDoBotao.lossyScale.y;
        setaDoBotao.position = topo + Vector3.up * (105f + pulo) * escala; // acima do título do painel
        float k = 1.12f + 0.1f * Mathf.Sin(Time.unscaledTime * 7f);
        botaoApontado.transform.localScale = Vector3.one * k;
    }

    public void LuzDoPainel(int grupo, CorDoSinal cor)
    {
        foreach (BotaoDeSinal botao in botoesDeSinal)
        {
            if (botao.grupo == grupo)
            {
                botao.Destacar(botao.cor == cor);
            }
        }
    }
}
