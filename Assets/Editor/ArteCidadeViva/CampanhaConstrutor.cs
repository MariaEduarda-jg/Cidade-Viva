using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static CidadeViva.EditorArte.MenuConstrutor;

namespace CidadeViva.EditorArte
{
    // Campanha "As 5 etapas da reconstrução" (2026-11-22; etapas 2 a 5 em 2026-12-03): dados (dias e missões), o que ela põe no Hub
    // (NPCs, consertos, trilha, interface) e o documento das falas pra coordenação.
    // Uma camada POR CIMA das mecânicas: nenhuma mecânica muda.
    // REGRA DAS FALAS: o NPC dá o MOTIVO da missão; nunca explica um verbete nem resume definição
    // (quem ensina o verbete é o cartão). Frases curtas, pra criança de 6 a 9 anos.
    public static class CampanhaConstrutor
    {
        const string PastaDosDados = "Assets/Campanha";
        const string CaminhoDosDados = "Assets/Resources/CampanhaDados.asset";
        const string CaminhoDasFalas = "Docs/Falas_Da_Campanha.md";

        [MenuItem("Cidade Viva/Campanha/Reconstruir a campanha (dados, Hub e falas)")]
        public static void Reconstruir()
        {
            Dados();
            HubConstrutor.Reconstruir(); // chama NoHub
            Falas();
        }

        [MenuItem("Cidade Viva/Campanha/Gerar o documento das falas")]
        public static void Falas()
        {
            var d = AssetDatabase.LoadAssetAtPath<CampanhaDados>(CaminhoDosDados);
            if (d == null) { Debug.LogError("[Campanha] Dados não encontrados: rode a reconstrução."); return; }
            File.WriteAllText(CaminhoDasFalas, DocumentoDasFalas(d), new UTF8Encoding(false));
            Debug.Log("[Campanha] Falas em " + CaminhoDasFalas);
        }

        // ------------------------------------------------------------------ dados

        // As missões dos 5 dias (tabela aprovada em 2026-11-22). Só o Dia 1 tem falas e entra no jogo nesta parte;
        // os dias 2 a 5 ficam só na tabela (documento das falas).
        struct LinhaDaTabela { public int dia; public QuemFala npc; public string modo; public int nivel; }
        static readonly (int dia, string titulo)[] TitulosDosDias =
        {
            (1, "Depois da enchente"), (2, "Os caminhos"), (3, "Os sinais"), (4, "As pessoas voltam às ruas"), (5, "A festa da reconstrução"),
        };
        static readonly LinhaDaTabela[] Tabela =
        {
            new LinhaDaTabela { dia = 1, npc = QuemFala.Mecanico, modo = "Oficina", nivel = 1 },
            new LinhaDaTabela { dia = 1, npc = QuemFala.Engenheira, modo = "Pontes e Passagens", nivel = 1 },
            new LinhaDaTabela { dia = 1, npc = QuemFala.Guarda, modo = "Motorista Mirim", nivel = 1 },
            new LinhaDaTabela { dia = 1, npc = QuemFala.Vizinha, modo = "Passeio de Carro", nivel = 1 },
            new LinhaDaTabela { dia = 2, npc = QuemFala.Engenheira, modo = "Pontes e Passagens", nivel = 2 },
            new LinhaDaTabela { dia = 2, npc = QuemFala.Engenheira, modo = "Planejar a rua", nivel = 1 },
            new LinhaDaTabela { dia = 2, npc = QuemFala.Mecanico, modo = "Oficina", nivel = 2 },
            new LinhaDaTabela { dia = 2, npc = QuemFala.Engenheira, modo = "Pontes e Passagens", nivel = 3 },
            new LinhaDaTabela { dia = 2, npc = QuemFala.Engenheira, modo = "Planejar a rua", nivel = 2 },
            new LinhaDaTabela { dia = 2, npc = QuemFala.Engenheira, modo = "Planejar a rua", nivel = 3 },
            new LinhaDaTabela { dia = 3, npc = QuemFala.Guarda, modo = "Sinaleiro", nivel = 1 },
            new LinhaDaTabela { dia = 3, npc = QuemFala.Guarda, modo = "Motorista Mirim", nivel = 2 },
            new LinhaDaTabela { dia = 3, npc = QuemFala.Mecanico, modo = "Oficina", nivel = 3 },
            new LinhaDaTabela { dia = 3, npc = QuemFala.Guarda, modo = "Sinaleiro", nivel = 2 },
            new LinhaDaTabela { dia = 3, npc = QuemFala.Engenheira, modo = "Pontes e Passagens", nivel = 4 },
            new LinhaDaTabela { dia = 3, npc = QuemFala.Guarda, modo = "Sinaleiro", nivel = 3 },
            new LinhaDaTabela { dia = 3, npc = QuemFala.Mecanico, modo = "Oficina", nivel = 4 },
            new LinhaDaTabela { dia = 4, npc = QuemFala.Vizinha, modo = "Passeio de Carro", nivel = 2 },
            new LinhaDaTabela { dia = 4, npc = QuemFala.Vizinha, modo = "Pedalada", nivel = 1 },
            new LinhaDaTabela { dia = 4, npc = QuemFala.Vizinha, modo = "Passeio de Carro", nivel = 3 },
            new LinhaDaTabela { dia = 4, npc = QuemFala.Engenheira, modo = "Planejar a rua", nivel = 4 },
            new LinhaDaTabela { dia = 4, npc = QuemFala.Vizinha, modo = "Pedalada", nivel = 2 },
            new LinhaDaTabela { dia = 4, npc = QuemFala.Guarda, modo = "Sinaleiro", nivel = 4 },
            new LinhaDaTabela { dia = 4, npc = QuemFala.Vizinha, modo = "Passeio de Carro", nivel = 4 },
            new LinhaDaTabela { dia = 5, npc = QuemFala.Engenheira, modo = "Pontes e Passagens", nivel = 5 },
            new LinhaDaTabela { dia = 5, npc = QuemFala.Mecanico, modo = "Oficina", nivel = 5 },
            new LinhaDaTabela { dia = 5, npc = QuemFala.Guarda, modo = "Motorista Mirim", nivel = 3 },
            new LinhaDaTabela { dia = 5, npc = QuemFala.Engenheira, modo = "Planejar a rua", nivel = 5 },
            new LinhaDaTabela { dia = 5, npc = QuemFala.Guarda, modo = "Sinaleiro", nivel = 5 },
            new LinhaDaTabela { dia = 5, npc = QuemFala.Vizinha, modo = "Passeio de Carro", nivel = 5 },
            new LinhaDaTabela { dia = 5, npc = QuemFala.Vizinha, modo = "Pedalada", nivel = 3 },
        };

        static readonly FalaDoNpc[] Npcs =
        {
            new FalaDoNpc { quem = QuemFala.Mae, nome = "Mãe", lugar = "na praça do meio da tenda da Glotec" },
            new FalaDoNpc { quem = QuemFala.Mecanico, nome = "o mecânico Zé", lugar = "na Oficina, à esquerda da praça" },
            new FalaDoNpc { quem = QuemFala.Engenheira, nome = "a engenheira Ana", lugar = "nas Obras da Cidade, à direita da praça" },
            new FalaDoNpc { quem = QuemFala.Guarda, nome = "o guarda Beto", lugar = "na Central de Sinais, no fundo, à esquerda" },
            new FalaDoNpc { quem = QuemFala.Vizinha, nome = "a vizinha Lúcia", lugar = "na Rua Viva, no fundo, à direita" },
        };

        public static void Dados()
        {
            ArtePaleta.GarantirPasta(PastaDosDados);
            ArtePaleta.GarantirPasta("Assets/Resources");

            const string Oficina = "Minigame_Oficina", Obras = "Minigame_Obras", Sinais = "Minigame_Sinais", Carro = "Minigame_RuaViva_Carro", Pedal = "Minigame_RuaViva_Pedalada";
            const string AOf = "Area_Oficina", AOb = "Area_ObrasDaCidade", ASi = "Area_CruzamentoCentral", ARu = "Area_RuaViva";
            const string ObjZe = "Entre na Oficina e ajude o mecânico Zé.", ObjAna = "Entre nas Obras e ajude a engenheira Ana.",
                ObjAnaRua = "Entre nas Obras e planeje as ruas com a engenheira Ana.", ObjBeto = "Entre na Central de Sinais e ajude o guarda Beto.",
                ObjLucia = "Entre na Rua Viva e passeie com a vizinha Lúcia.", ObjLuciaPedal = "Entre na Rua Viva e pedale com a vizinha Lúcia.";

            // ---------------- Etapa 1: depois da enchente
            // Regra dos consertos (2026-12-04): cada missão mostra SÓ o que a criança fez nela, no lugar do mapa onde
            // isso existe de verdade (ver ConsertosDasEtapas e a tabela no CLAUDE.md). Nada de festa antes do fim.
            var d1 = new[]
            {
                Missao("d1_oficina", QuemFala.Mecanico, ObjZe,
                    new[] { "Oi! Eu sou o Zé, voluntário do Glotec. A água entrou na oficina e desmontou tudo.",
                            "Sem veículos, ninguém consegue ir trabalhar nem ir pra escola.",
                            "Me ajuda a montar os primeiros? Entre na oficina!" },
                    "Ficaram ótimos! A bicicleta e a moto já estão no bicicletário, e o carro no estacionamento.",
                    Oficina, -1, "Oficina de Veículos", 1, AOf,
                    "Uma bicicleta e uma moto aparecem no bicicletário da praça da Catedral; um carro aparece no estacionamento.",
                    "Bicicleta, moto e carro de volta"),
                Missao("d1_pontes", QuemFala.Engenheira, ObjAna,
                    new[] { "Que bom que você veio! Eu sou a Ana, voluntária do Glotec. A enchente estragou os caminhos da cidade.",
                            "Tem gente que não consegue atravessar o rio nem passar pelo morro.",
                            "Me ajuda a escolher as obras? Entre na área das Obras!" },
                    "Muito bem! O pessoal já consegue passar. Olha a ponte do lago de pé de novo!",
                    Obras, 0, "Obras da Cidade", 1, AOb,
                    "A Ponte JK, no lago, volta a aparecer.", "A ponte do lago de pé"),
                Missao("d1_motorista", QuemFala.Guarda, ObjBeto,
                    new[] { "Olá! Eu sou o Beto, voluntário do Glotec. Os semáforos da cidade voltaram a ligar.",
                            "Mas antes de liberar o trânsito, eles precisam ser testados.",
                            "Me ajuda a dirigir o carrinho de teste pelo bairro? Entre na Central de Sinais!" },
                    "Tudo testado! O semáforo da Central de Sinais já está de pé.",
                    Sinais, 0, "Motorista Mirim", 1, ASi,
                    "O semáforo caído da Central de Sinais fica de pé.", "Semáforo de pé na Central de Sinais"),
                Missao("d1_passeio", QuemFala.Vizinha, ObjLucia,
                    new[] { "Oi, vizinho! Eu sou a Lúcia, voluntária do Glotec. O parque reabriu!",
                            "Vou levar a família pra passear de carro. Vem com a gente?",
                            "O carro está aqui na Rua Viva. É só entrar!" },
                    "Que passeio bom! O carro da família já está de volta no estacionamento.",
                    Carro, -1, "Rua Viva", 1, ARu,
                    "O carro da família aparece no estacionamento.", "Carro da família no estacionamento"),
            };

            // ---------------- Etapa 2: os caminhos
            var d2 = new[]
            {
                Missao("d2_pontes2", QuemFala.Engenheira, ObjAna,
                    new[] { "Tem gente querendo atravessar o Eixão a pé, mas os carros passam muito rápido.",
                            "Precisamos de um jeito seguro de passar por cima da pista.",
                            "Vamos? Entre nas Obras!" },
                    "Pronto! A passarela sobre o Eixão está de pé. Olha lá!",
                    Obras, 0, "Obras da Cidade", 2, AOb,
                    "Uma passarela aparece por cima do Eixão, ao norte do Eixo.", "Passarela sobre o Eixão"),
                Missao("d2_planejar1", QuemFala.Engenheira, ObjAnaRua,
                    new[] { "Agora é hora de planejar!",
                            "A água abriu um buraco na pista do Eixo, bem na frente da tenda.",
                            "Me ajuda a planejar as ruas? Entre nas Obras!" },
                    "A pista do Eixo na frente da tenda ficou lisinha de novo!",
                    Obras, 1, "Planejar a rua", 1, AOb,
                    "O buraco e o asfalto quebrado da pista do Eixo, em frente à tenda, somem.", "Pista do Eixo consertada"),
                Missao("d2_oficina2", QuemFala.Mecanico, ObjZe,
                    new[] { "Oi de novo! Chegaram mais veículos da enchente pra consertar.",
                            "Um deles é grande e leva muita gente. Outro ajuda quem está doente.",
                            "Bora consertar? Entre na Oficina!" },
                    "Consertados! O ônibus voltou pro Eixo, e a ambulância e o quadriciclo estão na pista perto do estacionamento.",
                    Oficina, -1, "Oficina de Veículos", 2, AOf,
                    "Um ônibus aparece na pista do Eixo; a ambulância e o quadriciclo aparecem parados na pista ao sul do estacionamento.",
                    "Ônibus, ambulância e quadriciclo de volta"),
                Missao("d2_pontes3", QuemFala.Engenheira, ObjAna,
                    new[] { "Quem anda pela calçada do Eixo precisa atravessar o Eixão com segurança.",
                            "Mas a pintura das faixas sumiu com a água.",
                            "Vamos resolver mais obras? Entre nas Obras!" },
                    "As faixas de pedestre do Eixão foram pintadas de novo! Agora dá pra atravessar.",
                    Obras, 0, "Obras da Cidade", 3, AOb,
                    "As faixas de pedestre do Eixão e das pistas do leste aparecem; a calçada passa a atravessar o Eixão por elas.",
                    "Faixas de pedestre do Eixão pintadas"),
                Missao("d2_planejar2", QuemFala.Engenheira, ObjAnaRua,
                    new[] { "A calçada do Eixo, do lado da tenda, ficou cheia de lama e de buracos.",
                            "Quem anda a pé precisa dela! Me ajuda a planejar? Entre nas Obras!" },
                    "A calçada na frente da tenda ficou limpa de novo!",
                    Obras, 1, "Planejar a rua", 2, AOb,
                    "A lama, o buraco e os papéis da calçada do Eixo, em frente à tenda, somem.", "Calçada em frente à tenda consertada"),
                Missao("d2_planejar3", QuemFala.Engenheira, ObjAnaRua,
                    new[] { "As bicicletas também precisam de um caminho no Eixo.",
                            "Vamos planejar mais ruas? Entre nas Obras!" },
                    "Ficou ótimo! Já tem ciclofaixa pintada na pista do Eixo, na frente da tenda.",
                    Obras, 1, "Planejar a rua", 3, AOb,
                    "Na beira da pista norte do Eixo, na frente da tenda, aparece uma ciclofaixa vermelha, ao lado dos carros, com placas.",
                    "Ciclofaixa na pista do Eixo"),
            };

            // ---------------- Etapa 3: os sinais
            var d3 = new[]
            {
                Missao("d3_sinaleiro1", QuemFala.Guarda, ObjBeto,
                    new[] { "Oi! Agora eu preciso de alguém pra cuidar dos semáforos.",
                            "Os semáforos do cruzamento do Eixo com o Eixão caíram. Sem eles, o trânsito vira bagunça.",
                            "Vamos organizar? Entre na Central de Sinais!" },
                    "Os semáforos do cruzamento do Eixo com o Eixão estão de pé e acesos!",
                    Sinais, 1, "Sinaleiro", 1, ASi,
                    "Os semáforos de carros do cruzamento do Eixo com o Eixão ficam de pé e acendem.", "Semáforos do Eixo com o Eixão"),
                Missao("d3_motorista2", QuemFala.Guarda, ObjBeto,
                    new[] { "Os semáforos do outro cruzamento do Eixo, lá no leste, voltaram a ligar.",
                            "Precisamos testar com o carrinho de novo. Vamos? Entre na Central de Sinais!" },
                    "Teste feito! Os semáforos do cruzamento do leste estão de pé.",
                    Sinais, 0, "Motorista Mirim", 2, ASi,
                    "Os semáforos de carros do cruzamento do Eixo com as pistas do leste ficam de pé e acendem.", "Semáforos do cruzamento do leste"),
                Missao("d3_oficina3", QuemFala.Mecanico, ObjZe,
                    new[] { "Os veículos de emergência chegaram pra conserto!",
                            "A cidade precisa deles prontos pra ajudar as pessoas.",
                            "Entre na Oficina!" },
                    "Prontos! A viatura e o caminhão de bombeiros estão na pista, de prontidão.",
                    Oficina, -1, "Oficina de Veículos", 3, AOf,
                    "A viatura e o caminhão de bombeiros aparecem parados na pista ao sul do estacionamento.", "Viatura e caminhão de bombeiros"),
                Missao("d3_sinaleiro2", QuemFala.Guarda, ObjBeto,
                    new[] { "Agora chegam carros pelas duas ruas do cruzamento.",
                            "Os semáforos do Eixão, lá no norte, ainda estão no chão.",
                            "Me ajuda? Entre na Central de Sinais!" },
                    "Os semáforos do Eixão, no norte, estão acesos!",
                    Sinais, 1, "Sinaleiro", 2, ASi,
                    "Os semáforos de carros do cruzamento do Eixão com a pista norte ficam de pé e acendem.", "Semáforos do Eixão, no norte"),
                Missao("d3_pontes4", QuemFala.Engenheira, ObjAna,
                    new[] { "O lago da nossa estação precisa de um jeito de passar por cima da água.",
                            "E tem gente querendo atravessar o morro a pé. Me ajuda? Entre nas Obras!" },
                    "A pontezinha do lago da estação ficou pronta!",
                    Obras, 0, "Obras da Cidade", 4, AOb,
                    "Uma pontezinha aparece por cima do lago da estação das Obras.", "Pontezinha no lago das Obras"),
                Missao("d3_sinaleiro3", QuemFala.Guarda, ObjBeto,
                    new[] { "Agora as pessoas também querem atravessar no cruzamento do Eixo com o Eixão.",
                            "Os semáforos das pessoas, perto das faixas, ainda estão caídos.",
                            "Vamos? Entre na Central de Sinais!" },
                    "Os semáforos de pedestre do Eixão estão acesos, ao lado das faixas!",
                    Sinais, 1, "Sinaleiro", 3, ASi,
                    "Os semáforos de pedestre do cruzamento do Eixo com o Eixão, nas faixas, ficam de pé e acendem.",
                    "Semáforos de pedestre do Eixão"),
                Missao("d3_oficina4", QuemFala.Mecanico, ObjZe,
                    new[] { "Chegou um caminhão grande pra consertar, e um reboque também.",
                            "Eles vão levar o entulho da enchente embora.",
                            "Entre na Oficina!" },
                    "Consertados! O caminhão e o reboque estão prontos na pista.",
                    Oficina, -1, "Oficina de Veículos", 4, AOf,
                    "O caminhão trator com o reboque aparece parado na pista ao sul do estacionamento.", "Caminhão trator e reboque"),
            };

            // ---------------- Etapa 4: as pessoas voltam às ruas
            var d4 = new[]
            {
                Missao("d4_passeio2", QuemFala.Vizinha, ObjLucia,
                    new[] { "Oi! Vou buscar a tia na rodoviária.",
                            "Vem com a gente? O carro está na Rua Viva!" },
                    "A tia chegou! E os ônibus voltaram pra Rodoviária.",
                    Carro, -1, "Rua Viva", 2, ARu,
                    "Os ônibus aparecem na Rodoviária.", "Ônibus de volta na Rodoviária"),
                Missao("d4_pedalada1", QuemFala.Vizinha, ObjLuciaPedal,
                    new[] { "Que dia bonito pra andar de bicicleta no parque!",
                            "Pega a bicicleta e vem pedalar comigo. Entre na Rua Viva!" },
                    "Que passeio! Olha quanta gente pedalando no caminho de bicicleta do Eixo.",
                    Pedal, -1, "Pedalada", 1, ARu,
                    "Ciclistas aparecem no caminho de bicicleta do canteiro do Eixo.", "Gente pedalando no Eixo"),
                Missao("d4_passeio3", QuemFala.Vizinha, ObjLucia,
                    new[] { "Hoje é dia de escola! Vamos levar as crianças.",
                            "E as barreiras da pista do Eixo vão sair: os carros vão voltar a andar!",
                            "Vamos? Entre na Rua Viva!" },
                    "Chegamos na escola! E olha: os carros voltaram a circular, e mais carros chegaram ao estacionamento.",
                    Carro, -1, "Rua Viva", 3, ARu,
                    "Os cavaletes da pista do Eixo somem, os carros voltam a circular e oito carros aparecem no estacionamento.",
                    "Carros circulando de novo", ligaOTransito: true),
                Missao("d4_planejar4", QuemFala.Engenheira, ObjAnaRua,
                    new[] { "Com os carros de volta, eles precisam de um lugar pra ficar parados.",
                            "O estacionamento está cheio de lama! Vamos planejar? Entre nas Obras!" },
                    "O estacionamento ficou limpo!",
                    Obras, 1, "Planejar a rua", 4, AOb,
                    "A lama e o entulho do estacionamento somem.", "Estacionamento limpo"),
                Missao("d4_pedalada2", QuemFala.Vizinha, ObjLuciaPedal,
                    new[] { "Quero ir de bicicleta comprar pão.",
                            "Muita gente quer pedalar também! Vem? Entre na Rua Viva!" },
                    "Pão quentinho! E o bicicletário da Catedral encheu de bicicletas.",
                    Pedal, -1, "Pedalada", 2, ARu,
                    "Mais bicicletas aparecem no bicicletário da praça da Catedral.", "Bicicletas no bicicletário"),
                Missao("d4_sinaleiro4", QuemFala.Guarda, ObjBeto,
                    new[] { "Com tanta gente na rua, o cruzamento do leste ficou cheio!",
                            "Os semáforos das pessoas de lá ainda estão apagados.",
                            "Me ajuda? Entre na Central de Sinais!" },
                    "Deu tudo certo! Os semáforos de pedestre do leste acenderam.",
                    Sinais, 1, "Sinaleiro", 4, ASi,
                    "Os semáforos de pedestre do cruzamento do Eixo com as pistas do leste, nas faixas, ficam de pé e acendem.",
                    "Semáforos de pedestre do leste"),
                Missao("d4_passeio4", QuemFala.Vizinha, ObjLucia,
                    new[] { "Juntei doações pro hospital!",
                            "Vamos levar de carro? Entre na Rua Viva!" },
                    "As doações chegaram! E mais famílias saíram de carro: o estacionamento está enchendo.",
                    Carro, -1, "Rua Viva", 4, ARu,
                    "Dez carros aparecem no meio do estacionamento.", "Mais carros no estacionamento"),
            };

            // ---------------- Etapa 5: a festa da reconstrução (a festa só aparece depois do final)
            var d5 = new[]
            {
                Missao("d5_pontes5", QuemFala.Engenheira, ObjAna,
                    new[] { "A ambulância precisa de caminho livre até o hospital!",
                            "Ainda tem entulho na pista do Eixo. Entre nas Obras!" },
                    "O caminho ficou livre! O entulho saiu da pista do Eixo.",
                    Obras, 0, "Obras da Cidade", 5, AOb,
                    "A barricada de entulho da pista sul do Eixo some, e os carros voltam a passar ali.", "Pista do Eixo livre pra ambulância"),
                Missao("d5_oficina5", QuemFala.Mecanico, ObjZe,
                    new[] { "Chegaram mais veículos pra conserto.",
                            "Uns são pequenos, de duas rodas, e um leva um grupo de pessoas.",
                            "Entre na Oficina!" },
                    "Tudo pronto! A bicicleta elétrica e a motoneta estão no bicicletário, e o micro-ônibus na pista.",
                    Oficina, -1, "Oficina de Veículos", 5, AOf,
                    "A bicicleta elétrica e a motoneta aparecem no bicicletário; o micro-ônibus aparece parado na pista ao sul do estacionamento.",
                    "Bicicleta elétrica, motoneta e micro-ônibus"),
                Missao("d5_motorista3", QuemFala.Guarda, ObjBeto,
                    new[] { "Os semáforos do cruzamento do norte, lá no leste, precisam de um teste.",
                            "O passeio inteiro, do começo ao fim! Entre na Central de Sinais!" },
                    "Teste feito! Os semáforos do cruzamento do norte estão acesos.",
                    Sinais, 0, "Motorista Mirim", 3, ASi,
                    "Os semáforos de carros do cruzamento da pista norte com as pistas do leste ficam de pé e acendem.",
                    "Semáforos do cruzamento do norte"),
                Missao("d5_planejar5", QuemFala.Engenheira, ObjAnaRua,
                    new[] { "Muita gente vai andar a pé perto da Catedral.",
                            "A calçada de lá ainda está cheia de lama. Vamos planejar? Entre nas Obras!" },
                    "A calçada perto da Catedral ficou limpa e segura!",
                    Obras, 1, "Planejar a rua", 5, AOb,
                    "A lama da calçada sul do Eixo, perto da Catedral, some; aparecem pilaretes na beira da pista.",
                    "Calçada perto da Catedral consertada"),
                Missao("d5_sinaleiro5", QuemFala.Guarda, ObjBeto,
                    new[] { "Os semáforos do Eixão, lá no sul, ainda estão caídos.",
                            "E a ambulância precisa passar se alguém precisar. Me ajuda?",
                            "Entre na Central de Sinais!" },
                    "Cruzamento organizado! Os semáforos do Eixão, no sul, estão acesos.",
                    Sinais, 1, "Sinaleiro", 5, ASi,
                    "Os semáforos de carros do cruzamento do Eixão com a pista sul ficam de pé e acendem.", "Semáforos do Eixão, no sul"),
                Missao("d5_passeio5", QuemFala.Vizinha, ObjLucia,
                    new[] { "Vamos de carro com a tia!",
                            "Entre na Rua Viva!" },
                    "Chegamos! E o estacionamento ficou cheio de carros.",
                    Carro, -1, "Rua Viva", 5, ARu,
                    "Dez carros aparecem na fila de baixo do estacionamento.", "Estacionamento cheio"),
                Missao("d5_pedalada3", QuemFala.Vizinha, ObjLuciaPedal,
                    new[] { "Vamos de bicicleta! Tem muito carro no caminho.",
                            "Vamos? Entre na Rua Viva!" },
                    "Chegamos! E as bicicletas azuis voltaram pro bicicletário.",
                    Pedal, -1, "Pedalada", 3, ARu,
                    "As bicicletas azuis aparecem no bicicletário da praça da Catedral.", "Bicicletas azuis no bicicletário"),
            };

            DiaDaCampanha Etapa(int n, string titulo, string[] abre, string[] fecha, MissaoDaCampanha[] missoes)
            {
                var dia = Carregar<DiaDaCampanha>($"{PastaDosDados}/Dia_{n}.asset");
                dia.numero = n; dia.titulo = titulo; dia.falasDaMae = abre; dia.falasDoFim = fecha; dia.missoes = missoes;
                EditorUtility.SetDirty(dia);
                return dia;
            }
            var etapas = new[]
            {
                Etapa(1, "Depois da enchente",
                    new[] { "Que bom que você chegou! A enchente bagunçou a cidade inteira.",
                            "Os voluntários do Glotec estão nas estações da tenda pra reconstruir tudo. Muita gente precisa da sua ajuda.",
                            "Quem tem um ponto de exclamação em cima quer falar com você. Siga as setas no chão!" },
                    new[] { "Você ajudou muita gente! Que orgulho!" }, d1),
                Etapa(2, "Os caminhos",
                    new[] { "Agora começa a etapa 2: os caminhos!",
                            "A água levou pedaços das ruas e das calçadas do Eixo Monumental.",
                            "A engenheira Ana e o mecânico Zé precisam de você. Siga as setas!" },
                    new[] { "Dá pra andar pelo Eixo de novo. Que trabalho bonito!" }, d2),
                Etapa(3, "Os sinais",
                    new[] { "Agora começa a etapa 3: os sinais!",
                            "Os semáforos e as placas do Eixo caíram com a enchente.",
                            "O guarda Beto vai precisar muito de você. O Zé e a Ana também!" },
                    new[] { "Os sinais do Eixo voltaram a funcionar. A cidade está ficando segura!" }, d3),
                Etapa(4, "As pessoas voltam às ruas",
                    new[] { "Agora começa a etapa 4: as pessoas voltam às ruas!",
                            "Com a cidade mais arrumada, todo mundo quer sair de casa.",
                            "A vizinha Lúcia está te chamando. Siga as setas!" },
                    new[] { "As ruas estão cheias de gente de novo. Que alegria!" }, d4),
                Etapa(5, "A festa da reconstrução",
                    new[] { "Agora começa a última etapa: a festa da reconstrução!",
                            "A cidade está quase pronta. Depois desta etapa, vai ter uma festa!",
                            "Os voluntários ainda precisam de você. Siga as setas!" },
                    new[] { "Você ajudou a reconstruir a cidade inteira!" }, d5),
            };

            var d = Carregar<CampanhaDados>(CaminhoDosDados);
            d.dias = etapas;
            d.npcs = Npcs;
            d.objetivoAndarAteAMae = "Ande até a sua mãe (use as setas).";
            d.objetivoFalarComAMae = "Fale com a sua mãe: toque nela ou aperte E.";
            d.objetivoAbrirOAlbum = "Toque no Álbum pra ver a sua figurinha nova!";
            d.falasDoAlbum = new[]
            {
                "Viu só? Cada ajuda que você dá vira uma figurinha nova.",
                "Toque no Álbum, lá no canto de cima, pra ver a sua!",
            };
            d.objetivoFalarCom = "Fale com {0} {1}.";
            d.objetivoVoltarAMae = "Volte até a sua mãe.";
            d.objetivoFalarComAMaeDaFesta = "Fale com a sua mãe.";
            d.objetivoIrAFesta = "Vá até a festa, do outro lado do Eixão, e jogue Corre, Correndo!";
            d.falasDaFesta = new[]
            {
                "A festa da reconstrução começou! É no gramado do outro lado do Eixão, depois da faixa.",
                "E tem um jogo novo lá: Corre, Correndo! Siga as setas!",
            };
            d.objetivoLivre = "Jogue de novo o que quiser!";
            d.falasDaMaeComMissao = new[] { "Ainda tem gente precisando de ajuda!", "Fale com {0} {1}. Siga as setas!" };
            d.falasDoFimDaCampanha = new[]
            {
                "Agora tudo está livre: jogue o que quiser, quando quiser.",
                "E tente conseguir 3 estrelas em tudo!",
            };
            d.falaAntesDaMae = "Calma! Primeiro fale com a sua mãe. Ela está na praça do meio da tenda.";
            d.falaSemMissaoHoje = "Isso a gente vai fazer na próxima etapa!";
            d.falaMissaoAceita = "É só entrar ali! Siga as setas.";
            d.falaJaAjudou = "Obrigado pela ajuda! Quer jogar de novo o que a gente já fez?";
            d.textoConversar = "Conversar (E)";
            d.textoSeguir = "Seguir";
            d.textoVamos = "Vamos!";
            d.textoOuvir = "Ouvir";
            d.textoPular = "Pular tutorial";
            d.textoMoedas = "+{0} moedas!";
            d.textoEtapa = "Etapa {0} de {1}";
            d.textoCidade = "Cidade reconstruída: {0}%";
            d.tituloEtapaConcluida = "Etapa {0} concluída!";
            d.textoReconstruido = "O que foi reconstruído";
            d.textoPalavrasNovas = "Palavras novas";
            d.textoSemPalavras = "Nenhuma palavra nova nesta etapa.";
            d.textoBonus = "+{0} moedas de bônus!";
            d.textoContinuar = "Continuar";
            d.bonusDaEtapa = 30;
            d.falaEtapaFutura = "Isso a gente vai fazer na próxima etapa!";
            d.textoJogarDeNovo = "Jogar de novo";
            d.textoAgoraNao = "Agora não";
            d.objetivoTresEstrelas = "Consiga 3 estrelas em tudo! ({0} de {1} estrelas)";
            d.objetivoTudoCompleto = "Você conseguiu 3 estrelas em tudo! Parabéns!";
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
        }

        static T Carregar<T>(string caminho) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(caminho);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(a, caminho);
            }
            return a;
        }

        static MissaoDaCampanha Missao(string id, QuemFala npc, string objetivo, string[] falas, string agradecimento,
            string cena, int modo, string area, int nivel, string areaDoHub, string conserto, string reconstruido, bool ligaOTransito = false)
        {
            var m = Carregar<MissaoDaCampanha>($"{PastaDosDados}/Missao_{id}.asset");
            m.id = id; m.npc = npc; m.objetivo = objetivo; m.falas = falas; m.agradecimento = agradecimento;
            m.cena = cena; m.modo = modo; m.nomeDaArea = area; m.nivel = nivel; m.areaDoHub = areaDoHub; m.conserto = conserto;
            m.reconstruido = reconstruido; m.ligaOTransito = ligaOTransito;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ no Hub

        static GameObject P(Transform pai, string prefab, Vector3 pos, float rotY = 0f, float escala = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ArteImportador.PastaPrefabs}/{prefab}.prefab");
            if (asset == null) { Debug.LogError("[Campanha] Prefab não encontrado: " + prefab); return new GameObject("FALTOU_" + prefab); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, pai);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(0, rotY, 0);
            go.transform.localScale = Vector3.one * escala;
            return go;
        }

        static void SemSombra(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Onde cada um fica e pra onde olha. A mãe, no mundo (na praça do meio da quadra); os ajudantes, no espaço
        // da área deles (cada área é girada: +Z = o cenário, -Z = de onde o jogador chega), ao lado do portal da área
        // e olhando pra quem chega pela calçada colorida.
        static readonly (QuemFala quem, string prefab, string area, Vector3 pos, Vector3 olhar)[] OndeFicam =
        {
            (QuemFala.Mae, "Personagens/Familia_Mae_Animado", "", new Vector3(64.3f, 0, 5.2f), new Vector3(-.69f, 0, -.73f)),
            (QuemFala.Mecanico, "Personagens/Trabalhador", "Area_Oficina", new Vector3(-4.6f, 0, -1f), Vector3.back),
            (QuemFala.Engenheira, "Personagens/Trabalhadora", "Area_ObrasDaCidade", new Vector3(4.4f, 0, -2.5f), Vector3.back),
            (QuemFala.Guarda, "Personagens/Mini_Homem_3", "Area_CruzamentoCentral", new Vector3(4.4f, 0, -2.5f), Vector3.back),
            (QuemFala.Vizinha, "Personagens/Pedestre_Mulher", "Area_RuaViva", new Vector3(-4.4f, 0, -2.5f), Vector3.back),
        };

        // Do espaço da área pro mundo (no chão).
        static Vector3 NoMundo(string area, Vector3 local)
        {
            if (string.IsNullOrEmpty(area)) return local;
            var t = GameObject.Find(area);
            if (t == null) { Debug.LogError("[Campanha] Área não encontrada: " + area); return local; }
            var p = t.transform.position + t.transform.rotation * local;
            p.y = 0f;
            return p;
        }

        static Vector3 DirecaoNoMundo(string area, Vector3 local)
        {
            var t = string.IsNullOrEmpty(area) ? null : GameObject.Find(area);
            return t == null ? local : t.transform.rotation * local;
        }

        // Chamado pelo HubConstrutor depois do PainelDoHub (precisa do Canvas UI_Hub) e antes dos colisores.
        public static void NoHub()
        {
            var velho = GameObject.Find("Campanha");
            if (velho != null) Object.DestroyImmediate(velho);
            var dados = AssetDatabase.LoadAssetAtPath<CampanhaDados>(CaminhoDosDados);
            if (dados == null) { Dados(); dados = AssetDatabase.LoadAssetAtPath<CampanhaDados>(CaminhoDosDados); }

            var raiz = new GameObject("Campanha").transform;
            var c = raiz.gameObject.AddComponent<CampanhaNoHub>();
            var jogador = Object.FindAnyObjectByType<PlayerMovement>();
            c.jogador = jogador != null ? jogador.transform : null;

            // NPCs
            var npcs = new List<NpcDaCampanha>();
            var grupoNpcs = new GameObject("NPCs").transform;
            grupoNpcs.SetParent(raiz, false);
            foreach (var ondeFica in OndeFicam)
            {
                var o = (ondeFica.quem, ondeFica.prefab, ondeFica.area, pos: NoMundo(ondeFica.area, ondeFica.pos), olhar: DirecaoNoMundo(ondeFica.area, ondeFica.olhar));
                var go = P(grupoNpcs, o.prefab, o.pos, Quaternion.LookRotation(o.olhar).eulerAngles.y);
                go.name = "NPC_" + o.quem;
                var npc = go.AddComponent<NpcDaCampanha>();
                npc.quem = o.quem;
                npc.areaDoHub = o.area;
                npc.olharPadrao = o.olhar.normalized;
                npc.animador = go.GetComponentInChildren<Animator>();
                Bounds b = Medir(go);
                float altura = b.max.y - o.pos.y;
                var col = go.AddComponent<CapsuleCollider>();
                col.radius = .35f; col.height = Mathf.Max(1.2f, altura); col.center = new Vector3(0, col.height / 2f, 0);

                var ex = new GameObject("Exclamacao").transform;
                ex.SetParent(go.transform, false);
                ex.localPosition = new Vector3(0, altura + .75f, 0);
                SemSombra(F.Capsula(ex, "Traco", "Luz_Amarela", new Vector3(0, .22f, 0), new Vector3(.2f, .55f, .2f)));
                SemSombra(F.Esfera(ex, "Ponto", "Luz_Amarela", new Vector3(0, -.28f, 0), Vector3.one * .2f));
                npc.exclamacao = ex;

                if (o.quem == QuemFala.Mae)
                {
                    var seta = new GameObject("Seta_Grande").transform;
                    seta.SetParent(go.transform, false);
                    seta.localPosition = new Vector3(0, altura + 1.9f, 0);
                    SemSombra(F.M(seta, "Ponta", "Cone", "Mostarda", Vector3.zero, new Vector3(.8f, .7f, .8f), new Vector3(180, 0, 0)));
                    SemSombra(F.Cubo(seta, "Haste", "Mostarda", new Vector3(0, .65f, 0), new Vector3(.3f, .7f, .3f)));
                    npc.setaGrande = seta;
                }
                if (o.quem == QuemFala.Guarda)
                {
                    // Quepe de guarda (formas da paleta), em cima da cabeça.
                    var quepe = new GameObject("Quepe").transform;
                    quepe.SetParent(go.transform, false);
                    quepe.localPosition = new Vector3(0, altura - .1f, 0);
                    F.Cilindro(quepe, "Copa", "Petroleo_Escuro", new Vector3(0, .08f, 0), new Vector3(.5f, .08f, .5f));
                    F.Cilindro(quepe, "Faixa", "Branco", new Vector3(0, .02f, 0), new Vector3(.47f, .03f, .47f));
                    F.Cubo(quepe, "Aba", "Grafite", new Vector3(0, -.01f, .24f), new Vector3(.34f, .03f, .2f));
                    F.Esfera(quepe, "Distintivo", "Mostarda", new Vector3(0, .1f, .25f), Vector3.one * .08f);
                }
                npcs.Add(npc);
            }
            c.npcs = npcs.ToArray();

            Consertos(raiz, c);
            Trilha(raiz, c);

            // Partículas e sons
            c.confete = TravessiaConstrutor.Particulas(raiz, "Confete_Do_Conserto", 70, 1.6f, 6f, .18f, 1f, "Mostarda", "Rosa", "Petroleo_Claro", "Laranja", "Verde");
            c.poeira = TravessiaConstrutor.Particulas(raiz, "Poeira_Do_Conserto", 35, 1f, 2.5f, .5f, -.05f, "Cinza_Claro", "Areia");
            c.som = raiz.gameObject.AddComponent<AudioSource>();
            c.som.playOnAwake = false;
            c.somDoConserto = TravessiaConstrutor.Som("Interface/confirmation_003.ogg");
            c.somDasMoedas = TravessiaConstrutor.Som("Efeitos/moeda.wav");
            c.somDaConversa = TravessiaConstrutor.Som("Interface/select_002.ogg");

            Interface(c);
            Debug.Log("[Campanha] Montada no Hub: " + npcs.Count + " NPCs.");
        }

        static Bounds Medir(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // Cada missão do Dia 1 conserta um pedaço do Hub: Antes (estragado) some e Depois (arrumado) aparece.
        static void Consertos(Transform raiz, CampanhaNoHub c)
        {
            var g = new GameObject("Consertos").transform;
            g.SetParent(raiz, false);
            c.consertos = g;
            // "pos" no espaço da área (como os NPCs); o grupo fica alinhado com o mundo.
            Transform Grupo(string id, string area, Vector3 pos, out Transform antes, out Transform depois)
            {
                var t = new GameObject("Conserto_" + id).transform;
                t.SetParent(g, false);
                t.position = NoMundo(area, pos);
                antes = new GameObject("Antes").transform; antes.SetParent(t, false);
                depois = new GameObject("Depois").transform; depois.SetParent(t, false);
                depois.gameObject.SetActive(false);
                return t;
            }
            Transform a, d;

            // Oficina: peças e uma bicicleta tombada na varanda -> bicicleta, moto e carro estacionados.
            Grupo("d1_oficina", "Area_Oficina", new Vector3(5.5f, 0, 2f), out a, out d);
            P(a, "Carros/Bicicleta_Q1", new Vector3(-2.5f, .2f, 0), 30).transform.Rotate(0, 0, 80);
            P(a, "Enchente/Caixa_Aberta", new Vector3(0, 0, .5f), 20);
            P(a, "Enchente/Entulho_De_Concreto", new Vector3(2.5f, 0, 0), 60, .7f);
            P(d, "Carros/Bicicleta_Q1", new Vector3(-3.2f, 0, 0), 180);
            P(d, "Carros/Moto", new Vector3(-1.6f, 0, 0), 180);
            P(d, "Carros/Bicicleta_Azul", new Vector3(1.2f, 0, 0), 180);

            // Obras: cavaletes caídos e placa no chão na beira do lago -> obra organizada.
            Grupo("d1_pontes", "Area_ObrasDaCidade", new Vector3(5f, 0, .6f), out a, out d);
            P(a, "Enchente/Cavalete_Grande_1", new Vector3(0, .2f, 0), 30).transform.Rotate(0, 0, 80);
            P(a, "Enchente/Cavalete_Medio_1", new Vector3(.8f, .2f, -1.2f), 100).transform.Rotate(0, 0, -75);
            P(a, "Enchente/Papeis_Espalhados", new Vector3(-.5f, .02f, -.8f), 0);
            P(d, "Enchente/Cavalete_Grande_1", new Vector3(0, 0, .4f), 90);
            P(d, "Enchente/Cavalete_Grande_1", new Vector3(0, 0, -1.4f), 90);
            P(d, "Props/Sinalizador_Obra", new Vector3(.2f, 0, -2.8f), 90);

            // Cruzamento: semáforo caído -> de pé.
            Grupo("d1_motorista", "Area_CruzamentoCentral", new Vector3(-2.2f, 0, 2f), out a, out d);
            P(a, "Props/Semaforo_Carros", new Vector3(0, .3f, 0), 200).transform.Rotate(0, 0, 82);
            P(d, "Props/Semaforo_Carros", Vector3.zero, 180);

            // Rua Viva: lixo e banco virado na calçada da ciclovia -> banco em pé com flores.
            Grupo("d1_passeio", "Area_RuaViva", new Vector3(-6.5f, 0, -3.5f), out a, out d);
            P(a, "Props/Banco_De_Praca", new Vector3(0, .3f, 0), 90).transform.Rotate(0, 0, 85);
            P(a, "Lixo_Reciclagem/Pilha_De_Lixo", new Vector3(1.2f, 0, -1.2f), 30);
            P(d, "Props/Banco_De_Praca", Vector3.zero, 90);
            P(d, "Natureza/Flores", new Vector3(0, 0, 1.4f), 0, 1.4f);
            P(d, "Natureza/Flores", new Vector3(0, 0, -1.4f), 90, 1.4f);
        }

        // ------------------------------------------------------------------ consertos de todas as missões (2026-12-04)
        // REGRA DOS CONSERTOS: depois de cada missão aparece SÓ o que a criança fez nela, no lugar do mapa onde isso
        // existe de verdade: bicicletas e motos no bicicletário da praça da Catedral; carros no estacionamento; ônibus
        // no Eixo e na Rodoviária; ambulância, viatura e caminhões parados na pista sul (sem trânsito), nunca na
        // calçada; semáforos de carros nos cruzamentos de verdade e os de pedestre só onde há faixa; calçada, pista e
        // estacionamento que as Obras ensinam ficam com a bagunça da enchente até a missão. Nada de festa nas etapas:
        // a festa (com o Corre, Correndo!) é o grupo Festa_Da_Reconstrucao, ligado só depois do final.
        // Esta ferramenta SÓ cria ou refaz os grupos Campanha/Consertos/Conserto_* e a Festa_Da_Reconstrucao. Os objetos
        // da usuária (bicicletas, carros, ônibus, faixas, semáforos, a Ponte JK) não se movem: o componente
        // ObjetosDoConserto só liga e desliga eles no jogo. Na cena salva eles ficam ligados (como ela deixou).
        [MenuItem("Cidade Viva/Campanha/Pôr os consertos de todas as missões no Hub (cena aberta)")]
        public static void ConsertosDasEtapas()
        {
            var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var c = UnityEngine.Object.FindFirstObjectByType<CampanhaNoHub>(FindObjectsInactive.Include);
            if (cena.name != "Hub" || c == null || c.consertos == null) { Debug.LogError("[Campanha] Abra a cena do Hub (com o objeto Campanha/Consertos)."); return; }
            Transform raiz = c.consertos;
            for (int i = raiz.childCount - 1; i >= 0; i--)
                if (raiz.GetChild(i).name.StartsWith("Conserto_")) Undo.DestroyObjectImmediate(raiz.GetChild(i).gameObject);
            foreach (var go in cena.GetRootGameObjects())
                if (go.name == CampanhaNoHub.NomeDaFesta) Undo.DestroyObjectImmediate(go);
            Physics.SyncTransforms();
            var novos = new List<Transform>();
            var avisos = new StringBuilder();
            var raizes = cena.GetRootGameObjects();

            GameObject Achar(string caminho)
            {
                string[] partes = caminho.Split('/');
                foreach (var r in raizes)
                {
                    if (r.name != partes[0]) continue;
                    Transform t = r.transform;
                    for (int k = 1; k < partes.Length && t != null; k++) t = t.Find(partes[k]);
                    if (t != null) return t.gameObject;
                }
                avisos.AppendLine("NÃO ACHEI: " + caminho);
                return null;
            }
            GameObject Carro(string tipo, int n) => Achar(n == 0 ? tipo : $"{tipo} ({n})");
            float Chao(float x, float z)
            {
                float y = 0f; bool achou = false;
                foreach (var h in Physics.RaycastAll(new Vector3(x, 40f, z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                    if (h.point.y < 1.5f && (!achou || h.point.y > y) && h.collider.bounds.size.y < 1.5f) { y = h.point.y; achou = true; }
                return achou ? y : 0.03f;
            }
            Transform Grupo(string id, float x, float z, out Transform antes, out Transform depois, params GameObject[] aparecem)
            {
                var t = new GameObject("Conserto_" + id).transform;
                t.SetParent(raiz, false);
                t.position = new Vector3(x, Chao(x, z), z);
                antes = new GameObject("Antes").transform; antes.SetParent(t, false);
                depois = new GameObject("Depois").transform; depois.SetParent(t, false);
                var lista = new List<GameObject>();
                foreach (var g in aparecem) if (g != null) lista.Add(g);
                if (lista.Count > 0) t.gameObject.AddComponent<ObjetosDoConserto>().aparecem = lista.ToArray();
                novos.Add(t);
                return t;
            }
            ObjetosDoConserto Obj(Transform g) => g.GetComponent<ObjetosDoConserto>() ?? g.gameObject.AddComponent<ObjetosDoConserto>();
            GameObject Q(Transform pai, string prefab, float dx, float dz, float rotY = 0f, float escala = 1f)
            {
                var go = P(pai, prefab, Vector3.zero, rotY, escala);
                Vector3 w = pai.position + new Vector3(dx, 0, dz);
                go.transform.position = new Vector3(w.x, Chao(w.x, w.z), w.z);
                return go;
            }
            // Estruturas das Obras sem os scripts do minigame (só a aparência).
            GameObject Estrutura(Transform pai, string prefab, Vector3 pos, float rotY, Vector3 escala)
            {
                var go = P(pai, prefab, Vector3.zero, rotY, 1f);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(mb);
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true);
                go.transform.position = pos;
                go.transform.localScale = escala;
                return go;
            }
            Material Mat(string nome) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Paleta/Pal_{nome}.mat");
            void Lama(Transform pai, float dx, float dz, float escala = 1f)
            {
                var l = Q(pai, "Enchente/Chao_De_Lama", dx, dz, dx * 37f % 360f, escala);
                l.transform.position += Vector3.up * .015f;
            }
            // Bagunça da cidade (CidadeBaguncada, Faixa_1..4) dentro do retângulo: some com o conserto
            // (2026-12-04: a fala dizia "pista lisinha" e a bagunça da cidade continuava em cima dela).
            Transform bagunca = Achar("Cidade_Baguncada")?.transform;
            void Limpar(Transform g, float x0, float x1, float z0, float z1)
            {
                if (bagunca == null) return;
                var lista = new List<GameObject>(Obj(g).somem);
                foreach (Transform faixa in bagunca)
                    foreach (Transform t in faixa)
                    {
                        var rs = t.GetComponentsInChildren<Renderer>(true);
                        Vector3 c = t.position;
                        if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); c = b.center; }
                        if (c.x >= x0 && c.x <= x1 && c.z >= z0 && c.z <= z1) lista.Add(t.gameObject);
                    }
                Obj(g).somem = lista.ToArray();
                avisos.AppendLine($"{g.name}: {lista.Count} coisas da bagunça somem com o conserto");
            }
            // Semáforos da cidade (feitos pelo EixoFinal): de pé em Ordem_3_No_Lugar, caídos em Caos_3_Tombados.
            Transform dePe = Achar("Area_CruzamentoCentral/Ordem_3_No_Lugar/Semaforos_Da_Cidade")?.transform;
            Transform caidos = Achar("Area_CruzamentoCentral/Caos_3_Tombados/Semaforos_Da_Cidade")?.transform;
            void Semaforos(string id, string cruzamento, bool pedestres)
            {
                var sobe = new List<GameObject>();
                var cai = new List<GameObject>();
                string prefixo = pedestres ? "Semaforo_Pedestres_" + cruzamento : "Semaforo_" + cruzamento + "_";
                bool Serve(string n) => pedestres ? n.StartsWith(prefixo) : n.StartsWith(prefixo) && !n.Contains("Pedestres");
                foreach (Transform t in dePe) if (Serve(t.name) && !t.name.EndsWith("_Caido")) sobe.Add(t.gameObject);
                foreach (Transform t in caidos) if (Serve(t.name) && t.name.EndsWith("_Caido")) cai.Add(t.gameObject);
                Vector3 meio = Vector3.zero;
                foreach (var g in sobe) meio += g.transform.position;
                meio /= Mathf.Max(1, sobe.Count);
                var g2 = Grupo(id, meio.x, meio.z, out _, out _, sobe.ToArray());
                Obj(g2).somem = cai.ToArray();
                if (sobe.Count == 0) avisos.AppendLine($"{id}: nenhum semáforo achado com {prefixo}");
            }
            Transform a, d;

            // ---------------- Etapa 1
            Grupo("d1_oficina", -34f, 66.3f, out a, out d, Achar("Bicicleta_Q1 (6)"), Achar("Bicicleta_Q1 (7)"));
            Q(d, "Carros/Moto", -3.6f, 0f, 0f).transform.position = new Vector3(-37.6f, Chao(-37.6f, 66.28f), 66.28f);
            Grupo("d1_oficina__2", -8.4f, 51.9f, out a, out d, Carro("Carro_Cupe_Branco", 10));
            var ponte = Grupo("d1_pontes", 150f, -82f, out a, out d, Achar("Cidade/Fundo/Ponte_JK_Ao_Fundo"));
            Obj(ponte).distanciaDaCamera = 110f;
            Grupo("d1_motorista", -243f, 194.3f, out a, out d);
            P(a, "Props/Semaforo_Carros", new Vector3(0, .3f, 0), 200).transform.Rotate(0, 0, 82);
            P(d, "Props/Semaforo_Carros", Vector3.zero, 180);
            Grupo("d1_passeio", -11.9f, 51.9f, out a, out d, Carro("Carro_Compacto_Azul", 10));

            // ---------------- Etapa 2
            Grupo("d2_pontes2", -114.7f, 150f, out a, out d);
            Estrutura(d, "Obras/Estrutura_passarela", new Vector3(-114.7f, 0f, 150f), 90f, new Vector3(1f, 1f, 1.35f));
            Obj(raiz.Find("Conserto_d2_pontes2")).distanciaDaCamera = 34f;
            Grupo("d2_planejar1", -245f, 112.5f, out a, out d);
            Q(a, "Enchente/Buraco_No_Chao", 0, 0, 20);
            Q(a, "Enchente/Asfalto_Quebrado", 2.2f, .4f, 60);
            Q(a, "Enchente/Asfalto_Quebrado", -2.4f, -.3f, 150);
            Limpar(raiz.Find("Conserto_d2_planejar1"), -300f, -133f, 108.5f, 118.4f);
            Grupo("d2_oficina2", -30f, 112f, out a, out d, Achar("Cidade/Monumentos/Onibus_Urbano"));
            Grupo("d2_oficina2__2", -43f, -16.6f, out a, out d);
            Q(d, "Carros/Ambulancia", 3f, 0, 270);
            Q(d, "Oficina/Pronto_Quadriciclo", -3.5f, 0, 270);
            Grupo("d2_pontes3", -114.7f, 100f, out a, out d);
            {
                var listras = new List<GameObject>();
                foreach (Transform t in Achar("Cidade/Pintura_Das_Vias").transform)
                {
                    if (!t.name.StartsWith("Listra")) continue;
                    Vector3 q = t.position;
                    var r = t.GetComponentInChildren<Renderer>(true);
                    if (r != null) q = r.bounds.center;
                    bool naPista = (q.x > -130f && q.x < -99.5f) || (q.x > 87.5f && q.x < 116.5f);
                    bool naFaixa = (q.z > 77.5f && q.z < 81f) || (q.z > 119.8f && q.z < 123.2f);
                    if (naPista && naFaixa) listras.Add(t.gameObject);
                }
                Obj(raiz.Find("Conserto_d2_pontes3")).aparecem = listras.ToArray();
                Obj(raiz.Find("Conserto_d2_pontes3")).distanciaDaCamera = 30f;
                if (listras.Count != 64) avisos.AppendLine($"d2_pontes3: achei {listras.Count} listras (esperava 64)");
            }
            Grupo("d2_planejar2", -245f, 121.4f, out a, out d);
            Lama(a, 0, 0, 1.1f); Lama(a, 3f, .3f);
            Q(a, "Enchente/Buraco_No_Chao", -2.6f, .2f, 70, .8f);
            Q(a, "Enchente/Papeis_Espalhados", 1.4f, -.6f, 0);
            Limpar(raiz.Find("Conserto_d2_planejar2"), -300f, -133f, 118.4f, 131f);
            // Ciclofaixa de verdade (2026-12-04; antes era um pedaço vermelho de 16 m no canteiro): na beira da
            // pista norte do Eixo, na frente da tenda, de x -292 a -138, colada no meio-fio (z 116,3 a 118), mão
            // dupla, separada dos carros por linha branca com tachões, com o desenho da bicicleta a cada 14 m.
            // Os carros dessa pista passam em z 115,1 (Rota "Leste_Eixo"). Só aparece depois da missão.
            Grupo("d2_planejar3", -215f, 117.15f, out a, out d);
            {
                const float x0 = -292f, x1 = -138f, zc = 117.15f, y = .02f;
                float meio = (x0 + x1) / 2f, comp = x1 - x0;
                GameObject Pintar(string nome, string cor, float x, float yy, float z, Vector3 tam)
                {
                    var go = F.Cubo(d, nome, cor, Vector3.zero, tam);
                    go.transform.position = new Vector3(x, yy, z);
                    SemSombra(go);
                    return go;
                }
                Pintar("Ciclofaixa_Vermelha", "Vermelho", meio, y, zc, new Vector3(comp, .012f, 1.7f));
                Pintar("Linha_Dos_Carros", "Branco", meio, y + .008f, 116.33f, new Vector3(comp, .012f, .14f));
                for (float x = x0 + 1f; x < x1 - 1f; x += 3f)
                    Pintar("Tracejado_Do_Meio", "Branco", x + .6f, y + .008f, zc, new Vector3(1.2f, .012f, .08f));
                for (float x = x0 + 2f; x < x1; x += 4f)
                {
                    var t = F.Cubo(d, "Tachao", "Mostarda", Vector3.zero, new Vector3(.36f, .08f, .18f));
                    t.transform.position = new Vector3(x, y + .04f, 116.2f);
                }
                for (float x = x0 + 6f; x < x1 - 4f; x += 14f)
                    foreach (float z in new[] { zc + .42f, zc - .42f })
                    {
                        foreach (float dx in new[] { -.36f, .36f })
                        {
                            var r1 = F.Cilindro(d, "Roda", "Branco", Vector3.zero, new Vector3(.5f, .006f, .5f));
                            r1.transform.position = new Vector3(x + dx, y + .01f, z); SemSombra(r1);
                            var r2 = F.Cilindro(d, "Roda_Dentro", "Vermelho", Vector3.zero, new Vector3(.34f, .006f, .34f));
                            r2.transform.position = new Vector3(x + dx, y + .013f, z); SemSombra(r2);
                        }
                        Pintar("Quadro", "Branco", x, y + .016f, z, new Vector3(.72f, .01f, .08f));
                    }
                var placa = P(d, "Props/Placa_Ciclovia", Vector3.zero, 90);
                placa.transform.position = new Vector3(x0 + 1f, Chao(x0 + 1f, 119.2f), 119.2f);
                var placa2 = P(d, "Props/Placa_Ciclovia", Vector3.zero, 270);
                placa2.transform.position = new Vector3(x1 - 1f, Chao(x1 - 1f, 119.2f), 119.2f);
                Obj(raiz.Find("Conserto_d2_planejar3")).distanciaDaCamera = 32f;
            }

            // ---------------- Etapa 3
            Semaforos("d3_sinaleiro1", "Eixo_Eixao", false);
            Semaforos("d3_motorista2", "Eixo_Leste", false);
            Grupo("d3_oficina3", -27f, -16.6f, out a, out d);
            Q(d, "Carros/Viatura_De_Policia", -3f, 0, 270);
            Q(d, "Carros/Caminhao_Bombeiros", 3.5f, 0, 270);
            Semaforos("d3_sinaleiro2", "Norte_Eixao", false);
            Grupo("d3_pontes4", -186.5f, 170f, out a, out d);
            Estrutura(d, "Obras/Estrutura_ponte", new Vector3(-186.5f, 0f, 170f), 90f, new Vector3(.8f, .8f, 1f));
            Semaforos("d3_sinaleiro3", "Eixo_Eixao", true);
            Grupo("d3_oficina4", -10f, -16.6f, out a, out d);
            Q(d, "Oficina/Pronto_Caminhao_Trator", -1.8f, 0, 270, 1.3f);
            Q(d, "Oficina/Pronto_Reboque", 2.2f, 0, 270, 1.3f);

            // ---------------- Etapa 4
            Grupo("d4_passeio2", 0f, 100f, out a, out d, Achar("Cidade/Monumentos/Rodoviaria/Onibus"), Achar("Cidade/Monumentos/Rodoviaria/Onibus_Urbano"));
            Grupo("d4_pedalada1", -215f, 117.15f, out a, out d);
            // Três ciclistas diferentes (2026-12-04: eram três iguais ao menino da criança), pedalando em volta
            // do caminho de bicicleta pintado: cada um na mão direita, um atrás do outro, ninguém atravessa ninguém.
            {
                // Na ciclofaixa da pista norte (d2_planejar3), mão dupla: pro oeste do lado do meio-fio (+z), pro
                // leste do lado dos carros; cada um na sua mão.
                var volta = new[] { F.V(74f, 0, .42f), F.V(-74f, 0, .42f), F.V(-74f, 0, -.42f), F.V(74f, 0, -.42f) };
                var quem = new[] { ("Medica", "Bicicleta_Q1", "Azul"), ("Trabalhador", "Bicicleta_Q2", "Laranja"), ("Idoso", "Bicicleta_Q1", "Verde") };
                for (int i = 0; i < quem.Length; i++)
                {
                    var go = F.Grupo("Ciclista_" + quem[i].Item1);
                    RuaVivaPedaladaConstrutor.Ciclista(go.transform, out var pedalar, quem[i].Item1, quem[i].Item2, .9f, 1f, quem[i].Item3);
                    go.transform.SetParent(d, false);
                    var anda = go.AddComponent<PercorrerCaminho>();
                    anda.pontos = volta;
                    anda.velocidade = 2.2f;
                    anda.comecarComACameraA = 0f;
                    anda.partida = i * 100f;
                    anda.pedalar = pedalar;
                    go.transform.localPosition = volta[0];
                }
            }
            Grupo("d4_passeio3", -300f, 115f, out a, out d);
            Q(a, "Enchente/Cavalete_Grande_1", -2f, 0, 0);
            Q(a, "Enchente/Cavalete_Grande_2", 2f, 0, 0);
            Q(a, "Enchente/Triangulo_De_Sinalizacao", 0, -1.6f, 90);
            {
                var carros = new List<GameObject>();
                for (int n = 11; n <= 14; n++) { carros.Add(Carro("Carro_Cupe_Branco", n)); carros.Add(Carro("Carro_Compacto_Azul", n)); }
                Grupo("d4_passeio3__2", -15f, 54f, out _, out _, carros.ToArray());
            }
            Grupo("d4_planejar4", -15f, 22f, out a, out d);
            Lama(a, 0, 0, 1.4f); Lama(a, 3.5f, .5f, 1.2f); Lama(a, -3.5f, -.4f, 1.2f); Lama(a, 2f, 20f, 1.3f);
            Q(a, "Enchente/Entulho_De_Concreto", -1.5f, 1f, 40);
            Q(a, "Enchente/Papeis_Espalhados", 4f, 19f, 0);
            Limpar(raiz.Find("Conserto_d4_planejar4"), -27f, -3f, 14f, 46f);
            Grupo("d4_pedalada2", -33f, 66.3f, out a, out d,
                Achar("Bicicleta_Q1 (2)"), Achar("Bicicleta_Q1 (3)"), Achar("Bicicleta_Q1 (4)"), Achar("Bicicleta_Q1 (5)"),
                Achar("Bicicleta_Q1 (8)"), Achar("Bicicleta_Q1 (9)"), Achar("Bicicleta_Q1 (10)"), Achar("Bicicleta_Q1 (11)"));
            Semaforos("d4_sinaleiro4", "Eixo_Leste", true);
            {
                var carros = new List<GameObject>();
                for (int n = 5; n <= 9; n++) { carros.Add(Carro("Carro_Cupe_Branco", n)); carros.Add(Carro("Carro_Compacto_Azul", n)); }
                Grupo("d4_passeio4", -15f, 31.7f, out _, out _, carros.ToArray());
            }

            // ---------------- Etapa 5
            var barricada = Grupo("d5_pontes5", -60f, 86f, out a, out d);
            Q(a, "Enchente/Barricada_De_Entulho", 0, -1.8f, 0);
            Q(a, "Enchente/Barricada_De_Entulho", 0, 2f, 0);
            Q(a, "Enchente/Entulho_De_Concreto", 1.5f, 0, 0);
            Obj(barricada).fechaAPista = true;
            Grupo("d5_oficina5", -38f, 66.3f, out a, out d);
            Q(d, "Oficina/Pronto_Bicicleta_Eletrica", 0, 0, 0).transform.position = new Vector3(-36.6f, Chao(-36.6f, 66.28f), 66.28f);
            Q(d, "Oficina/Pronto_Motoneta", 0, 0, 0).transform.position = new Vector3(-38.8f, Chao(-38.8f, 66.28f), 66.28f);
            Grupo("d5_oficina5__2", 8f, -16.6f, out a, out d);
            Q(d, "Carros/Carro_Van", 0, 0, 270, 1.2f);
            Semaforos("d5_motorista3", "Norte_Leste", false);
            Grupo("d5_planejar5", -80f, 78.8f, out a, out d);
            Lama(a, 0, 0, 1.2f); Lama(a, -2.8f, .3f); Lama(a, 2.8f, -.2f);
            foreach (float px in new[] { -4.5f, -1.5f, 1.5f, 4.5f }) Q(d, "Props/Pilarete", px, 1.6f, 0);
            Limpar(raiz.Find("Conserto_d5_planejar5"), -95f, -65f, 74f, 82.5f);
            Semaforos("d5_sinaleiro5", "Sul_Eixao", false);
            {
                var carros = new List<GameObject>();
                for (int n = 0; n <= 4; n++) { carros.Add(Carro("Carro_Cupe_Branco", n)); carros.Add(Carro("Carro_Compacto_Azul", n)); }
                Grupo("d5_passeio5", -15f, 12f, out _, out _, carros.ToArray());
            }
            {
                var azuis = new List<GameObject>();
                foreach (var r in raizes) if (r.name.StartsWith("Bicicleta_Azul")) azuis.Add(r);
                Grupo("d5_pedalada3", -42.6f, 66.3f, out a, out d, azuis.ToArray());
            }

            // Colisor só nas peças novas (Antes e Depois ligados); depois o "Depois" fica desligado (a cena salva mostra
            // a cidade antes dos consertos; o jogo aplica o que o perfil já fez). Objetos da usuária não mudam.
            int cols = 0;
            foreach (Transform t in novos)
            {
                cols += ColisoresDoCenario.Criar(t, new Vector3[0]);
                t.Find("Depois").gameObject.SetActive(false);
                Undo.RegisterCreatedObjectUndo(t.gameObject, "Consertos das missões");
            }
            Festa(avisos);
            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);
            Debug.Log($"[Campanha] {novos.Count} lugares de conserto ({cols} colisores).\n" + avisos);
            File.WriteAllText("Temp/consertos_etapas.txt", $"{novos.Count} lugares, {cols} colisores\n" + avisos, new UTF8Encoding(false));
        }

        // A festa da reconstrução: no gramado do outro lado do Eixão, em volta do círculo e dos bancos que a usuária
        // pôs (centro em -47; 185). Desligada na cena; o jogo liga depois do final. Tem a área do Corre, Correndo!.
        static void Festa(StringBuilder avisos)
        {
            var festa = new GameObject(CampanhaNoHub.NomeDaFesta).transform;
            Undo.RegisterCreatedObjectUndo(festa.gameObject, "Festa");
            Vector3 meio = new Vector3(-47f, 0f, 185f);
            void Mesa(float x, float z, float giro)
            {
                var g = new GameObject("Mesa").transform;
                g.SetParent(festa, false);
                g.position = new Vector3(x, 0f, z);
                g.eulerAngles = new Vector3(0, giro, 0);
                P(g, "Enchente/Mesa_Kenney", Vector3.zero, 0);
                P(g, "Enchente/Cadeira", new Vector3(-1f, 0, 0), 90);
                P(g, "Enchente/Cadeira", new Vector3(1f, 0, 0), -90);
                P(g, "Props/Guarda_Sol_A", new Vector3(0, 0, .1f), 0);
            }
            Mesa(-62f, 178f, 0); Mesa(-62f, 192f, 20); Mesa(-32f, 178f, -15); Mesa(-32f, 192f, 10);
            Mesa(-58f, 205f, 0); Mesa(-36f, 205f, 30);
            P(festa, "Props/Varal", new Vector3(-47f, 0, 203f), 0);
            P(festa, "Props/Varal", new Vector3(-66f, 0, 185f), 90);
            P(festa, "Props/Varal", new Vector3(-28f, 0, 185f), 90);
            P(festa, "Props/Guarda_Sol_B", new Vector3(-54f, 0, 168f), 0);
            P(festa, "Props/Guarda_Sol_B", new Vector3(-40f, 0, 168f), 0);
            // Gente na festa.
            P(festa, "Personagens/Mini_Mulher_2", new Vector3(-52f, 0, 176f), 150);
            P(festa, "Personagens/Mini_Homem_4", new Vector3(-50.6f, 0, 176.4f), 200);
            P(festa, "Personagens/Mini_Mulher_4", new Vector3(-41f, 0, 196f), 30);
            P(festa, "Personagens/Mini_Homem_5", new Vector3(-42.5f, 0, 196.3f), 330);
            P(festa, "Natureza/Cachorro_Caramelo", new Vector3(-44f, 0, 175f), 90);

            // A área do Corre, Correndo! (portal rosa no caminho que vem da calçada até o círculo).
            var area = new GameObject("Area_CorreCorrendo");
            area.transform.SetParent(festa, false);
            area.transform.position = new Vector3(-47.3f, .5f, 150f);
            var gatilho = area.AddComponent<BoxCollider>();
            gatilho.isTrigger = true;
            gatilho.size = new Vector3(2.6f, 2f, 2.6f);
            var at = area.AddComponent<AreaTrigger>();
            at.areaName = CampanhaNoHub.NomeDoCorre;
            at.cenaDoMinigame = "Minigame_CorreCorrendo";
            var visual = new GameObject("Visual").transform;
            visual.SetParent(area.transform, false);
            visual.localPosition = new Vector3(0, -.5f, 0);
            F.Cilindro(visual, "Marcador_Borda", "Branco", new Vector3(0, .32f, 0), new Vector3(3.1f, .04f, 3.1f));
            F.Cilindro(visual, "Marcador", "Rosa", new Vector3(0, .33f, 0), new Vector3(2.6f, .05f, 2.6f));
            foreach (float x in new[] { -3.1f, 3.1f })
            {
                F.Caixa(visual, "Pilar", "Rosa", x, 0, 2.2f, .7f, 7.2f, .7f);
                F.Caixa(visual, "Pilar_Base", "Branco_Concreto", x, 0, 2.2f, 1f, .5f, 1f);
            }
            F.Caixa(visual, "Viga", "Rosa", 0, 7.1f, 2.2f, 7.6f, 1.6f, .8f);
            F.Caixa(visual, "Viga_Borda", "Branco", 0, 6.95f, 2.2f, 7.9f, .15f, .9f);
            foreach (float lado in new[] { -1f, 1f })
            {
                var canvasGo = new GameObject("Nome", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                canvasGo.transform.SetParent(visual, false);
                canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
                var rt = canvasGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(700f, 140f);
                rt.localScale = Vector3.one * .01f;
                rt.localPosition = new Vector3(0, 7.9f, 2.2f + lado * .43f);
                rt.localEulerAngles = new Vector3(0, lado < 0 ? 0f : 180f, 0);
                var tx = new GameObject("Texto", typeof(RectTransform), typeof(Text));
                tx.transform.SetParent(canvasGo.transform, false);
                var trt = tx.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
                var t = tx.GetComponent<Text>();
                t.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fontes/LilitaOne-Regular.ttf");
                t.fontSize = 64; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.text = "Corre, Correndo!";
            }
            ColisoresDoCenario.Criar(festa, new[] { area.transform.position });
            festa.gameObject.SetActive(false);
        }

        static void Trilha(Transform raiz, CampanhaNoHub c)
        {

            // Seta no chão: um "V" amarelo achatado, apontando pra +Z.
            var seta = new GameObject("Modelo_Seta_Da_Trilha").transform;
            seta.SetParent(raiz, false);
            foreach (float lado in new[] { -1f, 1f })
            {
                var braco = F.Cubo(seta, "Braco", "Luz_Amarela", new Vector3(lado * .22f, 0, -.05f), new Vector3(.16f, .04f, .75f), new Vector3(0, -lado * 40f, 0));
                SemSombra(braco);
            }
            seta.gameObject.SetActive(false);
            c.modeloDaSeta = seta.gameObject;
        }

        // Grade do mapa pra trilha de setas (A* no jogo). Roda DEPOIS dos colisores do cenário: cada célula de
        // 0,6 m é livre se a cápsula do jogador (raio 0,45) cabe ali. Os consertos entram com Antes e Depois
        // ligados (fica livre só o que é livre nos dois).
        public static void AssarGrade() => AssarGrade(Rect.MinMaxRect(24f, -32f, 100f, 38f));

        // Com outro retângulo (x, z): usado pelo "Atualizar depois de editar à mão", que alarga a grade até cobrir
        // as áreas e os NPCs onde a usuária os pôs.
        public static void AssarGrade(Rect zona)
        {
            var c = Object.FindAnyObjectByType<CampanhaNoHub>();
            if (c == null) return;
            var trocados = new List<GameObject>();
            foreach (Transform t in c.consertos.GetComponentsInChildren<Transform>(true))
                if ((t.name == "Antes" || t.name == "Depois") && !t.gameObject.activeSelf) { t.gameObject.SetActive(true); trocados.Add(t.gameObject); }
            // O mesmo com o caos e a ordem das áreas (Ordem_*, Arrumado): o que aparece quando a área se arruma
            // também tem colisor, e a trilha tem de desviar dele em qualquer estado.
            foreach (var area in Object.FindObjectsByType<AreaTrigger>(FindObjectsInactive.Exclude))
                foreach (Transform t in area.transform)
                    if ((t.name.StartsWith("Ordem_") || t.name.StartsWith("Caos") || t.name == "Arrumado") && !t.gameObject.activeSelf)
                    { t.gameObject.SetActive(true); trocados.Add(t.gameObject); }
            // A festa (ligada só depois do final) também entra: a trilha desvia das mesas.
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == CampanhaNoHub.NomeDaFesta && !go.activeSelf) { go.SetActive(true); trocados.Add(go); }
            // Pelas caixas (bounds) de cada colisor, sem a física do editor (que só registra colisor novo depois):
            // célula bloqueada se a caixa, alargada pelo raio do jogador, cobre o centro dela na altura do corpo.
            const float passo = .6f, r = .65f, baixo = .35f, cima = 1.85f; // r: raio do jogador (0,5) + folga
            // Só a zona da superquadra (onde ficam os NPCs e as áreas) e a calçada até o Eixo Monumental.
            var origem = zona.min;
            int lx = Mathf.CeilToInt(zona.width / passo), lz = Mathf.CeilToInt(zona.height / passo);
            var livre = new byte[lx * lz];
            for (int i = 0; i < livre.Length; i++) livre[i] = 1;
            foreach (Collider col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (!col.enabled || col.isTrigger || col is CharacterController) continue;
                // As paredes da beira (as antigas, do EixoFinal) não contam: no jogo quem manda é o LimitesDoEixo.
                if (col.transform.parent != null && col.transform.parent.name == "Paredes") continue;
                Bounds b = col.bounds;
                if (b.max.y < baixo || b.min.y > cima) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - r - origem.x) / passo)), x1 = Mathf.Min(lx - 1, Mathf.CeilToInt((b.max.x + r - origem.x) / passo));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - r - origem.y) / passo)), z1 = Mathf.Min(lz - 1, Mathf.CeilToInt((b.max.z + r - origem.y) / passo));
                bool redondo = col is CapsuleCollider || col is SphereCollider;
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = origem.x + x * passo, pz = origem.y + z * passo;
                        float dx = Mathf.Max(b.min.x - px, 0f, px - b.max.x), dz = Mathf.Max(b.min.z - pz, 0f, pz - b.max.z);
                        if (redondo)
                        {
                            float raio = Mathf.Max(b.extents.x, b.extents.z) + r;
                            if ((px - b.center.x) * (px - b.center.x) + (pz - b.center.z) * (pz - b.center.z) > raio * raio) continue;
                        }
                        else if (col is BoxCollider caixa)
                        {
                            // Caixa girada (banco, poste e prédio de lado): testa no espaço dela, não pela caixa alinhada
                            // aos eixos, que fica bem maior que a coisa.
                            Vector3 l = caixa.transform.InverseTransformPoint(new Vector3(px, b.center.y, pz)) - caixa.center;
                            Vector3 esc = caixa.transform.lossyScale;
                            float fx = Mathf.Abs(l.x * esc.x) - Mathf.Abs(caixa.size.x * esc.x) / 2f;
                            float fz = Mathf.Abs(l.z * esc.z) - Mathf.Abs(caixa.size.z * esc.z) / 2f;
                            if (fx > r || fz > r) continue;
                        }
                        else if (dx > r || dz > r) continue;
                        livre[z * lx + x] = 0;
                    }
            }
            // Os marcadores das áreas também ficam fora da trilha (raio 2 m + a folga): seguindo as setas pra outro
            // lugar, a criança não pisa numa área sem querer. Quando o destino é a área, a trilha chega na borda e o
            // último trecho vai reto até o marcador.
            foreach (var area in Object.FindObjectsByType<AreaTrigger>(FindObjectsInactive.Exclude))
            {
                Vector3 p = area.transform.position;
                float raio = 2f + r;
                for (int z = 0; z < lz; z++)
                    for (int x = 0; x < lx; x++)
                    {
                        float px = origem.x + x * passo - p.x, pz = origem.y + z * passo - p.z;
                        if (px * px + pz * pz <= raio * raio) livre[z * lx + x] = 0;
                    }
            }
            int livres = 0;
            foreach (byte v in livre) livres += v;
            foreach (var go in trocados) go.SetActive(false);
            c.livre = livre; c.largura = lx; c.altura = lz; c.origemDaGrade = origem; c.passoDaGrade = passo;
            EditorUtility.SetDirty(c);
            Debug.Log($"[Campanha] Grade da trilha: {lx}x{lz}, {livres} células livres.");
        }

        static void Interface(CampanhaNoHub c)
        {
            var canvas = GameObject.Find("UI_Hub").transform;
            RectTransform Ancorar(Component comp, Vector2 ancora)
            {
                var rt = (RectTransform)comp.transform;
                rt.anchorMin = rt.anchorMax = ancora;
                return rt;
            }

            // Objetivo fixo no alto (entre o painel do perfil e o Álbum).
            var barra = Imagem("Objetivo_Da_Campanha", canvas, arredondado, C("Petroleo_Escuro", .93f), new Vector2(0, -62), new Vector2(740, 96));
            Ancorar(barra, new Vector2(.5f, 1));
            // A faixa de baixo fica na cor da área do objetivo (a mesma da calçada, do portal e do mapa).
            c.faixaDoObjetivo = Imagem("Borda", barra.transform, arredondado, C("Mostarda"), new Vector2(0, -41), new Vector2(712, 16));
            c.areasDasCores = System.Array.ConvertAll(HubConstrutor.CoresDasAreas, x => x.objeto);
            c.coresDasAreas = System.Array.ConvertAll(HubConstrutor.CoresDasAreas, x => C(x.cor));
            c.corSemArea = C("Branco");
            var texto = Texto("Texto", barra.transform, "Objetivo", 32, C("Branco"), new Vector2(0, 4), new Vector2(700, 80));
            texto.resizeTextForBestFit = true; texto.resizeTextMinSize = 24; texto.resizeTextMaxSize = 32;
            c.barraDoObjetivo = barra.gameObject;
            c.textoDoObjetivo = texto;

            // Conversa: balão grande embaixo, com o nome de quem fala, Ouvir e Seguir.
            var painel = Imagem("Conversa_Da_Campanha", canvas, arredondado, C("Branco", .97f), new Vector2(0, 210), new Vector2(1560, 340), true);
            Ancorar(painel, new Vector2(.5f, 0));
            var etiqueta = Imagem("Etiqueta", painel.transform, arredondado, C("Petroleo"), new Vector2(-520, 165), new Vector2(480, 76));
            c.nomeDeQuemFala = Texto("Nome", etiqueta.transform, "Mãe", 36, C("Branco"), Vector2.zero, new Vector2(450, 66));
            c.nomeDeQuemFala.resizeTextForBestFit = true; c.nomeDeQuemFala.resizeTextMinSize = 26; c.nomeDeQuemFala.resizeTextMaxSize = 36;
            c.textoDaFala = Texto("Fala", painel.transform, "...", 44, C("Grafite"), new Vector2(-150, -10), new Vector2(1160, 250), FontStyle.Normal);
            c.textoDaFala.alignment = TextAnchor.MiddleLeft;
            c.textoDaFala.resizeTextForBestFit = true; c.textoDaFala.resizeTextMinSize = 32; c.textoDaFala.resizeTextMaxSize = 44;
            c.botaoOuvir = Botao("Botao_Ouvir_Da_Conversa", painel.transform, "Ouvir", "Petroleo_Claro", new Vector2(600, 70), new Vector2(250, 100), 36);
            c.botaoSeguir = Botao("Botao_Seguir_Da_Conversa", painel.transform, "Seguir", "Laranja", new Vector2(600, -75), new Vector2(290, 116), 42);
            c.textoDoSeguir = c.botaoSeguir.transform.Find("Frente/Texto").GetComponent<Text>();
            c.painelDaConversa = painel.gameObject;

            c.botaoConversar = Botao("Botao_Conversar", canvas, "Conversar (E)", "Laranja", new Vector2(0, 210), new Vector2(460, 120), 42);
            Ancorar(c.botaoConversar, new Vector2(.5f, 0));

            // "Ir", à direita da barra do objetivo: leva pra perto de quem a criança precisa encontrar.
            c.botaoIr = Botao("Botao_Ir", barra.transform, "Ir", "Laranja", new Vector2(460, 4), new Vector2(150, 92), 46);

            c.botaoPular = Botao("Botao_Pular_Tutorial", canvas, "Pular tutorial", "Cinza", new Vector2(-200, 130), new Vector2(340, 96), 34);
            Ancorar(c.botaoPular, new Vector2(1, 0));

            // Seta pro Álbum (tutorial): à esquerda do botão, apontando pra ele.
            var seta = Imagem("Seta_Do_Album", canvas, S("ui_seta_voltar"), C("Mostarda"), new Vector2(-300, -78), new Vector2(110, 110));
            var rtSeta = Ancorar(seta, new Vector2(1, 1));
            rtSeta.localEulerAngles = new Vector3(0, 0, 180);
            c.setaDoAlbum = rtSeta;

            var moedas = Imagem("Moedas_Ganhas", canvas, arredondado, C("Mostarda"), new Vector2(-410, -178), new Vector2(360, 96));
            Ancorar(moedas, new Vector2(1, 1));
            c.textoDasMoedas = Texto("Texto", moedas.transform, "+10 moedas!", 42, C("Branco"), Vector2.zero, new Vector2(340, 86));
            c.avisoDasMoedas = moedas.gameObject;

            var dica = canvas.Find("Dica_Do_Olhar");
            c.dicaDoOlhar = dica != null ? dica.gameObject : null;
        }

        // ------------------------------------------------------------------ documento das falas

        static string NomeDoModo(MissaoDaCampanha m)
        {
            switch (m.cena)
            {
                case "Minigame_Oficina": return "Oficina";
                case "Minigame_Obras": return m.modo == 1 ? "Planejar a rua" : "Pontes e Passagens";
                case "Minigame_Sinais": return m.modo == 1 ? "Sinaleiro" : "Motorista Mirim";
                case "Minigame_RuaViva_Carro": return "Passeio de Carro";
                case "Minigame_RuaViva_Pedalada": return "Pedalada";
            }
            return m.cena;
        }

        static string DocumentoDasFalas(CampanhaDados d)
        {
            var sb = new StringBuilder();
            void L(string s = "") => sb.AppendLine(s);
            void Lista(IEnumerable<string> falas) { foreach (var f in falas) L($"- \"{f}\""); }
            L("# Falas da campanha \"As 5 etapas da reconstrução\"");
            L();
            L($"Gerado pelo `CampanhaConstrutor` (menu **Cidade Viva > Campanha > Gerar o documento das falas**) em {System.DateTime.Now:dd/MM/yyyy}. Pra a coordenação revisar.");
            L();
            L("**Regra das falas:** os personagens só dão o motivo da missão. Nenhuma fala explica um verbete nem resume uma definição: quem ensina o verbete é o cartão, com a definição copiada do glossário. Frases curtas, pra crianças de 6 a 9 anos. **Nada aqui vem do glossário.**");
            L();
            L("## Personagens");
            L();
            foreach (var n in d.npcs) L($"- **{n.nome}** ({n.lugar})");
            L();
            L("## Tutorial dos controles (logo depois da abertura, antes da mãe)");
            L();
            L("Cada passo mostra o desenho do que apertar; quando a criança faz, aparece o parabéns. \"Pular tutorial\" pula tudo.");
            L($"- {TutorialDosControles.TituloAndar} \"{TutorialDosControles.TextoAndar}\" -> \"{TutorialDosControles.Parabens[0]}\"");
            L($"- {TutorialDosControles.TituloOlhar} \"{TutorialDosControles.TextoOlhar}\" (no celular: \"{TutorialDosControles.TextoOlharToque}\") -> \"{TutorialDosControles.Parabens[1]}\"");
            L($"- {TutorialDosControles.TituloZoom} \"{TutorialDosControles.TextoZoom}\" (não aparece no celular) -> \"{TutorialDosControles.Parabens[2]}\"");
            L($"- {TutorialDosControles.TituloBotoes} (cada um com o botão \"{TutorialDosControles.TextoEntendi}\"):");
            foreach (var f in new[] { TutorialDosControles.TextoObjetivo, TutorialDosControles.TextoMapa, TutorialDosControles.TextoAlbum, TutorialDosControles.TextoLoja, TutorialDosControles.TextoConversar, TutorialDosControles.TextoPular })
                L($"  - \"{f}\"");
            L($"- Fim: \"{TutorialDosControles.TextoFim}\" (botão \"{TutorialDosControles.TextoVamos}\")");
            L();
            L("## Tutorial (Etapa 1, com a mãe)");
            L();
            L($"- Objetivo 1: \"{d.objetivoAndarAteAMae}\"");
            L($"- Objetivo 2: \"{d.objetivoFalarComAMae}\"");
            L("- A mãe abre a Etapa 1 (falas abaixo). Depois, a trilha de setas leva ao primeiro ajudante.");
            L("- Depois da primeira missão, a mãe fala do Álbum:");
            Lista(d.falasDoAlbum);
            L($"- Objetivo: \"{d.objetivoAbrirOAlbum}\"");
            L($"- Botão: \"{d.textoPular}\"");
            L();
            foreach (var dia in d.dias)
            {
                L($"## Etapa {dia.numero}: {dia.titulo}");
                L();
                L("**A mãe abre a etapa:**");
                Lista(dia.falasDaMae);
                L();
                foreach (var m in dia.missoes)
                {
                    L($"### {d.NomeDe(m.npc)} ({NomeDoModo(m)}, nível {m.nivel})");
                    L();
                    L($"- Objetivo no alto da tela: \"{m.objetivo}\"");
                    L("- Conversa:");
                    foreach (var f in m.falas) L($"  - \"{f}\"");
                    L($"- Agradecimento (na volta): \"{m.agradecimento}\"");
                    L($"- O que se conserta no Hub: {m.conserto}");
                    L($"- Na tela de fim de etapa (\"{d.textoReconstruido}\"): \"{m.reconstruido}\"");
                    if (m.ligaOTransito) L("- Depois desta missão os carros voltam a circular no Eixo.");
                    L();
                }
                L($"**Tela de fim de etapa:** \"{string.Format(d.tituloEtapaConcluida, dia.numero)}\", com \"{d.textoReconstruido}\" (a lista acima), \"{d.textoPalavrasNovas}\" (as figurinhas ganhas na etapa; se nenhuma: \"{d.textoSemPalavras}\"), \"{string.Format(d.textoBonus, d.bonusDaEtapa)}\" e o botão \"{d.textoContinuar}\".");
                L();
                L("**Depois, a mãe fecha a etapa" + (dia.numero < d.dias.Length ? " (e logo abre a próxima):**" : " e leva ao final 3D:**"));
                Lista(dia.falasDoFim);
                L();
            }
            L("## Frases gerais");
            L();
            L($"- Ajudante, antes de falar com a mãe: \"{d.falaAntesDaMae}\"");
            L($"- Ajudante, sem missão nesta etapa: \"{d.falaSemMissaoHoje}\"");
            L($"- Nível de uma etapa futura, na tela de níveis: \"<nome>: \"{d.falaEtapaFutura}\"\"");
            L($"- Ajudante, missão já aceita: \"{d.falaMissaoAceita}\"");
            L($"- Ajudante, já ajudou: \"{d.falaJaAjudou}\" (botões \"{d.textoJogarDeNovo}\", que abre a tela de níveis, e \"{d.textoAgoraNao}\")");
            L($"- Mãe, quando ainda há missão: {string.Join(" / ", d.falasDaMaeComMissao.Select(f => "\"" + f + "\""))} ({{0}} = quem, {{1}} = onde)");
            L($"- Mãe, no fim da última etapa (antes do final): {string.Join(" / ", d.falasDoFimDaCampanha.Select(f => "\"" + f + "\""))}");
            L($"- Objetivos: \"{d.objetivoFalarCom}\" / \"{d.objetivoVoltarAMae}\" / \"{d.objetivoLivre}\"");
            L($"- Depois do final: \"{d.objetivoTresEstrelas}\" ({{0}} de {{1}} estrelas); com tudo: \"{d.objetivoTudoCompleto}\"");
            L($"- Barra no alto: \"{d.textoEtapa}  •  {d.textoCidade}\" (sobe a cada missão feita; todas = 100%)");
            L($"- Botões: \"{d.textoConversar}\", \"{d.textoOuvir}\", \"{d.textoSeguir}\", \"{d.textoVamos}\"; moedas: \"{d.textoMoedas}\"");
            L();
            L("A Etapa 5 termina no final 3D. Não há relógio nem espera: a próxima etapa abre assim que a anterior termina.");
            return sb.ToString();
        }
    }
}
