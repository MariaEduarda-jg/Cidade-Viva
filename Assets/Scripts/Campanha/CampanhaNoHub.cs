using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A campanha no Hub: NPCs, conversas (balões com Ouvir), objetivo fixo no alto, trilha de setas no chão,
// tutorial do Dia 1 com a mãe, áreas bloqueadas (o NPC explica) e a volta de uma missão (o NPC agradece,
// o lugar se conserta com uma animação curta e as moedas aparecem). Gerado pelo CampanhaConstrutor.
public class CampanhaNoHub : MonoBehaviour
{
    public static CampanhaNoHub Instancia { get; private set; }

    [Header("Cena")]
    public NpcDaCampanha[] npcs = new NpcDaCampanha[0];
    public Transform jogador;
    [Tooltip("Um grupo Conserto_<id> por missão, com os filhos Antes e Depois.")]
    public Transform consertos;
    public ParticleSystem confete;
    public ParticleSystem poeira;
    public AudioSource som;
    public AudioClip somDoConserto, somDasMoedas, somDaConversa;

    [Header("Trilha de setas")]
    public GameObject modeloDaSeta;
    [Tooltip("Grade do mapa pra achar o caminho (assada pelo construtor): 1 = dá pra andar.")]
    public byte[] livre = new byte[0];
    public int largura, altura;
    public Vector2 origemDaGrade;
    public float passoDaGrade = 0.6f;
    public float espacoEntreSetas = 2.4f;
    public int maximoDeSetas = 45;

    [Header("Interface")]
    public GameObject barraDoObjetivo;
    [Tooltip("Faixa colorida da barra do objetivo: fica na cor da área do objetivo (Area_* -> cor).")]
    public Image faixaDoObjetivo;
    public string[] areasDasCores = new string[0];
    public Color[] coresDasAreas = new Color[0];
    public Color corSemArea = Color.white;
    public Text textoDoObjetivo;
    public GameObject painelDaConversa;
    public Text nomeDeQuemFala;
    public Text textoDaFala;
    public Button botaoOuvir;
    public Button botaoSeguir;
    public Text textoDoSeguir;
    public Button botaoConversar;
    public Button botaoPular;
    [Tooltip("Botão \"Ir\" na barra do objetivo: leva o jogador pra perto de quem ele precisa encontrar.")]
    public Button botaoIr;
    public RectTransform setaDoAlbum;
    public GameObject avisoDasMoedas;
    public Text textoDasMoedas;
    public GameObject dicaDoOlhar;

    public bool Conversando => painelDaConversa != null && painelDaConversa.activeSelf;
    // Tela "Etapa X concluída!" aberta, ou a câmera mostrando um conserto longe.
    public bool MostrandoEtapa => telaDaEtapa != null;
    public bool Ocupado => ocupado;

    // Criados na hora (a cena do Hub é editada à mão): barra "Cidade reconstruída", botão "Agora não" da conversa
    // e a tela de fim de etapa.
    [NonSerialized] public Text textoDoProgresso;
    [NonSerialized] public RectTransform preenchimentoDoProgresso;
    [NonSerialized] public Button botaoAgoraNao;
    [NonSerialized] public GameObject telaDaEtapa;
    [NonSerialized] public Button botaoContinuarDaEtapa;
    private UiNaHora ui;
    private Action aoRecusar;
    private Vector2 tamanhoDaFala, posicaoDaFala;

    private readonly List<Transform> setas = new List<Transform>();
    private string[] falas = new string[0];
    private int falaAtual;
    private Action aoTerminar;
    private NpcDaCampanha falando;
    private PlayerMovement movimento;
    private float proximaTrilha;
    private Vector3 alvoDaTrilha;
    private bool temAlvo;
    private bool ocupado; // sequência de volta da missão rodando
    private List<Vector3> caminhoGuardado;
    private Vector3 alvoGuardado, inicioGuardado;
    private NpcDaCampanha alvoDoIr;
    private Transform alvoDoIrLugar; // "Ir" pra um lugar (a área do Corre, Correndo! na festa)
    private byte[] livreOriginal;    // a grade assada, antes das paredes do jogo (LimitesDoEixo)
    private readonly List<Bounds> pisos = new List<Bounds>(); // pisos sem colisor (gramado da praça, calçadas)
    private RectTransform setaNaBorda;
    // Pro piloto.
    public bool SetaNaBordaVisivel => setaNaBorda != null && setaNaBorda.gameObject.activeSelf;
    public GameObject FestaDoFim => festa;
    private GameObject festa;
    private Transform areaDoCorre;
    public const string NomeDaFesta = "Festa_Da_Reconstrucao";

    private CampanhaDados D => Campanha.Dados;
    private ProgressoDaCampanha P => Campanha.P;

    private void Awake()
    {
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        if (!Campanha.Existe)
        {
            gameObject.SetActive(false);
            return;
        }
        Campanha.Preparar();
        movimento = jogador != null ? jogador.GetComponent<PlayerMovement>() : null;
        painelDaConversa.SetActive(false);
        botaoConversar.gameObject.SetActive(false);
        avisoDasMoedas.SetActive(false);
        setaDoAlbum.gameObject.SetActive(false);
        modeloDaSeta.SetActive(false);
        botaoOuvir.onClick.AddListener(Ouvir);
        botaoSeguir.onClick.AddListener(Seguir);
        botaoConversar.onClick.AddListener(ConversarComQuemEstaPerto);
        botaoPular.onClick.AddListener(PularTutorial);
        if (botaoIr != null) botaoIr.onClick.AddListener(IrAteONpc);
        botaoOuvir.GetComponentInChildren<Text>().text = D.textoOuvir;
        botaoConversar.GetComponentInChildren<Text>().text = D.textoConversar;
        botaoPular.GetComponentInChildren<Text>().text = D.textoPular;
        ui = new UiNaHora(textoDoObjetivo.font, botaoPular.GetComponentInChildren<Text>().font, barraDoObjetivo.GetComponent<Image>().sprite);
        MontarProgresso();
        MontarAgoraNao();
        AtualizarTransito();

        // Os semáforos da cidade ficam por conta das missões (cada cruzamento volta com a sua), não da faixa da
        // Central de Sinais: no jogo eles saem dos grupos Ordem_3/Caos_3 (a cena não muda).
        SoltarSemaforosDaCidade();
        // Consertos: o que a criança já fez aparece; o resto fica como a enchente deixou.
        foreach (MissaoDaCampanha m in Campanha.Todas()) AplicarEstado(m, Campanha.Feita(m));
        FecharPistasComBagunca();
        AcharPisos();
        MontarSetaNaBorda();
        if (LimitesDoEixo.Instancia == null) new GameObject("Limites_Do_Eixo").AddComponent<LimitesDoEixo>();
        // A festa (e o Corre, Correndo!) só aparece depois da campanha.
        foreach (GameObject raiz in gameObject.scene.GetRootGameObjects()) if (raiz.name == NomeDaFesta) festa = raiz;
        if (festa != null)
        {
            festa.SetActive(Campanha.Acabou || Perfis.Ativo.professor);
            AreaTrigger corre = festa.GetComponentInChildren<AreaTrigger>(true);
            if (corre != null) areaDoCorre = corre.transform;
        }
        StartCoroutine(Comecar());
    }

    private IEnumerator Comecar()
    {
        yield return null; // deixa o HubSpawn pôr o jogador no lugar
        Atualizar();
        MissaoDaCampanha voltou = Campanha.Buscar(Campanha.VoltandoDe);
        Campanha.VoltandoDe = null;
        // Missões feitas que ainda não tiveram a volta (a que foi jogada pela missão primeiro; depois as que a
        // criança jogou pela tela de seleção ou pelo "Próximo nível").
        var lista = Campanha.PorAgradecer();
        if (voltou != null) { lista.Remove(voltou); lista.Insert(0, voltou); }
        bool primeira = true;
        foreach (MissaoDaCampanha m in lista)
        {
            yield return Voltar(m, primeira && m == voltou);
            primeira = false;
        }
        if (lista.Count == 0 && Campanha.EtapaParaComemorar > 0)
        {
            yield return FimDeEtapa();
        }
        // Logo depois da abertura, antes da mãe: o tutorial dos controles.
        else if (lista.Count == 0 && TutorialDosControles.Precisa(P))
        {
            TutorialDosControles.Comecar(this);
        }
        Atualizar();
    }

    // ------------------------------------------------------------------ a cada quadro

    private void Update()
    {
        AtualizarSetaNaBorda();
        if (ocupado) return;
        if (TutorialDosControles.Rodando)
        {
            // Durante o tutorial dos controles ninguém conversa e não tem trilha.
            botaoConversar.gameObject.SetActive(false);
            if (Time.time >= proximaTrilha) { proximaTrilha = Time.time + 0.25f; DesenharTrilha(); }
            return;
        }
        if (MostrandoEtapa) return;
        if (Conversando)
        {
            if (aoRecusar != null && Teclado.Apertou(KeyCode.Escape)) Recusar();
            else if (Teclado.Apertou(KeyCode.Return) || Teclado.Apertou(KeyCode.Space) || Teclado.Apertou(KeyCode.E)) Seguir();
            else if (Teclado.Apertou(KeyCode.O)) Ouvir();
            return;
        }

        NpcDaCampanha perto = QuemEstaPerto();
        botaoConversar.gameObject.SetActive(perto != null && !AvisoDoHub.Visivel);
        if (perto != null && (Teclado.Apertou(KeyCode.E) || TocouNo(perto)))
        {
            Conversar(perto);
            return;
        }

        if (!P.tutorialFeito && P.passoDoTutorial == 0 && Npc(QuemFala.Mae) != null && Npc(QuemFala.Mae).Distancia < 4f)
        {
            P.passoDoTutorial = 1;
            Atualizar();
        }
        // Fim de etapa (e o aviso da festa): a conversa com a mãe abre sozinha quando a criança chega perto dela.
        NpcDaCampanha mae = Npc(QuemFala.Mae);
        if (P.tutorialFeito && mae != null && mae.Distancia < 3f && (Campanha.MaeTemConversa || MaeTemAvisoDaFesta) && !AvisoDoHub.Visivel
            && (MapaDoHub.Instancia == null || !MapaDoHub.Instancia.Levando))
        {
            Conversar(mae);
            return;
        }

        if (Time.time >= proximaTrilha)
        {
            proximaTrilha = Time.time + 0.25f;
            DesenharTrilha();
        }
        AnimarSetas();
    }

    private NpcDaCampanha QuemEstaPerto()
    {
        NpcDaCampanha melhor = null;
        foreach (NpcDaCampanha n in npcs)
        {
            if (n != null && n.Perto && (melhor == null || n.Distancia < melhor.Distancia)) melhor = n;
        }
        return melhor;
    }

    private bool TocouNo(NpcDaCampanha npc)
    {
        // Vale o clique solto sem ter virado arrasto da câmera (arrastar a partir do NPC só gira).
        if (!CameraFollow.ClicouNoCenario(out Vector3 onde) || Camera.main == null) return false;
        Ray raio = Camera.main.ScreenPointToRay(onde);
        return Physics.Raycast(raio, out RaycastHit h, 60f) && h.collider.GetComponentInParent<NpcDaCampanha>() == npc;
    }

    public NpcDaCampanha Npc(QuemFala q)
    {
        foreach (NpcDaCampanha n in npcs) if (n != null && n.quem == q) return n;
        return null;
    }

    private NpcDaCampanha NpcDaArea(string area)
    {
        foreach (NpcDaCampanha n in npcs) if (n != null && n.areaDoHub == area) return n;
        return null;
    }

    // ------------------------------------------------------------------ objetivo, "!" e trilha

    public void Atualizar()
    {
        string objetivo = "";
        temAlvo = false;
        alvoDoIr = null;
        alvoDoIrLugar = null;
        string areaDoObjetivo = null;
        NpcDaCampanha mae = Npc(QuemFala.Mae);
        MissaoDaCampanha ativa = Campanha.Ativa;

        bool controles = TutorialDosControles.Rodando;
        if (controles)
        {
            objetivo = "";
        }
        else if (!P.tutorialFeito && P.passoDoTutorial <= 1)
        {
            objetivo = P.passoDoTutorial == 0 ? D.objetivoAndarAteAMae : D.objetivoFalarComAMae;
            Alvo(mae);
        }
        else if (!P.tutorialFeito && P.passoDoTutorial == 4)
        {
            objetivo = D.objetivoAbrirOAlbum;
        }
        else if (Campanha.MaeTemConversa)
        {
            objetivo = D.objetivoVoltarAMae;
            Alvo(mae);
            alvoDoIr = mae;
        }
        else if (ativa != null)
        {
            objetivo = ativa.objetivo;
            GameObject area = GameObject.Find(ativa.areaDoHub);
            if (area != null) { alvoDaTrilha = area.transform.position; temAlvo = true; }
            alvoDoIr = Npc(ativa.npc);
            areaDoObjetivo = ativa.areaDoHub;
        }
        else if (Campanha.Sugerida != null)
        {
            MissaoDaCampanha s = Campanha.Sugerida;
            objetivo = string.Format(D.objetivoFalarCom, D.NomeDe(s.npc), D.LugarDe(s.npc));
            Alvo(Npc(s.npc));
            alvoDoIr = Npc(s.npc);
            areaDoObjetivo = s.areaDoHub;
        }
        else if (MaeTemAvisoDaFesta)
        {
            objetivo = D.objetivoFalarComAMaeDaFesta;
            Alvo(mae);
            alvoDoIr = mae;
        }
        else if (Campanha.Acabou && areaDoCorre != null && !CorreJogado)
        {
            objetivo = D.objetivoIrAFesta;
            alvoDaTrilha = areaDoCorre.position;
            temAlvo = true;
            alvoDoIrLugar = areaDoCorre;
        }
        else if (Campanha.Acabou)
        {
            // Depois do final: tudo livre; o objetivo vira juntar as estrelas.
            int ganhas = Campanha.EstrelasGanhas, total = Campanha.Total * 3;
            objetivo = ganhas >= total ? D.objetivoTudoCompleto : string.Format(D.objetivoTresEstrelas, ganhas, total);
        }
        else
        {
            objetivo = D.objetivoLivre;
        }

        textoDoObjetivo.text = objetivo;
        AtualizarProgresso();
        PintarObjetivo(areaDoObjetivo);
        barraDoObjetivo.SetActive(!string.IsNullOrEmpty(objetivo));
        botaoPular.gameObject.SetActive(!P.tutorialFeito);
        // No começo do tutorial (andar até a mãe e falar com ela) não tem "Ir": é ali que a criança aprende a andar.
        if (botaoIr != null) botaoIr.gameObject.SetActive(!controles && (alvoDoIr != null || alvoDoIrLugar != null) && (P.tutorialFeito || P.passoDoTutorial >= 2));
        setaDoAlbum.gameObject.SetActive(!P.tutorialFeito && P.passoDoTutorial == 4);
        if (dicaDoOlhar != null) dicaDoOlhar.SetActive(P.tutorialFeito);

        // "!" em quem tem conversa nova; seta grande na mãe no começo do tutorial.
        foreach (NpcDaCampanha n in npcs)
        {
            if (n == null) continue;
            bool exclama;
            if (n.quem == QuemFala.Mae)
                exclama = (!P.tutorialFeito && P.passoDoTutorial <= 1) || Campanha.MaeTemConversa || MaeTemAvisoDaFesta;
            else
                exclama = P.passoDoTutorial >= 2 || P.tutorialFeito ? Campanha.DisponivelDe(n.quem) != null && (ativa == null || ativa.npc != n.quem) : false;
            if (controles) exclama = false;
            n.Marcar(exclama, !controles && n.quem == QuemFala.Mae && !P.tutorialFeito && P.passoDoTutorial <= 1);
        }
        proximaTrilha = 0f;
    }

    // A faixa da barra do objetivo e o botão "Ir" ficam na cor da área (a mesma da calçada e do portal).
    private void PintarObjetivo(string area)
    {
        Color cor = corSemArea;
        for (int i = 0; i < areasDasCores.Length && i < coresDasAreas.Length; i++)
        {
            if (areasDasCores[i] == area) cor = coresDasAreas[i];
        }
        if (faixaDoObjetivo != null) faixaDoObjetivo.color = cor;
        if (botaoIr != null && area != null)
        {
            if (botaoIr.targetGraphic != null) botaoIr.targetGraphic.color = cor;
            Image sombra = botaoIr.GetComponent<Image>();
            if (sombra != null) sombra.color = new Color(cor.r * .68f, cor.g * .68f, cor.b * .68f, 1f);
        }
    }

    private void Alvo(NpcDaCampanha npc)
    {
        if (npc == null) return;
        alvoDaTrilha = npc.transform.position;
        temAlvo = true;
    }

    private void DesenharTrilha()
    {
        int usadas = 0;
        if (temAlvo && jogador != null && !Conversando)
        {
            if (caminhoGuardado == null || Vector3.Distance(alvoGuardado, alvoDaTrilha) > 0.5f || Vector3.Distance(inicioGuardado, jogador.position) > 1.5f)
            {
                caminhoGuardado = Caminho(jogador.position, alvoDaTrilha);
                alvoGuardado = alvoDaTrilha;
                inicioGuardado = jogador.position;
            }
            var caminho = new List<Vector3>(caminhoGuardado);
            caminho[0] = jogador.position;
            float andado = 1.6f;
            float total = 0f;
            for (int i = 1; i < caminho.Count; i++) total += Vector3.Distance(caminho[i - 1], caminho[i]);
            if (total > 3.5f)
            {
                for (int i = 1; i < caminho.Count && usadas < maximoDeSetas; i++)
                {
                    Vector3 a = caminho[i - 1], b = caminho[i];
                    float trecho = Vector3.Distance(a, b);
                    Vector3 dir = trecho > 0.01f ? (b - a) / trecho : Vector3.forward;
                    float d = andado;
                    for (; d < trecho && usadas < maximoDeSetas; d += espacoEntreSetas)
                    {
                        Vector3 p = a + dir * d;
                        if (Vector3.Distance(p, alvoDaTrilha) < 2f) continue;
                        p.y = AlturaDoPiso(p) + 0.05f;
                        if (Physics.CheckSphere(new Vector3(p.x, 0.6f + p.y, p.z), 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        Transform s = Seta(usadas++);
                        s.SetPositionAndRotation(p, Quaternion.LookRotation(dir));
                    }
                    andado = d - trecho;
                }
            }
        }
        for (int i = usadas; i < setas.Count; i++) setas[i].gameObject.SetActive(false);
    }

    private Transform Seta(int i)
    {
        while (setas.Count <= i)
        {
            GameObject s = Instantiate(modeloDaSeta, transform);
            s.name = "Seta_Da_Trilha";
            setas.Add(s.transform);
        }
        setas[i].gameObject.SetActive(true);
        return setas[i];
    }

    private void AnimarSetas()
    {
        float t = Time.time * 2.2f;
        for (int i = 0; i < setas.Count; i++)
        {
            if (!setas[i].gameObject.activeSelf) continue;
            float k = 0.85f + 0.25f * Mathf.Max(0f, Mathf.Sin(t - i * 0.45f));
            setas[i].localScale = new Vector3(k, 1f, k);
        }
    }

    // Caminho de verdade pelo Hub: busca A* numa grade do mapa (1 = dá pra andar), assada pelo construtor
    // com os colisores do cenário (o mesmo teste de cápsula do jogador). Depois o caminho é "alisado":
    // só ficam os pontos onde ele precisa virar. Público pro piloto de testes seguir a mesma trilha.
    public List<Vector3> Caminho(Vector3 de, Vector3 ate)
    {
        var pontos = new List<Vector3> { de };
        if (livre == null || livre.Length != largura * altura || largura == 0)
        {
            pontos.Add(ate);
            return pontos;
        }
        int a = CelulaLivreMaisPerto(Celula(de)), b = CelulaLivreMaisPerto(Celula(ate));
        if (a < 0 || b < 0) { pontos.Add(ate); return pontos; }

        var custo = new float[livre.Length];
        var veio = new int[livre.Length];
        for (int i = 0; i < custo.Length; i++) { custo[i] = float.MaxValue; veio[i] = -1; }
        var fila = new FilaDePrioridade();
        custo[a] = 0f;
        fila.Por(a, Heuristica(a, b));
        int passos = 0;
        while (fila.Quantos > 0 && passos++ < 400000)
        {
            int u = fila.Tirar();
            if (u == b) break;
            int ux = u % largura, uz = u / largura;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int vx = ux + dx, vz = uz + dz;
                    if (vx < 0 || vz < 0 || vx >= largura || vz >= altura) continue;
                    int v = vz * largura + vx;
                    if (livre[v] == 0) continue;
                    // Diagonal só se as duas vizinhas retas também estão livres (não corta quina).
                    if (dx != 0 && dz != 0 && (livre[uz * largura + vx] == 0 || livre[vz * largura + ux] == 0)) continue;
                    float nc = custo[u] + (dx != 0 && dz != 0 ? 1.4142f : 1f);
                    if (nc < custo[v])
                    {
                        custo[v] = nc;
                        veio[v] = u;
                        fila.Por(v, nc + Heuristica(v, b));
                    }
                }
        }
        if (veio[b] < 0 && a != b) { pontos.Add(ate); return pontos; }

        var celulas = new List<int>();
        for (int c = b; c >= 0; c = veio[c]) { celulas.Add(c); if (c == a) break; }
        celulas.Reverse();
        // Alisar: de cada ponto guardado, pula pro mais longe que ainda se vê em linha reta pela grade.
        int k = 0;
        while (k < celulas.Count - 1)
        {
            int j = celulas.Count - 1;
            while (j > k + 1 && !LinhaLivre(celulas[k], celulas[j])) j--;
            if (j != celulas.Count - 1) pontos.Add(Centro(celulas[j]));
            k = j;
        }
        pontos.Add(ate);
        return pontos;
    }

    private int Celula(Vector3 p)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt((p.x - origemDaGrade.x) / passoDaGrade), 0, largura - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt((p.z - origemDaGrade.y) / passoDaGrade), 0, altura - 1);
        return z * largura + x;
    }

    private Vector3 Centro(int c)
    {
        return new Vector3(origemDaGrade.x + (c % largura) * passoDaGrade, 0f, origemDaGrade.y + (c / largura) * passoDaGrade);
    }

    private float Heuristica(int a, int b)
    {
        int dx = Mathf.Abs(a % largura - b % largura), dz = Mathf.Abs(a / largura - b / largura);
        return Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz);
    }

    private int CelulaLivreMaisPerto(int c)
    {
        if (livre[c] != 0) return c;
        int cx = c % largura, cz = c / largura;
        for (int r = 1; r <= 8; r++)
        {
            int melhor = -1;
            float d = float.MaxValue;
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= largura || z >= altura || livre[z * largura + x] == 0) continue;
                    float dd = dx * dx + dz * dz;
                    if (dd < d) { d = dd; melhor = z * largura + x; }
                }
            if (melhor >= 0) return melhor;
        }
        return -1;
    }

    private bool LinhaLivre(int a, int b)
    {
        int x0 = a % largura, z0 = a / largura, x1 = b % largura, z1 = b / largura;
        int n = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0));
        for (int i = 0; i <= n; i++)
        {
            float t = n == 0 ? 0f : i / (float)n;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), z = Mathf.RoundToInt(Mathf.Lerp(z0, z1, t));
            // Folga de uma célula pros lados (o caminho alisado não raspa nas coisas).
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx != 0 && dz != 0) continue;
                    int xx = Mathf.Clamp(x + dx, 0, largura - 1), zz = Mathf.Clamp(z + dz, 0, altura - 1);
                    if (livre[zz * largura + xx] == 0) return false;
                }
        }
        return true;
    }

    private void SoltarSemaforosDaCidade()
    {
        if (consertos == null) return;
        Transform solto = null;
        foreach (ObjetosDoConserto o in consertos.GetComponentsInChildren<ObjetosDoConserto>(true))
            foreach (GameObject[] lista in new[] { o.aparecem, o.somem })
                foreach (GameObject g in lista)
                {
                    if (g == null || g.transform.parent == null || g.transform.parent.name != "Semaforos_Da_Cidade") continue;
                    if (solto == null) solto = new GameObject("Semaforos_Da_Campanha").transform;
                    g.transform.SetParent(solto, true);
                }
    }

    // ------------------------------------------------------------------ festa, piso, seta na borda, paredes

    public const string NomeDoCorre = "Corre, Correndo!";
    private bool CorreJogado => GameProgress.ObterNiveisConcluidos(NomeDoCorre) > 0;

    // Depois do final, a mãe avisa da festa (e do Corre, Correndo!) uma vez.
    private bool MaeTemAvisoDaFesta => Campanha.Acabou && Perfis.Ativo.viuFinal && !P.festaAvisada && !Perfis.Ativo.professor && festa != null;

    // Pisos sem colisor (o gramado da praça tem 27 cm, as calçadas ~24 cm): as setas ficam por cima deles.
    private void AcharPisos()
    {
        pisos.Clear();
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            Bounds b = r.bounds;
            if (b.max.y < 0.05f || b.max.y > 0.45f || b.size.y > 0.5f || b.size.x * b.size.z < 6f) continue;
            if (b.max.x < -290f || b.min.x > 120f || b.max.z < 110f || b.min.z > 250f) continue;
            if (r.transform.IsChildOf(transform) || r is ParticleSystemRenderer) continue;
            pisos.Add(b);
        }
    }

    private float AlturaDoPiso(Vector3 p)
    {
        float y = 0.03f;
        foreach (Bounds b in pisos)
            if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z && b.max.y > y) y = b.max.y;
        return y;
    }

    // As paredes do jogo mudaram (LimitesDoEixo): a grade da trilha só usa o que dá pra andar.
    public void LimitesMudaram()
    {
        if (livre == null || largura == 0 || livre.Length != largura * altura) return;
        if (livreOriginal == null || livreOriginal.Length != livre.Length) livreOriginal = (byte[])livre.Clone();
        LimitesDoEixo l = LimitesDoEixo.Instancia;
        // A grade foi assada no editor com tudo ligado ao mesmo tempo (semáforos de pé e caídos, bagunça e
        // conserto), o que fechava as faixas estreitas do Eixão. No jogo, a célula marcada como bloqueada é
        // conferida pela física de agora (só o que está ligado); os marcadores das áreas continuam bloqueados.
        Physics.SyncTransforms();
        var marcadores = new List<Vector3>();
        foreach (AreaTrigger at in FindObjectsByType<AreaTrigger>(FindObjectsInactive.Exclude)) marcadores.Add(at.transform.position);
        Collider[] achados = new Collider[8];
        int mascara = ~(1 << 2);
        for (int c = 0; c < livre.Length; c++)
        {
            if (l == null) { livre[c] = livreOriginal[c]; continue; }
            Vector3 q = Centro(c);
            bool ok = l.Andavel(q) && l.Andavel(q + new Vector3(.6f, 0f, 0f)) && l.Andavel(q + new Vector3(-.6f, 0f, 0f))
                && l.Andavel(q + new Vector3(0f, 0f, .6f)) && l.Andavel(q + new Vector3(0f, 0f, -.6f));
            if (ok && livreOriginal[c] == 0)
            {
                foreach (Vector3 m in marcadores)
                    if ((m.x - q.x) * (m.x - q.x) + (m.z - q.z) * (m.z - q.z) < 4.4f) { ok = false; break; }
                if (ok)
                {
                    int n = Physics.OverlapCapsuleNonAlloc(new Vector3(q.x, .8f, q.z), new Vector3(q.x, 1.7f, q.z), .4f, achados, mascara, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n && ok; i++)
                        if (jogador == null || !achados[i].transform.IsChildOf(jogador)) ok = false;
                }
            }
            livre[c] = (byte)(ok ? 1 : 0);
        }
        caminhoGuardado = null;
    }

    // Uma ponto livre no chão perto de "p" (pela grade da trilha), pro "Ir" e pro Mapa.
    public bool PontoLivreNaGrade(Vector3 p, out Vector3 livreAqui)
    {
        livreAqui = p;
        if (livre == null || largura == 0 || livre.Length != largura * altura) return false;
        if (p.x < origemDaGrade.x || p.z < origemDaGrade.y || p.x > origemDaGrade.x + largura * passoDaGrade || p.z > origemDaGrade.y + altura * passoDaGrade) return false;
        int c = Celula(p);
        // Prefere uma célula com folga em volta (não encostada em poste ou banco).
        int cx = c % largura, cz = c / largura;
        for (int r = 0; r <= 10; r++)
        {
            int melhor = -1; float d = float.MaxValue;
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 1 || z < 1 || x >= largura - 1 || z >= altura - 1) continue;
                    bool ok = true;
                    for (int ez = -1; ez <= 1 && ok; ez++)
                        for (int ex = -1; ex <= 1 && ok; ex++)
                            if (livre[(z + ez) * largura + x + ex] == 0) ok = false;
                    if (!ok) continue;
                    float dd = dx * dx + dz * dz;
                    if (dd < d) { d = dd; melhor = z * largura + x; }
                }
            if (melhor >= 0) { livreAqui = Centro(melhor); return true; }
        }
        return false;
    }

    private void MontarSetaNaBorda()
    {
        Canvas canvas = botaoConversar != null ? botaoConversar.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        Transform pai = canvas.rootCanvas.transform;
        Transform area = pai.Find("Area_16x9");
        var go = new GameObject("Seta_Na_Borda", typeof(RectTransform), typeof(Image));
        setaNaBorda = go.GetComponent<RectTransform>();
        setaNaBorda.SetParent(area != null ? area : pai, false);
        setaNaBorda.anchorMin = setaNaBorda.anchorMax = new Vector2(.5f, .5f);
        setaNaBorda.sizeDelta = new Vector2(96f, 96f);
        var img = go.GetComponent<Image>();
        img.sprite = Triangulo();
        img.color = new Color(1f, .82f, .15f, 1f);
        img.raycastTarget = false;
        var sombra = go.AddComponent<Outline>();
        sombra.effectColor = new Color(.16f, .18f, .2f, 1f);
        sombra.effectDistance = new Vector2(4f, -4f);
        go.SetActive(false);
    }

    private static Sprite Triangulo()
    {
        const int n = 128;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Ponta pra direita: (0,0)-(0,n)-(n, n/2).
                float meia = (1f - x / (float)n) * n / 2f;
                bool dentro = Mathf.Abs(y - n / 2f) <= meia - 2f && x > 6;
                px[y * n + x] = dentro ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
    }

    // Seta amarela na borda da tela apontando pra quem a criança tem de procurar, enquanto ele estiver fora da vista.
    private void AtualizarSetaNaBorda()
    {
        if (setaNaBorda == null) return;
        Camera cam = Camera.main;
        bool mostrar = temAlvo && cam != null && !Conversando && !MostrandoEtapa && !ocupado
            && (MapaDoHub.Instancia == null || !MapaDoHub.Instancia.Aberto);
        Vector3 v = Vector3.zero;
        if (mostrar)
        {
            v = cam.WorldToViewportPoint(alvoDaTrilha + Vector3.up * 1.4f);
            bool naTela = v.z > 0f && v.x > .04f && v.x < .96f && v.y > .06f && v.y < .94f;
            if (naTela) mostrar = false;
        }
        if (setaNaBorda.gameObject.activeSelf != mostrar) setaNaBorda.gameObject.SetActive(mostrar);
        if (!mostrar) return;
        Vector2 d = new Vector2(v.x - .5f, v.y - .5f);
        if (v.z < 0f) d = -d;
        if (d.sqrMagnitude < 1e-6f) d = Vector2.down;
        RectTransform pai = (RectTransform)setaNaBorda.parent;
        // Fica dentro de uma moldura que não cobre os botões: a coluna da direita (Álbum, moedas, Loja), o
        // objetivo no alto e o mapa e a dica embaixo.
        Vector2 dirTela = new Vector2(d.x * pai.rect.width, d.y * pai.rect.height).normalized;
        float limX = pai.rect.width / 2f - 300f;
        float limY = dirTela.y > 0f ? pai.rect.height / 2f - 330f : pai.rect.height / 2f - 190f;
        float k = Mathf.Min(Mathf.Abs(dirTela.x) > 1e-4f ? limX / Mathf.Abs(dirTela.x) : float.MaxValue,
            Mathf.Abs(dirTela.y) > 1e-4f ? limY / Mathf.Abs(dirTela.y) : float.MaxValue);
        float pulso = 1f + .12f * Mathf.Sin(Time.unscaledTime * 6f);
        setaNaBorda.anchoredPosition = dirTela * k;
        setaNaBorda.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(dirTela.y, dirTela.x) * Mathf.Rad2Deg);
        setaNaBorda.localScale = Vector3.one * pulso;
    }

    // Fila de prioridade mínima (heap binário) pro A*.
    private class FilaDePrioridade
    {
        private readonly List<int> itens = new List<int>();
        private readonly List<float> prioridades = new List<float>();
        public int Quantos => itens.Count;

        public void Por(int item, float prioridade)
        {
            itens.Add(item);
            prioridades.Add(prioridade);
            int i = itens.Count - 1;
            while (i > 0)
            {
                int pai = (i - 1) / 2;
                if (prioridades[pai] <= prioridades[i]) break;
                Trocar(i, pai);
                i = pai;
            }
        }

        public int Tirar()
        {
            int topo = itens[0];
            int ultimo = itens.Count - 1;
            Trocar(0, ultimo);
            itens.RemoveAt(ultimo);
            prioridades.RemoveAt(ultimo);
            int i = 0;
            while (true)
            {
                int e = 2 * i + 1, d = e + 1, m = i;
                if (e < itens.Count && prioridades[e] < prioridades[m]) m = e;
                if (d < itens.Count && prioridades[d] < prioridades[m]) m = d;
                if (m == i) break;
                Trocar(i, m);
                i = m;
            }
            return topo;
        }

        private void Trocar(int a, int b)
        {
            (itens[a], itens[b]) = (itens[b], itens[a]);
            (prioridades[a], prioridades[b]) = (prioridades[b], prioridades[a]);
        }
    }

    // ------------------------------------------------------------------ conversas

    private void ConversarComQuemEstaPerto()
    {
        NpcDaCampanha n = QuemEstaPerto();
        if (n != null) Conversar(n);
    }

    public void Conversar(NpcDaCampanha npc)
    {
        if (npc.quem == QuemFala.Mae) ConversarComAMae(npc);
        else ConversarComAjudante(npc);
    }

    private void ConversarComAMae(NpcDaCampanha mae)
    {
        if (MaeTemAvisoDaFesta)
        {
            Abrir(mae, D.falasDaFesta, D.textoVamos, () =>
            {
                P.festaAvisada = true;
                Campanha.Salvar();
                Atualizar();
            });
            return;
        }
        var lista = new List<string>();
        int dia = Campanha.DiaAtual;
        bool abre = false;
        if (P.diaFechado < dia - 1 && Campanha.Dia(dia - 1) != null) lista.AddRange(Campanha.Dia(dia - 1).falasDoFim);
        if (!Campanha.Acabou && P.diaAberto < dia && Campanha.Dia(dia) != null)
        {
            lista.AddRange(Campanha.Dia(dia).falasDaMae);
            abre = true;
        }
        if (Campanha.Acabou && P.diaFechado < dia - 1) lista.AddRange(D.falasDoFimDaCampanha);
        bool conversaNova = lista.Count > 0;
        if (!conversaNova)
        {
            MissaoDaCampanha s = Campanha.Sugerida;
            if (s != null)
            {
                foreach (string f in D.falasDaMaeComMissao) lista.Add(string.Format(f, D.NomeDe(s.npc), D.LugarDe(s.npc)));
            }
            else lista.AddRange(D.falasDoFimDaCampanha);
        }
        bool fechaAUltima = Campanha.Acabou && P.diaFechado < Campanha.TotalDeEtapas;
        Abrir(mae, lista.ToArray(), D.textoSeguir, () =>
        {
            if (conversaNova || abre) Campanha.AbrirDia();
            if (fechaAUltima && !Perfis.Ativo.viuFinal && !Perfis.Ativo.professor) { Historia.ComecarFinal(); return; }
            if (!P.tutorialFeito && P.passoDoTutorial <= 1) { P.passoDoTutorial = 2; Campanha.Salvar(); }
            Atualizar();
        });
    }

    private void ConversarComAjudante(NpcDaCampanha npc)
    {
        MissaoDaCampanha missao = Campanha.DisponivelDe(npc.quem);
        string motivo;
        if (!Campanha.AreaLiberada(npc.areaDoHub, out motivo) && missao == null)
        {
            Abrir(npc, new[] { motivo }, D.textoSeguir, Atualizar);
            return;
        }
        if (missao != null && (P.tutorialFeito || P.passoDoTutorial >= 2))
        {
            Abrir(npc, missao.falas, D.textoVamos, () =>
            {
                Campanha.Aceitar(missao);
                if (!P.tutorialFeito && P.passoDoTutorial == 2) { P.passoDoTutorial = 3; Campanha.Salvar(); }
                Atualizar();
            });
            return;
        }
        MissaoDaCampanha ativa = Campanha.Ativa;
        if (ativa != null && ativa.npc == npc.quem)
        {
            Abrir(npc, new[] { D.falaMissaoAceita }, D.textoSeguir, Atualizar);
            return;
        }
        MissaoDaCampanha feita = Campanha.UltimaFeitaDe(npc.quem);
        if (feita != null)
        {
            // Já ajudou: oferece jogar de novo (abre a seleção de níveis do jogo dele) ou "Agora não".
            Abrir(npc, new[] { D.falaJaAjudou }, D.textoJogarDeNovo, () => Campanha.AbrirSelecao(feita), Atualizar);
            return;
        }
        string fala = !P.tutorialFeito && P.passoDoTutorial < 2 ? D.falaAntesDaMae : D.falaSemMissaoHoje;
        Abrir(npc, new[] { fala }, D.textoSeguir, Atualizar);
    }

    private void Abrir(NpcDaCampanha npc, string[] lista, string textoDoUltimo, Action fim, Action recusar = null)
    {
        if (lista == null || lista.Length == 0) { fim?.Invoke(); return; }
        falando = npc;
        falas = lista;
        falaAtual = 0;
        aoTerminar = fim;
        aoRecusar = recusar;
        ultimoTextoDoSeguir = textoDoUltimo;
        painelDaConversa.SetActive(true);
        painelDaConversa.transform.SetAsLastSibling();
        botaoConversar.gameObject.SetActive(false);
        botaoPular.gameObject.SetActive(false);
        if (botaoIr != null) botaoIr.gameObject.SetActive(false);
        if (dicaDoOlhar != null) dicaDoOlhar.SetActive(false);
        if (movimento != null) movimento.enabled = false;
        npc.Acenar();
        Tocar(somDaConversa, 0.6f);
        MostrarFala();
        DesenharTrilhaVazia();
    }

    private string ultimoTextoDoSeguir;

    private void MostrarFala()
    {
        nomeDeQuemFala.text = D.NomeDe(falando.quem);
        textoDaFala.text = falas[falaAtual];
        textoDoSeguir.text = falaAtual == falas.Length - 1 ? ultimoTextoDoSeguir : D.textoSeguir;
        botaoOuvir.gameObject.SetActive(Narracao.Voz.Disponivel);
        // "Agora não" só no último balão de uma pergunta (ex.: jogar de novo); a fala fica mais estreita pra caber.
        bool pergunta = aoRecusar != null && falaAtual == falas.Length - 1;
        if (botaoAgoraNao != null) botaoAgoraNao.gameObject.SetActive(pergunta);
        RectTransform rt = textoDaFala.rectTransform;
        rt.sizeDelta = pergunta ? new Vector2(tamanhoDaFala.x - 330f, tamanhoDaFala.y) : tamanhoDaFala;
        rt.anchoredPosition = pergunta ? posicaoDaFala - new Vector2(165f, 0f) : posicaoDaFala;
    }

    // "Agora não": fecha a conversa sem fazer o que o último botão faria.
    public void Recusar()
    {
        if (!Conversando || aoRecusar == null) return;
        Narracao.Voz.Parar();
        painelDaConversa.SetActive(false);
        if (botaoAgoraNao != null) botaoAgoraNao.gameObject.SetActive(false);
        if (movimento != null) movimento.enabled = true;
        Action r = aoRecusar;
        aoRecusar = null;
        aoTerminar = null;
        r?.Invoke();
        if (!Conversando) Atualizar();
    }

    private void Ouvir()
    {
        if (Conversando) Narracao.Voz.Falar(textoDaFala.text);
    }

    private void Seguir()
    {
        if (!Conversando) return;
        Narracao.Voz.Parar();
        falaAtual++;
        if (falaAtual < falas.Length)
        {
            MostrarFala();
            return;
        }
        painelDaConversa.SetActive(false);
        if (botaoAgoraNao != null) botaoAgoraNao.gameObject.SetActive(false);
        if (movimento != null) movimento.enabled = true;
        Action fim = aoTerminar;
        aoTerminar = null;
        aoRecusar = null;
        fim?.Invoke();
        if (!Conversando) Atualizar();
    }

    private void DesenharTrilhaVazia()
    {
        foreach (Transform s in setas) s.gameObject.SetActive(false);
    }

    // "Ir": com um escurecer rápido, põe o jogador na frente de quem ele precisa encontrar (num lugar livre da grade).
    public void IrAteONpc()
    {
        if (Conversando || ocupado || (alvoDoIr == null && alvoDoIrLugar == null) || jogador == null) return;
        Transform quem = alvoDoIr != null ? alvoDoIr.transform : alvoDoIrLugar;
        Vector3 frente = alvoDoIr != null ? quem.position + alvoDoIr.olharPadrao.normalized * 2.2f
            : quem.position + quem.rotation * Vector3.back * 3.4f;
        if (livre != null && livre.Length == largura * altura && largura > 0)
        {
            int c = CelulaLivreMaisPerto(Celula(frente));
            if (c >= 0) frente = Centro(c);
        }
        frente = MapaDoHub.PontoLivre(jogador, frente);
        Vector3 olhar = quem.position - frente;
        olhar.y = 0f;
        Quaternion giro = olhar.sqrMagnitude > 0.01f ? Quaternion.LookRotation(olhar) : jogador.rotation;
        if (MapaDoHub.Instancia != null) MapaDoHub.Instancia.Levar(frente, giro);
        else { MapaDoHub.Teleportar(jogador, frente, giro); Atualizar(); }
    }

    private void PularTutorial()
    {
        // Durante o tutorial dos controles, "Pular" pula só os controles: a criança ainda vai falar com a mãe.
        if (TutorialDosControles.Atual != null)
        {
            TutorialDosControles.Atual.Terminar();
            return;
        }
        Campanha.PularTutorial();
        Atualizar();
    }

    // ------------------------------------------------------------------ áreas

    // Chamado pela AreaTrigger. Devolve true se a entrada normal (tela de seleção) pode seguir.
    public bool AoEntrarNaArea(AreaTrigger area, Transform quem)
    {
        NpcDaCampanha npc = NpcDaArea(area.name);
        if (npc == null || ocupado) return npc == null;
        MissaoDaCampanha ativa = Campanha.Ativa;
        if (ativa != null && ativa.areaDoHub == area.name)
        {
            Campanha.Jogar(ativa);
            return false;
        }
        if (Campanha.AreaLiberada(area.name, out string motivo)) return true;

        // Não liberada: volta um pouco e o ajudante explica.
        CharacterController cc = quem.GetComponent<CharacterController>();
        Vector3 fora = quem.position + (quem.position - area.transform.position).normalized * 2.5f;
        fora.y = quem.position.y;
        if (cc != null) cc.enabled = false;
        quem.position = fora;
        if (cc != null) cc.enabled = true;
        Abrir(npc, new[] { motivo }, D.textoSeguir, Atualizar);
        return false;
    }

    // ------------------------------------------------------------------ volta de uma missão

    private IEnumerator Voltar(MissaoDaCampanha m, bool comMoedas = true)
    {
        NpcDaCampanha npc = Npc(m.npc);
        if (npc != null && jogador != null)
        {
            // O jogador aparece na frente de quem deu a missão.
            Vector3 frente = npc.transform.position + npc.olharPadrao.normalized * 2.4f;
            CharacterController cc = jogador.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            jogador.SetPositionAndRotation(new Vector3(frente.x, jogador.position.y, frente.z), Quaternion.LookRotation(-npc.olharPadrao));
            if (cc != null) cc.enabled = true;
            foreach (CameraFollow c in FindObjectsByType<CameraFollow>())
            {
                if (c.target != jogador) continue;
                c.Giro = Quaternion.LookRotation(-npc.olharPadrao).eulerAngles.y;
                c.transform.position = c.PosicaoPara(jogador.position);
                c.transform.LookAt(jogador.position + Vector3.up * c.lookHeightOffset);
            }
        }
        if (!Campanha.Feita(m)) yield break; // não terminou: a missão continua aceita

        ocupado = true;
        Campanha.Concluir(m);
        yield return new WaitForSeconds(0.6f);
        yield return MostrarConserto(m);
        int ganhou = comMoedas ? Loja.Moedas - Campanha.MoedasAntesDaMissao : 0;
        if (ganhou > 0) StartCoroutine(MostrarMoedas(ganhou));
        ocupado = false;
        Atualizar();

        bool primeiraDoTutorial = !P.tutorialFeito && P.passoDoTutorial == 3;
        bool fim = false;
        Abrir(npc != null ? npc : Npc(QuemFala.Mae), new[] { m.agradecimento }, D.textoSeguir, () => fim = true);
        while (!fim) yield return null;
        if (primeiraDoTutorial)
        {
            fim = false;
            Abrir(Npc(QuemFala.Mae), D.falasDoAlbum, D.textoSeguir, () => fim = true);
            while (!fim) yield return null;
            P.passoDoTutorial = 4;
            Campanha.Salvar();
        }
        // Última missão da etapa: tela "Etapa X concluída!" e a mãe chama pra próxima.
        if (Campanha.EtapaParaComemorar > 0 && Campanha.PorAgradecer().Count == 0) yield return FimDeEtapa();
    }

    // Os lugares que uma missão conserta: Conserto_<id> e, se forem mais de um, Conserto_<id>__2, __3...
    private List<Transform> Grupos(MissaoDaCampanha m)
    {
        var lista = new List<Transform>();
        if (consertos == null) return lista;
        string nome = "Conserto_" + m.id;
        foreach (Transform t in consertos)
            if (t.name == nome || t.name.StartsWith(nome + "__")) lista.Add(t);
        return lista;
    }

    // Sem animação: deixa o lugar como a missão deixou (feita) ou como a enchente deixou (não feita).
    private void AplicarEstado(MissaoDaCampanha m, bool feito)
    {
        foreach (Transform g in Grupos(m))
        {
            Transform antes = g.Find("Antes"), depois = g.Find("Depois");
            if (antes != null) antes.gameObject.SetActive(!feito);
            if (depois != null) depois.gameObject.SetActive(feito);
            ObjetosDoConserto o = g.GetComponent<ObjetosDoConserto>();
            if (o != null) o.Aplicar(feito);
        }
    }

    private void AplicarConserto(MissaoDaCampanha m, bool animar)
    {
        if (!animar)
        {
            AplicarEstado(m, true);
            DepoisDoConserto(m);
            return;
        }
        foreach (Transform g in Grupos(m)) AnimarLugar(g);
        DepoisDoConserto(m);
    }

    private void AnimarLugar(Transform g)
    {
        Transform antes = g.Find("Antes"), depois = g.Find("Depois");
        ObjetosDoConserto o = g.GetComponent<ObjetosDoConserto>();
        var some = new List<Transform>();
        var aparece = new List<Transform>();
        if (antes != null) some.Add(antes);
        if (depois != null) aparece.Add(depois);
        if (o != null)
        {
            foreach (GameObject x in o.somem) if (x != null) some.Add(x.transform);
            foreach (GameObject x in o.aparecem) if (x != null) aparece.Add(x.transform);
        }
        StartCoroutine(AnimarConserto(some, aparece, g.position));
    }

    // Trânsito, paredes da calçada (faixas) e pistas fechadas mudam com alguns consertos.
    private void DepoisDoConserto(MissaoDaCampanha m)
    {
        AtualizarTransito();
        bool fechava = false;
        foreach (Transform g in Grupos(m))
        {
            ObjetosDoConserto o = g.GetComponent<ObjetosDoConserto>();
            if (o != null && o.fechaAPista) fechava = true;
        }
        if (fechava) FecharPistasComBagunca();
        if (LimitesDoEixo.Instancia != null) LimitesDoEixo.Instancia.Atualizar();
        // O que apareceu ou sumiu muda por onde a trilha passa.
        LimitesMudaram();
    }

    // O "Antes" de um conserto em cima da pista fecha as rotas do trânsito que passam por ele (até a missão).
    private void FecharPistasComBagunca()
    {
        var antes = new List<GameObject>();
        foreach (MissaoDaCampanha m in Campanha.Todas())
            foreach (Transform g in Grupos(m))
            {
                ObjetosDoConserto o = g.GetComponent<ObjetosDoConserto>();
                Transform a = g.Find("Antes");
                if (o != null && o.fechaAPista && a != null) antes.Add(a.gameObject);
            }
        foreach (TrafegoDaCidade t in FindObjectsByType<TrafegoDaCidade>())
        {
            var lista = new List<GameObject>();
            foreach (GameObject b in t.baguncas) if (b != null && !b.name.StartsWith("Antes")) lista.Add(b);
            lista.AddRange(antes);
            t.baguncas = lista.ToArray();
            if (t.Ligado) { t.Desligar(); t.AvaliarNoJogo(); }
        }
    }

    private IEnumerator AnimarConserto(List<Transform> some, List<Transform> aparece, Vector3 onde)
    {
        Tocar(somDoConserto, 1f);
        if (some.Count > 0)
        {
            Soltar(poeira, onde);
            var escalas = new List<Vector3>();
            foreach (Transform t in some) escalas.Add(t.localScale);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                for (int i = 0; i < some.Count; i++) some[i].localScale = escalas[i] * (1f - t / 0.45f);
                yield return null;
            }
            for (int i = 0; i < some.Count; i++) { some[i].gameObject.SetActive(false); some[i].localScale = escalas[i]; }
        }
        if (aparece.Count > 0)
        {
            var escalas = new List<Vector3>();
            foreach (Transform t in aparece) { escalas.Add(t.localScale); t.localScale = Vector3.zero; t.gameObject.SetActive(true); }
            Soltar(confete, onde + Vector3.up * 1.5f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                float pulo = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
                for (int i = 0; i < aparece.Count; i++) aparece[i].localScale = escalas[i] * Mathf.Min(1f, k * 1.3f) * pulo;
                yield return null;
            }
            for (int i = 0; i < aparece.Count; i++) aparece[i].localScale = escalas[i];
        }
    }

    private IEnumerator MostrarMoedas(int quantas)
    {
        textoDasMoedas.text = string.Format(D.textoMoedas, quantas);
        avisoDasMoedas.SetActive(true);
        avisoDasMoedas.transform.SetAsLastSibling();
        Tocar(somDasMoedas, 1f);
        Transform t = avisoDasMoedas.transform;
        for (float s = 0f; s < 0.3f; s += Time.deltaTime)
        {
            t.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.1f, s / 0.3f);
            yield return null;
        }
        t.localScale = Vector3.one;
        yield return new WaitForSeconds(2.6f);
        avisoDasMoedas.SetActive(false);
    }

    private void Soltar(ParticleSystem ps, Vector3 onde)
    {
        if (ps == null) return;
        ps.transform.position = onde;
        ps.Play();
    }

    private void Tocar(AudioClip clip, float volume)
    {
        if (som != null && clip != null) som.PlayOneShot(clip, volume);
    }

    private void LateUpdate()
    {
        // Seta do Álbum pulsando (tutorial).
        if (setaDoAlbum != null && setaDoAlbum.gameObject.activeSelf)
        {
            setaDoAlbum.localScale = Vector3.one * (1f + 0.15f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
        }
    }

    // ------------------------------------------------------------------ etapas (2026-12-03)

    // Barra "Etapa X de 5 • Cidade reconstruída: N%", embaixo do objetivo (sobe a cada missão feita).
    private void MontarProgresso()
    {
        var fundo = ui.Caixa("Progresso_Da_Cidade", barraDoObjetivo.transform, new Color(.09f, .27f, .31f, .93f), new Vector2(0, -86), new Vector2(640, 48));
        fundo.anchorMin = fundo.anchorMax = new Vector2(.5f, .5f);
        var trilho = ui.Caixa("Trilho", fundo, new Color(1f, 1f, 1f, .18f), Vector2.zero, new Vector2(628, 36));
        var cheio = ui.Caixa("Cheio", trilho, UiNaHora.Verde, Vector2.zero, Vector2.zero);
        cheio.anchorMin = new Vector2(0, 0);
        cheio.anchorMax = new Vector2(0, 1);
        cheio.pivot = new Vector2(0, .5f);
        cheio.offsetMin = Vector2.zero;
        cheio.offsetMax = Vector2.zero;
        preenchimentoDoProgresso = cheio;
        textoDoProgresso = ui.Escrever("Texto", fundo, "", 26, UiNaHora.Creme, new Vector2(0, 1), new Vector2(620, 44), TextAnchor.MiddleCenter, true);
        var sombra = textoDoProgresso.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0, 0, 0, .5f);
    }

    private void AtualizarProgresso()
    {
        if (textoDoProgresso == null) return;
        int pct = Campanha.Porcentagem;
        string cidade = string.Format(D.textoCidade, pct);
        textoDoProgresso.text = Campanha.Acabou ? cidade
            : string.Format(D.textoEtapa, Mathf.Min(Campanha.DiaAtual, Campanha.TotalDeEtapas), Campanha.TotalDeEtapas) + "  •  " + cidade;
        preenchimentoDoProgresso.anchorMax = new Vector2(Mathf.Clamp01(pct / 100f), 1f);
        preenchimentoDoProgresso.offsetMax = Vector2.zero;
    }

    // Botão "Agora não" ao lado do último botão da conversa (pergunta de jogar de novo).
    private void MontarAgoraNao()
    {
        var rtSeguir = (RectTransform)botaoSeguir.transform;
        botaoAgoraNao = ui.Botao("Botao_Agora_Nao", painelDaConversa.transform, D.textoAgoraNao, UiNaHora.Cinza,
            rtSeguir.anchoredPosition - new Vector2(rtSeguir.sizeDelta.x + 30f, 0f), rtSeguir.sizeDelta, 38);
        botaoAgoraNao.onClick.AddListener(Recusar);
        botaoAgoraNao.gameObject.SetActive(false);
        tamanhoDaFala = textoDaFala.rectTransform.sizeDelta;
        posicaoDaFala = textoDaFala.rectTransform.anchoredPosition;
    }

    private void AtualizarTransito()
    {
        TrafegoDaCidade.bloqueadoPelaCampanha = Campanha.TransitoParado;
        foreach (TrafegoDaCidade t in FindObjectsByType<TrafegoDaCidade>()) t.AvaliarNoJogo();
    }

    // O conserto da missão aparece: em cada lugar que fica longe, a câmera vai até lá e mostra; no fim, volta.
    private IEnumerator MostrarConserto(MissaoDaCampanha m)
    {
        List<Transform> grupos = Grupos(m);
        CameraFollow cf = null;
        foreach (CameraFollow c in FindObjectsByType<CameraFollow>()) if (c.target == jogador) cf = c;
        if (grupos.Count == 0 || cf == null || jogador == null)
        {
            AplicarConserto(m, true);
            yield return new WaitForSeconds(1.4f);
            yield break;
        }
        Transform cam = cf.transform;
        Vector3 posInicio = cam.position;
        Quaternion giroInicio = cam.rotation;
        bool voou = false;
        foreach (Transform g in grupos)
        {
            Bounds b = Tamanho(g);
            bool longe = Vector3.Distance(b.center, jogador.position) > 14f;
            if (!longe)
            {
                AnimarLugar(g);
                yield return new WaitForSeconds(1.2f);
                continue;
            }
            if (!voou)
            {
                voou = true;
                cf.enabled = false;
                if (movimento != null) movimento.enabled = false;
            }
            ObjetosDoConserto o = g.GetComponent<ObjetosDoConserto>();
            float dist = o != null && o.distanciaDaCamera > 0f ? o.distanciaDaCamera : Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 0.9f + 8f, 13f, 70f);
            Vector3 foco = b.center;
            foco.y = Mathf.Max(1.2f, b.center.y);
            Vector3 pose = PoseParaOlhar(foco, dist);
            Quaternion giroLa = Quaternion.LookRotation(foco - pose);
            Vector3 de = cam.position;
            Quaternion giroDe = cam.rotation;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.9f);
                cam.SetPositionAndRotation(Vector3.Lerp(de, pose, k), Quaternion.Slerp(giroDe, giroLa, k));
                yield return null;
            }
            cam.SetPositionAndRotation(pose, giroLa);
            AnimarLugar(g);
            yield return new WaitForSeconds(1.9f);
        }
        DepoisDoConserto(m);
        if (m.ligaOTransito && voou) yield return new WaitForSeconds(1.6f);
        if (!voou) yield break;
        Vector3 volta = cf.PosicaoPara(jogador.position);
        Quaternion giroVolta = Quaternion.LookRotation(jogador.position + Vector3.up * cf.lookHeightOffset - volta);
        Vector3 deVolta = cam.position;
        Quaternion giroDeVolta = cam.rotation;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.8f);
            cam.SetPositionAndRotation(Vector3.Lerp(deVolta, volta, k), Quaternion.Slerp(giroDeVolta, giroVolta, k));
            yield return null;
        }
        cam.SetPositionAndRotation(volta, giroVolta);
        cf.enabled = true;
        if (movimento != null) movimento.enabled = true;
    }

    // Caixa do que muda num lugar (Antes, Depois e os objetos da cena que a missão liga).
    private Bounds Tamanho(Transform g)
    {
        bool tem = false;
        Bounds b = new Bounds(g.position, Vector3.one);
        void Somar(Transform t)
        {
            if (t == null) return;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
            }
        }
        Somar(g.Find("Depois"));
        ObjetosDoConserto o = g.GetComponent<ObjetosDoConserto>();
        if (o != null) foreach (GameObject x in o.aparecem) if (x != null) Somar(x.transform);
        if (!tem) Somar(g.Find("Antes"));
        if (!tem && o != null) foreach (GameObject x in o.somem) if (x != null) Somar(x.transform);
        return b;
    }

    // Pose da câmera pra ver um ponto: 13 m de lado e 7 m de altura, primeiro do lado sul (o toldo da tenda fica
    // ao norte do Eixo); a primeira direção sem nada no caminho.
    private Vector3 PoseParaOlhar(Vector3 foco, float dist = 13f)
    {
        float[] angulos = { 0f, 30f, -30f, 60f, -60f, 180f, 150f, 210f, 90f, 270f };
        foreach (float a in angulos)
        {
            Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
            Vector3 p = foco + dir * dist + Vector3.up * (dist * 0.5f);
            // Até 3 m antes do foco: o próprio conserto (com colisor) não conta.
            if (!Physics.Linecast(p, foco + (p - foco).normalized * 3f, ~0, QueryTriggerInteraction.Ignore)) return p;
        }
        return foco + Vector3.forward * dist + Vector3.up * (dist * 0.5f);
    }

    // Fim de etapa: tela "Etapa X concluída!" (o que foi reconstruído, as palavras novas e o bônus); depois a mãe
    // fecha a etapa e abre a próxima. A última leva ao final.
    private IEnumerator FimDeEtapa()
    {
        int etapa = Campanha.EtapaParaComemorar;
        DiaDaCampanha dia = Campanha.Dia(etapa);
        if (etapa <= 0 || dia == null) yield break;
        ocupado = true;
        if (movimento != null) movimento.enabled = false;
        botaoConversar.gameObject.SetActive(false);
        if (botaoIr != null) botaoIr.gameObject.SetActive(false);
        List<string> palavras = Campanha.VerbetesNovosDaEtapa();
        Campanha.Comemorar(etapa);
        MontarTelaDaEtapa(etapa, dia, palavras);
        Tocar(somDoConserto, 1f);
        if (jogador != null) Soltar(confete, jogador.position + Vector3.up * 2.5f);
        bool continuar = false;
        botaoContinuarDaEtapa.onClick.AddListener(() => continuar = true);
        float aberta = Time.unscaledTime;
        while (!continuar)
        {
            if (Time.unscaledTime - aberta > 0.6f && (Teclado.Apertou(KeyCode.Return) || Teclado.Apertou(KeyCode.Space))) continuar = true;
            yield return null;
        }
        Destroy(telaDaEtapa);
        telaDaEtapa = null;
        ocupado = false;

        // Agora a criança volta até a mãe (objetivo e trilha); a conversa abre quando ela chega perto
        // (fecha esta etapa e abre a próxima; na última, leva ao final).
        if (movimento != null) movimento.enabled = true;
        Atualizar();
    }

    private void MontarTelaDaEtapa(int etapa, DiaDaCampanha dia, List<string> palavras)
    {
        Transform area = barraDoObjetivo.transform.parent;
        var fundo = ui.Fundo("Tela_Etapa_Concluida", area, .55f);
        telaDaEtapa = fundo.gameObject;
        fundo.SetAsLastSibling();
        var cartao = ui.Caixa("Cartao", fundo, new Color(UiNaHora.Creme.r, UiNaHora.Creme.g, UiNaHora.Creme.b, .98f), new Vector2(0, 10), new Vector2(1280, 800));
        var faixa = ui.Caixa("Faixa", cartao, UiNaHora.Mostarda, new Vector2(0, 340), new Vector2(1280, 120));
        ui.Escrever("Titulo", faixa, string.Format(D.tituloEtapaConcluida, etapa), 64, UiNaHora.Creme, new Vector2(0, 6), new Vector2(1200, 100), TextAnchor.MiddleCenter, true)
            .gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .35f);
        ui.Escrever("Subtitulo", cartao, dia.titulo, 38, UiNaHora.Petroleo, new Vector2(0, 238), new Vector2(1200, 56), TextAnchor.MiddleCenter, true);

        // Esquerda: o que foi reconstruído.
        ui.Escrever("Titulo_Reconstruido", cartao, D.textoReconstruido, 36, UiNaHora.PetroleoEscuro, new Vector2(-310, 170), new Vector2(600, 50), TextAnchor.MiddleLeft, true);
        var linhas = new System.Text.StringBuilder();
        foreach (MissaoDaCampanha m in dia.missoes)
            if (m != null) linhas.Append("• ").Append(string.IsNullOrEmpty(m.reconstruido) ? m.conserto : m.reconstruido).Append('\n');
        var lista = ui.Escrever("Lista_Reconstruido", cartao, linhas.ToString().TrimEnd(), 30, UiNaHora.Escuro, new Vector2(-310, -10), new Vector2(600, 300), TextAnchor.UpperLeft);
        lista.lineSpacing = 1.05f;

        // Direita: palavras novas (as figurinhas que entraram no Álbum nesta etapa).
        ui.Escrever("Titulo_Palavras", cartao, D.textoPalavrasNovas, 36, UiNaHora.PetroleoEscuro, new Vector2(330, 170), new Vector2(560, 50), TextAnchor.MiddleLeft, true);
        if (palavras.Count == 0)
            ui.Escrever("Sem_Palavras", cartao, D.textoSemPalavras, 30, UiNaHora.Escuro, new Vector2(330, 110), new Vector2(560, 60), TextAnchor.MiddleLeft);
        var banco = VerbeteDatabase.Instancia;
        int n = 0;
        foreach (string id in palavras)
        {
            if (n >= 12) break;
            Verbete v = banco != null ? banco.Buscar(id) : null;
            string palavra = v != null ? v.palavra : id;
            float x = 330 - 140 + (n % 2) * 290, y = 112 - (n / 2) * 58;
            var chip = ui.Caixa("Palavra_" + id, cartao, UiNaHora.Petroleo, new Vector2(x, y), new Vector2(276, 50));
            ui.Escrever("Texto", chip, palavra, 28, UiNaHora.Creme, Vector2.zero, new Vector2(262, 46), TextAnchor.MiddleCenter, true);
            n++;
        }
        if (palavras.Count > 12)
            ui.Escrever("Mais_Palavras", cartao, "+" + (palavras.Count - 12), 28, UiNaHora.Petroleo, new Vector2(330, 112 - 6 * 58), new Vector2(560, 46), TextAnchor.MiddleLeft, true);

        // Embaixo: o bônus e Continuar.
        var bonus = ui.Caixa("Bonus", cartao, UiNaHora.Mostarda, new Vector2(-250, -320), new Vector2(520, 90));
        ui.Escrever("Texto", bonus, string.Format(D.textoBonus, D.bonusDaEtapa), 38, UiNaHora.Creme, Vector2.zero, new Vector2(500, 80), TextAnchor.MiddleCenter, true);
        botaoContinuarDaEtapa = ui.Botao("Botao_Continuar_Etapa", cartao, D.textoContinuar, UiNaHora.Laranja, new Vector2(330, -320), new Vector2(380, 110), 44);
        StartCoroutine(AnimarEntrada(cartao));
    }

    private IEnumerator AnimarEntrada(RectTransform rt)
    {
        for (float t = 0f; t < 0.35f && rt != null; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.35f;
            rt.localScale = Vector3.one * (0.6f + 0.4f * k + Mathf.Sin(k * Mathf.PI) * 0.08f);
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }
}
