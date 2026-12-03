#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>会話専用画面を追加し、既存の会話ログを再利用する。旧第5段階からの移行にも対応。</summary>
public static class Stage5DialogueBuilder
{
    private const string CsvPath = "Assets/GameData/CSV/Dialogue.csv";
    private static readonly Color PanelColor = new Color32(36, 33, 36, 245);
    private static readonly Color ButtonColor = new Color32(103, 52, 65, 255);
    private static readonly Color TextColor = new Color32(242, 230, 219, 255);

    [MenuItem("Tools/鑑定屋/第5段階の会話専用画面を作成")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Message("Playを停止してください。");
            return;
        }

        GameObject counter = Selection.activeGameObject;
        if (counter == null || counter.name != "CounterPanel" ||
            EditorUtility.IsPersistent(counter) || !counter.scene.IsValid() ||
            !counter.scene.isLoaded || counter.GetComponent<RectTransform>() == null)
        {
            Message("HierarchyでCounterPanelを選択してください。");
            return;
        }
        Canvas canvas = counter.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Message("CounterPanelはCanvasの子に置いてください。");
            return;
        }

        if (counter.transform.Find("ConversationScreen") != null ||
            counter.transform.Find("TalkButton") != null)
        {
            Message("会話専用画面は既にあります。既存UIを保護するため中止します。");
            return;
        }

        var cases = FindInScene<AppraisalCaseController>(counter);
        var mainViews = FindInScene<MainViewController>(counter);
        var controllers = FindInScene<ConversationController>(counter);
        var views = FindInScene<ConversationUI>(counter);
        var screens = FindInScene<ConversationScreenController>(counter);
        if (cases.Count != 1 || mainViews.Count != 1)
        {
            Message("シーン内にAppraisalCaseControllerとMainViewControllerが各1つ必要です。");
            return;
        }
        if (controllers.Count > 1 || views.Count > 1 || screens.Count > 0)
        {
            Message("既存の会話コンポーネントが重複しています。新規作成を中止します。");
            return;
        }
        var existingController = controllers.Count == 1 ? controllers[0] : null;
        var existingUI = views.Count == 1 ? views[0] : null;
        if ((existingController != null && existingController.transform.IsChildOf(counter.transform)) ||
            (existingUI != null && (existingController == null ||
                existingUI.gameObject != existingController.gameObject)))
        {
            Message("既存ConversationControllerとConversationUIを同じ、画面外のオブジェクトに置いてください。");
            return;
        }

        var caseController = cases[0];
        var mainView = mainViews[0];
        var cso = new SerializedObject(caseController);
        var openingProperty = cso.FindProperty("openingLineText");
        var portraitProperty = cso.FindProperty("customerPortrait");
        TMP_Text opening = openingProperty != null ? openingProperty.objectReferenceValue as TMP_Text : null;
        Image portrait = portraitProperty != null ? portraitProperty.objectReferenceValue as Image : null;
        RectTransform dialogue = counter.transform.Find("DialoguePanel") as RectTransform;
        if (opening == null && dialogue != null)
        {
            var t = dialogue.Find("OpeningLineText");
            if (t != null) opening = t.GetComponent<TMP_Text>();
        }
        if (portrait == null)
        {
            var t = counter.transform.Find("CustomerImage");
            if (t != null) portrait = t.GetComponent<Image>();
        }
        if (dialogue == null || opening == null || opening.font == null ||
            !opening.transform.IsChildOf(dialogue) || portrait == null ||
            !portrait.transform.IsChildOf(counter.transform) || portrait.transform.IsChildOf(dialogue))
        {
            Message("既存のCounterPanel/DialoguePanel/OpeningLineText、CustomerImage、日本語TMPフォントを確認してください。");
            return;
        }
        if (PrefabUtility.IsPartOfPrefabInstance(dialogue.gameObject))
        {
            Message("DialoguePanelがPrefabインスタンスの一部で移動できない場合は、シーン側で移動可能な構成にしてください。");
            return;
        }

        // 第2段階のGameWindow.Id == "log"を探す。新規ログウィンドウは作らない。
        GameWindow logWindow = null;
        foreach (var win in canvas.GetComponentsInChildren<GameWindow>(true))
        {
            if (win.Id != "log") continue;
            if (logWindow != null)
            {
                Message("ID log のGameWindowが複数あります。");
                return;
            }
            logWindow = win;
        }
        if (logWindow == null)
        {
            Message("既存のWindowLayer/Window_log（GameWindow ID: log）が見つかりません。第2段階のウィンドウを確認してください。");
            return;
        }

        // 初期Bodyをそのまま再使用。既存ScrollRectがある場合はそれも使用。
        ScrollRect logScroll = null;
        TMP_Text logBody = null;
        foreach (var scroll in logWindow.GetComponentsInChildren<ScrollRect>(true))
        {
            if (scroll.content == null) continue;
            var texts = scroll.content.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length != 1) continue;
            if (logScroll != null)
            {
                Message("会話ログ本文用のScrollRectが複数あります。");
                return;
            }
            logScroll = scroll;
            logBody = texts[0];
        }
        if (logBody == null)
        {
            var body = logWindow.transform.Find("Body");
            logBody = body != null ? body.GetComponent<TMP_Text>() : null;
        }
        if (logBody == null || (logScroll == null && PrefabUtility.IsPartOfPrefabInstance(logBody.gameObject)))
        {
            Message("既存のWindow_log/Body（TMP Text）を確認してください。");
            return;
        }

        // 旧第5段階の質問欄があれば再利用。デザインを残す。
        RectTransform oldQuestion = counter.transform.Find("QuestionPanel") as RectTransform;
        ScrollRect qScroll = null;
        Button template = null;
        if (oldQuestion != null)
        {
            qScroll = oldQuestion.GetComponentInChildren<ScrollRect>(true);
            if (qScroll != null && qScroll.content != null)
            {
                Transform t = qScroll.content.Find("QuestionButtonTemplate");
                if (t != null) template = t.GetComponent<Button>();
            }
            if (qScroll == null || qScroll.content == null || template == null ||
                template.GetComponentInChildren<TMP_Text>(true) == null ||
                PrefabUtility.IsPartOfPrefabInstance(oldQuestion.gameObject))
            {
                Message("旧QuestionPanelのScrollRectとQuestionButtonTemplateを確認してください。");
                return;
            }
        }

        TextAsset csv = AssetDatabase.LoadAssetAtPath<TextAsset>(CsvPath);
        if (csv == null)
        {
            Message("先に " + CsvPath + " を配置してください。");
            return;
        }
        try { DialogueCatalog.Read(csv.text, csv.name); }
        catch (FormatException ex)
        {
            Message("Dialogue.csvの設定を確認してください。\n" + ex.Message);
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Stage5 Conversation Closeup");
        try
        {
            var controller = existingController;
            if (controller == null)
                controller = Undo.AddComponent<ConversationController>(
                    MakeRect("ConversationController", canvas.transform).gameObject);
            var ui = existingUI != null ? existingUI : Undo.AddComponent<ConversationUI>(controller.gameObject);
            var screenController = Undo.AddComponent<ConversationScreenController>(controller.gameObject);
            TMP_FontAsset font = opening.font;

            // 旧第5段階の重複ログは削除せず、非表示にする（Undo可能）。
            foreach (string duplicate in new[] { "ConversationLogButton", "ConversationLogPanel" })
            {
                Transform old = canvas.transform.Find(duplicate);
                if (old != null)
                {
                    Undo.RecordObject(old.gameObject, "Disable redundant dialogue log");
                    old.gameObject.SetActive(false);
                }
            }

            // カウンター側に話すボタン。既存の矢印は変更しない。
            Button talk = MakeButton("TalkButton", counter.transform, "お客さんと話す", font, 27);
            var talkRt = (RectTransform)talk.transform;
            talkRt.anchorMin = talkRt.anchorMax = Vector2.zero;
            talkRt.pivot = Vector2.zero;
            talkRt.anchoredPosition = new Vector2(48, 72);
            talkRt.sizeDelta = new Vector2(300, 78);

            // カウンター内の独立した会話画面。元画面やPCのScene遷移は変更しない。
            Image screen = MakeImage("ConversationScreen", counter.transform,
                new Color32(36, 31, 31, 255), true);
            Anchors(screen.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Undo.AddComponent<RectMask2D>(screen.gameObject);

            Image bg = MakeImage("ConversationBackground", screen.transform, Color.white, false);
            Anchors(bg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var backgroundObject = counter.transform.Find("Background");
            Image sourceBackground = backgroundObject != null ? backgroundObject.GetComponent<Image>() : null;
            if (sourceBackground != null && sourceBackground.sprite != null)
            {
                bg.sprite = sourceBackground.sprite;
                bg.color = sourceBackground.color;
                bg.type = sourceBackground.type;
                bg.preserveAspect = sourceBackground.preserveAspect;
            }
            else bg.color = new Color32(45, 37, 37, 255);

            RectTransform target = MakeRect("CloseupTarget", screen.transform);
            Anchors(target, new Vector2(0.015f, -0.44f),
                new Vector2(0.60f, 1.02f), Vector2.zero, Vector2.zero);

            Image closeup = MakeImage("CloseupCustomerImage", screen.transform, Color.white, false);
            closeup.sprite = portrait.sprite; // 実行時は案件の現在Spriteから更新する。
            closeup.preserveAspect = true;
            Anchors(closeup.rectTransform, new Vector2(0.015f, -0.44f),
                new Vector2(0.60f, 1.02f), Vector2.zero, Vector2.zero);

            RectTransform controls = MakeRect("ConversationControls", screen.transform);
            Anchors(controls, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var controlsGroup = Undo.AddComponent<CanvasGroup>(controls.gameObject);

            // 既存名札・セリフ欄は複製せず移動。CSV参照は同じオブジェクトのまま。
            MovePreservingRect(dialogue, controls);

            RectTransform questionPanel;
            if (oldQuestion != null)
            {
                questionPanel = oldQuestion;
                MovePreservingRect(questionPanel, controls);
            }
            else
            {
                questionPanel = MakeImage("QuestionPanel", controls, PanelColor, false).rectTransform;
                var title = MakeText("Title", questionPanel, "質問する", 28, font, TextAlignmentOptions.Left);
                Anchors(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(18, -52), new Vector2(-18, -5));
                qScroll = MakeScroll("QuestionScroll", questionPanel, 58);
                template = MakeButton("QuestionButtonTemplate", qScroll.content, "質問", font, 26);
                var elem = Undo.AddComponent<LayoutElement>(template.gameObject);
                elem.preferredHeight = 78;
                var label = template.GetComponentInChildren<TMP_Text>(true);
                label.enableAutoSizing = true;
                label.fontSizeMin = 18;
                label.fontSizeMax = 26;
            }
            Undo.RecordObject(questionPanel, "Place question panel");
            Anchors(questionPanel, new Vector2(0.60f, 0.32f),
                new Vector2(0.98f, 0.83f), Vector2.zero, Vector2.zero);
            Undo.RecordObject(template.gameObject, "Hide question template");
            template.gameObject.SetActive(false);

            Button close = MakeButton("CloseConversationButton", controls, "カウンターへ戻る", font, 24);
            var closeRt = (RectTransform)close.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(0, 1);
            closeRt.pivot = new Vector2(0, 1);
            closeRt.anchoredPosition = new Vector2(32, -108);
            closeRt.sizeDelta = new Vector2(260, 58);

            // 既存Window_logにスクロール領域だけ追加。既存BodyのオブジェクトとGameWindowは維持。
            if (logScroll == null)
            {
                logScroll = MakeScroll("LogScroll", logWindow.transform, 64);
                MovePreservingRect(logBody.rectTransform, logScroll.content);
                Undo.RecordObject(logBody.rectTransform, "Layout existing log body");
                logBody.rectTransform.anchorMin = new Vector2(0, 1);
                logBody.rectTransform.anchorMax = new Vector2(1, 1);
                logBody.rectTransform.pivot = new Vector2(0.5f, 1);
                logBody.rectTransform.sizeDelta = Vector2.zero;
                logBody.rectTransform.anchoredPosition = Vector2.zero;
            }
            Undo.RecordObject(logBody, "Configure existing log body");
            logBody.font = font;
            logBody.alignment = TextAlignmentOptions.TopLeft;
            logBody.enableWordWrapping = true;
            logBody.overflowMode = TextOverflowModes.Overflow;
            logBody.richText = false;
            logBody.raycastTarget = false;
            logBody.text = "まだ会話がありません。";

            var c = new SerializedObject(controller);
            SetRef(c, "caseController", caseController);
            SetRef(c, "dialogueCsv", csv);
            c.ApplyModifiedProperties();

            var u = new SerializedObject(ui);
            SetRef(u, "controller", controller);
            SetRef(u, "dialogueText", opening);
            SetRef(u, "questionPanel", questionPanel.gameObject);
            SetRef(u, "questionContent", qScroll.content);
            SetRef(u, "questionTemplate", template);
            SetRef(u, "questionScroll", qScroll);
            SetRef(u, "logPanel", logWindow.gameObject);
            SetRef(u, "logText", logBody);
            SetRef(u, "logScroll", logScroll);
            u.ApplyModifiedProperties();

            var s = new SerializedObject(screenController);
            SetRef(s, "mainView", mainView);
            SetRef(s, "caseController", caseController);
            SetRef(s, "sourcePortrait", portrait);
            SetRef(s, "conversationScreen", screen.rectTransform);
            SetRef(s, "closeupPortrait", closeup);
            SetRef(s, "closeupTarget", target);
            SetRef(s, "backgroundVisual", bg.rectTransform);
            SetRef(s, "conversationControls", controlsGroup);
            SetRef(s, "talkButton", talk);
            s.ApplyModifiedProperties();

            Link(talk, screenController.OpenConversation);
            Link(close, screenController.CloseConversation);
            screen.gameObject.SetActive(false);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(counter.scene);
            Selection.activeGameObject = controller.gameObject;
            Debug.Log("[鑑定屋] 会話専用画面を作成し既存Window_logに接続しました。シーンを保存してPlayしてください。", ui);
        }
        catch (Exception ex)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("会話専用画面の生成に失敗しました。\n" + ex);
        }
    }

    private static List<T> FindInScene<T>(GameObject origin) where T : Component
    {
        var result = new List<T>();
        foreach (var root in origin.scene.GetRootGameObjects())
            result.AddRange(root.GetComponentsInChildren<T>(true));
        return result;
    }

    private static void MovePreservingRect(RectTransform rt, RectTransform parent)
    {
        var anchorMin = rt.anchorMin;
        var anchorMax = rt.anchorMax;
        var pivot = rt.pivot;
        var anchoredPosition = rt.anchoredPosition3D;
        var size = rt.sizeDelta;
        var scale = rt.localScale;
        var rotation = rt.localRotation;
        Undo.SetTransformParent(rt, parent, "Move existing UI into conversation");
        Undo.RecordObject(rt, "Restore existing UI layout");
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition3D = anchoredPosition; rt.sizeDelta = size;
        rt.localScale = scale; rt.localRotation = rotation;
    }

    private static void Message(string message) =>
        EditorUtility.DisplayDialog("鑑定屋", message, "OK");

    private static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "Create Conversation UI");
        var rt = (RectTransform)go.transform;
        rt.localScale = Vector3.one;
        return rt;
    }

    private static Image MakeImage(string name, Transform parent, Color color, bool raycast)
    {
        Image image = Undo.AddComponent<Image>(MakeRect(name, parent).gameObject);
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static TMP_Text MakeText(string name, Transform parent, string content,
        float size, TMP_FontAsset font, TextAlignmentOptions alignment)
    {
        var text = Undo.AddComponent<TextMeshProUGUI>(MakeRect(name, parent).gameObject);
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = TextColor;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private static Button MakeButton(string name, Transform parent, string content,
        TMP_FontAsset font, float size)
    {
        Image image = MakeImage(name, parent, ButtonColor, true);
        Button button = Undo.AddComponent<Button>(image.gameObject);
        button.targetGraphic = image;
        var nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
        var colors = button.colors;
        colors.highlightedColor = new Color32(255, 225, 225, 255);
        colors.pressedColor = new Color32(204, 176, 176, 255);
        colors.disabledColor = new Color32(128, 128, 128, 160);
        button.colors = colors;
        var label = MakeText("Label", image.transform, content, size, font, TextAlignmentOptions.Center);
        Anchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-12, -4));
        return button;
    }

    private static ScrollRect MakeScroll(string name, Transform parent, float top)
    {
        RectTransform root = MakeRect(name, parent);
        Anchors(root, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -top));
        var scroll = Undo.AddComponent<ScrollRect>(root.gameObject);
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 60;

        Image viewport = MakeImage("Viewport", root, Color.clear, true);
        Anchors(viewport.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Undo.AddComponent<RectMask2D>(viewport.gameObject);

        RectTransform content = MakeRect("Content", viewport.transform);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        var layout = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
        layout.padding = new RectOffset(4, 4, 4, 4);
        layout.spacing = 8;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = Undo.AddComponent<ContentSizeFitter>(content.gameObject);
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        return scroll;
    }

    private static void Anchors(RectTransform rt, Vector2 min, Vector2 max,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
    }

    private static void SetRef(SerializedObject target, string field, UnityEngine.Object value)
    {
        var p = target.FindProperty(field);
        if (p == null) throw new InvalidOperationException("参照フィールドがありません: " + field);
        p.objectReferenceValue = value;
    }

    private static void Link(Button button, UnityAction action)
    {
        Undo.RecordObject(button, "Connect Conversation Button");
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }
}
#endif
