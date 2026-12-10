using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ItemInspectionViewer : MonoBehaviour
{
    [Header("表示")]

    [SerializeField]
    private GameObject inspectionPanel;

    [SerializeField]
    private Button deskProductButton;

    [SerializeField]
    private RectTransform viewport;

    [SerializeField]
    private RectTransform zoomRoot;

    [SerializeField]
    private Image productImage;

    [SerializeField]
    private AspectRatioFitter imageFitter;

    [SerializeField]
    private Button spotPrefab;

    [SerializeField]
    private TMP_Text viewText;

    [SerializeField]
    private TMP_Text evidenceText;


    [Header("確認用データ")]

    [SerializeField]
    private InspectionItemData initialItem;


    [Header("拡大設定")]

    [SerializeField, Min(1f)]
    private float maxZoom = 3f;

    [SerializeField, Min(0.05f)]
    private float zoomStep = 0.25f;


    private InspectionItemData item;

    private int viewIndex;

    private float zoom = 1f;

    private bool ready;

    private bool hasAssignedItem;

    private bool isDisassembled;


    private readonly List<Button> spotButtons =
        new List<Button>();

    private readonly HashSet<string> evidenceIds =
        new HashSet<string>();


    public event Action<InspectionItemData.Spot>
        EvidenceFound;


    public IReadOnlyCollection<string> DiscoveredIds =>
        evidenceIds;

    public int CurrentViewIndex =>
        viewIndex;

    public bool IsOpen =>
        ready &&
        inspectionPanel.activeInHierarchy;

    public bool IsDisassembled =>
        isDisassembled;

    public bool HasInternalViews =>
        FindInternalView() >= 0;


    private int ViewCount =>
        item != null && item.views != null
            ? item.views.Length
            : 0;


    // =========================
    // 初期化
    // =========================

    private void Awake()
    {
        if (inspectionPanel == null ||
            viewport == null ||
            zoomRoot == null ||
            productImage == null ||
            imageFitter == null ||
            spotPrefab == null)
        {
            Debug.LogError(
                "ItemInspectionViewerの必須参照が未設定です。",
                this);

            return;
        }

        if (inspectionPanel.transform == transform ||
            transform.IsChildOf(
                inspectionPanel.transform))
        {
            Debug.LogError(
                "InspectionControllerはInspectionPanelの外に配置してください。",
                this);

            return;
        }

        if (deskProductButton != null)
        {
            Transform desk =
                deskProductButton.transform;

            if (desk == inspectionPanel.transform ||
                desk.IsChildOf(
                    inspectionPanel.transform) ||
                inspectionPanel.transform.IsChildOf(desk) ||
                transform.IsChildOf(desk))
            {
                Debug.LogWarning(
                    "Desk Product Buttonの設定を確認してください。",
                    this);

                deskProductButton = null;
            }
        }

        ready = true;

        inspectionPanel.SetActive(false);

        if (!hasAssignedItem)
        {
            SetItem(initialItem);
        }
        else
        {
            UpdateDeskProductVisibility();
        }
    }


    // =========================
    // 商品の変更
    // =========================

    public void SetItem(InspectionItemData next)
    {
        hasAssignedItem = true;

        item = next;

        viewIndex = 0;

        // 新しい商品では分解状態をリセット
        isDisassembled = false;

        evidenceIds.Clear();

        int firstView =
            FindFirstVisibleView();

        if (firstView >= 0)
        {
            viewIndex = firstView;
        }

        if (!ready)
            return;

        if (IsOpen)
        {
            if (firstView >= 0)
            {
                RenderView();
            }
            else
            {
                CloseInspection();
            }
        }

        UpdateDeskProductVisibility();
    }


    // =========================
    // 表示可能な視点
    // =========================

    private bool CanSeeView(int index)
    {
        if (index < 0 ||
            index >= ViewCount)
        {
            return false;
        }

        InspectionItemData.View view =
            item.views[index];

        if (view == null ||
            view.sprite == null)
        {
            return false;
        }

        if (view.requiresDisassembly &&
            !isDisassembled)
        {
            return false;
        }

        return true;
    }


    private int FindFirstVisibleView()
    {
        for (int i = 0; i < ViewCount; i++)
        {
            if (CanSeeView(i))
            {
                return i;
            }
        }

        return -1;
    }


    private int GetVisibleViewCount()
    {
        int count = 0;

        for (int i = 0; i < ViewCount; i++)
        {
            if (CanSeeView(i))
            {
                count++;
            }
        }

        return count;
    }


    private int GetVisibleViewNumber()
    {
        int number = 0;

        for (int i = 0; i <= viewIndex; i++)
        {
            if (CanSeeView(i))
            {
                number++;
            }
        }

        return number;
    }


    private int FindInternalView()
    {
        for (int i = 0; i < ViewCount; i++)
        {
            InspectionItemData.View view =
                item.views[i];

            if (view != null &&
                view.sprite != null &&
                view.requiresDisassembly)
            {
                return i;
            }
        }

        return -1;
    }


    // =========================
    // 鑑定画面の開閉
    // =========================

    public void OpenInspection()
    {
        if (!ready ||
            FindFirstVisibleView() < 0)
        {
            return;
        }

        if (IsOpen)
            return;

        if (!CanSeeView(viewIndex))
        {
            viewIndex =
                FindFirstVisibleView();
        }

        inspectionPanel.SetActive(true);

        UpdateDeskProductVisibility();

        RenderView();
    }


    public void CloseInspection()
    {
        if (!ready)
            return;

        ClearSpotButtons();

        inspectionPanel.SetActive(false);

        UpdateDeskProductVisibility();
    }


    private void UpdateDeskProductVisibility()
    {
        if (!ready ||
            deskProductButton == null)
        {
            return;
        }

        bool visible =
            FindFirstVisibleView() >= 0 &&
            !inspectionPanel.activeSelf;

        deskProductButton.gameObject.SetActive(
            visible);
    }


    // =========================
    // 視点切り替え
    // =========================

    public void NextView()
    {
        ChangeView(1);
    }


    public void PreviousView()
    {
        ChangeView(-1);
    }


    private void ChangeView(int direction)
    {
        if (!IsOpen ||
            GetVisibleViewCount() < 2)
        {
            return;
        }

        int nextIndex = viewIndex;

        for (int i = 0; i < ViewCount; i++)
        {
            nextIndex =
                (nextIndex + direction +
                 ViewCount) % ViewCount;

            // 分解前の内部画像は飛ばす
            if (!CanSeeView(nextIndex))
                continue;

            viewIndex = nextIndex;

            RenderView();

            return;
        }
    }


    // =========================
    // 商品画像の表示
    // =========================

    private void RenderView()
    {
        if (!CanSeeView(viewIndex))
            return;

        ClearSpotButtons();

        InspectionItemData.View view =
            item.views[viewIndex];

        if (viewText != null)
        {
            viewText.text =
                $"{view.label}  " +
                $"{GetVisibleViewNumber()}/" +
                $"{GetVisibleViewCount()}";
        }

        if (evidenceText != null)
        {
            evidenceText.text =
                string.Empty;
        }

        productImage.sprite =
            view.sprite;

        productImage.enabled =
            productImage.sprite != null;

        if (productImage.sprite != null)
        {
            Rect spriteRect =
                productImage.sprite.rect;

            imageFitter.aspectRatio =
                spriteRect.width /
                Mathf.Max(1f, spriteRect.height);

            if (view.spots != null)
            {
                foreach (var spot in view.spots)
                {
                    CreateSpot(spot);
                }
            }
        }

        ResetZoom();

        Canvas.ForceUpdateCanvases();
    }


    // =========================
    // 分解工具の処理
    // =========================

    public bool TryDisassembleAt(
        Vector2 screenPosition,
        Camera eventCamera,
        out string message)
    {
        message = string.Empty;

        if (!IsOpen)
            return false;

        if (isDisassembled)
        {
            message =
                "この商品はすでに分解されています。";

            return false;
        }

        int internalIndex =
            FindInternalView();

        if (internalIndex < 0)
        {
            message =
                "この商品は分解できません。";

            return false;
        }

        InspectionItemData.View view =
            item.views[viewIndex];

        if (!view.canDisassembleHere)
        {
            message =
                "この面からは分解できません。";

            return false;
        }

        Rect region =
            view.disassemblyRegion;

        if (!IsValidRegion(region))
        {
            message =
                "分解範囲の設定が不正です。";

            return false;
        }

        if (!TryGetNormalizedPosition(
                screenPosition,
                eventCamera,
                out Vector2 normalized))
        {
            message =
                "商品の分解箇所を指定してください。";

            return false;
        }

        if (!region.Contains(normalized))
        {
            message =
                "ここは分解できる場所ではありません。";

            return false;
        }

        // 内部画像を解放
        isDisassembled = true;

        viewIndex = internalIndex;

        RenderView();

        message =
            "分解に成功しました。\n" +
            "商品の内部を調べてください。";

        return true;
    }


    public bool ShowInternalView()
    {
        if (!IsOpen ||
            !isDisassembled)
        {
            return false;
        }

        int index =
            FindInternalView();

        if (index < 0)
            return false;

        viewIndex = index;

        RenderView();

        return true;
    }


    private bool TryGetNormalizedPosition(
        Vector2 screenPosition,
        Camera eventCamera,
        out Vector2 normalized)
    {
        normalized = Vector2.zero;

        if (!RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                productImage.rectTransform,
                screenPosition,
                eventCamera,
                out Vector2 local))
        {
            return false;
        }

        Rect rect =
            productImage.rectTransform.rect;

        if (rect.width <= 0f ||
            rect.height <= 0f ||
            !rect.Contains(local))
        {
            return false;
        }

        normalized = new Vector2(
            (local.x - rect.xMin) / rect.width,
            (local.y - rect.yMin) / rect.height);

        return true;
    }


    private bool IsValidRegion(Rect region)
    {
        return region.width > 0f &&
               region.height > 0f &&
               region.xMin >= 0f &&
               region.yMin >= 0f &&
               region.xMax <= 1f &&
               region.yMax <= 1f;
    }


    // =========================
    // 調査箇所の生成
    // =========================

    private void CreateSpot(
        InspectionItemData.Spot spot)
    {
        if (spot == null ||
            string.IsNullOrWhiteSpace(
                spot.evidenceId))
        {
            return;
        }

        Rect r = spot.region;

        if (!IsValidRegion(r))
        {
            Debug.LogWarning(
                $"調査箇所 {spot.evidenceId} の範囲が不正です。",
                this);

            return;
        }

        Button button =
            Instantiate(
                spotPrefab,
                productImage.rectTransform);

        RectTransform rt =
            (RectTransform)button.transform;

        rt.anchorMin =
            new Vector2(r.xMin, r.yMin);

        rt.anchorMax =
            new Vector2(r.xMax, r.yMax);

        rt.offsetMin = Vector2.zero;

        rt.offsetMax = Vector2.zero;

        rt.localScale = Vector3.one;

        rt.localRotation =
            Quaternion.identity;

        var navigation =
            button.navigation;

        navigation.mode =
            Navigation.Mode.None;

        button.navigation =
            navigation;

        button.onClick.AddListener(
            () => Discover(spot));

        button.gameObject.SetActive(true);

        spotButtons.Add(button);
    }


    // =========================
    // 証拠の発見
    // =========================

    private void Discover(
        InspectionItemData.Spot spot)
    {
        if (!IsOpen)
            return;

        if (evidenceText != null)
        {
            evidenceText.text =
                string.IsNullOrEmpty(spot.note)
                    ? spot.title
                    : spot.title + "\n" +
                      spot.note;
        }

        if (evidenceIds.Add(
                spot.evidenceId))
        {
            EvidenceFound?.Invoke(spot);
        }
    }


    private void ClearSpotButtons()
    {
        foreach (var button in spotButtons)
        {
            if (button == null)
                continue;

            button.gameObject.SetActive(false);

            Destroy(button.gameObject);
        }

        spotButtons.Clear();
    }


    // =========================
    // 拡大・縮小
    // =========================

    public void ZoomAt(
        float wheel,
        Vector2 point,
        Camera eventCamera)
    {
        if (!IsOpen ||
            productImage.sprite == null ||
            Mathf.Approximately(wheel, 0f))
        {
            return;
        }

        if (!RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                viewport,
                point,
                eventCamera,
                out Vector2 local))
        {
            return;
        }

        float next =
            Mathf.Clamp(
                zoom +
                Mathf.Sign(wheel) * zoomStep,
                1f,
                maxZoom);

        if (Mathf.Approximately(zoom, next))
            return;

        Vector2 origin =
            zoomRoot.anchoredPosition;

        Vector2 cursor =
            local - viewport.rect.center;

        float ratio =
            next / zoom;

        zoomRoot.anchoredPosition =
            cursor -
            (cursor - origin) * ratio;

        zoom = next;

        zoomRoot.localScale =
            Vector3.one * zoom;

        ClampPan();
    }


    // =========================
    // 画像の移動
    // =========================

    public void Pan(Vector2 localDelta)
    {
        if (!IsOpen ||
            zoom <= 1f)
        {
            return;
        }

        zoomRoot.anchoredPosition +=
            localDelta;

        ClampPan();
    }


    public void ResetZoom()
    {
        if (!ready)
            return;

        zoom = 1f;

        zoomRoot.localScale =
            Vector3.one;

        zoomRoot.anchoredPosition =
            Vector2.zero;
    }


    private void ClampPan()
    {
        if (productImage.sprite == null)
            return;

        Vector2 scaled =
            productImage.rectTransform.rect.size *
            zoom;

        Vector2 area =
            viewport.rect.size;

        Vector2 limit =
            Vector2.Max(
                Vector2.zero,
                (scaled - area) * 0.5f);

        Vector2 pos =
            zoomRoot.anchoredPosition;

        zoomRoot.anchoredPosition =
            new Vector2(
                Mathf.Clamp(
                    pos.x,
                    -limit.x,
                    limit.x),

                Mathf.Clamp(
                    pos.y,
                    -limit.y,
                    limit.y));
    }


    private void LateUpdate()
    {
        if (IsOpen)
        {
            ClampPan();
        }
    }
}