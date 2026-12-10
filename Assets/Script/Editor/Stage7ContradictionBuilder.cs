using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public static class Stage7CompactUIBuilder
{
    private static readonly Color PanelColor =
        new Color(0.13f, 0.11f, 0.12f, 0.97f);

    private static readonly Color RowColor =
        new Color(0.25f, 0.22f, 0.23f, 1f);

    private static readonly Color AccentColor =
        new Color(0.48f, 0.20f, 0.27f, 1f);


    [MenuItem("Tools/鑑定屋/第7段階のコンパクトUIに変更")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Message("Playモードを終了してください。");

            return;
        }

        GameObject selected =
            Selection.activeGameObject;

        Canvas canvas =
            selected != null
                ? selected.GetComponentInParent<Canvas>(true)
                : null;

        if (canvas == null)
        {
            Message("HierarchyでCanvasを選択してください。");

            return;
        }

        canvas = canvas.rootCanvas;

        Scene scene = canvas.gameObject.scene;


        // =========================
        // 既存システムの取得
        // =========================

        var caseController =
            FindInScene<AppraisalCaseController>(scene);

        var conversation =
            FindInScene<ConversationController>(scene);

        var conversationUI =
            FindInScene<ConversationUI>(scene);

        var screenController =
            FindInScene<ConversationScreenController>(scene);

        var journal =
            FindInScene<EvidenceJournal>(scene);

        var controller =
            FindInScene<ContradictionController>(scene);

        if (caseController == null ||
            conversation == null ||
            conversationUI == null ||
            screenController == null ||
            journal == null)
        {
            Message(
                "既存の会話システムと鑑定記録を確認してください。");

            return;
        }


        // =========================
        // 既存UIの参照取得
        // =========================

        GameObject questionPanel =
            GetReference<GameObject>(
                conversationUI,
                "questionPanel");

        ScrollRect questionScroll =
            GetReference<ScrollRect>(
                conversationUI,
                "questionScroll");

        CanvasGroup conversationControls =
            GetReference<CanvasGroup>(
                screenController,
                "conversationControls");

        TMP_Text oldLogText =
            GetReference<TMP_Text>(
                conversationUI,
                "logText");

        TMP_Text oldEvidenceText =
            GetReference<TMP_Text>(
                journal,
                "recordText");


        if (questionPanel == null ||
            questionScroll == null ||
            conversationControls == null ||
            oldLogText == null ||
            oldEvidenceText == null)
        {
            Message(
                "既存UIのInspector参照を確認してください。");

            return;
        }

        RectTransform questionRect =
            questionPanel.transform as RectTransform;

        if (questionRect == null ||
            questionRect.parent == null ||
            !questionRect.IsChildOf(
                conversationControls.transform) ||
            !questionScroll.transform.IsChildOf(
                questionRect))
        {
            Message(
                "QuestionPanelの配置を確認してください。");

            return;
        }

        TMP_FontAsset font = oldLogText.font;

        if (font == null)
        {
            Message(
                "会話ログに日本語対応のTMPフォントを設定してください。");

            return;
        }


        // =========================
        // 二重生成防止
        // =========================

        Transform parent =
            questionRect.parent;

        if (parent.Find("CompactContradictionUI") != null)
        {
            Message(
                "コンパクトUIは既に生成されています。\n" +
                "デザインを維持するため再生成しません。");

            return;
        }


        TextAsset csv =
            AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/GameData/CSV/Contradiction.csv");

        if (csv == null)
        {
            Message(
                "Contradiction.csvが見つかりません。");

            return;
        }


        // =========================
        // Undoの準備
        // =========================

        Undo.IncrementCurrentGroup();

        int group =
            Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Build Compact Contradiction UI");

        try
        {
            // =========================
            // 前回のUIを復元・非表示
            // =========================

            RestoreLogBody(oldLogText);

            RestoreLogBody(oldEvidenceText);

            Transform oldPanel =
                canvas.transform.Find(
                    "ContradictionPanel");

            if (oldPanel != null)
            {
                SetActiveWithUndo(
                    oldPanel.gameObject,
                    false);
            }

            Transform oldTitle =
                questionRect.Find("Title");

            if (oldTitle != null)
            {
                SetActiveWithUndo(
                    oldTitle.gameObject,
                    false);
            }


            // =========================
            // コンパクトUIの親
            // =========================

            RectTransform root =
                CreateRect(
                    "CompactContradictionUI",
                    parent);

            // 既存質問欄と同じ場所に配置
            CopyRectTransform(
                questionRect,
                root);

            root.SetAsLastSibling();


            // =========================
            // タブバー
            // =========================

            RectTransform tabBar =
                CreateRect("TabBar", root);

            SetAnchors(
                tabBar,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(8f, -50f),
                new Vector2(-8f, -5f));


            Button questionTab =
                CreateButton(
                    "QuestionTab",
                    tabBar,
                    "質問する",
                    font,
                    AccentColor,
                    23f);

            SetAnchors(
                (RectTransform)questionTab.transform,
                Vector2.zero,
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(-3f, 0f));


            Button challengeTab =
                CreateButton(
                    "ChallengeTab",
                    tabBar,
                    "矛盾を指摘",
                    font,
                    RowColor,
                    23f);

            SetAnchors(
                (RectTransform)challengeTab.transform,
                new Vector2(0.5f, 0f),
                Vector2.one,
                new Vector2(3f, 0f),
                Vector2.zero);


            // =========================
            // 指摘モードの表示領域
            // =========================

            RectTransform challengeArea =
                CreateRect(
                    "ChallengeArea",
                    root);

            SetAnchors(
                challengeArea,
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 0f),
                new Vector2(0f, -55f));

            Image background =
                Undo.AddComponent<Image>(
                    challengeArea.gameObject);

            background.color = PanelColor;

            background.raycastTarget = true;


            // =========================
            // 現在の段階
            // =========================

            TMP_Text stepText =
                CreateText(
                    "StepText",
                    challengeArea,
                    "1 / 3　発言を選択",
                    font,
                    21f);

            SetAnchors(
                stepText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(12f, -42f),
                new Vector2(-12f, -5f));


            // =========================
            // 発言・証拠のリスト
            // =========================

            ScrollRect listScroll =
                CreateScroll(
                    challengeArea,
                    out RectTransform listContent);

            SetAnchors(
                (RectTransform)listScroll.transform,
                Vector2.zero,
                Vector2.one,
                new Vector2(10f, 58f),
                new Vector2(-10f, -45f));


            // =========================
            // リスト用テンプレート
            // =========================

            Button rowTemplate =
                CreateRowTemplate(
                    listContent,
                    font);


            // =========================
            // 最終確認の文章
            // =========================

            TMP_Text summaryText =
                CreateText(
                    "SummaryText",
                    challengeArea,
                    string.Empty,
                    font,
                    23f);

            SetAnchors(
                summaryText.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(18f, 65f),
                new Vector2(-18f, -50f));

            summaryText.alignment =
                TextAlignmentOptions.TopLeft;

            summaryText.enableAutoSizing = true;

            summaryText.fontSizeMin = 14f;

            summaryText.fontSizeMax = 23f;

            summaryText.overflowMode =
                TextOverflowModes.Ellipsis;


            // =========================
            // 戻るボタン
            // =========================

            Button backButton =
                CreateButton(
                    "BackButton",
                    challengeArea,
                    "戻る",
                    font,
                    RowColor,
                    22f);

            SetAnchors(
                (RectTransform)backButton.transform,
                new Vector2(0f, 0f),
                new Vector2(0.30f, 0f),
                new Vector2(10f, 8f),
                new Vector2(-4f, 50f));


            // =========================
            // 次へ・指摘ボタン
            // =========================

            Button nextButton =
                CreateButton(
                    "NextButton",
                    challengeArea,
                    "証拠を選ぶ",
                    font,
                    AccentColor,
                    22f);

            SetAnchors(
                (RectTransform)nextButton.transform,
                new Vector2(0.30f, 0f),
                new Vector2(1f, 0f),
                new Vector2(4f, 8f),
                new Vector2(-10f, 50f));

            TMP_Text nextButtonText =
                nextButton.GetComponentInChildren<TMP_Text>(
                    true);

            nextButton.interactable = false;


            // =========================
            // 既存Controllerを再利用
            // =========================

            if (controller == null)
            {
                GameObject obj =
                    new GameObject(
                        "ContradictionController");

                obj.transform.SetParent(
                    canvas.transform,
                    false);

                Undo.RegisterCreatedObjectUndo(
                    obj,
                    "Create ContradictionController");

                controller =
                    Undo.AddComponent<ContradictionController>(
                        obj);
            }


            // =========================
            // Inspectorの自動接続
            // =========================

            Undo.RecordObject(
                controller,
                "Configure Compact UI");

            SerializedObject so =
                new SerializedObject(controller);

            SetReference(
                so, "caseController", caseController);

            SetReference(
                so, "conversation", conversation);

            SetReference(
                so, "evidenceJournal", journal);

            SetReference(
                so, "conversationScreen", screenController);

            SetReference(
                so, "conversationControls", conversationControls);

            SetReference(
                so, "contradictionCsv", csv);

            SetReference(
                so, "compactRoot", root.gameObject);

            SetReference(
                so, "questionArea", questionScroll.gameObject);

            SetReference(
                so, "challengeArea", challengeArea.gameObject);

            SetReference(
                so, "questionTab", questionTab);

            SetReference(
                so, "challengeTab", challengeTab);

            SetReference(
                so, "listContent", listContent);

            SetReference(
                so, "listScroll", listScroll);

            SetReference(
                so, "rowTemplate", rowTemplate);

            SetReference(
                so, "stepText", stepText);

            SetReference(
                so, "summaryText", summaryText);

            SetReference(
                so, "nextButton", nextButton);

            SetReference(
                so, "nextButtonText", nextButtonText);

            SetReference(
                so, "backButton", backButton);

            so.ApplyModifiedProperties();


            // =========================
            // 初期表示
            // =========================

            challengeArea.gameObject.SetActive(false);

            rowTemplate.gameObject.SetActive(false);

            root.gameObject.SetActive(false);

            SetActiveWithUndo(
                questionScroll.gameObject,
                true);

            EditorUtility.SetDirty(controller);

            Undo.CollapseUndoOperations(group);

            EditorSceneManager.MarkSceneDirty(scene);

            Selection.activeGameObject =
                controller.gameObject;

            Debug.Log(
                "[鑑定屋] コンパクト矛盾指摘UIを作成しました。",
                controller);

            Message(
                "コンパクトUIの生成が完了しました。\n" +
                "Ctrl+Sでシーンを保存してください。");
        }
        catch (Exception ex)
        {
            Undo.RevertAllDownToGroup(group);

            Debug.LogError(
                "コンパクトUIの生成に失敗しました。\n" +
                ex);
        }
    }


    // =========================
    // 元のログを復元
    // =========================

    private static void RestoreLogBody(
        TMP_Text body)
    {
        SetActiveWithUndo(
            body.gameObject,
            true);

        Undo.RecordObject(
            body,
            "Restore Log Body");

        body.raycastTarget = false;

        // 前回生成したテンプレートを非表示
        Transform parent = body.transform.parent;

        if (parent == null)
            return;

        string[] oldNames =
        {
            "StatementButtonTemplate",
            "EvidenceButtonTemplate"
        };

        foreach (string name in oldNames)
        {
            Transform oldTemplate =
                parent.Find(name);

            if (oldTemplate != null)
            {
                SetActiveWithUndo(
                    oldTemplate.gameObject,
                    false);
            }
        }
    }


    // =========================
    // Scroll View生成
    // =========================

    private static ScrollRect CreateScroll(
        Transform parent,
        out RectTransform content)
    {
        RectTransform scroll =
            CreateRect(
                "ChallengeScroll",
                parent);

        ScrollRect scrollRect =
            Undo.AddComponent<ScrollRect>(
                scroll.gameObject);

        RectTransform viewport =
            CreateRect(
                "Viewport",
                scroll);

        SetAnchors(
            viewport,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);

        Image viewportImage =
            Undo.AddComponent<Image>(
                viewport.gameObject);

        viewportImage.color =
            new Color(1f, 1f, 1f, 0f);

        viewportImage.raycastTarget = true;

        Undo.AddComponent<RectMask2D>(
            viewport.gameObject);


        content =
            CreateRect(
                "Content",
                viewport);

        content.anchorMin =
            new Vector2(0f, 1f);

        content.anchorMax =
            new Vector2(1f, 1f);

        content.pivot =
            new Vector2(0.5f, 1f);

        content.anchoredPosition = Vector2.zero;

        content.sizeDelta = Vector2.zero;


        VerticalLayoutGroup layout =
            Undo.AddComponent<VerticalLayoutGroup>(
                content.gameObject);

        layout.padding =
            new RectOffset(3, 3, 3, 3);

        layout.spacing = 5f;

        layout.childControlWidth = true;

        layout.childControlHeight = true;

        layout.childForceExpandWidth = true;

        layout.childForceExpandHeight = false;


        ContentSizeFitter fitter =
            Undo.AddComponent<ContentSizeFitter>(
                content.gameObject);

        fitter.horizontalFit =
            ContentSizeFitter.FitMode.Unconstrained;

        fitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;


        scrollRect.viewport = viewport;

        scrollRect.content = content;

        scrollRect.horizontal = false;

        scrollRect.vertical = true;

        scrollRect.movementType =
            ScrollRect.MovementType.Clamped;

        scrollRect.scrollSensitivity = 35f;

        return scrollRect;
    }


    // =========================
    // 選択ボタンテンプレート
    // =========================

    private static Button CreateRowTemplate(
        Transform parent,
        TMP_FontAsset font)
    {
        RectTransform rect =
            CreateRect(
                "RowTemplate",
                parent);

        Image image =
            Undo.AddComponent<Image>(
                rect.gameObject);

        image.color = RowColor;

        image.raycastTarget = true;

        Button button =
            Undo.AddComponent<Button>(
                rect.gameObject);

        button.targetGraphic = image;

        button.transition =
            Selectable.Transition.None;

        Navigation navigation =
            button.navigation;

        navigation.mode =
            Navigation.Mode.None;

        button.navigation = navigation;


        LayoutElement element =
            Undo.AddComponent<LayoutElement>(
                rect.gameObject);

        element.minHeight = 58f;


        VerticalLayoutGroup layout =
            Undo.AddComponent<VerticalLayoutGroup>(
                rect.gameObject);

        layout.padding =
            new RectOffset(10, 10, 8, 8);

        layout.childControlWidth = true;

        layout.childControlHeight = true;

        layout.childForceExpandWidth = true;

        layout.childForceExpandHeight = false;


        TMP_Text label =
            CreateText(
                "Label",
                rect,
                "選択項目",
                font,
                20f);

        label.alignment =
            TextAlignmentOptions.TopLeft;

        label.overflowMode =
            TextOverflowModes.Overflow;

        rect.gameObject.SetActive(false);

        return button;
    }


    // =========================
    // 通常ボタン生成
    // =========================

    private static Button CreateButton(
        string name,
        Transform parent,
        string label,
        TMP_FontAsset font,
        Color color,
        float fontSize)
    {
        RectTransform rect =
            CreateRect(name, parent);

        Image image =
            Undo.AddComponent<Image>(
                rect.gameObject);

        image.color = color;

        Button button =
            Undo.AddComponent<Button>(
                rect.gameObject);

        button.targetGraphic = image;

        TMP_Text text =
            CreateText(
                "Label",
                rect,
                label,
                font,
                fontSize);

        text.alignment =
            TextAlignmentOptions.Center;

        text.enableAutoSizing = true;

        text.fontSizeMin = 14f;

        text.fontSizeMax = fontSize;

        SetAnchors(
            text.rectTransform,
            Vector2.zero,
            Vector2.one,
            new Vector2(5f, 2f),
            new Vector2(-5f, -2f));

        return button;
    }


    // =========================
    // TMP Text生成
    // =========================

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string text,
        TMP_FontAsset font,
        float size)
    {
        RectTransform rect =
            CreateRect(name, parent);

        TextMeshProUGUI label =
            Undo.AddComponent<TextMeshProUGUI>(
                rect.gameObject);

        label.font = font;

        label.fontSize = size;

        label.text = text;

        label.color = Color.white;

        label.alignment =
            TextAlignmentOptions.MidlineLeft;

        label.raycastTarget = false;

        label.richText = false;

        label.enableWordWrapping = true;

        return label;
    }


    // =========================
    // RectTransform生成
    // =========================

    private static RectTransform CreateRect(
        string name,
        Transform parent)
    {
        GameObject obj =
            new GameObject(
                name,
                typeof(RectTransform));

        obj.transform.SetParent(
            parent,
            false);

        Undo.RegisterCreatedObjectUndo(
            obj,
            "Create " + name);

        return (RectTransform)obj.transform;
    }


    private static void CopyRectTransform(
        RectTransform source,
        RectTransform destination)
    {
        destination.anchorMin = source.anchorMin;

        destination.anchorMax = source.anchorMax;

        destination.pivot = source.pivot;

        destination.sizeDelta = source.sizeDelta;

        destination.anchoredPosition3D =
            source.anchoredPosition3D;

        destination.localScale = source.localScale;

        destination.localRotation =
            source.localRotation;
    }


    private static void SetAnchors(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;

        rect.anchorMax = anchorMax;

        rect.offsetMin = offsetMin;

        rect.offsetMax = offsetMax;

        rect.localScale = Vector3.one;
    }


    // =========================
    // 既存参照の取得
    // =========================

    private static T FindInScene<T>(
        Scene scene)
        where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            T found =
                root.GetComponentInChildren<T>(true);

            if (found != null)
                return found;
        }

        return null;
    }


    private static T GetReference<T>(
        Component component,
        string propertyName)
        where T : UnityEngine.Object
    {
        SerializedObject so =
            new SerializedObject(component);

        SerializedProperty property =
            so.FindProperty(propertyName);

        return property != null
            ? property.objectReferenceValue as T
            : null;
    }


    private static void SetReference(
        SerializedObject so,
        string propertyName,
        UnityEngine.Object value)
    {
        SerializedProperty property =
            so.FindProperty(propertyName);

        if (property == null)
        {
            throw new InvalidOperationException(
                "参照項目が見つかりません：" +
                propertyName);
        }

        property.objectReferenceValue = value;
    }


    private static void SetActiveWithUndo(
        GameObject obj,
        bool active)
    {
        Undo.RecordObject(
            obj,
            "Change UI Active");

        obj.SetActive(active);
    }


    private static void Message(string message)
    {
        EditorUtility.DisplayDialog(
            "鑑定屋",
            message,
            "OK");
    }
}