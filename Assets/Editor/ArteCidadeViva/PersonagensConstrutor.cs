using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CidadeViva.EditorArte
{
    // Personagens (2026-12-04):
    // 1. Cabelo novo do filho mais velho (o personagem da criança): o cabelo do Médico (mesmo pacote Quaternius),
    //    em preto, preso ao osso Head do prefab Familia_FilhoMaisVelho_Animado. O cabelo antigo sai do corpo
    //    (cópia da malha sem o material 5). Vale em todas as cenas, porque elas usam o prefab.
    //    O ArteImportador.GerarPrefabs chama isto de novo quando refaz o prefab.
    // 2. Tabela das cores das pessoas da cidade (Assets/Resources/TabelaDeGente.asset), usada pela VariacaoDeGente.
    public static class PersonagensConstrutor
    {
        const string PastaDasMalhas = "Assets/Art/Personagens/Malhas";
        public const string PrefabDoJogador = "Assets/Prefabs/Art/Personagens/Familia_FilhoMaisVelho_Animado.prefab";
        const string ModeloDoJogador = "Assets/Art/Personagens/Modelos/QuaterniusCharacters/Casual2_Male.fbx";
        const string ModeloDoCabelo = "Assets/Art/Personagens/Modelos/QuaterniusCharacters/Doctor_Male_Young.fbx";
        const int MaterialDoCabelo = 5;

        [MenuItem("Cidade Viva/Personagens/Pôr o cabelo novo no filho mais velho")]
        public static void CabeloDoJogador()
        {
            ArtePaleta.GarantirPasta(PastaDasMalhas);
            Mesh corpoOriginal = Malha(ModeloDoJogador);
            Mesh corpoDoMedico = Malha(ModeloDoCabelo);
            if (corpoOriginal == null || corpoDoMedico == null) { Debug.LogError("[Personagens] modelo não achado"); return; }

            // Corpo sem o cabelo antigo.
            var semCabelo = Object.Instantiate(corpoOriginal);
            semCabelo.name = "FilhoMaisVelho_SemCabelo";
            semCabelo.SetTriangles(new int[0], MaterialDoCabelo);
            semCabelo = Gravar(semCabelo, PastaDasMalhas + "/FilhoMaisVelho_SemCabelo.asset");

            // Cabelo do Médico, no espaço do osso Head (todos os vértices do cabelo seguem só a cabeça).
            var ossosDoMedico = OssosDoModelo(ModeloDoCabelo);
            int head = System.Array.FindIndex(ossosDoMedico, b => b.name == "Head");
            Matrix4x4 bp = corpoDoMedico.bindposes[head];
            int[] tri = corpoDoMedico.GetTriangles(MaterialDoCabelo);
            var usados = tri.Distinct().ToList();
            var novo = new Dictionary<int, int>();
            for (int i = 0; i < usados.Count; i++) novo[usados[i]] = i;
            Vector3[] v = corpoDoMedico.vertices, n = corpoDoMedico.normals;
            var cabelo = new Mesh { name = "Cabelo_Do_Jogador" };
            cabelo.vertices = usados.Select(i => bp.MultiplyPoint3x4(v[i])).ToArray();
            cabelo.normals = usados.Select(i => bp.MultiplyVector(n[i]).normalized).ToArray();
            cabelo.triangles = tri.Select(i => novo[i]).ToArray();
            cabelo.RecalculateBounds();
            cabelo = Gravar(cabelo, PastaDasMalhas + "/Cabelo_Do_Jogador.asset");

            var raiz = PrefabUtility.LoadPrefabContents(PrefabDoJogador);
            try
            {
                var corpo = raiz.GetComponentInChildren<SkinnedMeshRenderer>();
                corpo.sharedMesh = semCabelo;
                Transform cabeca = raiz.GetComponentsInChildren<Transform>(true).First(t => t.name == "Head");
                Transform velho = cabeca.Find("Cabelo");
                if (velho != null) Object.DestroyImmediate(velho.gameObject);
                var go = new GameObject("Cabelo");
                go.layer = cabeca.gameObject.layer;
                go.transform.SetParent(cabeca, false);
                go.AddComponent<MeshFilter>().sharedMesh = cabelo;
                go.AddComponent<MeshRenderer>().sharedMaterial = ArtePaleta.Mat("Cabelo_Preto");
                PrefabUtility.SaveAsPrefabAsset(raiz, PrefabDoJogador);
            }
            finally { PrefabUtility.UnloadPrefabContents(raiz); }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Personagens] cabelo novo: {cabelo.vertexCount} vértices");
        }

        static Mesh Malha(string fbx) => AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().FirstOrDefault(m => m.name == "Body")
                                         ?? AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().FirstOrDefault();

        static Transform[] OssosDoModelo(string fbx)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            return modelo.GetComponentInChildren<SkinnedMeshRenderer>().bones;
        }

        static Mesh Gravar(Mesh m, string caminho)
        {
            var antigo = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
            if (antigo == null) { AssetDatabase.CreateAsset(m, caminho); return m; }
            EditorUtility.CopySerialized(m, antigo);
            antigo.name = System.IO.Path.GetFileNameWithoutExtension(caminho);
            EditorUtility.SetDirty(antigo);
            return antigo;
        }

        // ------------------------------------------------------------------ cores das pessoas

        static readonly (string prefab, bool idoso)[] Gente =
        {
            ("Pedestre_Mulher", false), ("Trabalhador", false), ("Trabalhadora", false), ("Medico", false),
            ("Medica", false), ("Idoso", true), ("Idosa", true),
        };

        [MenuItem("Cidade Viva/Personagens/Refazer a tabela de cores das pessoas da cidade")]
        public static TabelaDeGente TabelaDeGente()
        {
            const string caminho = "Assets/Resources/TabelaDeGente.asset";
            var t = AssetDatabase.LoadAssetAtPath<TabelaDeGente>(caminho);
            if (t == null) { t = ScriptableObject.CreateInstance<TabelaDeGente>(); AssetDatabase.CreateAsset(t, caminho); }
            t.peles = Mats("Pele_1", "Pele_2", "Pele_3");
            t.camisas = Mats("Vermelho", "Mostarda", "Azul", "Rosa", "Verde", "Petroleo_Claro", "Laranja", "Branco", "Azul_Claro", "Verde_Claro", "Terracota", "Verde_Vivo", "Cinza_Claro");
            t.calcas = Mats("Petroleo_Escuro", "Cinza_Escuro", "Grafite", "Azul", "Marrom", "Verde_Escuro", "Areia", "Marrom_Escuro", "Verde_Musgo");
            t.cabelos = Mats("Cabelo_Preto", "Marrom_Escuro", "Marrom", "Mostarda", "Marrom_Claro");
            t.cabelosGrisalhos = Mats("Cinza_Claro", "Branco", "Cinza");
            t.modelos = new List<ModeloDeGente>();
            var relatorio = new List<string>();
            foreach (var (prefab, idoso) in Gente)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Art/Personagens/{prefab}.prefab");
                var smr = p.GetComponentInChildren<SkinnedMeshRenderer>();
                var fbx = AssetDatabase.GetAssetPath(smr.sharedMesh);
                var mapa = ((ModelImporter)AssetImporter.GetAtPath(fbx)).GetExternalObjectMap()
                    .Where(k => k.Key.type == typeof(Material)).ToDictionary(k => k.Key.name, k => k.Value as Material);
                bool medico = mapa.ContainsKey("Main");
                var m = new ModeloDeGente
                {
                    nome = prefab, malha = smr.sharedMesh, idoso = idoso,
                    pele = Slot(smr, mapa, "Skin"),
                    camisa = Slot(smr, mapa, medico ? "Black" : "Shirt"),
                    calca = Slot(smr, mapa, medico ? "Brown" : "Pants"),
                    cabelo = Slot(smr, mapa, "Hair"),
                };
                t.modelos.Add(m);
                relatorio.Add($"{prefab}: pele {m.pele}, camisa {m.camisa}, calça {m.calca}, cabelo {m.cabelo}");
            }
            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();
            Debug.Log("[Personagens] tabela de cores:\n" + string.Join("\n", relatorio));
            return t;
        }

        static Material[] Mats(params string[] nomes) => nomes.Select(ArtePaleta.Mat).ToArray();

        // Qual material do corpo é a parte. Se a mesma cor serve a duas partes (cinto e cabelo do idoso),
        // o cabelo é o pedaço mais alto e as outras partes o mais baixo.
        static int Slot(SkinnedMeshRenderer smr, Dictionary<string, Material> mapa, string parte)
        {
            if (!mapa.TryGetValue(parte, out Material mat) || mat == null) return -1;
            var mats = smr.sharedMaterials;
            var candidatos = Enumerable.Range(0, mats.Length).Where(i => mats[i] == mat).ToList();
            if (candidatos.Count <= 1) return candidatos.Count == 1 ? candidatos[0] : -1;
            var malha = smr.sharedMesh;
            var v = malha.vertices;
            float Altura(int s) => malha.GetTriangles(s).Select(i => smr.transform.TransformPoint(v[i]).y).DefaultIfEmpty(0).Average();
            return parte == "Hair" ? candidatos.OrderByDescending(Altura).First() : candidatos.OrderBy(Altura).First();
        }
    }
}
