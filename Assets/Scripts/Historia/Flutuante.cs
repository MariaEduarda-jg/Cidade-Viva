using UnityEngine;

// Coisa que a enchente leva (placa, semáforo, cone, lixeira): física de verdade. Enquanto a água não chega,
// fica parada (cinemática). Quando a água passa da base, solta: tomba com o empurrão da correnteza, boia,
// gira e bate nas outras coisas e nos prédios.
[RequireComponent(typeof(Rigidbody))]
public class Flutuante : MonoBehaviour
{
    public AguaDaEnchente agua;
    public float empuxo = 14f;
    public float forcaDaCorrenteza = 2.2f;
    public float giro = 0.8f;

    Rigidbody corpo;
    Vector3 posicaoInicial;
    Quaternion giroInicial;
    bool solto;
    float semente;

    void Awake()
    {
        corpo = GetComponent<Rigidbody>();
        posicaoInicial = transform.position;
        giroInicial = transform.rotation;
        semente = Random.value * 10f;
        Prender();
    }

    public void Prender()
    {
        if (corpo == null) corpo = GetComponent<Rigidbody>();
        corpo.isKinematic = true;
        solto = false;
        transform.SetPositionAndRotation(posicaoInicial, giroInicial);
    }

    void FixedUpdate()
    {
        if (agua == null) return;
        float nivel = agua.AlturaEm(corpo.worldCenterOfMass);
        if (!solto)
        {
            if (nivel > posicaoInicial.y + 0.25f)
            {
                solto = true;
                corpo.isKinematic = false;
                Vector3 c = agua.correnteza.normalized;
                corpo.AddForceAtPosition((c + Random.insideUnitSphere * 0.4f) * 3f, transform.position + Vector3.up * 2.5f, ForceMode.VelocityChange);
            }
            return;
        }
        float fundo = nivel - corpo.worldCenterOfMass.y;
        if (fundo > 0f)
        {
            corpo.AddForce(Vector3.up * Mathf.Min(fundo, 1.5f) * empuxo, ForceMode.Acceleration);
            Vector3 c = agua.correnteza.normalized;
            Vector3 vagando = new Vector3(Mathf.Sin(Time.time * 0.7f + semente), 0f, Mathf.Cos(Time.time * 0.5f + semente)) * 0.5f;
            corpo.AddForce((c + vagando) * forcaDaCorrenteza, ForceMode.Acceleration);
            corpo.AddTorque(new Vector3(Mathf.Sin(semente), 1f, Mathf.Cos(semente)) * giro, ForceMode.Acceleration);
            corpo.linearDamping = 1.2f;
            corpo.angularDamping = 1.5f;
        }
        else
        {
            corpo.linearDamping = 0.1f;
            corpo.angularDamping = 0.3f;
        }
    }
}
