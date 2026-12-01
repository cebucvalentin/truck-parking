using System.Text;

namespace ParkingApp.Services.Services;

public static class CsvWriter
{
    public static string Write(IEnumerable<string> header, IEnumerable<IEnumerable<string>> rows)
    {
        var sb = new StringBuilder();
        AppendRow(sb, header);
        foreach (var row in rows)
        {
            AppendRow(sb, row);
        }
        return sb.ToString();
    }

    private static void AppendRow(StringBuilder sb, IEnumerable<string> fields)
    {
        sb.AppendJoin(',', fields.Select(EscapeField));
        sb.Append("\r\n");
    }

    private static string EscapeField(string field)
    {
        // Neutralize characters spreadsheet apps treat as formula triggers.
        if (field.Length > 0 && "=+-@".Contains(field[0]))
        {
            field = "'" + field;
        }

        var needsQuoting = field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r');
        return needsQuoting ? $"\"{field.Replace("\"", "\"\"")}\"" : field;
    }
}
