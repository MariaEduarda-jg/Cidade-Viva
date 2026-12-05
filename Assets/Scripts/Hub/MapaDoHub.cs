using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Mapa do Hub (2026-11-26; quadro ampliado da superquadra em 2026-11-30): botão "Mapa" (e a tecla M) abre o
// desenho do Plano Piloto visto de cima e, ao lado, a superquadra ampliada, com as 4 áreas nas cores delas e uma
// seta pequena no lugar do jogador. Tocar numa área leva o jogador até a frente dela, com um escurecer
// rápido. O mesmo escurecer serve pro botão "Ir" da campanha (Levar). Gerado pelo MapaDoHubConstrutor.
public class MapaDoHub : MonoBehaviour
{
    public static MapaDoHub Instancia { get; private set; }

    [System.Serializable]
    public class LugarNoMapa
    {
        public string nome;
        public Transform area;
        public Button botao;        // a bolinha no desenho
        public Button botaoDaLista; // o botão com o nome, na lista "Ir para:" ao lado do desenho
        public Button botaoNoDetalhe; // a bolinha grande no quadro ampliado da superquadra
    }

    public Transform jogador;
    public Button botaoMapa;
    public GameObject painel;
    public Button botaoFechar;
    [Tooltip("A imagem do mapa: o mundo (retângulo 'mundo', em x e z) ocupa a imagem inteira.")]
    public RectTransform desenho;
    public Rect mundo;
    public RectTransform voceEstaAqui;
    public RectTransform setaDoJogador;
    public LugarNoMapa[] lugares = new LugarNoMapa[0];
    [Header("Quadro ampliado da superquadra")]
    public RectTransform desenhoDetalhe;
    public Rect mundoDetalhe;
    public RectTransform setaNoDetalhe;
    public Image escurecer;
    [Tooltip("A quantos metros na frente do marcador da área o jogador aparece.")]
    public float distanciaNaFrente = 3.4f;

    public bool Aberto => painel != null && painel.activeSelf;
    public bool Levando { get; private set; }

    private void Awake()
    {
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        if (Aberto) Time.timeScale = 1f;
    }

    private void Start()
    {
        painel.SetActive(false);
        escurecer.gameObject.SetActive(false);
        botaoMapa.onClick.AddListener(Abrir);
        botaoFechar.onClick.AddListener(Fechar);
        foreach (LugarNoMapa l in lugares)
        {
            LugarNoMapa lugar = l;
            if (lugar.botao != null) lugar.botao.onClick.AddListener(() => Ir(lugar));
            if (lugar.botaoDaLista != null) lugar.botaoDaLista.onClick.AddListener(() => Ir(lugar));
            if (lugar.botaoNoDetalhe != null) lugar.botaoNoDetalhe.onClick.AddListener(() => Ir(lugar));
        }
        ArrumarRotulos();
        PermitirToqueLivre(desenho, mundo);
        PermitirToqueLivre(desenhoDetalhe, mundoDetalhe);
    }

    // ------------------------------------------------------------------ nomes do mapa (2026-12-04)
    // Os nomes do Plano Piloto ficavam uns em cima dos outros (o Eixo é estreito nessa escala). No jogo, cada nome
    // vai pra um lugar livre perto do que ele nomeia (posição na imagem, em pixels do desenho de 800 x 600); a
    // "Torre de TV" some porque a torre não existe na cena. Depois, se ainda sobrar nome encostado em outro, o
    // de menos importância some. A cena não muda.
    private static readonly (string nome, float x, float y)[] LugarDosNomes =
    {
        ("Tenda da Glotec", -290f, 111f),
        ("Eixo Monumental", -265f, -3f),
        ("Rodoviária", 14f, 48f),
        ("Esplanada", 86f, 98f),
        ("Asa Norte", -58f, 160f),
        ("Catedral", -84f, -115f),
        ("Museu", -218f, -129f),
        ("Congresso", 240f, -39f),
        ("Lago Paranoá", 253f, -125f),
        ("Asa Sul", -58f, -205f),
        ("Superquadra", 82f, -196f),
        ("Eixão", -140f, -268f),
        ("Ponte JK", 232f, -241f),
        ("Lago Sul", 369f, -261f),
    };
    private static readonly string[] NomesQueSomem = { "Torre de TV" };
    // Ordem de importância: quem vem antes fica, se dois ainda se encostarem.
    private static readonly string[] Importancia =
    {
        "Tenda da Glotec", "Eixo Monumental", "Catedral", "Museu", "Congresso", "Rodoviária", "Esplanada",
        "Praça dos Três Poderes", "Lago Paranoá", "Asa Norte", "Asa Sul", "Eixão", "Ponte JK", "Superquadra", "Lago Sul",
    };

    private void ArrumarRotulos()
    {
        foreach (RectTransform quadro in new[] { desenho, desenhoDetalhe })
        {
            if (quadro == null) continue;
            var nomes = new System.Collections.Generic.List<Text>();
            foreach (Text t in quadro.GetComponentsInChildren<Text>(true))
            {
                t.raycastTarget = false; // o toque passa pro desenho
                if (t.transform.parent != quadro || t.name != "Rotulo" || !t.gameObject.activeSelf) continue;
                string n = t.text.Replace("\n", " ").Trim();
                if (System.Array.IndexOf(NomesQueSomem, n) >= 0) { t.gameObject.SetActive(false); continue; }
                foreach (var l in LugarDosNomes)
                    if (l.nome == n && quadro == desenho) ((RectTransform)t.transform).anchoredPosition = new Vector2(l.x, l.y);
                nomes.Add(t);
            }
            nomes.Sort((a, b) => Ordem(a).CompareTo(Ordem(b)));
            var ocupados = new System.Collections.Generic.List<Rect>();
            foreach (Text t in nomes)
            {
                Rect r = AreaDoTexto(t);
                bool encosta = false;
                foreach (Rect o in ocupados) if (o.Overlaps(r)) { encosta = true; break; }
                if (encosta) { t.gameObject.SetActive(false); continue; }
                ocupados.Add(r);
            }
        }
        // Os nomes das estações no quadro da tenda: em cima das duas do fundo (cada um pro seu lado) e embaixo
        // das duas da frente, pra nenhum cobrir outra bolinha.
        foreach (LugarNoMapa l in lugares)
        {
            if (l.botaoNoDetalhe == null || l.area == null) continue;
            Transform nome = l.botaoNoDetalhe.transform.Find("Nome");
            if (nome == null) continue;
            Vector2 b = ((RectTransform)l.botaoNoDetalhe.transform).anchoredPosition;
            bool fundo = b.y > 20f;
            ((RectTransform)nome).anchoredPosition = fundo ? new Vector2(b.x < 0f ? -60f : 60f, 55f) : new Vector2(0f, -55f);
        }
    }

    private static int Ordem(Text t)
    {
        int i = System.Array.IndexOf(Importancia, t.text.Replace("\n", " ").Trim());
        return i < 0 ? 99 : i;
    }

    // O retângulo que o texto ocupa de verdade (não a caixa inteira), com um pouco de folga.
    private static Rect AreaDoTexto(Text t)
    {
        RectTransform r = (RectTransform)t.transform;
        float w = Mathf.Min(r.rect.width, t.preferredWidth) + 8f, h = Mathf.Min(r.rect.height, t.preferredHeight) + 4f;
        Vector2 c = r.anchoredPosition;
        return new Rect(c.x - w / 2f, c.y - h / 2f, w, h);
    }

    // ------------------------------------------------------------------ tocar em qualquer lugar do mapa
    // (2026-12-04, pedido da usuária: a dica dizia "toque num lugar" e só as bolinhas funcionavam.) O jogador vai
    // pro ponto tocado; se ali não é lugar de andar (pista, prédio, longe da tenda e do Eixo), vai pro lugar
    // andável e livre mais perto.
    private void PermitirToqueLivre(RectTransform quadro, Rect m)
    {
        if (quadro == null) return;
        Image img = quadro.GetComponent<Image>();
        if (img != null) img.raycastTarget = true;
        var toque = quadro.gameObject.GetComponent<ToqueNoMapa>() ?? quadro.gameObject.AddComponent<ToqueNoMapa>();
        toque.mapa = this;
        toque.mundo = m;
        foreach (Text t in painel.GetComponentsInChildren<Text>(true))
            if (t.name == "Dica" && t.transform.parent == painel.transform) t.text = "Toque em qualquer lugar do mapa pra ir até lá.";
    }

    // Ponto do mundo (no chão) de um ponto do desenho.
    public static Vector3 NoMundo(Vector2 local, RectTransform d, Rect m)
    {
        Rect r = d.rect;
        return new Vector3(m.xMin + (local.x / r.width + 0.5f) * m.width, 0f, m.yMin + (local.y / r.height + 0.5f) * m.height);
    }

    public void IrPara(Vector3 noMundo)
    {
        if (Levando || jogador == null) return;
        Fechar();
        Vector3 destino = LimitesDoEixo.Instancia != null ? LimitesDoEixo.Instancia.MaisPerto(noMundo) : noMundo;
        Levar(destino, Quaternion.Euler(0f, jogador.eulerAngles.y, 0f));
    }

    private void Update()
    {
        if (Levando) return;
        if (Aberto)
        {
            if (Teclado.Apertou(KeyCode.M) || Teclado.Apertou(KeyCode.Escape)) Fechar();
            else AtualizarVoce();
            return;
        }
        botaoMapa.gameObject.SetActive(!Conversando);
        if (Teclado.Apertou(KeyCode.M)) Abrir();
    }

    private static bool Conversando => CampanhaNoHub.Instancia != null && CampanhaNoHub.Instancia.Conversando;

    public void Abrir()
    {
        // Não abre por cima da loja (que para o jogo), do cartão do verbete nem de uma conversa.
        if (Aberto || Levando || Time.timeScale <= 0f || CartaoVerbete.EstaAberto || Conversando) return;
        CameraFollow.SoltarOMouse();
        painel.SetActive(true);
        painel.transform.SetAsLastSibling();
        Time.timeScale = 0f;
        AtualizarVoce();
    }

    public void Fechar()
    {
        if (!Aberto) return;
        painel.SetActive(false);
        Time.timeScale = 1f;
    }

    // Posição (na imagem do mapa) de um ponto do mundo.
    public Vector2 NoMapa(Vector3 p) => NoDesenho(p, desenho, mundo);

    public static Vector2 NoDesenho(Vector3 p, RectTransform d, Rect m)
    {
        Rect r = d.rect;
        return new Vector2(((p.x - m.xMin) / m.width - 0.5f) * r.width, ((p.z - m.yMin) / m.height - 0.5f) * r.height);
    }

    private void AtualizarVoce()
    {
        if (jogador == null) return;
        voceEstaAqui.anchoredPosition = NoMapa(jogador.position);
        setaDoJogador.localEulerAngles = new Vector3(0f, 0f, -jogador.eulerAngles.y);
        if (setaNoDetalhe != null && desenhoDetalhe != null)
        {
            bool dentro = mundoDetalhe.Contains(new Vector2(jogador.position.x, jogador.position.z));
            setaNoDetalhe.gameObject.SetActive(dentro);
            setaNoDetalhe.anchoredPosition = NoDesenho(jogador.position, desenhoDetalhe, mundoDetalhe);
            setaNoDetalhe.localEulerAngles = new Vector3(0f, 0f, -jogador.eulerAngles.y);
        }
    }

    private void Ir(LugarNoMapa lugar)
    {
        if (lugar.area == null) return;
        Fechar();
        Vector3 frente = lugar.area.position + lugar.area.rotation * Vector3.back * distanciaNaFrente;
        Vector3 olhar = lugar.area.position - frente;
        olhar.y = 0f;
        Levar(frente, Quaternion.LookRotation(olhar));
    }

    // Escurece rápido, põe o jogador no lugar (olhando pra "giro") e clareia.
    public void Levar(Vector3 destino, Quaternion giro)
    {
        if (Levando || jogador == null) return;
        StartCoroutine(Levando_(destino, giro));
    }

    private IEnumerator Levando_(Vector3 destino, Quaternion giro)
    {
        Levando = true;
        escurecer.gameObject.SetActive(true);
        escurecer.transform.SetAsLastSibling();
        yield return Escurecer(0f, 1f, 0.18f);
        Teleportar(jogador, PontoLivre(jogador, destino), giro);
        yield return new WaitForSecondsRealtime(0.08f);
        yield return Escurecer(1f, 0f, 0.25f);
        escurecer.gameObject.SetActive(false);
        Levando = false;
        if (CampanhaNoHub.Instancia != null) CampanhaNoHub.Instancia.Atualizar();
    }

    private IEnumerator Escurecer(float de, float ate, float tempo)
    {
        for (float t = 0f; t < tempo; t += Time.unscaledDeltaTime)
        {
            escurecer.color = new Color(0f, 0f, 0f, Mathf.Lerp(de, ate, t / tempo));
            yield return null;
        }
        escurecer.color = new Color(0f, 0f, 0f, ate);
    }

    // Um ponto livre no chão perto do destino: nunca em cima de poste, banco ou fora do caminho (pela grade da
    // trilha, que já respeita as paredes da beira das vias) e com lugar pro corpo inteiro (pela física).
    public static Vector3 PontoLivre(Transform jogador, Vector3 destino)
    {
        Vector3 p = destino;
        if (CampanhaNoHub.Instancia != null && CampanhaNoHub.Instancia.PontoLivreNaGrade(destino, out Vector3 q)) p = q;
        CharacterController cc = jogador != null ? jogador.GetComponent<CharacterController>() : null;
        float raio = cc != null ? cc.radius + .1f : .6f;
        for (int volta = 0; volta < 40; volta++)
        {
            float ang = volta * 2.4f, dist = volta == 0 ? 0f : .5f + volta * .25f;
            Vector3 t = p + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * dist;
            bool batido = Physics.CheckCapsule(t + Vector3.up * (raio + .35f), t + Vector3.up * 1.8f, raio, ~0, QueryTriggerInteraction.Ignore);
            bool andavel = LimitesDoEixo.Instancia == null || LimitesDoEixo.Instancia.Andavel(t);
            if (!batido && andavel) return t;
        }
        return p;
    }

    // Põe o jogador no lugar e a câmera logo atrás dele, sem deslizar pelo mapa.
    public static void Teleportar(Transform quem, Vector3 destino, Quaternion giro)
    {
        CharacterController cc = quem.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        quem.SetPositionAndRotation(new Vector3(destino.x, quem.position.y, destino.z), giro);
        if (cc != null) cc.enabled = true;
        foreach (CameraFollow c in FindObjectsByType<CameraFollow>())
        {
            if (c.target != quem) continue;
            c.Giro = giro.eulerAngles.y;
            c.transform.position = c.PosicaoPara(quem.position);
            c.transform.LookAt(quem.position + Vector3.up * c.lookHeightOffset);
        }
    }
}
