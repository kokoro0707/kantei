using System;
using System.Collections.Generic;

/// <summary>質問マスター。IDはDialogueIdの中で一意にする。</summary>
public sealed class DialogueQuestion
{
    public string DialogueId { get; }
    public string QuestionId { get; }
    public string QuestionText { get; }
    public string AnswerText { get; }
    public string StatementId { get; }

    public DialogueQuestion(string dialogueId, string questionId, string questionText,
        string answerText, string statementId)
    {
        DialogueId = dialogueId;
        QuestionId = questionId;
        QuestionText = questionText;
        AnswerText = answerText;
        StatementId = statementId;
    }
}

/// <summary>発言の記録。客の発言だけStatementIdを持つ。</summary>
public sealed class DialogueLogEntry
{
    public string CaseId { get; }
    public string DialogueId { get; }
    public string QuestionId { get; }
    public string StatementId { get; }
    public string Speaker { get; }
    public string Text { get; }
    public bool IsCustomer { get; }

    public DialogueLogEntry(string caseId, string dialogueId, string questionId,
        string statementId, string speaker, string text, bool isCustomer)
    {
        CaseId = caseId; DialogueId = dialogueId; QuestionId = questionId;
        StatementId = statementId; Speaker = speaker; Text = text; IsCustomer = isCustomer;
    }
}

/// <summary>CSVから質問をグループ化する。既存のCsvTableを再利用する。</summary>
public sealed class DialogueCatalog
{
    public const string OpeningStatementId = "__opening";
    private readonly Dictionary<string, IReadOnlyList<DialogueQuestion>> groups =
        new Dictionary<string, IReadOnlyList<DialogueQuestion>>(StringComparer.Ordinal);

    public static DialogueCatalog Read(string csv, string source)
    {
        var result = new DialogueCatalog();
        var lists = new Dictionary<string, List<DialogueQuestion>>(StringComparer.Ordinal);
        var questionIds = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var statementIds = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var row in CsvTable.Read(csv, source,
            "DialogueID", "QuestionID", "QuestionText", "AnswerText", "StatementID"))
        {
            string dialogue = row.Required("DialogueID");
            string question = row.Required("QuestionID");
            string statement = row.Required("StatementID");
            if (!lists.TryGetValue(dialogue, out var questions))
            {
                questions = new List<DialogueQuestion>();
                lists.Add(dialogue, questions);
                questionIds.Add(dialogue, new HashSet<string>(StringComparer.Ordinal));
                statementIds.Add(dialogue, new HashSet<string>(StringComparer.Ordinal));
            }

            if (!questionIds[dialogue].Add(question))
                throw row.Error("同じ DialogueID 内で QuestionID が重複しています: " + question);
            if (statement == OpeningStatementId || !statementIds[dialogue].Add(statement))
                throw row.Error("StatementID が重複しているか予約IDです: " + statement);

            questions.Add(new DialogueQuestion(dialogue, question,
                row.Required("QuestionText"), row.Required("AnswerText"), statement));
        }

        foreach (var pair in lists)
            result.groups.Add(pair.Key, pair.Value.AsReadOnly());
        return result;
    }

    public IReadOnlyList<DialogueQuestion> GetQuestions(string dialogueId)
    {
        if (!string.IsNullOrEmpty(dialogueId) && groups.TryGetValue(dialogueId, out var questions))
            return questions;
        return Array.Empty<DialogueQuestion>();
    }
}
