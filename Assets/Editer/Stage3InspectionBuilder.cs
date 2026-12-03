
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class Stage3InspectionBuilder
{
    [MenuItem("Tools/鑑定屋/第3段階の商品鑑定画面を作成")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Playモードを終了してください。");
            return;
        }

        GameObject root = Selection.activeGameObject;

        if (root == null ||
            root.name != "AppraisalPanel" ||
            root.GetComponent<RectTransform>() == null ||
            !root.scene.IsValid() ||
            EditorUtility.IsPersistent(root))
        {
            EditorUtility.DisplayDialog(
                "鑑定屋",
                "HierarchyからAppraisalPanelを選択してください。",
                "OK");
            return;
        }

        // 二重生成防止
        if (root.transform.Find("InspectionPanel") != null ||
            root.transform.Find("InspectionController") != null ||
            root.GetComponentInChildren<ItemInspectionViewer>(true) != null)
        {
            EditorUtility.DisplayDialog(
                "鑑定屋",
                "既に鑑定画面が存在します。上書きは行いません。",
                "OK");
            return;
        }

        if (TMP_Settings.instance == null ||
            TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog(
                "鑑定屋",
                "TextMeshProのEssential Resourcesをインポートしてください。",
                "OK");
            return;
        }

        // 既存のProductButtonがあれば再利用
        Transform existingProduct =
            root.transform.Find("ProductButton");

        Button productButton = existingProduct != null
            ? existingProduct.GetComponent<Button>()
            : null;

        if (existingProduct != null && productButton == null)
        {
            Debug.LogWarning(
                "既存のProductButtonにButtonを追加してください。");
            return;
        }

        // 動作確認用アセットを作成
        string folder = CreateAssetFolder();
        Button spotPrefab = CreateSpotPrefab(folder);
        InspectionItemData itemData = CreateItemData(folder);

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Stage3 Inspection");

        // 商品をクリックするボタン
        if (productButton == null)
        {
            Image product = CreateImage(
                "ProductButton",
                root.transform,
                Color.white);

            product.sprite = itemData.views[0].sprite;
            product.preserveAspect = true;

            Place(
                product.rectTransform,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(480, 360));

            productButton =
                Undo.AddComponent<Button>(product.gameObject);

            productButton.targetGraphic = product;
        }

        // 制御オブジェクト
        RectTransform controller = CreateRect(
            "InspectionController",
            root.transform);

        ItemInspectionViewer viewer =
            Undo.AddComponent<ItemInspectionViewer>(
                controller.gameObject);

        // 拡大画面
        Image inspectionPanel = CreateImage(
            "InspectionPanel",
            root.transform,
            new Color(0.14f, 0.13f, 0.14f, 1f));

        Stretch(
            inspectionPanel.rectTransform,
            Vector2.zero,
            Vector2.zero);

        // 画像表示領域
        Image viewport = CreateImage(
            "InspectViewport",
            inspectionPanel.transform,
            Color.clear);

        Stretch(
            viewport.rectTransform,
            new Vector2(120, 160),
            new Vector2(-120, -110));

        Undo.AddComponent<RectMask2D>(viewport.gameObject);

        InspectionViewportInput input =
            Undo.AddComponent<InspectionViewportInput>(
                viewport.gameObject);

        // ズーム用オブジェクト
        RectTransform zoomRoot = CreateRect(
            "ZoomRoot",
            viewport.transform);

        Stretch(zoomRoot, Vector2.zero, Vector2.zero);

        // 商品画像
        Image productImage = CreateImage(
            "ProductImage",
            zoomRoot,
            Color.white);

        Stretch(
            productImage.rectTransform,
            Vector2.zero,
            Vector2.zero);

        productImage.sprite = itemData.views[0].sprite;
        productImage.preserveAspect = false;
        productImage.raycastTarget = false;

        AspectRatioFitter fitter =
            Undo.AddComponent<AspectRatioFitter>(
                productImage.gameObject);

        fitter.aspectMode =
            AspectRatioFitter.AspectMode.FitInParent;

        fitter.aspectRatio = 4f / 3f;

        // 視点切替ボタン
        Button previousButton = CreateButton(
            "PreviousButton", inspectionPanel.transform,
            "◀", new Vector2(0f, 0.5f),
            new Vector2(60, 0), new Vector2(80, 80));

        Button nextButton = CreateButton(
            "NextButton", inspectionPanel.transform,
            "▶", new Vector2(1f, 0.5f),
            new Vector2(-60, 0), new Vector2(80, 80));

        // ズームリセット
        Button resetButton = CreateButton(
            "ResetZoomButton", inspectionPanel.transform,
            "拡大リセット", Vector2.one,
            new Vector2(-190, -50), new Vector2(180, 60));

        Button closeButton = CreateButton(
            "CloseButton", inspectionPanel.transform,
            "×", Vector2.one,
            new Vector2(-50, -50), new Vector2(70, 60));

        // 表示用テキスト
        TMP_Text viewText = CreateText(
            "ViewText",
            inspectionPanel.transform,
            "正面", 30);

        Place(
            viewText.rectTransform,
            new Vector2(0.5f, 1f),
            new Vector2(0, -50),
            new Vector2(650, 70));

        TMP_Text evidenceText = CreateText(
            "EvidenceText",
            inspectionPanel.transform,
            "", 24);

        RectTransform evidenceRect = evidenceText.rectTransform;
        evidenceRect.anchorMin = new Vector2(0, 0);
        evidenceRect.anchorMax = new Vector2(1, 0);
        evidenceRect.offsetMin = new Vector2(120, 20);
        evidenceRect.offsetMax = new Vector2(-120, 140);

        // Inspector参照設定
        SerializedObject so = new SerializedObject(viewer);

        SetRef(so, "inspectionPanel", inspectionPanel.gameObject);
        SetRef(so, "viewport", viewport.rectTransform);
        SetRef(so, "zoomRoot", zoomRoot);
        SetRef(so, "productImage", productImage);
        SetRef(so, "imageFitter", fitter);
        SetRef(so, "spotPrefab", spotPrefab);
        SetRef(so, "viewText", viewText);
        SetRef(so, "evidenceText", evidenceText);
        SetRef(so, "initialItem", itemData);

        so.ApplyModifiedProperties();

        SerializedObject inputSO = new SerializedObject(input);
        SetRef(inputSO, "viewer", viewer);
        inputSO.ApplyModifiedProperties();

        // ボタン登録
        Link(productButton, viewer.OpenInspection);
        Link(previousButton, viewer.PreviousView);
        Link(nextButton, viewer.NextView);
        Link(resetButton, viewer.ResetZoom);
        Link(closeButton, viewer.CloseInspection);

        // 初期状態は閉じておく
        inspectionPanel.gameObject.SetActive(false);
        inspectionPanel.transform.SetAsLastSibling();

        AssetDatabase.SaveAssets();

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(root.scene);

        Selection.activeGameObject = controller.gameObject;

        Debug.Log("第3段階の商品鑑定画面を作成しました。");
    }

    // ===== UI生成 =====

    private static RectTransform CreateRect(
        string name, Transform parent)
    {
        GameObject obj = new GameObject(
            name, typeof(RectTransform));

        obj.transform.SetParent(parent, false);

        Undo.RegisterCreatedObjectUndo(obj, "Create Inspection UI");

        return obj.GetComponent<RectTransform>();
    }

    private static Image CreateImage(
        string name, Transform parent, Color color)
    {
        RectTransform rect = CreateRect(name, parent);

        Image image = Undo.AddComponent<Image>(rect.gameObject);
        image.color = color;
        image.raycastTarget = true;

        return image;
    }

    private static TMP_Text CreateText(
        string name, Transform parent,
        string content, float size)
    {
        RectTransform rect = CreateRect(name, parent);

        TextMeshProUGUI label =
            Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);

        label.font = TMP_Settings.defaultFontAsset;
        label.text = content;
        label.fontSize = size;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;

        return label;
    }

    private static Button CreateButton(
        string name, Transform parent, string label,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        Image image = CreateImage(
            name, parent, new Color(0.38f, 0.15f, 0.2f));

        Place(image.rectTransform, anchor, position, size);

        Button button = Undo.AddComponent<Button>(image.gameObject);
        button.targetGraphic = image;

        TMP_Text text = CreateText(
            "Label", image.transform, label, 24);

        Stretch(
            text.rectTransform,
            Vector2.zero, Vector2.zero);

        return button;
    }

    private static void Stretch(
        RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = min;
        rect.offsetMax = max;
        rect.localScale = Vector3.one;
    }

    private static void Place(
        RectTransform rect, Vector2 anchor,
        Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static void SetRef(
        SerializedObject so, string field,
        UnityEngine.Object value)
    {
        so.FindProperty(field).objectReferenceValue = value;
    }

    private static void Link(Button button, UnityAction action)
    {
        Undo.RecordObject(button, "Set Button Event");

        UnityEventTools.AddPersistentListener(
            button.onClick, action);

        EditorUtility.SetDirty(button);

        PrefabUtility.RecordPrefabInstancePropertyModifications(
            button);
    }

    // ===== テスト用アセット生成 =====

    private static string CreateAssetFolder()
    {
        const string parent = "Assets/InspectionGenerated";

        if (!AssetDatabase.IsValidFolder(parent))
        {
            AssetDatabase.CreateFolder(
                "Assets", "InspectionGenerated");
        }

        string guid = AssetDatabase.CreateFolder(
            parent, "Stage3");

        return AssetDatabase.GUIDToAssetPath(guid);
    }

    private static Button CreateSpotPrefab(string folder)
    {
        GameObject obj = new GameObject(
            "SpotButton",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));

        try
        {
            Image image = obj.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = true;

            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;

            colors.normalColor = new Color(1, 1, 1, 0);
            colors.highlightedColor = new Color(1, 1, 1, 0.3f);
            colors.pressedColor = new Color(1, 1, 1, 0.5f);
            colors.selectedColor = new Color(1, 1, 1, 0);
            colors.disabledColor = new Color(1, 1, 1, 0);
            colors.colorMultiplier = 1f;

            button.colors = colors;

            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                obj, folder + "/SpotButton.prefab");

            return prefab.GetComponent<Button>();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(obj);
        }
    }

    private static InspectionItemData CreateItemData(string folder)
    {
        Sprite front = CreateTestSprite(
            folder + "/TestFront.png", false);

        Sprite back = CreateTestSprite(
            folder + "/TestBack.png", true);

        InspectionItemData data =
            ScriptableObject.CreateInstance<InspectionItemData>();

        data.views = new[]
        {
            new InspectionItemData.View
            {
                label = "正面",
                sprite = front,
                spots = new[]
                {
                    new InspectionItemData.Spot
                    {
                        evidenceId = "scratch_01",
                        title = "表面の傷",
                        note = "細い擦り傷がある。",
                        region = new Rect(
                            0.61f, 0.55f, 0.16f, 0.13f)
                    }
                }
            },
            new InspectionItemData.View
            {
                label = "背面",
                sprite = back,
                spots = new[]
                {
                    new InspectionItemData.Spot
                    {
                        evidenceId = "stamp_01",
                        title = "背面の刻印",
                        note = "型番を示す刻印がある。",
                        region = new Rect(
                            0.25f, 0.25f, 0.26f, 0.18f)
                    }
                }
            }
        };

        AssetDatabase.CreateAsset(
            data, folder + "/TestItem.asset");

        return data;
    }

    private static Sprite CreateTestSprite(
        string assetPath, bool back)
    {
        const int width = 480;
        const int height = 360;

        Texture2D texture = new Texture2D(
            width, height, TextureFormat.RGBA32, false);

        try
        {
            Color32[] pixels = new Color32[width * height];

            Color32 body = back
                ? new Color32(78, 70, 72, 255)
                : new Color32(55, 48, 52, 255);

            // 仮の商品本体
            Fill(pixels, width, 70, 80, 340, 200, body);

            Fill(
                pixels, width, 70, 150, 340, 36,
                new Color32(125, 42, 64, 255));

            if (back)
            {
                // 背面の刻印
                Fill(
                    pixels, width, 135, 105, 95, 28,
                    new Color32(186, 165, 138, 255));
            }
            else
            {
                // 正面の擦り傷
                for (int i = 0; i < 40; i++)
                {
                    Fill(
                        pixels, width,
                        305 + i, 210 + i / 3,
                        2, 2,
                        new Color32(210, 200, 193, 255));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            string fullPath = Path.Combine(
                Application.dataPath,
                assetPath.Substring("Assets/".Length));

            File.WriteAllBytes(fullPath, texture.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }

        AssetDatabase.ImportAsset(
            assetPath,
            ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer =
            AssetImporter.GetAtPath(assetPath) as TextureImporter;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void Fill(
        Color32[] pixels, int stride,
        int x, int y, int width, int height, Color32 color)
    {
        for (int iy = y; iy < y + height; iy++)
        {
            for (int ix = x; ix < x + width; ix++)
            {
                pixels[iy * stride + ix] = color;
            }
        }
    }
}
