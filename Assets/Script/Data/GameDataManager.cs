using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>起動時に4つのCSVを読み、ID参照を解決する。UI・画像読み込みから独立。</summary>
public sealed class GameDataManager : MonoBehaviour
{
    [SerializeField] private TextAsset productCsv;
    [SerializeField] private TextAsset itemCsv;
    [SerializeField] private TextAsset customerCsv;
    [SerializeField] private TextAsset caseCsv;

    public IReadOnlyDictionary<string, CsvProduct> Products { get; private set; }
        = new Dictionary<string, CsvProduct>();
    public IReadOnlyDictionary<string, CsvAppraisalItem> Items { get; private set; }
        = new Dictionary<string, CsvAppraisalItem>();
    public IReadOnlyDictionary<string, CsvCustomer> Customers { get; private set; }
        = new Dictionary<string, CsvCustomer>();
    public IReadOnlyList<CsvAppraisalCase> Cases { get; private set; }
        = Array.Empty<CsvAppraisalCase>();
    public bool IsLoaded { get; private set; }

    public bool TryInitialize()
    {
        if (IsLoaded) return true;
        if (productCsv == null || itemCsv == null || customerCsv == null || caseCsv == null)
        {
            Debug.LogError("GameDataManager に4つのCSVを設定してください。", this);
            return false;
        }

        try
        {
            var products = new Dictionary<string, CsvProduct>(StringComparer.Ordinal);
            foreach (var row in CsvTable.Read(productCsv.text, productCsv.name,
                "ProductID", "Name", "Category", "Brand", "ModelNumber", "MarketMin", "MarketMax"))
            {
                string id = row.Required("ProductID");
                int min = row.NonNegativeInt("MarketMin");
                int max = row.NonNegativeInt("MarketMax");
                if (min > max) throw row.Error("MarketMin が MarketMax を超えています。");
                AddUnique(products, id, new CsvProduct(id, row.Required("Name"),
                    row.Text("Category"), row.Text("Brand"), row.Text("ModelNumber"), min, max), row);
            }

            var items = new Dictionary<string, CsvAppraisalItem>(StringComparer.Ordinal);
            foreach (var row in CsvTable.Read(itemCsv.text, itemCsv.name, "ItemID", "ProductID",
                "Authenticity", "Condition", "InspectionPath", "DeskSpritePath", "TruthNote"))
            {
                string id = row.Required("ItemID");
                var product = Resolve(products, row.Required("ProductID"), row, "ProductID");
                AddUnique(items, id, new CsvAppraisalItem(id, product,
                    row.Required("Authenticity"), row.Required("Condition"),
                    row.Required("InspectionPath"), row.Text("DeskSpritePath").Trim(),
                    row.Text("TruthNote")), row);
            }

            var customers = new Dictionary<string, CsvCustomer>(StringComparer.Ordinal);
            foreach (var row in CsvTable.Read(customerCsv.text, customerCsv.name,
                "CustomerID", "Name", "Species", "Personality", "PortraitPath"))
            {
                string id = row.Required("CustomerID");
                AddUnique(customers, id, new CsvCustomer(id, row.Required("Name"),
                    row.Text("Species"), row.Text("Personality"), row.Text("PortraitPath").Trim()), row);
            }

            var cases = new List<CsvAppraisalCase>();
            var caseIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in CsvTable.Read(caseCsv.text, caseCsv.name, "CaseID",
                "CustomerID", "ItemID", "AskingPrice", "MinimumAcceptablePrice",
                "OpeningLine", "DialogueID"))
            {
                string id = row.Required("CaseID");
                if (!caseIds.Add(id)) throw row.Error("CaseID が重複しています: " + id);
                var customer = Resolve(customers, row.Required("CustomerID"), row, "CustomerID");
                var item = Resolve(items, row.Required("ItemID"), row, "ItemID");
                int ask = row.NonNegativeInt("AskingPrice");
                int min = row.NonNegativeInt("MinimumAcceptablePrice");
                if (min > ask) throw row.Error("最低希望価格が希望価格を超えています。");
                cases.Add(new CsvAppraisalCase(id, customer, item, ask, min,
                    row.Text("OpeningLine"), row.Text("DialogueID").Trim()));
            }

            if (cases.Count == 0) throw new FormatException("Case.csv に来店案件がありません。");

            // すべての検証が成功してから公開。中途半端な状態を残さない。
            Products = new System.Collections.ObjectModel.ReadOnlyDictionary<string, CsvProduct>(products);
            Items = new System.Collections.ObjectModel.ReadOnlyDictionary<string, CsvAppraisalItem>(items);
            Customers = new System.Collections.ObjectModel.ReadOnlyDictionary<string, CsvCustomer>(customers);
            Cases = cases.AsReadOnly();
            IsLoaded = true;
            Debug.Log($"CSV読み込み完了: 商品 {products.Count} / 個体 {items.Count} / 客 {customers.Count} / 案件 {cases.Count}", this);
            return true;
        }
        catch (FormatException ex)
        {
            Debug.LogError("ゲームデータのCSVエラー: " + ex.Message, this);
            return false;
        }
    }

    private static void AddUnique<T>(Dictionary<string, T> map, string id, T data, CsvTable.Row row)
    {
        if (map.ContainsKey(id)) throw row.Error("ID が重複しています: " + id);
        map.Add(id, data);
    }

    private static T Resolve<T>(Dictionary<string, T> map, string id, CsvTable.Row row, string column)
    {
        if (!map.TryGetValue(id, out T value))
            throw row.Error(column + " の参照先がありません: " + id);
        return value;
    }
}
