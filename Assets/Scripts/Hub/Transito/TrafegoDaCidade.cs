using System;
using System.Collections.Generic;
using UnityEngine;

// Uma rota de carro: pontos a cada 0,5 m, já com as curvas (gerada pelo CinematicaConstrutor).
[Serializable]
public class RotaDoTrafego
{
    public string nome;
    public Vector3[] pontos = new Vector3[0];
    [Tooltip("Velocidade de cruzeiro, em m/s.")]
    public float velocidade = 11f;
    [Tooltip("Espaço entre os carros que entram na rota, em metros (mínimo e máximo).")]
    public Vector2 espaco = new Vector2(28f, 50f);
    [Range(0f, 1f)] public float chanceDeOnibus = 0.12f;
    [Tooltip("Desligado: só entra carro quando a cinemática pede (PorNaRota).")]
    public bool automatica = true;
    [Tooltip("Troca de faixa (ex.: desviar de carro parado): antes do pontoDeCeder o carro só segue se não houver carro de outra rota na zonaDeCeder (x, z).")]
    public bool cede;
    public Vector3 pontoDeCeder;
    public Rect zonaDeCeder;
    [NonSerialized] public float sDeCeder = -1f;
    [NonSerialized] public float[] distancias;
    [NonSerialized] public float[] limiteDaCurva;
    [NonSerialized] public List<ParadaDaRota> paradas = new List<ParadaDaRota>();
    [NonSerialized] public bool fechada;
    [NonSerialized] public float proximaEntrada;
    public float Comprimento { get { return distancias != null && distancias.Length > 0 ? distancias[distancias.Length - 1] : 0f; } }
}

public struct ParadaDaRota
{
    public float s;          // onde o carro para (a frente do carro)
    public float fim;        // depois daqui já passou do cruzamento
    public int cruzamento;
    public bool norteSul;    // qual semáforo vale pra quem chega por aqui
}

// Um cruzamento com semáforo. Duas fases: leste-oeste e norte-sul, cada uma com verde, amarelo e um tempinho
// de vermelho pros dois lados (o cruzamento esvazia antes do outro lado abrir).
[Serializable]
public class CruzamentoDoTrafego
{
    public string nome;
    public Rect area;                       // x, z
    [Tooltip("Quanto antes da área o carro que vem do norte ou do sul para (faixa de pedestre antes do cruzamento).")]
    public float recuoNorteSul;
    public float recuoLesteOeste;
    public float verdeLesteOeste = 16f;
    public float verdeNorteSul = 11f;
    public float amarelo = 3f;
    public float todosVermelhos = 1.5f;
    public float atraso;
    public Renderer[] vermelhasLO = new Renderer[0], amarelasLO = new Renderer[0], verdesLO = new Renderer[0];
    public Renderer[] vermelhasNS = new Renderer[0], amarelasNS = new Renderer[0], verdesNS = new Renderer[0];
    [Tooltip("Semáforos de pedestre das faixas que atravessam as pistas norte-sul (abrem com o verde leste-oeste).")]
    public Renderer[] pedestrePare = new Renderer[0], pedestreSiga = new Renderer[0];

    public float Ciclo { get { return verdeLesteOeste + verdeNorteSul + 2f * (amarelo + todosVermelhos); } }

    public CorDoSinal Cor(bool norteSul, float tempo)
    {
        float t = Mathf.Repeat(tempo + atraso, Ciclo);
        float inicio = norteSul ? verdeLesteOeste + amarelo + todosVermelhos : 0f;
        float verde = norteSul ? verdeNorteSul : verdeLesteOeste;
        float d = t - inicio;
        if (d >= 0f && d < verde) return CorDoSinal.Verde;
        if (d >= verde && d < verde + amarelo) return CorDoSinal.Amarelo;
        return CorDoSinal.Vermelho;
    }

    // Pedestre atravessa as pistas norte-sul enquanto os carros delas estão no vermelho (menos o fim do verde leste-oeste).
    public bool PedestrePode(float tempo)
    {
        float t = Mathf.Repeat(tempo + atraso, Ciclo);
        return t < verdeLesteOeste - 2f;
    }
}

// Trânsito do Hub (2026-12-03, pedido da usuária: "carros andando, corretamente nas regras do trânsito, bem fluido
// e natural"). Cada carro segue a sua rota pela mão direita e decide a aceleração pelo "modelo do motorista
// inteligente" (IDM): acelera devagar até a velocidade da via, mantém distância de quem vai na frente, freia
// com antecedência no vermelho, para no amarelo só se ainda dá pra parar com conforto, diminui nas curvas e
// para pra pedestre (e pra criança) na frente. Os carros não têm física: andam pela rota.
// No jogo, só roda quando os semáforos da cidade estão de pé (Central de Sinais com 75% ou mais) e fecha a
// rota que tiver bagunça em cima. Na abertura e no final, a cinemática liga e desliga.
public class TrafegoDaCidade : MonoBehaviour
{
    public RotaDoTrafego[] rotas = new RotaDoTrafego[0];
    public CruzamentoDoTrafego[] cruzamentos = new CruzamentoDoTrafego[0];
    public GameObject[] carros = new GameObject[0];
    public GameObject[] onibus = new GameObject[0];
    public Material luzVermelha, luzAmarela, luzVerde, luzApagada;

    [Header("Quando roda no jogo")]
    [Tooltip("Central de Sinais: com os semáforos de pé (faixa 3 ou mais) o trânsito volta.")]
    public ChaosController semaforosDaCidade;
    public int faixaQueLiga = 3;
    [Tooltip("Bagunça que fecha a rota quando está ligada (cidade bagunçada e caos das áreas).")]
    public GameObject[] baguncas = new GameObject[0];
    public Transform jogador;
    public int maximoDeCarros = 46;

    [Header("Motorista (IDM)")]
    public float aceleracao = 1.6f;
    public float frenagemConfortavel = 2.6f;
    public float frenagemMaxima = 8f;
    public float tempoDeSeguranca = 1.3f;
    public float distanciaMinima = 2.4f;
    public float aceleracaoLateral = 2.2f;

    public static bool ligadoPelaCinematica;
    // Pedestres que os carros respeitam (figurantes da cinemática); o jogador entra sempre.
    public static readonly List<Transform> pedestres = new List<Transform>();

    public bool Ligado { get; private set; }
    public int Quantidade { get { return frota.Count; } }
    public float Relogio { get; private set; }

    class Carro
    {
        public Transform t;
        public RotaDoTrafego rota;
        public float s, v, meio, vMax;
        public Vector3 posicao, frente;
        public int proximaParada;
        public bool vaiParar;
    }

    readonly List<Carro> frota = new List<Carro>();
    readonly Dictionary<GameObject, Stack<GameObject>> guardados = new Dictionary<GameObject, Stack<GameObject>>();
    readonly Dictionary<Transform, GameObject> modeloDe = new Dictionary<Transform, GameObject>();
    System.Random sorteio = new System.Random(3);
    bool preparado;

    void Start()
    {
        Preparar();
        if (!ligadoPelaCinematica) AvaliarNoJogo();
        if (semaforosDaCidade != null) semaforosDaCidade.Mudou += AvaliarNoJogo;
    }

    void OnDestroy()
    {
        if (semaforosDaCidade != null) semaforosDaCidade.Mudou -= AvaliarNoJogo;
    }

    // Campanha: até a missão que liga o trânsito, os carros não circulam (Campanha.TransitoParado).
    public static bool bloqueadoPelaCampanha;

    public void AvaliarNoJogo()
    {
        if (ligadoPelaCinematica) return;
        bool pode = (semaforosDaCidade == null || semaforosDaCidade.Faixa >= faixaQueLiga) && !bloqueadoPelaCampanha;
        if (pode && !Ligado) Ligar();
        else if (!pode && Ligado) Desligar();
    }

    void Preparar()
    {
        if (preparado) return;
        preparado = true;
        foreach (var r in rotas)
        {
            int n = r.pontos.Length;
            r.distancias = new float[n];
            for (int i = 1; i < n; i++) r.distancias[i] = r.distancias[i - 1] + Vector3.Distance(r.pontos[i - 1], r.pontos[i]);
            // Velocidade máxima na curva: v = raiz(a * raio), raio medido pela virada a cada 3 m.
            r.limiteDaCurva = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 6), b = Mathf.Min(n - 1, i + 6);
                Vector3 d1 = r.pontos[i] - r.pontos[a], d2 = r.pontos[b] - r.pontos[i];
                float ang = d1.sqrMagnitude > 0.01f && d2.sqrMagnitude > 0.01f ? Vector3.Angle(d1, d2) * Mathf.Deg2Rad : 0f;
                float arco = (d1.magnitude + d2.magnitude) * 0.5f;
                float raio = ang > 0.01f ? arco / ang : 9999f;
                r.limiteDaCurva[i] = Mathf.Min(r.velocidade, Mathf.Sqrt(aceleracaoLateral * raio));
            }
            r.paradas.Clear();
            for (int c = 0; c < cruzamentos.Length; c++)
            {
                var cz = cruzamentos[c];
                for (int i = 1; i < n; i++)
                {
                    bool antes = Dentro(cz.area, r.pontos[i - 1]), agora = Dentro(cz.area, r.pontos[i]);
                    if (antes || !agora) continue;
                    Vector3 dir = r.pontos[i] - r.pontos[i - 1];
                    bool ns = Mathf.Abs(dir.z) > Mathf.Abs(dir.x);
                    float recuo = ns ? cz.recuoNorteSul : cz.recuoLesteOeste;
                    int saida = i;
                    while (saida < n - 1 && Dentro(cz.area, r.pontos[saida])) saida++;
                    r.paradas.Add(new ParadaDaRota { s = r.distancias[i] - recuo - 1f, fim = r.distancias[i], cruzamento = c, norteSul = ns });
                    i = saida;
                }
            }
            r.paradas.Sort((x, y) => x.s.CompareTo(y.s));
            r.sDeCeder = -1f;
            if (r.cede)
            {
                float melhor = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    float d = (r.pontos[i] - r.pontoDeCeder).sqrMagnitude;
                    if (d < melhor) { melhor = d; r.sDeCeder = r.distancias[i]; }
                }
            }
        }
    }

    static bool Dentro(Rect r, Vector3 p) { return p.x > r.xMin && p.x < r.xMax && p.z > r.yMin && p.z < r.yMax; }

    // ------------------------------------------------------------------ ligar e desligar

    public void Ligar()
    {
        Preparar();
        Desligar();
        Ligado = true;
        FecharRotasComBagunca();
        // Já começa com a rua cheia, como se o trânsito já estivesse andando.
        foreach (var r in rotas)
        {
            if (r.fechada || !r.automatica || r.pontos.Length < 2) continue;
            float s = 6f + (float)sorteio.NextDouble() * r.espaco.x;
            while (s < r.Comprimento - 15f && frota.Count < maximoDeCarros)
            {
                if (!DentroDeCruzamento(r, s)) Criar(r, s, r.velocidade * 0.85f);
                s += Mathf.Lerp(r.espaco.x, r.espaco.y, (float)sorteio.NextDouble());
            }
            r.proximaEntrada = Relogio + (float)sorteio.NextDouble() * 4f;
        }
        AcenderSemaforos();
    }

    public void Desligar()
    {
        foreach (var c in frota) Guardar(c.t);
        frota.Clear();
        Ligado = false;
    }

    void FecharRotasComBagunca()
    {
        var caixas = new List<Bounds>();
        if (!ligadoPelaCinematica)
            foreach (var g in baguncas)
                if (g != null && g.activeInHierarchy)
                    foreach (var rr in g.GetComponentsInChildren<Renderer>(false))
                        if (rr.bounds.size.y > 0.08f || rr.bounds.size.x * rr.bounds.size.z > 1f) caixas.Add(rr.bounds);
        foreach (var r in rotas)
        {
            r.fechada = false;
            for (int i = 0; i < r.pontos.Length && !r.fechada; i += 6)
            {
                Vector3 p = r.pontos[i];
                foreach (var b in caixas)
                {
                    Vector3 q = b.ClosestPoint(new Vector3(p.x, b.center.y, p.z));
                    if ((new Vector2(q.x - p.x, q.z - p.z)).sqrMagnitude < 2.2f * 2.2f) { r.fechada = true; break; }
                }
            }
        }
    }

    bool DentroDeCruzamento(RotaDoTrafego r, float s)
    {
        foreach (var p in r.paradas) if (s > p.s - 4f && s < p.fim + 4f) return true;
        return false;
    }

    // ------------------------------------------------------------------ carros

    Carro Criar(RotaDoTrafego r, float s, float v)
    {
        bool bus = onibus.Length > 0 && sorteio.NextDouble() < r.chanceDeOnibus;
        var lista = bus ? onibus : carros;
        if (lista.Length == 0) return null;
        var modelo = lista[sorteio.Next(lista.Length)];
        var t = Pegar(modelo);
        var c = new Carro { t = t, rota = r, s = s, v = v };
        var rs = t.GetComponentsInChildren<Renderer>();
        float comprimento = 4f;
        if (rs.Length > 0)
        {
            t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
            comprimento = b.size.z;
        }
        c.meio = comprimento * 0.5f;
        c.vMax = r.velocidade * (0.9f + (float)sorteio.NextDouble() * 0.15f) * (bus ? 0.85f : 1f);
        c.proximaParada = 0;
        while (c.proximaParada < r.paradas.Count && r.paradas[c.proximaParada].fim < s) c.proximaParada++;
        Posicionar(c, true);
        frota.Add(c);
        return c;
    }

    Transform Pegar(GameObject modelo)
    {
        if (!guardados.TryGetValue(modelo, out var pilha)) guardados[modelo] = pilha = new Stack<GameObject>();
        GameObject go = pilha.Count > 0 ? pilha.Pop() : null;
        if (go == null)
        {
            go = Instantiate(modelo, transform);
            go.name = modelo.name + "_Andando";
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // Corpo pra criança não atravessar o carro (sem gravidade: quem move é a rota). Na camada "Ignore Raycast",
            // pra câmera do Hub e os toques não esbarrarem nele.
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                var caixa = go.AddComponent<BoxCollider>();
                caixa.center = b.center; caixa.size = b.size;
                var corpo = go.AddComponent<Rigidbody>();
                corpo.isKinematic = true; corpo.useGravity = false;
                corpo.interpolation = RigidbodyInterpolation.None;
            }
            foreach (var x in go.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = 2;
            modeloDe[go.transform] = modelo;
        }
        go.SetActive(true);
        return go.transform;
    }

    void Guardar(Transform t)
    {
        if (t == null) return;
        t.gameObject.SetActive(false);
        if (modeloDe.TryGetValue(t, out var m)) guardados[m].Push(t.gameObject);
    }

    // Ponto da rota na distância s (com interpolação).
    static Vector3 Ponto(RotaDoTrafego r, float s)
    {
        var d = r.distancias;
        int n = d.Length;
        if (s <= 0f) return r.pontos[0] + (r.pontos[1] - r.pontos[0]).normalized * s;
        if (s >= d[n - 1]) return r.pontos[n - 1] + (r.pontos[n - 1] - r.pontos[n - 2]).normalized * (s - d[n - 1]);
        int i = Mathf.Clamp(Mathf.FloorToInt(s / 0.5f), 0, n - 2);
        while (i > 0 && d[i] > s) i--;
        while (i < n - 2 && d[i + 1] < s) i++;
        float k = (s - d[i]) / Mathf.Max(0.0001f, d[i + 1] - d[i]);
        return Vector3.Lerp(r.pontos[i], r.pontos[i + 1], k);
    }

    static float LimiteDaCurva(RotaDoTrafego r, float s)
    {
        int i = Mathf.Clamp(Mathf.RoundToInt(s / 0.5f), 0, r.limiteDaCurva.Length - 1);
        return r.limiteDaCurva[i];
    }

    void Posicionar(Carro c, bool deUmaVez)
    {
        Vector3 p = Ponto(c.rota, c.s);
        Vector3 f = Ponto(c.rota, c.s + 1.6f) - Ponto(c.rota, c.s - 1.6f);
        f.y = 0f;
        if (f.sqrMagnitude < 0.0001f) f = c.frente;
        f.Normalize();
        c.posicao = p;
        c.frente = f;
        Quaternion alvo = Quaternion.LookRotation(f, Vector3.up);
        c.t.position = new Vector3(p.x, 0.02f, p.z);
        c.t.rotation = deUmaVez ? alvo : Quaternion.Slerp(c.t.rotation, alvo, Mathf.Min(1f, 12f * Time.deltaTime));
    }

    // ------------------------------------------------------------------ a cada quadro

    void Update()
    {
        Relogio += Time.deltaTime;
        if (!Ligado) return;
        AcenderSemaforos();
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        // Pedestres e a criança, uma vez por quadro.
        tmpPedestres.Clear();
        if (jogador != null && jogador.gameObject.activeInHierarchy) tmpPedestres.Add(jogador.position);
        foreach (var p in pedestres) if (p != null && p.gameObject.activeInHierarchy) tmpPedestres.Add(p.position);

        foreach (var c in frota) c.v = Mathf.Max(0f, c.v + Aceleracao(c) * dt);
        for (int i = frota.Count - 1; i >= 0; i--)
        {
            var c = frota[i];
            c.s += c.v * dt;
            while (c.proximaParada < c.rota.paradas.Count && c.s > c.rota.paradas[c.proximaParada].fim) { c.proximaParada++; c.vaiParar = false; }
            if (c.s - c.meio > c.rota.Comprimento) { Guardar(c.t); frota.RemoveAt(i); continue; }
            Posicionar(c, false);
        }
        Entradas();
    }

    readonly List<Vector3> tmpPedestres = new List<Vector3>();

    float Aceleracao(Carro c)
    {
        // Velocidade desejada: a da via, menor perto e dentro das curvas (olha 40 m pra frente).
        float v0 = c.vMax;
        for (float d = 0f; d <= 40f; d += 2f)
        {
            float lim = LimiteDaCurva(c.rota, c.s + d);
            v0 = Mathf.Min(v0, Mathf.Sqrt(lim * lim + 2f * frenagemConfortavel * d));
        }
        v0 = Mathf.Max(v0, 0.5f);
        float livre = aceleracao * (1f - Mathf.Pow(c.v / v0, 4f));

        float menor = float.MaxValue, dvMenor = 0f;
        // 1. quem vai na frente (inclusive quem entra de outra rota)
        Vector3 lado = new Vector3(c.frente.z, 0f, -c.frente.x);
        foreach (var o in frota)
        {
            if (o == c) continue;
            Vector3 d = o.posicao - c.posicao;
            float frente = Vector3.Dot(d, c.frente);
            if (frente <= 0f || frente > 60f) continue;
            if (Mathf.Abs(Vector3.Dot(d, lado)) > 2.3f) continue; // pega também quem está trocando de faixa (as faixas ficam a 4 m)
            float alinhado = Vector3.Dot(o.frente, c.frente);
            if (alinhado < -0.3f) continue; // vem na contramão (outra pista)
            float gap = frente - c.meio - o.meio;
            if (gap < menor) { menor = gap; dvMenor = c.v - o.v * Mathf.Max(0f, alinhado); }
        }
        // 2. pedestre ou criança na frente (para antes)
        foreach (var p in tmpPedestres)
        {
            Vector3 d = p - c.posicao; d.y = 0f;
            float frente = Vector3.Dot(d, c.frente);
            if (frente <= 0f || frente > 30f) continue;
            if (Mathf.Abs(Vector3.Dot(d, lado)) > 2.3f) continue;
            float gap = frente - c.meio - 1.6f;
            if (gap < menor) { menor = gap; dvMenor = c.v; }
        }
        // 3. troca de faixa: espera a outra faixa ficar livre (como quem desvia de um carro parado)
        if (c.rota.cede && c.rota.sDeCeder >= 0f)
        {
            float ate = c.rota.sDeCeder - c.s - c.meio;
            if (ate > -0.5f && ate < 40f)
            {
                bool ocupada = false;
                foreach (var o in frota)
                    if (o != c && o.rota != c.rota && Dentro(c.rota.zonaDeCeder, o.posicao)) { ocupada = true; break; }
                if (ocupada)
                {
                    float gap = Mathf.Max(0.05f, ate);
                    if (gap < menor) { menor = gap; dvMenor = c.v; }
                }
            }
        }
        // 4. semáforo
        if (c.proximaParada < c.rota.paradas.Count)
        {
            var pr = c.rota.paradas[c.proximaParada];
            float ate = pr.s - c.s - c.meio;
            if (ate > -c.meio && ate < 90f)
            {
                var cor = cruzamentos[pr.cruzamento].Cor(pr.norteSul, Relogio);
                if (cor == CorDoSinal.Verde) c.vaiParar = false;
                else if (cor == CorDoSinal.Vermelho) c.vaiParar = ate > -0.5f;
                else if (!c.vaiParar)
                    // amarelo: para só se dá pra parar sem frear forte; senão, segue (já está quase no cruzamento)
                    c.vaiParar = ate > c.v * c.v / (2f * frenagemConfortavel * 1.3f);
                if (c.vaiParar)
                {
                    float gap = Mathf.Max(0.05f, ate);
                    if (gap < menor) { menor = gap; dvMenor = c.v; }
                }
            }
        }

        if (menor == float.MaxValue) return livre;
        menor = Mathf.Max(menor, 0.05f);
        float desejado = distanciaMinima + c.v * tempoDeSeguranca + c.v * dvMenor / (2f * Mathf.Sqrt(aceleracao * frenagemConfortavel));
        desejado = Mathf.Max(distanciaMinima, desejado);
        float a = aceleracao * (1f - Mathf.Pow(c.v / v0, 4f) - (desejado / menor) * (desejado / menor));
        if (menor < 0.6f && c.v > 0f) return -c.v / Mathf.Max(Time.deltaTime, 0.001f); // encostou: para já
        return Mathf.Max(a, -frenagemMaxima);
    }

    // Carros novos entram no começo das rotas, longe da vista (o começo das rotas fica longe ou fora do quadro).
    void Entradas()
    {
        var cam = Camera.main;
        foreach (var r in rotas)
        {
            if (r.fechada || !r.automatica || Relogio < r.proximaEntrada || frota.Count >= maximoDeCarros) continue;
            Vector3 inicio = r.pontos[0];
            bool livre = true;
            foreach (var c in frota) if ((c.posicao - inicio).sqrMagnitude < 16f * 16f) { livre = false; break; }
            if (livre && cam != null && Visivel(cam, inicio)) livre = false;
            if (!livre) { r.proximaEntrada = Relogio + 1f; continue; }
            // entra mais devagar se logo à frente tem um semáforo (dá pra parar se estiver vermelho)
            float vEntrada = r.velocidade * 0.8f;
            if (r.paradas.Count > 0) vEntrada = Mathf.Min(vEntrada, Mathf.Sqrt(2f * frenagemConfortavel * Mathf.Max(0.5f, r.paradas[0].s - 3f)));
            Criar(r, 0f, vEntrada);
            r.proximaEntrada = Relogio + Mathf.Lerp(r.espaco.x, r.espaco.y, (float)sorteio.NextDouble()) / Mathf.Max(1f, r.velocidade * 0.85f);
        }
    }

    static bool Visivel(Camera cam, Vector3 p)
    {
        Vector3 v = cam.WorldToViewportPoint(p + Vector3.up);
        return v.z > 0f && v.z < 160f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f;
    }

    // ------------------------------------------------------------------ semáforos da cidade

    void AcenderSemaforos()
    {
        foreach (var cz in cruzamentos)
        {
            Acender(cz, cz.Cor(false, Relogio), cz.vermelhasLO, cz.amarelasLO, cz.verdesLO);
            Acender(cz, cz.Cor(true, Relogio), cz.vermelhasNS, cz.amarelasNS, cz.verdesNS);
            bool siga = cz.PedestrePode(Relogio);
            foreach (var r in cz.pedestreSiga) if (r != null) r.enabled = siga;
            foreach (var r in cz.pedestrePare) if (r != null) r.enabled = !siga;
        }
    }

    void Acender(CruzamentoDoTrafego cz, CorDoSinal cor, Renderer[] vermelhas, Renderer[] amarelas, Renderer[] verdes)
    {
        Trocar(vermelhas, cor == CorDoSinal.Vermelho ? luzVermelha : luzApagada);
        Trocar(amarelas, cor == CorDoSinal.Amarelo ? luzAmarela : luzApagada);
        Trocar(verdes, cor == CorDoSinal.Verde ? luzVerde : luzApagada);
    }

    static void Trocar(Renderer[] rs, Material m)
    {
        if (m == null) return;
        foreach (var r in rs) if (r != null && r.sharedMaterial != m) r.sharedMaterial = m;
    }

    // Pros figurantes: pode atravessar a faixa das pistas norte-sul do cruzamento que contém (ou fica perto de) p?
    public bool PedestrePodeAtravessar(Vector3 p)
    {
        foreach (var cz in cruzamentos)
        {
            var r = cz.area;
            if (p.x > r.xMin - 3f && p.x < r.xMax + 3f && p.z > r.yMin - 8f && p.z < r.yMax + 8f) return cz.PedestrePode(Relogio);
        }
        return true;
    }

    // Pra cinemática: faz um ônibus (ou carro) entrar numa rota agora, em s metros.
    public void PorNaRota(string nomeDaRota, float s, bool comOnibus)
    {
        foreach (var r in rotas)
        {
            if (r.nome != nomeDaRota) continue;
            float chance = r.chanceDeOnibus;
            r.chanceDeOnibus = comOnibus ? 1f : 0f;
            // tira quem estiver em cima
            for (int i = frota.Count - 1; i >= 0; i--)
                if ((frota[i].posicao - Ponto(r, s)).sqrMagnitude < 14f * 14f) { Guardar(frota[i].t); frota.RemoveAt(i); }
            Criar(r, s, 0f);
            r.chanceDeOnibus = chance;
            return;
        }
    }

    // Pra teste: posições e velocidades.
    public string Resumo()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var c in frota) sb.AppendLine($"{c.rota.nome} s={c.s:F1} v={c.v:F1} pos={c.posicao}");
        return sb.ToString();
    }

    public IEnumerable<(Vector3 posicao, Vector3 frente, float velocidade, float meio, string rota)> Carros()
    {
        foreach (var c in frota) yield return (c.posicao, c.frente, c.v, c.meio, c.rota.nome);
    }
}
