using UnityEngine;
using UnityEngine.EventSystems;

public sealed class UVLightArea :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerMoveHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [SerializeField]
    private UVLightController uvController;


    public void OnPointerEnter(
        PointerEventData eventData)
    {
        SendPointer(eventData);
    }


    public void OnPointerMove(
        PointerEventData eventData)
    {
        SendPointer(eventData);
    }


    public void OnPointerExit(
        PointerEventData eventData)
    {
        if (uvController != null)
        {
            uvController.ExitPointer();
        }
    }


    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (uvController == null)
            return;

        if (eventData.button ==
            PointerEventData.InputButton.Right)
        {
            uvController.CancelUV();
        }
    }


    private void SendPointer(
        PointerEventData eventData)
    {
        if (uvController == null)
            return;

        uvController.UpdatePointer(
            eventData.position,
            eventData.enterEventCamera);
    }
}