using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>鑑定画像上だけのマウス操作。ウィンドウのドラッグとは独立。</summary>
[RequireComponent(typeof(RectTransform))]
public sealed class InspectionViewportInput : MonoBehaviour,
    IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private ItemInspectionViewer viewer;
    [SerializeField, Min(1f)] private float swipeThreshold = 80f;

    private RectTransform Area => (RectTransform)transform;
    private bool dragging;

    public void OnScroll(PointerEventData e)
    {
        if (viewer != null && viewer.IsOpen)
            viewer.ZoomAt(e.scrollDelta.y, e.position, e.enterEventCamera);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        dragging = viewer != null && viewer.IsOpen &&
            (e.button == PointerEventData.InputButton.Left ||
             e.button == PointerEventData.InputButton.Right);
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || viewer == null || !viewer.IsOpen ||
            e.button != PointerEventData.InputButton.Right)
            return;

        if (Local(e.position, e.pressEventCamera, out Vector2 now) &&
            Local(e.position - e.delta, e.pressEventCamera, out Vector2 before))
            viewer.Pan(now - before);
    }

    public void OnEndDrag(PointerEventData e)
    {
        bool wasDragging = dragging;
        dragging = false;

        if (!wasDragging || viewer == null || !viewer.IsOpen ||
            e.button != PointerEventData.InputButton.Left)
            return;

        if (!Local(e.pressPosition, e.pressEventCamera, out Vector2 start) ||
            !Local(e.position, e.pressEventCamera, out Vector2 end))
            return;

        Vector2 delta = end - start;
        if (Mathf.Abs(delta.x) < swipeThreshold ||
            Mathf.Abs(delta.x) <= Mathf.Abs(delta.y))
            return;

        if (delta.x < 0f) viewer.NextView();
        else viewer.PreviousView();
    }

    private bool Local(Vector2 screen, Camera cam, out Vector2 point)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            Area, screen, cam, out point);
    }

    private void OnDisable()
    {
        dragging = false;
    }
}
