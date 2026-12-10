using TMPro;
using UnityEngine;

public sealed class DisassemblyToolController :
    MonoBehaviour
{
    [Header("既存システム")]

    [SerializeField]
    private AppraisalCaseController caseController;

    [SerializeField]
    private ItemInspectionViewer inspectionViewer;

    [SerializeField]
    private AppraisalToolController toolController;

    [SerializeField]
    private UVLightController uvController;


    [Header("UI")]

    [SerializeField]
    private GameObject disassemblyTarget;

    [SerializeField]
    private TMP_Text resultText;


    private bool ready;

    private bool isUsingTool;

    private string lastMessage;

    private int lastViewIndex = -1;


    private void Awake()
    {
        if (caseController == null ||
            inspectionViewer == null ||
            toolController == null ||
            uvController == null ||
            disassemblyTarget == null ||
            resultText == null)
        {
            Debug.LogError(
                "DisassemblyToolControllerの参照を確認してください。",
                this);

            return;
        }

        disassemblyTarget.SetActive(false);

        ready = true;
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

        CancelDisassembly();
    }


    // =========================
    // 分解工具を選択
    // =========================

    public void SelectDisassembly()
    {
        if (!ready ||
            !toolController.CanUseDesk)
        {
            return;
        }

        // 他の道具を解除
        uvController.CancelUV();

        toolController.CancelLoupe();

        CancelDisassembly();

        inspectionViewer.OpenInspection();

        if (!inspectionViewer.IsOpen)
            return;

        if (!inspectionViewer.HasInternalViews)
        {
            ShowMessage(
                "この商品は分解できません。");

            return;
        }

        // 分解済みの場合は内部画像へ移動
        if (inspectionViewer.IsDisassembled)
        {
            inspectionViewer.ShowInternalView();

            ShowMessage(
                "すでに分解済みです。\n" +
                "商品の内部を調べてください。");

            return;
        }

        isUsingTool = true;

        lastViewIndex =
            inspectionViewer.CurrentViewIndex;

        disassemblyTarget.SetActive(true);

        disassemblyTarget.transform
            .SetAsLastSibling();

        ShowMessage(
            "分解可能な箇所をクリックしてください。");
    }


    // =========================
    // 分解工具を使用
    // =========================

    public void UseToolAt(
        Vector2 screenPosition,
        Camera eventCamera)
    {
        if (!isUsingTool ||
            !toolController.CanUseDesk ||
            !inspectionViewer.IsOpen)
        {
            CancelDisassembly();

            return;
        }

        bool success =
            inspectionViewer.TryDisassembleAt(
                screenPosition,
                eventCamera,
                out string message);

        if (success)
        {
            // 分解後は透明なクリック判定を解除
            CancelDisassembly();

            // 通常の内部調査ができる状態にする
            if (resultText != null)
            {
                resultText.text = message;
            }

            return;
        }

        ShowMessage(message);
    }


    // =========================
    // 道具の解除
    // =========================

    public void CancelDisassembly()
    {
        isUsingTool = false;

        if (disassemblyTarget != null)
        {
            disassemblyTarget.SetActive(false);
        }

        if (resultText != null &&
            lastMessage != null &&
            resultText.text == lastMessage)
        {
            resultText.text = string.Empty;
        }

        lastMessage = null;
    }


    // =========================
    // 毎フレームの処理
    // =========================

    private void Update()
    {
        if (!isUsingTool)
            return;

        if (!toolController.CanUseDesk ||
            !inspectionViewer.IsOpen)
        {
            CancelDisassembly();

            return;
        }

        int currentViewIndex =
            inspectionViewer.CurrentViewIndex;

        if (lastViewIndex != currentViewIndex)
        {
            lastViewIndex =
                currentViewIndex;

            ShowMessage(
                "分解可能な箇所をクリックしてください。");
        }
    }


    private void ShowMessage(string message)
    {
        lastMessage = message;

        if (resultText != null)
        {
            resultText.text = message;
        }
    }


    private void HandleCaseChanged(
        CsvAppraisalCase nextCase)
    {
        CancelDisassembly();
    }
}