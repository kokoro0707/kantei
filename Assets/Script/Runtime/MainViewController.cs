using System;
using UnityEngine;

/// <summary>
/// カウンター画面と鑑定画面の
/// 縦方向のスライド遷移を管理する。
/// </summary>
public sealed class MainViewController : MonoBehaviour
{
    [Header("表示範囲")]
    [SerializeField]
    private RectTransform viewport;

    [Header("画面")]
    [SerializeField]
    private CanvasGroup counterPanel;

    [SerializeField]
    private CanvasGroup appraisalPanel;

    [Header("遷移設定")]
    [SerializeField, Min(0.01f)]
    private float transitionDuration = 0.25f;

    // ===== 追加：第2段階のウィンドウ管理から購読する =====

    /// <summary>遷移開始時。引数は「鑑定画面へ向かうか」。</summary>
    public event Action<bool> TransitionStarted;

    /// <summary>遷移完了時。引数は「鑑定画面を表示中か」。</summary>
    public event Action<bool> TransitionCompleted;

    /// <summary>現在（遷移中は移動先）が鑑定画面か。</summary>
    public bool IsAppraisalShown => targetProgress >= 1f;

    public bool IsTransitioning => isTransitioning;

    // ================================================

    // 0：カウンター
    // 1：鑑定画面
    private float progress;

    private float startProgress;
    private float targetProgress;
    private float elapsedTime;

    private bool isTransitioning;

    private RectTransform counterRect;
    private RectTransform appraisalRect;

    private void Awake()
    {
        if (viewport == null ||
            counterPanel == null ||
            appraisalPanel == null)
        {
            Debug.LogError(
                "画面遷移に必要な参照が設定されていません。",
                this
            );

            enabled = false;
            return;
        }

        counterRect =
            counterPanel.transform as RectTransform;

        appraisalRect =
            appraisalPanel.transform as RectTransform;

        if (counterRect == null || appraisalRect == null)
        {
            Debug.LogError("CounterPanel と AppraisalPanel は UI の RectTransform が必要です。", this);
            enabled = false;
            return;
        }

        // 最初はカウンター画面を表示
        progress = 0f;
        targetProgress = 0f;

        UpdateInteraction();
        ApplyPosition();
    }

    private void Update()
    {
        if (!isTransitioning)
            return;

        elapsedTime += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(
            elapsedTime / Mathf.Max(
                0.01f, transitionDuration
            )
        );

        // 滑らかな加速・減速
        float smoothT = Mathf.SmoothStep(0f, 1f, t);

        progress = Mathf.Lerp(
            startProgress,
            targetProgress,
            smoothT
        );

        if (t >= 1f)
        {
            progress = targetProgress;
            isTransitioning = false;

            ApplyPosition();
            UpdateInteraction();

            TransitionCompleted?.Invoke(progress >= 1f);
        }
    }

    private void LateUpdate()
    {
        ApplyPosition();
    }

    /// <summary>
    /// 鑑定画面へ移動する。
    /// </summary>
    public void ShowAppraisal()
    {
        StartTransition(1f);
    }

    /// <summary>
    /// カウンター画面へ戻る。
    /// </summary>
    public void ShowCounter()
    {
        StartTransition(0f);
    }

    private void StartTransition(float target)
    {
        // 遷移中の連打を防止
        if (!isActiveAndEnabled || isTransitioning)
            return;

        // 現在と同じ画面なら処理しない
        if (Mathf.Approximately(progress, target))
            return;

        startProgress = progress;
        targetProgress = target;

        elapsedTime = 0f;
        isTransitioning = true;

        UpdateInteraction();

        TransitionStarted?.Invoke(target >= 1f);
    }

    /// <summary>
    /// 画面の高さに応じて位置を更新する。
    /// </summary>
    private void ApplyPosition()
    {
        float height = viewport.rect.height;

        counterRect.anchoredPosition =
            new Vector2(0f, height * progress);

        appraisalRect.anchoredPosition =
            new Vector2(0f, height * (progress - 1f));
    }

    /// <summary>
    /// 表示中の画面だけ操作可能にする。
    /// 遷移中は両画面の操作を禁止する。
    /// </summary>
    private void UpdateInteraction()
    {
        bool counterActive =
            !isTransitioning && progress == 0f;

        bool appraisalActive =
            !isTransitioning && progress == 1f;

        counterPanel.interactable = counterActive;
        counterPanel.blocksRaycasts = counterActive;

        appraisalPanel.interactable = appraisalActive;
        appraisalPanel.blocksRaycasts = appraisalActive;
    }
}
