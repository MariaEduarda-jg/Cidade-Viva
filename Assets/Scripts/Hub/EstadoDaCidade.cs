using System;
using System.Collections.Generic;
using UnityEngine;

// A cidade do Hub inteira, bagunçada depois da enchente e arrumada aos poucos (2026-12-03).
// O cenário salvo na cena é a cidade ARRUMADA. A bagunça (árvores secas, lama, poças, lixo, entulho, móveis arrastados,
// carros virados) fica em Cidade_Baguncada/Faixa_1..4, e as plantas e árvores saudáveis estão listadas em soArrumada.
// O progresso é o mesmo do ChaosController: os 38 verbetes do perfil, em 4 faixas (0 = 0-25%, ..., 4 = completo).
//   - bagunça da faixa i (0..3): ligada enquanto Faixa <= i (a da faixa 0 é a primeira a sumir);
//   - plantas saudáveis do grupo i: ligadas quando Faixa > i (cada árvore seca é trocada pela saudável do mesmo grupo);
//   - grama seca (faixas 0 e 1), meio seca (2) e verde (3 e 4); sol, céu, neblina e lagos vão do escuro e sujo ao normal.
[DefaultExecutionOrder(500)] // depois do AmbientePadrao, que acende o céu e a luz de sempre
public class EstadoDaCidade : MonoBehaviour
{
    [Serializable]
    public class Grupo { public List<GameObject> objetos = new List<GameObject>(); }

    // Um pedaço verde de outra coisa (a terra das floreiras): seca junto com a grama.
    [Serializable]
    public class Verde { public Renderer renderer; public int indice; public Material original; }

    public GameObject[] baguncaPorFaixa = new GameObject[4];
    public Grupo[] soArrumada = new Grupo[4];

    [Header("Chão")]
    public Renderer grama;
    public Material gramaSeca, gramaMeioSeca, gramaVerde;
    public Renderer[] lagos = new Renderer[0];
    public Color corDosLagosSujos = new Color(0.62f, 0.50f, 0.32f);
    public List<Verde> verdesQueSecam = new List<Verde>();
    public Material verdeSeco;

    [Header("Luz da cidade arrumada (guardada na montagem)")]
    public AmbientePadrao ambiente;
    public Light sol;
    public float intensidadeDoSol = 1f;
    public Color corDoSol = Color.white;

    [Header("Cidade bagunçada")]
    [Range(0f, 1f)] public float solBaguncado = 0.55f;
    public Color corDoSolBaguncado = new Color(0.78f, 0.80f, 0.86f);
    [Range(0f, 1f)] public float ambienteBaguncado = 0.6f;
    public Color neblinaBaguncada = new Color(0.55f, 0.55f, 0.53f);
    public float neblinaInicioBaguncada = 25f;
    public float neblinaFimBaguncada = 170f;
    public Color ceuTopoBaguncado = new Color(0.47f, 0.50f, 0.55f);
    public Color ceuHorizonteBaguncado = new Color(0.66f, 0.64f, 0.60f);
    public Color ceuChaoBaguncado = new Color(0.50f, 0.47f, 0.43f);

    // Pra testar sem jogar: -1 = progresso de verdade; 0 a 4 = finge aquela faixa.
    public static int faixaSimulada = -1;

    public int Faixa { get; private set; } = 4;
    Material ceu;
    MaterialPropertyBlock bloco;

    void OnEnable() { GameProgress.VerbetesMudaram += Atualizar; }
    void OnDisable() { GameProgress.VerbetesMudaram -= Atualizar; }
    void Start() { Atualizar(); }

    public void Atualizar()
    {
        int faixa;
        if (faixaSimulada >= 0) faixa = Mathf.Clamp(faixaSimulada, 0, 4);
        else
        {
            int total = VerbeteDatabase.Instancia != null ? VerbeteDatabase.Instancia.Todos.Count : 38;
            float p = total > 0 ? GameProgress.ContarVerbetesDesbloqueados() / (float)total : 0f;
            faixa = p >= 1f ? 4 : Mathf.Clamp(Mathf.FloorToInt(p * 4f), 0, 3);
        }
        Aplicar(faixa, true);
    }

    // noJogo = false: prévia no editor (troca objetos, grama, sol e lagos; não mexe no céu nem na neblina).
    public void Aplicar(int faixa, bool noJogo)
    {
        Faixa = faixa;
        for (int i = 0; i < baguncaPorFaixa.Length; i++)
            if (baguncaPorFaixa[i] != null) baguncaPorFaixa[i].SetActive(faixa <= i);
        for (int i = 0; i < soArrumada.Length; i++)
            if (soArrumada[i] != null)
                foreach (var o in soArrumada[i].objetos)
                    if (o != null) o.SetActive(faixa > i);

        if (grama != null)
        {
            var m = faixa <= 1 ? gramaSeca : faixa == 2 ? gramaMeioSeca : gramaVerde;
            if (m != null) grama.sharedMaterial = m;
        }

        foreach (var v in verdesQueSecam)
        {
            if (v.renderer == null || v.original == null) continue;
            var ms = v.renderer.sharedMaterials;
            if (v.indice >= ms.Length) continue;
            ms[v.indice] = faixa <= 1 && verdeSeco != null ? verdeSeco : v.original;
            v.renderer.sharedMaterials = ms;
        }

        float t = faixa / 4f;
        if (sol != null)
        {
            sol.intensity = Mathf.Lerp(intensidadeDoSol * solBaguncado, intensidadeDoSol, t);
            sol.color = Color.Lerp(corDoSolBaguncado, corDoSol, t);
        }
        if (bloco == null) bloco = new MaterialPropertyBlock();
        foreach (var r in lagos)
        {
            if (r == null) continue;
            r.GetPropertyBlock(bloco);
            bloco.SetColor("_BaseColor", Color.Lerp(corDosLagosSujos, Color.white, t));
            r.SetPropertyBlock(bloco);
        }

        if (!noJogo || ambiente == null) return;
        float a = Mathf.Lerp(ambienteBaguncado, 1f, t);
        RenderSettings.ambientSkyColor = Escurecer(ambiente.ambienteCeu, a);
        RenderSettings.ambientEquatorColor = Escurecer(ambiente.ambienteHorizonte, a);
        RenderSettings.ambientGroundColor = Escurecer(ambiente.ambienteChao, a);
        if (ambiente.neblina)
        {
            RenderSettings.fogColor = Color.Lerp(neblinaBaguncada, ambiente.corDaNeblina, t);
            RenderSettings.fogStartDistance = Mathf.Lerp(neblinaInicioBaguncada, ambiente.neblinaInicio, t);
            RenderSettings.fogEndDistance = Mathf.Lerp(neblinaFimBaguncada, ambiente.neblinaFim, t);
        }
        if (ambiente.ceu != null)
        {
            // cópia só pra esta partida: o material do céu do projeto não muda
            if (ceu == null) ceu = new Material(ambiente.ceu);
            ceu.SetColor("_CorTopo", Color.Lerp(ceuTopoBaguncado, ambiente.ceu.GetColor("_CorTopo"), t));
            ceu.SetColor("_CorHorizonte", Color.Lerp(ceuHorizonteBaguncado, ambiente.ceu.GetColor("_CorHorizonte"), t));
            ceu.SetColor("_CorChao", Color.Lerp(ceuChaoBaguncado, ambiente.ceu.GetColor("_CorChao"), t));
            RenderSettings.skybox = ceu;
        }
        DynamicGI.UpdateEnvironment();
    }

    static Color Escurecer(Color c, float a)
    {
        // escurece e tira um pouco da cor (dia nublado)
        float cinza = (c.r + c.g + c.b) / 3f;
        var semCor = Color.Lerp(new Color(cinza, cinza, cinza), c, a);
        return semCor * a;
    }

    void OnDestroy() { if (ceu != null) Destroy(ceu); }
}
