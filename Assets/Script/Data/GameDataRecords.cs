/// <summary>CSVから読み込むマスターデータ。ScriptableObjectは作成不要。</summary>
public sealed class CsvProduct
{
    public string Id { get; }
    public string Name { get; }
    public string Category { get; }
    public string Brand { get; }
    public string ModelNumber { get; }
    public int MarketMin { get; }
    public int MarketMax { get; }

    public CsvProduct(string id, string name, string category, string brand,
        string model, int min, int max)
    {
        Id = id; Name = name; Category = category; Brand = brand;
        ModelNumber = model; MarketMin = min; MarketMax = max;
    }
}

public sealed class CsvAppraisalItem
{
    public string Id { get; }
    public CsvProduct Product { get; }
    public string Authenticity { get; }
    public string Condition { get; }
    public string InspectionPath { get; }
    public string DeskSpritePath { get; }
    public string TruthNote { get; }

    public CsvAppraisalItem(string id, CsvProduct product, string authenticity,
        string condition, string inspectionPath, string deskSpritePath, string truthNote)
    {
        Id = id; Product = product; Authenticity = authenticity; Condition = condition;
        InspectionPath = inspectionPath; DeskSpritePath = deskSpritePath; TruthNote = truthNote;
    }
}

public sealed class CsvCustomer
{
    public string Id { get; }
    public string Name { get; }
    public string Species { get; }
    public string Personality { get; }
    public string PortraitPath { get; }

    public CsvCustomer(string id, string name, string species, string personality, string portraitPath)
    {
        Id = id; Name = name; Species = species; Personality = personality; PortraitPath = portraitPath;
    }
}

public sealed class CsvAppraisalCase
{
    public string Id { get; }
    public CsvCustomer Customer { get; }
    public CsvAppraisalItem Item { get; }
    public int AskingPrice { get; }
    public int MinimumAcceptablePrice { get; }
    public string OpeningLine { get; }
    public string DialogueId { get; }

    public CsvAppraisalCase(string id, CsvCustomer customer, CsvAppraisalItem item,
        int askingPrice, int minimumAcceptablePrice, string openingLine, string dialogueId)
    {
        Id = id; Customer = customer; Item = item; AskingPrice = askingPrice;
        MinimumAcceptablePrice = minimumAcceptablePrice; OpeningLine = openingLine;
        DialogueId = dialogueId;
    }
}
