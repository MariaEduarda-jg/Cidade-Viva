using System;
using System.Collections.Generic;
using UnityEngine;

// Todos os dias, os NPCs e as frases gerais da campanha (Assets/Resources/CampanhaDados.asset).
[CreateAssetMenu(menuName = "Cidade Viva/Campanha: dados", fileName = "CampanhaDados")]
public class CampanhaDados : ScriptableObject
{
    public DiaDaCampanha[] dias = new DiaDaCampanha[0];
    public FalaDoNpc[] npcs = new FalaDoNpc[0];

    [Header("Tutorial (Dia 1, com a mãe)")]
    public string objetivoAndarAteAMae = "Ande até a sua mãe (use as setas).";
    public string objetivoFalarComAMae = "Fale com a sua mãe: toque nela ou aperte E.";
    public string objetivoAbrirOAlbum = "Toque no Álbum pra ver a sua figurinha nova!";
    [TextArea] public string[] falasDoAlbum = new string[0];

    [Header("Frases gerais")]
    [Tooltip("{0} = nome de quem tem missão, {1} = lugar.")]
    public string objetivoFalarCom = "Fale com {0} {1}.";
    public string objetivoVoltarAMae = "Volte e fale com a sua mãe.";
    public string objetivoLivre = "Jogue de novo o que quiser!";
    [TextArea] public string[] falasDaMaeComMissao = new string[0];
    [TextArea] public string[] falasDoFimDaCampanha = new string[0];
    [TextArea] public string falaAntesDaMae = "Calma! Primeiro fale com a sua mãe. Ela está perto da praça.";
    [TextArea] public string falaSemMissaoHoje = "Ainda não é hora daqui. Fale com a sua mãe pra saber o que fazer hoje.";
    [TextArea] public string falaMissaoAceita = "É só entrar ali! Siga as setas.";
    [TextArea] public string falaJaAjudou = "Obrigado pela ajuda! Se quiser jogar de novo, é só entrar.";
    public string textoConversar = "Conversar (E)";
    public string textoSeguir = "Seguir";
    public string textoVamos = "Vamos!";
    public string textoOuvir = "Ouvir";
    public string textoPular = "Pular tutorial";
    [Tooltip("{0} = moedas.")]
    public string textoMoedas = "+{0} moedas!";

    [Header("Etapas (2026-12-03)")]
    [Tooltip("{0} = etapa, {1} = total.")]
    public string textoEtapa = "Etapa {0} de {1}";
    [Tooltip("{0} = porcentagem.")]
    public string textoCidade = "Cidade reconstruída: {0}%";
    [Tooltip("{0} = etapa.")]
    public string tituloEtapaConcluida = "Etapa {0} concluída!";
    public string textoReconstruido = "O que foi reconstruído";
    public string textoPalavrasNovas = "Palavras novas";
    public string textoSemPalavras = "Nenhuma palavra nova nesta etapa.";
    [Tooltip("{0} = moedas.")]
    public string textoBonus = "+{0} moedas de bônus!";
    public string textoContinuar = "Continuar";
    public int bonusDaEtapa = 30;
    [TextArea] public string falaEtapaFutura = "Isso a gente vai fazer na próxima etapa!";
    public string textoJogarDeNovo = "Jogar de novo";
    public string textoAgoraNao = "Agora não";
    [Tooltip("{0} = estrelas ganhas, {1} = total.")]
    public string objetivoTresEstrelas = "Consiga 3 estrelas em tudo! ({0} de {1} estrelas)";
    public string objetivoTudoCompleto = "Você conseguiu 3 estrelas em tudo! Parabéns!";

    [Header("Festa (depois do final, 2026-12-04)")]
    public string objetivoFalarComAMaeDaFesta = "Fale com a sua mãe.";
    public string objetivoIrAFesta = "Vá até a festa, do outro lado do Eixão, e jogue Corre, Correndo!";
    [TextArea] public string[] falasDaFesta = new string[0];

    public string NomeDe(QuemFala q)
    {
        foreach (FalaDoNpc n in npcs) if (n.quem == q) return n.nome;
        return q.ToString();
    }

    public string LugarDe(QuemFala q)
    {
        foreach (FalaDoNpc n in npcs) if (n.quem == q) return n.lugar;
        return "";
    }
}
