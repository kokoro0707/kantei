using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class UVLightController : MonoBehaviour
{
    [Header("既存システム")]

    [SerializeField]
    private AppraisalCaseController caseController;

    [SerializeField]
    private ItemInspectionViewer inspectionViewer;

    [SerializeField]
    private AppraisalToolController toolController;

    [SerializeField]
    private EvidenceJournal evidenceJournal;


    [Header("CSVデータ")]

    [SerializeField]
    private TextAsset uvSpotCsv;


    [Header("UI")]

    [SerializeField]
    private RectTransform uvArea;

    [SerializeField]
    private RectTransform productImage;

    [SerializeField]
    private RawImage uvBeam;

    [SerializeField]
    private RectTransform uvMark;

    [SerializeField]
    private TMP_Text resultText;


    [Header("UVライト設定")]

    [SerializeField, Min(1f)]
    private float beamSize = 240f;

    [SerializeField, Min(0.01f)]
    private float discoveryTime = 0.5f;


    private sealed class UVSpot
    {
        public string ItemId;
        public int ViewIndex;
        public string EvidenceId;
        public string Title;
        public string Result;
        public Rect Region;
    }


    private readonly List<UVSpot> spots =
        new List<UVSpot>();

    private Texture2D beamTexture;

    private bool ready;
    private bool isUsingUV;
    private bool pointerInside;

    private Vector2 screenPosition;
    private Camera eventCamera;

    private UVSpot currentSpot;
    private float reactionTimer;
    private bool reactionCompleted;

    private int lastViewIndex = -1;

    private string lastMessage;


    private void Awake()
    {
        if (caseController == null ||
            inspectionViewer == null ||
            toolController == null ||
            evidenceJournal == null ||
            uvSpotCsv == null ||
            uvArea == null ||
            productImage == null ||
            uvBeam == null ||
            uvMark == null ||
            resultText == null)
        {
            Debug.LogError(
                "UVLightControllerの参照を確認してください。",
                this);

            return;
        }

        uvArea.gameObject.SetActive(false);

        uvBeam.raycastTarget = false;

        uvBeam.rectTransform.sizeDelta =
            new Vector2(beamSize, beamSize);

        CreateBeamTexture();

        ready = LoadCsv();

        HideEffects();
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

        CancelUV();
    }


    private void OnDestroy()
    {
        if (beamTexture != null)
        {
            Destroy(beamTexture);
        }
    }


    // =========================
    // CSV読み込み
    // =========================

    private bool LoadCsv()
    {
        spots.Clear();

        var registeredIds =
            new HashSet<string>();

        try
        {
            var rows = CsvTable.Read(
                uvSpotCsv.text,
                uvSpotCsv.name,
                "ItemID",
                "ViewIndex",
                "EvidenceID",
                "Title",
                "Result",
                "X",
                "Y",
                "Width",
                "Height");

            foreach (var row in rows)
            {
                string itemId =
                    row.Required("ItemID");

                string evidenceId =
                    row.Required("EvidenceID");

                int viewIndex =
                    row.NonNegativeInt("ViewIndex");

                if (viewIndex < 1)
                {
                    throw row.Error(
                        "ViewIndexは1以上にしてください。");
                }

                string key =
                    itemId + ":" +
                    viewIndex + ":" +
                    evidenceId;

                if (!registeredIds.Add(key))
                {
                    throw row.Error(
                        "UV証拠が重複しています：" + key);
                }

                float x = ReadFloat(
                    row.Required("X"));

                float y = ReadFloat(
                    row.Required("Y"));

                float width = ReadFloat(
                    row.Required("Width"));

                float height = ReadFloat(
                    row.Required("Height"));

                if (!(x >= 0f &&
                      y >= 0f &&
                      width > 0f &&
                      height > 0f &&
                      x + width <= 1f &&
                      y + height <= 1f))
                {
                    throw row.Error(
                        "UV調査範囲が不正です。");
                }

                UVSpot spot = new UVSpot
                {
                    ItemId = itemId,

                    // CSVの1番を内部の0番に変換
                    ViewIndex = viewIndex - 1,

                    EvidenceId = evidenceId,

                    Title = row.Required("Title"),

                    Result = row.Required("Result"),

                    Region = new Rect(
                        x, y, width, height)
                };

                spots.Add(spot);
            }

            Debug.Log(
                $"UVデータ読み込み完了：{spots.Count}件",
                this);

            return true;
        }
        catch (FormatException ex)
        {
            spots.Clear();

            Debug.LogError(
                "UVSpot.csvエラー：" +
                ex.Message,
                this);

            return false;
        }
    }


    private float ReadFloat(string value)
    {
        return float.Parse(
            value,
            NumberStyles.Float,
            CultureInfo.InvariantCulture);
    }


    // =========================
    // 光の画像を生成
    // =========================

    private void CreateBeamTexture()
    {
        const int size = 128;

        beamTexture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false);

        beamTexture.name = "UVBeamTexture";

        beamTexture.wrapMode =
            TextureWrapMode.Clamp;

        beamTexture.filterMode =
            FilterMode.Bilinear;

        Color[] pixels =
            new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px =
                    x / (size - 1f) * 2f - 1f;

                float py =
                    y / (size - 1f) * 2f - 1f;

                float distance =
                    Mathf.Sqrt(
                        px * px + py * py);

                float alpha =
                    Mathf.Pow(
                        Mathf.Clamp01(1f - distance),
                        0.8f) * 0.65f;

                pixels[y * size + x] =
                    new Color(
                        0.65f,
                        0.35f,
                        1f,
                        alpha);
            }
        }

        beamTexture.SetPixels(pixels);
        beamTexture.Apply();

        uvBeam.texture = beamTexture;
        uvBeam.color = Color.white;
    }


    // =========================
    // UVライト開始・終了
    // =========================

    public void SelectUV()
    {
        if (!ready ||
            !toolController.CanUseDesk ||
            caseController.CurrentCase == null)
        {
            return;
        }

        // ルーペとの同時使用を防止
        toolController.CancelLoupe();

        CancelUV();

        inspectionViewer.OpenInspection();

        if (!inspectionViewer.IsOpen)
            return;

        isUsingUV = true;

        pointerInside = false;

        lastViewIndex =
            inspectionViewer.CurrentViewIndex;

        uvArea.gameObject.SetActive(true);

        ResetReaction();

        ShowMessage(
            "UVライトを商品に当ててください。");
    }


    public void CancelUV()
    {
        isUsingUV = false;
        pointerInside = false;

        ResetReaction();

        HideEffects();

        if (uvArea != null)
        {
            uvArea.gameObject.SetActive(false);
        }

        // UVライト自身のメッセージだけ消す
        if (resultText != null &&
            lastMessage != null &&
            resultText.text == lastMessage)
        {
            resultText.text = string.Empty;
        }

        lastMessage = null;
    }


    // =========================
    // マウス座標取得
    // =========================

    public void UpdatePointer(
        Vector2 position,
        Camera camera)
    {
        if (!isUsingUV)
            return;

        screenPosition = position;
        eventCamera = camera;

        pointerInside = true;
    }


    public void ExitPointer()
    {
        pointerInside = false;

        ResetReaction();
        HideEffects();
    }


    // =========================
    // 毎フレームの処理
    // =========================

    private void Update()
    {
        if (!isUsingUV)
            return;

        if (!toolController.CanUseDesk ||
            !inspectionViewer.IsOpen ||
            !uvArea.gameObject.activeInHierarchy)
        {
            CancelUV();
            return;
        }

        int viewIndex =
            inspectionViewer.CurrentViewIndex;

        if (lastViewIndex != viewIndex)
        {
            lastViewIndex = viewIndex;

            ResetReaction();

            ShowMessage(
                "UVライトを商品に当ててください。");
        }

        if (!pointerInside)
            return;

        MoveBeam();

        if (!TryGetImagePosition(
                out Vector2 normalizedPosition))
        {
            ResetReaction();
            return;
        }

        UVSpot foundSpot =
            FindSpot(normalizedPosition);

        if (foundSpot == null)
        {
            ResetReaction();
            return;
        }

        UpdateReaction(foundSpot);
    }


    // =========================
    // 光をマウスに追従
    // =========================

    private void MoveBeam()
    {
        if (RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                uvArea,
                screenPosition,
                eventCamera,
                out Vector2 local))
        {
            uvBeam.gameObject.SetActive(true);

            uvBeam.rectTransform.localPosition =
                new Vector3(
                    local.x,
                    local.y,
                    0f);
        }
    }


    // =========================
    // 商品画像上の座標に変換
    // =========================

    private bool TryGetImagePosition(
        out Vector2 normalized)
    {
        normalized = Vector2.zero;

        if (!RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                productImage,
                screenPosition,
                eventCamera,
                out Vector2 local))
        {
            return false;
        }

        Rect rect = productImage.rect;

        if (!rect.Contains(local) ||
            rect.width <= 0f ||
            rect.height <= 0f)
        {
            return false;
        }

        normalized = new Vector2(
            (local.x - rect.xMin) / rect.width,
            (local.y - rect.yMin) / rect.height);

        return true;
    }


    // =========================
    // 現在の商品と調査範囲を照合
    // =========================

    private UVSpot FindSpot(Vector2 position)
    {
        CsvAppraisalCase currentCase =
            caseController.CurrentCase;

        if (currentCase == null)
            return null;

        string itemId =
            currentCase.Item.Id;

        int viewIndex =
            inspectionViewer.CurrentViewIndex;

        foreach (UVSpot spot in spots)
        {
            if (spot.ItemId != itemId)
                continue;

            if (spot.ViewIndex != viewIndex)
                continue;

            if (spot.Region.Contains(position))
            {
                return spot;
            }
        }

        return null;
    }


    // =========================
    // 紫外線への反応
    // =========================

    private void UpdateReaction(UVSpot spot)
    {
        if (currentSpot != spot)
        {
            ResetReaction();

            currentSpot = spot;
        }

        ShowMark(spot);

        if (reactionCompleted)
            return;

        reactionTimer += Time.unscaledDeltaTime;

        float progress =
            Mathf.Clamp01(
                reactionTimer / discoveryTime);

        ShowMessage(
            $"紫外線に反応しています… " +
            $"{Mathf.RoundToInt(progress * 100f)}%");

        if (reactionTimer < discoveryTime)
            return;

        reactionCompleted = true;

        bool added =
            evidenceJournal.AddToolEvidence(
                spot.EvidenceId,
                spot.Title,
                spot.Result);

        string prefix = added
            ? "証拠を発見しました！"
            : "発見済みの証拠です。";

        ShowMessage(
            prefix + "\n" +
            spot.Title + "\n" +
            spot.Result);
    }


    // =========================
    // 隠しマーク表示
    // =========================

    private void ShowMark(UVSpot spot)
    {
        Rect rect = productImage.rect;

        Vector2 center = spot.Region.center;

        Vector3 imageLocal =
            new Vector3(
                rect.xMin + center.x * rect.width,
                rect.yMin + center.y * rect.height,
                0f);

        Vector3 worldPosition =
            productImage.TransformPoint(imageLocal);

        Vector3 areaLocal =
            uvArea.InverseTransformPoint(
                worldPosition);

        uvMark.localPosition =
            new Vector3(
                areaLocal.x,
                areaLocal.y,
                0f);

        uvMark.gameObject.SetActive(true);
    }


    private void ResetReaction()
    {
        currentSpot = null;

        reactionTimer = 0f;

        reactionCompleted = false;

        if (uvMark != null)
        {
            uvMark.gameObject.SetActive(false);
        }
    }


    private void HideEffects()
    {
        if (uvBeam != null)
        {
            uvBeam.gameObject.SetActive(false);
        }

        if (uvMark != null)
        {
            uvMark.gameObject.SetActive(false);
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
        CancelUV();
    }
}