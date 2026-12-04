using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CidadeViva.EditorArte
{
    // Monta a cidade BAGUNÇADA do Hub por cima da cidade arrumada que a usuária deixou na cena (2026-12-03).
    // Não move nem apaga nada dela: só cria Cidade_Baguncada (Faixa_1..4) e o Estado_Da_Cidade, que liga e desliga as
    // coisas conforme o progresso (ver EstadoDaCidade). Rodar de novo refaz a bagunça do zero (mesmo sorteio).
    public static class CidadeBaguncada
    {
        const string Pref = "Assets/Prefabs/Art/";
        static Transform Raiz(string n) => EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == n)?.transform;

        static readonly string[] PrefixosVerdes = { "Arvore_", "Flores", "Planta_", "Arbusto_Frutinhas", "Grama_Alta" };

        [MenuItem("Cidade Viva/Hub/Cidade bagunçada/Montar (refaz a bagunça)")]
        public static void MontarMenu() { Debug.Log("[Hub] " + Montar()); }

        [MenuItem("Cidade Viva/Hub/Cidade bagunçada/Ver bagunçada")]
        public static void VerBaguncada() => Ver(0);

        [MenuItem("Cidade Viva/Hub/Cidade bagunçada/Ver no meio do caminho")]
        public static void VerMeio() => Ver(2);

        [MenuItem("Cidade Viva/Hub/Cidade bagunçada/Ver arrumada (deixe assim antes de salvar)")]
        public static void VerArrumada() => Ver(4);

        static void Ver(int faixa)
        {
            var e = Object.FindAnyObjectByType<EstadoDaCidade>(FindObjectsInactive.Include);
            if (e == null) { EditorUtility.DisplayDialog("Cidade Viva", "A cidade bagunçada ainda não foi montada.", "OK"); return; }
            e.Aplicar(faixa, false);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        // ------------------------------------------------------------------ montagem
        public static string Montar()
        {
            var log = new List<string>();
            var cena = EditorSceneManager.GetActiveScene();
            var estadoVelho = Object.FindAnyObjectByType<EstadoDaCidade>(FindObjectsInactive.Include);
            if (estadoVelho != null) estadoVelho.Aplicar(4, false); // volta tudo ao arrumado antes de medir
            foreach (var nome in new[] { "Cidade_Baguncada", "Estado_Da_Cidade" }) { var v = Raiz(nome); if (v != null) Undo.DestroyObjectImmediate(v.gameObject); }

            var raiz = new GameObject("Cidade_Baguncada"); Undo.RegisterCreatedObjectUndo(raiz, "bagunça");
            var faixas = Enumerable.Range(1, 4).Select(i => { var g = new GameObject("Faixa_" + i); g.transform.SetParent(raiz.transform, false); return g.transform; }).ToArray();
            var sorteio = new System.Random(2026);
            float R() => (float)sorteio.NextDouble();
            int Faixa() => sorteio.Next(4);

            // --- plantas saudáveis (só na cidade arrumada) e o que fica no lugar delas
            var grupos = Enumerable.Range(0, 4).Select(_ => new EstadoDaCidade.Grupo()).ToArray();
            var verdes = new List<GameObject>();
            foreach (var g in cena.GetRootGameObjects()) if (PrefixosVerdes.Any(p => g.name.StartsWith(p))) verdes.Add(g);
            var arbor = Raiz("Cidade")?.Find("Arborizacao");
            if (arbor != null) foreach (Transform fila in arbor) foreach (Transform a in fila) verdes.Add(a.gameObject);
            var secas = new[] { "Enchente/Arvore_Seca_1", "Enchente/Arvore_Seca_2", "Enchente/Arvore_Seca_3", "Enchente/Arvore_Seca_Grande" };
            int mortas = 0, caidas = 0, arbustos = 0;
            foreach (var v in verdes)
            {
                var p = v.transform.position;
                int gi = Mathf.Abs(Mathf.RoundToInt(p.x * 7.3f + p.z * 3.1f)) % 4;
                grupos[gi].objetos.Add(v);
                bool arvore = v.name.StartsWith("Arvore_");
                if (arvore && R() < .35f)
                {
                    var s = Por(secas[sorteio.Next(secas.Length)], faixas[gi], p, R() * 360f, .9f + R() * .3f);
                    if (s != null) mortas++;
                    // às vezes um galho grande caído ao lado
                    if (R() < .25f) { var c = Por(secas[sorteio.Next(3)], faixas[gi], p + new Vector3(R() * 4 - 2, .2f, R() * 4 - 2), R() * 360f, .7f); if (c != null) { c.transform.rotation *= Quaternion.Euler(0, 0, 84f); caidas++; } }
                }
                else if (!arvore && v.name.StartsWith("Arbusto") && R() < .15f)
                { if (Por("Enchente/Arbusto_Seco", faixas[gi], p, R() * 360f, .8f + R() * .4f) != null) arbustos++; }
            }
            log.Add($"{verdes.Count} plantas saudáveis só na cidade arrumada; no lugar delas, na bagunçada: {mortas} árvores secas, {caidas} galhos caídos, {arbustos} arbustos secos");

            // --- o que está em cima de onde (pra pôr cada coisa na altura do chão e longe de prédio)
            var todos = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => !r.transform.IsChildOf(raiz.transform) && !(r is ParticleSystemRenderer)).ToList();
            var pisos = todos.Where(r => r.bounds.size.y < 1f && r.bounds.max.y < 1.2f && Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 1.5f).Select(r => r.bounds).ToList();
            var verdesSet = new HashSet<GameObject>(verdes);
            var solidos = todos.Where(r => r.bounds.size.y >= 1f && Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 150f && !Dentro(r.transform, verdesSet)).Select(r => r.bounds).ToList();
            var aguas = todos.Where(r => r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Agua")).Select(r => r.bounds).ToList();
            var marcos = Object.FindObjectsByType<AreaTrigger>(FindObjectsInactive.Exclude).Select(a => a.transform.position)
                .Concat(Object.FindObjectsByType<NpcDaCampanha>(FindObjectsInactive.Exclude).Select(n => n.transform.position)).ToList();
            float Chao(float x, float z) { float y = 0f; foreach (var b in pisos) if (x > b.min.x && x < b.max.x && z > b.min.z && z < b.max.z) y = Mathf.Max(y, b.max.y); return y; }
            bool Livre(float x, float z, float folga)
            {
                var p = new Vector3(x, 0, z);
                if (aguas.Any(b => x > b.min.x && x < b.max.x && z > b.min.z && z < b.max.z)) return false;
                if (marcos.Any(m => (new Vector2(m.x - x, m.z - z)).sqrMagnitude < 3.5f * 3.5f)) return false;
                return !solidos.Any(b => b.SqrDistance(new Vector3(x, b.center.y, z)) < folga * folga);
            }

            // --- o que se espalha
            var lixoMiudo = Leves(new[] { "Jornal", "Papel_Amassado_1", "Papel_Amassado_2", "Lata_Amassada", "Lata_Refrigerante", "Saco_De_Papel", "Caixa_De_Pizza", "Marmita_Isopor", "Garrafa_Pet_Achatada", "Garrafa_Pet_Amassada", "Embalagem_Batata", "Embalagem_Chocolate", "Embalagem_Doce", "Copo_De_Cafe", "Casca_De_Banana", "Caixa_De_Leite", "Caixa_De_Suco", "Prato_Quebrado", "Maca_Podre" }.Select(n => "Lixo_Reciclagem/" + n), 700);
            var sacos = new[] { "Lixo_Reciclagem/Saco_De_Lixo_Preto_1", "Lixo_Reciclagem/Saco_De_Lixo_Preto_2", "Lixo_Reciclagem/Saco_De_Lixo_Verde", "Lixo_Reciclagem/Saco_De_Lixo_Laranja", "Lixo_Reciclagem/Caixa_Com_Saco" };
            var moveis = new[] { "Enchente/Sofa", "Enchente/Sofa_Kenney", "Enchente/Cadeira", "Enchente/Cadeira_Estofada", "Enchente/Geladeira", "Enchente/Fogao", "Enchente/Maquina_De_Lavar", "Enchente/Televisao_Antiga", "Enchente/Cama_Solteiro", "Enchente/Estante", "Enchente/Mesa", "Enchente/Poltrona", "Enchente/Caixa_Aberta", "Enchente/Caixa_Fechada", "Enchente/Ursinho", "Enchente/Almofada", "Enchente/Tapete" };
            var obra = new[] { "Enchente/Cone_Quebrado_1", "Enchente/Cone_Quebrado_2", "Enchente/Cone_Quebrado_3", "Enchente/Cavalete_Medio_1", "Enchente/Cavalete_Pequeno_1", "Enchente/Cavalete_Pequeno_2", "Enchente/Triangulo_De_Sinalizacao", "Enchente/Bloco_Concreto_Lascado_1", "Enchente/Bloco_Concreto_Lascado_2" };
            var entulho = new[] { "Enchente/Entulho_De_Concreto", "Enchente/Barricada_De_Entulho", "Enchente/Cacamba_Transbordando", "Lixo_Reciclagem/Pilha_De_Lixo", "Lixo_Reciclagem/Lixeira_Transbordando" };
            var carros = AssetDatabase.FindAssets("t:Prefab", new[] { Pref + "Carros" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(c => { var n = System.IO.Path.GetFileNameWithoutExtension(c); return n.StartsWith("Carro_") && !n.Contains("Policia") && !n.Contains("Ambulancia") && !n.Contains("Bombeiro"); })
                .Select(c => c.Substring(Pref.Length).Replace(".prefab", "")).ToArray();
            var estragoNaPista = new[] { "Enchente/Asfalto_Quebrado", "Enchente/Buraco_No_Chao", "Enchente/Pedacos_De_Rua" };

            var eixo = Rect.MinMaxRect(-392f, 76.5f, 117f, 124f);
            var tenda = Rect.MinMaxRect(-280f, 127f, -165f, 231f);
            var mundo = Rect.MinMaxRect(-420f, -70f, 270f, 300f);
            int n = 0;
            // tipo: 0 deitado no chão (sem colisão), 1 em pé, 2 tombado, 3 capotado
            void Espalhar(string[] lista, int quantos, Rect zona, Rect[] fora, int tipo, float escMin, float escMax, float folga, System.Func<float, float, bool> extra = null)
            {
                if (lista.Length == 0) return;
                int feitos = 0, tentativas = 0;
                while (feitos < quantos && tentativas++ < quantos * 30)
                {
                    float x = Mathf.Lerp(zona.xMin, zona.xMax, R()), z = Mathf.Lerp(zona.yMin, zona.yMax, R());
                    if (fora != null && fora.Any(f => f.Contains(new Vector2(x, z)))) continue;
                    if (extra != null && !extra(x, z)) continue;
                    if (!Livre(x, z, folga)) continue;
                    var nomeDoPrefab = lista[sorteio.Next(lista.Length)];
                    var go = nomeDoPrefab == "POCA"
                        ? Poca(faixas[Faixa()], new Vector3(x, Chao(x, z) + .02f, z), Mathf.Lerp(escMin, escMax, R()), R())
                        : Por(nomeDoPrefab, faixas[Faixa()], new Vector3(x, Chao(x, z), z), R() * 360f, Mathf.Lerp(escMin, escMax, R()));
                    if (go == null) continue;
                    if (tipo == 2) { go.transform.rotation *= Quaternion.Euler(0, 0, R() < .5f ? 84f : -84f); go.transform.position += Vector3.up * .25f; }
                    if (tipo == 3) { go.transform.rotation *= Quaternion.Euler(0, 0, 180f); go.transform.position += Vector3.up * 1.3f; }
                    feitos++; n++;
                }
            }
            bool NaPista(float x, float z) => Mathf.Abs(z - 86f) < 3.5f || Mathf.Abs(z - 114f) < 3.5f;
            bool ForaDaPista(float x, float z) => !NaPista(x, z);
            var lama = new[] { "Enchente/Chao_De_Lama" };
            var poca = new[] { "POCA" }; // poça redonda de água barrenta (Poca)
            var papeis = new[] { "Enchente/Papeis_Espalhados" };

            // a reta do Eixo (onde a criança anda): bem bagunçada
            Espalhar(lama, 34, eixo, null, 0, 1f, 2.6f, .3f);
            Espalhar(poca, 16, eixo, null, 0, 1.5f, 4f, .5f);
            Espalhar(papeis, 60, eixo, null, 0, .9f, 1.4f, .2f);
            Espalhar(lixoMiudo, 150, eixo, null, 1, .9f, 1.3f, .3f);
            Espalhar(sacos, 24, eixo, null, 1, .9f, 1.2f, .8f);
            Espalhar(estragoNaPista, 18, eixo, null, 0, .8f, 1.1f, .5f, NaPista);
            Espalhar(obra, 16, eixo, null, 2, 1f, 1f, .8f);
            Espalhar(entulho, 9, eixo, null, 1, .9f, 1.1f, 2f, ForaDaPista);
            Espalhar(moveis, 16, eixo, null, 2, 1f, 1f, 1f);
            Espalhar(carros, 4, eixo, null, 2, 1f, 1f, 2.5f, NaPista);
            Espalhar(carros, 3, eixo, null, 3, 1f, 1f, 2.5f, NaPista);
            // dentro da tenda: só coisa deitada no chão (a trilha de setas não esbarra)
            Espalhar(lama, 14, tenda, null, 0, 1f, 2f, .3f);
            Espalhar(poca, 5, tenda, null, 0, 1.2f, 2.5f, .5f);
            Espalhar(papeis, 28, tenda, null, 0, .9f, 1.3f, .2f);
            // o resto da cidade (paisagem): mais espalhado
            var foraDoResto = new[] { eixo, Rect.MinMaxRect(-290f, 120f, -150f, 240f) };
            Espalhar(lama, 90, mundo, foraDoResto, 0, 1.5f, 3.5f, .5f);
            Espalhar(poca, 26, mundo, foraDoResto, 0, 3f, 8f, 1f);
            Espalhar(papeis, 60, mundo, foraDoResto, 0, 1f, 1.5f, .3f);
            Espalhar(sacos, 40, mundo, foraDoResto, 1, .9f, 1.2f, .8f);
            Espalhar(lixoMiudo, 80, mundo, foraDoResto, 1, 1f, 1.3f, .3f);
            Espalhar(moveis, 26, mundo, foraDoResto, 2, 1f, 1f, 1f);
            Espalhar(entulho, 22, mundo, foraDoResto, 1, 1f, 1.2f, 2f);
            Espalhar(obra, 20, mundo, foraDoResto, 2, 1f, 1f, .8f);
            Espalhar(carros, 8, mundo, foraDoResto, 2, 1f, 1f, 3f);
            Espalhar(carros, 5, mundo, foraDoResto, 3, 1f, 1f, 3f);
            Espalhar(secas.Take(3).ToArray(), 18, mundo, foraDoResto, 2, .7f, 1f, 2f); // troncos caídos
            log.Add($"{n} coisas espalhadas (lama, poças, papéis, lixo, sacos, estrago na pista, cavaletes e cones caídos, entulho, móveis arrastados, carros virados, troncos)");
            foreach (var f in faixas) foreach (var r in f.GetComponentsInChildren<Renderer>(true)) if (r.bounds.size.y < .3f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // --- o estado da cidade
            var est = new GameObject("Estado_Da_Cidade"); Undo.RegisterCreatedObjectUndo(est, "estado");
            var e = est.AddComponent<EstadoDaCidade>();
            e.baguncaPorFaixa = faixas.Select(f => f.gameObject).ToArray();
            e.soArrumada = grupos;
            var gramado = Raiz("Cidade")?.Find("Chao/Gramado_Externo (1)");
            e.grama = gramado != null ? gramado.GetComponent<Renderer>() : null;
            e.gramaVerde = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Hub/Grama_Hub.mat");
            e.gramaSeca = Grama("Grama_Seca_Hub", "Assets/Art/Texturas/Chao/Grama_Seca_Cor.jpg", new Color(1f, 1f, 1f));
            e.gramaMeioSeca = Grama("Grama_Meio_Seca_Hub", "Assets/Art/Texturas/Chao/Grama_Meio_Seca_Cor.jpg", new Color(1.2f, 1.15f, 1.05f));
            e.lagos = todos.Where(r => r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Agua_Hub")).ToArray();
            e.ambiente = Object.FindAnyObjectByType<AmbientePadrao>(FindObjectsInactive.Include);
            e.sol = e.ambiente != null ? e.ambiente.sol : Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).FirstOrDefault(l => l.type == LightType.Directional);
            if (e.sol != null) { e.intensidadeDoSol = e.sol.intensity; e.corDoSol = e.sol.color; }
            // a terra verde das floreiras (e de outros canteiros) seca junto
            e.verdeSeco = e.gramaSeca;
            e.verdesQueSecam.Clear();
            foreach (var g in cena.GetRootGameObjects().Where(g => g.name.StartsWith("Canteiro")))
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                        if (ms[i] != null && ms[i].name.StartsWith("Pal_Verde"))
                            e.verdesQueSecam.Add(new EstadoDaCidade.Verde { renderer = r, indice = i, original = ms[i] });
                }
            log.Add($"{e.verdesQueSecam.Count} pedaços de terra verde de floreiras que secam na cidade bagunçada");
            e.Aplicar(4, false); // a cena fica salva arrumada
            EditorUtility.SetDirty(e);
            EditorSceneManager.MarkSceneDirty(cena);
            log.Add($"Estado_Da_Cidade: grama {(e.grama != null ? "ok" : "NÃO ACHEI")}, {e.lagos.Length} lagos, sol {(e.sol != null ? "ok" : "NÃO ACHEI")}");
            return string.Join("\n", log);
        }

        // Poça de enchente: um disco achatado com contorno irregular, de água barrenta.
        static Mesh discoDaPoca;
        static Material aguaDaPoca;
        static GameObject Poca(Transform pai, Vector3 pos, float raio, float semente)
        {
            if (discoDaPoca == null)
            {
                discoDaPoca = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Malhas/Poca_De_Enchente.asset");
                if (discoDaPoca == null)
                {
                    const int n = 28;
                    var vs = new List<Vector3> { Vector3.zero }; var tris = new List<int>(); var uvs = new List<Vector2> { new Vector2(.5f, .5f) };
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n;
                        float r = .5f * (1f + .18f * Mathf.Sin(a * 3f) + .1f * Mathf.Sin(a * 5f + 1.3f));
                        vs.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); uvs.Add(new Vector2(.5f + Mathf.Cos(a) * r, .5f + Mathf.Sin(a) * r));
                        tris.AddRange(new[] { 0, (i + 1) % n + 1, i + 1 });
                    }
                    discoDaPoca = new Mesh { name = "Poca_De_Enchente" };
                    discoDaPoca.SetVertices(vs); discoDaPoca.SetUVs(0, uvs); discoDaPoca.SetTriangles(tris, 0);
                    discoDaPoca.SetNormals(Enumerable.Repeat(Vector3.up, vs.Count).ToList()); discoDaPoca.RecalculateBounds();
                    AssetDatabase.CreateAsset(discoDaPoca, "Assets/Art/Malhas/Poca_De_Enchente.asset");
                }
            }
            if (aguaDaPoca == null)
            {
                const string caminho = "Assets/Materials/Hub/Agua_Da_Poca.mat";
                aguaDaPoca = AssetDatabase.LoadAssetAtPath<Material>(caminho);
                if (aguaDaPoca == null)
                {
                    var base0 = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Hub/Agua_Hub_0.mat");
                    aguaDaPoca = new Material(base0); AssetDatabase.CreateAsset(aguaDaPoca, caminho);
                }
                aguaDaPoca.SetColor("_BaseColor", new Color(.58f, .50f, .36f));
                aguaDaPoca.SetTextureScale("_BaseMap", new Vector2(.6f, .6f));
                aguaDaPoca.SetFloat("_Smoothness", .9f);
                EditorUtility.SetDirty(aguaDaPoca);
            }
            var go = new GameObject("Poca_De_Enchente");
            go.transform.SetParent(pai, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, semente * 360f, 0));
            go.transform.localScale = new Vector3(raio * 2f, 1f, raio * 2f * (.7f + semente * .5f));
            go.AddComponent<MeshFilter>().sharedMesh = discoDaPoca;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = aguaDaPoca; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static bool Dentro(Transform t, HashSet<GameObject> conjunto)
        {
            for (var x = t; x != null; x = x.parent) if (conjunto.Contains(x.gameObject)) return true;
            return false;
        }

        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        static GameObject Por(string prefab, Transform pai, Vector3 pos, float giro, float escala)
        {
            if (!cache.TryGetValue(prefab, out var pf) || pf == null) { pf = AssetDatabase.LoadAssetAtPath<GameObject>(Pref + prefab + ".prefab"); cache[prefab] = pf; }
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, pai);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));
            go.transform.localScale *= escala;
            return go;
        }

        static string[] Leves(IEnumerable<string> nomes, int maxTris)
        {
            return nomes.Where(n =>
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Pref + n + ".prefab");
                return pf != null && pf.GetComponentsInChildren<MeshFilter>(true).Sum(m => m.sharedMesh ? m.sharedMesh.triangles.Length / 3 : 0) <= maxTris;
            }).ToArray();
        }

        static Material Grama(string nome, string cor, Color tom)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(cor);
            if (imp != null && imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 4; imp.SaveAndReimport(); }
            string caminho = $"Assets/Materials/Hub/{nome}.mat";
            var verde = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Hub/Grama_Hub.mat");
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null) { m = new Material(verde); AssetDatabase.CreateAsset(m, caminho); }
            m.CopyPropertiesFromMaterial(verde);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(cor));
            m.SetColor("_BaseColor", tom);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
