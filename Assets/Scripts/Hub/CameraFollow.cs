using UnityEngine;
using UnityEngine.EventSystems;

// Câmera do Hub: segue o jogador por trás e gira em volta dele.
// O mouse NUNCA fica preso (2026-12-03: no navegador o pointer lock não soltava e a criança não conseguia
// clicar em Seguir, Álbum, Loja). Jeitos de girar:
//   - segurar o botão esquerdo (ou o direito) num ponto vazio do cenário e arrastar; só vira arrasto depois de
//     "limiarDoArrasto" pixels, abaixo disso é um clique normal (NPC, chão). Começou em cima da interface: não gira;
//   - arrastar um dedo no cenário (o toque chega como mouse);
//   - Q e E (as setas andam, não giram: pedido da usuária em 2026-12-03);
//   - rodinha do mouse: zoom, entre "distanciaMinimaDoZoom" e "distanciaMaximaDoZoom".
// Andando, sem a criança mexer na câmera há "esperaParaVoltar" segundos, a câmera volta suave pra trás dele.
// O Giro escolhe pra onde "pra frente" aponta (ver PlayerMovement).
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [Tooltip("Onde a câmera fica em relação ao jogador quando o jogo começa (olhando pra +Z).")]
    public Vector3 offset = new Vector3(0f, 4f, -6f);
    public float lookHeightOffset = 1.5f;
    public float followSpeed = 10f;

    [Header("Girar")]
    public bool olharComOMouse = true;
    [Tooltip("Graus de giro por arrastar a altura inteira da tela.")]
    public float grausPorTela = 200f;
    [Tooltip("Pixels que o mouse/dedo precisa andar segurando pra virar arrasto (abaixo disso é clique).")]
    public float limiarDoArrasto = 8f;
    [Tooltip("Graus por segundo com Q/E.")]
    public float giroPorTecla = 100f;
    [Tooltip("Menor e maior inclinação, em graus (0 = na altura do jogador, 90 = de cima).")]
    public Vector2 limitesDaInclinacao = new Vector2(-8f, 65f);

    [Header("Voltar pra trás do jogador")]
    public bool voltarParaTras = true;
    [Tooltip("Segundos andando sem mexer na câmera até ela começar a voltar.")]
    public float esperaParaVoltar = 1.5f;
    [Tooltip("Tempo (s) que a volta leva, mais ou menos.")]
    public float suavidadeDaVolta = 0.6f;

    [Header("Zoom (rodinha)")]
    [Tooltip("Mais perto e mais longe que a câmera chega do ponto que olha, em metros.")]
    public float distanciaMinimaDoZoom = 4f;
    public float distanciaMaximaDoZoom = 16f;
    public float metrosPorClique = 1.2f;

    [Header("Não ficar atrás de prédio")]
    [Tooltip("Se um prédio (ou outra coisa com colisor) fica entre o jogador e a câmera, ela sobe e, se precisar, chega mais perto.")]
    public bool desviarDasCoisas = true;
    public float raioDaColisao = 0.3f;
    public float distanciaMinima = 1.6f;

    // Pra onde o jogador está olhando, em graus em volta de Y (0 = +Z, como era a câmera fixa).
    public float Giro { get; set; }
    // Quanto a câmera olha de cima, em graus.
    public float Inclinacao { get; set; }
    // O mouse não fica mais preso (mantido pra quem ainda pergunta).
    public static bool MousePreso { get { return false; } }
    // Arrastando a câmera agora?
    public static bool Arrastando { get; private set; }

    // Clique no cenário: botão (ou dedo) solto sem ter virado arrasto, começado fora da interface.
    // Vale só no quadro em que soltou (CampanhaNoHub usa pra tocar no NPC).
    private static int frameDoClique = -1;
    private static Vector3 posicaoDoClique;
    public static bool ClicouNoCenario(out Vector3 posicao)
    {
        posicao = posicaoDoClique;
        return frameDoClique >= 0 && Time.frameCount - frameDoClique <= 1;
    }

    private float distancia;
    private float ultimaMexida = -99f;
    private float velocidadeDaVolta, velocidadeDaInclinacao, inclinacaoPadrao;

    // arrasto em andamento
    private int botao = -1;             // 0 esquerdo (ou dedo), 1 direito
    private Vector3 inicioDoArrasto, ultimaPosicao;

    private void Awake()
    {
        // A distância e a inclinação iniciais saem do "offset", medido a partir do ponto que a câmera olha.
        Vector3 braco = offset - Vector3.up * lookHeightOffset;
        distancia = braco.magnitude;
        Inclinacao = Mathf.Asin(Mathf.Clamp(braco.y / Mathf.Max(distancia, 0.01f), -1f, 1f)) * Mathf.Rad2Deg;
        inclinacaoPadrao = Inclinacao;
        SoltarOMouse();
    }

    private void OnDisable()
    {
        Arrastando = false;
        botao = -1;
        SoltarOMouse();
    }

    // Garante o cursor visível e livre (não prende mais; continua aqui pra quem chamava).
    public static void SoltarOMouse()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static bool Segurando(int b) => b == 0 ? Toque.Segurando : !Toque.Simulando && Input.GetMouseButton(1);
    private static bool Apertou(int b) => b == 0 ? Toque.Apertou : !Toque.Simulando && Input.GetMouseButtonDown(1);

    // Interface embaixo do ponteiro (mouse ou dedo).
    private static bool SobreAInterface()
    {
        if (Toque.SobreAInterface()) return true;
        EventSystem es = EventSystem.current;
        if (es == null || Toque.Simulando) return false;
        for (int i = 0; i < Input.touchCount; i++)
            if (es.IsPointerOverGameObject(Input.GetTouch(i).fingerId)) return true;
        return false;
    }

    private void Update()
    {
        bool parado = !olharComOMouse || Time.timeScale <= 0f || CartaoVerbete.EstaAberto;
        if (parado)
        {
            Arrastando = false;
            botao = -1;
            return;
        }

        Arrastar();
        Teclas();
        Zoom();
        VoltarParaTras();
    }

    private void Arrastar()
    {
        // Dois dedos: não é giro.
        if (!Toque.Simulando && Input.touchCount >= 2)
        {
            Arrastando = false;
            botao = -1;
            return;
        }
        if (botao < 0)
        {
            for (int b = 0; b < 2; b++)
            {
                if (!Apertou(b)) continue;
                Vector3 p = Toque.Posicao;
                bool naTela = p.x >= 0f && p.x <= Screen.width && p.y >= 0f && p.y <= Screen.height;
                if (!naTela || SobreAInterface()) continue;
                botao = b;
                inicioDoArrasto = ultimaPosicao = p;
                Arrastando = false;
                break;
            }
            return;
        }

        Vector3 agora = Toque.Posicao;
        if (!Segurando(botao))
        {
            if (!Arrastando && botao == 0)
            {
                frameDoClique = Time.frameCount;
                posicaoDoClique = inicioDoArrasto;
            }
            Arrastando = false;
            botao = -1;
            return;
        }
        if (!Arrastando && (agora - inicioDoArrasto).magnitude > limiarDoArrasto)
        {
            Arrastando = true;
            ultimaPosicao = agora;
        }
        if (Arrastando)
        {
            Vector3 delta = agora - ultimaPosicao;
            ultimaPosicao = agora;
            float porPixel = grausPorTela / Mathf.Max(1f, Screen.height);
            Girar(delta.x * porPixel, -delta.y * porPixel * 0.6f);
            ultimaMexida = Time.time;
        }
    }

    private CampanhaNoHub campanha;
    private bool campanhaProcurada;

    private void Teclas()
    {
        if (!campanhaProcurada) { campanha = FindAnyObjectByType<CampanhaNoHub>(); campanhaProcurada = true; }
        // E também é "Conversar"/"Seguir": perto de alguém ou numa conversa, E não gira.
        bool eLivre = campanha == null || !(campanha.Conversando || (campanha.botaoConversar != null && campanha.botaoConversar.gameObject.activeInHierarchy));
        // As setas andam (PlayerMovement); só Q e E giram.
        float lado = (eLivre && Teclado.Segurando(KeyCode.E) ? 1f : 0f) - (Teclado.Segurando(KeyCode.Q) ? 1f : 0f);
        if (Mathf.Abs(lado) > 0f)
        {
            Girar(lado * giroPorTecla * Time.deltaTime, 0f);
            ultimaMexida = Time.time;
        }
    }

    private void Zoom()
    {
        if (Toque.Simulando) return;
        float rodinha = Input.mouseScrollDelta.y;
        if (Mathf.Abs(rodinha) < 0.01f || SobreAInterface()) return;
        Aproximar(Mathf.Sign(rodinha));
    }

    // Zoom: cliques > 0 aproxima, < 0 afasta, sempre entre os limites.
    public void Aproximar(float cliques)
    {
        distancia = Mathf.Clamp(distancia - cliques * metrosPorClique, distanciaMinimaDoZoom, distanciaMaximaDoZoom);
    }

    public float DistanciaDoZoom => distancia;

    // Andando pra frente (ou na diagonal) sem a criança mexer na câmera: a câmera volta pra trás do personagem.
    // Andando de lado puro ou pra trás não volta, senão ela daria voltas sem parar (o "pra frente" muda com ela).
    private Vector3 posicaoAnterior;
    private void VoltarParaTras()
    {
        if (target == null) return;
        Vector3 passo = target.position - posicaoAnterior;
        posicaoAnterior = target.position;
        passo.y = 0f;
        float vel = passo.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        if (!voltarParaTras || Arrastando || vel < 0.8f || vel > 40f || Time.time - ultimaMexida < esperaParaVoltar)
        {
            velocidadeDaVolta = velocidadeDaInclinacao = 0f;
            return;
        }
        // a inclinação também volta à de começo
        Inclinacao = Mathf.SmoothDamp(Inclinacao, inclinacaoPadrao, ref velocidadeDaInclinacao, suavidadeDaVolta);
        float rumo = Mathf.Atan2(passo.x, passo.z) * Mathf.Rad2Deg;
        if (Mathf.Abs(Mathf.DeltaAngle(Giro, rumo)) > 60f) return;
        Giro = Mathf.Repeat(Mathf.SmoothDampAngle(Giro, rumo, ref velocidadeDaVolta, suavidadeDaVolta), 360f);
    }

    private void Girar(float giro, float inclinacao)
    {
        Giro = Mathf.Repeat(Giro + giro, 360f);
        Inclinacao = Mathf.Clamp(Inclinacao + inclinacao, limitesDaInclinacao.x, limitesDaInclinacao.y);
    }

    // Onde a câmera fica pra um jogador nessa posição, com o giro e a inclinação atuais.
    public Vector3 PosicaoPara(Vector3 posicaoDoJogador)
    {
        Vector3 foco = posicaoDoJogador + Vector3.up * lookHeightOffset;
        Vector3 posicao = foco - Quaternion.Euler(Inclinacao, Giro, 0f) * Vector3.forward * distancia;
        // Nunca abaixo do chão.
        posicao.y = Mathf.Max(posicao.y, 0.4f);
        return posicao;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 foco = target.position + Vector3.up * lookHeightOffset;
        Vector3 desejada = PosicaoPara(target.position);
        Vector3 livre = desviarDasCoisas ? Desviar(foco, desejada) : desejada;
        // Chegando mais perto (prédio no caminho) vai rápido, pra não mostrar o prédio por dentro; voltando, devagar.
        bool aproximando = (livre - foco).sqrMagnitude < (transform.position - foco).sqrMagnitude - 0.01f;
        float rapidez = aproximando && inclinacaoExtra > 0.5f ? followSpeed * 2f : followSpeed;
        transform.position = Vector3.Lerp(transform.position, livre, Mathf.Min(1f, rapidez * Time.deltaTime));
        transform.LookAt(foco);
    }

    // Prédio no caminho: primeiro a câmera sobe (olha mais de cima, por cima dele); só se nem assim der,
    // ela chega mais perto. A subida é suave e some quando o caminho fica livre.
    // Paredes invisíveis ficam na camada "Ignore Raycast" e não contam.
    private float inclinacaoExtra;

    private Vector3 Desviar(Vector3 foco, Vector3 desejada)
    {
        float precisa = 0f;
        bool achou = false;
        for (float extra = 0f; extra <= 60f; extra += 10f)
        {
            float inclinacao = Mathf.Min(Inclinacao + extra, 80f);
            if (Distancia(foco, Posicao(foco, inclinacao), out _) < 0f) { precisa = inclinacao - Inclinacao; achou = true; break; }
            precisa = inclinacao - Inclinacao;
        }
        // Teto em cima (plataforma da Rodoviária, laje): subir não adianta; a câmera desce e olha por baixo dele
        // (2026-12-03: a câmera ficava colada no jogador embaixo da Rodoviária).
        if (!achou)
            for (float extra = -10f; Inclinacao + extra >= 2f; extra -= 8f)
                if (Distancia(foco, Posicao(foco, Inclinacao + extra), out _) < 0f) { precisa = extra; break; }
        inclinacaoExtra = Mathf.MoveTowards(inclinacaoExtra, precisa, 90f * Time.deltaTime);
        Vector3 posicao = Posicao(foco, Inclinacao + inclinacaoExtra);
        float bate = Distancia(foco, posicao, out Vector3 d);
        if (bate < 0f) return posicao;
        return foco + d * Mathf.Max(distanciaMinima, bate - 0.1f);
    }

    private Vector3 Posicao(Vector3 foco, float inclinacao)
    {
        Vector3 p = foco - Quaternion.Euler(Mathf.Min(inclinacao, 80f), Giro, 0f) * Vector3.forward * distancia;
        p.y = Mathf.Max(p.y, 0.4f);
        return p;
    }

    // Distância do foco até a primeira coisa no caminho da câmera (-1 se o caminho está livre).
    private float Distancia(Vector3 foco, Vector3 posicao, out Vector3 d)
    {
        d = posicao - foco;
        float dist = d.magnitude;
        if (dist < 0.01f) return -1f;
        d /= dist;
        float menor = -1f;
        foreach (RaycastHit h in Physics.SphereCastAll(foco, raioDaColisao, d, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.distance <= 0f || h.collider is CharacterController || h.collider.transform.IsChildOf(target)) continue;
            if (menor < 0f || h.distance < menor) menor = h.distance;
        }
        return menor;
    }
}
