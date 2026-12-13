using System.Text;

namespace BMIT2023_As._Job_Recruitment_System.Services;

// Module 8 (additional feature): export a table to PDF. Standalone - no package needed
// (plain text table, Helvetica, ASCII only, auto page break).
public static class ApplicantPdfExporter
{
    public static byte[] Build(string title, string[] headers, IEnumerable<string[]> rows)
    {
        const int perPage = 40;
        var all = rows.ToList();
        int pages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)perPage));
        double colW = 515.0 / headers.Length;
        int maxChars = (int)(colW / 5.0);

        static string Esc(string? s, int max)
        {
            var t = new string((s ?? "").Select(c => c < 32 || c > 126 ? '?' : c).ToArray());
            if (t.Length > max) t = t[..Math.Max(0, max - 1)] + ".";
            return t.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        var ms = new MemoryStream();
        var offsets = new List<int>();
        void W(string s) => ms.Write(Encoding.Latin1.GetBytes(s));
        void Obj(int n, string body) { offsets.Add((int)ms.Position); W($"{n} 0 obj\n{body}\nendobj\n"); }

        W("%PDF-1.4\n");
        Obj(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Obj(2, $"<< /Type /Pages /Count {pages} /Kids [{string.Join(' ', Enumerable.Range(0, pages).Select(i => $"{5 + 2 * i} 0 R"))}] >>");
        Obj(3, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
        Obj(4, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");

        for (int p = 0; p < pages; p++)
        {
            var sb = new StringBuilder();
            sb.Append($"BT /F2 14 Tf 40 800 Td ({Esc(title, 60)} - page {p + 1}/{pages}) Tj ET\n");
            sb.Append($"BT /F1 9 Tf 40 785 Td (Generated on {DateTime.Now:dd/MM/yyyy HH:mm}) Tj ET\n");
            for (int c = 0; c < headers.Length; c++)
            {
                sb.Append($"BT /F2 9 Tf {40 + c * colW:0} 770 Td ({Esc(headers[c], maxChars)}) Tj ET\n");
            }
            int y = 752;
            foreach (var r in all.Skip(p * perPage).Take(perPage))
            {
                for (int c = 0; c < headers.Length && c < r.Length; c++)
                {
                    sb.Append($"BT /F1 9 Tf {40 + c * colW:0} {y} Td ({Esc(r[c], maxChars)}) Tj ET\n");
                }
                y -= 16;
            }

            Obj(5 + 2 * p, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents {6 + 2 * p} 0 R /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> >>");
            Obj(6 + 2 * p, $"<< /Length {sb.Length} >>\nstream\n{sb}endstream");
        }

        int xref = (int)ms.Position;
        W($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) W($"{o:D10} 00000 n \n");
        W($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");

        return ms.ToArray();
    }
}
