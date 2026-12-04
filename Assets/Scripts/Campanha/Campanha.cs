using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Regras da campanha (estática): em que etapa a criança está (no código, "dia"), que missões estão disponíveis,
// que áreas do Hub e que níveis estão liberados e como uma missão abre o nível dela.
//  - Missão feita = está na lista do perfil OU o nível dela já foi concluído (assim perfil antigo,
//    que já jogou, começa na etapa certa). Perfil do Professor: tudo feito.
//  - Etapa atual = a primeira com missão por fazer. As missões da etapa ficam livres depois que a mãe
//    abre a etapa; só uma missão do mesmo modo espera a anterior (ordem dos níveis).
//  - Áreas: liberadas se têm missão disponível ou feita; antes de falar com a mãe, nenhuma.
//  - Níveis (tela de seleção): o nível de uma missão que ainda não está disponível não abre
//    ("Isso a gente vai fazer na próxima etapa!"). Depois da última etapa, tudo livre.
public static class Campanha
{
    private static CampanhaDados dados;

    public static CampanhaDados Dados
    {
        get
        {
            if (dados == null) dados = Resources.Load<CampanhaDados>("CampanhaDados");
            return dados;
        }
    }

    public static bool Existe => Dados != null && Dados.dias.Length > 0;

    public static ProgressoDaCampanha P
    {
        get
        {
            Perfil perfil = Perfis.Ativo;
            if (perfil.campanha == null) perfil.campanha = new ProgressoDaCampanha();
            if (perfil.campanha.missoesFeitas == null) perfil.campanha.missoesFeitas = new List<string>();
            if (perfil.campanha.missaoAtiva == null) perfil.campanha.missaoAtiva = "";
            return perfil.campanha;
        }
    }

    // Missão que a criança foi jogar (pra o Hub saber, ao voltar, quem agradece). Só na memória.
    public static string VoltandoDe { get; set; }
    public static int MoedasAntesDaMissao { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        dados = null;
        VoltandoDe = null;
        SceneManager.sceneLoaded -= AoCarregarCena;
        SceneManager.sceneLoaded += AoCarregarCena;
        MinigameBase.MotivoDoBloqueio = MotivoDoBloqueio;
    }

    // Último passo do tutorial: abrir o Álbum. No Hub: o trânsito só circula depois da missão que o liga.
    private static void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (!Existe) return;
        if (cena.name == "Hub") TrafegoDaCidade.bloqueadoPelaCampanha = TransitoParado;
        if (cena.name != "Album_Glotransito") return;
        if (!P.tutorialFeito && P.passoDoTutorial >= 4)
        {
            P.tutorialFeito = true;
            Salvar();
        }
    }

    public static void Salvar()
    {
        if (!Perfis.Ativo.visitante) Perfis.SalvarAtivo();
    }

    // Primeira vez do perfil na campanha: perfil que já jogou não vê o tutorial e começa na etapa certa.
    public static void Preparar()
    {
        if (!Existe) return;
        if (!P.iniciada)
        {
            P.iniciada = true;
            if (TemProgressoAntigo())
            {
                P.tutorialFeito = true;
                P.passoDoTutorial = 5;
                P.diaAberto = Mathf.Min(DiaAtual, Dados.dias.Length);
                P.diaFechado = DiaAtual - 1;
            }
        }
        // Regras de 2026-12-03 (5 etapas): o que o perfil já tinha feito conta como feito, sem agradecimento
        // nem tela de etapa repetidos pra trás.
        if (P.versao < 2)
        {
            P.versao = 2;
            foreach (MissaoDaCampanha m in Todas())
                if (Feita(m) && !P.missoesFeitas.Contains(m.id)) P.missoesFeitas.Add(m.id);
            P.etapaComemorada = Mathf.Max(P.etapaComemorada, DiaAtual - 1);
            if (P.verbetesAntesDaEtapa == null || P.verbetesAntesDaEtapa.Count == 0) P.verbetesAntesDaEtapa = VerbetesDoPerfil();
        }
        Salvar();
    }

    public static List<string> VerbetesDoPerfil()
    {
        var lista = new List<string>();
        foreach (ProgressoDoVerbete v in Perfis.Ativo.verbetes)
            if (v != null && v.desbloqueado) lista.Add(v.id);
        return lista;
    }

    public static bool TemProgressoAntigo()
    {
        foreach (ProgressoDoMinigame m in Perfis.Ativo.minigames)
        {
            if (m.niveisConcluidos > 0) return true;
        }
        return false;
    }

    public static IEnumerable<MissaoDaCampanha> Todas()
    {
        if (!Existe) yield break;
        foreach (DiaDaCampanha d in Dados.dias)
            foreach (MissaoDaCampanha m in d.missoes)
                if (m != null) yield return m;
    }

    public static MissaoDaCampanha Buscar(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (MissaoDaCampanha m in Todas()) if (m.id == id) return m;
        return null;
    }

    public static int DiaDa(MissaoDaCampanha missao)
    {
        for (int i = 0; i < Dados.dias.Length; i++)
            foreach (MissaoDaCampanha m in Dados.dias[i].missoes)
                if (m == missao) return i + 1;
        return 0;
    }

    public static bool Feita(MissaoDaCampanha m)
    {
        return Perfis.Ativo.professor || P.missoesFeitas.Contains(m.id) || GameProgress.ObterEstrelasDoNivel(m.nomeDaArea, m.nivel) > 0;
    }

    public static int Total { get { int n = 0; foreach (var m in Todas()) n++; return n; } }

    public static int QuantasFeitas { get { int n = 0; foreach (var m in Todas()) if (Feita(m)) n++; return n; } }

    // "Cidade reconstruída: N%" (todas as missões = 100%).
    public static int Porcentagem => Total == 0 ? 100 : Mathf.RoundToInt(100f * QuantasFeitas / Total);

    // Estrelas de todos os níveis da campanha (pra o objetivo depois do final).
    public static int EstrelasGanhas
    {
        get
        {
            int n = 0;
            foreach (var m in Todas()) n += Mathf.Clamp(GameProgress.ObterEstrelasDoNivel(m.nomeDaArea, m.nivel), 0, 3);
            return n;
        }
    }

    // Missões feitas (nível concluído) que ainda não passaram pela volta no Hub: agradecimento, conserto e
    // moedas. Acontece quando a criança joga o nível pela tela de seleção ou pelo "Próximo nível".
    public static List<MissaoDaCampanha> PorAgradecer()
    {
        var lista = new List<MissaoDaCampanha>();
        foreach (MissaoDaCampanha m in Todas())
            if (Feita(m) && !P.missoesFeitas.Contains(m.id)) lista.Add(m);
        return lista;
    }

    // Uma etapa inteira feita e a tela "Etapa X concluída!" ainda não apareceu: devolve o número dela (0 = nenhuma).
    public static int EtapaParaComemorar
    {
        get
        {
            if (!Existe || Perfis.Ativo.professor) return 0;
            int ultimaFeita = DiaAtual - 1;
            return ultimaFeita > P.etapaComemorada ? P.etapaComemorada + 1 : 0;
        }
    }

    // Palavras novas da etapa: as que o perfil ganhou desde que a etapa abriu.
    public static List<string> VerbetesNovosDaEtapa()
    {
        var lista = new List<string>();
        foreach (string id in VerbetesDoPerfil())
            if (P.verbetesAntesDaEtapa == null || !P.verbetesAntesDaEtapa.Contains(id)) lista.Add(id);
        return lista;
    }

    // Tela da etapa mostrada: bônus de moedas uma vez só.
    public static void Comemorar(int etapa)
    {
        if (etapa <= P.etapaComemorada) return;
        P.etapaComemorada = etapa;
        Loja.Ganhar(Dados.bonusDaEtapa);
        Salvar();
    }

    // O trânsito do Hub fica parado até a missão que o liga (só durante a campanha).
    public static bool TransitoParado
    {
        get
        {
            if (!Existe) return false;
            foreach (MissaoDaCampanha m in Todas()) if (m.ligaOTransito && !Feita(m)) return true;
            return false;
        }
    }

    // A missão de um nível (nomeDaArea + nível), se houver.
    public static MissaoDaCampanha DoNivel(string nomeDaArea, int nivel)
    {
        foreach (MissaoDaCampanha m in Todas()) if (m.nomeDaArea == nomeDaArea && m.nivel == nivel) return m;
        return null;
    }

    // Tela de seleção e "Próximo nível": nível de missão que ainda não está disponível não abre.
    // Devolve a fala de quem explica (ou null = pode jogar).
    public static string MotivoDoBloqueio(string nomeDaArea, int nivel)
    {
        if (!Existe || Acabou || Perfis.Ativo.professor) return null;
        MissaoDaCampanha m = DoNivel(nomeDaArea, nivel);
        if (m == null || Feita(m) || Disponivel(m)) return null;
        string quem = Dados.NomeDe(m.npc);
        if (!string.IsNullOrEmpty(quem)) quem = char.ToUpper(quem[0]) + quem.Substring(1);
        string fala = DiaDa(m) > DiaAtual ? Dados.falaEtapaFutura : Dados.falaAntesDaMae;
        if (DiaDa(m) == DiaAtual && P.diaAberto >= DiaAtual)
            fala = Dados.falaEtapaFutura; // mesma etapa, mas espera a missão anterior do mesmo jogo
        return quem + ": \"" + fala + "\"";
    }

    // 1..dias; dias + 1 = todos os dias que existem foram feitos.
    public static int DiaAtual
    {
        get
        {
            if (!Existe) return 1;
            for (int i = 0; i < Dados.dias.Length; i++)
                foreach (MissaoDaCampanha m in Dados.dias[i].missoes)
                    if (m != null && !Feita(m)) return i + 1;
            return Dados.dias.Length + 1;
        }
    }

    public static bool Acabou => Existe && DiaAtual > Dados.dias.Length;
    public static DiaDaCampanha Dia(int n) => Existe && n >= 1 && n <= Dados.dias.Length ? Dados.dias[n - 1] : null;

    // A mãe tem o que dizer: abrir o dia atual ou fechar o anterior.
    public static bool MaeTemConversa => Existe && (P.diaFechado < DiaAtual - 1 || (!Acabou && P.diaAberto < DiaAtual));

    public static bool Disponivel(MissaoDaCampanha m)
    {
        if (Feita(m) || DiaDa(m) != DiaAtual || P.diaAberto < DiaAtual) return false;
        foreach (MissaoDaCampanha antes in Todas())
        {
            if (antes == m) break;
            if (antes.cena == m.cena && antes.modo == m.modo && !Feita(antes)) return false;
        }
        return true;
    }

    public static MissaoDaCampanha Ativa
    {
        get
        {
            MissaoDaCampanha m = Buscar(P.missaoAtiva);
            return m != null && !Feita(m) ? m : null;
        }
    }

    // A próxima que a mãe sugere (ordem da tabela).
    public static MissaoDaCampanha Sugerida
    {
        get
        {
            foreach (MissaoDaCampanha m in Todas()) if (Disponivel(m)) return m;
            return null;
        }
    }

    public static MissaoDaCampanha DisponivelDe(QuemFala quem)
    {
        foreach (MissaoDaCampanha m in Todas()) if (m.npc == quem && Disponivel(m)) return m;
        return null;
    }

    public static bool AjudouAlgumaVez(QuemFala quem)
    {
        foreach (MissaoDaCampanha m in Todas()) if (m.npc == quem && Feita(m)) return true;
        return false;
    }

    // Pode entrar livremente numa área de campanha? Se não, devolve a fala de quem explica.
    public static bool AreaLiberada(string areaDoHub, out string motivo)
    {
        motivo = null;
        if (!Existe || Acabou) return true;
        if (!P.tutorialFeito && P.passoDoTutorial < 2 || P.diaAberto < 1)
        {
            motivo = Dados.falaAntesDaMae;
            return false;
        }
        foreach (MissaoDaCampanha m in Todas())
        {
            if (m.areaDoHub == areaDoHub && (Feita(m) || Disponivel(m))) return true;
        }
        motivo = Dados.falaSemMissaoHoje;
        return false;
    }

    public static void Aceitar(MissaoDaCampanha m)
    {
        P.missaoAtiva = m.id;
        Salvar();
    }

    public static void AbrirDia()
    {
        if (P.diaFechado < DiaAtual - 1) P.diaFechado = DiaAtual - 1;
        if (!Acabou && P.diaAberto < DiaAtual)
        {
            P.diaAberto = DiaAtual;
            P.verbetesAntesDaEtapa = VerbetesDoPerfil();
        }
        Salvar();
    }

    public static int TotalDeEtapas => Existe ? Dados.dias.Length : 0;

    public static void PularTutorial()
    {
        P.tutorialFeito = true;
        P.passoDoTutorial = 5;
        AbrirDia();
    }

    // Abre o nível da missão direto (sem a tela de seleção), no modo certo.
    public static void Jogar(MissaoDaCampanha m)
    {
        if (m.cena == "Minigame_Obras") ObrasManager.DefinirModo(Mathf.Max(0, m.modo));
        if (m.cena == "Minigame_Sinais") SinaisManager.DefinirModo(Mathf.Max(0, m.modo));
        MinigameBase.PreEscolherNivel(m.cena, m.nivel);
        VoltandoDe = m.id;
        MoedasAntesDaMissao = Loja.Moedas;
        SceneManager.LoadScene(m.cena);
    }

    // "Jogar de novo" (pelo NPC): abre a tela de seleção do jogo da missão, no modo dela.
    public static void AbrirSelecao(MissaoDaCampanha m)
    {
        if (m.cena == "Minigame_Obras") ObrasManager.DefinirModo(Mathf.Max(0, m.modo));
        if (m.cena == "Minigame_Sinais") SinaisManager.DefinirModo(Mathf.Max(0, m.modo));
        MinigameBase.EsquecerNivelEscolhido();
        VoltandoDe = null;
        SceneManager.LoadScene(m.cena);
    }

    // Última missão feita de quem fala (pra o "Jogar de novo").
    public static MissaoDaCampanha UltimaFeitaDe(QuemFala quem)
    {
        MissaoDaCampanha ultima = null;
        foreach (MissaoDaCampanha m in Todas()) if (m.npc == quem && Feita(m)) ultima = m;
        return ultima;
    }

    public static void Concluir(MissaoDaCampanha m)
    {
        if (!P.missoesFeitas.Contains(m.id)) P.missoesFeitas.Add(m.id);
        if (P.missaoAtiva == m.id) P.missaoAtiva = "";
        Salvar();
    }
}
