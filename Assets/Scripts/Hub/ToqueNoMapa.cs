using UnityEngine;
using UnityEngine.EventSystems;

// Tocar num ponto do desenho do mapa leva o jogador pra lá (ver MapaDoHub.IrPara). Posto no jogo pelo MapaDoHub.
public class ToqueNoMapa : MonoBehaviour, IPointerClickHandler
{
    public MapaDoHub mapa;
    public Rect mundo;

    public void OnPointerClick(PointerEventData e)
    {
        if (mapa == null || e.dragging) return;
        RectTransform r = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out Vector2 local)) return;
        // O pivô do desenho é o meio (como no MapaDoHub.NoDesenho).
        Vector2 doMeio = local + (r.pivot - new Vector2(0.5f, 0.5f)) * r.rect.size;
        mapa.IrPara(MapaDoHub.NoMundo(doMeio, r, mundo));
    }
}
