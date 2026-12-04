using UnityEngine;
using UnityEngine.UI;

// Peças de interface criadas na hora (sem mexer na cena): caixa, texto e botão com as fontes e o sprite
// arredondado do jogo. Usado pela tela "Etapa concluída", pela barra "Cidade reconstruída" e pelo modo Professor.
public class UiNaHora
{
    public Font fonteTexto, fonteTitulo;
    public Sprite arredondado;

    public static readonly Color Creme = new Color(.96f, .95f, .92f);
    public static readonly Color Petroleo = new Color(.13f, .42f, .47f);
    public static readonly Color PetroleoEscuro = new Color(.09f, .27f, .31f);
    public static readonly Color Escuro = new Color(.16f, .18f, .2f);
    public static readonly Color Mostarda = new Color(.94f, .73f, .2f);
    public static readonly Color Laranja = new Color(.93f, .48f, .2f);
    public static readonly Color Verde = new Color(.35f, .68f, .4f);
    public static readonly Color Cinza = new Color(.55f, .6f, .66f);

    public UiNaHora(Font texto, Font titulo, Sprite sprite)
    {
        fonteTexto = texto;
        fonteTitulo = titulo != null ? titulo : texto;
        arredondado = sprite;
    }

    public RectTransform Caixa(string nome, Transform pai, Color cor, Vector2 pos, Vector2 tam, Sprite sprite = null)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pai, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        var img = go.GetComponent<Image>();
        img.sprite = sprite != null ? sprite : arredondado;
        img.type = sprite == null && arredondado != null && arredondado.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.color = cor;
        return rt;
    }

    public Text Escrever(string nome, Transform pai, string s, int tam, Color cor, Vector2 pos, Vector2 caixa,
        TextAnchor al = TextAnchor.MiddleCenter, bool titulo = false)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pai, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = caixa;
        var t = go.GetComponent<Text>();
        t.font = titulo ? fonteTitulo : fonteTexto;
        t.fontSize = tam; t.color = cor; t.alignment = al; t.text = s;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(14, tam - 12); t.resizeTextMaxSize = tam;
        return t;
    }

    public Button Botao(string nome, Transform pai, string rotulo, Color cor, Vector2 pos, Vector2 tam, int fonte = 36)
    {
        var sombra = Caixa(nome, pai, new Color(cor.r * .68f, cor.g * .68f, cor.b * .68f, 1f), pos, tam);
        var frente = Caixa("Frente", sombra, cor, new Vector2(0, 5), tam - new Vector2(0, 6));
        var b = sombra.gameObject.AddComponent<Button>();
        b.targetGraphic = frente.GetComponent<Image>();
        Escrever("Texto", frente, rotulo, fonte, Creme, Vector2.zero, tam - new Vector2(20, 12), TextAnchor.MiddleCenter, true);
        return b;
    }

    // Fundo escuro que cobre a área toda e segura os toques.
    public RectTransform Fundo(string nome, Transform pai, float alfa = .6f)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pai, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0, 0, 0, alfa);
        return rt;
    }
}
