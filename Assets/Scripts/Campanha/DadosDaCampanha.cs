using System;
using System.Collections.Generic;
using UnityEngine;

// Campanha "As 5 etapas da reconstrução" (no código as etapas ainda se chamam "dias": DiaDaCampanha, diaAberto...):
// uma camada POR CIMA das mecânicas (não muda nenhuma delas). Etapa é só um capítulo: não há relógio nem espera.
// Cada etapa abre com uma conversa da mãe no Hub e tem missões; cada missão é um NPC que conversa,
// mostra o objetivo e abre UM nível de uma mecânica. Os dados são gerados pelo CampanhaConstrutor.

public enum QuemFala { Mae, Mecanico, Engenheira, Guarda, Vizinha }

[Serializable]
public class FalaDoNpc
{
    public QuemFala quem;
    public string nome;
    [Tooltip("Onde fica, pra frase \"Fale com ... na ...\".")]
    public string lugar;
}

// Progresso da campanha, guardado no perfil (perfil antigo, sem o campo, carrega com tudo zerado).
[Serializable]
public class ProgressoDaCampanha
{
    public bool iniciada;
    public bool tutorialFeito;
    [Tooltip("Tutorial dos controles (andar, câmera, botões), antes da mãe, já feito.")]
    public bool controlesFeitos;
    [Tooltip("Onde a criança parou no tutorial dos controles (pra voltar dali se sair do Hub, ex.: abriu o Álbum).")]
    public int etapaDosControles;
    [Tooltip("0 andar até a mãe, 1 falar com ela, 2 seguir a trilha, 3 jogando a 1ª missão, 4 abrir o Álbum.")]
    public int passoDoTutorial;
    [Tooltip("Último dia cuja conversa de abertura com a mãe já aconteceu.")]
    public int diaAberto;
    [Tooltip("Último dia cuja conversa de fim com a mãe já aconteceu.")]
    public int diaFechado;
    public string missaoAtiva = "";
    public List<string> missoesFeitas = new List<string>();
    [Tooltip("Versão das regras guardadas (2 = campanha com as 5 etapas, 2026-12-03).")]
    public int versao;
    [Tooltip("Última etapa cuja tela \"Etapa X concluída!\" (com o bônus) já apareceu.")]
    public int etapaComemorada;
    [Tooltip("Verbetes que o perfil já tinha quando a etapa atual abriu (pra listar as palavras novas no fim dela).")]
    public List<string> verbetesAntesDaEtapa = new List<string>();
    [Tooltip("A mãe já avisou da festa (e do Corre, Correndo!) depois do final.")]
    public bool festaAvisada;
}
