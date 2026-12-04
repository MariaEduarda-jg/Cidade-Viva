using System.Collections.Generic;
using UnityEngine;

// O cinto de um banco: a tira sai da coluna (âncora, na altura do ombro), passa pela fivela e vai até a
// âncora de baixo (no quadril, do lado da porta). Prender = levar a fivela até o fecho, do outro lado do
// quadril: a tira fica atravessada no peito e no colo de quem está sentado.
// O objeto fica no espaço do carro (+Z = frente). As tiras são cubos esticados entre os pontos.
public class CintoDoAssento : MonoBehaviour
{
    public Transform ancora;
    public Transform ancoraBaixa;
    public Transform fecho;
    public Transform fivela;
    [Tooltip("Quatro pedaços de tira: âncora-peito, peito-fivela, fivela-colo, colo-âncora de baixo.")]
    public Transform[] tiras = new Transform[4];
    [Tooltip("Onde a fivela fica pendurada, solta (espaço do cinto).")]
    public Vector3 repouso;
    public float larguraDaTira = 0.05f;

    public bool Preso { get; private set; }
    public bool Ocupado { get; private set; }

    // Pontos do corpo de quem está sentado (espaço do cinto): a tira passa na frente deles.
    private Vector3 peito;
    private Vector3 colo;

    public Vector3 PeitoNoMundo { get { return transform.TransformPoint(Ocupado ? peito : (ancora.localPosition + repouso) / 2f); } }

    public void Ocupar(Vector3 peitoLocal, Vector3 coloLocal)
    {
        Ocupado = true;
        peito = peitoLocal;
        colo = coloLocal;
        frente = null;
        Esticar();
    }

    // Com o corpo de quem senta: mede a frente do corpo (o z mais à frente de cada pedacinho do peito e do
    // colo, no espaço do cinto), pra a tira passar sempre por cima da roupa.
    public void Ocupar(Vector3 peitoLocal, Vector3 coloLocal, GameObject corpo)
    {
        Ocupar(peitoLocal, coloLocal);
        if (corpo == null) return;
        frente = new Dictionary<long, float>();
        var malha = new Mesh();
        foreach (Renderer r in corpo.GetComponentsInChildren<Renderer>())
        {
            Vector3[] vs;
            if (r is SkinnedMeshRenderer sk)
            {
                sk.BakeMesh(malha, true);
                vs = malha.vertices;
                for (int i = 0; i < vs.Length; i++) vs[i] = r.transform.position + r.transform.rotation * vs[i];
            }
            else
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                vs = mf.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i++) vs[i] = r.transform.TransformPoint(vs[i]);
            }
            foreach (Vector3 w in vs)
            {
                Vector3 p = transform.InverseTransformPoint(w);
                long k = Chave(p.x, p.y);
                if (!frente.TryGetValue(k, out float z) || p.z > z) frente[k] = p.z;
            }
        }
        Destroy(malha);
        Esticar();
    }

    public void Desocupar()
    {
        Ocupado = false;
        frente = null;
        Soltar();
    }

    private const float Celula = 0.03f;
    private Dictionary<long, float> frente;
    private readonly List<Transform> extras = new List<Transform>();

    private static long Chave(float x, float y)
    {
        long i = Mathf.FloorToInt(x / Celula), j = Mathf.FloorToInt(y / Celula);
        return (i + 100000) * 1000000 + (j + 100000);
    }

    // A frente do corpo perto do ponto (x, y): o maior z das células vizinhas (ou -infinito se não há corpo ali).
    private float FrenteDoCorpo(float x, float y)
    {
        float m = float.NegativeInfinity;
        int i0 = Mathf.FloorToInt(x / Celula), j0 = Mathf.FloorToInt(y / Celula);
        for (int i = i0 - 1; i <= i0 + 1; i++)
            for (int j = j0 - 1; j <= j0 + 1; j++)
                if (frente.TryGetValue((i + 100000L) * 1000000 + (j + 100000L), out float z) && z > m) m = z;
        return m;
    }

    public void Soltar()
    {
        Preso = false;
        fivela.localPosition = repouso;
        fivela.localRotation = Quaternion.identity;
        Esticar();
    }

    public void Prender()
    {
        Preso = true;
        fivela.position = fecho.position;
        Esticar();
    }

    // Leva a fivela pra um ponto do mundo (o dedo arrastando).
    public void Levar(Vector3 mundo)
    {
        fivela.position = mundo;
        Esticar();
    }

    public float DistanciaAoFecho { get { return Vector3.Distance(fivela.position, fecho.position); } }

    public void Esticar()
    {
        if (Ocupado && frente != null && frente.Count > 0)
        {
            EsticarPorCimaDoCorpo();
            return;
        }
        foreach (Transform t in extras) if (t != null) t.gameObject.SetActive(false);
        Vector3 a = ancora.localPosition;
        Vector3 f = fivela.localPosition;
        Vector3 b = ancoraBaixa.localPosition;
        Vector3 m = Vector3.Lerp(a, f, 0.5f);
        Vector3 n = Vector3.Lerp(f, b, 0.5f);
        if (Ocupado)
        {
            // Onde a tira cruza o corpo, ela passa pela frente (não atravessa a pessoa).
            float pesoPeito = Mathf.Clamp01(1f - Mathf.Abs(m.x - peito.x) / 0.32f) * Mathf.Clamp01(1f - Mathf.Abs(m.y - peito.y) / 0.45f);
            m.z = Mathf.Max(m.z, Mathf.Lerp(m.z, peito.z, pesoPeito * 1.4f));
            float pesoColo = Mathf.Clamp01(1f - Mathf.Abs(n.x - colo.x) / 0.32f) * Mathf.Clamp01(1f - Mathf.Abs(n.y - colo.y) / 0.25f);
            n.z = Mathf.Max(n.z, Mathf.Lerp(n.z, colo.z, pesoColo * 1.4f));
        }
        Pedaco(0, a, m);
        Pedaco(1, m, f);
        Pedaco(2, f, n);
        Pedaco(3, n, b);
    }

    // A tira vira uma linha de pedacinhos (âncora, fivela, âncora de baixo), cada ponto empurrado pra frente
    // do corpo onde passa por ele (com uma folguinha), e alisada pra não fazer dente.
    private void EsticarPorCimaDoCorpo()
    {
        const int N = 9, Folga = 0;
        Vector3 a = ancora.localPosition, f = fivela.localPosition, b = ancoraBaixa.localPosition;
        var pts = new List<Vector3>();
        for (int k = 0; k <= N; k++) pts.Add(Vector3.Lerp(a, f, k / (float)N));
        for (int k = 1; k <= N; k++) pts.Add(Vector3.Lerp(f, b, k / (float)N));
        var z = new float[pts.Count];
        for (int k = 0; k < pts.Count; k++)
        {
            float fr = FrenteDoCorpo(pts[k].x, pts[k].y);
            z[k] = float.IsNegativeInfinity(fr) ? pts[k].z : Mathf.Max(pts[k].z, fr + 0.03f);
        }
        // Alisa: cada ponto do meio fica pelo menos na média dos vizinhos (a tira não afunda entre dois altos).
        for (int it = 0; it < 3; it++)
            for (int k = 1; k < pts.Count - 1; k++)
                if (k != N) z[k] = Mathf.Max(z[k], (z[k - 1] + z[k + 1]) * 0.5f - 0.005f);
        for (int k = 0; k < pts.Count; k++) pts[k] = new Vector3(pts[k].x, pts[k].y, z[k]);
        pts[0] = a; pts[N] = f; pts[pts.Count - 1] = b;
        int pedacos = pts.Count - 1 + Folga;
        while (tiras.Length + extras.Count < pedacos)
        {
            Transform t = Instantiate(tiras[0].gameObject, tiras[0].parent).transform;
            t.name = "Tira_Extra";
            extras.Add(t);
        }
        for (int k = 0; k < tiras.Length + extras.Count; k++)
        {
            Transform t = k < tiras.Length ? tiras[k] : extras[k - tiras.Length];
            bool usa = k < pts.Count - 1;
            t.gameObject.SetActive(usa);
            if (usa) Coloca(t, pts[k], pts[k + 1]);
        }
    }

    private void Pedaco(int i, Vector3 de, Vector3 ate)
    {
        tiras[i].gameObject.SetActive(true);
        Coloca(tiras[i], de, ate);
    }

    private void Coloca(Transform t, Vector3 de, Vector3 ate)
    {
        Vector3 d = ate - de;
        float tamanho = d.magnitude;
        t.localPosition = (de + ate) / 2f;
        t.localRotation = tamanho > 0.0001f ? Quaternion.LookRotation(d, Vector3.forward + Vector3.up * 0.01f) : Quaternion.identity;
        t.localScale = new Vector3(larguraDaTira, 0.008f, tamanho + 0.012f);
    }
}
