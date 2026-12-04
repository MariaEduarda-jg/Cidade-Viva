using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CidadeViva.EditorArte
{
    // Acabamento do Eixo Monumental e do evento Glotec (2026-12-03), feito na cena do Hub editada à mão.
    // Cada passo mexe só no que o nome diz, com Undo; nada aqui reconstrói o Hub.
    public static class EixoFinal
    {
        const string PastaMat = "Assets/Materials/Hub";
        static Transform Raiz(string n) => EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == n)?.transform;
        static Transform Cidade => Raiz("Cidade");

        // ------------------------------------------------------------------ materiais
        public static Material Cor(string nome, string hex)
        {
            ArtePaleta.GarantirPasta(PastaMat);
            string caminho = $"{PastaMat}/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, caminho); }
            ColorUtility.TryParseHtmlString(hex, out var c);
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.1f); m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Texturizado(string nome, string cor, string normal, Vector2 tiling, float liso, float relevo)
        {
            ArtePaleta.GarantirPasta(PastaMat);
            string caminho = $"{PastaMat}/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, caminho); }
            var tc = AssetDatabase.LoadAssetAtPath<Texture2D>(cor);
            var tn = AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
            m.SetTexture("_BaseMap", tc); m.SetTextureScale("_BaseMap", tiling);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", tn); m.SetFloat("_BumpScale", relevo); m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", liso);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void ImportarTexturas()
        {
            foreach (var (p, normal) in new[] { ("Assets/Art/Texturas/Chao/Grama_Cor.jpg", false), ("Assets/Art/Texturas/Chao/Grama_Normal.jpg", true),
                                                 ("Assets/Art/Texturas/Chao/Agua_Cor.png", false), ("Assets/Art/Texturas/Chao/Agua_Normal.png", true) })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                if (imp == null) continue;
                imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.maxTextureSize = 1024;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ 1. limpeza
        public static string Limpar()
        {
            var log = new List<string>();
            var cena = EditorSceneManager.GetActiveScene();
            foreach (var g in cena.GetRootGameObjects().ToList())
            {
                if (!g.activeSelf || g.name == "Terreno") continue; // desligado de propósito
                var rs = g.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                float topo = rs.Max(r => r.bounds.max.y), baseY = rs.Min(r => r.bounds.min.y);
                bool enterrado = topo < 0.02f || (g.name.StartsWith("Poste") && baseY < -3f);
                if (enterrado) { log.Add($"apagado (enterrado) {g.name} {g.transform.position:F0}"); Undo.DestroyObjectImmediate(g); }
            }
            var sq = Cidade.Find("Superquadra");
            int arv = 0;
            foreach (Transform t in sq.Cast<Transform>().ToList())
            {
                if (t.name.StartsWith("Arvore")) { Undo.DestroyObjectImmediate(t.gameObject); arv++; }
                else if (t.name.StartsWith("Parquinho")) { log.Add($"apagado {t.name} {t.position:F0} (sozinho na grama, da superquadra antiga)"); Undo.DestroyObjectImmediate(t.gameObject); }
            }
            log.Add($"apagadas {arv} árvores espalhadas ao acaso da superquadra antiga (replantadas em fileiras)");
            // pistas repetidas, uma em cima da outra (o chão piscava)
            var chao = Cidade.Find("Chao");
            var dup = chao.Find("Eixo_Pista_Sul (3)");
            if (dup != null && chao.Find("Eixo_Pista_Sul (13)") != null) { log.Add("apagada a pista repetida Eixo_Pista_Sul (3) (igual à (13))"); Undo.DestroyObjectImmediate(dup.gameObject); }
            Encurtar(chao.Find("Eixo_Pista_Sul (20)"), 14.2f, true, log);
            Encurtar(chao.Find("Eixo_Pista_Norte"), -3.9f, true, log);
            return string.Join("\n", log);
        }

        // Faz a pista começar em 'xMin' (a parte de antes ficava em cima de outra pista).
        static void Encurtar(Transform t, float xMin, bool aoLongoDeX, List<string> log)
        {
            if (t == null) return;
            var r = t.GetComponent<Renderer>(); var b = r.bounds;
            if (b.min.x >= xMin - .01f) return;
            Undo.RecordObject(t, "encurtar");
            float novoTam = b.max.x - xMin, fator = novoTam / b.size.x;
            var e = t.localScale; e.x *= fator; t.localScale = e; // pistas giradas 0/180: o x local é o comprimento
            var p = t.position; p.x = (xMin + b.max.x) / 2f; t.position = p;
            log.Add($"encurtada {t.name}: agora de x {xMin:F1} a {b.max.x:F1}");
        }

        // ------------------------------------------------------------------ 2. portal GLOTEC
        public static string Portal()
        {
            var log = new List<string>();
            var roxo = Cor("Roxo_Glotec", "#381149");
            var roxoEscuro = Cor("Roxo_Glotec_Escuro", "#250D30");
            var portal = Cidade.Find("Superquadra/Portal_Oficina");
            foreach (Transform p in portal)
            {
                var r = p.GetComponent<Renderer>();
                if (r == null || !p.name.Contains("(")) continue;
                if (p.name.StartsWith("Pilar (")) { Undo.RecordObject(r, "roxo"); r.sharedMaterial = roxo; }
                else if (p.name.StartsWith("Viga (")) { Undo.RecordObject(r, "roxo"); r.sharedMaterial = roxoEscuro; }
            }
            // nomes: copiados do portal das Obras (mesma placa, mesma letra)
            var obras = Cidade.Find("Superquadra/Portal_Obras_da_Cidade");
            var vigaObras = obras.Find("Viga");
            var nomes = obras.Cast<Transform>().Where(t => t.name == "Nome").ToList();
            foreach (var (viga, texto, nomeObj) in new[] { (portal.Find("Viga (1)"), "GLOTEC", "Nome_Glotec"), (portal.Cast<Transform>().FirstOrDefault(t => t.name == "Viga"), "Oficina", "Nome") })
            {
                if (viga == null) continue;
                foreach (var velho in portal.Cast<Transform>().Where(t => t.name == nomeObj && (t.position - viga.position).magnitude < 15f).ToList()) Undo.DestroyObjectImmediate(velho.gameObject);
                float k = viga.lossyScale.y / vigaObras.lossyScale.y;
                float kz = viga.lossyScale.z / vigaObras.lossyScale.z;
                foreach (var n in nomes)
                {
                    var semEscalaObras = Matrix4x4.TRS(vigaObras.position, vigaObras.rotation, Vector3.one);
                    Vector3 local = semEscalaObras.inverse.MultiplyPoint3x4(n.position);
                    Quaternion rotRel = Quaternion.Inverse(vigaObras.rotation) * n.rotation;
                    var copia = Object.Instantiate(n.gameObject, portal);
                    copia.name = nomeObj;
                    Undo.RegisterCreatedObjectUndo(copia, "nome");
                    var alvo = Matrix4x4.TRS(viga.position, viga.rotation, Vector3.one);
                    copia.transform.SetPositionAndRotation(alvo.MultiplyPoint3x4(new Vector3(local.x * k, local.y * k, local.z * kz)), viga.rotation * rotRel);
                    copia.transform.localScale = n.localScale * k;
                    foreach (var tx in copia.GetComponentsInChildren<UnityEngine.UI.Text>(true)) tx.text = texto;
                }
                log.Add($"letreiro '{texto}' refeito nos dois lados (escala {k:F2})");
            }
            log.Add("portal GLOTEC: colunas #381149, viga #250D30");
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ 3. tracejado das pistas
        struct Linha { public bool emX; public float pos, de, ate, largura; }

        static List<(Bounds b, bool emX)> Pistas()
        {
            var chao = Cidade.Find("Chao");
            var lista = new List<(Bounds, bool)>();
            foreach (var r in chao.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.sharedMaterial == null || !r.sharedMaterial.name.Contains("Asfalto")) continue;
                var b = r.bounds;
                if (Mathf.Max(b.size.x, b.size.z) < 30f) continue;
                lista.Add((b, b.size.x > b.size.z));
            }
            return lista;
        }

        public static string Tracejado()
        {
            var log = new List<string>();
            var pint = Cidade.Find("Pintura_Das_Vias");
            int apagados = 0;
            foreach (Transform t in pint.Cast<Transform>().ToList())
                if (t.name.StartsWith("Traco") || t.name.StartsWith("Tracejado_")) { Undo.DestroyObjectImmediate(t.gameObject); apagados++; }
            log.Add($"apagados {apagados} tracinhos velhos");

            var pistas = Pistas();
            // junta as pistas que estão na mesma linha (pedaços e cópias)
            var linhas = new List<Linha>();
            foreach (var (b, emX) in pistas)
            {
                float largura = emX ? b.size.z : b.size.x;
                if (largura > 14f) continue; // estacionamento
                var l = new Linha { emX = emX, pos = emX ? b.center.z : b.center.x, de = emX ? b.min.x : b.min.z, ate = emX ? b.max.x : b.max.z, largura = largura };
                var junta = linhas.FindIndex(o => o.emX == l.emX && Mathf.Abs(o.pos - l.pos) < .6f && l.de <= o.ate + 1f && l.ate >= o.de - 1f);
                if (junta >= 0) { var o = linhas[junta]; o.de = Mathf.Min(o.de, l.de); o.ate = Mathf.Max(o.ate, l.ate); linhas[junta] = o; }
                else linhas.Add(l);
            }
            var listras = pint.Cast<Transform>().Where(t => t.name.StartsWith("Listra")).Select(t => { var r = t.GetComponent<Renderer>(); var bb = r.bounds; bb.Expand(new Vector3(3f, 0, 3f)); return bb; }).ToList();
            var branco = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Paleta/Pal_Branco.mat");
            ArtePaleta.GarantirPasta("Assets/Art/Malhas/Combinadas");
            int n = 0, total = 0;
            foreach (var l in linhas)
            {
                var vs = new List<Vector3>(); var tris = new List<int>();
                const float periodo = 6f, comp = 2.2f, larg = .15f, y = .016f;
                for (float s = l.de + 3f; s + comp < l.ate - 3f; s += periodo)
                {
                    float meio = s + comp / 2f;
                    Vector3 c = l.emX ? new Vector3(meio, 0, l.pos) : new Vector3(l.pos, 0, meio);
                    // nada de tracejado dentro de cruzamento (outra pista atravessando) nem em cima da faixa de pedestre
                    bool cruza = pistas.Any(p => p.emX != l.emX && c.x > p.b.min.x - 2.5f && c.x < p.b.max.x + 2.5f && c.z > p.b.min.z - 2.5f && c.z < p.b.max.z + 2.5f);
                    if (cruza || listras.Any(bb => bb.Contains(new Vector3(c.x, bb.center.y, c.z)))) continue;
                    int i0 = vs.Count;
                    Vector3 a = l.emX ? new Vector3(comp / 2, 0, 0) : new Vector3(0, 0, comp / 2);
                    Vector3 w = l.emX ? new Vector3(0, 0, larg / 2) : new Vector3(larg / 2, 0, 0);
                    vs.Add(c - a - w + Vector3.up * y); vs.Add(c - a + w + Vector3.up * y); vs.Add(c + a + w + Vector3.up * y); vs.Add(c + a - w + Vector3.up * y);
                    // voltado pra cima nos dois sentidos de montagem
                    if (l.emX) tris.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
                    else tris.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
                }
                if (vs.Count == 0) continue;
                var centro = vs.Aggregate(Vector3.zero, (acc, v) => acc + v) / vs.Count; centro.y = 0;
                var malha = new Mesh { name = $"Tracejado_{n}" };
                malha.SetVertices(vs.Select(v => v - centro).ToList()); malha.SetTriangles(tris, 0);
                malha.SetNormals(Enumerable.Repeat(Vector3.up, vs.Count).ToList()); malha.RecalculateBounds();
                string caminho = $"Assets/Art/Malhas/Combinadas/Hub_Tracejado_{n}.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                AssetDatabase.CreateAsset(malha, caminho);
                var go = new GameObject($"Tracejado_{n}");
                go.transform.SetParent(pint, false); go.transform.position = centro;
                go.AddComponent<MeshFilter>().sharedMesh = malha;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = branco; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = true;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                Undo.RegisterCreatedObjectUndo(go, "tracejado");
                total += vs.Count / 4; n++;
                log.Add($"pista {(l.emX ? "leste-oeste" : "norte-sul")} em {(l.emX ? "z" : "x")} = {l.pos:F1}, de {l.de:F0} a {l.ate:F0}: {vs.Count / 4} traços");
            }
            log.Add($"{n} pistas com tracejado novo, {total} traços (uma peça por pista)");

            // faixas de pedestre que faltavam no cruzamento do Eixo com as pistas do leste (x 92 e 112)
            var modelo = pint.Cast<Transform>().Where(t => t.name.StartsWith("Listra") && t.position.x > -131 && t.position.x < -98 && (Mathf.Abs(t.position.z - 79) < 4 || Mathf.Abs(t.position.z - 122) < 4)).ToList();
            bool jaTem = pint.Cast<Transform>().Any(t => t.name.StartsWith("Listra") && t.position.x > 85 && t.position.x < 120 && t.position.z > 70 && t.position.z < 130);
            if (!jaTem)
            {
                foreach (var t in modelo)
                {
                    float dx = t.position.x < -114.7f ? 92f - (-125.4f) : 112f - (-104f);
                    var c = Object.Instantiate(t.gameObject, pint); c.name = t.name;
                    c.transform.SetPositionAndRotation(t.position + new Vector3(dx, 0, 0), t.rotation);
                    Undo.RegisterCreatedObjectUndo(c, "faixa");
                }
                log.Add($"faixas de pedestre novas no cruzamento do Eixo com as pistas do leste: {modelo.Count} listras");
            }
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ 4. semáforos
        // Cada cruzamento é um retângulo [x0,x1] x [z0,z1] (todas as pistas que se cruzam ali). Mão direita: quem vai
        // pro leste usa a metade sul, quem vai pro norte a metade leste. O semáforo de cada entrada fica na esquina da
        // direita de quem chega, virado pra ele.
        static readonly (string nome, float x0, float x1, float z0, float z1, bool pedestres)[] Cruzamentos =
        {
            ("Eixo_Eixao", -129.4f, -100f, 82f, 118f, true),
            ("Eixo_Leste", 88f, 116f, 82f, 118f, true),
            ("Sul_Eixao", -129.4f, -100f, -26.1f, -14.8f, false),
            ("Norte_Eixao", -129.4f, -100f, 248f, 256f, false),
            ("Norte_Leste", 88f, 116f, 248f, 256f, false),
        };

        public static string Semaforos()
        {
            var log = new List<string>();
            var area = Raiz("Area_CruzamentoCentral");
            var ordem = area.Find("Ordem_3_No_Lugar");
            var caos = area.Find("Caos_3_Tombados");
            var carros = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Art/Props/Semaforo_Carros.prefab");
            var pedestres = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Art/Props/Semaforo_Pedestres.prefab");
            foreach (var g in new[] { ordem, caos }) foreach (var velho in g.Cast<Transform>().Where(t => t.name == "Semaforos_Da_Cidade").ToList()) Undo.DestroyObjectImmediate(velho.gameObject);
            Transform Grupo(Transform pai) { var go = new GameObject("Semaforos_Da_Cidade"); go.transform.SetParent(pai, false); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); Undo.RegisterCreatedObjectUndo(go, "semaforos"); return go.transform; }
            var emPe = Grupo(ordem); var caidos = Grupo(caos);
            var sorteio = new System.Random(7);
            int nCarros = 0, nPed = 0;
            void Por(GameObject prefab, Vector3 p, float giro, string nome)
            {
                var a = (GameObject)PrefabUtility.InstantiatePrefab(prefab, emPe);
                a.name = nome; a.transform.SetPositionAndRotation(p, Quaternion.Euler(0, giro, 0));
                // a versão da cidade bagunçada: o mesmo semáforo caído ao lado
                var b = (GameObject)PrefabUtility.InstantiatePrefab(prefab, caidos);
                b.name = nome + "_Caido";
                float lado = (float)(sorteio.NextDouble() * 360);
                b.transform.SetPositionAndRotation(p + Quaternion.Euler(0, lado, 0) * Vector3.forward * .8f + Vector3.up * .3f, Quaternion.Euler(0, lado, 0) * Quaternion.Euler(0, 0, 84f));
            }
            foreach (var c in Cruzamentos)
            {
                Por(carros, new Vector3(c.x0 - 2.2f, 0, c.z0 - 1.8f), -90f, $"Semaforo_{c.nome}_Leste");   // quem vai pro leste
                Por(carros, new Vector3(c.x1 + 2.2f, 0, c.z1 + 1.8f), 90f, $"Semaforo_{c.nome}_Oeste");    // quem vai pro oeste
                Por(carros, new Vector3(c.x1 + 1.8f, 0, c.z0 - 2.2f), 180f, $"Semaforo_{c.nome}_Norte");   // quem vai pro norte
                Por(carros, new Vector3(c.x0 - 1.8f, 0, c.z1 + 2.2f), 0f, $"Semaforo_{c.nome}_Sul");       // quem vai pro sul
                nCarros += 4;
                if (!c.pedestres) continue;
                // faixas de pedestre das duas calçadas do Eixo (z 79 e 122), uma em cada pista norte-sul do cruzamento
                float meioX = (c.x0 + c.x1) / 2f;
                foreach (var (zFaixa, fora) in new[] { (79f, -1f), (122f, 1f) })
                    foreach (var (r0, r1) in new[] { (c.x0, meioX - 5.5f), (meioX + 5.5f, c.x1) })
                    {
                        float z = zFaixa + fora * 1.9f;
                        Por(pedestres, new Vector3(r0 - .9f, 0, z), 90f, $"Semaforo_Pedestres_{c.nome}");
                        Por(pedestres, new Vector3(r1 + .9f, 0, z), -90f, $"Semaforo_Pedestres_{c.nome}");
                        nPed += 2;
                    }
            }
            log.Add($"{nCarros} semáforos de carros nos 5 cruzamentos e {nPed} de pedestres nas faixas do Eixo; de pé em Area_CruzamentoCentral/Ordem_3_No_Lugar, caídos em Caos_3_Tombados");
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ 5. árvores em fileiras
        public static string Arvores()
        {
            var log = new List<string>();
            var velho = Cidade.Find("Arborizacao"); if (velho != null) Undo.DestroyObjectImmediate(velho.gameObject);
            var grupo = new GameObject("Arborizacao"); grupo.transform.SetParent(Cidade, false); Undo.RegisterCreatedObjectUndo(grupo, "arvores");
            var comum = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Art/Natureza/Arvore_Comum_3.prefab");
            var leve = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Art/Natureza/Arvore_LowPoly.prefab");
            var todos = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
            var objetos = todos.Where(r => r.bounds.size.y > .3f && !(r is ParticleSystemRenderer) && Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 120f
                                           && !r.transform.IsChildOf(grupo.transform)).Select(r => r.bounds).ToList();
            var pisos = todos.Where(r => r.bounds.size.y < .6f && r.sharedMaterial != null && !r.sharedMaterial.name.Contains("Verde") && !r.name.StartsWith("Gramado_Externo")
                                         && Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 2f).Select(r => r.bounds).ToList();
            var tenda = Rect.MinMaxRect(-292f, 120f, -150f, 240f);
            var linhas = new (bool emX, float pos, float de, float ate, GameObject prefab, string nome)[]
            {
                (true, 74.6f, -385f, 112f, comum, "Eixo_Sul"),
                (true, 126.6f, -385f, 112f, comum, "Eixo_Norte"),
                (false, -134.6f, -160f, 300f, leve, "Eixao_Oeste"),
                (false, -95f, -160f, 300f, leve, "Eixao_Leste"),
                (false, 83.4f, 18f, 262f, leve, "Leste_Oeste"),
                (false, 120.6f, 18f, 262f, leve, "Leste_Leste"),
                (true, -31f, -450f, 238f, leve, "Sul_Sul"),
                (true, -9.8f, -450f, 238f, leve, "Sul_Norte"),
                (true, 243.6f, -355f, 108f, leve, "Norte_Sul"),
                (true, 260.4f, -355f, 108f, leve, "Norte_Norte"),
            };
            int total = 0;
            var sorteio = new System.Random(11);
            foreach (var l in linhas)
            {
                int n = 0;
                var fila = new GameObject("Fileira_" + l.nome); fila.transform.SetParent(grupo.transform, false);
                for (float s = l.de; s <= l.ate; s += 14f)
                {
                    var p = l.emX ? new Vector3(s, 0, l.pos) : new Vector3(l.pos, 0, s);
                    if (tenda.Contains(new Vector2(p.x, p.z))) continue;
                    bool ocupado = objetos.Any(b => b.SqrDistance(new Vector3(p.x, b.center.y, p.z)) < 3.5f * 3.5f);
                    bool noPiso = pisos.Any(b => p.x > b.min.x - 1f && p.x < b.max.x + 1f && p.z > b.min.z - 1f && p.z < b.max.z + 1f);
                    if (ocupado || noPiso) continue;
                    var a = (GameObject)PrefabUtility.InstantiatePrefab(l.prefab, fila.transform);
                    a.transform.SetPositionAndRotation(p, Quaternion.Euler(0, (float)(sorteio.NextDouble() * 360), 0));
                    a.transform.localScale *= 0.95f + (float)sorteio.NextDouble() * .1f;
                    n++;
                }
                total += n;
                log.Add($"fileira {l.nome}: {n} árvores");
            }
            log.Add($"{total} árvores novas, em fileiras a cada 14 m (Cidade/Arborizacao)");
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ 6. grama e água com textura
        public static string Texturas()
        {
            var log = new List<string>();
            ImportarTexturas();
            var grama = Texturizado("Grama_Hub", "Assets/Art/Texturas/Chao/Grama_Cor.jpg", "Assets/Art/Texturas/Chao/Grama_Normal.jpg", new Vector2(150, 150), 0f, .6f);
            var g = Cidade.Find("Chao/Gramado_Externo (1)");
            if (g != null) { var r = g.GetComponent<Renderer>(); Undo.RecordObject(r, "grama"); r.sharedMaterial = grama; log.Add("grama com textura no gramado (um ladrilho a cada 6 m)"); }
            int i = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.sharedMaterial && r.sharedMaterial.name == "Pal_Agua").ToList())
            {
                var b = r.bounds;
                // um material por tamanho, pra o desenho da água ter sempre ~10 m
                var t = new Vector2(Mathf.Max(1, Mathf.Round(b.size.x / 10f)), Mathf.Max(1, Mathf.Round(b.size.z / 10f)));
                if (Mathf.Abs(r.transform.eulerAngles.y % 180f - 90f) < 1f) t = new Vector2(t.y, t.x);
                var m = Texturizado($"Agua_Hub_{i++}", "Assets/Art/Texturas/Chao/Agua_Cor.png", "Assets/Art/Texturas/Chao/Agua_Normal.png", t, .75f, .5f);
                Undo.RecordObject(r, "agua"); r.sharedMaterial = m;
            }
            log.Add($"água com textura em {i} pedaços de lago");
            AssetDatabase.SaveAssets();
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ 7. a criança pode ir até o Eixo (só a reta)
        static readonly Rect[] Andavel =
        {
            Rect.MinMaxRect(-281.5f, 125f, -162.5f, 232.5f), // dentro da tenda
            Rect.MinMaxRect(-233f, 121f, -210f, 126f),       // o portal GLOTEC
            Rect.MinMaxRect(-392f, 76.5f, 117f, 124f),       // a reta do Eixo Monumental, de calçada a calçada
        };

        public static string Caminho()
        {
            var ev = Raiz("Evento_Glotec");
            var velhas = ev.Find("Paredes"); if (velhas != null) Undo.DestroyObjectImmediate(velhas.gameObject);
            var paredes = new GameObject("Paredes"); paredes.layer = 2; paredes.transform.SetParent(ev, false); Undo.RegisterCreatedObjectUndo(paredes, "paredes");
            const float c = .5f, x0 = -400f, z0 = 60f; const int nx = 1060, nz = 380; // x -400 a 130, z 60 a 250
            var livre = new bool[nx, nz];
            foreach (var r in Andavel)
                for (int i = Mathf.RoundToInt((r.xMin - x0) / c); i < Mathf.RoundToInt((r.xMax - x0) / c); i++)
                    for (int j = Mathf.RoundToInt((r.yMin - z0) / c); j < Mathf.RoundToInt((r.yMax - z0) / c); j++) livre[i, j] = true;
            int n = 0;
            void Parede(Vector3 p, Vector3 t) { var go = new GameObject("Parede"); go.layer = 2; go.transform.SetParent(paredes.transform, false); var b = go.AddComponent<BoxCollider>(); b.center = p; b.size = t; n++; }
            for (int i = 1; i < nx; i++)
            {
                int inicio = -1;
                for (int j = 0; j <= nz; j++)
                {
                    bool borda = j < nz && livre[i - 1, j] != livre[i, j];
                    if (borda && inicio < 0) inicio = j;
                    if (borda || inicio < 0) continue;
                    float a = z0 + inicio * c, b = z0 + j * c;
                    Parede(new Vector3(x0 + i * c, 3f, (a + b) / 2f), new Vector3(1f, 6f, b - a + 1f)); inicio = -1;
                }
            }
            for (int j = 1; j < nz; j++)
            {
                int inicio = -1;
                for (int i = 0; i <= nx; i++)
                {
                    bool borda = i < nx && livre[i, j - 1] != livre[i, j];
                    if (borda && inicio < 0) inicio = i;
                    if (borda || inicio < 0) continue;
                    float a = x0 + inicio * c, b = x0 + i * c;
                    Parede(new Vector3((a + b) / 2f, 3f, z0 + j * c), new Vector3(b - a + 1f, 6f, 1f)); inicio = -1;
                }
            }
            // chão firme (o gramado é só desenho)
            var chao = ev.Find("Chao_Solido").gameObject;
            foreach (var bc in chao.GetComponents<BoxCollider>().Skip(1).ToList()) Undo.DestroyObjectImmediate(bc);
            var eixo = Undo.AddComponent<BoxCollider>(chao);
            var re = Andavel[2]; eixo.center = new Vector3(re.center.x, -.5f, re.center.y); eixo.size = new Vector3(re.width + 4f, 1f, re.height + 4f);
            var portao = Undo.AddComponent<BoxCollider>(chao);
            var rp = Andavel[1]; portao.center = new Vector3(rp.center.x, -.5f, rp.center.y); portao.size = new Vector3(rp.width + 2f, 1f, rp.height + 2f);
            // as paredes da superquadra antiga atravessavam o Eixo
            var limites = Cidade.Find("Limites");
            if (limites != null && limites.gameObject.activeSelf) { Undo.RecordObject(limites.gameObject, "limites"); limites.gameObject.SetActive(false); }
            return $"{n} paredes invisíveis em volta da tenda + portal GLOTEC + reta do Eixo (x -392 a 117, z 76,5 a 124); chão firme no Eixo; Cidade/Limites (da superquadra antiga) desligado";
        }
    }
}
