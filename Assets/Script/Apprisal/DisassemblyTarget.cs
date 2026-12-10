using UnityEngine;
using UnityEngine.EventSystems;

public sealed class DisassemblyTarget :
    MonoBehaviour,
    IPointerClickHandler
{
    [SerializeField]
    private DisassemblyToolController
        disassemblyController;


    public void OnPointerClick(
        PointerEventData eventData)
    {
        if (disassemblyController == null)
            return;

        // 右クリックで工具を解除
        if (eventData.button ==
            PointerEventData.InputButton.Right)
        {
            disassemblyController
                .CancelDisassembly();

            return;
        }

        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        disassemblyController.UseToolAt(
            eventData.position,
            eventData.pressEventCamera);
    }
}