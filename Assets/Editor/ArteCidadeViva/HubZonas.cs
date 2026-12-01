using UnityEngine;
using M = CidadeViva.EditorArte.MapaDoHubConstrutor;

namespace CidadeViva.EditorArte
{
    // As duas zonas do Hub (2026-11-26). Tudo em coordenadas do mundo: +X = leste, +Z = norte.
    // Cada peça de chão e cada prédio também vai pro desenho do mapa (MapaDoHubConstrutor).
    //
    // Aqui ficam o que é comum e a zona monumental; a zona da superquadra está em HubSuperquadra.cs.
    // Medidas principais (simplificadas: ver "Hub fiel a Brasília" no CLAUDE.md):
    //   Eixo Monumental: centro em z = 100 (pistas em 82-90 e 110-118, gramado no meio); Rodoviária em x = 0;
    //   Torre de TV em x = -55; Museu (48) e Catedral (82) ao sul; ministérios de x = 104 a 168; Congresso
    //   em x = 198 e a Praça dos Três Poderes atrás (x de 212 a 262).
    public static partial class HubConstrutor
    {
        static void Zonas(Transform cidade)
        {
            Chao(cidade);              // HubSuperquadra.cs (chão das duas zonas, lago e vias)
            Pinturas(cidade);          // HubSuperquadra.cs
            Superquadra(cidade);       // HubSuperquadra.cs
            ComercioLocal(cidade);     // HubSuperquadra.cs
            Fundo(cidade);             // HubSuperquadra.cs
            Monumentos(cidade);
            Rotulos();
        }

        // ------------------------------------------------------------------ chão

        static void Caixa(Transform pai, string nome, string mat, float x0, float z0, float x1, float z1, float y, float h, Color? mapa = null)
        {
            var go = F.Caixa(pai, nome, mat, (x0 + x1) / 2f, y, (z0 + z1) / 2f, Mathf.Abs(x1 - x0), h, Mathf.Abs(z1 - z0));
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mapa.HasValue) M.Ret(x0, z0, x1, z1, mapa.Value);
        }

        static void Via(Transform pai, string nome, float x0, float z0, float x1, float z1) =>
            Caixa(pai, nome, "Asfalto", x0, z0, x1, z1, -.03f, .04f, M.Via);

        // ------------------------------------------------------------------ zona monumental

        static void Monumentos(Transform cidade)
        {
            var m = F.Grupo("Monumentos", cidade).transform;

            Rodoviaria(m, F.V(0, 0, 100f));
            TorreDeTV(m, F.V(-55f, 0, 100f));

            // A leste da Rodoviária, do lado sul do Eixo: o Museu Nacional e depois a Catedral.
            var museu = P(m, "Predios/Brasilia_Museu_Cupula", F.V(48f, 0, 64f), 0);
            ColisorInteiro(museu);
            M.Circ(48f, 64f, 13.5f, M.Monumento);
            var catedral = P(m, "Predios/Brasilia_Catedral", F.V(82f, 0, 68f), 0);
            ColisorInteiro(catedral);
            M.Circ(82f, 68f, 8.5f, M.Monumento);

            // Esplanada dos Ministérios: duas fileiras iguais de blocos, dos dois lados do Eixo.
            var esplanada = F.Grupo("Esplanada_Dos_Ministerios", m).transform;
            foreach (float x in new[] { 100f, 115f, 130f, 145f, 160f })
                foreach (float z in new[] { 63f, 137f })
                    Ministerio(esplanada, F.V(x, 0, z));
            OtimizacaoWebGL.Combinar(esplanada, "Esplanada");

            // Congresso no fim da Esplanada, de frente pro oeste; a Praça dos Três Poderes atrás.
            var congresso = P(m, "Predios/Brasilia_Congresso", F.V(198f, 0, 100f), -90);
            ColisorInteiro(congresso);
            M.RetGirado(F.V(193.5f, 0, 100f), new Vector2(44f, 27f), -90, M.Monumento);
            M.Ret(194f, 96f, 202f, 104f, M.Hex("E1E1DA"));

            var planalto = P(m, "Predios/Brasilia_Palacio_Arcos", F.V(238f, 0, 145f), 180);
            ColisorInteiro(planalto);
            M.Ret(223f, 129f, 253f, 153f, M.Monumento);
            var stf = P(m, "Predios/Brasilia_Palacio_Arcos", F.V(238f, 0, 58f), 0, .7f);
            ColisorInteiro(stf);
            M.Ret(227.5f, 52.4f, 248.5f, 69.2f, M.Monumento);
            Mastro(m, F.V(232f, 0, 100f));

            // Placas pra reconhecer cada lugar (lidas de quem passeia pelo Eixo).
            PlacaDeLugar(m, F.V(48f, 0, 80.6f), 180f, "Museu Nacional", "Eixo Monumental");
            PlacaDeLugar(m, F.V(80f, 0, 80.6f), 180f, "Catedral", "Eixo Monumental");
            PlacaDeLugar(m, F.V(91f, 0, 100f), 90f, "Esplanada dos Ministérios", "Eixo Monumental");
            PlacaDeLugar(m, F.V(174f, 0, 92f), 90f, "Congresso Nacional", "Praça dos Três Poderes atrás");
            PlacaDeLugar(m, F.V(22.5f, 0, 103f), -90f, "Rodoviária", "Eixo Rodoviário x Eixo Monumental");
            PlacaDeLugar(m, F.V(-46f, 0, 104f), -90f, "Torre de TV", "Eixo Monumental");
            PlacaDeLugar(m, F.V(214f, 0, 108f), 90f, "Praça dos Três Poderes", "Planalto, Congresso e STF");

            // Pouco movimento no Eixo, pra não parecer abandonado.
            P(m, "Carros/Carro_SUV", F.V(62f, .02f, 84f), 90);
            P(m, "Carros/Carro_Hatch", F.V(128f, .02f, 112f), -90);
            P(m, "Carros/Onibus_Urbano", F.V(-30f, .02f, 112f), -90);
            P(m, "Personagens/Mini_Homem_6", F.V(140f, .05f, 96f), 200, .9f);
            P(m, "Personagens/Mini_Mulher_4", F.V(141f, .05f, 96.6f), 160, .9f);
            P(m, "Personagens/Idosa", F.V(236f, .05f, 92f), 30);
        }

        // Rodoviária: plataforma alta sobre pilares, por cima do Eixão (as pistas passam por baixo; a criança também).
        static void Rodoviaria(Transform pai, Vector3 centro)
        {
            var r = F.Grupo("Rodoviaria", pai, centro).transform;
            F.Caixa(r, "Plataforma", "Branco_Concreto", 0, 4.2f, 0, 40f, 1f, 22f);
            F.Caixa(r, "Plataforma_Borda", "Cinza", 0, 3.9f, 0, 40.4f, .3f, 22.4f);
            F.Caixa(r, "Pavilhao", "Vidro", 0, 5.2f, 0, 28f, 3f, 12f);
            F.Caixa(r, "Pavilhao_Laje", "Branco_Concreto", 0, 8.2f, 0, 30f, .4f, 14f);
            F.Caixa(r, "Faixa_Azul", "Petroleo", 0, 4.4f, -11.05f, 40f, .5f, .1f);
            foreach (float x in new[] { -16f, -9f, 9f, 16f })
                foreach (float z in new[] { -8f, 0f, 8f })
                    F.Cilindro(r, "Pilar", "Branco_Concreto", F.V(x, 2.1f, z), F.V(.9f, 4.2f, .9f));
            // O que fica no alto ganha colisor (a câmera não entra na plataforma); os pilares ganham o deles depois.
            foreach (var mr in r.GetComponentsInChildren<MeshRenderer>())
                if (mr.bounds.min.y > 3f) mr.gameObject.AddComponent<BoxCollider>();
            P(r, "Carros/Onibus_Urbano", F.V(12.5f, .02f, 3f), 0);
            P(r, "Carros/Onibus", F.V(-12.5f, .02f, -3f), 180);
            P(r, "Personagens/Mini_Homem_1", F.V(10f, .05f, -6f), 200, .9f);
            P(r, "Personagens/Pedestre_Mulher", F.V(-9.5f, .05f, 6.5f), 20);
            M.Ret(centro.x - 20f, centro.z - 11f, centro.x + 20f, centro.z + 11f, M.Monumento);
            M.Ret(centro.x - 14f, centro.z - 6f, centro.x + 14f, centro.z + 6f, M.Hex("BFE0EE"));
        }

        // Torre de TV: base em tripé, mastro alto, mirante com vidro e a antena vermelha e branca.
        static void TorreDeTV(Transform pai, Vector3 centro)
        {
            var t = F.Grupo("Torre_De_TV", pai, centro).transform;
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f + .5f;
                F.Barra(t, "Perna", "Branco_Concreto", F.V(Mathf.Cos(a) * 7f, 0, Mathf.Sin(a) * 7f), F.V(0, 14f, 0), 1.1f);
            }
            F.Caixa(t, "Plataforma", "Branco_Concreto", 0, 13.6f, 0, 6f, .8f, 6f);
            F.Caixa(t, "Mastro", "Cinza_Claro", 0, 14.4f, 0, 1.8f, 30f, 1.8f);
            F.Cilindro(t, "Mirante", "Vidro", F.V(0, 29f, 0), F.V(6f, 2.2f, 6f));
            F.Cilindro(t, "Mirante_Laje", "Branco_Concreto", F.V(0, 30.3f, 0), F.V(6.6f, .4f, 6.6f));
            F.Cilindro(t, "Mirante_Piso", "Branco_Concreto", F.V(0, 27.7f, 0), F.V(6.6f, .4f, 6.6f));
            for (int i = 0; i < 6; i++)
                F.Cilindro(t, "Antena", i % 2 == 0 ? "Vermelho" : "Branco", F.V(0, 45.4f + i * 2f, 0), F.V(.5f, 2f, .5f));
            M.Circ(centro.x, centro.z, 4f, M.Monumento);
            M.Circ(centro.x, centro.z, 1.6f, M.Hex("C0392B"));
        }

        // Um ministério: bloco de vidro verde de 10 x 26 m, com as pontas e as faixas brancas.
        static void Ministerio(Transform pai, Vector3 pos)
        {
            var g = F.Grupo("Ministerio", pai, pos).transform;
            F.Caixa(g, "Corpo", "Vidro", 0, 0, 0, 10f, 13f, 26f);
            foreach (float z in new[] { -13.2f, 13.2f })
                F.Caixa(g, "Empena", "Branco_Concreto", 0, 0, z, 10.6f, 13.4f, .6f);
            for (int i = 0; i < 4; i++)
                F.Caixa(g, "Faixa", "Branco_Concreto", 0, 1.2f + i * 3.2f, 0, 10.2f, .5f, 26.2f);
            F.Caixa(g, "Laje", "Branco_Concreto", 0, 13f, 0, 10.6f, .4f, 27f);
            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 6.7f, 0);
            col.size = new Vector3(10.6f, 13.4f, 27f);
            M.Ret(pos.x - 5.3f, pos.z - 13.5f, pos.x + 5.3f, pos.z + 13.5f, M.Monumento);
        }

        // Mastro da Bandeira, na Praça dos Três Poderes.
        static void Mastro(Transform pai, Vector3 pos)
        {
            var g = F.Grupo("Mastro_Da_Bandeira", pai, pos).transform;
            F.Cilindro(g, "Base", "Branco_Concreto", F.V(0, .4f, 0), F.V(3f, .8f, 3f));
            F.Cilindro(g, "Mastro", "Cinza_Claro", F.V(0, 14f, 0), F.V(.5f, 28f, .5f));
            F.Cubo(g, "Bandeira", "Verde", F.V(3.3f, 25.5f, 0), F.V(6f, 4f, .08f));
            F.Cubo(g, "Bandeira_Losango", "Mostarda", F.V(3.3f, 25.5f, -.03f), F.V(2.6f, 2.6f, .08f), F.V(0, 0, 45));
            F.Cilindro(g, "Bandeira_Circulo", "Petroleo", F.V(3.3f, 25.5f, -.08f), F.V(1.7f, .06f, 1.7f), F.V(90, 0, 0));
            M.Circ(pos.x, pos.z, 1.8f, M.Hex("5E8F3E"));
        }

        // ------------------------------------------------------------------ nomes no mapa

        static void Rotulos()
        {
            // O Eixão segue pras pontas das asas, curvando pro oeste (só no desenho do mapa).
            M.Linha(M.Via, 12f, new Vector2(0f, 150f), new Vector2(-4f, 160f), new Vector2(-12f, 172f));
            M.Linha(M.Via, 12f, new Vector2(0f, -78f), new Vector2(-5f, -90f), new Vector2(-12f, -102f));
            M.Escrever("Lago Paranoá", 165f, 15f, 36, true);
            M.Escrever("Ponte JK", 150f, -68f, 28);
            M.Escrever("Lago Sul", 248f, -82f, 28);
            M.Escrever("Eixo Monumental", -30f, 96f, 26);
            M.Escrever("Esplanada", 130f, 100f, 28);
            M.Escrever("Congresso", 192f, 72f, 26);
            M.Escrever("Praça dos\nTrês Poderes", 237f, 112f, 26);
            M.Escrever("Rodoviária", 0f, 125f, 26);
            M.Escrever("Torre de TV", -55f, 117f, 26);
            M.Escrever("Catedral", 92f, 53f, 26);
            M.Escrever("Museu", 46f, 45f, 26);
            M.Escrever("Eixão", -14f, -74f, 26);
            M.Escrever("Asa Sul", -56f, -50f, 36);
            M.Escrever("Asa Norte", -56f, 150f, 36);
            M.Escrever("Superquadra", 62f, -55f, 26);
            // No quadro ampliado da superquadra.
            M.EscreverNoDetalhe("Escola", 51.5f, 17.5f);
            M.EscreverNoDetalhe("Parquinho", 73.5f, -11.5f);
            M.EscreverNoDetalhe("Comércio local", 80f, -34f);
            M.EscreverNoDetalhe("Estacionamento", 34f, -19.5f, 22);
            M.EscreverNoDetalhe("Gramado", 62f, 10.5f, 22);
        }
    }
}
