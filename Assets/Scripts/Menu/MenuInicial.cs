using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tela inicial: entrar num perfil salvo, criar um perfil ou jogar como visitante.
// Pensada pra crianças de 6 a 9 anos: sem e-mail nem senha. O perfil é nome + bichinho + um
// "segredo" de 3 figuras. A cena (Menu_Inicial) é montada pelo MenuConstrutor; os botões chamam
// os métodos públicos daqui.
public class MenuInicial : MonoBehaviour
{
    public string cenaDoJogo = "Hub";
    public IconesDePerfil icones;

    [Header("Telas")]
    public GameObject telaInicio;
    public GameObject telaLista;
    public GameObject telaNome;
    public GameObject telaAvatar;
    public GameObject telaCodigo;
    public GameObject telaVisitante;
    public GameObject telaCreditos;
    public GameObject telaMaisJogos;

    [Header("Entrar: lista de perfis")]
    public Transform conteudoDaLista;
    // Item inativo que serve de molde: precisa de um Button, uma Image filha "Avatar" e um Text filho "Nome".
    public GameObject modeloDeItem;
    public GameObject avisoListaVazia;

    [Header("Criar: nome")]
    public Text textoDoNome;
    public Button botaoNomePronto;
    public string dicaDoNome = "Escreva seu nome";

    [Header("Criar: bichinho")]
    public RectTransform[] botoesDeAvatar;
    public Button botaoAvatarPronto;

    [Header("Segredo de 3 figuras (criar e entrar)")]
    public Text tituloDoCodigo;
    public Image[] espacosDoCodigo;
    public Image avatarNoCodigo;
    public Text nomeNoCodigo;
    public Text mensagemDoCodigo;
    public Button botaoCodigoPronto;
    public string tituloAoCriar = "Escolha 3 figuras para ser o seu segredo";
    public string tituloAoEntrar = "Qual é o seu segredo?";
    public string mensagemAoCriar = "Guarde bem! Você vai usar para entrar.";
    public string mensagemDeErro = "Ops! Não é esse. Tente de novo!";

    [Header("Guardar e repetir o código (só ao criar)")]
    public GameObject telaGuardar;
    public Image[] figurasGuardadas;
    public string tituloAoRepetir = "Agora repita o seu código";
    public string mensagemRepeticaoErrada = "Ops, não foi igual. Tente de novo!";
    public string mensagemEscolherDeNovo = "Vamos escolher o código de novo!";
    public int errosAteEscolherDeNovo = 3;

    private enum Tela { Inicio, Lista, Nome, Avatar, Codigo, Guardar, Visitante, Creditos, MaisJogos }

    private Tela telaAtual;
    private bool criando;
    private string nome = "";
    private int avatar = -1;
    private Perfil perfilEscolhido;
    private readonly List<int> tentativa = new List<int>();
    private bool conferindo;
    // Ao criar: o código escolhido fica guardado aqui enquanto a criança o repete.
    private readonly List<int> codigoEscolhido = new List<int>();
    private bool repetindo;
    private int errosNaRepeticao;

    private void Start()
    {
        Mostrar(Tela.Inicio);
        ModoDoProfessor.Montar(this);
#if VERSAO_DE_TESTE
        MarcarVersaoDeTeste();
#endif
    }

#if VERSAO_DE_TESTE
    // Build de teste (itch.io, 2026-12-03): o símbolo VERSAO_DE_TESTE só entra no build feito pra isso
    // (extraScriptingDefines), então o projeto e os outros builds continuam mostrando só "v1.0".
    private void MarcarVersaoDeTeste()
    {
        foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include))
        {
            if (t.name != "Versao") continue;
            t.text = "v" + Application.version + " · Versão de teste";
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.alignment = TextAnchor.MiddleLeft;
            // mesma borda esquerda de antes (sem sair da tela), só mais largo
            var r = t.rectTransform;
            float esquerda = Mathf.Max(24f, r.anchoredPosition.x - r.pivot.x * r.sizeDelta.x);
            r.sizeDelta = new Vector2(440f, r.sizeDelta.y);
            r.anchoredPosition = new Vector2(esquerda + r.pivot.x * 440f, r.anchoredPosition.y);
        }
    }
#endif

    private void Update()
    {
        if (telaAtual != Tela.Nome)
        {
            return;
        }

        // Quem tem teclado de verdade pode digitar; quem não tem usa as letras da tela.
        foreach (char c in Teclado.TextoDigitado)
        {
            if (c == '\b')
            {
                ApagarLetra();
            }
            else if (c == '\n' || c == '\r')
            {
                NomePronto();
            }
            else if (char.IsLetterOrDigit(c) || c == ' ')
            {
                Letra(c.ToString());
            }
        }
    }

    // ---------------------------------------------------------------- tela inicial

    public void AbrirEntrar()
    {
        criando = false;
        PreencherLista();
        Mostrar(Tela.Lista);
    }

    public void AbrirCriar()
    {
        criando = true;
        nome = "";
        avatar = -1;
        AtualizarNome();
        AtualizarAvatares();
        Mostrar(Tela.Nome);
    }

    public void AbrirVisitante()
    {
        Mostrar(Tela.Visitante);
    }

    // Botão "Ver abertura": mostra a abertura e volta pro menu.
    public void VerAbertura()
    {
        Historia.VerAbertura();
    }

    public void AbrirCreditos()
    {
        Mostrar(Tela.Creditos);
    }

    // "Mais jogos" (2026-11-30): os dois extras saíram do Hub e abrem daqui. Sem perfil escolhido, joga como
    // Visitante; ao sair do jogo, volta pra este menu (VoltarAoHub.voltarProMenu).
    public void AbrirMaisJogos()
    {
        Mostrar(Tela.MaisJogos);
    }

    public void JogarTravessia()
    {
        AbrirExtra("Minigame_TravessiaSegura");
    }

    public void JogarCorre()
    {
        AbrirExtra("Minigame_CorreCorrendo");
    }

    private void AbrirExtra(string cena)
    {
        if (Perfis.Ativo == null)
        {
            Perfis.EntrarComoVisitante();
        }
        VoltarAoHub.voltarProMenu = true;
        MinigameBase.EsquecerNivelEscolhido();
        UnityEngine.SceneManagement.SceneManager.LoadScene(cena);
    }

    public void JogarComoVisitante()
    {
        Perfis.EntrarComoVisitante();
        Historia.EntrarNoJogo();
    }

    public void Voltar()
    {
        switch (telaAtual)
        {
            case Tela.Avatar: Mostrar(Tela.Nome); break;
            case Tela.Codigo:
                if (criando && repetindo) { repetindo = false; Mostrar(Tela.Guardar); }
                else Mostrar(criando ? Tela.Avatar : Tela.Lista);
                break;
            case Tela.Guardar: AbrirCodigo(); break;
            default: Mostrar(Tela.Inicio); break;
        }
    }

    // ---------------------------------------------------------------- entrar

    private void PreencherLista()
    {
        for (int i = conteudoDaLista.childCount - 1; i >= 0; i--)
        {
            GameObject filho = conteudoDaLista.GetChild(i).gameObject;
            if (filho != modeloDeItem)
            {
                Destroy(filho);
            }
        }

        List<Perfil> perfis = Perfis.Listar();
        perfis.RemoveAll(p => p.professor); // o perfil do Professor só entra pelo botão "Professor"
        avisoListaVazia.SetActive(perfis.Count == 0);
        foreach (Perfil p in perfis)
        {
            GameObject item = Instantiate(modeloDeItem, conteudoDaLista);
            item.name = "Perfil_" + p.nome;
            item.transform.Find("Avatar").GetComponent<Image>().sprite = icones.Avatar(p.avatar);
            item.transform.Find("Nome").GetComponent<Text>().text = p.nome;
            Perfil escolhido = p;
            item.GetComponent<Button>().onClick.AddListener(() => EscolherPerfil(escolhido));
            item.SetActive(true);
        }
    }

    private void EscolherPerfil(Perfil perfil)
    {
        perfilEscolhido = perfil;
        AbrirCodigo();
    }

    // ---------------------------------------------------------------- criar: nome

    public void Letra(string letra)
    {
        if (nome.Length >= Perfis.TamanhoMaximoDoNome)
        {
            return;
        }

        // Primeira letra maiúscula, o resto minúsculo: "Ana", não "ANA" nem "ana".
        bool inicioDePalavra = nome.Length == 0 || nome[nome.Length - 1] == ' ';
        if (letra == " " && inicioDePalavra)
        {
            return;
        }
        nome += inicioDePalavra ? letra.ToUpper() : letra.ToLower();
        AtualizarNome();
    }

    public void ApagarLetra()
    {
        if (nome.Length > 0)
        {
            nome = nome.Substring(0, nome.Length - 1);
            AtualizarNome();
        }
    }

    public void NomePronto()
    {
        if (Perfis.LimparNome(nome).Length > 0)
        {
            Mostrar(Tela.Avatar);
        }
    }

    private void AtualizarNome()
    {
        bool vazio = nome.Length == 0;
        textoDoNome.text = vazio ? dicaDoNome : nome;
        textoDoNome.color = new Color(textoDoNome.color.r, textoDoNome.color.g, textoDoNome.color.b, vazio ? 0.45f : 1f);
        botaoNomePronto.interactable = Perfis.LimparNome(nome).Length > 0;
    }

    // ---------------------------------------------------------------- criar: bichinho

    public void EscolherAvatar(int indice)
    {
        avatar = indice;
        AtualizarAvatares();
    }

    public void AvatarPronto()
    {
        if (avatar >= 0)
        {
            AbrirCodigo();
        }
    }

    private void AtualizarAvatares()
    {
        for (int i = 0; i < botoesDeAvatar.Length; i++)
        {
            botoesDeAvatar[i].localScale = Vector3.one * (i == avatar ? 1.18f : 1f);
        }
        botaoAvatarPronto.interactable = avatar >= 0;
    }

    // ---------------------------------------------------------------- segredo de 3 figuras

    private void AbrirCodigo()
    {
        tentativa.Clear();
        conferindo = false;
        repetindo = false;
        codigoEscolhido.Clear();
        tituloDoCodigo.text = criando ? tituloAoCriar : tituloAoEntrar;
        avatarNoCodigo.sprite = icones.Avatar(criando ? avatar : perfilEscolhido.avatar);
        nomeNoCodigo.text = criando ? Perfis.LimparNome(nome) : perfilEscolhido.nome;
        AtualizarCodigo("");
        Mostrar(Tela.Codigo);
    }

    public void EscolherFigura(int indice)
    {
        if (conferindo || tentativa.Count >= Perfis.TamanhoDoCodigo)
        {
            return;
        }

        tentativa.Add(indice);
        bool completo = tentativa.Count == Perfis.TamanhoDoCodigo;
        AtualizarCodigo(criando && !repetindo && completo ? mensagemAoCriar : "");
        if (completo && (!criando || repetindo))
        {
            StartCoroutine(ConferirCodigo());
        }
    }

    public void ApagarFigura()
    {
        if (conferindo || tentativa.Count == 0)
        {
            return;
        }

        tentativa.RemoveAt(tentativa.Count - 1);
        AtualizarCodigo("");
    }

    // Só ao criar: a criança escolheu as 3 figuras. Antes de criar o perfil ela vê o código grande
    // ("Guarde o seu código!") e depois tem de repeti-lo.
    public void CodigoPronto()
    {
        if (!criando || repetindo || tentativa.Count != Perfis.TamanhoDoCodigo)
        {
            return;
        }

        codigoEscolhido.Clear();
        codigoEscolhido.AddRange(tentativa);
        if (telaGuardar == null)
        {
            CriarPerfil();
            return;
        }
        for (int i = 0; i < figurasGuardadas.Length; i++)
        {
            figurasGuardadas[i].sprite = icones.Figura(codigoEscolhido[i]);
        }
        Mostrar(Tela.Guardar);
    }

    // "Já guardei!": volta à tela das figuras, agora pra repetir o código.
    public void ComecarARepetir()
    {
        if (!criando || codigoEscolhido.Count != Perfis.TamanhoDoCodigo)
        {
            return;
        }

        repetindo = true;
        errosNaRepeticao = 0;
        conferindo = false;
        tentativa.Clear();
        tituloDoCodigo.text = tituloAoRepetir;
        AtualizarCodigo("");
        Mostrar(Tela.Codigo);
    }

    private void CriarPerfil()
    {
        Perfis.Entrar(Perfis.Criar(nome, avatar, codigoEscolhido.ToArray()));
        Historia.EntrarNoJogo();
    }

    private bool RepeticaoConfere()
    {
        if (tentativa.Count != codigoEscolhido.Count)
        {
            return false;
        }
        for (int i = 0; i < tentativa.Count; i++)
        {
            if (tentativa[i] != codigoEscolhido[i])
            {
                return false;
            }
        }
        return true;
    }

    private IEnumerator ConferirCodigo()
    {
        conferindo = true;
        yield return new WaitForSeconds(0.35f);
        if (repetindo)
        {
            if (RepeticaoConfere())
            {
                CriarPerfil();
                yield break;
            }

            errosNaRepeticao++;
            bool escolherDeNovo = errosNaRepeticao >= errosAteEscolherDeNovo;
            string recado = escolherDeNovo ? mensagemEscolherDeNovo : mensagemRepeticaoErrada;
            AtualizarCodigo(recado);
            yield return new WaitForSeconds(escolherDeNovo ? 1.8f : 1.1f);
            tentativa.Clear();
            if (escolherDeNovo)
            {
                // Depois de 3 erros: volta a escolher o código, do zero.
                repetindo = false;
                codigoEscolhido.Clear();
                tituloDoCodigo.text = tituloAoCriar;
                AtualizarCodigo("");
            }
            else
            {
                AtualizarCodigo(recado);
            }
            conferindo = false;
            yield break;
        }

        if (Perfis.CodigoConfere(perfilEscolhido, tentativa))
        {
            Perfis.Entrar(perfilEscolhido);
            Historia.EntrarNoJogo();
            yield break;
        }

        // Errou: sem bronca, só limpa e deixa tentar quantas vezes quiser.
        AtualizarCodigo(mensagemDeErro);
        yield return new WaitForSeconds(1.1f);
        tentativa.Clear();
        AtualizarCodigo(mensagemDeErro);
        conferindo = false;
    }

    private void AtualizarCodigo(string mensagem)
    {
        for (int i = 0; i < espacosDoCodigo.Length; i++)
        {
            bool preenchido = i < tentativa.Count;
            espacosDoCodigo[i].sprite = preenchido ? icones.Figura(tentativa[i]) : null;
            espacosDoCodigo[i].enabled = preenchido;
        }
        mensagemDoCodigo.text = mensagem;
        botaoCodigoPronto.gameObject.SetActive(criando && !repetindo);
        botaoCodigoPronto.interactable = tentativa.Count == Perfis.TamanhoDoCodigo;
    }

    // ---------------------------------------------------------------- telas

    private void Mostrar(Tela tela)
    {
        telaAtual = tela;
        telaInicio.SetActive(tela == Tela.Inicio);
        telaLista.SetActive(tela == Tela.Lista);
        telaNome.SetActive(tela == Tela.Nome);
        telaAvatar.SetActive(tela == Tela.Avatar);
        telaCodigo.SetActive(tela == Tela.Codigo);
        if (telaGuardar != null)
        {
            telaGuardar.SetActive(tela == Tela.Guardar);
        }
        telaVisitante.SetActive(tela == Tela.Visitante);
        if (telaCreditos != null)
        {
            telaCreditos.SetActive(tela == Tela.Creditos);
        }
        if (telaMaisJogos != null)
        {
            telaMaisJogos.SetActive(tela == Tela.MaisJogos);
        }
    }
}
