using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class OperationTesterController : MonoBehaviour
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

    [Header("動作検査機UI")]
    [SerializeField]
    private TMP_Text displayText;

    [Header("検査設定")]
    [SerializeField, Min(0.1f)]
    private float testDuration = 2f;


    private sealed class OperationResult
    {
        public string EvidenceId;
        public string Title;
        public string Result;
    }


    private readonly Dictionary<string, OperationResult>
        operationResults =
        new Dictionary<string, OperationResult>();

    private bool ready;

    private bool isTesting;

    private float elapsedTime;

    private OperationResult currentResult;

    private CsvAppraisalCase testingCase;


    public bool IsTesting => isTesting;


    // =========================
    // 初期化
    // =========================

    private void Awake()
    {
        if (caseController == null ||
            toolController == null ||
            evidenceJournal == null ||
            toolResultCsv == null ||
            displayText == null)
        {
            Debug.LogError(
                "OperationTesterControllerの参照が未設定です。",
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

        CancelTest();
    }


    // =========================
    // CSV読み込み
    // =========================

    private bool LoadCsv()
    {
        operationResults.Clear();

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

                // 動作検査のデータだけ取得
                if (toolId != "operation")
                    continue;

                string itemId =
                    row.Required("ItemID");

                if (operationResults.ContainsKey(itemId))
                {
                    throw row.Error(
                        "動作検査データが重複しています：" +
                        itemId);
                }

                OperationResult result =
                    new OperationResult
                    {
                        EvidenceId =
                            row.Required("EvidenceID"),

                        Title =
                            row.Required("Title"),

                        Result =
                            row.Required("Result")
                    };

                operationResults.Add(
                    itemId,
                    result);
            }

            Debug.Log(
                $"動作検査データ読み込み完了：" +
                $"{operationResults.Count}件",
                this);

            return true;
        }
        catch (FormatException ex)
        {
            operationResults.Clear();

            Debug.LogError(
                "動作検査CSVエラー：" +
                ex.Message,
                this);

            return false;
        }
    }


    // =========================
    // 検査開始
    // =========================

    public void StartTest()
    {
        if (!ready ||
            isTesting ||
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

        if (!operationResults.TryGetValue(
                itemId,
                out var result))
        {
            ShowMessage(
                "検査不可\n対象データなし");

            return;
        }

        currentResult = result;

        testingCase = currentCase;

        elapsedTime = 0f;

        isTesting = true;

        ShowMessage("検査中…\n0%");
    }


    // =========================
    // 検査中
    // =========================

    private void Update()
    {
        if (!isTesting)
            return;

        // 商品が変わった場合や
        // 鑑定画面から離れた場合は中断する
        if (!toolController.CanDragProduct ||
            !ReferenceEquals(
                testingCase,
                caseController.CurrentCase))
        {
            CancelTest();

            return;
        }

        elapsedTime += Time.deltaTime;

        float progress =
            Mathf.Clamp01(
                elapsedTime /
                Mathf.Max(0.1f, testDuration));

        int percent =
            Mathf.RoundToInt(
                progress * 100f);

        ShowMessage(
            $"検査中…\n{percent}%");

        if (progress >= 1f)
        {
            CompleteTest();
        }
    }


    // =========================
    // 検査完了
    // =========================

    private void CompleteTest()
    {
        if (!isTesting ||
            currentResult == null)
        {
            return;
        }

        OperationResult result =
            currentResult;

        isTesting = false;

        currentResult = null;

        testingCase = null;

        elapsedTime = 0f;

        ShowMessage(
            "検査完了\n" +
            result.Result);

        evidenceJournal.AddToolEvidence(
            result.EvidenceId,
            result.Title,
            result.Result);
    }


    // =========================
    // 検査中断
    // =========================

    public void CancelTest()
    {
        bool wasTesting =
            isTesting;

        isTesting = false;

        currentResult = null;

        testingCase = null;

        elapsedTime = 0f;

        if (wasTesting)
        {
            ShowMessage("検査中断");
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
    // 来店客の変更
    // =========================

    private void HandleCaseChanged(
        CsvAppraisalCase nextCase)
    {
        CancelTest();

        ShowMessage("待機中");
    }
}