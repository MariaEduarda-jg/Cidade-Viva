using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Splines;
using UnityEngine.Timeline;
using UnityEngine.UI;
using static CidadeViva.EditorArte.MenuConstrutor;

namespace CidadeViva.EditorArte
{
    // Abertura e final dentro da cena do Hub (2026-12-03) e o trânsito da cidade.
    // A cena do Hub é editada à mão pela usuária: este construtor NÃO move nem apaga nada dela. Ele só cria (ou
    // refaz) dois objetos na raiz da cena:
    //   - "Cinematica" (desligado): câmeras virtuais com caminhos em curva, Timeline, família, figurantes,
    //     voluntários, água, coisas que boiam, chuva, confete e a interface (legenda, Ouvir, Pular, tela final);
    //   - "Trafego_Da_Cidade": as rotas dos carros e os cruzamentos com semáforo (os carros nascem só no jogo).
    // As referências pra objetos dela (tenda, portais, semáforos, árvores) são achadas pelo nome.
    public static class CinematicaConstrutor
    {
        const string Pasta = "Assets/Cinematica";
        const string PastaDosPrefabs = "Assets/Prefabs/Art/";

        public static readonly string[] LegendasDaAbertura =
        {
            "Era um dia comum em Brasília.",
            "De repente, veio uma tempestade muito forte!",
            "A água subiu e levou as placas e os semáforos.",
            "Quando a água baixou, a cidade estava toda bagunçada.",
            "A família olhou a cidade e decidiu ajudar.",
            "O Glotec montou a Tenda da Reconstrução e chamou todo mundo pra ajudar!",
        };
        public static readonly string[] LegendasDoFinal =
        {
            "Placa por placa, semáforo por semáforo, a cidade voltou a funcionar.",
            "A família e os voluntários se reuniram pra comemorar.",
        };

        [MenuItem("Cidade Viva/História/Montar a abertura e o final no Hub (cena aberta)")]
        public static void MontarPeloMenu()
        {
            Debug.Log("[Cinemática] " + Montar());
        }

        [MenuItem("Cidade Viva/Hub/Montar o trânsito (cena aberta)")]
        public static void TransitoPeloMenu()
        {
            Debug.Log("[Trânsito] " + Transito());
        }

        // ------------------------------------------------------------------ trânsito

        struct Canto { public Vector2 p; public float raio; public Canto(float x, float z, float r = 0f) { p = new Vector2(x, z); raio = r; } }

        // Caminho pelos cantos, com cada canto arredondado (arco tangente às duas retas), ponto a cada 0,5 m.
        static Vector3[] Caminho(params Canto[] cantos)
        {
            var pts = new List<Vector2>();
            pts.Add(cantos[0].p);
            for (int i = 1; i < cantos.Length - 1; i++)
            {
                Vector2 a = cantos[i - 1].p, b = cantos[i].p, c = cantos[i + 1].p;
                float r = cantos[i].raio;
                Vector2 d1 = (b - a).normalized, d2 = (c - b).normalized;
                float ang = Vector2.Angle(d1, d2) * Mathf.Deg2Rad;
                if (r <= 0f || ang < 0.01f) { pts.Add(b); continue; }
                float recuo = r * Mathf.Tan(ang / 2f);
                Vector2 t1 = b - d1 * recuo, t2 = b + d2 * recuo;
                float lado = Mathf.Sign(d1.x * d2.y - d1.y * d2.x);
                Vector2 normal = new Vector2(-d1.y, d1.x) * lado;
                Vector2 centro = t1 + normal * r;
                float a0 = Mathf.Atan2(t1.y - centro.y, t1.x - centro.x);
                int passos = Mathf.Max(4, Mathf.CeilToInt(ang * r / 0.5f));
                for (int k = 0; k <= passos; k++)
                {
                    float aa = a0 + lado * ang * k / passos;
                    pts.Add(centro + new Vector2(Mathf.Cos(aa), Mathf.Sin(aa)) * r);
                }
                _ = t2;
            }
            pts.Add(cantos[cantos.Length - 1].p);
            // reamostra a cada 0,5 m
            var saida = new List<Vector3> { new Vector3(pts[0].x, 0.02f, pts[0].y) };
            float sobra = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i];
                float len = Vector2.Distance(a, b);
                float s = 0.5f - sobra;
                while (s <= len)
                {
                    Vector2 q = Vector2.Lerp(a, b, s / len);
                    saida.Add(new Vector3(q.x, 0.02f, q.y));
                    s += 0.5f;
                }
                sobra = len - (s - 0.5f);
            }
            var fim = cantos[cantos.Length - 1].p;
            saida.Add(new Vector3(fim.x, 0.02f, fim.y));
            return saida.ToArray();
        }

        static RotaDoTrafego Rota(string nome, float velocidade, float espacoMin, float espacoMax, float onibus, params Canto[] cantos)
        {
            return new RotaDoTrafego { nome = nome, velocidade = velocidade, espaco = new Vector2(espacoMin, espacoMax), chanceDeOnibus = onibus, pontos = Caminho(cantos) };
        }

        // Mão direita (Brasil). Eixo Monumental: pista sul (z 82-90) pro leste, pista norte (z 110-118) pro oeste,
        // duas faixas cada (centros 84/88 e 112/116). Eixão: pista oeste (x -129,4 a -121,4) pro sul, pista leste
        // (-108,2 a -100,2) pro norte. Pistas do leste: x 88,4-96,4 pro sul e 107,9-115,9 pro norte.
        public static RotaDoTrafego[] Rotas()
        {
            return new[]
            {
                // faixa da direita do Eixo: desvia do SUV parado na pista (dela, em x 62) pela faixa da esquerda, só
                // quando a faixa da esquerda está livre (senão espera), e no fim vira à direita (sul) nas pistas do leste
                new RotaDoTrafego { nome = "Eixo_Leste_Direita", velocidade = 11f, espaco = new Vector2(55f, 95f), chanceDeOnibus = 0.15f,
                    cede = true, pontoDeCeder = V(42, 0, 84), zonaDeCeder = Rect.MinMaxRect(18f, 86f, 57f, 90f),
                    pontos = Caminho(new Canto(-385, 84), new Canto(42, 84, 25f), new Canto(52, 88, 25f), new Canto(70, 88, 25f),
                        new Canto(79, 84, 25f), new Canto(90, 84, 6f), new Canto(90, 14)) },
                // faixa da esquerda: no fim do Eixo vira à esquerda e sobe as pistas do leste (o Congresso fica depois)
                Rota("Eixo_Leste_Esquerda", 11.5f, 30f, 55f, 0.1f, new Canto(-385, 88), new Canto(110, 88, 10f), new Canto(110, 263)),
                // o ônibus que sai de baixo da plataforma da Rodoviária (só quando a abertura pede)
                new RotaDoTrafego { nome = "Rodoviaria_Saida", velocidade = 9f, espaco = new Vector2(99, 99), chanceDeOnibus = 1f, automatica = false,
                    pontos = Caminho(new Canto(-6, 96), new Canto(22, 96, 7f), new Canto(36, 88, 7f), new Canto(110, 88, 10f), new Canto(110, 263)) },
                // quem desce as pistas do leste pela faixa da direita vira à direita e entra no Eixo pela pista norte (oeste);
                // o ônibus parado dela fica na faixa da esquerda (x -30), então a rota segue pela da direita
                Rota("Leste_Eixo", 10.5f, 30f, 55f, 0.12f, new Canto(90, 263), new Canto(90, 112, 6f), new Canto(62, 112, 30f), new Canto(42, 115.1f, 30f), new Canto(-392, 115.1f)),  // z 115,1 (antes 116): a ciclofaixa da d2_planejar3 fica na beira, de z 116,3 a 118
                // Eixão, faixa da direita de cada sentido
                Rota("Eixao_Sul", 13f, 45f, 80f, 0.12f, new Canto(-127.4f, 300), new Canto(-127.4f, -160)),
                Rota("Eixao_Norte", 13f, 45f, 80f, 0.12f, new Canto(-102.2f, -160), new Canto(-102.2f, 300)),
                // pistas do leste (atrás da Esplanada)
                Rota("Leste_Sul", 10f, 40f, 70f, 0.1f, new Canto(94, 263), new Canto(94, 14)),  // segue reto pela faixa da esquerda (a da direita é de quem vira pro Eixo)
                Rota("Leste_Norte", 10f, 40f, 70f, 0.1f, new Canto(114, 14), new Canto(114, 263)),
            };
        }

        static readonly (string nome, float x0, float x1, float z0, float z1, bool pedestres, float atraso)[] Cruzamentos =
        {
            ("Eixo_Eixao", -129.4f, -100f, 82f, 118f, true, 0f),
            ("Eixo_Leste", 88f, 116f, 82f, 118f, true, 9f),
            ("Sul_Eixao", -129.4f, -100f, -26.1f, -14.8f, false, 4f),
            ("Norte_Eixao", -129.4f, -100f, 248f, 256f, false, 13f),
            ("Norte_Leste", 88f, 116f, 248f, 256f, false, 20f),
        };

        public static string Transito()
        {
            var cena = EditorSceneManager.GetActiveScene();
            if (!cena.path.EndsWith("Hub.unity")) return "abra a cena do Hub";
            var velho = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "Trafego_Da_Cidade");
            if (velho != null) Undo.DestroyObjectImmediate(velho);
            var go = new GameObject("Trafego_Da_Cidade");
            Undo.RegisterCreatedObjectUndo(go, "trânsito");
            var tr = go.AddComponent<TrafegoDaCidade>();
            tr.rotas = Rotas();
            var log = new List<string>();
            foreach (var r in tr.rotas) log.Add($"rota {r.nome}: {r.pontos.Length * 0.5f:F0} m");

            var semaforos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(t => t.parent != null && t.parent.name == "Semaforos_Da_Cidade" && t.parent.parent != null && t.parent.parent.name.StartsWith("Ordem")).ToList();
            Renderer[] Luzes(IEnumerable<Transform> sem, string luz) =>
                sem.SelectMany(s => s.GetComponentsInChildren<Renderer>(true).Where(r => r.name == luz)).ToArray();
            var lista = new List<CruzamentoDoTrafego>();
            foreach (var c in Cruzamentos)
            {
                var lo = semaforos.Where(t => t.name == $"Semaforo_{c.nome}_Leste" || t.name == $"Semaforo_{c.nome}_Oeste").ToList();
                var ns = semaforos.Where(t => t.name == $"Semaforo_{c.nome}_Norte" || t.name == $"Semaforo_{c.nome}_Sul").ToList();
                var ped = semaforos.Where(t => t.name == $"Semaforo_Pedestres_{c.nome}").ToList();
                lista.Add(new CruzamentoDoTrafego
                {
                    nome = c.nome,
                    area = Rect.MinMaxRect(c.x0, c.z0, c.x1, c.z1),
                    recuoNorteSul = c.pedestres ? 4.5f : 1f,
                    recuoLesteOeste = 1f,
                    atraso = c.atraso,
                    vermelhasLO = Luzes(lo, "Luz_Vermelha"), amarelasLO = Luzes(lo, "Luz_Amarela"), verdesLO = Luzes(lo, "Luz_Verde"),
                    vermelhasNS = Luzes(ns, "Luz_Vermelha"), amarelasNS = Luzes(ns, "Luz_Amarela"), verdesNS = Luzes(ns, "Luz_Verde"),
                    pedestrePare = Luzes(ped, "Luz_Pare"), pedestreSiga = Luzes(ped, "Luz_Siga"),
                });
                log.Add($"cruzamento {c.nome}: {lo.Count}+{ns.Count} semáforos de carro, {ped.Count} de pedestre");
            }
            tr.cruzamentos = lista.ToArray();

            GameObject P(string caminho) => AssetDatabase.LoadAssetAtPath<GameObject>(PastaDosPrefabs + caminho + ".prefab");
            tr.carros = new[] { "Carro_Sedan", "Carro_SUV", "Carro_Hatch", "Carro_Taxi", "Carro_Compacto_Azul", "Carro_Cupe_Branco", "Carro_Picape", "Carro_Sedan_Azul", "Carro_SUV_Branco", "Carro_Van", "Carro_Entregas" }
                .Select(n => P("Carros/" + n)).Where(x => x != null).ToArray();
            tr.onibus = new[] { "Onibus_Urbano", "Onibus" }.Select(n => P("Carros/" + n)).Where(x => x != null).ToArray();
            tr.luzVermelha = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Paleta/Pal_Luz_Vermelha.mat");
            tr.luzAmarela = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Paleta/Pal_Luz_Amarela.mat");
            tr.luzVerde = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Paleta/Pal_Luz_Verde.mat");
            tr.luzApagada = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Paleta/Pal_Luz_Apagada.mat");
            var sinais = GameObject.Find("Area_CruzamentoCentral");
            tr.semaforosDaCidade = sinais != null ? sinais.GetComponent<ChaosController>() : null;
            var baguncas = new List<GameObject>();
            var cidadeBaguncada = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "Cidade_Baguncada");
            if (cidadeBaguncada != null) baguncas.Add(cidadeBaguncada);
            foreach (var cc in Object.FindObjectsByType<ChaosController>(FindObjectsInactive.Include))
                baguncas.AddRange(cc.caosPorFaixa.Where(x => x != null));
            tr.baguncas = baguncas.ToArray();
            var jogador = GameObject.Find("Player");
            tr.jogador = jogador != null ? jogador.transform : null;
            log.Add($"{tr.carros.Length} modelos de carro, {tr.onibus.Length} de ônibus, {baguncas.Count} grupos de bagunça que fecham rota");
            if (tr.semaforosDaCidade == null) log.Add("AVISO: sem a Central de Sinais, o trânsito roda sempre");
            EditorSceneManager.MarkSceneDirty(cena);
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ a cinemática

        public class DefPlano
        {
            public string nome, legenda;
            public float inicio, fim;
            public Vector3[] caminho;
            public Vector3 alvoDe, alvoAte;
        }

        static DefPlano D(string nome, string legenda, float inicio, float fim, Vector3 alvoDe, Vector3 alvoAte, params Vector3[] caminho)
        {
            return new DefPlano { nome = nome, legenda = legenda, inicio = inicio, fim = fim, caminho = caminho, alvoDe = alvoDe, alvoAte = alvoAte };
        }

        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        // Centro da família na abertura (praça da Catedral) e a órbita da câmera em volta dela.
        public static Vector3 CentroDaFamilia = V(-76f, 0f, 64f);
        public static Vector3 FrenteDaTenda = V(-222f, 0f, 127.5f);

        static Vector3[] Orbita(Vector3 centro, float raio, float altura, float de, float ate, int pontos)
        {
            var r = new Vector3[pontos];
            for (int i = 0; i < pontos; i++)
            {
                float a = Mathf.Lerp(de, ate, i / (pontos - 1f)) * Mathf.Deg2Rad;
                r[i] = centro + new Vector3(Mathf.Sin(a) * raio, altura, Mathf.Cos(a) * raio);
            }
            return r;
        }

        public static DefPlano[] PlanosDaAbertura()
        {
            var L = LegendasDaAbertura;
            var f = CentroDaFamilia;
            return new[]
            {
                // 1. curva alta por trás do Congresso, descendo sobre o Eixo
                D("1_Congresso", L[0], 0f, 7.5f, V(156, 16, 101), V(10, 4, 100),
                    V(215, 52, 140), V(192, 44, 70), V(140, 30, 82), V(100, 20, 97)),
                // 2. baixo, ao lado do Eixo, passando pelos ministérios até a Rodoviária (um ônibus sai de baixo dela)
                D("2_Ministerios", "", 6.3f, 13f, V(40, 2.5f, 96), V(-2, 3.5f, 100),
                    V(86, 3.2f, 79.6f), V(60, 3.3f, 79.8f), V(34, 3.5f, 79.8f), V(16, 4f, 79.5f)),
                // 3. tempestade perto da Rodoviária; as pessoas correm pra baixo da plataforma
                D("3_Tempestade", L[1], 11.8f, 19f, V(-2, 3, 99), V(2, 2.5f, 99),
                    V(-44, 4.5f, 66), V(-37, 5f, 64.5f), V(-28, 5.8f, 64)),
                // 4. enchente na Catedral: a água sobe pelo Eixo e leva as coisas
                D("4_Enchente", L[2], 17.8f, 26.5f, V(-76, 4, 50), V(-86, 1.5f, 76),
                    V(-62, 9.5f, 108), V(-72, 8f, 104), V(-86, 6f, 99)),
                // 5. a água baixa; a câmera recua pelo Eixo mostrando a bagunça
                D("5_Bagunca", L[3], 25.3f, 31.5f, V(-150, 1, 100), V(-150, 0, 98),
                    V(-98, 4f, 86), V(-78, 8f, 88), V(-58, 13f, 90), V(-40, 17f, 92)),
                // 6. a família no canteiro; a câmera gira devagar em volta dela
                // (o canteiro do Eixo é todo ocupado por árvores e canteiros: a família fica na praça da Catedral,
                // de frente pro Eixo, e a câmera gira na frente dela com a Catedral ao fundo)
                D("6_Familia", L[4], 30.3f, 37f, f + V(0, 1.3f, 0), f + V(-1, 1.2f, -2),
                    Orbita(f, 6.5f, 2.4f, -55f, 55f, 6)),
                // 7. a tenda se monta; a câmera sobe como uma grua, com o Museu Nacional ao lado
                D("7_Tenda", L[5], 35.8f, 43f, V(-222, 7, 160), V(-200, 2, 112),
                    V(-168, 3, 118), V(-162, 12, 115), V(-152, 24, 110), V(-146, 34, 107)),
                // 8. desce até o jogador na praça da tenda (o último ponto vira a pose da câmera do jogo)
                D("8_Jogo", "", 41.8f, 46.5f, V(-214, 4, 150), V(-224.2f, 2.5f, 167.4f),
                    V(-194, 22, 110), V(-209, 13, 119), V(-219, 9.2f, 131), V(-224.2f, 8.5f, 158.4f)),
            };
        }

        public static DefPlano[] PlanosDoFinal()
        {
            var L = LegendasDoFinal;
            var t = FrenteDaTenda;
            return new[]
            {
                D("1_Eixo", L[0], 0f, 7f, V(-112, 2, 104), V(-120, 1.5f, 96),
                    V(-56, 7f, 119.6f), V(-74, 6.2f, 119.6f), V(-90, 5.5f, 119.6f)),
                D("2_Catedral", "", 5.8f, 12.6f, V(-76, 8, 39), V(-76, 6, 39),
                    V(-46, 9, 60), V(-62, 7.5f, 67), V(-90, 7.5f, 67), V(-106, 8.5f, 57)),
                D("3_Festa", L[1], 11.4f, 20f, t + V(0, 3, 4), t + V(0, 1.3f, 0),
                    V(-198, 8, 106), V(-213, 4.6f, 114), V(-222, 2.8f, 121.2f)),
            };
        }

        public static string Montar()
        {
            var cena = EditorSceneManager.GetActiveScene();
            if (!cena.path.EndsWith("Hub.unity")) return "abra a cena do Hub";
            if (EditorApplication.isPlaying) return "saia do Play";
            var log = new List<string>();
            log.Add(Transito());
            if (!AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.CreateFolder("Assets", "Cinematica");

            var velho = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "Cinematica");
            if (velho != null) Undo.DestroyObjectImmediate(velho);
            var raiz = new GameObject("Cinematica");
            Undo.RegisterCreatedObjectUndo(raiz, "cinemática");
            var cin = raiz.AddComponent<CinematicaDoHub>();
            var diretor = raiz.AddComponent<PlayableDirector>();
            diretor.playOnAwake = false;
            diretor.timeUpdateMode = DirectorUpdateMode.GameTime;
            cin.diretor = diretor;
            var som = raiz.AddComponent<AudioSource>();
            som.playOnAwake = false;
            cin.som = som;
            cin.somDoTrovao = TravessiaConstrutor.Som("Efeitos/impactPunch_medium_000.ogg");
            cin.somDaComemoracao = TravessiaConstrutor.Som("Interface/confirmation_003.ogg");
            cin.somDaPeca = TravessiaConstrutor.Som("Interface/drop_001.ogg");

            // jogo
            var camJogo = Object.FindObjectsByType<CameraFollow>(FindObjectsInactive.Include).FirstOrDefault();
            cin.seguirOJogador = camJogo;
            cin.cameraDoJogo = camJogo != null ? camJogo.GetComponent<Camera>() : Camera.main;
            var player = GameObject.Find("Player");
            cin.jogador = player.transform;
            cin.movimento = player.GetComponent<PlayerMovement>();
            var ui = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "UI_Hub");
            cin.interfaceDoHub = ui;
            cin.desligarDuranteOFilme = Object.FindObjectsByType<CampanhaNoHub>(FindObjectsInactive.Include).Cast<Behaviour>().ToArray();
            cin.estado = Object.FindAnyObjectByType<EstadoDaCidade>(FindObjectsInactive.Include);
            cin.areas = Object.FindObjectsByType<ChaosController>(FindObjectsInactive.Include);
            cin.trafego = Object.FindAnyObjectByType<TrafegoDaCidade>(FindObjectsInactive.Include);
            cin.sol = cin.estado != null && cin.estado.sol != null ? cin.estado.sol : Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).FirstOrDefault(l => l.type == LightType.Directional);

            // árvores que balançam na tempestade (perto da Rodoviária e da Catedral)
            var area = Rect.MinMaxRect(-135f, 20f, 60f, 140f);
            cin.arvoresComVento = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(t => PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
                .Where(t => { var p = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) ?? ""; return (p.Contains("Arvore") || p.Contains("Palmeira")) && !p.Contains("Seca"); })
                .Where(t => area.Contains(new Vector2(t.position.x, t.position.z)) && !t.IsChildOf(raiz.transform))
                .ToArray();
            log.Add($"{cin.arvoresComVento.Length} árvores balançam na tempestade");

            // ------------------------------------------------------------ abertura
            var ab = Grupo(raiz.transform, "Abertura");
            var fi = Grupo(raiz.transform, "Final");
            cin.abertura = new FilmeDoHub { nome = "Abertura", grupo = ab.gameObject };
            cin.final = new FilmeDoHub { nome = "Final", grupo = fi.gameObject };
            cin.abertura.planos = Planos(ab, PlanosDaAbertura());
            cin.final.planos = Planos(fi, PlanosDoFinal());
            cin.abertura.timeline = Timeline("Abertura", cin.abertura.planos, diretor);
            cin.final.timeline = Timeline("Final", cin.final.planos, diretor);

            // pedestres das calçadas e do canteiro (correm pra baixo da Rodoviária quando chove)
            var pedestres = new List<CaminhanteDaCinematica>();
            string[] figurantes = { "Pedestre_Mulher", "Mini_Homem_1", "Mini_Mulher_2", "Idoso", "Mini_Homem_4", "Mini_Mulher_5", "Trabalhador", "Mini_Mulher_6", "Idosa", "Mini_Homem_6" };
            var rotasAPe = new (Vector3 de, Vector3 ate, float espera)[]
            {
                (V(-12, 0, 80.2f), V(40, 0, 80.2f), 0f), (V(30, 0, 79.4f), V(-20, 0, 79.4f), 0f), (V(-30, 0, 79.6f), V(20, 0, 79.6f), 1f),
                (V(-40, 0, 122.3f), V(40, 0, 122.3f), 0f), (V(35, 0, 121.6f), V(-35, 0, 121.6f), 0f),
                (V(-38, 0, 96f), V(-22, 0, 96f), 0f), (V(-22, 0, 104f), V(-38, 0, 104f), 0f), (V(25, 0, 94f), V(40, 0, 94f), 0f),
                (V(-5, 0, 79.9f), V(60, 0, 79.9f), 2f), (V(60, 0, 122f), V(0, 0, 122f), 1.5f),
            };
            var gPed = Grupo(ab, "Pedestres");
            for (int i = 0; i < rotasAPe.Length; i++)
                pedestres.Add(Caminhante(gPed, figurantes[i % figurantes.Length], rotasAPe[i].de, rotasAPe[i].ate, 1.25f + (i % 3) * 0.1f, rotasAPe[i].espera, cin.trafego));
            cin.pedestresDaAbertura = pedestres.ToArray();
            cin.abrigoNaRodoviaria = new[] { V(-4, 0, 95.5f), V(3, 0, 95f), V(-5, 0, 104f), V(4, 0, 103.5f), V(0, 0, 97f), V(-1, 0, 105.5f), V(5.5f, 0, 99.5f), V(-6, 0, 99.5f) };

            // chuva leve (poucas partículas, inclinada pelo vento)
            cin.chuva = Chuva(ab);

            // enchente: água que nasce no espelho d'água da Catedral; coisas que boiam; chão invisível pra física
            var gEnch = Grupo(ab, "Enchente");
            var agua = new GameObject("Agua_Da_Enchente", typeof(MeshFilter), typeof(MeshRenderer));
            agua.transform.SetParent(gEnch, false);
            agua.transform.position = V(-76f, 0.02f, 38f);
            var aguaComp = agua.AddComponent<AguaDaEnchente>();
            aguaComp.raioMinimo = 125f; aguaComp.raioMaximo = 125f; aguaComp.alturaMaxima = 1.3f; // água da chuva: sobe em todo lugar (2026-12-04)
            aguaComp.correnteza = V(-0.35f, 0, 1f);
            var matAgua = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Hub/Agua_Da_Poca.mat") ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Paleta/Pal_Agua.mat");
            var mr = agua.GetComponent<MeshRenderer>();
            mr.sharedMaterial = matAgua;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cin.agua = aguaComp;
            var chao = new GameObject("Chao_Da_Enchente", typeof(BoxCollider));
            chao.transform.SetParent(gEnch, false);
            chao.transform.position = V(-90f, -0.5f, 80f);
            chao.GetComponent<BoxCollider>().size = V(260f, 1f, 240f);
            chao.SetActive(false);
            cin.chaoDaEnchente = chao;

            var gLev = Grupo(gEnch, "Levados");
            var levados = new List<Flutuante>();
            var trocados = new List<GameObject>();
            // semáforos de pé do cruzamento do Eixo com o Eixão e as placas da Catedral e da Torre: viram cópias que boiam
            var originais = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(t => t.parent != null && t.parent.name == "Semaforos_Da_Cidade" && t.parent.parent != null && t.parent.parent.name.StartsWith("Ordem")
                            && t.name.Contains("Eixo_Eixao"))
                .Select(t => t.gameObject).ToList();
            foreach (var nome in new[] { "Placa_Catedral", "Placa_Torre_de_TV" })
            {
                var g = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == nome);
                if (g != null) originais.Add(g.gameObject);
            }
            foreach (var o in originais)
            {
                var fonte = PrefabUtility.GetCorrespondingObjectFromSource(o);
                var copia = fonte != null ? (GameObject)PrefabUtility.InstantiatePrefab(fonte, gLev) : Object.Instantiate(o, gLev);
                copia.name = o.name + "_Boiando";
                copia.transform.SetPositionAndRotation(o.transform.position, o.transform.rotation);
                copia.transform.localScale = o.transform.lossyScale;
                var fl = Boiar(copia, aguaComp, o.name.Contains("Pedestres") ? 25f : o.name.StartsWith("Semaforo") ? 40f : 15f);
                if (fl == null) continue;
                levados.Add(fl);
                trocados.Add(o);
            }
            // e mais coisas soltas da rua (só existem na abertura)
            var soltas = new (string prefab, Vector3 p, float giro, float massa)[]
            {
                ("Props/Cone", V(-92, 0.02f, 79.6f), 0, 3), ("Props/Cone", V(-90.5f, 0.02f, 80.2f), 30, 3), ("Props/Cone_Listrado", V(-68, 0.02f, 79.5f), 0, 4),
                ("Props/Lixeira_De_Rua", V(-82, 0.02f, 78.6f), 0, 8), ("Props/Lixeira_Redonda", V(-61, 0.02f, 78.6f), 0, 8),
                ("Props/Placa_Pare", V(-99, 0.02f, 79.2f), 90, 15), ("Props/Placa_FaixaDePedestre", V(-96, 0.02f, 121.8f), -90, 15),
                ("Props/Lixeira_De_Rua", V(-70, 0.02f, 121.6f), 180, 8), ("Props/Cone", V(-58, 0.02f, 92f), 0, 3), ("Props/Cone", V(-57, 0.02f, 92.6f), 0, 3),
            };
            foreach (var s in soltas)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PastaDosPrefabs + s.prefab + ".prefab");
                if (pf == null) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, gLev);
                g.transform.SetPositionAndRotation(s.p, Quaternion.Euler(0, s.giro, 0));
                var fl = Boiar(g, aguaComp, s.massa);
                if (fl != null) levados.Add(fl);
            }
            cin.levadosPelaAgua = levados.ToArray();
            cin.trocadosPelasCopias = trocados.ToArray();
            log.Add($"{levados.Count} coisas boiam na enchente ({trocados.Count} trocadas por cópias)");

            // família no canteiro
            var gFam = Grupo(ab, "Familia");
            var fam = Familia(gFam, CentroDaFamilia, 0f, false);
            cin.familiaDaAbertura = fam.Select(a => a.GetComponentInChildren<Animator>()).Where(a => a != null).ToArray();
            var mae = fam.FirstOrDefault(g => g.name.Contains("Mae"));
            if (mae != null)
            {
                var aponta = mae.AddComponent<ApontarOBraco>();
                var alvo = new GameObject("Alvo_Da_Mae").transform;
                alvo.SetParent(gFam, false);
                alvo.position = V(-60, 8, 100);
                aponta.alvo = alvo;
                cin.maeAponta = aponta;
            }

            // a tenda (dela): toldo, tendas das estações e portais aparecem durante o plano 7
            cin.toldo = Raiz(cena, "Toldo_Grande");
            cin.tendas = cena.GetRootGameObjects().Where(g => g.name.StartsWith("Tenda_De_Feira") && g.activeSelf).Select(g => g.transform).OrderBy(t => t.position.z).ThenBy(t => t.position.x).ToArray();
            var superquadra = GameObject.Find("Cidade/Superquadra");
            var portais = new List<Transform>();
            var grupos = new List<int>();
            if (superquadra != null)
            {
                int gi = 0;
                foreach (var n in new[] { "Portal_Obras_da_Cidade", "Portal_Rua_Viva", "Portal_Central_de_Sinais" })
                {
                    var p = superquadra.transform.Find(n);
                    if (p != null) { portais.Add(p); grupos.Add(gi++); }
                }
                var glotec = superquadra.transform.Find("Portal_Oficina");
                // Portal_Oficina guarda as peças do portal da Oficina (x -247) e do GLOTEC (z 130): cada portal pula junto
                if (glotec != null)
                {
                    foreach (var t in glotec.Cast<Transform>().Where(t => t.position.x < -240f)) { portais.Add(t); grupos.Add(gi); }
                    gi++;
                    foreach (var t in glotec.Cast<Transform>().Where(t => t.position.x >= -240f)) { portais.Add(t); grupos.Add(gi); }
                }
            }
            cin.portais = portais.ToArray();
            cin.grupoDosPortais = grupos.ToArray();
            log.Add($"montagem da tenda: toldo {(cin.toldo != null ? "ok" : "FALTA")}, {cin.tendas.Length} tendas, {cin.portais.Length} peças de portal");

            // voluntários que chegam andando pela entrada do portal GLOTEC
            var gVol = Grupo(ab, "Voluntarios");
            string[] vol = { "Trabalhador", "Trabalhadora", "Mini_Homem_2", "Mini_Mulher_3", "Mini_Homem_5", "Mini_Mulher_1" };
            var destinos = new[] { V(-246, 0, 168), V(-204, 0, 171), V(-232, 0, 184), V(-212, 0, 184), V(-229, 0, 160), V(-215, 0, 160) };
            var voluntarios = new List<CaminhanteDaCinematica>();
            for (int i = 0; i < vol.Length; i++)
            {
                float x = -225f + (i % 3) * 3f;
                var c = Caminhante(gVol, vol[i], V(x, 0, 108f - (i / 3) * 3f), destinos[i], 1.7f, i * 0.35f, null);
                c.pontos = new[] { V(x, 0, 108f - (i / 3) * 3f), V(-222f + (i % 3 - 1) * 1.6f, 0, 126f), V(-222f + (i % 3 - 1) * 1.6f, 0, 150f), destinos[i] };
                c.voltaAoComeco = false;
                c.gameObject.SetActive(false);
                voluntarios.Add(c);
            }
            cin.voluntarios = voluntarios.ToArray();

            // ------------------------------------------------------------ final
            var gFesta = Grupo(fi, "Festa");
            var famF = Familia(gFesta, FrenteDaTenda, 180f, true);
            var comemoram = famF.Select(a => a.GetComponentInChildren<Animator>()).Where(a => a != null).ToList();
            for (int i = 0; i < vol.Length; i++)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PastaDosPrefabs + "Personagens/" + vol[i] + ".prefab");
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, gFesta);
                float x = FrenteDaTenda.x - 6.5f + i * 2.6f;
                g.transform.SetPositionAndRotation(V(x, 0, FrenteDaTenda.z + 2.2f + Mathf.Abs(i - 2.5f) * 0.3f), Quaternion.Euler(0, 180 + (x - FrenteDaTenda.x) * 2f, 0));
                var an = g.GetComponentInChildren<Animator>();
                if (an != null) comemoram.Add(an);
            }
            cin.comemoram = comemoram.ToArray();
            var confete = TravessiaConstrutor.Particulas(gFesta, "Confete", 160, 2.2f, 9f, .35f, 1.4f, "Mostarda", "Vermelho", "Petroleo_Claro", "Verde", "Rosa", "Laranja");
            confete.transform.position = FrenteDaTenda + V(0, 5.5f, 1);
            confete.transform.eulerAngles = V(-90, 0, 0);
            cin.confete = confete;
            var gPedF = Grupo(fi, "Pedestres");
            var rotasF = new (Vector3 de, Vector3 ate)[]
            {
                (V(-60, 0, 122.3f), V(-150, 0, 122.3f)), (V(-140, 0, 121.7f), V(-50, 0, 121.7f)), (V(-80, 0, 79.8f), V(-150, 0, 79.8f)),
                (V(-150, 0, 79.2f), V(-60, 0, 79.2f)), (V(-95, 0, 122.8f), V(-180, 0, 122.8f)), (V(-200, 0, 121.8f), V(-235, 0, 121.8f)),
            };
            var pedF = new List<CaminhanteDaCinematica>();
            for (int i = 0; i < rotasF.Length; i++)
                pedF.Add(Caminhante(gPedF, figurantes[(i + 3) % figurantes.Length], rotasF[i].de, rotasF[i].ate, 1.3f, 0f, cin.trafego));
            cin.pedestresDoFinal = pedF.ToArray();

            // ------------------------------------------------------------ interface
            Interface(raiz.transform, cin);

            raiz.SetActive(false);
            TirarAsCenasAntigasDoBuild();
            EditorSceneManager.MarkSceneDirty(cena);
            GravarTextos();
            log.Add("Cinematica montada (desligada); abertura " + cin.abertura.Duracao + " s, final " + cin.final.Duracao + " s");
            return string.Join("\n", log);
        }

        static Transform Raiz(UnityEngine.SceneManagement.Scene cena, string nome)
        {
            var g = cena.GetRootGameObjects().FirstOrDefault(x => x.name == nome);
            return g != null ? g.transform : null;
        }

        static Transform Grupo(Transform pai, string nome)
        {
            var g = new GameObject(nome);
            g.transform.SetParent(pai, false);
            return g.transform;
        }

        static PlanoDoFilme[] Planos(Transform pai, DefPlano[] defs)
        {
            var gCams = Grupo(pai, "Cameras");
            var ruido = AssetDatabase.LoadAssetAtPath<NoiseSettings>("Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset");
            var lista = new List<PlanoDoFilme>();
            foreach (var d in defs)
            {
                var g = Grupo(gCams, "Plano_" + d.nome);
                var trilho = new GameObject("Caminho", typeof(SplineContainer));
                trilho.transform.SetParent(g, false);
                var sc = trilho.GetComponent<SplineContainer>();
                var sp = sc.Spline;
                sp.Clear();
                foreach (var p in d.caminho) sp.Add(new BezierKnot(new float3(p.x, p.y, p.z)), TangentMode.AutoSmooth);
                var alvo = Grupo(g, "Alvo");
                alvo.position = d.alvoDe;
                var camGo = new GameObject("Camera_" + d.nome);
                camGo.transform.SetParent(g, false);
                camGo.transform.position = d.caminho[0];
                var vcam = camGo.AddComponent<CinemachineCamera>();
                var lens = LensSettings.Default;
                lens.FieldOfView = 60f; lens.NearClipPlane = 0.3f; lens.FarClipPlane = 1000f;
                vcam.Lens = lens;
                vcam.Target.TrackingTarget = alvo;
                var dolly = camGo.AddComponent<CinemachineSplineDolly>();
                dolly.Spline = sc;
                dolly.PositionUnits = PathIndexUnit.Normalized;
                dolly.CameraPosition = 0f;
                dolly.CameraRotation = CinemachineSplineDolly.RotationMode.Default;
                dolly.Damping.Enabled = false;
                dolly.AutomaticDolly.Enabled = false;
                camGo.AddComponent<CinemachineHardLookAt>();
                var n = camGo.AddComponent<CinemachineBasicMultiChannelPerlin>();
                n.NoiseProfile = ruido;
                n.AmplitudeGain = 0.35f;
                n.FrequencyGain = 0.6f;
                lista.Add(new PlanoDoFilme { nome = d.nome, legenda = d.legenda, inicio = d.inicio, fim = d.fim, camera = vcam, dolly = dolly, alvo = alvo, alvoDe = d.alvoDe, alvoAte = d.alvoAte });
            }
            return lista.ToArray();
        }

        static TimelineAsset Timeline(string nome, PlanoDoFilme[] planos, PlayableDirector diretor)
        {
            string caminho = $"{Pasta}/{nome}.playable";
            AssetDatabase.DeleteAsset(caminho);
            var tl = ScriptableObject.CreateInstance<TimelineAsset>();
            tl.name = nome;
            AssetDatabase.CreateAsset(tl, caminho);
            var trilha = tl.CreateTrack<CinemachineTrack>(null, "Cameras");
            TimelineClip anterior = null;
            for (int i = 0; i < planos.Length; i++)
            {
                var p = planos[i];
                var clip = trilha.CreateClip<CinemachineShot>();
                clip.start = p.inicio;
                clip.duration = p.fim - p.inicio;
                clip.displayName = p.nome;
                var shot = (CinemachineShot)clip.asset;
                shot.DisplayName = p.nome;
                shot.VirtualCamera.exposedName = System.Guid.NewGuid().ToString("N");
                diretor.SetReferenceValue(shot.VirtualCamera.exposedName, p.camera);
                if (anterior != null)
                {
                    double sobra = anterior.end - clip.start;
                    if (sobra > 0) { clip.blendInDuration = sobra; anterior.blendOutDuration = sobra; }
                }
                anterior = clip;
            }
            EditorUtility.SetDirty(tl);
            AssetDatabase.SaveAssets();
            return tl;
        }

        static CaminhanteDaCinematica Caminhante(Transform pai, string prefab, Vector3 de, Vector3 ate, float velocidade, float espera, TrafegoDaCidade trafego)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PastaDosPrefabs + "Personagens/" + prefab + ".prefab");
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, pai);
            g.transform.SetPositionAndRotation(de, Quaternion.LookRotation(ate - de));
            var c = g.AddComponent<CaminhanteDaCinematica>();
            c.pontos = new[] { de, ate };
            c.velocidade = velocidade;
            c.espera = espera;
            c.trafego = trafego;
            return c;
        }

        static GameObject[] Familia(Transform pai, Vector3 centro, float giro, bool festa)
        {
            var membros = new (string prefab, float x, float z)[]
            {
                ("Personagens/Familia_Pai_Animado", -2.2f, 0.4f), ("Personagens/Familia_Mae_Animado", -0.7f, 0.5f),
                ("Personagens/Familia_FilhoMaisVelho_Animado", 0.6f, 0.1f), ("Personagens/Familia_Filha_Animado", 1.7f, 0.3f),
                ("Personagens/Familia_FilhoMaisNovo_Animado", 2.7f, 0.6f), ("Natureza/Cachorro_Caramelo", 3.6f, -0.3f),
            };
            var r = new List<GameObject>();
            var giroQ = Quaternion.Euler(0, giro, 0);
            foreach (var m in membros)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PastaDosPrefabs + m.prefab + ".prefab");
                if (pf == null) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, pai);
                // de frente pro "giro"; o x local vai pro lado
                Vector3 p = centro + giroQ * new Vector3(-m.x, 0, -m.z);
                g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, giro + (festa ? 0 : (m.x * 3f)), 0));
                r.Add(g);
            }
            return r.ToArray();
        }

        static Flutuante Boiar(GameObject g, AguaDaEnchente agua, float massa)
        {
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var rs = g.GetComponentsInChildren<Renderer>(true).Where(x => !(x is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) { Debug.LogWarning("[Cinemática] sem desenho, não boia: " + g.name); Object.DestroyImmediate(g); return null; }
            var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
            var caixa = g.AddComponent<BoxCollider>();
            caixa.center = g.transform.InverseTransformPoint(b.center);
            var esc = g.transform.lossyScale;
            caixa.size = new Vector3(Mathf.Max(0.3f, b.size.x / esc.x), b.size.y / esc.y, Mathf.Max(0.3f, b.size.z / esc.z));
            var corpo = g.AddComponent<Rigidbody>();
            corpo.mass = massa;
            corpo.isKinematic = true;
            corpo.interpolation = RigidbodyInterpolation.Interpolate;
            var f = g.AddComponent<Flutuante>();
            f.agua = agua;
            g.SetActive(false);
            return f;
        }

        static ParticleSystem Chuva(Transform pai)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chuva.mat");
            var go = new GameObject("Chuva");
            go.transform.SetParent(pai, false);
            go.transform.eulerAngles = new Vector3(72, 25, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 26f;
            main.startSize = .045f;
            main.maxParticles = 1400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emissao = ps.emission;
            emissao.rateOverTime = 1200;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Box;
            forma.scale = new Vector3(46, 40, 1);
            var render = go.GetComponent<ParticleSystemRenderer>();
            render.renderMode = ParticleSystemRenderMode.Stretch;
            render.lengthScale = 3f;
            render.velocityScale = .04f;
            render.sharedMaterial = mat;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = false;
            return ps;
        }

        static Image Cheia(Transform pai, string nome, Color cor)
        {
            var img = Imagem(nome, pai, null, cor, Vector2.zero, Vector2.zero);
            img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            return img;
        }

        static void Interface(Transform raiz, CinematicaDoHub cin)
        {
            PrepararIcones();
            var canvas = NovoCanvas("Interface_Da_Cinematica");
            canvas.transform.SetParent(raiz, false);
            canvas.sortingOrder = 400;
            cin.canvas = canvas.gameObject;
            var c = canvas.transform;
            cin.clarao = Cheia(c, "Clarao", new Color(1, 1, 1, 0));

            var legenda = Imagem("Painel_Da_Legenda", c, arredondado, C("Branco", .94f), new Vector2(0, 100), new Vector2(1500, 140));
            TravessiaConstrutor.Ancorar(legenda, new Vector2(.5f, 0));
            cin.painelDaLegenda = legenda.gameObject;
            cin.textoDaLegenda = Texto("Texto", legenda.transform, "", 48, C("Petroleo"), new Vector2(-110, 0), new Vector2(1220, 124));
            cin.textoDaLegenda.resizeTextForBestFit = true; cin.textoDaLegenda.resizeTextMinSize = 28; cin.textoDaLegenda.resizeTextMaxSize = 48;
            var ouvir = Botao("Botao_Ouvir", legenda.transform, "Ouvir", "Petroleo_Claro", new Vector2(615, 0), new Vector2(220, 110), 38);
            UnityEventTools.AddPersistentListener(ouvir.onClick, cin.Ouvir);
            cin.botaoOuvir = ouvir.gameObject;

            var pular = Botao("Botao_Pular", c, "Pular", "Branco", new Vector2(-150, -75), new Vector2(240, 96), 40);
            TravessiaConstrutor.Ancorar(pular, new Vector2(1, 1));
            UnityEventTools.AddPersistentListener(pular.onClick, cin.Pular);
            cin.botaoPular = pular.gameObject;

            var tela = Imagem("Tela_Final", c, null, C("Petroleo", .95f), Vector2.zero, Vector2.zero, true);
            tela.rectTransform.anchorMin = Vector2.zero; tela.rectTransform.anchorMax = Vector2.one;
            tela.rectTransform.offsetMin = tela.rectTransform.offsetMax = Vector2.zero;
            cin.telaFinal = tela.gameObject;
            Texto("Titulo", tela.transform, HistoriaConstrutor.TituloDoFinal, 92, C("Branco"), new Vector2(0, 450), new Vector2(1700, 120));
            cin.textoDoTotal = Texto("Total", tela.transform, "", 42, C("Mostarda_Clara"), new Vector2(0, 375), new Vector2(1400, 60), FontStyle.Normal);
            cin.formatoDoTotal = HistoriaConstrutor.TotalDoFinal;
            var grade = Ret("Verbetes", tela.transform, new Vector2(0, -20), new Vector2(1760, 740));
            var layout = grade.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(205, 138);
            layout.spacing = new Vector2(12, 10);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 8;
            cin.gradeDosVerbetes = grade;
            var modelo = Imagem("Modelo_Verbete", grade, arredondado, C("Branco", .96f), Vector2.zero, new Vector2(205, 138));
            var figura = Imagem("Figura", modelo.transform, null, Color.white, new Vector2(0, 26), new Vector2(170, 74));
            figura.preserveAspect = true;
            var palavra = Texto("Palavra", modelo.transform, "", 28, C("Petroleo"), new Vector2(0, -40), new Vector2(200, 56));
            palavra.resizeTextForBestFit = true; palavra.resizeTextMinSize = 22; palavra.resizeTextMaxSize = 28;
            palavra.lineSpacing = 0.85f;
            modelo.gameObject.SetActive(false);
            cin.modeloDoVerbete = modelo.gameObject;
            var voltar = Botao("Botao_Voltar_Ao_Hub", tela.transform, HistoriaConstrutor.BotaoDoFinal, "Verde", new Vector2(0, -455), new Vector2(460, 110), 48);
            UnityEventTools.AddPersistentListener(voltar.onClick, cin.VoltarAoHub);
            tela.gameObject.SetActive(false);

            cin.preto = Cheia(c, "Preto", Color.black);
        }

        // As cenas antigas (Abertura, Final) ficam no projeto, mas saem do Build Settings.
        public static void TirarAsCenasAntigasDoBuild()
        {
            var cenas = EditorBuildSettings.scenes.Where(s => !s.path.EndsWith("/Abertura.unity") && !s.path.EndsWith("/Final.unity")).ToArray();
            if (cenas.Length != EditorBuildSettings.scenes.Length) EditorBuildSettings.scenes = cenas;
        }

        static void GravarTextos()
        {
            var linhas = new List<string> { "Textos da abertura e do final (cena do Hub). NÃO vêm do glossário: revisar com a coordenação.", "", "Abertura:" };
            linhas.AddRange(LegendasDaAbertura.Select(l => "  " + l));
            linhas.Add(""); linhas.Add("Final:");
            linhas.AddRange(LegendasDoFinal.Select(l => "  " + l));
            linhas.Add("  " + HistoriaConstrutor.TituloDoFinal);
            linhas.Add("  " + HistoriaConstrutor.TotalDoFinal);
            linhas.Add("  botão: " + HistoriaConstrutor.BotaoDoFinal);
            System.IO.File.WriteAllLines("Temp/historia_textos.txt", linhas);
        }
    }
}
