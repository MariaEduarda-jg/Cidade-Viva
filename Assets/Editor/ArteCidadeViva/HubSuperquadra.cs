using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using M = CidadeViva.EditorArte.MapaDoHubConstrutor;

namespace CidadeViva.EditorArte
{
    // Zona da superquadra do Hub, refeita em 2026-11-30 a partir da referência Docs/Referencias/plano_praca_fiel.png
    // (a usuária e a coordenadora acharam a versão da praça com anel de blocos bagunçada). A regra: um lugar limpo
    // no meio e um caminho claro até cada jogo, sem nada no caminho, parecendo superquadra de verdade.
    //
    //   - GRAMADO CENTRAL redondo (Centro), com a mãe e 2 bancos; o jogador começa nele. Nada de chafariz, poste
    //     ou placa no meio.
    //   - 4 CALÇADAS cinza, com uma faixa no meio na cor do jogo, do gramado até cada área (a verde passa por
    //     baixo do bloco do norte, no vão entre os pilotis). Nada em cima delas.
    //   - 8 BLOCOS sobre pilotis espalhados de forma irregular, longe do centro; a VIA de carro entra uma vez só,
    //     pelo Eixinho, e faz um ANEL por dentro da quadra; ESTACIONAMENTO pequeno junto do anel; muito gramado e
    //     árvores (fora das calçadas e das linhas de vista do gramado pros portais).
    //   - Escola Classe (noroeste do anel) e parquinho (sudeste), cada um num canto, longe das calçadas.
    //   - As 4 áreas, com um PORTAL alto na cor delas no fim da calçada e o NPC ao lado: Rua Viva (verde) no ponto
    //     de ônibus do Eixinho, a noroeste; Central de Sinais (amarelo) no cruzamento da tesourinha, a oeste;
    //     Obras (azul) na beira do lago, a leste; Oficina (laranja) no comércio local, ao sul.
    //
    // Medidas: Centro (62; 3), gramado de 6,5 m de raio. Eixinho L em x de 17,5 a 25,5; ciclovia e calçada até
    // 30,5; quadra até o lago (x = 96,5). Anel em x = 45 e 80, z = -11,8 e 20,3 (4 m). Comércio ao sul de z = -24,5.
    // ALTURAS DO CHÃO (cada camada na sua, senão a placa de vídeo pisca entre as duas): grama 0, vias 0,01,
    // calçada cinza 0,05, faixa colorida 0,065, borda do gramado 0,07, gramado central 0,08.
    public static partial class HubConstrutor
    {
        public static readonly Vector3 Centro = new Vector3(62f, 0f, 3f);
        const float RaioDoGramado = 6.5f;

        // Cor de cada área: a mesma no marcador, na calçada, no portal, no mapa e na barra do objetivo.
        public static readonly (string objeto, string nome, string cor, string corClara)[] CoresDasAreas =
        {
            ("Area_Oficina", "Oficina", "Laranja", "Areia"),
            ("Area_ObrasDaCidade", "Obras da Cidade", "Azul", "Azul_Claro"),
            ("Area_CruzamentoCentral", "Central de Sinais", "Mostarda", "Mostarda_Clara"),
            ("Area_RuaViva", "Rua Viva", "Verde_Vivo", "Verde_Claro"),
        };

        public static string CorDaArea(string objeto)
        {
            foreach (var c in CoresDasAreas) if (c.objeto == objeto) return c.cor;
            return "Petroleo_Claro";
        }

        // Os 4 portais (no fim de cada calçada, 2,5 m antes do marcador) e o caminho de cada calçada.
        static readonly Vector3 PortalRuaViva = new Vector3(34.5f, 0, 33f);
        static readonly Vector3 PortalSinais = new Vector3(34.5f, 0, -1.5f);
        static readonly Vector3 PortalObras = new Vector3(91.5f, 0, 3f);
        static readonly Vector3 PortalOficina = new Vector3(62f, 0, -24f);
        static readonly Vector3 CantoDaCalcadaVerde = new Vector3(58.5f, 0, 33f);

        // Blocos: posição, giro, comprimento (escala x do bloco de 30,6 m), fundo (escala z do bloco de 12,4 m) e
        // se tira o saguão (o do norte tem a calçada verde passando no vão do meio dos pilotis).
        static readonly (Vector3 pos, float giro, float comprimento, float fundo, bool semSaguao)[] Blocos =
        {
            (new Vector3(59.25f, 0, 26.5f), 180f, .8f, .65f, true),   // norte: a calçada verde passa por baixo
            (new Vector3(82f, 0, 27f), 180f, .5f, .65f, false),       // nordeste
            (new Vector3(36f, 0, 14.5f), 90f, .5f, .65f, false),      // oeste, entre a Rua Viva e a Central de Sinais
            (new Vector3(72.5f, 0, 11.5f), -90f, .38f, .55f, false),  // dentro do anel, a leste
            (new Vector3(89.5f, 0, 14f), -90f, .5f, .65f, false),       // leste, perto do lago
            (new Vector3(89f, 0, -9f), -90f, .4f, .65f, false),       // sudeste, perto do lago
            (new Vector3(74f, 0, -19.5f), 0f, .55f, .65f, false),     // sul, a leste da calçada laranja
            (new Vector3(49f, 0, -20.5f), 0f, .55f, .55f, false),       // sul, a oeste da calçada laranja
        };

        // Por onde o jogador anda. Os lados são o meio das paredes invisíveis (múltiplos de 0,5 m).
        static readonly Rect[] Caminhavel =
        {
            Rect.MinMaxRect(26.5f, -30f, 98f, 36f),   // superquadra, varanda do comércio e beira do lago
            Rect.MinMaxRect(62f, 36f, 66f, 82f),      // calçada da Esplanada, da quadra até o Eixo Monumental
            Rect.MinMaxRect(-75f, 82f, 178f, 118f),   // Eixo Monumental (gramado e pistas), da Torre de TV ao Congresso
            Rect.MinMaxRect(170f, 118f, 262f, 128f),  // passeio que contorna o Congresso pelo norte
            Rect.MinMaxRect(212f, 72f, 262f, 128f),   // Praça dos Três Poderes
        };

        // ------------------------------------------------------------------ chão (as duas zonas)

        static void Chao(Transform cidade)
        {
            var chao = F.Grupo("Chao", cidade).transform;
            F.Plano(chao, "Gramado_Externo", "Verde_Claro", F.V(80, -.03f, 30), 900f, 900f)
                .GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ArtePaleta.GarantirMaterial("Azul");
            ArtePaleta.GarantirMaterial("Azul_Claro");
            ArtePaleta.GarantirMaterial("Verde_Vivo");

            // Lago Paranoá: a leste da superquadra e da Praça dos Três Poderes; ao sul, entre a Asa Sul e o Lago Sul.
            var lago = F.Grupo("Lago_Paranoa", chao).transform;
            Caixa(lago, "Agua", "Agua", 98.5f, -45f, 420f, 48f, -.02f, .03f, M.Agua);
            Caixa(lago, "Agua", "Agua", 100f, -260f, 200f, -45f, -.02f, .03f, M.Agua);
            Caixa(lago, "Agua", "Agua", 200f, -60f, 420f, -45f, -.02f, .03f, M.Agua);
            Caixa(lago, "Agua", "Agua", 275f, 48f, 420f, 320f, -.02f, .03f, M.Agua);
            Caixa(lago, "Margem", "Areia", 96.5f, -45f, 98.5f, 46f, -.01f, .03f, M.Hex("E9DDB5"));
            Caixa(lago, "Margem", "Areia", 98f, -100f, 100f, -45f, -.01f, .03f, M.Hex("E9DDB5"));

            // Eixão e Eixinhos. A ciclovia e a calçada do Eixinho se interrompem na entrada da quadra.
            Via(chao, "Eixao", -6f, -100f, 6f, 175f);
            Caixa(chao, "Eixao_Canteiro", "Verde", -.6f, -100f, .6f, 88f, -.02f, .06f);
            Caixa(chao, "Eixao_Canteiro", "Verde", -.6f, 112f, .6f, 175f, -.02f, .06f);
            Via(chao, "Eixinho_W", -24f, -100f, -16f, 82f);
            Via(chao, "Eixinho_L", 17.5f, -100f, 25.5f, 82f);
            foreach (var (z0, z1) in new[] { (-100f, -14.8f), (-8.8f, 82f) })
            {
                Caixa(chao, "Meio_Fio", "Cinza_Claro", 25.5f, z0, 26.5f, z1, 0f, .1f);
                Caixa(chao, "Ciclovia", "Terracota", 26.5f, z0, 28.7f, z1, 0f, .06f, M.Ciclovia);
                Caixa(chao, "Calcada_Do_Eixinho", "Cinza_Claro", 28.7f, z0, 30.5f, z1, 0f, .08f, M.Calcada);
            }
            Caixa(chao, "Calcada_Do_Ponto", "Cinza_Claro", 12.5f, 22f, 16f, 44f, 0f, .08f, M.Calcada);
            // Rua de serviço da entrequadra, atrás do comércio local, e a varanda das lojas.
            Via(chao, "Rua_Da_Entrequadra", 25.5f, -46f, 96.5f, -40f);
            Caixa(chao, "Varanda_Do_Comercio", "Cinza_Claro", 28.7f, -30.5f, 96.5f, -24.5f, 0f, .08f, M.Calcada);
            Tesourinha(chao);

            // A quadra: gramado, a via (entrada única pelo Eixinho e o anel por dentro), o estacionamento,
            // o gramado central e as calçadas.
            Caixa(chao, "Grama_Da_Quadra", "Verde", 30.5f, -24.5f, 96.5f, 36f, -.03f, .03f, M.Grama);
            Via(chao, "Via_Da_Quadra_Entrada", 25.5f, -14.8f, 43f, -8.8f);
            Via(chao, "Via_Da_Quadra_Anel_Oeste", 43f, -13.8f, 47f, 22.3f);
            Via(chao, "Via_Da_Quadra_Anel_Leste", 78f, -13.8f, 82f, 22.3f);
            Via(chao, "Via_Da_Quadra_Anel_Norte", 43f, 18.3f, 82f, 22.3f);
            Via(chao, "Via_Da_Quadra_Anel_Sul", 43f, -13.8f, 82f, -9.8f);
            Via(chao, "Estacionamento", 44f, -16.6f, 54f, -13.8f);
            Calcadas(chao);

            // Zona monumental.
            Caixa(chao, "Eixo_Gramado", "Verde", -75f, 90f, 178f, 110f, -.025f, .03f, M.Grama);
            Via(chao, "Eixo_Pista_Sul", -75f, 82f, 178f, 90f);
            Via(chao, "Eixo_Pista_Norte", -75f, 110f, 178f, 118f);
            Caixa(chao, "Praca_Dos_Tres_Poderes_Piso", "Branco_Concreto", 212f, 72f, 262f, 128f, 0f, .05f, M.Calcada);
            Caixa(chao, "Passeio_Do_Congresso_Piso", "Cinza_Claro", 170f, 118f, 212f, 128f, 0f, .05f, M.Calcada);
            Caixa(chao, "Esplanada_Piso", "Cinza_Claro", 92f, 76f, 170f, 82f, 0f, .05f, M.Calcada);
            Caixa(chao, "Esplanada_Piso", "Cinza_Claro", 92f, 118f, 168f, 124f, 0f, .05f, M.Calcada);
        }

        // Gramado central e as 4 calçadas (cinza de 3,6 m com a faixa de 1,2 m na cor do jogo). As calçadas saem do
        // centro e o gramado fica por cima (mais alto): de fora, elas começam na borda dele.
        static void Calcadas(Transform chao)
        {
            var g = F.Grupo("Calcadas_Da_Quadra", chao).transform;
            var c = Centro;
            Calcada(g, "Verde_Vivo", "Rua_Viva", c, CantoDaCalcadaVerde, PortalRuaViva);
            Calcada(g, "Mostarda", "Central_De_Sinais", c, PortalSinais);
            Calcada(g, "Azul", "Obras", c, PortalObras);
            Calcada(g, "Laranja", "Oficina", c, PortalOficina);
            // Calçada da Esplanada: sai do canto da calçada verde e vai reta até o Eixo Monumental, entre o Museu e a Catedral.
            Calcada(g, null, "Ligacao_Da_Esplanada", CantoDaCalcadaVerde, new Vector3(64f, 0, 37f));
            Caixa(g, "Calcada_Da_Esplanada", "Branco_Concreto", 62f, 36f, 66f, 82f, 0f, .06f, M.Hex("FFFFFF"));
            foreach (float x in new[] { 61.8f, 66.2f })
                Caixa(g, "Calcada_Da_Esplanada_Borda", "Petroleo", x - .2f, 36f, x + .2f, 82f, 0f, .07f);

            var borda = F.Cilindro(g, "Gramado_Central_Borda", "Cinza_Claro", F.V(c.x, .035f, c.z), F.V(RaioDoGramado * 2f + .8f, .07f, RaioDoGramado * 2f + .8f));
            var gramado = F.Cilindro(g, "Gramado_Central", "Verde_Claro", F.V(c.x, .04f, c.z), F.V(RaioDoGramado * 2f, .08f, RaioDoGramado * 2f));
            foreach (var r in new[] { borda, gramado }) r.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            M.Circ(c.x, c.z, RaioDoGramado + .4f, M.Calcada);
            M.Circ(c.x, c.z, RaioDoGramado, M.Hex("D6EAB4"));
        }

        // Uma calçada por pontos: trechos retos, piso cinza e (com cor) a faixa no meio. Juntas redondas.
        static void Calcada(Transform pai, string cor, string nome, params Vector3[] pontos)
        {
            const float largura = 3.6f, faixa = 1.2f;
            for (int i = 1; i < pontos.Length; i++)
            {
                Vector3 a = pontos[i - 1], b = pontos[i];
                Vector3 meio = (a + b) / 2f;
                float comprimento = Vector3.Distance(a, b);
                float giro = Quaternion.LookRotation(b - a).eulerAngles.y;
                var piso = F.Cubo(pai, "Calcada_" + nome, "Cinza_Claro", F.V(meio.x, .025f, meio.z), F.V(largura, .05f, comprimento), F.V(0, giro, 0));
                piso.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                M.Linha(M.Calcada, largura, V2(a), V2(b));
                if (cor != null)
                {
                    var cf = F.Cubo(pai, "Calcada_" + nome + "_Cor", cor, F.V(meio.x, .0325f, meio.z), F.V(faixa, .065f, comprimento), F.V(0, giro, 0));
                    cf.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    M.Linha(ArtePaleta.Cor(cor), 2.2f, V2(a), V2(b));
                }
                if (i < pontos.Length - 1)
                {
                    F.Cilindro(pai, "Calcada_" + nome + "_Junta", "Cinza_Claro", F.V(b.x, .025f, b.z), F.V(largura, .05f, largura))
                        .GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (cor != null)
                        F.Cilindro(pai, "Calcada_" + nome + "_Junta_Cor", cor, F.V(b.x, .0325f, b.z), F.V(faixa, .065f, faixa))
                            .GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        // Tesourinha: a alça em laço que liga o Eixinho à passagem por baixo do Eixão, no cruzamento da Central de
        // Sinais (simplificada: sem desnível).
        static void Tesourinha(Transform chao)
        {
            var t = F.Grupo("Tesourinha", chao).transform;
            var centro = new Vector3(10.4f, 0, 4f);
            const float raio = 4.2f;
            const int pedacos = 24;
            for (int i = 0; i < pedacos; i++)
            {
                float a = i * Mathf.PI * 2f / pedacos;
                var p = centro + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * raio;
                var go = F.Cubo(t, "Asfalto_Da_Alca", "Asfalto", F.V(p.x, -.005f, p.z), F.V(3f, .04f, 2f * Mathf.PI * raio / pedacos + .25f), F.V(0, -a * Mathf.Rad2Deg, 0));
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Via(t, "Via_Transversal", 14.6f, 1f, 17.5f, 7f);
            Caixa(t, "Asfalto_Da_Passagem", "Asfalto", 6f, 2.5f, 6.4f, 5.5f, -.005f, .04f);
            Caixa(t, "Passagem_Sob_O_Eixao", "Petroleo_Escuro", -6f, 2.5f, 6f, 5.5f, .012f, .01f, M.Hex("5B6670"));
            M.Anel(centro.x, centro.z, raio, 3f, M.Via);
        }

        static void Pinturas(Transform cidade)
        {
            var p = F.Grupo("Pintura_Das_Vias", cidade).transform;
            void Traco(float x, float z, float lx, float lz) => F.Cubo(p, "Traco", "Branco", F.V(x, .016f, z), F.V(lx, .012f, lz));
            for (float z = -98f; z <= 173f; z += 4f)
            {
                if (z > 80f && z < 120f) continue;
                Traco(-3f, z, .16f, 1.6f); Traco(3f, z, .16f, 1.6f);
                if (z < 80f) Traco(-20f, z, .16f, 1.6f);
                if (z < 80f && (z < -2f || z > 10f)) Traco(21.5f, z, .16f, 1.6f);
            }
            for (float x = -73f; x <= 176f; x += 4f)
            {
                if (x > -22f && x < 26f) continue;
                Traco(x, 86f, 1.6f, .16f); Traco(x, 114f, 1.6f, .16f);
            }
            for (float x = 29f; x <= 95f; x += 4f) Traco(x, -43f, 1.6f, .16f);
            for (float z = -98f; z <= 80f; z += 1.75f)
                if (z < -15.5f || z > -8f) F.Cubo(p, "Ciclovia_Tracejado", "Branco", F.V(27.6f, .066f, z), F.V(.1f, .01f, .9f));
            // Faixas de pedestre da Central de Sinais: atravessando o Eixinho dos dois lados da via transversal.
            foreach (float z in new[] { -.3f, 8.3f })
                for (int i = 0; i < 8; i++)
                    F.Cubo(p, "Listra", "Branco", F.V(18.4f + i * .9f, .018f, z), F.V(.45f, .014f, 2.2f));
            Traco(23.5f, -1.9f, 3.6f, .3f); Traco(19.5f, 9.9f, 3.6f, .3f);
            // Vagas do estacionamento.
            foreach (float x in new[] { 44.2f, 49f, 53.8f }) Traco(x, -15.2f, .12f, 2.6f);
            foreach (var r in p.GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ a quadra

        static void Superquadra(Transform cidade)
        {
            var q = F.Grupo("Superquadra", cidade).transform;
            var c = Centro;

            foreach (var b in Blocos) Bloco(q, b.pos, b.giro, b.comprimento, b.fundo, b.semSaguao);

            // Os 4 portais, no fim de cada calçada, virados pro gramado central.
            Portal(q, PortalRuaViva, -90f, "Verde_Vivo", "Rua Viva");
            Portal(q, PortalSinais, -90f, "Mostarda", "Central de Sinais");
            Portal(q, PortalObras, 90f, "Azul", "Obras da Cidade");
            Portal(q, PortalOficina, 180f, "Laranja", "Oficina");

            // No gramado central só 2 bancos (a mãe fica nele, montada pela campanha).
            foreach (float graus in new[] { 135f, 315f })
            {
                float a = graus * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var banco = P(q, "Props/Banco_De_Praca", c + dir * 4.6f + Vector3.up * .08f, 0);
                banco.transform.rotation = Quaternion.LookRotation(-dir);
            }

            // Escola Classe (dentro do anel, a noroeste) e parquinho (a sudeste), longe das calçadas.
            var escola = P(q, "Predios/Escola", F.V(51.5f, 0, 12f), 90, .7f);
            M.RetGirado(escola.transform.position + new Vector3(.6f, 0, 0), new Vector2(10.4f, 6.7f), 90, M.Escola);
            Parquinho(q, F.V(73.5f, 0, -5.5f), .85f);

            // Estacionamento pequeno junto do anel (os carros só ficam aqui e nas vias).
            P(q, "Carros/Carro_SUV", F.V(46.6f, .02f, -15.2f), 90);
            P(q, "Carros/Carro_Compacto_Azul", F.V(51.4f, .02f, -15.2f), -90);

            Arvores(q);

            // Calçada da Esplanada: placa no começo e árvores do lado da Catedral.
            PlacaDeLugar(q, F.V(68.6f, 0, 39f), 0f, "Esplanada dos Ministérios", "Siga reto até o Eixo Monumental");
            string[] fileira = { "Arvore_Comum_1", "Arvore_Comum_2", "Arvore_Simples_Grande" };
            int k = 0;
            for (float z = 44f; z <= 79f; z += 7f)
                P(q, "Natureza/" + fileira[k++ % fileira.Length], F.V(68.6f, 0, z), z * 3f, .85f);

            // Trânsito parado nas vias.
            P(q, "Carros/Carro_Sedan", F.V(3f, .02f, -22f), 0);
            P(q, "Carros/Onibus", F.V(-3f, .02f, 34f), 180);
            P(q, "Carros/Carro_Taxi", F.V(3f, .02f, 58f), 0);
            P(q, "Carros/Carro_Hatch", F.V(-3f, .02f, -60f), 180);
            P(q, "Carros/Carro_Van", F.V(-18f, .02f, 10f), 180);
            P(q, "Carros/Carro_Picape", F.V(50f, .02f, -43.5f), 90);
            P(q, "Carros/Carro_Hatch", F.V(80f, .02f, 12f), 0);
        }

        // Muitas árvores no gramado, sorteadas com semente fixa, longe das calçadas, das vias, dos prédios e das
        // linhas de vista do gramado central pros 4 portais (dali se veem todos).
        static void Arvores(Transform q)
        {
            var c = Centro;
            var linhas = new List<(Vector3 a, Vector3 b, float folga)>
            {
                (c, CantoDaCalcadaVerde, 3.2f), (CantoDaCalcadaVerde, PortalRuaViva, 3.2f), (c, PortalRuaViva, 3.2f),
                (c, PortalSinais, 3.2f), (c, PortalObras, 3.2f), (c, PortalOficina, 3.2f), (CantoDaCalcadaVerde, new Vector3(64f, 0, 37f), 3f),
                (new Vector3(64f, 0, 37f), new Vector3(64f, 0, 82f), 3f),
            };
            var proibidos = new List<Rect>
            {
                Rect.MinMaxRect(42f, -14.8f, 48f, 23.3f), Rect.MinMaxRect(77f, -14.8f, 83f, 23.3f),   // anel oeste e leste (via + 1 m)
                Rect.MinMaxRect(42f, 17.3f, 83f, 23.3f), Rect.MinMaxRect(42f, -14.8f, 83f, -8.8f),    // anel norte e sul
                Rect.MinMaxRect(24f, -16f, 44f, -7.6f), Rect.MinMaxRect(43f, -17.6f, 55f, -12.8f),    // entrada e estacionamento
                Rect.MinMaxRect(47f, 5.8f, 56f, 18.2f), Rect.MinMaxRect(68.5f, -10f, 78.5f, -1f),     // escola e parquinho
                Rect.MinMaxRect(24f, 26f, 39f, 38f), Rect.MinMaxRect(24f, -8f, 37f, 6f),              // cenário da Rua Viva e da Central de Sinais
                Rect.MinMaxRect(88f, -4f, 99f, 9f), Rect.MinMaxRect(55f, -32f, 69f, -22f),            // cenário das Obras e da Oficina
                Rect.MinMaxRect(24f, -100f, 31f, 100f), Rect.MinMaxRect(34.5f, 50f, 61.5f, 78f),       // Eixinho e o Museu
                Rect.MinMaxRect(73.5f, 59f, 90.5f, 78f), Rect.MinMaxRect(94f, 46f, 200f, 100f),       // a Catedral e os ministérios
                Rect.MinMaxRect(65.5f, 36f, 72f, 82f),                                                 // placa e fileira de árvores da Esplanada
            };
            foreach (var b in Blocos)
            {
                var r = Quaternion.Euler(0, b.giro, 0);
                Vector3 meio = b.pos + r * new Vector3(0, 0, -.9f * b.fundo);
                Vector3 ext = r * new Vector3(15.3f * b.comprimento + .8f, 0, 6.2f * b.fundo + .8f);
                proibidos.Add(Rect.MinMaxRect(meio.x - Mathf.Abs(ext.x), meio.z - Mathf.Abs(ext.z), meio.x + Mathf.Abs(ext.x), meio.z + Mathf.Abs(ext.z)));
            }

            bool Livre(Vector3 p)
            {
                if (Vector3.Distance(new Vector3(p.x, 0, p.z), c) < RaioDoGramado + 4f) return false;
                foreach (var r in proibidos) if (r.Contains(new Vector2(p.x, p.z))) return false;
                foreach (var l in linhas)
                {
                    Vector2 a = V2(l.a), b = V2(l.b), x = V2(p);
                    Vector2 ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(x - a, ab) / ab.sqrMagnitude);
                    if ((x - (a + ab * t)).magnitude < l.folga) return false;
                }
                return true;
            }

            string[] tipos = { "Arvore_Comum_1", "Arvore_Comum_2", "Arvore_Comum_3", "Arvore_Simples_Grande", "Arvore_Betula", "Arvore_Simples_Pequena" };
            var sorteio = new System.Random(23);
            int n = 0;
            // Dentro da quadra e, depois, a faixa de gramado entre a quadra e o Museu e a Catedral.
            for (float z = -22f; z <= 48f; z += 4.2f)
                for (float x = 32f; x <= 95f; x += 4.4f)
                {
                    var p = new Vector3(x + (float)(sorteio.NextDouble() - .5) * 2.4f, 0, z + (float)(sorteio.NextDouble() - .5) * 2.4f);
                    if (sorteio.NextDouble() < .15 || !Livre(p)) continue;
                    P(q, "Natureza/" + tipos[sorteio.Next(tipos.Length)], p, sorteio.Next(360), .75f + (float)sorteio.NextDouble() * .3f);
                    n++;
                }
            Debug.Log($"[Hub] Árvores na superquadra: {n}");
        }

        // Bloco da superquadra sobre pilotis (pilotis de 2,4 m: a criança passa por baixo). Colisores próprios: o
        // corpo (só acima dos pilotis, pra câmera não ficar dentro), os pilares, o saguão e a caixa de escada.
        static void Bloco(Transform pai, Vector3 pos, float giro, float comprimento, float fundo, bool semSaguao)
        {
            var b = P(pai, "Predios/Brasilia_Bloco_Superquadra", pos, giro);
            b.transform.localScale = new Vector3(comprimento, .85f, fundo);
            var corpo = b.AddComponent<BoxCollider>();
            corpo.center = new Vector3(0, 9f, -.9f);
            corpo.size = new Vector3(30.6f, 12.4f, 12.4f);
            foreach (Transform t in b.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Pilotis") t.gameObject.AddComponent<CapsuleCollider>();
                else if (t.name == "Saguao" && semSaguao) t.gameObject.SetActive(false);
                else if (t.name == "Saguao" || t.name == "Caixa_De_Escada") t.gameObject.AddComponent<BoxCollider>();
            }
            M.RetGirado(pos + Quaternion.Euler(0, giro, 0) * new Vector3(0, 0, -.9f * fundo), new Vector2(30.6f * comprimento, 12.4f * fundo), giro, M.Bloco);
        }

        // Portal alto (7,5 m) na cor da área, com o nome dos dois lados. "giro" = pra onde fica a área (0 = norte).
        static void Portal(Transform pai, Vector3 pos, float giro, string cor, string nome)
        {
            var g = F.Grupo("Portal_" + nome.Replace(' ', '_'), pai, pos, F.V(0, giro, 0)).transform;
            foreach (float x in new[] { -3.1f, 3.1f })
            {
                F.Caixa(g, "Pilar", cor, x, 0, 0, .7f, 7.2f, .7f);
                F.Caixa(g, "Pilar_Base", "Branco_Concreto", x, 0, 0, 1f, .5f, 1f);
            }
            F.Caixa(g, "Viga", cor, 0, 7.1f, 0, 7.6f, 1.6f, .8f);
            F.Caixa(g, "Viga_Borda", "Branco", 0, 6.95f, 0, 7.9f, .15f, .9f);
            F.Esfera(g, "Bola", cor, F.V(0, 9.2f, 0), Vector3.one * .9f);
            foreach (float lado in new[] { -1f, 1f })
                Letras(g, nome, F.V(0, 7.9f, lado * .43f), lado < 0 ? 0f : 180f, 7f, 1.4f, 64);
            var r = Quaternion.Euler(0, giro, 0);
            M.Linha(ArtePaleta.Cor(cor), 1.4f, V2(pos + r * new Vector3(-3.1f, 0, 0)), V2(pos + r * new Vector3(3.1f, 0, 0)));
        }

        static Vector2 V2(Vector3 v) => new Vector2(v.x, v.z);

        // Texto branco num Canvas de mundo, virado pra quem está no -Z local (rotY 0) ou no +Z (rotY 180).
        static void Letras(Transform pai, string texto, Vector3 pos, float rotY, float largura, float altura, int tamanho)
        {
            var canvasGo = new GameObject("Nome", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(pai, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(largura * 100f, altura * 100f);
            rt.localScale = Vector3.one * .01f;
            rt.localPosition = pos;
            rt.localEulerAngles = F.V(0, rotY, 0);
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(canvasGo.transform, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var t = go.GetComponent<Text>();
            var fonte = AssetDatabase.LoadAssetAtPath<Font>(MenuConstrutor.CaminhoDaFonteNegrito);
            t.font = fonte != null ? fonte : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = texto; t.fontSize = tamanho; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 30; t.resizeTextMaxSize = tamanho;
            t.raycastTarget = false;
            var contorno = go.AddComponent<Outline>();
            contorno.effectColor = new Color(0, 0, 0, .35f);
            contorno.effectDistance = new Vector2(3, -3);
        }

        // Parquinho: caixa de areia, escorregador, balanço e gangorra (formas da paleta).
        static void Parquinho(Transform pai, Vector3 centro, float escala)
        {
            var g = F.Grupo("Parquinho", pai, centro).transform;
            g.localScale = Vector3.one * escala;
            F.Caixa(g, "Areia_Do_Parquinho", "Areia", 0, 0, 0, 9f, .12f, 7f);
            foreach (float x in new[] { -4.6f, 4.6f })
                F.Caixa(g, "Borda", "Terracota", x, 0, 0, .25f, .25f, 7.2f);
            foreach (float z in new[] { -3.6f, 3.6f })
                F.Caixa(g, "Borda", "Terracota", 0, 0, z, 9.4f, .25f, .25f);
            foreach (float x in new[] { -3.3f, -2.3f })
                foreach (float z in new[] { 1.4f, 2.4f })
                    F.Cilindro(g, "Escorregador_Pe", "Petroleo", F.V(x, .9f, z), F.V(.12f, 1.8f, .12f));
            F.Caixa(g, "Escorregador_Topo", "Mostarda", -2.8f, 1.7f, 1.9f, 1.2f, .12f, 1.2f);
            F.Cubo(g, "Escorregador_Rampa", "Vermelho", F.V(-2.8f, .95f, -.15f), F.V(.9f, .08f, 3.2f), F.V(-30, 0, 0));
            foreach (float x in new[] { .6f, 3.8f })
            {
                F.Barra(g, "Balanco_Perna", "Petroleo_Claro", F.V(x, .1f, .9f), F.V(x, 2.3f, 2f), .14f);
                F.Barra(g, "Balanco_Perna", "Petroleo_Claro", F.V(x, .1f, 3.1f), F.V(x, 2.3f, 2f), .14f);
            }
            F.Barra(g, "Balanco_Travessa", "Petroleo_Claro", F.V(.6f, 2.3f, 2f), F.V(3.8f, 2.3f, 2f), .14f);
            foreach (float x in new[] { 1.5f, 2.9f })
            {
                F.Barra(g, "Balanco_Corrente", "Cinza_Escuro", F.V(x - .25f, 2.3f, 2f), F.V(x - .25f, .55f, 2f), .03f);
                F.Barra(g, "Balanco_Corrente", "Cinza_Escuro", F.V(x + .25f, 2.3f, 2f), F.V(x + .25f, .55f, 2f), .03f);
                F.Caixa(g, "Balanco_Assento", "Laranja", x, .5f, 2f, .65f, .06f, .3f);
            }
            F.Caixa(g, "Gangorra_Base", "Petroleo", 1.8f, 0, -2f, .3f, .45f, .3f);
            F.Cubo(g, "Gangorra_Tabua", "Rosa", F.V(1.8f, .45f, -2f), F.V(3.4f, .08f, .35f), F.V(0, 0, 8));
            M.Ret(centro.x - 4.6f * escala, centro.z - 3.6f * escala, centro.x + 4.6f * escala, centro.z + 3.6f * escala, M.Hex("EBD9A6"));
        }

        // Comércio local, ao sul da quadra: uma fileira de lojas de frente pro norte (pra varanda), com a rua de
        // serviço atrás. A oficina é a loja maior, no fim da calçada laranja (montada pela própria área).
        static void ComercioLocal(Transform cidade)
        {
            var c = F.Grupo("Comercio_Local", cidade).transform;
            void Loja(string prefab, float x, float largura, float fundo)
            {
                float z = -30.5f - fundo / 2f + .3f;
                P(c, "Predios/" + prefab, F.V(x, .08f, z), 0);
                M.Ret(x - largura / 2f, z - fundo / 2f, x + largura / 2f, z + fundo / 2f, M.Comercio);
            }
            Loja("Comercio_B", 33.5f, 5.8f, 5.6f);
            Loja("Predio_Comercial_Loja", 41.2f, 8.4f, 8.5f);
            Loja("Comercio_A", 48.8f, 5.4f, 5.6f);
            Loja("Padaria", 75.5f, 7.2f, 7.3f);
            Loja("Comercio_E", 85.2f, 9.8f, 6f);
            M.Ret(54.7f, -38.5f, 69.3f, -30.5f, M.Comercio); // a oficina
            foreach (float x in new[] { 45f, 80f, 92f })
                P(c, "Props/PosteKK", F.V(x, .08f, -25.2f), 0);
            P(c, "Props/Banco", F.V(82f, .08f, -29f), 0);
            P(c, "Props/Lixeira_De_Rua", F.V(73.6f, .08f, -29.3f), 0);
            P(c, "Personagens/Idoso", F.V(79.6f, .08f, -28f), 200);
            P(c, "Natureza/Cachorro_Pug", F.V(80.6f, .08f, -27.6f), 160);
            P(c, "Personagens/Mini_Mulher_1", F.V(44.5f, .08f, -28f), 170, .9f);
        }

        // Fundo: outras superquadras (as da Asa Sul do outro lado do Eixão e as do sul), o Lago Sul e a Ponte JK.
        static void Fundo(Transform cidade)
        {
            var f = F.Grupo("Fundo", cidade).transform;
            foreach (var (pos, giro) in new[] { (F.V(-42f, 0, 40f), 90f), (F.V(-42f, 0, 2f), 90f), (F.V(-42f, 0, -36f), 90f),
                                               (F.V(-72f, 0, 22f), 90f), (F.V(-72f, 0, -18f), 90f), (F.V(48f, 0, -62f), 0f), (F.V(82f, 0, -66f), 0f) })
            {
                P(f, "Predios/Brasilia_Bloco_Superquadra", pos, giro);
                M.RetGirado(pos, new Vector2(30.6f, 12.4f), giro, M.Bloco);
            }
            var sorteio = new System.Random(11);
            string[] arvores = { "Arvore_Comum_1", "Arvore_Comum_2", "Arvore_Simples_Grande", "Arvore_Betula" };
            for (int i = 0; i < 26; i++)
            {
                var pos = i < 14 ? F.V(-30f - (float)sorteio.NextDouble() * 55f, 0, -80f + (float)sorteio.NextDouble() * 150f)
                                 : F.V(35f + (float)sorteio.NextDouble() * 60f, 0, -50f - (float)sorteio.NextDouble() * 43f);
                if (Mathf.Abs(pos.x + 42f) < 8f || Mathf.Abs(pos.x + 72f) < 8f) pos.x -= 12f;
                if (pos.z > -72f && pos.z < -54f) pos.z -= 22f;
                P(f, "Natureza/" + arvores[sorteio.Next(arvores.Length)], pos, sorteio.Next(360), .9f);
            }

            // Ponte JK ao fundo, atravessando o lago da Asa Sul até o Lago Sul (a mesma das Obras, bem maior).
            var jk = P(f, "Obras/Ponte_JK", F.V(150f, 0, -82f), 90);
            jk.name = "Ponte_JK_Ao_Fundo";
            jk.transform.localScale = new Vector3(2.4f, 5f, 7f); // 100 m de comprimento, 16 m de largura
            M.Linha(M.Hex("F4F4F4"), 4f, new Vector2(100f, -82f), new Vector2(200f, -82f));
            foreach (float x in new[] { 125f, 150f, 175f }) M.Anel(x, -82f, 8f, 1.6f, M.Hex("FFFFFF"));
            // Lago Sul: a outra margem, com árvores.
            Caixa(f, "Margem_Do_Lago_Sul", "Areia", 200f, -62f, 330f, -60f, -.01f, .03f);
            for (int i = 0; i < 14; i++)
                P(f, "Natureza/" + arvores[i % arvores.Length], F.V(206f + i * 8.5f, 0, -68f - (i % 3) * 7f), i * 40, 1.2f);
        }
    }
}
