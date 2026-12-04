using UnityEngine;

// Num grupo Conserto_<id> (ou Conserto_<id>__N, quando a missão conserta mais de um lugar): objetos da cena que
// a missão liga ou desliga, sem mover nada (bicicletas e carros que a usuária pôs, as faixas do Eixão, os
// semáforos dos cruzamentos, a Ponte JK...). Antes da missão: "aparecem" desligados e "somem" ligados; depois,
// o contrário. Preenchido pelo CampanhaConstrutor.ConsertosDasEtapas.
public class ObjetosDoConserto : MonoBehaviour
{
    public GameObject[] aparecem = new GameObject[0];
    public GameObject[] somem = new GameObject[0];
    [Tooltip("Distância da câmera ao mostrar o conserto (0 = pelo tamanho do que aparece).")]
    public float distanciaDaCamera;
    [Tooltip("Esse lugar fecha as pistas do trânsito enquanto a missão não é feita (bagunça em cima da pista).")]
    public bool fechaAPista;

    public void Aplicar(bool feito)
    {
        foreach (GameObject g in aparecem) if (g != null) g.SetActive(feito);
        foreach (GameObject g in somem) if (g != null) g.SetActive(!feito);
    }
}
