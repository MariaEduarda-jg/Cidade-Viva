using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CidadeViva.EditorArte
{
    // Roteiro de gravação (2026-12-03): junta TODAS as frases que o jogo lê em voz alta (botão "Ouvir"), separadas
    // por personagem, pra a equipe gravar as vozes. Lê os mesmos dados do jogo (campanha, tutorial, legendas,
    // missões do Passeio de Carro, roteiros da Pedalada, pedidos do safari e as definições dos verbetes), então,
    // depois de mudar qualquer fala, é só gerar de novo. Cada frase tem um código (ex.: mae_e2_abre_1), pra nomear
    // o arquivo de áudio. Menu: Cidade Viva > Gerar o roteiro de gravação das vozes. Saída: Docs/Roteiro_De_Gravacao.md.
    public static class RoteiroDeGravacao
    {
        const string Caminho = "Docs/Roteiro_De_Gravacao.md";

        static StringBuilder sb;
        static int total;
        static readonly HashSet<string> codigos = new HashSet<string>();

        static void L(string s = "") => sb.AppendLine(s);

        static void Fala(string codigo, string texto, string obs = null)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;
            string c = codigo;
            for (int i = 2; !codigos.Add(c); i++) c = codigo + "_" + i;
            total++;
            L($"- [ ] `{c}` — {texto.Replace("\n", " ")}" + (obs != null ? $" _({obs})_" : ""));
        }

        [MenuItem("Cidade Viva/Gerar o roteiro de gravação das vozes")]
        public static void Gerar()
        {
            sb = new StringBuilder(); total = 0; codigos.Clear();
            var d = AssetDatabase.LoadAssetAtPath<CampanhaDados>("Assets/Resources/CampanhaDados.asset");
            if (d == null) { Debug.LogError("[Roteiro] CampanhaDados não encontrado."); return; }

            L("# Roteiro de gravação das vozes — Cidade Viva");
            L();
            L($"Gerado em {System.DateTime.Now:dd/MM/yyyy} pelo menu **Cidade Viva > Gerar o roteiro de gravação das vozes**, a partir dos mesmos dados do jogo. São todas as frases que o jogo fala quando a criança aperta **Ouvir**.");
            L();
            L("**Como usar:** grave uma frase por arquivo e dê ao arquivo o código da frase (ex.: `mae_e2_abre_1.wav`). Marque o quadradinho quando gravar. Se uma fala mudar no jogo, gere o roteiro de novo: os códigos continuam os mesmos enquanto a frase ficar no mesmo lugar.");
            L();
            L("**Atenção:** as definições dos verbetes (no fim) são copiadas do glossário Glotrânsito: leia exatamente como estão escritas.");
            L();
            L("TOTAL_DE_FRASES");
            L();

            Narrador();
            Mae(d);
            foreach (QuemFala q in new[] { QuemFala.Mecanico, QuemFala.Engenheira, QuemFala.Guarda, QuemFala.Vizinha })
                Ajudante(d, q);
            PasseioDeCarro();
            Pedalada();
            Definicoes();

            string texto = sb.ToString().Replace("TOTAL_DE_FRASES", $"**Total: {total} frases.**");
            Directory.CreateDirectory("Docs");
            File.WriteAllText(Caminho, texto, new UTF8Encoding(false));
            Debug.Log($"[Roteiro] {total} frases em {Caminho}");
        }

        // ------------------------------------------------------------------ narrador: filmes e tutorial
        static void Narrador()
        {
            L("## 1. Narrador");
            L();
            L("### Abertura (filme do começo)");
            int i = 1;
            foreach (string f in CinematicaConstrutor.LegendasDaAbertura) Fala($"narrador_abertura_{i++}", f);
            L();
            L("### Final (filme do fim)");
            i = 1;
            foreach (string f in CinematicaConstrutor.LegendasDoFinal) Fala($"narrador_final_{i++}", f);
            Fala("narrador_final_titulo", "Você reconstruiu a cidade!", "tela final");
            L();
            L("### Tutorial dos controles (logo depois da abertura)");
            L("O jogo lê o título e o texto juntos, com uma pausa entre eles. Onde aparecem as setas (↑ ↓ ← →), fale \"seta pra cima\", \"seta pra baixo\" e assim por diante.");
            L();
            string T(string titulo, string texto) => titulo + (titulo.EndsWith("!") || titulo.EndsWith("?") ? " " : ". ") + texto;
            Fala("tutorial_andar", T(TutorialDosControles.TituloAndar, TutorialDosControles.TextoAndar));
            Fala("tutorial_andar_parabens", TutorialDosControles.Parabens[0]);
            Fala("tutorial_olhar", T(TutorialDosControles.TituloOlhar, TutorialDosControles.TextoOlhar), "computador");
            Fala("tutorial_olhar_celular", T(TutorialDosControles.TituloOlhar, TutorialDosControles.TextoOlharToque), "celular/tablet");
            Fala("tutorial_olhar_parabens", TutorialDosControles.Parabens[1]);
            Fala("tutorial_zoom", T(TutorialDosControles.TituloZoom, TutorialDosControles.TextoZoom));
            Fala("tutorial_zoom_parabens", TutorialDosControles.Parabens[2]);
            Fala("tutorial_objetivo", T(TutorialDosControles.TituloObjetivo, TutorialDosControles.TextoObjetivo));
            Fala("tutorial_mapa", T(TutorialDosControles.TituloMapa, TutorialDosControles.TextoMapa));
            Fala("tutorial_album", T(TutorialDosControles.TituloAlbum, TutorialDosControles.TextoAlbum));
            Fala("tutorial_loja", T(TutorialDosControles.TituloLoja, TutorialDosControles.TextoLoja));
            Fala("tutorial_conversar", T(TutorialDosControles.TituloConversar, TutorialDosControles.TextoConversar));
            Fala("tutorial_pular", T(TutorialDosControles.TituloPular, TutorialDosControles.TextoPular));
            Fala("tutorial_fim", TutorialDosControles.TextoFim);
            L();
        }

        // ------------------------------------------------------------------ mãe
        static void Mae(CampanhaDados d)
        {
            L($"## 2. {Nome(d, QuemFala.Mae)}");
            L();
            L("### Tutorial (depois da primeira missão)");
            int i = 1;
            foreach (string f in d.falasDoAlbum) Fala($"mae_album_{i++}", f);
            L();
            foreach (DiaDaCampanha dia in d.dias)
            {
                L($"### Etapa {dia.numero}: {dia.titulo}");
                L("Abrindo a etapa:");
                i = 1;
                foreach (string f in dia.falasDaMae) Fala($"mae_e{dia.numero}_abre_{i++}", f);
                L("Fechando a etapa:");
                i = 1;
                foreach (string f in dia.falasDoFim) Fala($"mae_e{dia.numero}_fecha_{i++}", f);
                L();
            }
            L("### Fim da campanha (antes do filme do final)");
            i = 1;
            foreach (string f in d.falasDoFimDaCampanha) Fala($"mae_fim_{i++}", f);
            L();
            L("### Quando ainda tem gente precisando de ajuda");
            L("A segunda frase muda conforme quem a criança tem de procurar: uma gravação para cada.");
            L();
            if (d.falasDaMaeComMissao.Length > 0) Fala("mae_ajuda_1", d.falasDaMaeComMissao[0]);
            foreach (QuemFala q in new[] { QuemFala.Mecanico, QuemFala.Engenheira, QuemFala.Guarda, QuemFala.Vizinha })
                for (int k = 1; k < d.falasDaMaeComMissao.Length; k++)
                    Fala($"mae_ajuda_{Codigo(q)}", string.Format(d.falasDaMaeComMissao[k], d.NomeDe(q), d.LugarDe(q)));
            L();
        }

        // ------------------------------------------------------------------ ajudantes
        static void Ajudante(CampanhaDados d, QuemFala q)
        {
            string c = Codigo(q);
            L($"## {3 + (int)q - 1}. {Nome(d, q)}");
            L();
            foreach (DiaDaCampanha dia in d.dias)
                foreach (MissaoDaCampanha m in dia.missoes)
                {
                    if (m == null || m.npc != q) continue;
                    L($"### Etapa {dia.numero} — {NomeDoJogo(m)}, nível {m.nivel} (`{m.id}`)");
                    int i = 1;
                    foreach (string f in m.falas) Fala($"{c}_{m.id}_{i++}", f);
                    Fala($"{c}_{m.id}_obrigado", m.agradecimento, "na volta");
                    L();
                }
            L("### Frases que servem pra qualquer hora");
            Fala($"{c}_antes_da_mae", d.falaAntesDaMae, "antes de a criança falar com a mãe");
            Fala($"{c}_proxima_etapa", d.falaSemMissaoHoje, "quando a missão é de outra etapa");
            Fala($"{c}_missao_aceita", d.falaMissaoAceita, "se a criança volta a falar antes de entrar");
            Fala($"{c}_jogar_de_novo", d.falaJaAjudou, "oferece jogar de novo");
            L();
        }

        // ------------------------------------------------------------------ Passeio de Carro e Pedalada
        static void PasseioDeCarro()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<RuaVivaConfig>("Assets/Configs/RuaVivaCarro_Config.asset");
            if (cfg == null) return;
            L("## 7. Passeio de Carro (Rua Viva) — narrador");
            L();
            L("### Cartão da missão (o jogo lê o título e o texto juntos)");
            for (int n = 0; n < cfg.missoes.Length; n++)
                Fala($"passeio_missao_{n + 1}", Junto(cfg.missoes[n].titulo, cfg.missoes[n].texto), $"nível {n + 1}");
            L();

            // Pedidos do safari: a frase de cada lugar e o artigo de cada objeto vêm do construtor da cena (o mesmo
            // texto que ele põe na cena), assim funciona até com o jogo rodando.
            var falaDoLugar = new Dictionary<string, string>();
            var artigo = new Dictionary<string, string>();
            string fonte = File.ReadAllText("Assets/Editor/ArteCidadeViva/RuaVivaCarroConstrutor.cs");
            foreach (System.Text.RegularExpressions.Match x in System.Text.RegularExpressions.Regex.Matches(fonte, @"NovoLugar\(\w+, ""([^""]+)"", ""[^""]*"", ""([^""]*)"""))
                falaDoLugar[x.Groups[1].Value] = x.Groups[2].Value;
            foreach (System.Text.RegularExpressions.Match x in System.Text.RegularExpressions.Regex.Matches(fonte, @"(?:Obj|Marcar)\([^,()]+, ""([^""]+)"", ""(uma?)"""))
                artigo[x.Groups[1].Value] = x.Groups[2].Value;
            var banco = VerbeteDatabase.Instancia;
            L("### Pedidos do safari (\"Olha ... Você vê ...?\")");
            var feitos = new HashSet<string>();
            for (int n = 0; n < cfg.missoes.Length; n++)
                foreach (EventoDaMissao e in cfg.missoes[n].eventos)
                {
                    if (string.IsNullOrEmpty(e.pedido) || !falaDoLugar.TryGetValue(e.lugar, out string fala)) continue;
                    Verbete v = banco != null ? banco.Buscar(e.pedido) : null;
                    if (v == null || !artigo.TryGetValue(e.pedido, out string art)) { Debug.LogWarning("[Roteiro] pedido sem artigo/verbete: " + e.pedido); continue; }
                    string frase = string.Format(cfg.textoDoPedido, fala, art, v.palavra);
                    if (feitos.Add(frase)) Fala($"passeio_safari_{e.lugar}_{e.pedido}", frase);
                }
            L();
        }

        static void Pedalada()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<PedaladaConfig>("Assets/Configs/RuaVivaPedalada_Config.asset");
            if (cfg == null) return;
            L("## 8. Pedalada (Rua Viva) — narrador");
            L();
            L("### Cartão do roteiro (o jogo lê o título e o texto juntos)");
            for (int n = 0; n < cfg.roteiros.Length; n++)
                Fala($"pedalada_roteiro_{n + 1}", Junto(cfg.roteiros[n].titulo, cfg.roteiros[n].texto), $"nível {n + 1}");
            L();
        }

        // ------------------------------------------------------------------ verbetes
        static void Definicoes()
        {
            var banco = VerbeteDatabase.Instancia;
            if (banco == null) return;
            L("## 9. Definições dos 38 verbetes — narrador");
            L();
            L("Lidas no cartão do verbete, na Oficina e nas Obras. **Copiadas do glossário Glotrânsito: leia exatamente como estão.** A palavra em negrito é só pra você saber de qual se trata (o jogo lê só a definição).");
            L();
            foreach (GrupoDeVerbete g in System.Enum.GetValues(typeof(GrupoDeVerbete)))
            {
                var lista = banco.ListarPorGrupo(g).ToList();
                if (lista.Count == 0) continue;
                L("### " + NomeDoGrupo(g));
                foreach (Verbete v in lista) Fala($"verbete_{v.id}", $"**{v.palavra}:** {v.definicao}");
                L();
            }
        }

        // ------------------------------------------------------------------
        static string Junto(string titulo, string texto) =>
            titulo + (titulo.EndsWith("!") || titulo.EndsWith("?") ? " " : ". ") + texto;

        static string NomeDoGrupo(GrupoDeVerbete g)
        {
            switch (g.ToString())
            {
                case "Veiculos": return "Veículos";
                case "ViasEEstruturas": return "Vias e estruturas";
                case "PessoasESeguranca": return "Pessoas e segurança";
                case "Situacao": return "Situação";
                default: return g.ToString();
            }
        }

        static string Codigo(QuemFala q)
        {
            switch (q)
            {
                case QuemFala.Mae: return "mae";
                case QuemFala.Mecanico: return "ze";
                case QuemFala.Engenheira: return "ana";
                case QuemFala.Guarda: return "beto";
                default: return "lucia";
            }
        }

        static string Nome(CampanhaDados d, QuemFala q)
        {
            string n = d.NomeDe(q);
            n = n.StartsWith("a ") || n.StartsWith("o ") ? n.Substring(2) : n;
            return char.ToUpper(n[0]) + n.Substring(1);
        }

        static string NomeDoJogo(MissaoDaCampanha m)
        {
            switch (m.nomeDaArea)
            {
                case "Obras da Cidade": return "Pontes e Passagens";
                case "Rua Viva": return "Passeio de Carro";
                default: return m.nomeDaArea;
            }
        }
    }
}
