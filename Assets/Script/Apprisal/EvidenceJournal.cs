using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public sealed class EvidenceJournal : MonoBehaviour
{
    [Header("既存システム")]
    [SerializeField]
    private AppraisalCaseController caseController;

    [SerializeField]
    private ItemInspectionViewer inspectionViewer;

    [Header("鑑定記録UI")]
    [SerializeField]
    private TMP_Text recordText;

    public enum EvidenceSource
    {
        Visual,
        Tool
    }

    public sealed class EvidenceEntry
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public EvidenceSource Source { get; }

        public EvidenceEntry(
            string id,
            string title,
            string description,
            EvidenceSource source)
        {
            Id = id;
            Title = title;
            Description = description;
            Source = source;
        }
    }

    private readonly List<EvidenceEntry> entries =
        new List<EvidenceEntry>();

    private readonly HashSet<string> registeredIds =
        new HashSet<string>();

    private CsvAppraisalCase currentCase;

    public IReadOnlyList<EvidenceEntry> Entries =>
        entries.AsReadOnly();

    public event Action EvidenceChanged;

    private void OnEnable()
    {
        if (caseController == null ||
            inspectionViewer == null)
        {
            Debug.LogError(
                "EvidenceJournalの参照が未設定です。",
                this);

            return;
        }

        caseController.CaseChanged += HandleCaseChanged;
        inspectionViewer.EvidenceFound += HandleVisualEvidence;

        if (!ReferenceEquals(
                currentCase,
                caseController.CurrentCase))
        {
            HandleCaseChanged(caseController.CurrentCase);
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (caseController != null)
        {
            caseController.CaseChanged -= HandleCaseChanged;
        }

        if (inspectionViewer != null)
        {
            inspectionViewer.EvidenceFound -= HandleVisualEvidence;
        }
    }

    private void HandleCaseChanged(CsvAppraisalCase nextCase)
    {
        currentCase = nextCase;

        entries.Clear();
        registeredIds.Clear();

        RefreshUI();

        EvidenceChanged?.Invoke();
    }

    private void HandleVisualEvidence(
        InspectionItemData.Spot spot)
    {
        if (spot == null)
            return;

        TryAddEvidence(
            spot.evidenceId,
            spot.title,
            spot.note,
            EvidenceSource.Visual);
    }

    public bool AddToolEvidence(
        string evidenceId,
        string title,
        string description)
    {
        return TryAddEvidence(
            evidenceId,
            title,
            description,
            EvidenceSource.Tool);
    }

    private bool TryAddEvidence(
        string evidenceId,
        string title,
        string description,
        EvidenceSource source)
    {
        if (currentCase == null ||
            string.IsNullOrWhiteSpace(evidenceId))
        {
            return false;
        }

        // 外観の証拠と機材の証拠を区別する
        string prefix =
            source == EvidenceSource.Visual
                ? "visual:"
                : "tool:";

        string key = prefix + evidenceId;

        // 同じ証拠の重複登録を防止
        if (!registeredIds.Add(key))
            return false;

        EvidenceEntry entry =
            new EvidenceEntry(
                key,
                title,
                description,
                source);

        entries.Add(entry);

        RefreshUI();

        EvidenceChanged?.Invoke();

        return true;
    }

    public bool HasEvidence(string id)
    {
        return registeredIds.Contains(id);
    }

    private void RefreshUI()
    {
        if (recordText == null)
            return;

        if (entries.Count == 0)
        {
            recordText.text =
                "まだ鑑定情報がありません。";

            return;
        }

        StringBuilder builder =
            new StringBuilder();

        for (int i = 0; i < entries.Count; i++)
        {
            EvidenceEntry entry = entries[i];

            string sourceName =
                entry.Source == EvidenceSource.Visual
                    ? "外観調査"
                    : "機材調査";

            builder.AppendLine(
                $"{i + 1}. {entry.Title}");

            builder.AppendLine(
                $"分類：{sourceName}");

            builder.AppendLine(
                entry.Description);

            builder.AppendLine();
        }

        recordText.text = builder.ToString();
    }
}
