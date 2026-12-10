using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class AppraisalToolController : MonoBehaviour
{
    [Header("既存システム")]
    [SerializeField]
    private AppraisalCaseController caseController;

    [SerializeField]
    private ItemInspectionViewer inspectionViewer;

    [SerializeField]
    private MainViewController mainView;

    [SerializeField]
    private EvidenceJournal evidenceJournal;

    [Header("機材データ")]
    [SerializeField]
    private TextAsset toolResultCsv;

    [Header("ルーペ")]
    [SerializeField]
    private GameObject loupeTarget;

    [SerializeField, Min(1)]
    private int loupeZoomSteps = 4;

    [Header("測定結果の表示")]
    [SerializeField]
    private TMP_Text toolResultText;

    [Header("重量計の表示")]
    [SerializeField]
    private TMP_Text scaleDisplayText;

    private sealed class ToolResult
    {
        public string EvidenceId;
        public string Title;
        public string Result;
    }

    private readonly Dictionary<
        string, Dictionary<string, ToolResult>>
        results =
            new Dictionary<
                string, Dictionary<string, ToolResult>>();

    private bool dataLoaded;

    public CsvAppraisalCase CurrentCase =>
        caseController != null
            ? caseController.CurrentCase
            : null;

    public bool CanUseDesk =>
        CurrentCase != null &&
        mainView != null &&
        mainView.IsAppraisalShown &&
        !mainView.IsTransitioning;

    public bool CanDragProduct =>
        CanUseDesk &&
        inspectionViewer != null &&
        !inspectionViewer.IsOpen;

    private void Awake()
    {
        LoadToolResults();

        CancelLoupe();

        if (scaleDisplayText != null)
            scaleDisplayText.text = "0 g";
    }

    private void OnEnable()
    {
        if (caseController != null)
        {
            caseController.CaseChanged += HandleCaseChanged;
        }

        if (mainView != null)
        {
            mainView.TransitionStarted += HandleTransition;
        }
    }

    private void OnDisable()
    {
        if (caseController != null)
        {
            caseController.CaseChanged -= HandleCaseChanged;
        }

        if (mainView != null)
        {
            mainView.TransitionStarted -= HandleTransition;
        }

        CancelLoupe();
    }

    private void Update()
    {
        if (loupeTarget == null ||
            !loupeTarget.activeSelf)
        {
            return;
        }

        if (!CanUseDesk ||
            inspectionViewer == null ||
            !inspectionViewer.IsOpen)
        {
            CancelLoupe();
        }
    }

    private void LoadToolResults()
    {
        results.Clear();
        dataLoaded = false;

        if (toolResultCsv == null)
        {
            Debug.LogError(
                "ToolResult.csvが未設定です。",
                this);

            return;
        }

        try
        {
            var rows = CsvTable.Read(
                toolResultCsv.text,
                toolResultCsv.name,
                "ItemID",
                "ToolID",
                "EvidenceID",
                "Title",
                "Result");

            foreach (var row in rows)
            {
                string itemId =
                    row.Required("ItemID");

                string toolId =
                    row.Required("ToolID");

                if (!results.TryGetValue(
                        itemId,
                        out var tools))
                {
                    tools =
                        new Dictionary<string, ToolResult>();

                    results.Add(itemId, tools);
                }

                if (tools.ContainsKey(toolId))
                {
                    throw row.Error(
                        "機材データが重複しています：" +
                        itemId + " / " + toolId);
                }

                tools.Add(
                    toolId,
                    new ToolResult
                    {
                        EvidenceId =
                            row.Required("EvidenceID"),

                        Title =
                            row.Required("Title"),

                        Result =
                            row.Required("Result")
                    });
            }

            dataLoaded = true;

            Debug.Log(
                "鑑定機材CSVの読み込み完了",
                this);
        }
        catch (FormatException ex)
        {
            results.Clear();

            Debug.LogError(
                "鑑定機材CSVエラー：" +
                ex.Message,
                this);
        }
    }

    // ------------------------
    // ルーペ
    // ------------------------

    public void SelectLoupe()
    {
        if (!CanUseDesk ||
            inspectionViewer == null ||
            loupeTarget == null)
        {
            return;
        }

        inspectionViewer.OpenInspection();

        if (!inspectionViewer.IsOpen)
            return;

        loupeTarget.SetActive(true);

        ShowResult(
            "詳しく調べたい箇所をクリックしてください。");
    }

    public void UseLoupeAt(
        Vector2 screenPosition,
        Camera eventCamera)
    {
        if (!CanUseDesk ||
            inspectionViewer == null ||
            !inspectionViewer.IsOpen ||
            loupeTarget == null ||
            !loupeTarget.activeInHierarchy)
        {
            CancelLoupe();
            return;
        }

        // 既存の商品拡大機能を再利用する
        for (int i = 0; i < loupeZoomSteps; i++)
        {
            inspectionViewer.ZoomAt(
                1f,
                screenPosition,
                eventCamera);
        }

        CancelLoupe();

        ShowResult(
            "拡大した箇所を調べてください。");
    }

    public void CancelLoupe()
    {
        if (loupeTarget != null)
        {
            loupeTarget.SetActive(false);
        }
    }

    // ------------------------
    // 重量計
    // ------------------------

    public void MeasureWeight()
    {
        if (!CanDragProduct)
            return;

        if (evidenceJournal == null)
        {
            Debug.LogError(
                "Evidence Journalが未設定です。",
                this);

            return;
        }

        if (!dataLoaded)
        {
            ShowResult(
                "機材データが読み込まれていません。");

            return;
        }

        string itemId = CurrentCase.Item.Id;

        if (!results.TryGetValue(
                itemId,
                out var tools) ||
            !tools.TryGetValue(
                "scale",
                out var result))
        {
            ShowResult(
                "この商品の重量測定データがありません。");

            if (scaleDisplayText != null)
                scaleDisplayText.text = "---";

            return;
        }

        if (scaleDisplayText != null)
        {
            scaleDisplayText.text = result.Result;
        }

        ShowResult(
            result.Title + "\n" +
            result.Result);

        evidenceJournal.AddToolEvidence(
            result.EvidenceId,
            result.Title,
            result.Result);
    }

    // ------------------------
    // 共通処理
    // ------------------------

    private void HandleCaseChanged(
        CsvAppraisalCase nextCase)
    {
        CancelLoupe();

        if (scaleDisplayText != null)
            scaleDisplayText.text = "0 g";

        ShowResult(string.Empty);
    }

    private void HandleTransition(bool toAppraisal)
    {
        CancelLoupe();
    }

    private void ShowResult(string message)
    {
        if (toolResultText != null)
        {
            toolResultText.text = message;
        }
    }
}