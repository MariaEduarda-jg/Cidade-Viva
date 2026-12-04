using UnityEngine;

// A mãe aponta pra cidade na abertura: depois da animação, gira o braço (osso UpperArm.R, do LowerArm.R pra
// frente) até ele apontar pro alvo. "peso" vai de 0 (braço da animação) a 1 (apontando).
public class ApontarOBraco : MonoBehaviour
{
    public Transform alvo;
    [Range(0f, 1f)] public float peso;
    public string nomeDoBraco = "UpperArm.R";
    public string nomeDoAntebraco = "LowerArm.R";

    Transform braco, antebraco;

    void Awake()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nomeDoBraco) braco = t;
            if (t.name == nomeDoAntebraco) antebraco = t;
        }
    }

    void LateUpdate()
    {
        if (braco == null || antebraco == null || alvo == null || peso <= 0.001f) return;
        Vector3 atual = antebraco.position - braco.position;
        Vector3 quero = alvo.position - braco.position;
        if (atual.sqrMagnitude < 1e-6f || quero.sqrMagnitude < 1e-6f) return;
        Quaternion giro = Quaternion.FromToRotation(atual, quero);
        braco.rotation = Quaternion.Slerp(Quaternion.identity, giro, peso) * braco.rotation;
        // antebraço reto, na mesma direção
        Vector3 mao = antebraco.childCount > 0 ? antebraco.GetChild(0).position - antebraco.position : Vector3.zero;
        if (mao.sqrMagnitude > 1e-6f)
            antebraco.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(mao, quero), peso) * antebraco.rotation;
    }
}
