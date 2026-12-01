using UnityEngine;
using UnityEngine.SceneManagement;

public class VoltarAoHub : MonoBehaviour
{
    // Lido pelo HubSpawn ao carregar o Hub, para reposicionar o jogador num ponto seguro.
    public static bool voltandoDeMinigame;
    // Os extras (Travessia Segura e Corre, Correndo!) abrem pelo "Mais jogos" do menu inicial (2026-11-30):
    // de lá, "voltar" leva de volta ao menu, não ao Hub.
    public static bool voltarProMenu;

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
        SceneManager.LoadScene("Hub");
    }
}
