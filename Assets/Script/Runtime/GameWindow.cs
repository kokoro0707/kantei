using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>ウィンドウを開いている間の時間経過（第9段階で使う）。</summary>
public enum WindowTimeMode
{
    Running = 0, // 時間は進む（ネット・マニュアル・会話ログ・鑑定記録・在庫）
    Paused = 1,  // 時間が止まる（ポーズ・設定・チュートリアル）
}

/// <summary>
/// ゲーム内ウィンドウ1枚分。
/// 開閉・ドラッグ移動・固定ピン・最前面化を担当する。
/// 位置の保存と「画面切り替え時に閉じる」判定は WindowManager が行う。
/// </summary>
[RequireComponent(typeof(RectTransform))]
public sealed class GameWindow : MonoBehaviour, IPointerDownHandler
{
    [Header("識別")]
    [SerializeField]
    private string windowId = "window";

    [Header("挙動")]
    [SerializeField]
    private WindowTimeMode timeMode = WindowTimeMode.Running;

    [Tooltip("固定ピンを使えるか（設定画面などは不可）")]
    [SerializeField]
    private bool canPin = true;

    [Header("部品（任意）")]
    [SerializeField]
    private WindowDragHandle dragHandle;

    [SerializeField]
    private Button closeButton;

    [SerializeField]
    private Toggle pinToggle;

    private WindowManager manager;
    private bool initialized;

    public string Id => windowId;
    public WindowTimeMode TimeMode => timeMode;
    public bool CanPin => canPin;
    public bool IsOpen => gameObject.activeSelf;
    public bool IsPinned { get; private set; }

    public RectTransform WindowRect => (RectTransform)transform;

    /// <summary>WindowManager から最初に1回だけ呼ばれる（非アクティブでも動くよう Awake は使わない）。</summary>
    internal void Initialize(WindowManager owner)
    {
        if (initialized)
            return;

        initialized = true;
        manager = owner;

        if (closeButton != null)
            closeButton.onClick.AddListener(() => manager.Close(this));

        if (pinToggle != null)
        {
            pinToggle.gameObject.SetActive(canPin);
            pinToggle.SetIsOnWithoutNotify(IsPinned);
            pinToggle.onValueChanged.AddListener(SetPinned);
        }

        if (dragHandle != null)
            dragHandle.Bind(this);
    }

    public void SetPinned(bool pinned)
    {
        pinned &= canPin;

        if (IsPinned == pinned)
            return;

        IsPinned = pinned;

        if (pinToggle != null)
            pinToggle.SetIsOnWithoutNotify(pinned);

        if (IsOpen)
            BringToFront();

        if (manager != null)
            manager.NotifyLayoutChanged();
    }

    /// <summary>保存データの反映（開閉状態は変えない）。</summary>
    internal void ApplySaved(Vector2 localPosition, bool pinned)
    {
        // 非表示の間も保存座標をそのまま保持し、開くときに補正する。
        Vector3 current = WindowRect.localPosition;
        WindowRect.localPosition = new Vector3(localPosition.x, localPosition.y, current.z);
        IsPinned = pinned && canPin;

        if (pinToggle != null)
            pinToggle.SetIsOnWithoutNotify(IsPinned);
    }

    internal void SetOpen(bool open)
    {
        if (open)
        {
            gameObject.SetActive(true);
            BringToFront();
            Canvas.ForceUpdateCanvases();
            ClampIntoParent();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    public void BringToFront()
    {
        WindowRect.SetAsLastSibling();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // 背景など、子のボタンに処理されていないクリックで最前面へ
        BringToFront();
    }

    /// <summary>親（WindowLayer）のローカル座標で移動。はみ出さないよう補正する。</summary>
    public void MoveTo(Vector2 localPosition)
    {
        SetLocalPosition(localPosition);
    }

    public void ClampIntoParent()
    {
        SetLocalPosition(WindowRect.localPosition);
    }

    internal void NotifyMoved()
    {
        if (manager != null)
            manager.NotifyLayoutChanged();
    }

    private void SetLocalPosition(Vector2 position)
    {
        Vector2 clamped = ClampToParent(position);
        Vector3 current = WindowRect.localPosition;
        WindowRect.localPosition = new Vector3(clamped.x, clamped.y, current.z);
    }

    private Vector2 ClampToParent(Vector2 position)
    {
        var parent = WindowRect.parent as RectTransform;
        if (parent == null)
            return position;

        UnityEngine.Rect area = parent.rect;
        Vector2 size = WindowRect.rect.size;
        Vector2 pivot = WindowRect.pivot;

        float minX = area.xMin + size.x * pivot.x;
        float maxX = area.xMax - size.x * (1f - pivot.x);
        float minY = area.yMin + size.y * pivot.y;
        float maxY = area.yMax - size.y * (1f - pivot.y);

        // ウィンドウが画面より大きい場合は左上を優先
        position.x = Mathf.Clamp(position.x, minX, Mathf.Max(minX, maxX));
        position.y = Mathf.Clamp(position.y, Mathf.Min(minY, maxY), maxY);

        return position;
    }
}
