using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// メニュー「Tools > 鑑定屋 > 第2段階のサンプルウィンドウを作成」。
/// ヒエラルキーで Canvas を選択してから実行すると、その Canvas に
///   ・WindowToolbar（ウィンドウを開くボタン列）
///   ・WindowLayer（ウィンドウ置き場・最前面）＋ WindowManager
///   ・サンプルウィンドウ4枚（ニュース／マニュアル／会話ログ／設定）
/// を作り、シーン内の MainViewController を自動で接続する。
/// </summary>
public static class Stage2WindowBuilder
{
    private static readonly Color WindowColor = new Color(0.17f, 0.17f, 0.16f, 0.96f);
    private static readonly Color TitleColor = new Color(0.27f, 0.27f, 0.25f, 1f);
    private static readonly Color ButtonColor = new Color(0f, 0f, 0f, 0.6f);

    [MenuItem("Tools/鑑定屋/第2段階のサンプルウィンドウを作成")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("鑑定屋", "Play モードを終了してから実行してください。", "OK");
            return;
        }

        Canvas canvas = FindTargetCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("鑑定屋", "Canvas が見つかりません。ヒエラルキーで Canvas を選択してから実行してください。", "OK");
            return;
        }

        Transform root = canvas.transform;

        // 既存の空の WindowLayer だけ再利用する。作成済みのUIは上書きしない。
        Transform existingLayer = null;
        int layerCount = 0;
        foreach (Transform child in root)
        {
            if (child.name == "WindowLayer")
            {
                existingLayer = child;
                layerCount++;
            }
        }

        if (layerCount > 1 || root.Find("WindowToolbar") != null ||
            (existingLayer != null && (!(existingLayer is RectTransform)
                || existingLayer.childCount > 0 || existingLayer.GetComponent<WindowManager>() != null)) ||
            root.GetComponentsInChildren<WindowManager>(true).Length > 0)
        {
            EditorUtility.DisplayDialog("鑑定屋",
                "既存の WindowToolbar／WindowLayer／WindowManager が見つかりました。二重生成を防ぐため中止します。既存のUIをそのまま使ってください。",
                "OK");
            return;
        }

        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog("鑑定屋",
                "TextMeshPro の Essentials をインポートし、TMP Settings の Default Font Asset を設定してから実行してください。",
                "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Stage2");

        // ---- ツールバー（右上） ----
        var toolbar = CreateRect("WindowToolbar", root);
        Undo.RegisterCreatedObjectUndo(toolbar.gameObject, "Build Stage2");
        Place(toolbar, new Vector2(1f, 1f), new Vector2(-16, -16), new Vector2(760, 56), new Vector2(1f, 1f));
        var hlg = toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8;
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        // ---- ウィンドウレイヤー（最前面） ----
        var layer = existingLayer as RectTransform;
        if (layer == null)
        {
            layer = CreateRect("WindowLayer", root);
            Undo.RegisterCreatedObjectUndo(layer.gameObject, "Build Stage2");
        }
        else
        {
            Undo.RecordObject(layer, "Build Stage2");
            Undo.RecordObject(layer.gameObject, "Build Stage2");
            layer.gameObject.SetActive(true);
        }

        Stretch(layer);
        layer.pivot = new Vector2(0.5f, 0.5f);
        layer.localScale = Vector3.one;
        layer.localRotation = Quaternion.identity;
        layer.SetAsLastSibling();

        // 空のレイヤーの Image が全面を覆って操作を遮らないようにする。
        var layerGraphic = layer.GetComponent<Graphic>();
        if (layerGraphic != null)
        {
            Undo.RecordObject(layerGraphic, "Build Stage2");
            layerGraphic.enabled = false;
            layerGraphic.raycastTarget = false;
        }

        var manager = Undo.AddComponent<WindowManager>(layer.gameObject);
        var mso = new SerializedObject(manager);
        mso.FindProperty("windowLayer").objectReferenceValue = layer;
        mso.FindProperty("mainView").objectReferenceValue = FindMainView(canvas);
        mso.ApplyModifiedPropertiesWithoutUndo();

        // ---- サンプルウィンドウ ----
        CreateWindow(layer, toolbar, manager, "news", "ネット・ニュース", WindowTimeMode.Running, true,
            new Vector2(-480, 120), new Vector2(560, 380), "相場・盗難品情報などを表示する予定（仮）");
        CreateWindow(layer, toolbar, manager, "manual", "鑑定マニュアル", WindowTimeMode.Running, true,
            new Vector2(0, 60), new Vector2(560, 420), "ブランド別の真贋ポイント（仮）");
        CreateWindow(layer, toolbar, manager, "log", "会話ログ", WindowTimeMode.Running, true,
            new Vector2(480, 0), new Vector2(480, 460), "客の発言履歴（仮）");
        CreateWindow(layer, toolbar, manager, "settings", "設定", WindowTimeMode.Paused, false,
            new Vector2(0, 0), new Vector2(520, 340), "開いている間は時間が止まる（仮）\n固定ピンは使えない");

        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = layer.gameObject;
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("[鑑定屋] 第2段階のサンプルウィンドウを作成しました。右上のボタンで開き、タイトルバーをドラッグして動かせます。");
    }

    // ---------- 組み立て ----------

    private static void CreateWindow(
        RectTransform layer, RectTransform toolbar, WindowManager manager,
        string id, string title, WindowTimeMode mode, bool canPin,
        Vector2 position, Vector2 size, string body)
    {
        // 本体
        var win = CreatePanel("Window_" + id, layer, WindowColor);
        Undo.RegisterCreatedObjectUndo(win.gameObject, "Build Stage2");
        Place(win, new Vector2(0.5f, 0.5f), position, size, new Vector2(0.5f, 0.5f));

        // タイトルバー（ドラッグ部分）
        var bar = CreatePanel("TitleBar", win, TitleColor);
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.sizeDelta = new Vector2(0f, 48f);
        bar.anchoredPosition = Vector2.zero;
        // ボタンと重ならない範囲のみドラッグ可能にする。
        var drag = CreatePanel("DragArea", bar, Color.clear);
        Stretch(drag);
        drag.offsetMax = new Vector2(-160, 0);
        var handle = drag.gameObject.AddComponent<WindowDragHandle>();

        var titleText = CreateText("Title", drag, title, 24, TextAlignmentOptions.Left);
        var trt = (RectTransform)titleText.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(16, 0);
        trt.offsetMax = Vector2.zero;

        // 閉じるボタン
        var close = CreateButton("CloseButton", bar, "×", 28, new Color(0.6f, 0.2f, 0.2f, 1f));
        Place((RectTransform)close.transform, new Vector2(1f, 0.5f), new Vector2(-8, 0), new Vector2(40, 36), new Vector2(1f, 0.5f));

        // 固定ピン
        var pin = CreateToggle("PinToggle", bar, "固定");
        Place((RectTransform)pin.transform, new Vector2(1f, 0.5f), new Vector2(-56, 0), new Vector2(92, 36), new Vector2(1f, 0.5f));

        // 本文
        var bodyText = CreateText("Body", win, body, 22, TextAlignmentOptions.TopLeft);
        var brt = (RectTransform)bodyText.transform;
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(20, 20);
        brt.offsetMax = new Vector2(-20, -64);
        bodyText.color = new Color(0.83f, 0.82f, 0.78f);

        // GameWindow
        var gw = win.gameObject.AddComponent<GameWindow>();
        var so = new SerializedObject(gw);
        so.FindProperty("windowId").stringValue = id;
        so.FindProperty("timeMode").enumValueIndex = (int)mode;
        so.FindProperty("canPin").boolValue = canPin;
        so.FindProperty("dragHandle").objectReferenceValue = handle;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("pinToggle").objectReferenceValue = pin;
        so.ApplyModifiedPropertiesWithoutUndo();

        var hso = new SerializedObject(handle);
        hso.FindProperty("window").objectReferenceValue = gw;
        hso.ApplyModifiedPropertiesWithoutUndo();

        win.gameObject.SetActive(false);

        // ツールバーのボタン → manager.Toggle(id)
        var openButton = CreateButton("Open_" + id, toolbar, title, 20, ButtonColor);
        var le = openButton.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 170;
        UnityEventTools.AddStringPersistentListener(openButton.onClick, manager.Toggle, id);
    }

    // ---------- 共通部品 ----------

    private static Canvas FindTargetCanvas()
    {
        if (Selection.activeGameObject != null)
        {
            var c = Selection.activeGameObject.GetComponentInParent<Canvas>();
            if (c != null)
                return c.rootCanvas;
        }
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<Canvas>();
#else
        return Object.FindObjectOfType<Canvas>();
#endif
    }

    private static MainViewController FindMainView(Canvas canvas)
    {
        var mv = canvas.GetComponentInChildren<MainViewController>(true);
        if (mv == null)
        {
            foreach (var root in canvas.gameObject.scene.GetRootGameObjects())
            {
                mv = root.GetComponentInChildren<MainViewController>(true);
                if (mv != null)
                    break;
            }
        }

        if (mv == null)
            Debug.LogWarning("[鑑定屋] MainViewController が見つかりません。WindowManager の Main View に手動で設定してください。");
        return mv;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static RectTransform CreatePanel(string name, Transform parent, Color color)
    {
        var rt = CreateRect(name, parent);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string text, int size, TextAlignmentOptions align)
    {
        var rt = CreateRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    private static Button CreateButton(string name, Transform parent, string label, int fontSize, Color color)
    {
        var rt = CreatePanel(name, parent, color);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = rt.GetComponent<Image>();
        var t = CreateText("Text", rt, label, fontSize, TextAlignmentOptions.Center);
        Stretch((RectTransform)t.transform);
        return button;
    }

    private static Toggle CreateToggle(string name, Transform parent, string label)
    {
        // ラベル部分も含め、トグル全体をクリック可能にする。
        var rt = CreatePanel(name, parent, Color.clear);
        var toggle = rt.gameObject.AddComponent<Toggle>();

        var bg = CreatePanel("Background", rt, new Color(1f, 1f, 1f, 0.15f));
        Place(bg, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(28, 28), new Vector2(0f, 0.5f));

        var check = CreatePanel("Checkmark", bg, new Color(0.94f, 0.62f, 0.15f, 1f));
        check.anchorMin = Vector2.zero;
        check.anchorMax = Vector2.one;
        check.offsetMin = new Vector2(5, 5);
        check.offsetMax = new Vector2(-5, -5);

        bg.GetComponent<Image>().raycastTarget = false;
        check.GetComponent<Image>().raycastTarget = false;

        var t = CreateText("Label", rt, label, 20, TextAlignmentOptions.Left);
        var trt = (RectTransform)t.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(34, 0);
        trt.offsetMax = Vector2.zero;

        toggle.targetGraphic = bg.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.isOn = false;
        return toggle;
    }
}
