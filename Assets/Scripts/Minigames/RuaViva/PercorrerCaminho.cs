using UnityEngine;

// Faz um ciclista (ou qualquer figurante) andar sem parar num caminho fechado (pontos no espaço do pai).
// Só começa a andar quando a câmera chega perto, pra ele estar passando quando a criança olha.
// Se tiver um PedalarNaBicicleta, as pernas e as rodas acompanham a velocidade.
public class PercorrerCaminho : MonoBehaviour
{
    public Vector3[] pontos = new Vector3[0];
    public float velocidade = 2.6f;
    [Tooltip("Começa a andar quando a câmera fica a menos disto (m). 0 = já começa andando.")]
    public float comecarComACameraA = 60f;
    public PedalarNaBicicleta pedalar;
    [Tooltip("Onde começa no caminho (m), pra vários no mesmo caminho não saírem juntos.")]
    public float partida;

    private float d;
    private float total;
    private bool andando;

    public float Andado { get { return d; } }

    private void Start()
    {
        total = 0f;
        for (int i = 0; i < pontos.Length; i++) total += Vector3.Distance(pontos[i], pontos[(i + 1) % pontos.Length]);
        d = total > 0f ? Mathf.Repeat(partida, total) : 0f;
        Colocar();
    }

    private void Update()
    {
        if (pontos.Length < 2 || total <= 0f) return;
        if (!andando)
        {
            Camera c = Camera.main;
            andando = comecarComACameraA <= 0f || (c != null && Vector3.Distance(c.transform.position, transform.position) < comecarComACameraA);
        }
        if (pedalar != null) pedalar.velocidade = andando ? velocidade : 0f;
        if (!andando) return;
        d = Mathf.Repeat(d + velocidade * Time.deltaTime, total);
        Colocar();
    }

    private void Colocar()
    {
        if (pontos.Length < 2) return;
        float resto = d;
        for (int i = 0; i < pontos.Length; i++)
        {
            Vector3 a = pontos[i], b = pontos[(i + 1) % pontos.Length];
            float l = Vector3.Distance(a, b);
            if (resto <= l || i == pontos.Length - 1)
            {
                Vector3 p = Vector3.Lerp(a, b, l > 0f ? Mathf.Clamp01(resto / l) : 0f);
                transform.localPosition = p;
                Vector3 dir = b - a;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    Quaternion alvo = Quaternion.LookRotation(dir);
                    transform.localRotation = Application.isPlaying ? Quaternion.Slerp(transform.localRotation, alvo, 1f - Mathf.Exp(-8f * Time.deltaTime)) : alvo;
                }
                return;
            }
            resto -= l;
        }
    }
}
