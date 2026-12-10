using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public sealed class DeskProductDrag :
    MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("鑑定道具の管理")]
    [SerializeField]
    private AppraisalToolController toolController;


    [Header("重量計")]
    [SerializeField]
    private RectTransform scaleTarget;


    [Header("素材分析機")]
    [SerializeField]
    private MaterialAnalyzerController materialAnalyzer;

    [SerializeField]
    private RectTransform materialTarget;


    private RectTransform productRect;

    private RectTransform parentRect;

    private CanvasGroup canvasGroup;


    private Vector2 originalPosition;

    private Vector2 dragStartPosition;


    private bool originalBlocksRaycasts;

    private bool isDragging;


    private CsvAppraisalCase draggingCase;


    private void Awake()
    {
        productRect =
            GetComponent<RectTransform>();

        canvasGroup =
            GetComponent<CanvasGroup>();

        parentRect =
            transform.parent as RectTransform;
    }


    // =========================
    // ドラッグ開始
    // =========================

    public void OnBeginDrag(
        PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (toolController == null ||
            !toolController.CanDragProduct ||
            parentRect == null)
        {
            return;
        }

        // 分析中は再ドラッグを禁止
        if (materialAnalyzer != null &&
            materialAnalyzer.IsAnalyzing)
        {
            eventData.eligibleForClick = false;

            return;
        }

        if (!RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                parentRect,
                eventData.position,
                eventData.pressEventCamera,
                out dragStartPosition))
        {
            return;
        }

        originalPosition =
            productRect.anchoredPosition;

        originalBlocksRaycasts =
            canvasGroup.blocksRaycasts;

        draggingCase =
            toolController.CurrentCase;

        isDragging = true;

        canvasGroup.blocksRaycasts = false;

        eventData.eligibleForClick = false;
    }


    // =========================
    // ドラッグ中
    // =========================

    public void OnDrag(
        PointerEventData eventData)
    {
        if (!isDragging)
            return;

        if (!toolController.CanDragProduct ||
            !ReferenceEquals(
                draggingCase,
                toolController.CurrentCase))
        {
            RestorePosition();

            return;
        }

        if (RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                parentRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPosition))
        {
            Vector2 delta =
                localPosition -
                dragStartPosition;

            productRect.anchoredPosition =
                originalPosition + delta;
        }
    }


    // =========================
    // ドラッグ終了
    // =========================

    public void OnEndDrag(
        PointerEventData eventData)
    {
        if (!isDragging)
            return;

        bool canUse =
            toolController != null &&
            toolController.CanDragProduct &&
            ReferenceEquals(
                draggingCase,
                toolController.CurrentCase);

        bool useScale =
            canUse &&
            IsOverTarget(
                scaleTarget,
                eventData);

        bool useMaterial =
            canUse &&
            materialAnalyzer != null &&
            IsOverTarget(
                materialTarget,
                eventData);

        RestorePosition();

        // 素材分析機
        if (useMaterial)
        {
            materialAnalyzer.StartAnalysis();

            return;
        }

        // 重量計
        if (useScale)
        {
            toolController.MeasureWeight();
        }
    }


    // =========================
    // ドロップ先の判定
    // =========================

    private bool IsOverTarget(
        RectTransform target,
        PointerEventData eventData)
    {
        if (target == null ||
            !target.gameObject.activeInHierarchy)
        {
            return false;
        }

        GameObject hitObject =
            eventData.pointerCurrentRaycast.gameObject;

        if (hitObject == null)
            return false;

        Transform hitTransform =
            hitObject.transform;

        return hitTransform == target ||
               hitTransform.IsChildOf(target);
    }


    // =========================
    // 元の位置へ戻す
    // =========================

    private void RestorePosition()
    {
        if (!isDragging)
            return;

        productRect.anchoredPosition =
            originalPosition;

        canvasGroup.blocksRaycasts =
            originalBlocksRaycasts;

        isDragging = false;

        draggingCase = null;
    }


    private void OnDisable()
    {
        RestorePosition();
    }
}