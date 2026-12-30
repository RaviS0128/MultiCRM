using System.Collections.Generic;
using System.Text;

public static class CsvReader
{
    // Handles quotes, commas and new lines inside quoted cells
    public static List<List<string>> Parse(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c != '"') cell.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { row.Add(cell.ToString().Trim()); cell.Length = 0; }
            else if (c == '\n')
            {
                row.Add(cell.ToString().Trim());
                cell.Length = 0;
                rows.Add(row);
                row = new List<string>();
            }
            else if (c != '\r') cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString().Trim());
            rows.Add(row);
        }
        return rows;
    }
}
