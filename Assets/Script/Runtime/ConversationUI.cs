using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>質問ボタンと既存Window_logの本文表示。ウィンドウ開閉はWindowManagerが管理。</summary>
public sealed class ConversationUI : MonoBehaviour
{
    [SerializeField] private ConversationController controller;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private RectTransform questionContent;
    [SerializeField] private Button questionTemplate;
    [SerializeField] private ScrollRect questionScroll;
    [SerializeField] private GameObject logPanel;
    [SerializeField] private TMP_Text logText;
    [SerializeField] private ScrollRect logScroll;

    private sealed class QuestionButton
    {
        public string Id;
        public Button Button;
    }

    private readonly List<QuestionButton> buttons = new List<QuestionButton>();
    private int shownVersion = -1;
    private bool subscribed;

    private void OnEnable()
    {
        if (controller == null || dialogueText == null || questionPanel == null ||
            questionContent == null || questionTemplate == null || logPanel == null || logText == null)
        {
            Debug.LogError("ConversationUI の参照を確認してください。", this);
            return;
        }
        if (questionTemplate.GetComponentInChildren<TMP_Text>(true) == null)
        {
            Debug.LogError("質問ボタンのテンプレートにはTMP Textが必要です。", this);
            return;
        }
        if (transform == questionPanel.transform || transform.IsChildOf(questionPanel.transform) ||
            transform == logPanel.transform || transform.IsChildOf(logPanel.transform))
        {
            Debug.LogError("ConversationUI は非表示になるPanelの外に置いてください。", this);
            return;
        }
        questionTemplate.gameObject.SetActive(false);
        controller.StateChanged += Refresh;
        subscribed = true;
        Refresh();
    }

    private void OnDisable()
    {
        if (subscribed && controller != null) controller.StateChanged -= Refresh;
        subscribed = false;
        ClearButtons();
        shownVersion = -1;
    }

    private void Refresh()
    {
        dialogueText.text = controller.CurrentLine;
        if (shownVersion != controller.SessionVersion)
        {
            shownVersion = controller.SessionVersion;
            RebuildQuestions();
        }

        foreach (var entry in buttons)
            if (entry.Button != null)
                entry.Button.interactable = controller.CanAsk(entry.Id);

        RefreshLog();
    }

    private void RebuildQuestions()
    {
        ClearButtons();
        questionPanel.SetActive(controller.CurrentCase != null && controller.Questions.Count > 0);
        foreach (var question in controller.Questions)
        {
            string id = question.QuestionId;
            Button button = Instantiate(questionTemplate, questionContent, false);
            button.name = "Question_" + id;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.text = question.QuestionText;
            label.richText = false;
            button.onClick.AddListener(() => controller.TryAsk(id));
            button.gameObject.SetActive(true);
            buttons.Add(new QuestionButton { Id = id, Button = button });
        }
        if (questionScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            questionScroll.verticalNormalizedPosition = 1f;
        }
    }

    private void ClearButtons()
    {
        foreach (var entry in buttons)
        {
            if (entry.Button == null) continue;
            entry.Button.gameObject.SetActive(false);
            Destroy(entry.Button.gameObject);
        }
        buttons.Clear();
    }

    private void RefreshLog()
    {
        var sb = new StringBuilder();
        foreach (var entry in controller.Log)
        {
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append(entry.Speaker).Append("\n").Append(entry.Text);
        }
        logText.text = sb.Length == 0 ? "まだ会話がありません。" : sb.ToString();
        if (logPanel.activeInHierarchy && logScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            if (logScroll.content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(logScroll.content);
            logScroll.verticalNormalizedPosition = 0f;
        }
    }
}
