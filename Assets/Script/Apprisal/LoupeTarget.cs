using UnityEngine;
using UnityEngine.EventSystems;

public sealed class LoupeTarget :
    MonoBehaviour,
    IPointerClickHandler
{
    [SerializeField]
    private AppraisalToolController toolController;

    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (toolController == null)
            return;

        if (eventData.button ==
            PointerEventData.InputButton.Right)
        {
            toolController.CancelLoupe();
            return;
        }

        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        toolController.UseLoupeAt(
            eventData.position,
            eventData.pressEventCamera);
    }
}