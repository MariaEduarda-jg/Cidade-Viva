using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Modo livre do professor (2026-12-03): botão discreto "Professor" no canto da tela inicial do menu, que pede um
// código numérico e entra no perfil "Professor" com todas as etapas da campanha feitas e todos os níveis abertos,
// sem tutorial nem abertura. O perfil não aparece na lista das crianças. A interface é criada na hora (a cena do
// menu não muda). O código fica no CLAUDE.md, pra a equipe repassar aos professores.
public class ModoDoProfessor : MonoBehaviour
{
    public const string Codigo = "7315";
    public const string NomeDoPerfil = "Professor";

    private MenuInicial menu;
    private UiNaHora ui;
    private Button botao;
    private GameObject painel;
    private Text visor, recado;
    private string digitado = "";

    public static Button BotaoNaTela { get; private set; }
    public static ModoDoProfessor Atual { get; private set; }

    public static void Montar(MenuInicial menu)
    {
        if (menu == null || menu.telaInicio == null) return;
        var m = menu.gameObject.AddComponent<ModoDoProfessor>();
        m.menu = menu;
    }

    private void Start()
    {
        Atual = this;
        Text qualquer = menu.telaInicio.GetComponentInChildren<Text>(true);
        Font fonte = qualquer != null ? qualquer.font : null;
        Sprite sprite = null;
        foreach (Image img in menu.telaInicio.GetComponentsInChildren<Image>(true))
            if (img.sprite != null && img.type == Image.Type.Sliced) { sprite = img.sprite; break; }
        Font titulo = fonte;
        foreach (Button b in menu.telaInicio.GetComponentsInChildren<Button>(true))
        {
            Text t = b.GetComponentInChildren<Text>(true);
            if (t != null) { titulo = t.font; break; }
        }
        ui = new UiNaHora(fonte, titulo, sprite);

        // Discreto: pequeno, cinza, no canto de baixo à direita.
        botao = ui.Botao("Botao_Professor", menu.telaInicio.transform, "Professor", new Color(.62f, .66f, .7f, .85f), Vector2.zero, new Vector2(190, 64), 26);
        var rt = (RectTransform)botao.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1, 0);
        rt.anchoredPosition = new Vector2(-120, 52);
        botao.onClick.AddListener(Abrir);
        BotaoNaTela = botao;
    }

    private void OnDestroy()
    {
        if (Atual == this) Atual = null;
    }

    public void Abrir()
    {
        if (painel != null) return;
        digitado = "";
        Transform raiz = menu.telaInicio.transform.parent;
        var fundo = ui.Fundo("Painel_Do_Professor", raiz, .6f);
        painel = fundo.gameObject;
        fundo.SetAsLastSibling();
        var cartao = ui.Caixa("Cartao", fundo, UiNaHora.Creme, Vector2.zero, new Vector2(620, 820));
        ui.Escrever("Titulo", cartao, "Modo do professor", 46, UiNaHora.Petroleo, new Vector2(0, 345), new Vector2(560, 70), TextAnchor.MiddleCenter, true);
        ui.Escrever("Explica", cartao, "Digite o código pra abrir tudo.", 28, UiNaHora.Escuro, new Vector2(0, 285), new Vector2(560, 44));
        var caixaDoVisor = ui.Caixa("Visor", cartao, UiNaHora.PetroleoEscuro, new Vector2(0, 215), new Vector2(360, 84));
        visor = ui.Escrever("Texto", caixaDoVisor, "", 50, UiNaHora.Creme, Vector2.zero, new Vector2(340, 76), TextAnchor.MiddleCenter, true);
        recado = ui.Escrever("Recado", cartao, "", 26, new Color(.75f, .25f, .2f), new Vector2(0, 152), new Vector2(560, 40));
        string[] teclas = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "←", "0", "OK" };
        for (int i = 0; i < teclas.Length; i++)
        {
            string tecla = teclas[i];
            Color cor = tecla == "OK" ? UiNaHora.Verde : tecla == "←" ? UiNaHora.Cinza : UiNaHora.Petroleo;
            var b = ui.Botao("Tecla_Professor_" + (tecla == "←" ? "Apagar" : tecla), cartao, tecla, cor,
                new Vector2(-150 + (i % 3) * 150, 70 - (i / 3) * 105), new Vector2(130, 92), 42);
            b.onClick.AddListener(() => Apertar(tecla));
        }
        var voltar = ui.Botao("Botao_Voltar_Professor", cartao, "Voltar", UiNaHora.Laranja, new Vector2(0, -350), new Vector2(260, 80), 34);
        voltar.onClick.AddListener(Fechar);
        AtualizarVisor();
    }

    public void Fechar()
    {
        if (painel != null) Destroy(painel);
        painel = null;
    }

    public void Apertar(string tecla)
    {
        recado.text = "";
        if (tecla == "←") { if (digitado.Length > 0) digitado = digitado.Substring(0, digitado.Length - 1); }
        else if (tecla == "OK") { Conferir(); return; }
        else if (digitado.Length < 6) digitado += tecla;
        AtualizarVisor();
    }

    private void Update()
    {
        if (painel == null) return;
        foreach (char c in Teclado.TextoDigitado)
        {
            if (char.IsDigit(c)) Apertar(c.ToString());
            else if (c == '\b') Apertar("←");
            else if (c == '\n' || c == '\r') Apertar("OK");
        }
        if (Teclado.Apertou(KeyCode.Escape)) Fechar();
    }

    private void AtualizarVisor()
    {
        visor.text = digitado.Length == 0 ? "_ _ _ _" : new string('•', digitado.Length);
    }

    private void Conferir()
    {
        if (digitado != Codigo)
        {
            digitado = "";
            AtualizarVisor();
            recado.text = "Código errado. Tente de novo.";
            return;
        }
        Entrar();
    }

    // Cria (na primeira vez) ou abre o perfil do Professor, com tudo feito e liberado, e vai direto pro Hub.
    public static void Entrar()
    {
        Perfil p = null;
        foreach (Perfil x in Perfis.Listar()) if (x.professor) { p = x; break; }
        if (p == null)
        {
            p = Perfis.Criar(NomeDoPerfil, 0, new[] { 0, 1, 2 });
            p.professor = true;
        }
        Preparar(p);
        Perfis.Salvar(p);
        Perfis.Entrar(p);
        MinigameBase.EsquecerNivelEscolhido();
        SceneManager.LoadScene("Hub");
    }

    private static void Preparar(Perfil p)
    {
        p.professor = true;
        p.viuAbertura = true;
        p.viuFinal = true;
        if (p.campanha == null) p.campanha = new ProgressoDaCampanha();
        var c = p.campanha;
        c.iniciada = true;
        c.tutorialFeito = true;
        c.controlesFeitos = true;
        c.passoDoTutorial = 5;
        c.versao = 2;
        c.missaoAtiva = "";
        if (c.missoesFeitas == null) c.missoesFeitas = new List<string>();
        CampanhaDados d = Resources.Load<CampanhaDados>("CampanhaDados");
        if (d != null)
        {
            c.diaAberto = c.diaFechado = c.etapaComemorada = d.dias.Length;
            foreach (DiaDaCampanha dia in d.dias)
                foreach (MissaoDaCampanha m in dia.missoes)
                    if (m != null && !c.missoesFeitas.Contains(m.id)) c.missoesFeitas.Add(m.id);
        }
        // Álbum completo (cidade arrumada no Hub).
        VerbeteDatabase banco = VerbeteDatabase.Instancia;
        if (banco != null)
            foreach (Verbete v in banco.Todos) p.EstadoDoVerbete(v.id, true).desbloqueado = true;
    }
}
