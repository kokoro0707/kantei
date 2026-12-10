using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ContradictionController : MonoBehaviour
{
    [Header("既存システム")]
    [SerializeField]
    private AppraisalCaseController caseController;

    [SerializeField]
    private ConversationController conversation;

    [SerializeField]
    private EvidenceJournal evidenceJournal;

    [SerializeField]
    private ConversationScreenController conversationScreen;

    [SerializeField]
    private CanvasGroup conversationControls;


    [Header("CSVデータ")]
    [SerializeField]
    private TextAsset contradictionCsv;


    [Header("画面切り替え")]
    [SerializeField]
    private GameObject compactRoot;

    [SerializeField]
    private GameObject questionArea;

    [SerializeField]
    private GameObject challengeArea;

    [SerializeField]
    private Button questionTab;

    [SerializeField]
    private Button challengeTab;


    [Header("選択リスト")]
    [SerializeField]
    private RectTransform listContent;

    [SerializeField]
    private ScrollRect listScroll;

    [SerializeField]
    private Button rowTemplate;


    [Header("操作UI")]
    [SerializeField]
    private TMP_Text stepText;

    [SerializeField]
    private TMP_Text summaryText;

    [SerializeField]
    private Button nextButton;

    [SerializeField]
    private TMP_Text nextButtonText;

    [SerializeField]
    private Button backButton;


    [Header("デザイン設定")]
    [SerializeField]
    private Color selectedStatementColor =
        new Color(0.48f, 0.20f, 0.27f, 1f);

    [SerializeField]
    private Color selectedEvidenceColor =
        new Color(0.20f, 0.36f, 0.38f, 1f);

    [SerializeField]
    private Color activeTabColor =
        new Color(0.48f, 0.20f, 0.27f, 1f);

    [SerializeField]
    private Color inactiveTabColor =
        new Color(0.24f, 0.22f, 0.23f, 1f);


    [Header("指摘失敗時の返答")]
    [SerializeField, TextArea]
    private string failureReply =
        "それと私の説明に何の関係があるんですか？";


    private enum Mode
    {
        Question,
        Statement,
        Evidence,
        Confirm
    }


    private sealed class ContradictionRule
    {
        public string CaseId;
        public string Id;
        public string StatementId;
        public string EvidenceId;
        public string SuccessReply;
    }


    private sealed class SelectableRow
    {
        public string Id;
        public Button Button;
        public Color NormalColor;
    }


    private readonly List<ContradictionRule> rules =
        new List<ContradictionRule>();

    private readonly HashSet<string> resolvedIds =
        new HashSet<string>();

    private readonly List<SelectableRow> rows =
        new List<SelectableRow>();


    private DialogueLogEntry selectedStatement;

    private EvidenceJournal.EvidenceEntry selectedEvidence;

    private Mode currentMode = Mode.Question;

    private int sessionVersion = -1;

    private bool ready;

    private bool subscribed;

    private bool dirty = true;

    private bool wasAvailable;


    public int SuccessCount => resolvedIds.Count;

    public int FailureCount { get; private set; }

    public event Action<string> ContradictionSucceeded;

    public event Action ContradictionFailed;


    // =========================
    // 会話中か確認
    // =========================

    public bool CanChallenge =>
        ready &&
        isActiveAndEnabled &&
        conversationScreen != null &&
        conversationScreen.IsOpen &&
        conversationControls != null &&
        conversationControls.gameObject.activeInHierarchy &&
        conversationControls.interactable &&
        conversationControls.blocksRaycasts &&
        caseController.CurrentCase != null &&
        ReferenceEquals(
            caseController.CurrentCase,
            conversation.CurrentCase);


    // =========================
    // 初期化
    // =========================

    private void Awake()
    {
        if (caseController == null ||
            conversation == null ||
            evidenceJournal == null ||
            conversationScreen == null ||
            conversationControls == null ||
            contradictionCsv == null ||
            compactRoot == null ||
            questionArea == null ||
            challengeArea == null ||
            questionTab == null ||
            challengeTab == null ||
            listContent == null ||
            listScroll == null ||
            rowTemplate == null ||
            stepText == null ||
            summaryText == null ||
            nextButton == null ||
            nextButtonText == null ||
            backButton == null)
        {
            Debug.LogError(
                "ContradictionControllerの参照を確認してください。",
                this);

            return;
        }

        rowTemplate.gameObject.SetActive(false);

        compactRoot.SetActive(false);

        challengeArea.SetActive(false);

        ready = LoadCsv();
    }


    private void OnEnable()
    {
        if (!ready)
            return;

        conversation.StateChanged += MarkDirty;

        evidenceJournal.EvidenceChanged += MarkDirty;

        questionTab.onClick.AddListener(
            OpenQuestionMode);

        challengeTab.onClick.AddListener(
            OpenChallengeMode);

        nextButton.onClick.AddListener(
            NextStep);

        backButton.onClick.AddListener(
            PreviousStep);

        subscribed = true;

        dirty = true;
    }


    private void OnDisable()
    {
        if (!subscribed)
            return;

        conversation.StateChanged -= MarkDirty;

        evidenceJournal.EvidenceChanged -= MarkDirty;

        questionTab.onClick.RemoveListener(
            OpenQuestionMode);

        challengeTab.onClick.RemoveListener(
            OpenChallengeMode);

        nextButton.onClick.RemoveListener(
            NextStep);

        backButton.onClick.RemoveListener(
            PreviousStep);

        subscribed = false;

        ResetMode();

        compactRoot.SetActive(false);

        wasAvailable = false;
    }


    // =========================
    // 毎フレーム確認
    // =========================

    private void LateUpdate()
    {
        if (!ready)
            return;

        SynchronizeSession();

        bool available = CanChallenge;

        // 会話画面から離れた場合
        if (!available)
        {
            if (wasAvailable ||
                currentMode != Mode.Question)
            {
                ResetMode();
            }

            compactRoot.SetActive(false);

            wasAvailable = false;

            return;
        }

        // 会話画面を開いた場合
        if (!wasAvailable)
        {
            wasAvailable = true;

            compactRoot.SetActive(true);

            ResetMode();

            return;
        }

        if (dirty)
        {
            dirty = false;

            ValidateSelections();

            RefreshUI();
        }
    }


    private void SynchronizeSession()
    {
        if (sessionVersion ==
            conversation.SessionVersion)
        {
            return;
        }

        sessionVersion =
            conversation.SessionVersion;

        resolvedIds.Clear();

        FailureCount = 0;

        ResetMode();
    }


    private bool IsCurrentSession()
    {
        return CanChallenge &&
               sessionVersion ==
                   conversation.SessionVersion;
    }


    private void MarkDirty()
    {
        dirty = true;
    }


    // =========================
    // CSV読み込み
    // =========================

    private bool LoadCsv()
    {
        rules.Clear();

        var ids = new HashSet<string>();

        var pairs = new HashSet<string>();

        try
        {
            var csvRows = CsvTable.Read(
                contradictionCsv.text,
                contradictionCsv.name,
                "CaseID",
                "ContradictionID",
                "StatementID",
                "EvidenceID",
                "SuccessReply");

            foreach (var row in csvRows)
            {
                var rule = new ContradictionRule
                {
                    CaseId =
                        row.Required("CaseID"),

                    Id =
                        row.Required("ContradictionID"),

                    StatementId =
                        row.Required("StatementID"),

                    EvidenceId =
                        row.Required("EvidenceID"),

                    SuccessReply =
                        row.Required("SuccessReply")
                };

                string idKey =
                    rule.CaseId + ":" + rule.Id;

                if (!ids.Add(idKey))
                {
                    throw row.Error(
                        "矛盾IDが重複しています：" + idKey);
                }

                string pairKey =
                    rule.CaseId + "|" +
                    rule.StatementId + "|" +
                    rule.EvidenceId;

                if (!pairs.Add(pairKey))
                {
                    throw row.Error(
                        "発言と証拠の組み合わせが重複しています。");
                }

                rules.Add(rule);
            }

            Debug.Log(
                $"矛盾データ読み込み完了：{rules.Count}件",
                this);

            return true;
        }
        catch (FormatException ex)
        {
            rules.Clear();

            Debug.LogError(
                "矛盾CSVエラー：" + ex.Message,
                this);

            return false;
        }
    }


    // =========================
    // モード切り替え
    // =========================

    public void OpenQuestionMode()
    {
        if (!IsCurrentSession())
            return;

        ResetMode();
    }


    public void OpenChallengeMode()
    {
        if (!IsCurrentSession())
            return;

        selectedStatement = null;

        selectedEvidence = null;

        currentMode = Mode.Statement;

        RefreshUI();
    }


    private void ResetMode()
    {
        currentMode = Mode.Question;

        selectedStatement = null;

        selectedEvidence = null;

        RefreshUI();
    }


    // =========================
    // 次の段階
    // =========================

    public void NextStep()
    {
        if (!IsCurrentSession())
            return;

        ValidateSelections();

        switch (currentMode)
        {
            case Mode.Statement:

                if (selectedStatement == null)
                    return;

                currentMode = Mode.Evidence;

                RefreshUI();

                break;


            case Mode.Evidence:

                if (selectedStatement == null ||
                    selectedEvidence == null)
                {
                    return;
                }

                currentMode = Mode.Confirm;

                RefreshUI();

                break;


            case Mode.Confirm:

                SubmitContradiction();

                break;
        }
    }


    // =========================
    // 前の段階
    // =========================

    public void PreviousStep()
    {
        if (!IsCurrentSession())
            return;

        switch (currentMode)
        {
            case Mode.Statement:

                ResetMode();

                break;


            case Mode.Evidence:

                currentMode = Mode.Statement;

                RefreshUI();

                break;


            case Mode.Confirm:

                currentMode = Mode.Evidence;

                RefreshUI();

                break;
        }
    }


    // =========================
    // UI更新
    // =========================

    private void RefreshUI()
    {
        if (!ready)
            return;

        ClearRows();

        bool questionMode =
            currentMode == Mode.Question;

        questionArea.SetActive(questionMode);

        challengeArea.SetActive(!questionMode);

        SetTabColor(
            questionTab,
            questionMode);

        SetTabColor(
            challengeTab,
            !questionMode);

        summaryText.text = string.Empty;

        listScroll.gameObject.SetActive(true);

        if (questionMode)
            return;


        switch (currentMode)
        {
            case Mode.Statement:

                ShowStatements();

                break;


            case Mode.Evidence:

                ShowEvidence();

                break;


            case Mode.Confirm:

                ShowConfirmation();

                break;
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            listContent);

        listScroll.verticalNormalizedPosition = 1f;

        RefreshSelectionColors();
    }


    private void SetTabColor(
        Button button,
        bool active)
    {
        if (button.image == null)
            return;

        button.image.color =
            active
                ? activeTabColor
                : inactiveTabColor;
    }


    // =========================
    // 発言の一覧
    // =========================

    private void ShowStatements()
    {
        stepText.text =
            "1 / 3　発言を選択";

        nextButtonText.text =
            "証拠を選ぶ";

        int count = 0;

        foreach (var entry in conversation.Log)
        {
            if (!entry.IsCustomer ||
                string.IsNullOrEmpty(entry.StatementId))
            {
                continue;
            }

            var captured = entry;

            CreateRow(
                entry.StatementId,
                entry.Text,
                true,
                () => SelectStatement(captured));

            count++;
        }

        if (count == 0)
        {
            CreateRow(
                string.Empty,
                "まだ指摘できる発言がありません。",
                false,
                null);
        }

        nextButton.interactable =
            selectedStatement != null;
    }


    // =========================
    // 証拠の一覧
    // =========================

    private void ShowEvidence()
    {
        stepText.text =
            "2 / 3　証拠を選択";

        nextButtonText.text =
            "確認する";

        foreach (var entry in evidenceJournal.Entries)
        {
            var captured = entry;

            CreateRow(
                entry.Id,
                entry.Title + "\n" +
                entry.Description,
                true,
                () => SelectEvidence(captured));
        }

        if (evidenceJournal.Entries.Count == 0)
        {
            CreateRow(
                string.Empty,
                "まだ証拠がありません。\n商品を鑑定してください。",
                false,
                null);
        }

        nextButton.interactable =
            selectedEvidence != null;
    }


    // =========================
    // 指摘内容の最終確認
    // =========================

    private void ShowConfirmation()
    {
        stepText.text =
            "3 / 3　指摘内容を確認";

        nextButtonText.text =
            "矛盾を指摘する";

        listScroll.gameObject.SetActive(false);

        summaryText.text =
            "【発言】\n" +
            (selectedStatement?.Text ?? "未選択") +
            "\n\n【証拠】\n" +
            (selectedEvidence?.Title ?? "未選択") +
            "\n" +
            (selectedEvidence?.Description ?? "");

        nextButton.interactable =
            selectedStatement != null &&
            selectedEvidence != null;
    }


    // =========================
    // リストのボタン生成
    // =========================

    private void CreateRow(
        string id,
        string label,
        bool selectable,
        Action action)
    {
        Button button =
            Instantiate(
                rowTemplate,
                listContent,
                false);

        button.name =
            "Select_" + id;

        TMP_Text text =
            button.GetComponentInChildren<TMP_Text>(
                true);

        if (text == null)
        {
            Destroy(button.gameObject);

            Debug.LogError(
                "RowTemplateにTMP Textがありません。",
                this);

            return;
        }

        text.text = label;

        text.richText = false;

        button.interactable = selectable;

        if (selectable && action != null)
        {
            button.onClick.AddListener(
                () => action.Invoke());
        }

        rows.Add(
            new SelectableRow
            {
                Id = id,

                Button = button,

                NormalColor =
                    button.image != null
                        ? button.image.color
                        : Color.white
            });

        button.gameObject.SetActive(true);
    }


    private void ClearRows()
    {
        foreach (var row in rows)
        {
            if (row.Button == null)
                continue;

            row.Button.gameObject.SetActive(false);

            Destroy(row.Button.gameObject);
        }

        rows.Clear();
    }


    // =========================
    // 発言選択
    // =========================

    private void SelectStatement(
        DialogueLogEntry entry)
    {
        if (!IsCurrentSession() ||
            currentMode != Mode.Statement ||
            !IsStatementAvailable(entry))
        {
            return;
        }

        if (ReferenceEquals(
                selectedStatement,
                entry))
        {
            selectedStatement = null;
        }
        else
        {
            selectedStatement = entry;
        }

        // 発言を変更したら証拠も選び直す
        selectedEvidence = null;

        nextButton.interactable =
            selectedStatement != null;

        RefreshSelectionColors();
    }


    // =========================
    // 証拠選択
    // =========================

    private void SelectEvidence(
        EvidenceJournal.EvidenceEntry entry)
    {
        if (!IsCurrentSession() ||
            currentMode != Mode.Evidence ||
            !IsEvidenceAvailable(entry))
        {
            return;
        }

        if (ReferenceEquals(
                selectedEvidence,
                entry))
        {
            selectedEvidence = null;
        }
        else
        {
            selectedEvidence = entry;
        }

        nextButton.interactable =
            selectedEvidence != null;

        RefreshSelectionColors();
    }


    // =========================
    // 選択色の更新
    // =========================

    private void RefreshSelectionColors()
    {
        string selectedId =
            currentMode == Mode.Statement
                ? selectedStatement?.StatementId
                : selectedEvidence?.Id;

        Color selectedColor =
            currentMode == Mode.Statement
                ? selectedStatementColor
                : selectedEvidenceColor;

        foreach (var row in rows)
        {
            if (row.Button == null ||
                row.Button.image == null)
            {
                continue;
            }

            bool selected =
                !string.IsNullOrEmpty(selectedId) &&
                row.Id == selectedId;

            row.Button.image.color =
                selected
                    ? selectedColor
                    : row.NormalColor;
        }
    }


    // =========================
    // 矛盾の指摘
    // =========================

    public void SubmitContradiction()
    {
        // UIだけでなく実行処理でも
        // 会話画面以外の指摘を禁止する
        if (!IsCurrentSession() ||
            currentMode != Mode.Confirm ||
            selectedStatement == null ||
            selectedEvidence == null)
        {
            return;
        }

        if (!IsStatementAvailable(
                selectedStatement) ||
            !IsEvidenceAvailable(
                selectedEvidence))
        {
            ResetMode();

            return;
        }

        string caseId =
            caseController.CurrentCase.Id;

        ContradictionRule matched = null;

        foreach (var rule in rules)
        {
            if (rule.CaseId != caseId)
                continue;

            if (rule.StatementId !=
                selectedStatement.StatementId)
            {
                continue;
            }

            if (rule.EvidenceId !=
                selectedEvidence.Id)
            {
                continue;
            }

            matched = rule;

            break;
        }

        string accusation =
            "「" +
            selectedStatement.Text +
            "」という説明と、" +
            selectedEvidence.Title +
            "の結果が矛盾していませんか？";


        if (matched == null)
        {
            // 指摘失敗
            if (conversation.AddContradictionReply(
                    accusation,
                    failureReply))
            {
                FailureCount++;

                ContradictionFailed?.Invoke();
            }
        }
        else if (resolvedIds.Contains(matched.Id))
        {
            // 同じ矛盾を再指摘
            conversation.AddContradictionReply(
                string.Empty,
                "そのことは先ほどお話ししました。");
        }
        else
        {
            // 指摘成功
            if (conversation.AddContradictionReply(
                    accusation,
                    matched.SuccessReply))
            {
                resolvedIds.Add(matched.Id);

                ContradictionSucceeded?.Invoke(
                    matched.Id);
            }
        }

        // 指摘結果は既存の会話欄に表示
        // 質問モードへ戻る
        ResetMode();
    }


    public void ClearSelection()
    {
        if (!ready)
            return;

        ResetMode();
    }


    // =========================
    // 選択内容の有効性確認
    // =========================

    private void ValidateSelections()
    {
        if (selectedStatement != null &&
            !IsStatementAvailable(selectedStatement))
        {
            selectedStatement = null;

            selectedEvidence = null;

            if (currentMode != Mode.Question)
                currentMode = Mode.Statement;
        }

        if (selectedEvidence != null &&
            !IsEvidenceAvailable(selectedEvidence))
        {
            selectedEvidence = null;

            if (currentMode == Mode.Confirm)
                currentMode = Mode.Evidence;
        }
    }


    private bool IsStatementAvailable(
        DialogueLogEntry entry)
    {
        if (entry == null ||
            !entry.IsCustomer ||
            string.IsNullOrEmpty(entry.StatementId))
        {
            return false;
        }

        foreach (var item in conversation.Log)
        {
            if (ReferenceEquals(item, entry))
                return true;
        }

        return false;
    }


    private bool IsEvidenceAvailable(
        EvidenceJournal.EvidenceEntry entry)
    {
        if (entry == null)
            return false;

        foreach (var item in evidenceJournal.Entries)
        {
            if (ReferenceEquals(item, entry))
                return true;
        }

        return false;
    }
}