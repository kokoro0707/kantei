using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ゲーム内ウィンドウをまとめて管理する。
/// ・ID指定で開く／閉じる／切り替え（ボタンの OnClick から Toggle("news") のように呼べる）
/// ・画面切り替え開始時に、固定されていないウィンドウを閉じる
/// ・位置と固定状態を PlayerPrefs に保存し、次回も同じ場所に開く
/// ・時間停止タイプのウィンドウが開いているか（第9段階用）
/// </summary>
public sealed class WindowManager : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("ウィンドウを置くレイヤー。Viewport の外（上）に置くと、スライドしても固定ウィンドウが動かない")]
    [SerializeField]
    private RectTransform windowLayer;

    [SerializeField]
    private MainViewController mainView;

    [Tooltip("空なら windowLayer 配下の GameWindow を自動で集める")]
    [SerializeField]
    private List<GameWindow> windows = new List<GameWindow>();

    [Header("保存")]
    [SerializeField]
    private string prefsKey = "WindowLayout.v1";

    public event Action<GameWindow> WindowOpened;
    public event Action<GameWindow> WindowClosed;

    private readonly Dictionary<string, GameWindow> byId = new Dictionary<string, GameWindow>();
    private Vector2 lastLayerSize;
    private bool layoutReady;

    /// <summary>時間停止タイプのウィンドウが1枚でも開いているか。</summary>
    public bool IsTimePaused
    {
        get
        {
            foreach (var w in byId.Values)
            {
                if (w != null && w.gameObject.activeInHierarchy && w.TimeMode == WindowTimeMode.Paused)
                    return true;
            }
            return false;
        }
    }

    private void Awake()
    {
        if (windowLayer == null)
            windowLayer = transform as RectTransform;

        if (windows.Count == 0 && windowLayer != null)
            windowLayer.GetComponentsInChildren(true, windows);

        foreach (var w in windows)
        {
            if (w == null)
                continue;

            if (string.IsNullOrWhiteSpace(w.Id))
            {
                Debug.LogWarning("ウィンドウIDが空です。このウィンドウは登録しません。", w);
                w.SetOpen(false);
                continue;
            }

            if (byId.TryGetValue(w.Id, out var existing))
            {
                Debug.LogWarning($"ウィンドウID「{w.Id}」が重複しています。最初の登録を使用します。", w);
                if (existing != w)
                    w.SetOpen(false);
                continue;
            }

            byId.Add(w.Id, w);
            w.Initialize(this);
            w.SetOpen(false); // 起動時はすべて閉じておく
        }
    }

    private void Start()
    {
        // Awake の時点では Canvas のレイアウトが確定していないことがある。
        Canvas.ForceUpdateCanvases();
        Load();
        layoutReady = true;

        if (windowLayer != null)
            lastLayerSize = windowLayer.rect.size;
    }

    private void OnEnable()
    {
        if (mainView != null)
            mainView.TransitionStarted += HandleTransitionStarted;
        else
            Debug.LogWarning("MainViewController が未設定です。画面切り替え時の自動クローズは無効です。", this);
    }

    private void OnDisable()
    {
        if (mainView != null)
            mainView.TransitionStarted -= HandleTransitionStarted;
    }

    private void LateUpdate()
    {
        // 解像度が変わったら、開いているウィンドウを画面内に収め直す
        if (!layoutReady || windowLayer == null)
            return;

        Vector2 size = windowLayer.rect.size;
        if (size == lastLayerSize)
            return;

        lastLayerSize = size;
        foreach (var w in byId.Values)
        {
            if (w != null && w.IsOpen)
                w.ClampIntoParent();
        }
    }

    private void OnApplicationQuit()
    {
        NotifyLayoutChanged();
    }

    // ---------- 公開API（ボタンの OnClick から呼べる） ----------

    public void Open(string id)
    {
        if (TryGet(id, out var w))
            Open(w);
    }

    public void Close(string id)
    {
        if (TryGet(id, out var w))
            Close(w);
    }

    public void Toggle(string id)
    {
        if (!TryGet(id, out var w))
            return;

        if (w.IsOpen)
            Close(w);
        else
            Open(w);
    }

    public void CloseAllUnpinned()
    {
        foreach (var w in byId.Values)
        {
            if (w != null && w.IsOpen && !w.IsPinned)
                Close(w);
        }
    }

    public void Open(GameWindow w)
    {
        if (!layoutReady || !Owns(w) || (mainView != null && mainView.IsTransitioning))
            return;

        if (w.IsOpen)
        {
            w.BringToFront();
            return;
        }

        w.SetOpen(true);
        WindowOpened?.Invoke(w);
    }

    public void Close(GameWindow w)
    {
        if (!Owns(w) || !w.IsOpen)
            return;

        w.SetOpen(false);
        NotifyLayoutChanged();
        WindowClosed?.Invoke(w);
    }

    public bool TryGet(string id, out GameWindow window)
    {
        if (!string.IsNullOrEmpty(id) && byId.TryGetValue(id, out window) && window != null)
            return true;

        window = null;
        Debug.LogWarning($"ウィンドウID「{id}」が見つかりません。", this);
        return false;
    }

    // ---------- 内部 ----------

    private bool Owns(GameWindow w)
    {
        return w != null && !string.IsNullOrEmpty(w.Id)
            && byId.TryGetValue(w.Id, out var registered) && registered == w;
    }

    private void HandleTransitionStarted(bool toAppraisal)
    {
        // 確定仕様：画面切り替え時は「固定されたウィンドウのみ維持」
        CloseAllUnpinned();
    }

    internal void NotifyLayoutChanged()
    {
        if (!layoutReady)
            return;

        Save();
        PlayerPrefs.Save();
    }

    [Serializable]
    private class Entry
    {
        public string id;
        public float x;
        public float y;
        public bool pinned;
    }

    [Serializable]
    private class Layout
    {
        public List<Entry> entries = new List<Entry>();
    }

    private void Save()
    {
        var layout = new Layout();
        foreach (var w in byId.Values)
        {
            if (w == null)
                continue;

            Vector3 p = w.WindowRect.localPosition;
            layout.entries.Add(new Entry { id = w.Id, x = p.x, y = p.y, pinned = w.IsPinned });
        }

        PlayerPrefs.SetString(prefsKey, JsonUtility.ToJson(layout));
    }

    private void Load()
    {
        string json = PlayerPrefs.GetString(prefsKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return;

        Layout layout;
        try
        {
            layout = JsonUtility.FromJson<Layout>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"ウィンドウ配置の読み込みに失敗しました：{e.Message}", this);
            return;
        }

        if (layout?.entries == null)
            return;

        foreach (var e in layout.entries)
        {
            if (e == null || string.IsNullOrWhiteSpace(e.id)
                || float.IsNaN(e.x) || float.IsInfinity(e.x)
                || float.IsNaN(e.y) || float.IsInfinity(e.y))
                continue;

            if (byId.TryGetValue(e.id, out var w) && w != null)
                w.ApplySaved(new Vector2(e.x, e.y), e.pinned);
        }
    }

    /// <summary>保存済みの配置を消す（デバッグ用：インスペクターの右クリックメニュー）。</summary>
    [ContextMenu("保存済みのウィンドウ配置を削除")]
    private void ClearSavedLayout()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("配置の削除は Play モードを終了してから実行してください。", this);
            return;
        }

        PlayerPrefs.DeleteKey(prefsKey);
        PlayerPrefs.Save();
        Debug.Log("ウィンドウ配置の保存データを削除しました。");
    }
}
