using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gente da cidade com cores variadas (2026-12-04): o mesmo modelo de pessoa (pedestre, trabalhador,
// médico, idoso...) aparecia igual várias vezes junto. Em toda cena, cada pessoa desses modelos ganha
// uma cor de pele, de roupa, de calça e de cabelo sorteada da paleta (TabelaDeGente). O sorteio depende
// do lugar da pessoa na cena, então ela é sempre igual quando a cena abre de novo. Nada das cenas muda:
// só os materiais, no jogo.
// Ficam como são: a família (outros modelos), os NPCs da campanha (NpcDaCampanha), quem vai no carro
// (OcupanteDoCarro), os voluntários dos filmes (grupo "Voluntarios") e quem tiver o componente SemVariacao.
public static class VariacaoDeGente
{
    private static TabelaDeGente tabela;
    private static readonly HashSet<SkinnedMeshRenderer> feitos = new HashSet<SkinnedMeshRenderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        tabela = Resources.Load<TabelaDeGente>("TabelaDeGente");
        if (tabela == null) return;
        SceneManager.sceneLoaded += (s, m) => { feitos.RemoveWhere(r => r == null); VariarTudo(); };
        var vigia = new GameObject("Variacao_De_Gente");
        vigia.hideFlags = HideFlags.HideInHierarchy;
        Object.DontDestroyOnLoad(vigia);
        vigia.AddComponent<Vigia>();
        VariarTudo();
    }

    // Pessoas criadas depois de a cena abrir também entram (o vigia olha a cada segundo).
    private class Vigia : MonoBehaviour
    {
        private float proxima;
        private void Update()
        {
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 1f;
            VariarTudo();
        }
    }

    public static void VariarTudo()
    {
        if (tabela == null) return;
        foreach (SkinnedMeshRenderer r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include))
            Variar(r);
    }

    public static void Variar(SkinnedMeshRenderer r)
    {
        if (r == null || tabela == null || feitos.Contains(r)) return;
        feitos.Add(r);
        ModeloDeGente m = tabela.Buscar(r.sharedMesh);
        if (m == null || Isento(r.transform)) return;
        uint h = Hash(r.gameObject.scene.name + "|" + Caminho(r.transform));
        Material[] mats = r.sharedMaterials;
        Trocar(mats, m.pele, tabela.peles, ref h);
        Trocar(mats, m.camisa, tabela.camisas, ref h);
        Trocar(mats, m.calca, tabela.calcas, ref h);
        Trocar(mats, m.cabelo, m.idoso ? tabela.cabelosGrisalhos : tabela.cabelos, ref h);
        r.sharedMaterials = mats;
    }

    private static bool Isento(Transform t)
    {
        for (; t != null; t = t.parent)
        {
            if (t.GetComponent<NpcDaCampanha>() != null || t.GetComponent<OcupanteDoCarro>() != null || t.GetComponent<SemVariacao>() != null)
                return true;
            if (t.name.StartsWith("Voluntario")) return true;
        }
        return false;
    }

    private static void Trocar(Material[] mats, int i, Material[] opcoes, ref uint h)
    {
        h = h * 1103515245u + 12345u;
        if (i < 0 || i >= mats.Length || opcoes == null || opcoes.Length == 0) return;
        Material m = opcoes[(int)((h >> 8) % (uint)opcoes.Length)];
        if (m != null) mats[i] = m;
    }

    private static string Caminho(Transform t)
    {
        var sb = new System.Text.StringBuilder();
        for (; t != null; t = t.parent) sb.Insert(0, "/" + t.name + "#" + t.GetSiblingIndex());
        return sb.ToString();
    }

    private static uint Hash(string s)
    {
        uint h = 2166136261u;
        foreach (char c in s) { h ^= c; h *= 16777619u; }
        return h;
    }
}
