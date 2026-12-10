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

    [Header("動作検査機")]
    [SerializeField]
    private OperationTesterController operationTester;

    [SerializeField]
    private RectTransform operationTarget;


    private RectTransform productRect;

    private RectTransform parentRect;

    private CanvasGroup canvasGroup;

    private Vector2 originalPosition;

    private Vector2 dragStartPosition;

    private bool originalBlocksRaycasts;

    private bool isDragging;

    private CsvAppraisalCase draggingCase;


    // 機材が商品を検査しているか
    private bool IsToolBusy =>
        (materialAnalyzer != null &&
         materialAnalyzer.IsAnalyzing) ||

        (operationTester != null &&
         operationTester.IsTesting);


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

        // 他の機材が使用中ならドラッグしない
        if (IsToolBusy)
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

        // ドラッグ後の誤クリック防止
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

        if (toolController == null ||
            !toolController.CanDragProduct ||
            IsToolBusy ||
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
            !IsToolBusy &&
            ReferenceEquals(
                draggingCase,
                toolController.CurrentCase);

        // 重量計
        bool useScale =
            canUse &&
            IsOverTarget(
                scaleTarget,
                eventData);

        // 素材分析機
        bool useMaterial =
            canUse &&
            materialAnalyzer != null &&
            IsOverTarget(
                materialTarget,
                eventData);

        // 動作検査機
        bool useOperation =
            canUse &&
            operationTester != null &&
            IsOverTarget(
                operationTarget,
                eventData);

        // 商品を元の位置へ戻す
        RestorePosition();

        // 動作検査機
        if (useOperation)
        {
            operationTester.StartTest();

            return;
        }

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
    // 元の位置に戻す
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