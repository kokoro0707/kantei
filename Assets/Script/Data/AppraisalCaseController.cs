using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>CSVの来店案件を既存のカウンター・鑑定UIへ反映する。</summary>
public sealed class AppraisalCaseController : MonoBehaviour
{
    [Header("CSV管理")]
    [SerializeField] private GameDataManager dataManager;

    [Header("既存の鑑定画面")]
    [SerializeField] private ItemInspectionViewer inspectionViewer;
    [SerializeField] private Image deskProductImage;

    [Header("カウンター表示（任意）")]
    [SerializeField] private Image customerPortrait;
    [SerializeField] private TMP_Text customerNameText;
    [SerializeField] private TMP_Text openingLineText;

    private bool ready;
    public int CurrentIndex { get; private set; } = -1;
    public CsvAppraisalCase CurrentCase { get; private set; }
    public event Action<CsvAppraisalCase> CaseChanged;

    private void Start()
    {
        if (dataManager == null || inspectionViewer == null || deskProductImage == null)
        {
            Debug.LogError("AppraisalCaseController の必須参照を設定してください。", this);
            return;
        }

        ready = true;
        ClearCase();
        if (dataManager.TryInitialize())
            SelectCase(0);
    }

    public void SelectCase(int index)
    {
        if (!ready || !dataManager.IsLoaded) return;
        if (index < 0 || index >= dataManager.Cases.Count)
        {
            Debug.LogWarning("来店案件の番号が範囲外です。", this);
            return;
        }
        var next = dataManager.Cases[index];

        // 必要な画像だけ来店時に読み込む。全件を事前ロードしない。
        var inspection = Resources.Load<InspectionItemData>(next.Item.InspectionPath);
        if (!HasViews(inspection))
        {
            Debug.LogError($"案件 {next.Id}: 鑑定データ {next.Item.InspectionPath} が未設定、または画像不備です。", this);
            return;
        }

        Sprite desk = FirstSprite(inspection);
        if (!string.IsNullOrEmpty(next.Item.DeskSpritePath))
        {
            desk = Resources.Load<Sprite>(next.Item.DeskSpritePath);
            if (desk == null)
            {
                Debug.LogError($"案件 {next.Id}: 机上画像 {next.Item.DeskSpritePath} が見つかりません。", this);
                return;
            }
        }

        Sprite portrait = null;
        if (!string.IsNullOrEmpty(next.Customer.PortraitPath))
        {
            portrait = Resources.Load<Sprite>(next.Customer.PortraitPath);
            if (portrait == null)
                Debug.LogWarning($"案件 {next.Id}: 立ち絵 {next.Customer.PortraitPath} が見つかりません。", this);
        }

        // ロードに成功した案件だけ現在の表示へ反映する。
        inspectionViewer.CloseInspection();
        inspectionViewer.SetItem(inspection);
        CurrentIndex = index;
        CurrentCase = next;
        ApplySprite(deskProductImage, desk);
        ApplySprite(customerPortrait, portrait);
        if (customerNameText != null) customerNameText.text = next.Customer.Name;
        if (openingLineText != null) openingLineText.text = next.OpeningLine;
        CaseChanged?.Invoke(next);
    }

    // 動作確認用。売買・営業時間・経営処理はまだ行わない。
    public void NextCase()
    {
        if (!ready || !dataManager.IsLoaded || dataManager.Cases.Count == 0) return;
        SelectCase((CurrentIndex + 1) % dataManager.Cases.Count);
    }

    public void ClearCase()
    {
        if (!ready) return;
        inspectionViewer.CloseInspection();
        inspectionViewer.SetItem(null);
        CurrentIndex = -1;
        CurrentCase = null;
        ApplySprite(deskProductImage, null);
        ApplySprite(customerPortrait, null);
        if (customerNameText != null) customerNameText.text = string.Empty;
        if (openingLineText != null) openingLineText.text = string.Empty;
        CaseChanged?.Invoke(null);
    }

    private static bool HasViews(InspectionItemData data)
    {
        if (data == null || data.views == null || data.views.Length == 0) return false;
        foreach (var view in data.views)
            if (view == null || view.sprite == null) return false;
        return true;
    }

    private static Sprite FirstSprite(InspectionItemData data) => data.views[0].sprite;

    private static void ApplySprite(Image image, Sprite sprite)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.enabled = sprite != null;
    }
}
