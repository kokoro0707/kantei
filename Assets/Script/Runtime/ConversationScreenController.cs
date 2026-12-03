using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>カウンター内の会話専用画面へのズーム。会話の状態やログは操作しない。</summary>
public sealed class ConversationScreenController : MonoBehaviour
{
    [Header("既存の画面と案件")]
    [SerializeField] private MainViewController mainView;
    [SerializeField] private AppraisalCaseController caseController;
    [SerializeField] private Image sourcePortrait;

    [Header("会話専用画面")]
    [SerializeField] private RectTransform conversationScreen;
    [SerializeField] private Image closeupPortrait;
    [SerializeField] private RectTransform closeupTarget;
    [SerializeField] private RectTransform backgroundVisual;
    [SerializeField] private CanvasGroup conversationControls;
    [SerializeField] private Button talkButton;

    [Header("演出")]
    [SerializeField, Min(0f)] private float zoomDuration = 0.3f;
    [SerializeField, Min(1f)] private float backgroundZoom = 1.16f;

    private Coroutine motion;
    private bool ready;
    private float progress;
    private readonly Vector3[] corners = new Vector3[4];

    public bool IsOpen => ready && conversationScreen.gameObject.activeSelf;

    private void OnEnable()
    {
        if (mainView == null || caseController == null || sourcePortrait == null ||
            conversationScreen == null || closeupPortrait == null || closeupTarget == null ||
            conversationControls == null || talkButton == null ||
            closeupPortrait.rectTransform.parent != conversationScreen)
        {
            Debug.LogError("ConversationScreenController の参照を確認してください。", this);
            return;
        }

        if (transform == conversationScreen || transform.IsChildOf(conversationScreen))
        {
            Debug.LogError("ConversationScreenControllerは会話画面の外に置いてください。", this);
            return;
        }

        ready = true;
        mainView.TransitionStarted += OnMainTransition;
        caseController.CaseChanged += OnCaseChanged;
        CloseImmediately();
        RefreshTalkButton();
    }

    private void OnDisable()
    {
        if (mainView != null) mainView.TransitionStarted -= OnMainTransition;
        if (caseController != null) caseController.CaseChanged -= OnCaseChanged;
        if (ready) CloseImmediately();
        ready = false;
    }

    public void OpenConversation()
    {
        if (!ready || IsOpen || motion != null || caseController.CurrentCase == null ||
            mainView.IsAppraisalShown || mainView.IsTransitioning) return;

        closeupPortrait.sprite = sourcePortrait.sprite;
        closeupPortrait.preserveAspect = true;
        closeupPortrait.color = sourcePortrait.color;
        closeupPortrait.enabled = sourcePortrait.enabled && sourcePortrait.sprite != null;
        conversationScreen.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        SetProgress(0f, false);

        if (zoomDuration <= 0f) SetProgress(1f, true);
        else motion = StartCoroutine(AnimateTo(1f));
    }

    public void CloseConversation()
    {
        if (!ready || !IsOpen || motion != null) return;
        if (zoomDuration <= 0f)
        {
            CloseImmediately();
            return;
        }
        motion = StartCoroutine(AnimateTo(0f));
    }

    private IEnumerator AnimateTo(float target)
    {
        float from = progress;
        float elapsed = 0f;
        SetProgress(from, false);

        while (elapsed < zoomDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, zoomDuration));
            SetProgress(Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t)), false);
            yield return null;
        }

        motion = null;
        if (target == 0f) CloseImmediately();
        else SetProgress(1f, true);
    }

    private void SetProgress(float value, bool interact)
    {
        progress = value;
        Rect start = GetLocalRect(sourcePortrait.rectTransform);
        Rect end = GetLocalRect(closeupTarget);
        RectTransform portrait = closeupPortrait.rectTransform;
        portrait.anchorMin = portrait.anchorMax = new Vector2(0.5f, 0.5f);
        portrait.pivot = new Vector2(0.5f, 0.5f);
        portrait.localScale = Vector3.one;
        portrait.sizeDelta = Vector2.Lerp(start.size, end.size, value);
        portrait.anchoredPosition = Vector2.Lerp(start.center, end.center, value) -
            conversationScreen.rect.center;

        if (backgroundVisual != null)
            backgroundVisual.localScale = Vector3.one * Mathf.Lerp(1f, backgroundZoom, value);

        conversationControls.alpha = Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(0.58f, 1f, value));
        conversationControls.interactable = interact;
        conversationControls.blocksRaycasts = interact;
    }

    private Rect GetLocalRect(RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = conversationScreen.InverseTransformPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < 4; i++)
        {
            Vector2 p = conversationScreen.InverseTransformPoint(corners[i]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void OnMainTransition(bool appraisal) => CloseImmediately();

    private void OnCaseChanged(CsvAppraisalCase next)
    {
        CloseImmediately();
        RefreshTalkButton();
    }

    private void RefreshTalkButton()
    {
        if (talkButton != null) talkButton.interactable = caseController.CurrentCase != null;
    }

    private void CloseImmediately()
    {
        if (motion != null)
        {
            StopCoroutine(motion);
            motion = null;
        }
        progress = 0f;
        if (conversationControls != null)
        {
            conversationControls.alpha = 0f;
            conversationControls.interactable = false;
            conversationControls.blocksRaycasts = false;
        }
        if (conversationScreen != null)
            conversationScreen.gameObject.SetActive(false);
    }
}
