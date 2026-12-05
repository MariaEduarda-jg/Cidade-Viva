using System.Collections.Generic;
using UnityEngine;

// Por onde a criança anda no Hub (2026-12-04): a tenda, o portal GLOTEC e a calçada norte do Eixo (do lado da
// tenda). Paredes invisíveis na beira das pistas: só se atravessa uma pista pela faixa de pedestre. As faixas que
// cruzam o Eixão (e as pistas do leste) aparecem com a missão das faixas (d2_pontes3); antes, a calçada acaba no
// Eixão. Depois da campanha abre também o gramado da festa (do outro lado do Eixão, com o círculo e os bancos).
// As paredes são criadas na hora (camada Ignore Raycast), no lugar das antigas Evento_Glotec/Paredes, que só são
// desligadas no jogo (a cena não muda).
public class LimitesDoEixo : MonoBehaviour
{
    public static LimitesDoEixo Instancia { get; private set; }

    // Missão que pinta as faixas do Eixão (a calçada passa a atravessar o Eixão).
    public const string MissaoDasFaixas = "d2_pontes3";

    static readonly Rect[] Areas =
    {
        Rect.MinMaxRect(-281.5f, 125f, -162.5f, 232.5f), // dentro da tenda
        Rect.MinMaxRect(-233f, 121f, -210f, 126f),       // o portal GLOTEC
        Rect.MinMaxRect(-392f, 118.3f, 117f, 124f),      // a calçada norte do Eixo Monumental
    };
    // O gramado da festa (círculo, bancos, caminhos): só depois da campanha.
    public static readonly Rect Festa = Rect.MinMaxRect(-99.5f, 123f, -2f, 246f);
    // Pistas que cruzam a calçada norte (Eixão e pistas do leste).
    static readonly Rect[] Pistas =
    {
        Rect.MinMaxRect(-129.4f, 76f, -121.2f, 130f),
        Rect.MinMaxRect(-108.2f, 76f, -100f, 130f),
        Rect.MinMaxRect(88f, 76f, 96.2f, 130f),
        Rect.MinMaxRect(107.8f, 76f, 116f, 130f),
    };
    // As faixas de pedestre dessas pistas, na calçada norte (z das listras 120,4 a 122,6, com folga).
    const float FaixaZ0 = 119.8f, FaixaZ1 = 123.2f;

    const float Celula = .5f, X0 = -400f, Z0 = 60f;
    const int NX = 1060, NZ = 380; // x -400 a 130, z 60 a 250

    private bool[,] livre;
    private Transform paredes;
    private BoxCollider chaoDaFesta;
    private bool faixas, festa, montado;

    private void Awake()
    {
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        Atualizar();
    }

    // Faixas pintadas? (fora da campanha, ou sem campanha, sempre.)
    public static bool FaixasProntas
    {
        get
        {
            if (!Campanha.Existe || Campanha.Acabou || Perfis.Ativo.professor) return true;
            MissaoDaCampanha m = Campanha.Buscar(MissaoDasFaixas);
            return m == null || Campanha.Feita(m);
        }
    }

    public static bool FestaAberta => Campanha.Existe && (Campanha.Acabou || Perfis.Ativo.professor);

    // Refaz as paredes se o estado mudou (missão das faixas feita, campanha terminada).
    public void Atualizar()
    {
        bool f = FaixasProntas, fe = FestaAberta;
        if (montado && f == faixas && fe == festa) return;
        faixas = f; festa = fe; montado = true;
        Montar();
    }

    public bool Andavel(Vector3 p)
    {
        if (livre == null) return true;
        int i = Mathf.FloorToInt((p.x - X0) / Celula), j = Mathf.FloorToInt((p.z - Z0) / Celula);
        if (i < 0 || j < 0 || i >= NX || j >= NZ) return false;
        return livre[i, j];
    }

    // O ponto andável mais perto (pra quem toca no mapa fora do caminho): procura em anéis na grade.
    public Vector3 MaisPerto(Vector3 p)
    {
        if (livre == null) return p;
        int ci = Mathf.Clamp(Mathf.FloorToInt((p.x - X0) / Celula), 0, NX - 1);
        int cj = Mathf.Clamp(Mathf.FloorToInt((p.z - Z0) / Celula), 0, NZ - 1);
        if (Folgado(ci, cj)) return p;
        int max = Mathf.Max(NX, NZ);
        for (int r = 1; r < max; r++)
        {
            int melhorI = -1, melhorJ = -1; float melhor = float.MaxValue;
            for (int di = -r; di <= r; di++)
                foreach (int dj in (Mathf.Abs(di) == r ? Faixa(r) : new[] { -r, r }))
                {
                    int i = ci + di, j = cj + dj;
                    if (i < 0 || j < 0 || i >= NX || j >= NZ || !Folgado(i, j)) continue;
                    float d = di * di + dj * dj;
                    if (d < melhor) { melhor = d; melhorI = i; melhorJ = j; }
                }
            if (melhorI >= 0) return new Vector3(X0 + (melhorI + .5f) * Celula, p.y, Z0 + (melhorJ + .5f) * Celula);
        }
        return p;
    }

    // Andável com 1,5 m de chão andável em volta (não fica na beira da pista nem colado na parede).
    private bool Folgado(int i, int j)
    {
        const int k = 3;
        for (int di = -k; di <= k; di++)
            for (int dj = -k; dj <= k; dj++)
            {
                int a = i + di, b = j + dj;
                if (a < 0 || b < 0 || a >= NX || b >= NZ || !livre[a, b]) return false;
            }
        return true;
    }

    private static int[] Faixa(int r)
    {
        var a = new int[2 * r + 1];
        for (int k = 0; k < a.Length; k++) a[k] = k - r;
        return a;
    }

    private static bool DaBagunca(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == "Cidade_Baguncada") return true;
        return false;
    }

    private void Marcar(Rect r, bool valor)
    {
        int i0 = Mathf.Max(0, Mathf.RoundToInt((r.xMin - X0) / Celula)), i1 = Mathf.Min(NX, Mathf.RoundToInt((r.xMax - X0) / Celula));
        int j0 = Mathf.Max(0, Mathf.RoundToInt((r.yMin - Z0) / Celula)), j1 = Mathf.Min(NZ, Mathf.RoundToInt((r.yMax - Z0) / Celula));
        for (int i = i0; i < i1; i++)
            for (int j = j0; j < j1; j++) livre[i, j] = valor;
    }

    private void Montar()
    {
        livre = new bool[NX, NZ];
        foreach (Rect r in Areas) Marcar(r, true);
        if (festa) Marcar(Festa, true);
        foreach (Rect p in Pistas)
        {
            Marcar(p, false);
            if (!faixas) continue;
            Marcar(Rect.MinMaxRect(p.xMin, FaixaZ0, p.xMax, FaixaZ1), true);
            // Lixo da bagunça (Cidade_Baguncada) em cima da faixa ou na saída dela não segura ninguém.
            Vector3 c = new Vector3(p.center.x, 1f, (FaixaZ0 + FaixaZ1) / 2f);
            foreach (Collider col in Physics.OverlapBox(c, new Vector3(p.width / 2f + 1.5f, 1f, (FaixaZ1 - FaixaZ0) / 2f + .8f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (DaBagunca(col.transform)) col.enabled = false;
        }

        // As paredes antigas (feitas pelo EixoFinal) saem só no jogo.
        GameObject velhas = GameObject.Find("Evento_Glotec/Paredes");
        if (velhas != null) velhas.SetActive(false);
        if (paredes != null) Destroy(paredes.gameObject);
        paredes = new GameObject("Paredes_Do_Jogo").transform;
        paredes.gameObject.layer = 2;
        paredes.SetParent(transform, false);
        int n = 0;
        void Parede(Vector3 c, Vector3 t)
        {
            var go = new GameObject("Parede");
            go.layer = 2;
            go.transform.SetParent(paredes, false);
            var b = go.AddComponent<BoxCollider>();
            b.center = c;
            b.size = t;
            n++;
        }
        for (int i = 1; i < NX; i++)
        {
            int inicio = -1;
            for (int j = 0; j <= NZ; j++)
            {
                bool borda = j < NZ && livre[i - 1, j] != livre[i, j];
                if (borda && inicio < 0) inicio = j;
                if (borda || inicio < 0) continue;
                float a = Z0 + inicio * Celula, b = Z0 + j * Celula;
                Parede(new Vector3(X0 + i * Celula, 3f, (a + b) / 2f), new Vector3(1f, 6f, b - a + 1f));
                inicio = -1;
            }
        }
        for (int j = 1; j < NZ; j++)
        {
            int inicio = -1;
            for (int i = 0; i <= NX; i++)
            {
                bool borda = i < NX && livre[i, j - 1] != livre[i, j];
                if (borda && inicio < 0) inicio = i;
                if (borda || inicio < 0) continue;
                float a = X0 + inicio * Celula, b = X0 + i * Celula;
                Parede(new Vector3((a + b) / 2f, 3f, Z0 + j * Celula), new Vector3(b - a + 1f, 6f, 1f));
                inicio = -1;
            }
        }

        // Chão firme no gramado da festa (o gramado é só desenho).
        if (festa && chaoDaFesta == null)
        {
            var chao = new GameObject("Chao_Da_Festa");
            chao.transform.SetParent(transform, false);
            chaoDaFesta = chao.AddComponent<BoxCollider>();
            chaoDaFesta.center = new Vector3(Festa.center.x, -.5f, Festa.center.y);
            chaoDaFesta.size = new Vector3(Festa.width + 4f, 1f, Festa.height + 4f);
        }
        Physics.SyncTransforms();
        if (CampanhaNoHub.Instancia != null) CampanhaNoHub.Instancia.LimitesMudaram();
    }
}
