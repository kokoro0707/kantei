using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>案件ごとの質問状態と発言ログ。画面の表示・非表示に依存しない。</summary>
public sealed class ConversationController : MonoBehaviour
{
    [SerializeField] private AppraisalCaseController caseController;
    [SerializeField] private TextAsset dialogueCsv;
    [SerializeField] private string playerSpeaker = "鑑定士";

    private DialogueCatalog catalog;
    private bool initialized;
    private readonly HashSet<string> asked = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<DialogueLogEntry> log = new List<DialogueLogEntry>();
    private IReadOnlyList<DialogueLogEntry> readOnlyLog;
    private IReadOnlyList<DialogueQuestion> questions = Array.Empty<DialogueQuestion>();

    public CsvAppraisalCase CurrentCase { get; private set; }
    public string CurrentLine { get; private set; } = string.Empty;
    public int SessionVersion { get; private set; }
    public IReadOnlyList<DialogueQuestion> Questions => questions;
    public IReadOnlyList<DialogueLogEntry> Log => readOnlyLog ?? (readOnlyLog = log.AsReadOnly());
    public event Action StateChanged;
    public event Action<DialogueQuestion> QuestionAsked;

    private void OnEnable()
    {
        if (caseController == null)
        {
            Debug.LogError("ConversationController の Case Controller を設定してください。", this);
            return;
        }

        if (!initialized)
        {
            initialized = true;
            if (dialogueCsv == null)
                Debug.LogError("Dialogue Csv が設定されていません。", this);
            else
            {
                try { catalog = DialogueCatalog.Read(dialogueCsv.text, dialogueCsv.name); }
                catch (FormatException ex)
                {
                    Debug.LogError("会話CSVエラー: " + ex.Message, this);
                }
            }
        }

        caseController.CaseChanged += BeginCase;
        // 第4段階のControllerが先に初期化済みでも同期できる。
        if (SessionVersion == 0 || !ReferenceEquals(CurrentCase, caseController.CurrentCase))
            BeginCase(caseController.CurrentCase);
    }

    private void OnDisable()
    {
        if (caseController != null)
            caseController.CaseChanged -= BeginCase;
    }

    private void BeginCase(CsvAppraisalCase next)
    {
        CurrentCase = next;
        SessionVersion++;
        asked.Clear();
        log.Clear();
        questions = Array.Empty<DialogueQuestion>();
        CurrentLine = string.Empty;

        if (next != null)
        {
            CurrentLine = next.OpeningLine ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(CurrentLine))
                log.Add(new DialogueLogEntry(next.Id, next.DialogueId, string.Empty,
                    DialogueCatalog.OpeningStatementId, next.Customer.Name, CurrentLine, true));

            if (catalog != null)
            {
                questions = catalog.GetQuestions(next.DialogueId);
                if (questions.Count == 0 && !string.IsNullOrEmpty(next.DialogueId))
                    Debug.LogWarning($"案件 {next.Id}: DialogueID {next.DialogueId} の質問がありません。", this);
            }
        }

        StateChanged?.Invoke();
    }

    public bool CanAsk(string questionId)
    {
        if (CurrentCase == null || string.IsNullOrEmpty(questionId) || asked.Contains(questionId))
            return false;
        foreach (var question in questions)
            if (question.QuestionId == questionId) return true;
        return false;
    }

    public bool TryAsk(string questionId)
    {
        if (!CanAsk(questionId)) return false;
        DialogueQuestion selected = null;
        foreach (var question in questions)
        {
            if (question.QuestionId != questionId) continue;
            selected = question;
            break;
        }
        if (selected == null || !asked.Add(questionId)) return false;

        var current = CurrentCase;
        log.Add(new DialogueLogEntry(current.Id, current.DialogueId, selected.QuestionId,
            string.Empty, playerSpeaker, selected.QuestionText, false));
        log.Add(new DialogueLogEntry(current.Id, current.DialogueId, selected.QuestionId,
            selected.StatementId, current.Customer.Name, selected.AnswerText, true));
        CurrentLine = selected.AnswerText;

        StateChanged?.Invoke();
        QuestionAsked?.Invoke(selected);
        return true;
    }
}
