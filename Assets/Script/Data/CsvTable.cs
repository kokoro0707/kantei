using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>UTF-8 CSV用。引用符・カンマ・セル内改行、BOM、CRLF/LFに対応する。</summary>
public static class CsvTable
{
    public sealed class Row
    {
        private readonly Dictionary<string, int> columns;
        private readonly string[] values;
        public string Source { get; }
        public int RecordNumber { get; }

        internal Row(string source, int number, Dictionary<string, int> map, string[] fields)
        {
            Source = source;
            RecordNumber = number;
            columns = map;
            values = fields;
        }

        public string Text(string column)
        {
            if (!columns.TryGetValue(column, out int index))
                throw Error("列 " + column + " がありません。");
            return values[index];
        }

        public string Required(string column)
        {
            string value = Text(column).Trim();
            if (value.Length == 0) throw Error(column + " が空です。");
            return value;
        }

        public int NonNegativeInt(string column)
        {
            if (!int.TryParse(Required(column), NumberStyles.None,
                CultureInfo.InvariantCulture, out int value) || value < 0)
                throw Error(column + " は0以上の整数にしてください。");
            return value;
        }

        public FormatException Error(string message)
        {
            return new FormatException($"{Source} レコード {RecordNumber}: {message}");
        }
    }

    public static List<Row> Read(string text, string source, params string[] requiredColumns)
    {
        if (text == null) throw new ArgumentNullException(nameof(text));
        var records = Parse(text, source);
        if (records.Count == 0) throw new FormatException(source + ": ヘッダーがありません。");
        var header = records[0];
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < header.Length; i++)
        {
            string col = header[i].Trim();
            if (col.Length == 0 || map.ContainsKey(col))
                throw new FormatException(source + ": 空または重複した列名: " + col);
            map.Add(col, i);
        }
        foreach (var col in requiredColumns)
            if (!map.ContainsKey(col))
                throw new FormatException(source + ": 必須列 " + col + " がありません。");

        var rows = new List<Row>();
        for (int i = 1; i < records.Count; i++)
        {
            if (records[i].Length != header.Length)
                throw new FormatException($"{source} レコード {i + 1}: 列数がヘッダーと一致しません。");
            rows.Add(new Row(source, i + 1, map, records[i]));
        }
        return rows;
    }

    private static List<string[]> Parse(string text, string source)
    {
        var records = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        bool quoted = false;
        bool afterQuote = false;
        bool fieldStarted = false;

        int start = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0;
        for (int i = start; i < text.Length; i++)
        {
            char ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                        afterQuote = true;
                    }
                }
                else if (ch == '\r')
                {
                    field.Append('\n');
                    if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                }
                else field.Append(ch);
                continue;
            }

            if (ch == ',' || ch == '\r' || ch == '\n')
            {
                fields.Add(field.ToString());
                field.Clear();
                fieldStarted = false;
                afterQuote = false;
                if (ch != ',')
                {
                    if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    AddRecord(records, fields);
                }
                continue;
            }

            if (afterQuote)
                throw new FormatException(source + ": 閉じ引用符の直後に区切り文字以外があります。");
            if (ch == '"')
            {
                if (fieldStarted)
                    throw new FormatException(source + ": 引用符の位置が不正です。");
                quoted = true;
                fieldStarted = true;
            }
            else
            {
                field.Append(ch);
                fieldStarted = true;
            }
        }

        if (quoted) throw new FormatException(source + ": 引用符が閉じられていません。");
        if (fieldStarted || afterQuote || fields.Count > 0)
        {
            fields.Add(field.ToString());
            AddRecord(records, fields);
        }
        return records;
    }

    private static void AddRecord(List<string[]> records, List<string> fields)
    {
        // 完全な空行だけ無視。必要な列が空のレコードは検証で検出する。
        if (fields.Count != 1 || !string.IsNullOrWhiteSpace(fields[0]))
            records.Add(fields.ToArray());
        fields.Clear();
    }
}
