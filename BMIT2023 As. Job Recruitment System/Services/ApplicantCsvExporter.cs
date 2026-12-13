using System.Text;

namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 8 (additional feature): export any table of rows to CSV. Standalone.
public static class ApplicantCsvExporter
{
    public static byte[] Build(string[] headers, IEnumerable<string[]> rows)
    {
        // static string Esc(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
        // Prevent csv and spreadsheet formula injection.
        static string Esc(string? s)
        {
            s ??= "";
            var trimmed = s.TrimStart();
            if (trimmed.StartsWith('=') || trimmed.StartsWith('+') ||
                trimmed.StartsWith('-') || trimmed.StartsWith('@') ||
                s.StartsWith('\t') || s.StartsWith('\r') || s.StartsWith('\n'))
                s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        var sb = new StringBuilder($"Generated on {DateTime.Now:dd/MM/yyyy HH:mm}\n" + string.Join(',', headers.Select(Esc)) + "\n");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(',', r.Select(Esc)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
