using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tutorial dos controles (2026-12-03, pedido da usuária): logo depois da abertura, antes de falar com a mãe.
// Ensina, um de cada vez, com o desenho do que apertar e um "Muito bem!" quando a criança faz:
//   1. andar com as setas (↑ ↓ pra frente e pra trás, ← → pros lados; W A S D também valem);
//   2. olhar em volta (segurar o mouse no cenário e arrastar; Q e E também giram);
//   3. aproximar com a rodinha (não aparece em celular/tablet);
//   4. o que é cada botão: objetivo no alto, Mapa, Álbum, moedas e Loja, conversar com as pessoas.
// Depois segue o tutorial de sempre (andar até a mãe). Aparece uma vez por perfil (controlesFeitos).
// "Pular tutorial" durante os controles pula só os controles (a criança ainda fala com a mãe).
// A interface é criada aqui, na hora (a cena do Hub é editada à mão e não é reconstruída).
public class TutorialDosControles : MonoBehaviour
{
    public static bool Rodando { get; private set; }
    public static TutorialDosControles Atual { get; private set; }

    // Textos (não vêm do glossário; revisar com a coordenação).
    public const string TituloAndar = "Vamos aprender a andar!";
    public const string TextoAndar = "Use as setas do teclado: ↑ pra frente, ↓ pra trás, ← e → pros lados. Experimente todas!";
    public const string TituloOlhar = "Agora, olhe em volta!";
    public const string TextoOlhar = "Segure o botão do mouse num lugar vazio do cenário e arraste pro lado. As teclas Q e E também giram.";
    public const string TextoOlharToque = "Encoste o dedo num lugar vazio do cenário e arraste pro lado.";
    public const string TituloZoom = "Chegue perto ou longe!";
    public const string TextoZoom = "Gire a rodinha do mouse pra frente e pra trás.";
    public const string TituloBotoes = "Os botões do jogo";
    public const string TituloObjetivo = "O que fazer agora", TituloMapa = "O Mapa", TituloAlbum = "O Álbum",
        TituloLoja = "Moedas e Loja", TituloConversar = "Conversar", TituloPular = "Pular tutorial";
    public const string TextoObjetivo = "Aqui em cima aparece o que fazer agora. Se ficar perdido, olhe aqui e siga as setas amarelas no chão.";
    public const string TextoMapa = "Este é o Mapa. Ele mostra a cidade e leva você até os lugares. A tecla M também abre o Mapa.";
    public const string TextoAlbum = "Este é o Álbum. Cada palavra nova que você aprender vira uma figurinha aqui.";
    public const string TextoLoja = "Aqui ficam as suas moedas. Você ganha moedas com estrelas novas e compra roupas e chapéus na Loja.";
    public const string TextoConversar = "Quando chegar perto de alguém, toque na pessoa ou aperte E pra conversar.";
    public const string TextoPular = "Já sabe tudo isso? Este botão pula o tutorial.";
    public static readonly string[] Parabens = { "Muito bem! Agora é só explorar a cidade!", "Parabéns! Agora dá pra olhar a cidade toda!", "Isso aí! Agora dá pra ver de perto e de longe!" };
    public const string TextoFim = "Pronto! Agora vá falar com a sua mãe. Siga as setas amarelas no chão!";
    public const string TextoEntendi = "Entendi!";
    public const string TextoVamos = "Vamos!";

    [Tooltip("Graus girados pra passar o passo de olhar em volta.")]
    public float grausParaOlhar = 120f;
    [Tooltip("Segundos segurando cada direção pra ela contar.")]
    public float tempoPorDirecao = 0.35f;

    private CampanhaNoHub c;
    private CameraFollow cam;
    private Transform area;          // Area_16x9 do UI_Hub
    private Font fonteTexto, fonteTitulo;
    private Sprite arredondado, seta;

    // interface
    private RectTransform cartao;
    private Text titulo, texto;
    private Button botaoOuvir, botaoEntendi;
    private Text textoEntendi;
    private RectTransform desenho;   // área do desenho, à direita do cartão
    private Image barra, barraCheia;
    private readonly List<GameObject> moldura = new List<GameObject>();
    private RectTransform setaGrande;
    private bool apertouEntendi;
    private int passo = -1;          // pro piloto: 0 andar, 1 olhar, 2 zoom, 3 botões, 4 fim

    public int Passo => passo;
    public string TextoAtual => texto != null ? texto.text : "";
    public string TituloAtual => titulo != null ? titulo.text : "";
    public int Molduras => moldura.Count;
    public bool MostrandoEntendi => botaoEntendi != null && botaoEntendi.gameObject.activeSelf;

    public static bool Precisa(ProgressoDaCampanha p) => !p.tutorialFeito && !p.controlesFeitos && p.passoDoTutorial == 0;

    public static void Comecar(CampanhaNoHub campanha)
    {
        if (Atual != null) return;
        var t = campanha.gameObject.AddComponent<TutorialDosControles>();
        t.c = campanha;
        Atual = t;
        Rodando = true;
    }

    private void Start()
    {
        cam = FindAnyObjectByType<CameraFollow>();
        area = c.barraDoObjetivo.transform.parent;
        fonteTexto = c.textoDoObjetivo.font;
        fonteTitulo = c.botaoPular.GetComponentInChildren<Text>().font;
        arredondado = c.barraDoObjetivo.GetComponent<Image>().sprite;
        seta = c.setaDoAlbum.GetComponent<Image>().sprite;
        Montar();
        c.Atualizar();
        StartCoroutine(Roteiro());
    }

    private void OnDestroy()
    {
        if (Atual == this) { Atual = null; Rodando = false; }
        if (cartao != null) Destroy(cartao.gameObject);
        foreach (var m in moldura) if (m != null) Destroy(m);
        if (setaGrande != null) Destroy(setaGrande.gameObject);
    }

    private void Update()
    {
        // "Pular tutorial" (ou outra coisa) encerrou o tutorial: some sem fazer nada.
        if (Campanha.P.tutorialFeito) { Encerrar(false); return; }
        if (botaoEntendi.gameObject.activeSelf && Time.timeScale > 0f &&
            (Teclado.Apertou(KeyCode.Return) || Teclado.Apertou(KeyCode.Space) || Teclado.Apertou(KeyCode.KeypadEnter)))
            apertouEntendi = true;
        if (botaoOuvir != null) botaoOuvir.gameObject.SetActive(Narracao.Voz.Disponivel);
        AnimarMoldura();
    }

    private void Encerrar(bool feito)
    {
        Narracao.Voz.Parar();
        if (feito)
        {
            Campanha.P.controlesFeitos = true;
            Campanha.Salvar();
        }
        Rodando = false;
        Atual = null;
        Destroy(this);
        if (c != null) c.Atualizar();
    }

    // ------------------------------------------------------------------ roteiro

    private IEnumerator Roteiro()
    {
        bool toque = Application.isMobilePlatform;
        // Etapa guardada no perfil: quem saiu do Hub no meio (ex.: tocou no Álbum, que é outra tela) volta dali.
        // 0 andar, 1 olhar, 2 rodinha, 3..8 os botões, 9 o fim.
        int etapa = Campanha.P.etapaDosControles;

        // 1. andar
        if (etapa <= 0)
        {
        passo = 0;
        Mostrar(TituloAndar, TextoAndar, emCima: true);
        var teclas = DesenharTeclas();
        float[] segurou = new float[4];
        Vector3 ultimo = c.jogador.position;
        float andou = 0f;
        while (true)
        {
            bool[] agora = {
                Teclado.Segurando(KeyCode.UpArrow) || Teclado.Segurando(KeyCode.W),
                Teclado.Segurando(KeyCode.DownArrow) || Teclado.Segurando(KeyCode.S),
                Teclado.Segurando(KeyCode.LeftArrow) || Teclado.Segurando(KeyCode.A),
                Teclado.Segurando(KeyCode.RightArrow) || Teclado.Segurando(KeyCode.D) };
            int feitas = 0;
            for (int i = 0; i < 4; i++)
            {
                if (agora[i] && Time.timeScale > 0f) segurou[i] += Time.deltaTime;
                bool ok = segurou[i] >= tempoPorDirecao;
                if (ok) feitas++;
                teclas[i].color = ok ? new Color(.35f, .72f, .42f) : agora[i] ? new Color(.94f, .80f, .43f) : new Color(.96f, .95f, .92f);
            }
            Vector3 p = c.jogador.position;
            andou += Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(ultimo.x, 0, ultimo.z));
            ultimo = p;
            Progresso(feitas / 4f);
            if (feitas == 4 && andou > 2f) break;
            yield return null;
        }
        yield return Comemorar(Parabens[0]);
        Guardar(1);
        }

        // 2. olhar em volta
        if (etapa <= 1)
        {
        passo = 1;
        Mostrar(TituloOlhar, toque ? TextoOlharToque : TextoOlhar, emCima: true);
        var mouse = DesenharMouse(toque);
        float girou = 0f, giroAntes = cam != null ? cam.Giro : 0f;
        while (girou < grausParaOlhar)
        {
            if (cam != null)
            {
                girou += Mathf.Abs(Mathf.DeltaAngle(giroAntes, cam.Giro));
                giroAntes = cam.Giro;
            }
            // o desenho do mouse vai e volta, como quem arrasta
            mouse.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 2.4f) * 70f, mouse.anchoredPosition.y);
            Progresso(girou / grausParaOlhar);
            yield return null;
        }
        yield return Comemorar(Parabens[1]);
        Guardar(2);
        }

        // 3. zoom (só com mouse)
        if (!toque && etapa <= 2)
        {
            passo = 2;
            Mostrar(TituloZoom, TextoZoom, emCima: true);
            var rodinha = DesenharRodinha();
            float mexeu = 0f, antes = cam != null ? cam.DistanciaDoZoom : 0f;
            while (mexeu < 2f)
            {
                if (cam != null) { mexeu += Mathf.Abs(cam.DistanciaDoZoom - antes); antes = cam.DistanciaDoZoom; }
                rodinha.anchoredPosition = new Vector2(rodinha.anchoredPosition.x, 12f + Mathf.Sin(Time.unscaledTime * 5f) * 8f);
                Progresso(mexeu / 2f);
                yield return null;
            }
            yield return Comemorar(Parabens[2]);
        }
        Guardar(3);

        // 4. botões
        passo = 3;
        if (etapa <= 3)
        {
            c.textoDoObjetivo.text = Campanha.Dados.objetivoAndarAteAMae;
            c.barraDoObjetivo.SetActive(true);
            yield return Explicar(TituloObjetivo, c.barraDoObjetivo.transform as RectTransform, TextoObjetivo);
            c.barraDoObjetivo.SetActive(false);
            Guardar(4);
        }
        if (etapa <= 4) { yield return Explicar(TituloMapa, Achar("Botao_Mapa"), TextoMapa); Guardar(5); }
        if (etapa <= 5) { yield return Explicar(TituloAlbum, Achar("Botao_Album"), TextoAlbum); Guardar(6); }
        if (etapa <= 6) { yield return Explicar(TituloLoja, Achar("Contador_De_Moedas"), TextoLoja, Achar("Botao_Loja")); Guardar(7); }
        if (etapa <= 7) { yield return Explicar(TituloConversar, null, TextoConversar); Guardar(8); }
        if (etapa <= 8) { yield return Explicar(TituloPular, c.botaoPular.transform as RectTransform, TextoPular); Guardar(9); }

        // fim: segue o tutorial de sempre (andar até a mãe)
        passo = 4;
        Mostrar("Tudo pronto!", TextoFim, emCima: false);
        yield return EsperarEntendi(TextoVamos);
        Encerrar(true);
    }

    private void Guardar(int etapa)
    {
        if (Campanha.P.etapaDosControles >= etapa) return;
        Campanha.P.etapaDosControles = etapa;
        Campanha.Salvar();
    }

    // Pro piloto: em que etapa o perfil está.
    public static int EtapaGuardada => Campanha.P.etapaDosControles;

    private IEnumerator Comemorar(string frase)
    {
        Narracao.Voz.Parar();
        LimparDesenho();
        Progresso(-1f);
        // Parabéns com a fonte e a cor do texto normal (a usuária não gostou do verde nem da fonte de título).
        titulo.text = "";
        texto.text = frase;  // mesma fonte, tamanho e cor das instruções
        if (c.som != null && c.somDoConserto != null) c.som.PlayOneShot(c.somDoConserto);
        float t0 = Time.unscaledTime;
        while (Time.unscaledTime - t0 < 1.8f)
        {
            float k = Time.unscaledTime - t0;
            cartao.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Mathf.Min(k, 0.6f) / 0.6f * Mathf.PI));
            yield return null;
        }
        cartao.localScale = Vector3.one;
    }

    private IEnumerator Explicar(string tit, RectTransform alvo, string frase, RectTransform alvo2 = null)
    {
        Mostrar(tit, frase, emCima: false);
        Destacar(alvo, alvo2);
        yield return EsperarEntendi(TextoEntendi);
        Destacar(null, null);
    }

    private IEnumerator EsperarEntendi(string rotulo)
    {
        apertouEntendi = false;
        textoEntendi.text = rotulo;
        botaoEntendi.gameObject.SetActive(true);
        yield return null; // a tecla que fechou o passo anterior não vale aqui
        apertouEntendi = false;
        while (!apertouEntendi) yield return null;
        botaoEntendi.gameObject.SetActive(false);
        Narracao.Voz.Parar();
    }

    // Pro piloto de cliques: termina os controles de uma vez (eles têm piloto próprio, PilotoDaCamera).
    public void Terminar() { Encerrar(true); }

    // Pro piloto e pra o botão "Entendi!".
    public void Entendi() { apertouEntendi = true; }

    private void Ouvir()
    {
        string f = string.IsNullOrEmpty(texto.text) ? titulo.text : titulo.text + ". " + texto.text;
        Narracao.Voz.Falar(f);
    }

    private RectTransform Achar(string nome)
    {
        foreach (var t in area.GetComponentsInChildren<RectTransform>(true))
            if (t.name == nome) return t;
        return null;
    }

    // ------------------------------------------------------------------ interface

    private static readonly Color Petroleo = new Color(.12f, .44f, .48f), Creme = new Color(.96f, .95f, .92f),
        Escuro = new Color(.09f, .20f, .23f), Mostarda = new Color(.94f, .80f, .43f), Verde = new Color(.35f, .72f, .42f);

    private RectTransform Caixa(string nome, Transform pai, Color cor, Vector2 pos, Vector2 tam, Sprite sprite = null)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pai, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        var img = go.GetComponent<Image>();
        img.sprite = sprite != null ? sprite : arredondado;
        img.type = sprite == null && arredondado != null && arredondado.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.color = cor;
        return rt;
    }

    private Text Escrever(string nome, Transform pai, string s, Font f, int tam, Color cor, Vector2 pos, Vector2 caixa, TextAnchor al = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pai, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = caixa;
        var t = go.GetComponent<Text>();
        t.font = f; t.fontSize = tam; t.color = cor; t.alignment = al; t.text = s;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(14, tam - 12); t.resizeTextMaxSize = tam;
        return t;
    }

    private Button Botao(string nome, Transform pai, string rotulo, Color cor, Vector2 pos, Vector2 tam, out Text t)
    {
        var rt = Caixa(nome, pai, cor, pos, tam);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = rt.GetComponent<Image>();
        t = Escrever("Texto", rt, rotulo, fonteTitulo, 36, Creme, Vector2.zero, tam - new Vector2(16, 8));
        return b;
    }

    private void Montar()
    {
        cartao = Caixa("Tutorial_Dos_Controles", area, new Color(Creme.r, Creme.g, Creme.b, .97f), Vector2.zero, new Vector2(1180, 330));
        cartao.anchorMin = cartao.anchorMax = new Vector2(.5f, 1f);
        // faixa colorida em cima
        var faixa = Caixa("Faixa", cartao, Petroleo, new Vector2(0, 0), new Vector2(1180, 16));
        faixa.anchorMin = faixa.anchorMax = new Vector2(.5f, 1f);
        faixa.anchoredPosition = new Vector2(0, -8);
        faixa.GetComponent<Image>().raycastTarget = false;
        titulo = Escrever("Titulo", cartao, "", fonteTitulo, 46, Petroleo, new Vector2(-190, 82), new Vector2(760, 64), TextAnchor.MiddleLeft);
        texto = Escrever("Texto", cartao, "", fonteTexto, 32, Escuro, new Vector2(-190, -12), new Vector2(760, 130), TextAnchor.UpperLeft);
        desenho = new GameObject("Desenho", typeof(RectTransform)).GetComponent<RectTransform>();
        desenho.SetParent(cartao, false);
        desenho.anchoredPosition = new Vector2(400, 20);
        desenho.sizeDelta = new Vector2(330, 260);
        barra = Caixa("Barra", cartao, new Color(0, 0, 0, .12f), new Vector2(-190, -52), new Vector2(760, 22)).GetComponent<Image>();
        barraCheia = Caixa("Cheia", barra.transform, Verde, Vector2.zero, new Vector2(760, 22)).GetComponent<Image>();
        var rtCheia = (RectTransform)barraCheia.transform;
        rtCheia.anchorMin = rtCheia.anchorMax = rtCheia.pivot = new Vector2(0f, .5f);
        rtCheia.anchoredPosition = Vector2.zero;
        botaoOuvir = Botao("Botao_Ouvir", cartao, Campanha.Dados.textoOuvir, Petroleo, new Vector2(-470, -150), new Vector2(200, 80), out _);
        botaoOuvir.onClick.AddListener(Ouvir);
        botaoEntendi = Botao("Botao_Entendi", cartao, TextoEntendi, Verde, new Vector2(400, -150), new Vector2(300, 96), out textoEntendi);
        botaoEntendi.onClick.AddListener(Entendi);
        botaoEntendi.gameObject.SetActive(false);
        // "Pular tutorial" por cima de tudo
        c.botaoPular.transform.SetAsLastSibling();
    }

    private void Mostrar(string t, string s, bool emCima)
    {
        Narracao.Voz.Parar();
        LimparDesenho();
        titulo.text = t;
        titulo.color = Petroleo;
        texto.text = s;
        bool comDesenho = emCima;
        // Com desenho: texto à esquerda e desenho à direita. Sem: texto no meio, botão embaixo.
        ((RectTransform)titulo.transform).anchoredPosition = comDesenho ? new Vector2(-190, 100) : new Vector2(0, 100);
        ((RectTransform)texto.transform).anchoredPosition = comDesenho ? new Vector2(-190, 10) : new Vector2(0, 14);
        ((RectTransform)texto.transform).sizeDelta = comDesenho ? new Vector2(760, 110) : new Vector2(1060, 110);
        titulo.alignment = comDesenho ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        texto.alignment = comDesenho ? TextAnchor.UpperLeft : TextAnchor.UpperCenter;
        ((RectTransform)botaoEntendi.transform).anchoredPosition = new Vector2(0, -105);
        ((RectTransform)botaoOuvir.transform).anchoredPosition = new Vector2(-470, -110);
        cartao.sizeDelta = new Vector2(1180, 330);
        // em cima (passos com o cenário) ou no meio (botões, que ficam nas bordas)
        cartao.anchorMin = cartao.anchorMax = comDesenho ? new Vector2(.5f, 1f) : new Vector2(.5f, .5f);
        cartao.anchoredPosition = comDesenho ? new Vector2(0, -190) : new Vector2(0, 40);
        Progresso(comDesenho ? 0f : -1f);
    }

    private void Progresso(float f)
    {
        barra.gameObject.SetActive(f >= 0f);
        ((RectTransform)barraCheia.transform).sizeDelta = new Vector2(760 * Mathf.Clamp01(f), 22);
    }

    private void LimparDesenho()
    {
        foreach (Transform f in desenho) Destroy(f.gameObject);
    }

    // Setas do teclado: [↑] em cima, [←] [↓] [→] embaixo. Devolve as 4 (frente, trás, esquerda, direita).
    private Image[] DesenharTeclas()
    {
        Image Tecla(string nome, string simbolo, Vector2 pos)
        {
            var t = Caixa("Tecla_" + nome, desenho, Creme, pos, new Vector2(96, 96));
            var sombra = Caixa("Borda", t, Escuro, new Vector2(0, -5), new Vector2(96, 96));
            sombra.SetAsFirstSibling();
            sombra.GetComponent<Image>().raycastTarget = false;
            var frente = Caixa("Frente", t, Creme, Vector2.zero, new Vector2(88, 88));
            frente.GetComponent<Image>().raycastTarget = false;
            Escrever("Seta", t, simbolo, fonteTexto, 60, Escuro, new Vector2(0, 4), new Vector2(90, 80));
            t.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            return frente.GetComponent<Image>();
        }
        var cima = Tecla("Cima", "↑", new Vector2(0, 58));
        var baixo = Tecla("Baixo", "↓", new Vector2(0, -50));
        var esq = Tecla("Esquerda", "←", new Vector2(-108, -50));
        var dir = Tecla("Direita", "→", new Vector2(108, -50));
        return new[] { cima, baixo, esq, dir };
    }

    // Mouse com o botão esquerdo aceso e as setas ← → (ou um dedo, no toque).
    private RectTransform DesenharMouse(bool toque)
    {
        var grupo = new GameObject("Mouse", typeof(RectTransform)).GetComponent<RectTransform>();
        grupo.SetParent(desenho, false);
        grupo.anchoredPosition = new Vector2(0, 10);
        if (toque)
        {
            Caixa("Dedo", grupo, Mostarda, Vector2.zero, new Vector2(70, 120));
        }
        else
        {
            Caixa("Corpo", grupo, Escuro, new Vector2(0, -10), new Vector2(110, 160));
            Caixa("Botao_Esquerdo", grupo, Mostarda, new Vector2(-26, 42), new Vector2(48, 56));
            Caixa("Botao_Direito", grupo, Creme, new Vector2(26, 42), new Vector2(48, 56));
        }
        foreach (var img in grupo.GetComponentsInChildren<Image>()) img.raycastTarget = false;
        Escrever("Setas", desenho, "←      →", fonteTexto, 60, Petroleo, new Vector2(0, -110), new Vector2(320, 70));
        return grupo;
    }

    private RectTransform DesenharRodinha()
    {
        var corpo = Caixa("Corpo", desenho, Escuro, new Vector2(0, -10), new Vector2(110, 160));
        corpo.GetComponent<Image>().raycastTarget = false;
        var roda = Caixa("Rodinha", desenho, Mostarda, new Vector2(0, 12), new Vector2(24, 50));
        roda.GetComponent<Image>().raycastTarget = false;
        Escrever("Setas", desenho, "↑\n↓", fonteTexto, 44, Petroleo, new Vector2(110, 0), new Vector2(60, 120));
        return roda;
    }

    // Moldura amarela piscando em volta de um (ou dois) botões, com uma seta grande apontando.
    private void Destacar(RectTransform a, RectTransform b)
    {
        foreach (var m in moldura) if (m != null) Destroy(m);
        moldura.Clear();
        if (setaGrande != null) { Destroy(setaGrande.gameObject); setaGrande = null; }
        if (a == null) return;
        Rect r = Retangulo(a);
        if (b != null) { Rect r2 = Retangulo(b); r = Rect.MinMaxRect(Mathf.Min(r.xMin, r2.xMin), Mathf.Min(r.yMin, r2.yMin), Mathf.Max(r.xMax, r2.xMax), Mathf.Max(r.yMax, r2.yMax)); }
        r.xMin -= 16; r.yMin -= 16; r.xMax += 16; r.yMax += 16;
        float g = 16f;
        void Lado(Vector2 centro, Vector2 tam)
        {
            var l = Caixa("Moldura", area, Mostarda, centro, tam, null);
            l.anchorMin = l.anchorMax = new Vector2(.5f, .5f);
            l.anchoredPosition = centro;
            l.GetComponent<Image>().raycastTarget = false;
            moldura.Add(l.gameObject);
        }
        Lado(new Vector2(r.center.x, r.yMax), new Vector2(r.width + g, g));
        Lado(new Vector2(r.center.x, r.yMin), new Vector2(r.width + g, g));
        Lado(new Vector2(r.xMin, r.center.y), new Vector2(g, r.height + g));
        Lado(new Vector2(r.xMax, r.center.y), new Vector2(g, r.height + g));
        // seta do lado de dentro da tela, apontando pro botão
        Vector2 paraDentro = -r.center.normalized;
        setaGrande = Caixa("Seta_Do_Tutorial", area, Mostarda, Vector2.zero, new Vector2(150, 150), seta);
        setaGrande.anchorMin = setaGrande.anchorMax = new Vector2(.5f, .5f);
        setaGrande.GetComponent<Image>().raycastTarget = false;
        Vector2 borda = new Vector2(Mathf.Abs(paraDentro.x) * (r.width / 2 + 90), Mathf.Abs(paraDentro.y) * (r.height / 2 + 90));
        setaGrande.anchoredPosition = r.center + new Vector2(Mathf.Sign(paraDentro.x) * borda.x, Mathf.Sign(paraDentro.y) * borda.y);
        // o sprite da seta aponta pra esquerda
        float ang = Mathf.Atan2(-paraDentro.y, -paraDentro.x) * Mathf.Rad2Deg;
        setaGrande.localRotation = Quaternion.Euler(0, 0, ang + 180f);
        foreach (var m in moldura) m.transform.SetAsLastSibling();
        setaGrande.SetAsLastSibling();
        c.botaoPular.transform.SetAsLastSibling();
    }

    private Vector2 baseDaSeta;
    private void AnimarMoldura()
    {
        float k = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        foreach (var m in moldura) if (m != null) m.GetComponent<Image>().color = new Color(Mostarda.r, Mostarda.g, Mostarda.b, k);
        if (setaGrande != null) setaGrande.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
    }

    // Retângulo do alvo nas coordenadas da Area_16x9 (centro na origem).
    private Rect Retangulo(RectTransform alvo)
    {
        var cantos = new Vector3[4];
        alvo.GetWorldCorners(cantos);
        Vector2 min = area.InverseTransformPoint(cantos[0]);
        Vector2 max = area.InverseTransformPoint(cantos[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
