using UnityEngine;
using UnityEngine.SceneManagement;

public class VoltarAoHub : MonoBehaviour
{
    // Lido pelo HubSpawn ao carregar o Hub, para reposicionar o jogador num ponto seguro.
    public static bool voltandoDeMinigame;
    // Os extras (Travessia Segura e Corre, Correndo!) abrem pelo "Mais jogos" do menu inicial (2026-11-30):
    // de lá, "voltar" leva de volta ao menu, não ao Hub.
    public static bool voltarProMenu;

    // O Hub é uma cena grande (demora pra carregar). O Álbum já começa a carregar o Hub por trás (sem mostrar),
    // e o "Voltar" só ativa a cena pronta: a volta fica imediata (2026-12-04).
    private static AsyncOperation hubPreCarregado;

    public static void PreCarregarHub()
    {
        if (hubPreCarregado != null) return;
        hubPreCarregado = SceneManager.LoadSceneAsync("Hub");
        if (hubPreCarregado != null) hubPreCarregado.allowSceneActivation = false;
    }

    // Abre o Hub pré-carregado (se houver). Toda troca de cena enquanto ele espera tem de passar por aqui.
    public static bool AbrirHubPreCarregado()
    {
        if (hubPreCarregado == null) return false;
        hubPreCarregado.allowSceneActivation = true;
        hubPreCarregado = null;
        return true;
    }

    public void Voltar()
    {
        voltandoDeMinigame = true;
        // Sai do nível: na próxima entrada no minigame a seleção de níveis aparece de novo.
        MinigameBase.EsquecerNivelEscolhido();
        if (voltarProMenu)
        {
            voltarProMenu = false;
            voltandoDeMinigame = false;
            SceneManager.LoadScene("Menu_Inicial");
            return;
        }
        if (AbrirHubPreCarregado()) return;
        SceneManager.LoadScene("Hub");
    }
}
