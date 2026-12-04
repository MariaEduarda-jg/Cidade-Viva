using UnityEngine;
using UnityEngine.SceneManagement;

// Quando a abertura e o final aparecem (versão final do jogo):
//   - abertura: na primeira vez que o perfil entra no jogo (Perfil.viuAbertura); o menu também tem "Ver abertura".
//   - final: quando o perfil chega a todos os verbetes (38 de 38), uma vez só (Perfil.viuFinal), ao chegar no Hub;
//     o Álbum tem "Ver o final" pra rever.
// Desde 2026-12-03 as duas passam dentro da própria cena do Hub (grupo "Cinematica", CinematicaDoHub): pedir uma
// história carrega o Hub com o pedido marcado, e o Hub liga o filme assim que carrega. As cenas antigas
// (Abertura, Final) continuam no projeto, fora do Build Settings.
// Os textos da história (legendas) não vêm do glossário.
public static class Historia
{
    public enum Pedido { Nenhum, Abertura, Final }
    public static Pedido Pedida { get; private set; }

    public const string CenaDaAbertura = "Abertura";
    public const string CenaDoFinal = "Final";
    public const string CenaDoHub = "Hub";

    // Pra onde a história volta quando acaba (o Hub, ou o menu quando foi aberta pelo "Ver abertura").
    public static string DepoisDaHistoria { get; private set; } = CenaDoHub;
    // true quando a história foi aberta só pra rever (não grava nada no perfil).
    public static bool Revendo { get; private set; }
    // "Jogar sem conta" cria um Visitante novo a cada vez: ele lembra que já viu a abertura enquanto o jogo estiver aberto.
    private static bool visitanteViuAbertura;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        DepoisDaHistoria = CenaDoHub;
        Revendo = false;
        Pedida = Pedido.Nenhum;
        visitanteViuAbertura = false;
        SceneManager.sceneLoaded -= AoCarregar;
        SceneManager.sceneLoaded += AoCarregar;
    }

    // Chamado pelo menu depois de escolher o perfil (ou jogar sem conta).
    public static void EntrarNoJogo()
    {
        Perfil p = Perfis.Ativo;
        if (!p.viuAbertura && !(p.visitante && visitanteViuAbertura))
        {
            Abrir(Pedido.Abertura, CenaDoHub, false);
            return;
        }
        SceneManager.LoadScene(CenaDoHub);
    }

    // Botão "Ver abertura" do menu: volta pro menu no fim.
    public static void VerAbertura()
    {
        Abrir(Pedido.Abertura, SceneManager.GetActiveScene().name, true);
    }

    // Fim da última etapa da campanha: o final passa agora (grava que viu, volta ao Hub).
    public static void ComecarFinal()
    {
        Abrir(Pedido.Final, CenaDoHub, false);
    }

    // Botão "Ver o final" do Álbum.
    public static void VerFinal()
    {
        Abrir(Pedido.Final, CenaDoHub, true);
    }

    public static bool CompletouTudo
    {
        get
        {
            VerbeteDatabase banco = VerbeteDatabase.Instancia;
            return banco != null && banco.Quantidade > 0 && GameProgress.ContarVerbetesDesbloqueados() >= banco.Quantidade;
        }
    }

    // A história acabou (ou a criança apertou Pular). Devolve true quando o jogo continua ali mesmo, no Hub
    // (fim da abertura): a cinemática devolve a câmera ao jogador sem recarregar nada.
    public static bool Terminou(bool final)
    {
        if (!Revendo)
        {
            if (final) Perfis.Ativo.viuFinal = true;
            else Perfis.Ativo.viuAbertura = true;
            if (!final && Perfis.Ativo.visitante) visitanteViuAbertura = true;
            Perfis.SalvarAtivo();
        }
        string destino = DepoisDaHistoria;
        Revendo = false;
        DepoisDaHistoria = CenaDoHub;
        Time.timeScale = 1f;
        if (!final && destino == CenaDoHub && SceneManager.GetActiveScene().name == CenaDoHub) return true;
        SceneManager.LoadScene(destino);
        return false;
    }

    private static void Abrir(Pedido qual, string depois, bool revendo)
    {
        DepoisDaHistoria = depois;
        Revendo = revendo;
        Pedida = qual;
        Time.timeScale = 1f;
        if (VoltarAoHub.AbrirHubPreCarregado()) return;
        SceneManager.LoadScene(CenaDoHub);
    }

    // Ao carregar o Hub: liga o filme pedido. Gatilho do final: chegar no Hub com todos os verbetes sem ter visto o final.
    private static void AoCarregar(Scene cena, LoadSceneMode modo)
    {
        if (cena.name != CenaDoHub) return;
        if (Pedida == Pedido.Nenhum && Perfis.TemPerfilAtivo && !Perfis.Ativo.viuFinal && (CompletouTudo || CampanhaTerminada))
        {
            Pedida = Pedido.Final;
            Revendo = false;
            DepoisDaHistoria = CenaDoHub;
        }
        if (Pedida == Pedido.Nenhum) return;
        bool final = Pedida == Pedido.Final;
        Pedida = Pedido.Nenhum;
        CinematicaDoHub cinematica = null;
        foreach (var c in Object.FindObjectsByType<CinematicaDoHub>(FindObjectsInactive.Include))
            if (c.gameObject.scene == cena) { cinematica = c; break; }
        if (cinematica == null)
        {
            // Hub sem o filme (não deveria acontecer): não trava a criança, só segue o jogo.
            Debug.LogWarning("Hub sem o grupo Cinematica: a história foi pulada.");
            Terminou(final);
            return;
        }
        cinematica.Comecar(final);
    }

    // A última etapa terminou e a mãe já falou o fim (a criança saiu antes do final começar).
    private static bool CampanhaTerminada => Campanha.Existe && Campanha.Acabou && Campanha.P.diaFechado >= Campanha.TotalDeEtapas;

    // Há um filme passando agora (o Hub usa pra não mostrar avisos por cima).
    public static bool PassandoFilme
    {
        get
        {
            foreach (var c in Object.FindObjectsByType<CinematicaDoHub>(FindObjectsInactive.Exclude)) if (c.Rodando) return true;
            return false;
        }
    }
}
