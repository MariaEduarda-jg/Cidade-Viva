using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static CidadeViva.EditorArte.MenuConstrutor;

namespace CidadeViva.EditorArte
{
    // Loja mínima do Hub (versão final): acessórios feitos com formas da paleta (Prefabs/Art/Loja),
    // figura de cada item (o personagem do Hub vestido, fotografado), o catálogo em
    // Assets/Resources/CatalogoDaLoja.asset e o painel da loja (chamado pelo MenuConstrutor.PainelDoHub).
    public static class LojaConstrutor
    {
        const string CaminhoDoCatalogo = "Assets/Resources/CatalogoDaLoja.asset";
        const string PastaDosIcones = "Assets/Art/UI/Loja";
        const string Personagem = "Assets/Prefabs/Art/Personagens/Familia_FilhoMaisVelho_Animado.prefab";
        public const int IndiceDaCamiseta = 0;

        struct Def
        {
            public string id, nome, cor, osso; public TipoDeItemDaLoja tipo; public int preco; public Vector3 naCabeca;
        }

        public const int IndiceDaCalca = 2;

        // Onde fica cada acessório, a partir do osso (cabeça ou tronco), medido com o cabelo novo.
        public static readonly Vector3 PosBone = new Vector3(0, .41f, -.03f), PosChapeu = new Vector3(0, .5f, -.02f),
            PosOculos = new Vector3(0, .19f, .255f), PosLaco = new Vector3(.15f, .47f, .02f), PosFone = new Vector3(0, .2f, -.03f),
            PosMochila = new Vector3(0, .05f, -.2f), PosCoroa = new Vector3(0, .47f, -.02f);

        // Loja maior (2026-12-04): 17 itens, 1.210 moedas no total. Uma passada pela campanha dá ~800 moedas
        // (31 níveis, 10 por estrela nova, +30 por etapa); com 3 estrelas em todos os níveis da campanha, 1.080;
        // com os extras (Travessia e Corre) também, 1.380. Ou seja: pra ter tudo, é preciso voltar e buscar 3 estrelas.
        static readonly Def[] Itens =
        {
            new Def { id = "camiseta_vermelha", nome = "Camiseta vermelha", tipo = TipoDeItemDaLoja.Roupa, preco = 50, cor = "Vermelho" },
            new Def { id = "camiseta_amarela", nome = "Camiseta amarela", tipo = TipoDeItemDaLoja.Roupa, preco = 50, cor = "Mostarda" },
            new Def { id = "camiseta_azul", nome = "Camiseta azul", tipo = TipoDeItemDaLoja.Roupa, preco = 50, cor = "Petroleo_Claro" },
            new Def { id = "camiseta_rosa", nome = "Camiseta rosa", tipo = TipoDeItemDaLoja.Roupa, preco = 50, cor = "Rosa" },
            new Def { id = "camiseta_laranja", nome = "Camiseta laranja", tipo = TipoDeItemDaLoja.Roupa, preco = 60, cor = "Laranja" },
            new Def { id = "calca_jeans", nome = "Calça jeans", tipo = TipoDeItemDaLoja.Calca, preco = 50, cor = "Azul" },
            new Def { id = "calca_preta", nome = "Calça preta", tipo = TipoDeItemDaLoja.Calca, preco = 50, cor = "Grafite" },
            new Def { id = "cabelo_castanho", nome = "Cabelo castanho", tipo = TipoDeItemDaLoja.Cabelo, preco = 50, cor = "Marrom" },
            new Def { id = "cabelo_loiro", nome = "Cabelo loiro", tipo = TipoDeItemDaLoja.Cabelo, preco = 50, cor = "Mostarda" },
            new Def { id = "cabelo_azul", nome = "Cabelo azul", tipo = TipoDeItemDaLoja.Cabelo, preco = 80, cor = "Azul" },
            new Def { id = "bone", nome = "Boné", tipo = TipoDeItemDaLoja.Acessorio, preco = 50, naCabeca = PosBone },
            new Def { id = "laco", nome = "Laço", tipo = TipoDeItemDaLoja.Acessorio, preco = 50, naCabeca = PosLaco },
            new Def { id = "chapeu_de_festa", nome = "Chapéu de festa", tipo = TipoDeItemDaLoja.Acessorio, preco = 60, naCabeca = PosChapeu },
            new Def { id = "oculos", nome = "Óculos escuros", tipo = TipoDeItemDaLoja.Rosto, preco = 60, naCabeca = PosOculos },
            new Def { id = "fone", nome = "Fone de ouvido", tipo = TipoDeItemDaLoja.Acessorio, preco = 70, naCabeca = PosFone },
            new Def { id = "mochila", nome = "Mochila", tipo = TipoDeItemDaLoja.Acessorio, preco = 80, naCabeca = PosMochila, osso = "Torso" },
            new Def { id = "coroa", nome = "Coroa de festa", tipo = TipoDeItemDaLoja.Acessorio, preco = 300, naCabeca = PosCoroa },
        };



        [MenuItem("Cidade Viva/Hub/Reconstruir os itens da loja")]
        public static CatalogoDaLoja Gerar()
        {
            ArtePaleta.GarantirPasta(PastaDosIcones);
            ArtePaleta.GarantirPasta("Assets/Resources");
            var acessorios = new Dictionary<string, GameObject>
            {
                ["bone"] = Acessorio("Bone", r =>
                {
                    // Copa maior desde o cabelo novo (2026-12-04), pra cobrir o cabelo.
                    F.M(r, "Copa", "Semiesfera", "Vermelho", F.V(0, 0, 0), F.V(.68f, .52f, .72f));
                    F.Cubo(r, "Aba", "Vermelho", F.V(0, .02f, .42f), F.V(.48f, .03f, .24f));
                    F.Esfera(r, "Botao", "Branco", F.V(0, .26f, 0), F.V(.05f, .035f, .05f));
                }),
                ["oculos"] = Acessorio("Oculos", r =>
                {
                    foreach (float x in new[] { -.1f, .1f })
                    {
                        F.Cilindro(r, "Aro", "Grafite", F.V(x, 0, 0), F.V(.16f, .015f, .16f), F.V(90, 0, 0));
                        F.Cilindro(r, "Lente", "Petroleo_Escuro", F.V(x, 0, .008f), F.V(.135f, .015f, .135f), F.V(90, 0, 0));
                    }
                    F.Cubo(r, "Ponte", "Grafite", F.V(0, .02f, 0), F.V(.06f, .02f, .02f));
                    foreach (float x in new[] { -.235f, .235f })
                        F.Cubo(r, "Haste", "Grafite", F.V(x, .02f, -.13f), F.V(.015f, .02f, .26f));
                    foreach (float x in new[] { -.205f, .205f })
                        F.Cubo(r, "Canto", "Grafite", F.V(x, .02f, 0), F.V(.07f, .02f, .02f));
                }),
                ["laco"] = Acessorio("Laco", r =>
                {
                    F.Esfera(r, "No", "Vermelho", F.V(0, 0, 0), F.V(.11f, .11f, .1f));
                    F.Esfera(r, "Lado_E", "Rosa", F.V(-.14f, .02f, 0), F.V(.24f, .17f, .08f), F.V(0, 0, -18));
                    F.Esfera(r, "Lado_D", "Rosa", F.V(.14f, .02f, 0), F.V(.24f, .17f, .08f), F.V(0, 0, 18));
                }),
                ["fone"] = Acessorio("Fone", r =>
                {
                    // Arco mais alto que largo, pra passar por cima do cabelo novo.
                    const int partes = 15; const float raio = .3f, altura = .44f;
                    for (int i = 0; i < partes; i++)
                    {
                        float a = Mathf.PI * i / (partes - 1);
                        float giro = Mathf.Atan2(Mathf.Cos(a) * altura, -Mathf.Sin(a) * raio) * Mathf.Rad2Deg;
                        F.Cubo(r, "Arco", "Grafite", F.V(Mathf.Cos(a) * raio, Mathf.Sin(a) * altura, 0), F.V(.09f, .04f, .08f), F.V(0, 0, giro));
                    }
                    foreach (float x in new[] { -raio, raio })
                    {
                        F.Cilindro(r, "Concha", "Azul", F.V(x, -.02f, 0), F.V(.17f, .035f, .17f), F.V(0, 0, 90));
                        F.Cilindro(r, "Almofada", "Grafite", F.V(x * .93f, -.02f, 0), F.V(.15f, .02f, .15f), F.V(0, 0, 90));
                    }
                }),
                ["mochila"] = Acessorio("Mochila", r =>
                {
                    F.Cubo(r, "Corpo", "Laranja", F.V(0, 0, 0), F.V(.36f, .4f, .16f));
                    F.Esfera(r, "Tampa", "Laranja", F.V(0, .19f, 0), F.V(.36f, .1f, .16f));
                    F.Cubo(r, "Bolso", "Mostarda", F.V(0, -.07f, -.09f), F.V(.26f, .16f, .05f));
                    foreach (float x in new[] { -.11f, .11f })
                        F.Cubo(r, "Alca", "Grafite", F.V(x, .2f, .12f), F.V(.05f, .025f, .22f));
                }),
                ["coroa"] = Acessorio("Coroa", r =>
                {
                    F.Cilindro(r, "Aro", "Mostarda", F.V(0, 0, 0), F.V(.46f, .05f, .46f));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 2 / 8;
                        F.M(r, "Ponta", "Cone", "Mostarda", F.V(Mathf.Sin(a) * .2f, .1f, Mathf.Cos(a) * .2f), F.V(.09f, .12f, .09f));
                    }
                    F.Esfera(r, "Joia", "Vermelho", F.V(0, .01f, .23f), F.V(.06f, .06f, .03f));
                    F.Esfera(r, "Joia", "Azul", F.V(-.13f, .01f, .19f), F.V(.045f, .045f, .03f));
                    F.Esfera(r, "Joia", "Azul", F.V(.13f, .01f, .19f), F.V(.045f, .045f, .03f));
                }),
                ["chapeu_de_festa"] = Acessorio("Chapeu_De_Festa", r =>
                {
                    F.M(r, "Cone", "Cone", "Rosa", F.V(0, 0, 0), F.V(.46f, .7f, .46f));
                    F.M(r, "Listra", "Cone", "Mostarda", F.V(0, .1f, 0), F.V(.36f, .2f, .36f));
                    F.Esfera(r, "Pompom", "Mostarda", F.V(0, .36f, 0), F.V(.1f, .1f, .1f));
                }),
            };

            var catalogo = AssetDatabase.LoadAssetAtPath<CatalogoDaLoja>(CaminhoDoCatalogo);
            if (catalogo == null)
            {
                catalogo = ScriptableObject.CreateInstance<CatalogoDaLoja>();
                AssetDatabase.CreateAsset(catalogo, CaminhoDoCatalogo);
            }
            catalogo.moedasPorEstrela = 10;
            catalogo.itens = Itens.Select(d => new ItemDaLoja
            {
                id = d.id, nome = d.nome, tipo = d.tipo, preco = d.preco, posicaoNaCabeca = d.naCabeca, osso = d.osso ?? "",
                corDaRoupa = d.cor != null ? ArtePaleta.Mat(d.cor) : null,
                acessorio = acessorios.TryGetValue(d.id, out var go) ? go : null,
            }).ToList();
            foreach (var item in catalogo.itens) item.icone = Icone(item);
            EditorUtility.SetDirty(catalogo);
            AssetDatabase.SaveAssets();
            return catalogo;
        }

        static GameObject Acessorio(string nome, System.Action<Transform> montar)
        {
            var raiz = F.Grupo("Acessorio_" + nome);
            montar(raiz.transform);
            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            F.Salvar(raiz, "Loja");
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{ArteImportador.PastaPrefabs}/Loja/Acessorio_{nome}.prefab");
        }

        // Fotografa o personagem do Hub (parado) vestindo o item: é a figura do cartão na loja.
        static Sprite Icone(ItemDaLoja item)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Personagem));
            go.transform.position = new Vector3(0, -500, 0);
            var animator = go.GetComponentInChildren<Animator>();
            var parado = animator != null && animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.ToLower().Contains("idle")) : null;
            if (parado != null) parado.SampleAnimation(animator.gameObject, 0f);
            var corpo = go.GetComponentInChildren<SkinnedMeshRenderer>();
            var cabeca = go.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            if (item.corDaRoupa != null)
            {
                var mats = corpo.sharedMaterials;
                if (item.tipo == TipoDeItemDaLoja.Roupa) mats[IndiceDaCamiseta] = item.corDaRoupa;
                if (item.tipo == TipoDeItemDaLoja.Calca) mats[IndiceDaCalca] = item.corDaRoupa;
                corpo.sharedMaterials = mats;
                var cabelo = cabeca.Find("Cabelo");
                if (item.tipo == TipoDeItemDaLoja.Cabelo && cabelo != null) cabelo.GetComponent<Renderer>().sharedMaterial = item.corDaRoupa;
            }
            bool nasCostas = !string.IsNullOrEmpty(item.osso) && item.osso != "Head";
            if (item.acessorio != null)
            {
                var osso = nasCostas ? go.GetComponentsInChildren<Transform>().First(t => t.name == item.osso) : cabeca;
                var a = (GameObject)PrefabUtility.InstantiatePrefab(item.acessorio);
                a.transform.SetPositionAndRotation(osso.position + go.transform.rotation * item.posicaoNaCabeca, go.transform.rotation);
                a.transform.SetParent(osso, true);
            }

            var cam = new GameObject("Camera_Do_Icone").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ArtePaleta.Cor("Mostarda_Clara");
            cam.fieldOfView = 28f;
            bool roupa = item.tipo == TipoDeItemDaLoja.Roupa, calca = item.tipo == TipoDeItemDaLoja.Calca;
            bool cabeca2 = item.tipo == TipoDeItemDaLoja.Acessorio && !nasCostas;
            Vector3 alvo = go.transform.position + new Vector3(0, calca ? .75f : roupa || nasCostas ? .95f : cabeca2 ? 1.42f : 1.32f, .05f);
            cam.transform.position = alvo + new Vector3(.55f, .2f, calca ? 2.9f : roupa || nasCostas ? 2.6f : cabeca2 ? 2.3f : 1.9f);
            if (nasCostas) cam.transform.position = alvo + new Vector3(-.9f, .3f, -2.4f);
            cam.transform.LookAt(alvo);
            var luz = new GameObject("Luz_Do_Icone").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.transform.rotation = Quaternion.Euler(30, 200, 0);
            luz.intensity = 1.1f;

            const int tam = 256;
            var rt = new RenderTexture(tam, tam, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(tam, tam, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, tam, tam), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(luz.gameObject);
            Object.DestroyImmediate(go);
            rt.Release();

            string caminho = $"{PastaDosIcones}/icone_{item.id}.png";
            File.WriteAllBytes(caminho, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(caminho);
            var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
            imp.textureType = TextureImporterType.Sprite;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
        }

        // ------------------------------------------------------------------ jogador e painel

        // Chamado pelo HubConstrutor.Jogador: o personagem do Hub veste o que o perfil escolheu.
        public static void ConfigurarJogador(GameObject jogador, GameObject visual)
        {
            var roupa = jogador.GetComponent<RoupaDoJogador>();
            if (roupa == null) roupa = jogador.AddComponent<RoupaDoJogador>();
            roupa.visual = visual.transform;
            roupa.corpo = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            roupa.indiceDaCamiseta = IndiceDaCamiseta;
            roupa.cabeca = visual.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head");
        }

        // Chamado pelo MenuConstrutor.PainelDoHub: contador de moedas, botão "Loja" e o painel.
        public static void Painel(Canvas canvas)
        {
            if (Loja.Catalogo == null || AssetDatabase.LoadAssetAtPath<CatalogoDaLoja>(CaminhoDoCatalogo) == null) Gerar();
            var loja = canvas.gameObject.AddComponent<LojaDoHub>();

            // Contador (embaixo do Álbum) e botão "Loja".
            // Na coluna da direita, embaixo do Álbum (2026-11-30: menores).
            var contador = Imagem("Contador_De_Moedas", canvas.transform, arredondado, C("Branco", .94f), new Vector2(-118, -178), new Vector2(200, 58));
            TravessiaConstrutor.Ancorar(contador, new Vector2(1, 1));
            Imagem("Moeda", contador.transform, S("ui_moeda"), Color.white, new Vector2(-66, 0), new Vector2(44, 44));
            loja.contadorDoHub = Texto("Texto", contador.transform, "0", 34, C("Petroleo_Escuro"), new Vector2(22, 0), new Vector2(130, 52));
            var botao = Botao("Botao_Loja", canvas.transform, "Loja", "Rosa", new Vector2(-118, -258), new Vector2(200, 84), 40);
            TravessiaConstrutor.Ancorar(botao, new Vector2(1, 1));
            UnityEventTools.AddPersistentListener(botao.onClick, loja.Abrir);

            // Painel: fundo escuro, cartão com título, moedas, grade de itens e "Voltar".
            var painel = Imagem("Painel_Da_Loja", canvas.transform, null, new Color(0, 0, 0, .55f), Vector2.zero, Vector2.zero, true);
            painel.rectTransform.anchorMin = Vector2.zero; painel.rectTransform.anchorMax = Vector2.one;
            painel.rectTransform.offsetMin = painel.rectTransform.offsetMax = Vector2.zero;
            loja.painel = painel.gameObject;
            var cartao = Imagem("Cartao", painel.transform, arredondado, C("Branco", .97f), new Vector2(0, -10), new Vector2(1600, 960), true);
            Texto("Titulo", cartao.transform, "Loja", 80, C("Petroleo"), new Vector2(0, 410), new Vector2(600, 110));
            var voltar = Botao("Botao_Voltar", cartao.transform, "", "Petroleo_Claro", new Vector2(-710, 405), new Vector2(120, 120), 0, S("ui_seta_voltar"), circulo);
            UnityEventTools.AddPersistentListener(voltar.onClick, loja.Fechar);
            var moedas = Imagem("Moedas", cartao.transform, arredondado, C("Mostarda_Clara"), new Vector2(600, 410), new Vector2(300, 90));
            Imagem("Moeda", moedas.transform, S("ui_moeda"), Color.white, new Vector2(-95, 0), new Vector2(66, 66));
            loja.moedasDoPainel = Texto("Texto", moedas.transform, "0", 52, C("Petroleo_Escuro"), new Vector2(35, 0), new Vector2(190, 80));

            var grade = Ret("Itens", cartao.transform, new Vector2(0, -20), new Vector2(1520, 720));
            var layout = grade.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(350, 345);
            layout.spacing = new Vector2(24, 24);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            loja.grade = grade;

            var modelo = Imagem("Modelo_Item", grade, arredondado, C("Areia"), Vector2.zero, new Vector2(350, 345));
            Imagem("Icone", modelo.transform, null, Color.white, new Vector2(0, 62), new Vector2(190, 190));
            var nome = Texto("Nome", modelo.transform, "", 32, C("Petroleo_Escuro"), new Vector2(0, -52), new Vector2(330, 44));
            nome.resizeTextForBestFit = true; nome.resizeTextMinSize = 20; nome.resizeTextMaxSize = 32;
            var preco = Imagem("Preco", modelo.transform, arredondado, C("Branco", .9f), new Vector2(110, 148), new Vector2(120, 50));
            Imagem("Moeda", preco.transform, S("ui_moeda"), Color.white, new Vector2(-34, 0), new Vector2(38, 38));
            Texto("Texto", preco.transform, "0", 32, C("Petroleo_Escuro"), new Vector2(18, 0), new Vector2(70, 44));
            var vestido = Imagem("Vestido", modelo.transform, arredondado, C("Verde"), new Vector2(-100, 148), new Vector2(130, 46));
            Texto("Texto", vestido.transform, "vestido", 26, C("Branco"), Vector2.zero, new Vector2(124, 40));
            Botao("Botao", modelo.transform, "Comprar", "Verde", new Vector2(0, -122), new Vector2(260, 78), 36);
            modelo.gameObject.SetActive(false);
            loja.modeloDeItem = modelo.gameObject;

            loja.mensagem = Texto("Mensagem", cartao.transform, "", 36, C("Cinza_Escuro"), new Vector2(0, -425), new Vector2(1400, 60), FontStyle.Normal);
            painel.gameObject.SetActive(false);
        }
    }
}
