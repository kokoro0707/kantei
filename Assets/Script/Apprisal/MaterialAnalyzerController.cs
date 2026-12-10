using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class MaterialAnalyzerController : MonoBehaviour
{
    [Header("既存システム")]
    [SerializeField]
    private AppraisalCaseController caseController;

    [SerializeField]
    private AppraisalToolController toolController;

    [SerializeField]
    private EvidenceJournal evidenceJournal;


    [Header("CSVデータ")]
    [SerializeField]
    private TextAsset toolResultCsv;


    [Header("分析機UI")]
    [SerializeField]
    private TMP_Text displayText;


    [Header("分析設定")]
    [SerializeField, Min(0.1f)]
    private float analysisDuration = 1.5f;


    private sealed class MaterialResult
    {
        public string EvidenceId;
        public string Title;
        public string Result;
    }


    private readonly Dictionary<string, MaterialResult>
        materialResults =
        new Dictionary<string, MaterialResult>();


    private bool ready;

    private bool isAnalyzing;

    private float elapsedTime;

    private MaterialResult currentResult;

    private CsvAppraisalCase analyzingCase;


    public bool IsAnalyzing => isAnalyzing;


    private void Awake()
    {
        if (caseController == null ||
            toolController == null ||
            evidenceJournal == null ||
            toolResultCsv == null ||
            displayText == null)
        {
            Debug.LogError(
                "MaterialAnalyzerControllerの参照が未設定です。",
                this);

            return;
        }

        ready = LoadCsv();

        ShowMessage("待機中");
    }


    private void OnEnable()
    {
        if (caseController != null)
        {
            caseController.CaseChanged +=
                HandleCaseChanged;
        }
    }


    private void OnDisable()
    {
        if (caseController != null)
        {
            caseController.CaseChanged -=
                HandleCaseChanged;
        }

        CancelAnalysis();
    }


    // =========================
    // CSV読み込み
    // =========================

    private bool LoadCsv()
    {
        materialResults.Clear();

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
                string toolId =
                    row.Required("ToolID");

                // 素材分析のデータだけを取得
                if (toolId != "material")
                    continue;

                string itemId =
                    row.Required("ItemID");

                if (materialResults.ContainsKey(itemId))
                {
                    throw row.Error(
                        "素材分析データが重複しています：" +
                        itemId);
                }

                MaterialResult result =
                    new MaterialResult
                    {
                        EvidenceId =
                            row.Required("EvidenceID"),

                        Title =
                            row.Required("Title"),

                        Result =
                            row.Required("Result")
                    };

                materialResults.Add(
                    itemId,
                    result);
            }

            Debug.Log(
                $"素材分析データ読み込み完了：" +
                $"{materialResults.Count}件",
                this);

            return true;
        }
        catch (FormatException ex)
        {
            materialResults.Clear();

            Debug.LogError(
                "素材分析CSVエラー：" +
                ex.Message,
                this);

            return false;
        }
    }


    // =========================
    // 分析開始
    // =========================

    public void StartAnalysis()
    {
        if (!ready ||
            isAnalyzing ||
            !toolController.CanDragProduct)
        {
            return;
        }

        CsvAppraisalCase currentCase =
            caseController.CurrentCase;

        if (currentCase == null)
            return;

        string itemId =
            currentCase.Item.Id;

        if (!materialResults.TryGetValue(
                itemId,
                out var result))
        {
            ShowMessage(
                "分析データなし");

            return;
        }

        currentResult = result;

        analyzingCase = currentCase;

        elapsedTime = 0f;

        isAnalyzing = true;

        ShowMessage(
            "分析中…\n0%");
    }


    // =========================
    // 分析中の処理
    // =========================

    private void Update()
    {
        if (!isAnalyzing)
            return;

        // 鑑定机から離れた場合や
        // 商品が変わった場合は中断
        if (!toolController.CanDragProduct ||
            !ReferenceEquals(
                analyzingCase,
                caseController.CurrentCase))
        {
            CancelAnalysis();

            return;
        }

        elapsedTime += Time.deltaTime;

        float progress =
            Mathf.Clamp01(
                elapsedTime /
                Mathf.Max(0.1f, analysisDuration));

        int percent =
            Mathf.RoundToInt(
                progress * 100f);

        ShowMessage(
            $"分析中…\n{percent}%");

        if (progress >= 1f)
        {
            CompleteAnalysis();
        }
    }


    // =========================
    // 分析完了
    // =========================

    private void CompleteAnalysis()
    {
        if (!isAnalyzing ||
            currentResult == null)
        {
            return;
        }

        MaterialResult result =
            currentResult;

        isAnalyzing = false;

        currentResult = null;

        analyzingCase = null;

        elapsedTime = 0f;

        ShowMessage(
            "分析完了\n" +
            result.Result);

        evidenceJournal.AddToolEvidence(
            result.EvidenceId,
            result.Title,
            result.Result);
    }


    // =========================
    // 分析中断
    // =========================

    public void CancelAnalysis()
    {
        bool wasAnalyzing =
            isAnalyzing;

        isAnalyzing = false;

        elapsedTime = 0f;

        currentResult = null;

        analyzingCase = null;

        if (wasAnalyzing)
        {
            ShowMessage("分析中断");
        }
    }


    // =========================
    // 表示更新
    // =========================

    private void ShowMessage(string message)
    {
        if (displayText != null)
        {
            displayText.text = message;
        }
    }


    // =========================
    // 来店客変更
    // =========================

    private void HandleCaseChanged(
        CsvAppraisalCase nextCase)
    {
        CancelAnalysis();

        ShowMessage("待機中");
    }
}