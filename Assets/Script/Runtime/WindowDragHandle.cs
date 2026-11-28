using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// ウィンドウのタイトルバーに付ける。ここをドラッグするとウィンドウが動く。
/// タイトルバーには raycastTarget が有効な Image が必要。
/// </summary>
public sealed class WindowDragHandle : MonoBehaviour,
    IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField]
    private GameWindow window;

    private RectTransform dragArea;
    private Vector2 grabOffset;
    private bool dragging;

    private void Reset()
    {
        window = GetComponentInParent<GameWindow>();
    }

    internal void Bind(GameWindow target)
    {
        window = target;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (window != null)
            window.BringToFront();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = false;
        if (window == null || eventData.button != PointerEventData.InputButton.Left)
            return;

        // 旧UIでタイトルバーに直接付いている場合もボタン／トグル操作を優先。
        var pressed = eventData.pointerPressRaycast.gameObject;
        if (pressed != null && pressed.GetComponentInParent<Selectable>() != null)
            return;

        dragArea = window.WindowRect.parent as RectTransform;
        if (dragArea == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragArea, eventData.pressPosition, eventData.pressEventCamera, out Vector2 local))
        {
            // つかんだ位置がずれないよう差分を覚えておく
            grabOffset = (Vector2)window.WindowRect.localPosition - local;
            dragging = true;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || window == null || dragArea == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragArea, eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            window.MoveTo(local + grabOffset);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
            return;

        dragging = false;
        if (window != null)
            window.NotifyMoved();
    }

    private void OnDisable()
    {
        // 閉じられたウィンドウに以前のドラッグ状態を持ち越さない。
        dragging = false;
        dragArea = null;
    }
}
