using UnityEngine;

// A água da enchente da abertura: um disco de água que sobe (desde 2026-12-04 já começa do tamanho todo: é água da chuva),
// com ondas mexendo os vértices (leve: 24 anéis x 48 raios, calculado na CPU). A borda afunda no chão,
// pra não aparecer o contorno do disco.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class AguaDaEnchente : MonoBehaviour
{
    [Range(0f, 1f)] public float nivel;          // 0 = seca, 1 = cheia
    public float raioMinimo = 8f;
    public float raioMaximo = 105f;
    public float alturaMaxima = 1.25f;
    public float alturaDasOndas = 0.12f;
    public int aneis = 24;
    public int raios = 48;
    [Tooltip("Pra onde a água corre (as ondas andam nesse sentido).")]
    public Vector3 correnteza = new Vector3(0.3f, 0f, 1f);

    Mesh malha;
    Vector3[] vertices;
    float[] fracao;
    float[] angulo;
    float tempo;

    void Awake() { Montar(); }

    void Montar()
    {
        malha = new Mesh { name = "Agua_Da_Enchente" };
        int n = 1 + aneis * raios;
        vertices = new Vector3[n];
        fracao = new float[n];
        angulo = new float[n];
        var uv = new Vector2[n];
        var tri = new int[(raios * 3) + (aneis - 1) * raios * 6];
        int k = 0;
        for (int a = 0; a < aneis; a++)
            for (int r = 0; r < raios; r++)
            {
                int i = 1 + a * raios + r;
                // anéis mais juntos perto da borda (onde a água encontra o chão)
                fracao[i] = Mathf.Sqrt((a + 1f) / aneis);
                angulo[i] = r * Mathf.PI * 2f / raios;
                uv[i] = new Vector2(Mathf.Cos(angulo[i]), Mathf.Sin(angulo[i])) * fracao[i] * 0.5f + Vector2.one * 0.5f;
            }
        uv[0] = Vector2.one * 0.5f;
        for (int r = 0; r < raios; r++) { tri[k++] = 0; tri[k++] = 1 + (r + 1) % raios; tri[k++] = 1 + r; }
        for (int a = 0; a < aneis - 1; a++)
            for (int r = 0; r < raios; r++)
            {
                int i0 = 1 + a * raios + r, i1 = 1 + a * raios + (r + 1) % raios;
                int j0 = i0 + raios, j1 = i1 + raios;
                tri[k++] = i0; tri[k++] = i1; tri[k++] = j1;
                tri[k++] = i0; tri[k++] = j1; tri[k++] = j0;
            }
        malha.vertices = vertices;
        malha.uv = uv;
        malha.triangles = tri;
        malha.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = malha;
        Atualizar();
    }

    void Update()
    {
        tempo += Time.deltaTime;
        Atualizar();
    }

    public float Altura { get { return transform.position.y + Mathf.SmoothStep(0f, 1f, nivel) * alturaMaxima; } }
    public float Raio { get { return Mathf.Lerp(raioMinimo, raioMaximo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(nivel * 1.3f))); } }

    // Altura da água num ponto do mundo (pra quem boia); abaixo do chão se o ponto está fora do disco.
    public float AlturaEm(Vector3 p)
    {
        Vector3 d = p - transform.position; d.y = 0f;
        if (d.magnitude > Raio) return -10f;
        return Altura + Onda(p.x, p.z);
    }

    float Onda(float x, float z)
    {
        Vector3 c = correnteza.normalized;
        float ao = (x * c.x + z * c.z) * 0.35f - tempo * 2.4f;
        return (Mathf.Sin(ao) * 0.6f + Mathf.Sin(x * 0.21f + z * 0.13f + tempo * 1.7f) * 0.4f) * alturaDasOndas * Mathf.Clamp01(nivel * 3f);
    }

    void Atualizar()
    {
        if (vertices == null) return;
        float raio = Raio;
        float h = Mathf.SmoothStep(0f, 1f, nivel) * alturaMaxima;
        Vector3 o = transform.position;
        vertices[0] = new Vector3(0f, h + Onda(o.x, o.z), 0f);
        for (int i = 1; i < vertices.Length; i++)
        {
            float x = Mathf.Cos(angulo[i]) * raio * fracao[i];
            float z = Mathf.Sin(angulo[i]) * raio * fracao[i];
            // a última volta afunda: a água "encosta" no chão
            float borda = fracao[i] >= 0.999f ? -0.6f : 0f;
            vertices[i] = new Vector3(x, h + Onda(o.x + x, o.z + z) + borda, z);
        }
        malha.vertices = vertices;
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        GetComponent<MeshRenderer>().enabled = nivel > 0.002f;
    }
}
