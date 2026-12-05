using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

// Um plano do filme: uma câmera virtual andando por um caminho em curva (spline dolly), olhando pra um alvo
// que também anda. Os planos vizinhos se sobrepõem (a Timeline mistura as câmeras nesse trecho).
[Serializable]
public class PlanoDoFilme
{
    public string nome;
    [TextArea] public string legenda;
    public float inicio, fim;
    public CinemachineCamera camera;
    public CinemachineSplineDolly dolly;
    public Transform alvo;
    public Vector3 alvoDe, alvoAte;
}

[Serializable]
public class FilmeDoHub
{
    public string nome;
    public TimelineAsset timeline;
    public GameObject grupo;
    public PlanoDoFilme[] planos = new PlanoDoFilme[0];
    public float Duracao { get { return planos.Length > 0 ? planos[planos.Length - 1].fim : 0f; } }
}

// Abertura e final do jogo, dentro da própria cena do Hub (2026-12-03). Tudo fica no grupo "Cinematica",
// desligado durante o jogo; a Historia liga quando é a hora (primeira vez do perfil, "Ver abertura" no menu,
// 38 verbetes, "Ver o final" no Álbum). A câmera do jogo ganha um CinemachineBrain só enquanto o filme passa;
// a Timeline mistura os planos e este script anda as câmeras e faz o resto (céu, chuva, enchente, bagunça,
// família, tenda). No fim da abertura a última câmera para exatamente onde a câmera do jogo fica e o jogo
// começa ali, sem corte. Legendas curtas, "Ouvir" (nada é narrado sozinho) e "Pular".
public class CinematicaDoHub : MonoBehaviour
{
    public FilmeDoHub abertura = new FilmeDoHub();
    public FilmeDoHub final = new FilmeDoHub();
    public PlayableDirector diretor;
    public float mistura = 1.2f;

    [Header("Jogo (desligado durante o filme)")]
    public Camera cameraDoJogo;
    public CameraFollow seguirOJogador;
    public PlayerMovement movimento;
    public Transform jogador;
    public GameObject interfaceDoHub;
    public Behaviour[] desligarDuranteOFilme = new Behaviour[0];

    [Header("Cidade")]
    public EstadoDaCidade estado;
    public ChaosController[] areas = new ChaosController[0];
    public TrafegoDaCidade trafego;
    public Light sol;
    public Transform[] arvoresComVento = new Transform[0];

    [Header("Abertura")]
    public CaminhanteDaCinematica[] pedestresDaAbertura = new CaminhanteDaCinematica[0];
    public Vector3[] abrigoNaRodoviaria = new Vector3[0];
    public string rotaDoOnibusDaRodoviaria = "Rodoviaria_Saida";
    public float horaDoOnibus = 6.4f;
    public ParticleSystem chuva;
    public AguaDaEnchente agua;
    public Flutuante[] levadosPelaAgua = new Flutuante[0];
    public GameObject chaoDaEnchente;
    [Tooltip("Objetos da cidade trocados pelas cópias que boiam quando a água chega (voltam no fim).")]
    public GameObject[] trocadosPelasCopias = new GameObject[0];
    public Animator[] familiaDaAbertura = new Animator[0];
    public ApontarOBraco maeAponta;
    [Header("Montagem da tenda")]
    public Transform toldo;
    public Transform[] tendas = new Transform[0];
    public Transform[] portais = new Transform[0];
    [Tooltip("Peças do mesmo portal pulam juntas (um número por peça).")]
    public int[] grupoDosPortais = new int[0];
    public CaminhanteDaCinematica[] voluntarios = new CaminhanteDaCinematica[0];

    [Header("Final")]
    public Animator[] comemoram = new Animator[0];
    public ParticleSystem confete;
    public CaminhanteDaCinematica[] pedestresDoFinal = new CaminhanteDaCinematica[0];

    [Header("Som")]
    public AudioSource som;
    public AudioClip somDoTrovao, somDaComemoracao, somDaPeca;

    [Header("Interface")]
    public GameObject canvas;
    public Text textoDaLegenda;
    public GameObject painelDaLegenda;
    public GameObject botaoOuvir;
    public GameObject botaoPular;
    public Image clarao;
    public Image preto;
    public GameObject telaFinal;
    public Transform gradeDosVerbetes;
    public GameObject modeloDoVerbete;
    public Text textoDoTotal;
    public string formatoDoTotal = "{0} de {1} verbetes do Glotrânsito";

    // ------------------------------------------------------------------ estado
    public bool Rodando { get; private set; }
    public bool EhFinal { get; private set; }
    public float Tempo { get { return diretor != null ? (float)diretor.time : 0f; } }
    public int PlanoAtual { get; private set; } = -1;
    public string LegendaAtual { get; private set; } = "";
    public bool NaTelaFinal { get; private set; }
    public static event Action Terminou;

    FilmeDoHub filme;
    CinemachineBrain cerebro;
    bool acabou;
    readonly HashSet<string> feitos = new HashSet<string>();
    readonly List<(Transform t, Vector3 p, Quaternion r, Vector3 s)> guardados = new List<(Transform, Vector3, Quaternion, Vector3)>();
    readonly List<(Transform t, Quaternion r)> arvores = new List<(Transform, Quaternion)>();
    float tempestade;   // 0 = céu do estado da cidade, 1 = tempestade
    float raio;         // clarão do relâmpago (0..1)
    float tremor;
    // céu "de base" (o do estado da cidade aplicado agora), pra tempestade escurecer por cima
    float baseSol; Color baseCorDoSol, baseCeuAmb, baseHorAmb, baseChaoAmb, baseNeblina; float baseNeblinaFim, baseNeblinaInicio;
    Color baseCeuTopo, baseCeuHorizonte; bool temCeu;
    float neblinaOriginalInicio, neblinaOriginalFim;
    static readonly int Velocidade = Animator.StringToHash("Velocidade");

    // ------------------------------------------------------------------ começar

    // Chamado pela Historia logo depois do Hub carregar (antes dos Start da cena).
    public void Comecar(bool ehFinal)
    {
        EhFinal = ehFinal;
        filme = ehFinal ? final : abertura;
        gameObject.SetActive(true);
        abertura.grupo.SetActive(!ehFinal);
        final.grupo.SetActive(ehFinal);
        Rodando = true;
        acabou = false;
        feitos.Clear();
        Time.timeScale = 1f;
        if (interfaceDoHub != null) interfaceDoHub.SetActive(false);
        if (movimento != null) movimento.enabled = false;
        if (seguirOJogador != null) seguirOJogador.enabled = false;
        foreach (var b in desligarDuranteOFilme) if (b != null) b.enabled = false;
        if (telaFinal != null) telaFinal.SetActive(false);
        if (botaoPular != null) botaoPular.SetActive(true);
        Alfa(preto, 1f);
        Alfa(clarao, 0f);
        Legenda("");
        neblinaOriginalInicio = RenderSettings.fogStartDistance;
        neblinaOriginalFim = RenderSettings.fogEndDistance;
        TrafegoDaCidade.ligadoPelaCinematica = true;
        StartCoroutine(Preparar());
    }

    IEnumerator Preparar()
    {
        // Espera um quadro: os Start da cena (estado da cidade, áreas) rodam antes e não desfazem o que vem aqui.
        yield return null;
        yield return null;
        cerebro = cameraDoJogo.gameObject.GetComponent<CinemachineBrain>();
        if (cerebro == null) cerebro = cameraDoJogo.gameObject.AddComponent<CinemachineBrain>();
        cerebro.enabled = true;
        cerebro.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, mistura);
        cerebro.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
        foreach (var p in filme.planos) if (p.camera != null) p.camera.Lens.FieldOfView = cameraDoJogo.fieldOfView;

        CidadeArrumada(true);
        if (!EhFinal)
        {
            GuardarETirarATenda();
            if (agua != null) agua.nivel = 0f;
        DevolverAFamilia();
            if (chaoDaEnchente != null) chaoDaEnchente.SetActive(false);
            foreach (var f in levadosPelaAgua) if (f != null) { f.gameObject.SetActive(false); f.Prender(); }
            if (chuva != null) chuva.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            arvores.Clear();
            foreach (var a in arvoresComVento) if (a != null) arvores.Add((a, a.localRotation));
            foreach (var a in familiaDaAbertura) if (a != null) a.SetFloat(Velocidade, 0f);
            if (maeAponta != null) maeAponta.peso = 0f;
            EsconderAFamilia();
            // A água vem da chuva (2026-12-04, pedido da usuária: nascendo da Catedral ficava esquisito):
            // o disco já começa do tamanho todo e só sobe, então a água aparece do chão em toda a cidade.
            if (agua != null) agua.raioMinimo = agua.raioMaximo;
        }
        CapturarCeu();
        if (trafego != null) trafego.Ligar();

        // última câmera da abertura: termina exatamente onde a câmera do jogo fica
        if (!EhFinal) AjustarUltimoPlano();

        diretor.playableAsset = filme.timeline;
        foreach (var saida in filme.timeline.outputs)
            if (saida.sourceObject is CinemachineTrack trilha) diretor.SetGenericBinding(trilha, cerebro);
        diretor.extrapolationMode = DirectorWrapMode.Hold;
        diretor.time = 0;
        diretor.Play();
        yield return Fade(preto, 1f, 0f, 0.7f);
    }

    void AjustarUltimoPlano()
    {
        var ultimo = abertura.planos[abertura.planos.Length - 1];
        if (ultimo.dolly == null || ultimo.dolly.Spline == null || seguirOJogador == null || jogador == null) return;
        seguirOJogador.Giro = jogador.eulerAngles.y;
        Vector3 fim = seguirOJogador.PosicaoPara(jogador.position);
        var spline = ultimo.dolly.Spline.Spline;
        int n = spline.Count;
        Vector3 local = ultimo.dolly.Spline.transform.InverseTransformPoint(fim);
        var knot = spline[n - 1];
        knot.Position = local;
        spline.SetKnot(n - 1, knot);
        spline.SetTangentMode(UnityEngine.Splines.TangentMode.AutoSmooth);
        ultimo.alvoAte = jogador.position + Vector3.up * seguirOJogador.lookHeightOffset;
    }

    // ------------------------------------------------------------------ a cada quadro

    void Update()
    {
        if (!Rodando) return;
        if (botaoOuvir != null) botaoOuvir.SetActive(Narracao.Voz.Disponivel && !string.IsNullOrEmpty(LegendaAtual));
        if (Teclado.Apertou(KeyCode.Escape)) Pular();
        if (acabou || NaTelaFinal || diretor == null || diretor.state != PlayState.Playing && diretor.time <= 0) return;

        float t = Tempo;
        AndarAsCameras(t);
        if (EhFinal) RoteiroDoFinal(t); else RoteiroDaAbertura(t);
        Ceu();
        if (t >= filme.Duracao - 0.01f) Acabar();
    }

    void AndarAsCameras(float t)
    {
        for (int i = 0; i < filme.planos.Length; i++)
        {
            var p = filme.planos[i];
            // começa a andar já durante a mistura de entrada e continua na de saída: a câmera nunca para
            float u = Mathf.InverseLerp(p.inicio, p.fim, t);
            float k = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.6f); // acelera e freia suave, sem parar
            if (p.dolly != null) p.dolly.CameraPosition = k;
            if (p.alvo != null) p.alvo.position = Vector3.Lerp(p.alvoDe, p.alvoAte, Mathf.SmoothStep(0f, 1f, u));
            if (t >= p.inicio + mistura * 0.5f && i > PlanoAtual && t < p.fim)
            {
                PlanoAtual = i;
                if (!string.IsNullOrEmpty(p.legenda) || i == filme.planos.Length - 1) Legenda(p.legenda);
            }
            var ruido = p.camera != null ? p.camera.GetComponent<CinemachineBasicMultiChannelPerlin>() : null;
            if (ruido != null) { ruido.AmplitudeGain = 0.35f + tremor * 2.6f; ruido.FrequencyGain = 0.6f + tremor * 2f; }
        }
        tremor = Mathf.MoveTowards(tremor, 0f, Time.deltaTime * 1.6f);
    }

    bool Uma(string nome, float t, float hora)
    {
        if (t < hora || feitos.Contains(nome)) return false;
        feitos.Add(nome);
        return true;
    }

    // ------------------------------------------------------------------ abertura

    void RoteiroDaAbertura(float t)
    {
        var P = abertura.planos;
        // 2: um ônibus sai de baixo da plataforma da Rodoviária
        if (Uma("onibus", t, horaDoOnibus) && trafego != null) trafego.PorNaRota(rotaDoOnibusDaRodoviaria, 0f, true);

        // 3: tempestade
        float t3 = P[2].inicio;
        tempestade = Mathf.Max(tempestade, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t3 + 0.4f, t3 + 3.5f, t)));
        if (Uma("chuva", t, t3 + 1.4f) && chuva != null) chuva.Play();
        if (Uma("correm", t, t3 + 2.2f))
            foreach (var c in pedestresDaAbertura)
                if (c != null && abrigoNaRodoviaria.Length > 0)
                {
                    var abrigo = abrigoNaRodoviaria[Mathf.Abs(c.GetInstanceIDCompat()) % abrigoNaRodoviaria.Length];
                    c.IrPara(new[] { abrigo }, 3.6f);
                }
        if (Uma("raio1", t, t3 + 3.9f)) StartCoroutine(Relampago());
        if (Uma("raio2", t, t3 + 5.9f)) StartCoroutine(Relampago());

        // 4: enchente. Os carros saem (a câmera está indo pra Catedral) e as coisas da rua viram cópias que boiam.
        float t4 = P[3].inicio;
        if (Uma("sem_carros", t, t4 + mistura * 0.5f) && trafego != null) trafego.Desligar();
        if (Uma("levados", t, t4 + 0.2f))
        {
            foreach (var g in trocadosPelasCopias) if (g != null) g.SetActive(false);
            foreach (var f in levadosPelaAgua) if (f != null) { f.gameObject.SetActive(true); f.Prender(); }
            if (chaoDaEnchente != null) chaoDaEnchente.SetActive(true);
        }
        if (agua != null && t >= t4)
        {
            float sobe = Mathf.InverseLerp(t4 + 0.4f, P[3].fim - 2.4f, t);
            float desce = Mathf.InverseLerp(P[4].inicio - 0.8f, P[4].inicio + 2.2f, t);
            agua.nivel = Mathf.Clamp01(sobe) * (1f - Mathf.SmoothStep(0f, 1f, desce));
        }
        if (Uma("raio3", t, t4 + 2.6f)) StartCoroutine(Relampago());
        if (Uma("raio4", t, t4 + 5.8f)) StartCoroutine(Relampago());

        // 5: a água baixa, a chuva para, a bagunça (a mesma do Hub) aparece embaixo da água
        float t5 = P[4].inicio;
        if (Uma("bagunca", t, t5 - 0.6f)) CidadeArrumada(false);
        if (Uma("parou", t, t5 + 0.2f) && chuva != null) chuva.Stop();
        if (t > t5) tempestade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t5, t5 + 3.2f, t));
        if (Uma("sem_copias", t, P[5].inicio) && chaoDaEnchente != null) chaoDaEnchente.SetActive(false);

        // 6: a família chega andando (só depois que a água baixou), para, olha a cidade; a mãe aponta
        float t6 = P[5].inicio;
        AndarAFamilia(t, t6 - 0.3f, t6 + 3f);
        if (maeAponta != null) maeAponta.peso = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t6 + 3.2f, t6 + 3.9f, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t6 + 5.6f, t6 + 6.3f, t)));

        // 7: a tenda se monta
        Montagem(t - P[6].inicio);
        if (Uma("voluntarios", t, P[6].inicio)) foreach (var v in voluntarios) if (v != null) { v.gameObject.SetActive(true); v.Recomecar(); }

        // vento nas árvores
        if (arvores.Count > 0)
        {
            float forca = tempestade * 6f;
            for (int i = 0; i < arvores.Count; i++)
            {
                var (a, r) = arvores[i];
                if (a == null) continue;
                float fase = i * 1.7f;
                a.localRotation = r * Quaternion.Euler(Mathf.Sin(t * 2.3f + fase) * forca + forca * 0.6f, 0f, Mathf.Sin(t * 1.7f + fase * 0.5f) * forca * 0.5f);
            }
        }
        if (chuva != null && chuva.isPlaying)
        {
            Transform c = cameraDoJogo.transform;
            chuva.transform.position = c.position + Vector3.up * 14f + Vector3.ProjectOnPlane(c.forward, Vector3.up).normalized * 9f;
        }
    }

    // A família não fica na praça durante a enchente (2026-12-04, pedido da usuária: ficava embaixo da água).
    // Ela fica escondida e chega andando de trás, alguns metros, depois que a água baixou.
    public float distanciaDaChegada = 4.5f;
    readonly List<(Transform t, Vector3 p, Animator a)> familia = new List<(Transform, Vector3, Animator)>();

    void EsconderAFamilia()
    {
        familia.Clear();
        foreach (var a in familiaDaAbertura)
        {
            if (a == null) continue;
            Transform t = a.transform;
            while (t.parent != null && t.parent.name != "Familia") t = t.parent;
            if (familia.Exists(f => f.t == t)) continue;
            familia.Add((t, t.position, a));
            t.gameObject.SetActive(false);
        }
    }

    void AndarAFamilia(float t, float chega, float para)
    {
        if (familia.Count == 0 || t < chega) return;
        float u = Mathf.Clamp01(Mathf.InverseLerp(chega, para, t));
        float k = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.5f);
        foreach (var (tr, p, a) in familia)
        {
            if (tr == null) continue;
            if (!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);
            Vector3 frente = Vector3.ProjectOnPlane(tr.forward, Vector3.up).normalized;
            tr.position = p - frente * distanciaDaChegada * (1f - k);
            if (a != null) a.SetFloat(Velocidade, u < 1f ? 0.5f : 0f);
        }
    }

    void DevolverAFamilia()
    {
        foreach (var (tr, p, a) in familia)
            if (tr != null) { tr.position = p; tr.gameObject.SetActive(true); if (a != null) a.SetFloat(Velocidade, 0f); }
        familia.Clear();
    }

    void Montagem(float m)
    {
        if (toldo == null) return;
        // a cobertura desce (com as colunas) e assenta com um balanço
        foreach (var (t, p, r, s) in guardados)
        {
            if (t == toldo)
            {
                float k = Mathf.Clamp01(m / 2.6f);
                float queda = 1f - k;
                float balanco = k >= 1f ? 0f : Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * 0.5f;
                t.gameObject.SetActive(m >= 0f);
                t.localPosition = p + Vector3.up * (22f * queda * queda + balanco);
                t.localScale = new Vector3(s.x, s.y * Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0f, 1f, k)), s.z);
                continue;
            }
            int iTenda = Array.IndexOf(tendas, t);
            if (iTenda >= 0)
            {
                float k = Mathf.Clamp01((m - 1.6f - iTenda * 0.45f) / 1.2f);
                t.gameObject.SetActive(k > 0f);
                t.localScale = new Vector3(s.x, s.y * Pulo(k), s.z);
                continue;
            }
            int iPortal = Array.IndexOf(portais, t);
            if (iPortal >= 0)
            {
                int grupo = iPortal < grupoDosPortais.Length ? grupoDosPortais[iPortal] : iPortal;
                float hora = 2.9f + grupo * 0.6f;
                float k = Mathf.Clamp01((m - hora) / 0.55f);
                t.gameObject.SetActive(k > 0f);
                t.localScale = s * Pulo(k);
                t.localPosition = p + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
                if (k > 0f && Uma("peca" + grupo, m, hora) && som != null && somDaPeca != null) som.PlayOneShot(somDaPeca, 0.7f);
            }
        }
    }

    // 0 -> 1 passando de 1 (pulinho de mola)
    static float Pulo(float k)
    {
        if (k <= 0f) return 0.0001f;
        if (k >= 1f) return 1f;
        return 1f + Mathf.Sin(k * Mathf.PI * 1.5f) * (1f - k) * 0.35f + (Mathf.SmoothStep(0f, 1f, k) - 1f) * 1f;
    }

    void GuardarETirarATenda()
    {
        guardados.Clear();
        var todos = new List<Transform>();
        if (toldo != null) todos.Add(toldo);
        todos.AddRange(tendas);
        todos.AddRange(portais);
        foreach (var t in todos)
            if (t != null)
            {
                guardados.Add((t, t.localPosition, t.localRotation, t.localScale));
                t.gameObject.SetActive(false);
            }
    }

    void DevolverATenda()
    {
        foreach (var (t, p, r, s) in guardados)
            if (t != null) { t.localPosition = p; t.localRotation = r; t.localScale = s; t.gameObject.SetActive(true); }
        guardados.Clear();
    }

    // ------------------------------------------------------------------ final

    void RoteiroDoFinal(float t)
    {
        var P = final.planos;
        float festa = P[P.Length - 1].inicio + 1.2f;
        if (Uma("festa", t, festa))
        {
            foreach (var a in comemoram)
                if (a != null && a.HasState(0, Animator.StringToHash("Victory"))) a.CrossFade("Victory", 0.15f);
            if (confete != null) confete.Play();
            if (som != null && somDaComemoracao != null) som.PlayOneShot(somDaComemoracao);
        }
        if (Uma("festa2", t, festa + 3.2f))
        {
            foreach (var a in comemoram)
                if (a != null && a.HasState(0, Animator.StringToHash("Jump"))) a.CrossFade("Jump", 0.15f);
            if (confete != null) confete.Play();
        }
        if (Uma("festa3", t, festa + 5.4f))
            foreach (var a in comemoram)
                if (a != null && a.HasState(0, Animator.StringToHash("Victory"))) a.CrossFade("Victory", 0.2f);
    }

    // ------------------------------------------------------------------ céu, relâmpago

    void CidadeArrumada(bool arrumada)
    {
        if (estado != null) estado.Aplicar(arrumada ? 4 : 0, true);
        foreach (var a in areas) if (a != null) a.Simular(arrumada ? 1f : 0f);
        CapturarCeu();
    }

    void CapturarCeu()
    {
        if (sol != null) { baseSol = sol.intensity; baseCorDoSol = sol.color; }
        baseCeuAmb = RenderSettings.ambientSkyColor; baseHorAmb = RenderSettings.ambientEquatorColor; baseChaoAmb = RenderSettings.ambientGroundColor;
        baseNeblina = RenderSettings.fogColor; baseNeblinaInicio = RenderSettings.fogStartDistance; baseNeblinaFim = RenderSettings.fogEndDistance;
        var ceu = RenderSettings.skybox;
        temCeu = ceu != null && ceu.HasProperty("_CorTopo") && estado != null && ceu != (estado.ambiente != null ? estado.ambiente.ceu : null);
        if (temCeu) { baseCeuTopo = ceu.GetColor("_CorTopo"); baseCeuHorizonte = ceu.GetColor("_CorHorizonte"); }
    }

    void Ceu()
    {
        float k = tempestade;
        float flash = raio;
        Color escuro = new Color(0.16f, 0.18f, 0.24f);
        if (sol != null)
        {
            sol.intensity = Mathf.Lerp(baseSol, baseSol * 0.22f, k) + flash * 1.6f;
            sol.color = Color.Lerp(baseCorDoSol, new Color(0.7f, 0.75f, 0.9f), k);
        }
        float a = Mathf.Lerp(1f, 0.42f, k) + flash * 0.8f;
        RenderSettings.ambientSkyColor = baseCeuAmb * a;
        RenderSettings.ambientEquatorColor = baseHorAmb * a;
        RenderSettings.ambientGroundColor = baseChaoAmb * a;
        RenderSettings.fogColor = Color.Lerp(baseNeblina, new Color(0.30f, 0.33f, 0.38f), k) + Color.white * flash * 0.25f;
        // nos planos de longe a neblina esconde o fim do mapa (só durante o filme)
        RenderSettings.fogStartDistance = Mathf.Lerp(baseNeblinaInicio, 18f, k);
        RenderSettings.fogEndDistance = Mathf.Min(Mathf.Lerp(baseNeblinaFim, 120f, k), 260f);
        if (temCeu)
        {
            RenderSettings.skybox.SetColor("_CorTopo", Color.Lerp(baseCeuTopo, escuro, k) + Color.white * flash * 0.3f);
            RenderSettings.skybox.SetColor("_CorHorizonte", Color.Lerp(baseCeuHorizonte, escuro * 1.4f, k) + Color.white * flash * 0.3f);
        }
        if (clarao != null) Alfa(clarao, flash * 0.7f);
    }

    IEnumerator Relampago()
    {
        if (som != null && somDoTrovao != null) som.PlayOneShot(somDoTrovao, 0.65f);
        tremor = 1f;
        for (float t = 0f; t < 0.07f; t += Time.deltaTime) { raio = t / 0.07f; yield return null; }
        for (float t = 0f; t < 0.45f; t += Time.deltaTime) { raio = 1f - t / 0.45f; yield return null; }
        raio = 0f;
    }

    // ------------------------------------------------------------------ botões e fim

    public void Ouvir()
    {
        if (!string.IsNullOrEmpty(LegendaAtual) && Narracao.Voz.Disponivel) Narracao.Voz.Falar(LegendaAtual);
    }

    public void Pular()
    {
        if (!Rodando || acabou || NaTelaFinal) return;
        Narracao.Voz.Parar();
        if (EhFinal) { StopAllCoroutines(); diretor.Stop(); StartCoroutine(MostrarTelaFinal()); }
        else StartCoroutine(PularAbertura());
    }

    IEnumerator PularAbertura()
    {
        acabou = true;
        yield return Fade(preto, preto != null ? preto.color.a : 0f, 1f, 0.3f);
        diretor.Stop();
        Fechar();
        yield return null;
        yield return Fade(preto, 1f, 0f, 0.4f);
        Alfa(preto, 0f);
    }

    void Acabar()
    {
        if (acabou) return;
        if (EhFinal) { StartCoroutine(MostrarTelaFinal()); return; }
        acabou = true;
        Fechar();
    }

    // Fim da abertura: o jogo começa onde a câmera parou, ou a história volta pro menu ("Ver abertura").
    void Fechar()
    {
        Narracao.Voz.Parar();
        Legenda("");
        bool continuaAqui = Historia.Terminou(false);
        if (!continuaAqui) return;
        Restaurar();
    }

    void Restaurar()
    {
        Rodando = false;
        if (chuva != null) chuva.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (agua != null) agua.nivel = 0f;
        foreach (var g in trocadosPelasCopias) if (g != null) g.SetActive(true);
        foreach (var (a, r) in arvores) if (a != null) a.localRotation = r;
        arvores.Clear();
        DevolverATenda();
        tempestade = 0f; raio = 0f;
        RenderSettings.fogStartDistance = neblinaOriginalInicio;
        RenderSettings.fogEndDistance = neblinaOriginalFim;
        foreach (var a in areas) if (a != null) a.PararDeSimular();
        if (estado != null) estado.Atualizar();
        TrafegoDaCidade.ligadoPelaCinematica = false;
        if (trafego != null) { trafego.Desligar(); trafego.AvaliarNoJogo(); }
        if (cerebro != null) Destroy(cerebro);
        cerebro = null;
        if (seguirOJogador != null) seguirOJogador.enabled = true;
        if (movimento != null) movimento.enabled = true;
        foreach (var b in desligarDuranteOFilme) if (b != null) b.enabled = true;
        if (interfaceDoHub != null) interfaceDoHub.SetActive(true);
        Alfa(clarao, 0f);
        abertura.grupo.SetActive(false);
        final.grupo.SetActive(false);
        if (Terminou != null) Terminou();
        gameObject.SetActive(false);
    }

    IEnumerator MostrarTelaFinal()
    {
        if (NaTelaFinal) yield break;
        NaTelaFinal = true;
        yield return Fade(preto, preto != null ? preto.color.a : 0f, 1f, 0.6f);
        Legenda("");
        if (painelDaLegenda != null) painelDaLegenda.SetActive(false);
        if (botaoPular != null) botaoPular.SetActive(false);
        telaFinal.SetActive(true);
        foreach (Transform filho in gradeDosVerbetes) if (filho.gameObject != modeloDoVerbete) Destroy(filho.gameObject);
        int abertos = 0;
        var banco = VerbeteDatabase.Instancia;
        foreach (Verbete v in banco.Todos)
        {
            GameObject item = Instantiate(modeloDoVerbete, gradeDosVerbetes);
            item.name = "Verbete_" + v.id;
            item.SetActive(true);
            bool tem = GameProgress.VerbeteDesbloqueado(v.id);
            if (tem) abertos++;
            Image figura = item.transform.Find("Figura").GetComponent<Image>();
            figura.sprite = v.ilustracao;
            figura.gameObject.SetActive(v.ilustracao != null);
            figura.color = tem ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.6f);
            item.transform.Find("Palavra").GetComponent<Text>().text = v.palavra;
        }
        if (textoDoTotal != null) textoDoTotal.text = string.Format(formatoDoTotal, abertos, banco.Quantidade);
        yield return Fade(preto, 1f, 0f, 0.5f);
    }

    // Botão "Voltar ao Hub" da tela final: recarrega o Hub (com a cidade como o perfil deixou).
    public void VoltarAoHub()
    {
        if (acabou) return;
        acabou = true;
        Narracao.Voz.Parar();
        TrafegoDaCidade.ligadoPelaCinematica = false;
        Historia.Terminou(true);
    }

    void OnDestroy()
    {
        TrafegoDaCidade.ligadoPelaCinematica = false;
    }

    // ------------------------------------------------------------------ ajudas

    void Legenda(string texto)
    {
        LegendaAtual = texto ?? "";
        if (textoDaLegenda != null) textoDaLegenda.text = LegendaAtual;
        if (painelDaLegenda != null) painelDaLegenda.SetActive(!string.IsNullOrEmpty(LegendaAtual));
    }

    static void Alfa(Image img, float a)
    {
        if (img == null) return;
        Color c = img.color;
        c.a = a;
        img.color = c;
        img.gameObject.SetActive(a > 0.001f);
    }

    static IEnumerator Fade(Image img, float de, float ate, float duracao)
    {
        if (img == null) yield break;
        for (float t = 0f; t < duracao; t += Time.deltaTime)
        {
            Alfa(img, Mathf.Lerp(de, ate, t / duracao));
            yield return null;
        }
        Alfa(img, ate);
    }
}

static class ExtensoesDaCinematica
{
    // GetInstanceID é obsoleto no Unity 6000.6; um número estável por objeto basta pra sortear o abrigo.
    public static int GetInstanceIDCompat(this Component c) { return c.name.GetHashCode() ^ c.transform.GetSiblingIndex(); }
}
