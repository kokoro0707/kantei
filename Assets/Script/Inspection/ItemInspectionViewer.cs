using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>商品鑑定の表示・視点・ズーム・発見記録。鑑定画像とはInspectorで接続する。</summary>
public sealed class ItemInspectionViewer : MonoBehaviour
{
    [Header("表示")]
    [SerializeField] private GameObject inspectionPanel;

    [Tooltip("机の上の通常表示の商品ボタン。鑑定中だけ非表示にする（任意）。")]
    [SerializeField] private Button deskProductButton;
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform zoomRoot;
    [SerializeField] private Image productImage;
    [SerializeField] private AspectRatioFitter imageFitter;
    [SerializeField] private Button spotPrefab;
    [SerializeField] private TMP_Text viewText;
    [SerializeField] private TMP_Text evidenceText;

    [Header("確認用データ")]
    [SerializeField] private InspectionItemData initialItem;

    [Header("拡大設定")]
    [SerializeField, Min(1f)] private float maxZoom = 3f;
    [SerializeField, Min(0.05f)] private float zoomStep = 0.25f;

    private InspectionItemData item;
    private int viewIndex;
    private float zoom = 1f;
    private bool ready;
    private bool hasAssignedItem;
    private readonly List<Button> spotButtons = new List<Button>();
    private readonly HashSet<string> evidenceIds = new HashSet<string>();

    /// <summary>新しい証拠を取得した瞬間のみ通知。後の鑑定記録機能で利用する。</summary>
    public event Action<InspectionItemData.Spot> EvidenceFound;
    public IReadOnlyCollection<string> DiscoveredIds => evidenceIds;
    public int CurrentViewIndex => viewIndex;
    public bool IsOpen => ready && inspectionPanel.activeInHierarchy;

    private void Awake()
    {
        if (inspectionPanel == null || viewport == null || zoomRoot == null ||
            productImage == null || imageFitter == null || spotPrefab == null)
        {
            Debug.LogError("ItemInspectionViewer の必須参照を設定してください。", this);
            return;
        }

        if (inspectionPanel.transform == transform ||
            transform.IsChildOf(inspectionPanel.transform))
        {
            Debug.LogError("ItemInspectionViewer は非表示にする InspectionPanel の外に置いてください。", this);
            return;
        }

        // 通常表示の商品は InspectionPanel の外に置く。
        // 誤って制御オブジェクトや鑑定画面の親を指定しても無効化しない。
        if (deskProductButton != null)
        {
            Transform desk = deskProductButton.transform;
            if (desk == inspectionPanel.transform ||
                desk.IsChildOf(inspectionPanel.transform) ||
                inspectionPanel.transform.IsChildOf(desk) ||
                transform.IsChildOf(desk))
            {
                Debug.LogWarning("Desk Product Button は InspectionPanel の外の独立した商品ボタンを指定してください。", this);
                deskProductButton = null;
            }
        }

        ready = true;
        inspectionPanel.SetActive(false);
        // CaseController が非表示中の鑑定画面へ先に商品を渡した場合、上書きしない。
        if (!hasAssignedItem)
            SetItem(initialItem);
        else
            UpdateDeskProductVisibility();
    }

    /// <summary>新しい商品個体を受け取るときに呼ぶ。調査記録をリセットする。</summary>
    public void SetItem(InspectionItemData next)
    {
        hasAssignedItem = true;
        item = next;
        viewIndex = 0;
        evidenceIds.Clear();
        if (!ready) return;

        if (IsOpen)
        {
            if (ViewCount > 0) RenderView();
            else CloseInspection();
        }

        UpdateDeskProductVisibility();
    }

    private int ViewCount => item != null && item.views != null ? item.views.Length : 0;

    public void OpenInspection()
    {
        if (!ready || ViewCount == 0) return;
        if (IsOpen) return;
        inspectionPanel.SetActive(true);
        UpdateDeskProductVisibility();
        RenderView();
    }

    public void CloseInspection()
    {
        if (!ready) return;
        ClearSpotButtons();
        inspectionPanel.SetActive(false);
        UpdateDeskProductVisibility();
    }

    private void UpdateDeskProductVisibility()
    {
        if (!ready || deskProductButton == null) return;

        // 拡大画像と通常表示の商品が机上で二重表示されないよう切り替える。
        deskProductButton.gameObject.SetActive(
            ViewCount > 0 && !inspectionPanel.activeSelf);
    }

    public void NextView() => ChangeView(1);
    public void PreviousView() => ChangeView(-1);

    private void ChangeView(int direction)
    {
        if (!IsOpen || ViewCount < 2) return;
        viewIndex = (viewIndex + direction + ViewCount) % ViewCount;
        RenderView();
    }

    private void RenderView()
    {
        ClearSpotButtons();
        var view = item.views[viewIndex];

        if (viewText != null)
            viewText.text = view == null ? "-" : $"{view.label}  {viewIndex + 1}/{ViewCount}";
        if (evidenceText != null)
            evidenceText.text = string.Empty;

        productImage.sprite = view != null ? view.sprite : null;
        productImage.enabled = productImage.sprite != null;

        if (productImage.sprite != null)
        {
            Rect spriteRect = productImage.sprite.rect;
            imageFitter.aspectRatio = spriteRect.width / Mathf.Max(1f, spriteRect.height);
            if (view.spots != null)
            {
                foreach (var spot in view.spots)
                    CreateSpot(spot);
            }
        }
        else
        {
            Debug.LogWarning("商品視点の画像が未設定です。", this);
        }

        ResetZoom();
        Canvas.ForceUpdateCanvases();
    }

    private void CreateSpot(InspectionItemData.Spot spot)
    {
        if (spot == null || string.IsNullOrWhiteSpace(spot.evidenceId)) return;
        Rect r = spot.region;
        if (r.width <= 0 || r.height <= 0 ||
            r.xMin < 0 || r.yMin < 0 || r.xMax > 1 || r.yMax > 1)
        {
            Debug.LogWarning($"調査箇所 {spot.evidenceId} の範囲が不正です。", this);
            return;
        }

        Button button = Instantiate(spotPrefab, productImage.rectTransform);
        RectTransform rt = (RectTransform)button.transform;
        rt.anchorMin = new Vector2(r.xMin, r.yMin);
        rt.anchorMax = new Vector2(r.xMax, r.yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;

        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(() => Discover(spot));

        button.gameObject.SetActive(true);
        spotButtons.Add(button);
    }

    private void Discover(InspectionItemData.Spot spot)
    {
        if (!IsOpen) return;
        if (evidenceText != null)
            evidenceText.text = string.IsNullOrEmpty(spot.note)
                ? spot.title : spot.title + "\n" + spot.note;

        // 同じ箇所を何回調べても、取得イベントは最初の1回だけ。
        if (evidenceIds.Add(spot.evidenceId))
            EvidenceFound?.Invoke(spot);
    }

    private void ClearSpotButtons()
    {
        foreach (var button in spotButtons)
        {
            if (button == null) continue;
            button.gameObject.SetActive(false);
            Destroy(button.gameObject);
        }
        spotButtons.Clear();
    }

    /// <summary>カーソル付近を中心に拡大縮小する。point は画面座標。</summary>
    public void ZoomAt(float wheel, Vector2 point, Camera eventCamera)
    {
        if (!IsOpen || productImage.sprite == null || Mathf.Approximately(wheel, 0f))
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewport, point, eventCamera, out Vector2 local))
            return;

        float next = Mathf.Clamp(zoom + Mathf.Sign(wheel) * zoomStep, 1f, maxZoom);
        if (Mathf.Approximately(zoom, next)) return;

        Vector2 origin = zoomRoot.anchoredPosition;
        Vector2 cursor = local - viewport.rect.center;
        float ratio = next / zoom;
        zoomRoot.anchoredPosition = cursor - (cursor - origin) * ratio;
        zoom = next;
        zoomRoot.localScale = Vector3.one * zoom;
        ClampPan();
    }

    /// <summary>拡大した画像を右ドラッグで移動。</summary>
    public void Pan(Vector2 localDelta)
    {
        if (!IsOpen || zoom <= 1f) return;
        zoomRoot.anchoredPosition += localDelta;
        ClampPan();
    }

    public void ResetZoom()
    {
        if (!ready) return;
        zoom = 1f;
        zoomRoot.localScale = Vector3.one;
        zoomRoot.anchoredPosition = Vector2.zero;
    }

    private void ClampPan()
    {
        if (productImage.sprite == null) return;
        Vector2 scaled = productImage.rectTransform.rect.size * zoom;
        Vector2 area = viewport.rect.size;
        Vector2 limit = Vector2.Max(Vector2.zero, (scaled - area) * 0.5f);
        Vector2 pos = zoomRoot.anchoredPosition;
        zoomRoot.anchoredPosition = new Vector2(
            Mathf.Clamp(pos.x, -limit.x, limit.x),
            Mathf.Clamp(pos.y, -limit.y, limit.y));
    }

    private void LateUpdate()
    {
        if (IsOpen)
            ClampPan();
    }
}
