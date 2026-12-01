using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static CidadeViva.EditorArte.MenuConstrutor;

namespace CidadeViva.EditorArte
{
    // Mapa do Hub (2026-11-26): o HubConstrutor, ao montar o chão e os prédios, anota aqui o que vai pro desenho
    // (Ret, RetGirado, Circ, Anel, Linha, Rotulo). No fim, Desenhar() pinta uma imagem do Plano Piloto visto de
    // cima (Assets/Art/UI/Mapa/mapa_do_hub.png) na mesma escala do mundo, e Interface() monta o botão "Mapa"
    // e a tela do mapa (MapaDoHub). As cores são as do mapa, não as da paleta 3D.
    public static class MapaDoHubConstrutor
    {
        const string CaminhoDaImagem = "Assets/Art/UI/Mapa/mapa_do_hub.png";
        const string CaminhoDoDetalhe = "Assets/Art/UI/Mapa/mapa_da_superquadra.png";
        // Quadro ampliado da superquadra (2026-11-30): a quadra, o Eixinho e a beira do lago.
        public static readonly Rect MundoDetalhe = Rect.MinMaxRect(25f, -33f, 100f, 37f);
        // O pedaço do mundo que o mapa mostra (x e z). 4:3, como a imagem.
        public static readonly Rect Mundo = Rect.MinMaxRect(-90f, -100f, 270f, 170f);
        const int Largura = 1440, Altura = 1080;

        public static readonly Color Fundo = Hex("CFE2A0"), Grama = Hex("B5D682"), Agua = Hex("86C3E8"), Via = Hex("A3A6AB"),
            Ciclovia = Hex("D98C6A"), Calcada = Hex("ECE5D3"), Predio = Hex("FFFFFF"), Bloco = Hex("F4EEDB"), Escola = Hex("F2C14E"),
            Comercio = Hex("EE9F5C"), Monumento = Hex("FBFBF7"), Borda = Hex("6E7B85");

        struct Peca
        {
            public int tipo; // 0 ret girado, 1 círculo, 2 anel, 3 linha
            public Vector2 c, tam;
            public float giro, raio, esp;
            public Vector2[] pts;
            public Color cor;
        }

        struct Rotulo { public string texto; public Vector2 pos; public int tamanho; public bool claro; }

        static readonly List<Peca> pecas = new List<Peca>();
        static readonly List<Rotulo> rotulos = new List<Rotulo>();
        static readonly List<Rotulo> rotulosDoDetalhe = new List<Rotulo>();

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out Color c); return c; }

        public static void Comecar() { pecas.Clear(); rotulos.Clear(); rotulosDoDetalhe.Clear(); }

        public static void Ret(float x0, float z0, float x1, float z1, Color cor) =>
            pecas.Add(new Peca { tipo = 0, c = new Vector2((x0 + x1) / 2f, (z0 + z1) / 2f), tam = new Vector2(Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0)), cor = cor });

        // Retângulo de largura tam.x (em x local) e fundo tam.y (em z local), girado giroY graus como um objeto da cena.
        public static void RetGirado(Vector3 centro, Vector2 tam, float giroY, Color cor) =>
            pecas.Add(new Peca { tipo = 0, c = new Vector2(centro.x, centro.z), tam = tam, giro = giroY, cor = cor });

        public static void Circ(float x, float z, float raio, Color cor) =>
            pecas.Add(new Peca { tipo = 1, c = new Vector2(x, z), raio = raio, cor = cor });

        public static void Anel(float x, float z, float raio, float esp, Color cor) =>
            pecas.Add(new Peca { tipo = 2, c = new Vector2(x, z), raio = raio, esp = esp, cor = cor });

        public static void Linha(Color cor, float esp, params Vector2[] pts) =>
            pecas.Add(new Peca { tipo = 3, pts = pts, esp = esp, cor = cor });

        public static void Escrever(string texto, float x, float z, int tamanho = 24, bool claro = false) =>
            rotulos.Add(new Rotulo { texto = texto, pos = new Vector2(x, z), tamanho = tamanho, claro = claro });

        // Nome que só aparece no quadro ampliado da superquadra.
        public static void EscreverNoDetalhe(string texto, float x, float z, int tamanho = 26, bool claro = false) =>
            rotulosDoDetalhe.Add(new Rotulo { texto = texto, pos = new Vector2(x, z), tamanho = tamanho, claro = claro });

        // ------------------------------------------------------------------ a imagem

        public static Sprite Desenhar() => Desenhar(Mundo, Largura, Altura, CaminhoDaImagem);

        public static Sprite DesenharDetalhe() => Desenhar(MundoDetalhe, 1050, 980, CaminhoDoDetalhe);

        static Sprite Desenhar(Rect Mundo, int Largura, int Altura, string CaminhoDaImagem)
        {
            var px = new Color[Largura * Altura];
            for (int i = 0; i < px.Length; i++) px[i] = Fundo;
            float escala = Largura / Mundo.width; // pixels por metro
            foreach (var p in pecas)
            {
                // Caixa da peça em pixels.
                Vector2 min, max;
                switch (p.tipo)
                {
                    case 0:
                        float m = (p.tam.magnitude) / 2f;
                        min = p.c - Vector2.one * m; max = p.c + Vector2.one * m; break;
                    case 1:
                    case 2:
                        min = p.c - Vector2.one * (p.raio + p.esp); max = p.c + Vector2.one * (p.raio + p.esp); break;
                    default:
                        min = p.pts[0]; max = p.pts[0];
                        foreach (var q in p.pts) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
                        min -= Vector2.one * p.esp; max += Vector2.one * p.esp; break;
                }
                int x0 = Mathf.Max(0, Mathf.FloorToInt((min.x - Mundo.xMin) * escala)), x1 = Mathf.Min(Largura - 1, Mathf.CeilToInt((max.x - Mundo.xMin) * escala));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((min.y - Mundo.yMin) * escala)), y1 = Mathf.Min(Altura - 1, Mathf.CeilToInt((max.y - Mundo.yMin) * escala));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        // 4 amostras por pixel (bordas suaves).
                        int dentro = 0;
                        for (int s = 0; s < 4; s++)
                        {
                            var w = new Vector2(Mundo.xMin + (x + .25f + .5f * (s & 1)) / escala, Mundo.yMin + (y + .25f + .5f * (s >> 1)) / escala);
                            if (Dentro(p, w)) dentro++;
                        }
                        if (dentro == 0) continue;
                        int i = y * Largura + x;
                        px[i] = Color.Lerp(px[i], p.cor, dentro / 4f * p.cor.a);
                        px[i].a = 1f;
                    }
            }
            var tex = new Texture2D(Largura, Altura, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            ArtePaleta.GarantirPasta(Path.GetDirectoryName(CaminhoDaImagem).Replace('\\', '/'));
            File.WriteAllBytes(CaminhoDaImagem, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(CaminhoDaImagem, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(CaminhoDaImagem);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(CaminhoDaImagem);
        }

        static bool Dentro(Peca p, Vector2 w)
        {
            switch (p.tipo)
            {
                case 0:
                    Vector2 d = w - p.c;
                    // Giro de objeto (graus em volta de Y, horário visto de cima): leva o ponto pro espaço local.
                    float a = p.giro * Mathf.Deg2Rad;
                    float lx = d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a);
                    float lz = d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a);
                    return Mathf.Abs(lx) <= p.tam.x / 2f && Mathf.Abs(lz) <= p.tam.y / 2f;
                case 1:
                    return (w - p.c).sqrMagnitude <= p.raio * p.raio;
                case 2:
                    float r = (w - p.c).magnitude;
                    return Mathf.Abs(r - p.raio) <= p.esp / 2f;
                default:
                    for (int i = 1; i < p.pts.Length; i++)
                        if (DistanciaAoTrecho(w, p.pts[i - 1], p.pts[i]) <= p.esp / 2f) return true;
                    return false;
            }
        }

        static float DistanciaAoTrecho(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        // ------------------------------------------------------------------ a tela

        public struct LugarDoMapa
        {
            public string nome, objeto, cor;
        }

        // Botão "Mapa" (pequeno, só o desenho e o M) no canto de baixo à esquerda, a tela do mapa (escondida) e o
        // escurecer das viagens. Na tela: o Plano Piloto à esquerda, a superquadra ampliada no meio (com as 4 áreas
        // nas cores delas e o nome de cada uma) e a lista "Ir para:" à direita.
        public static void Interface(Sprite imagem, Sprite detalhe, LugarDoMapa[] lugares)
        {
            var canvas = GameObject.Find("UI_Hub").transform;
            var jogador = GameObject.Find("Player");
            var mapa = canvas.gameObject.AddComponent<MapaDoHub>();
            mapa.jogador = jogador != null ? jogador.transform : null;
            mapa.mundo = Mundo;
            mapa.mundoDetalhe = MundoDetalhe;

            mapa.botaoMapa = Botao("Botao_Mapa", canvas, "", "Petroleo_Claro", new Vector2(80, 82), new Vector2(118, 118), 0, detalhe);
            TravessiaConstrutor.Ancorar(mapa.botaoMapa, Vector2.zero);
            var letraM = Texto("Tecla", mapa.botaoMapa.transform.Find("Frente"), "M", 38, C("Branco"), new Vector2(36, -34), new Vector2(50, 50));
            var contornoM = letraM.gameObject.AddComponent<Outline>();
            contornoM.effectColor = new Color(0, 0, 0, .6f);
            contornoM.effectDistance = new Vector2(2, -2);

            var painel = Imagem("Tela_Do_Mapa", canvas, arredondado, C("Petroleo_Escuro", .95f), Vector2.zero, new Vector2(1920, 1080), true);
            mapa.painel = painel.gameObject;
            Texto("Titulo", painel.transform, "Mapa", 56, C("Branco"), new Vector2(0, 492), new Vector2(1100, 80));
            Texto("Dica", painel.transform, "Toque num lugar pra ir até lá.", 30, C("Mostarda_Clara"), new Vector2(0, 438), new Vector2(1100, 44), FontStyle.Normal);
            mapa.botaoFechar = Botao("Botao_Fechar_Mapa", painel.transform, "", "Petroleo_Claro", new Vector2(-850, 460), new Vector2(120, 120), 0, S("ui_seta_voltar"), circulo);

            // Plano Piloto inteiro.
            Texto("Titulo_Plano_Piloto", painel.transform, "Plano Piloto", 36, C("Branco"), new Vector2(-520, 285), new Vector2(600, 50));
            var desenho = Imagem("Desenho", painel.transform, imagem, Color.white, new Vector2(-520, -50), new Vector2(800, 600));
            desenho.preserveAspect = false;
            mapa.desenho = (RectTransform)desenho.transform;
            Rotulos(desenho.transform, rotulos, Mundo, 800f, 26);

            // A superquadra ampliada.
            float alturaDetalhe = 640f * MundoDetalhe.height / MundoDetalhe.width;
            Texto("Titulo_Superquadra", painel.transform, "A superquadra", 36, C("Branco"), new Vector2(250, 285), new Vector2(600, 50));
            var desenhoDetalhe = Imagem("Desenho_Da_Superquadra", painel.transform, detalhe, Color.white, new Vector2(250, -50), new Vector2(640, alturaDetalhe));
            desenhoDetalhe.preserveAspect = false;
            mapa.desenhoDetalhe = (RectTransform)desenhoDetalhe.transform;
            Rotulos(desenhoDetalhe.transform, rotulosDoDetalhe, MundoDetalhe, 640f, 26);

            Vector2 Em(Rect m, float largura, Vector3 w) => new Vector2((w.x - m.center.x) * largura / m.width, (w.z - m.center.y) * largura / m.width);

            var lista = new List<MapaDoHub.LugarNoMapa>();
            Texto("Ir_Para", painel.transform, "Ir para:", 40, C("Branco"), new Vector2(770, 240), new Vector2(300, 60));
            for (int i = 0; i < lugares.Length; i++)
            {
                var l = lugares[i];
                var area = GameObject.Find(l.objeto);
                if (area == null) { Debug.LogError("[Mapa] Área não encontrada: " + l.objeto); continue; }
                var b = Botao("Lugar_" + l.objeto, desenho.transform, "", l.cor, Em(Mundo, 800f, area.transform.position), new Vector2(30, 30), 0, null, circulo);

                // No quadro ampliado: bolinha grande e o nome do lado de dentro da quadra (não sai do quadro).
                Vector2 noDetalhe = Em(MundoDetalhe, 640f, area.transform.position);
                var bd = Botao("Detalhe_" + l.objeto, desenhoDetalhe.transform, "", l.cor, noDetalhe, new Vector2(58, 58), 0, null, circulo);
                Vector2 lado = noDetalhe.x < -150f ? new Vector2(150, 0) : noDetalhe.x > 150f ? new Vector2(-150, 0) : new Vector2(0, 52);
                var etiqueta = Imagem("Nome", bd.transform, arredondado, C(l.cor), lado, new Vector2(230, 46), true);
                var tn = Texto("Texto", etiqueta.transform, l.nome, 26, C("Branco"), Vector2.zero, new Vector2(220, 42));
                tn.resizeTextForBestFit = true; tn.resizeTextMinSize = 20; tn.resizeTextMaxSize = 26;

                var item = Botao("Ir_Para_" + l.objeto, painel.transform, l.nome, l.cor, new Vector2(770, 150 - i * 112), new Vector2(290, 96), 30);
                var ti = item.transform.Find("Frente/Texto").GetComponent<Text>();
                ti.resizeTextForBestFit = true; ti.resizeTextMinSize = 22; ti.resizeTextMaxSize = 30;
                ((RectTransform)ti.transform).anchoredPosition = new Vector2(24, 0);
                ((RectTransform)ti.transform).sizeDelta = new Vector2(220, 80);
                Imagem("Bolinha", item.transform.Find("Frente"), circulo, C("Branco"), new Vector2(-112, 0), new Vector2(40, 40));
                Imagem("Cor", item.transform.Find("Frente"), circulo, C(l.cor), new Vector2(-112, 0), new Vector2(30, 30));
                lista.Add(new MapaDoHub.LugarNoMapa { nome = l.nome, area = area.transform, botao = b, botaoNoDetalhe = bd, botaoDaLista = item });
            }
            mapa.lugares = lista.ToArray();

            // Você está aqui: só uma seta pequena (vermelha, com borda branca) que gira pra onde o jogador olha.
            RectTransform Seta(Transform pai, float tamanho)
            {
                var giro = new GameObject("Voce_Esta_Aqui", typeof(RectTransform)).GetComponent<RectTransform>();
                giro.SetParent(pai, false);
                giro.sizeDelta = new Vector2(tamanho, tamanho);
                var borda = Imagem("Borda", giro, S("ui_seta_voltar"), C("Branco"), Vector2.zero, new Vector2(tamanho + 10, tamanho + 10));
                borda.rectTransform.localEulerAngles = new Vector3(0, 0, -90); // a seta do ícone aponta pra esquerda; aqui, pra cima (norte)
                var seta = Imagem("Seta", giro, S("ui_seta_voltar"), C("Vermelho"), Vector2.zero, new Vector2(tamanho, tamanho));
                seta.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
                return giro;
            }
            mapa.voceEstaAqui = Seta(desenho.transform, 26);
            mapa.setaDoJogador = mapa.voceEstaAqui;
            mapa.setaNoDetalhe = Seta(desenhoDetalhe.transform, 36);

            var escurecer = Imagem("Escurecer", canvas, null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(1920, 1080), true);
            mapa.escurecer = escurecer;
            painel.gameObject.SetActive(false);
            escurecer.gameObject.SetActive(false);
            EditorUtility.SetDirty(mapa);
        }

        static void Rotulos(Transform desenho, List<Rotulo> lista, Rect mundo, float largura, int minimo)
        {
            float k = largura / mundo.width;
            foreach (var r in lista)
            {
                var pos = new Vector2((r.pos.x - mundo.center.x) * k, (r.pos.y - mundo.center.y) * k);
                int tamanho = Mathf.Max(minimo, r.tamanho);
                var t = Texto("Rotulo", desenho, r.texto, tamanho, r.claro ? C("Branco") : C("Petroleo_Escuro"), pos, new Vector2(360, tamanho * 2.4f));
                t.raycastTarget = false;
                var contorno = t.gameObject.AddComponent<Outline>();
                contorno.effectColor = r.claro ? new Color(0, 0, 0, .45f) : new Color(1, 1, 1, .7f);
                contorno.effectDistance = new Vector2(2, -2);
            }
        }
    }
}
