using UnityEngine;
using UnityEngine.UI;

// Linha de ajuda no pé da tela do Hub: como girar a câmera (ver CameraFollow). Some depois que a criança
// já girou a câmera algumas vezes, e volta ao abrir o Hub de novo.
public class DicaDoOlhar : MonoBehaviour
{
    public Text texto;
    public string comMouse = "Arraste no cenário para olhar em volta  •  Q e E giram  •  rodinha aproxima";
    public string comToque = "Arraste o dedo no cenário para olhar em volta";
    [Tooltip("Segundos girando a câmera até a dica sumir.")]
    public float someDepoisDe = 2.5f;

    private float girando;

    private void Start()
    {
        texto.text = Input.touchSupported && Application.isMobilePlatform ? comToque : comMouse;
    }

    private void Update()
    {
        if (CameraFollow.Arrastando || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.E)) girando += Time.deltaTime;
        if (girando > someDepoisDe) gameObject.SetActive(false);
    }
}
