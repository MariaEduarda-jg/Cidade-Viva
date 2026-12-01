using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cantinho do Hub com quem está jogando (2026-11-30: virou só um ícone pequeno). Tocar no ícone abre o nome e o
// botão "Trocar de perfil"; tocar de novo fecha. O aviso do Visitante ("Seu progresso não será guardado")
// aparece uma vez por alguns segundos e some.
public class PainelDoPerfil : MonoBehaviour
{
    public IconesDePerfil icones;
    public Image avatar;
    public Text nome;
    [Tooltip("Balão com o nome e o botão \"Trocar de perfil\" (escondido até tocar no ícone).")]
    public GameObject balao;
    public Button botaoDoIcone;
    // Aparece só pro Visitante ("Seu progresso não será guardado").
    public GameObject avisoDoVisitante;
    public float tempoDoAviso = 4f;
    public string cenaDoMenu = "Menu_Inicial";

    // O aviso aparece uma vez por vez que o jogo é aberto (não a cada volta ao Hub).
    private static bool avisoJaMostrado;

    private void Start()
    {
        Perfil perfil = Perfis.Ativo;
        nome.text = perfil.nome;
        avatar.sprite = icones.Avatar(perfil.avatar);
        if (balao != null) balao.SetActive(false);
        if (botaoDoIcone != null) botaoDoIcone.onClick.AddListener(AlternarBalao);
        avisoDoVisitante.SetActive(false);
        if (perfil.visitante && !avisoJaMostrado)
        {
            avisoJaMostrado = true;
            StartCoroutine(MostrarAviso());
        }
    }

    private IEnumerator MostrarAviso()
    {
        avisoDoVisitante.SetActive(true);
        yield return new WaitForSecondsRealtime(tempoDoAviso);
        avisoDoVisitante.SetActive(false);
    }

    public void AlternarBalao()
    {
        if (balao != null) balao.SetActive(!balao.activeSelf);
    }

    public void TrocarDePerfil()
    {
        Perfis.Sair();
        SceneManager.LoadScene(cenaDoMenu);
    }
}
