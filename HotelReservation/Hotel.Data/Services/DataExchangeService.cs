using System.Text;
using ClosedXML.Excel;
using Hotel.Data.Models;

namespace Hotel.Data.Services;

/// <summary>Import / export des clients en CSV et Excel.</summary>
public class DataExchangeService
{
    private static readonly string[] Headers = { "Nom", "Email", "Telephone", "CIN" };

    public void ExportClientsCsv(string path)
    {
        using var db = new HotelDbContext();
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", Headers));
        foreach (var c in db.Clients.OrderBy(c => c.FullName).ToList())
            sb.AppendLine(string.Join(";", Esc(c.FullName), Esc(c.Email), Esc(c.Phone), Esc(c.Cin)));
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        AppLogger.Info("Export CSV des clients : " + path);
    }

    public void ExportClientsExcel(string path)
    {
        using var db = new HotelDbContext();
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Clients");
        for (int i = 0; i < Headers.Length; i++) ws.Cell(1, i + 1).Value = Headers[i];
        int row = 2;
        foreach (var c in db.Clients.OrderBy(c => c.FullName).ToList())
        {
            ws.Cell(row, 1).Value = c.FullName; ws.Cell(row, 2).Value = c.Email;
            ws.Cell(row, 3).Value = c.Phone; ws.Cell(row, 4).Value = c.Cin;
            row++;
        }
        ws.Row(1).Style.Font.Bold = true;
        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
        AppLogger.Info("Export Excel des clients : " + path);
    }

    /// <summary>Importe un fichier .csv ou .xlsx. Retourne (ajoutés, ignorés).</summary>
    public (int Added, int Skipped) ImportClients(string path)
    {
        var rows = path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ? ReadExcel(path) : ReadCsv(path);
        int added = 0, skipped = 0;
        using var db = new HotelDbContext();
        foreach (var r in rows)
        {
            if (r.Length < 2 || string.IsNullOrWhiteSpace(r[0]) || string.IsNullOrWhiteSpace(r[1])
                || db.Clients.Any(c => c.Email == r[1].Trim())) { skipped++; continue; }
            db.Clients.Add(new Client { FullName = r[0].Trim(), Email = r[1].Trim(),
                Phone = r.Length > 2 ? r[2].Trim() : "", Cin = r.Length > 3 ? r[3].Trim() : "" });
            added++;
        }
        db.SaveChanges();
        AppLogger.Info($"Import clients : {added} ajouté(s), {skipped} ignoré(s)");
        return (added, skipped);
    }

    private static List<string[]> ReadCsv(string path) =>
        File.ReadAllLines(path, Encoding.UTF8).Skip(1).Where(l => l.Trim().Length > 0).Select(SplitCsv).ToList();

    private static List<string[]> ReadExcel(string path)
    {
        using var wb = new XLWorkbook(path);
        return wb.Worksheet(1).RowsUsed().Skip(1)
                 .Select(r => new[] { r.Cell(1).GetString(), r.Cell(2).GetString(), r.Cell(3).GetString(), r.Cell(4).GetString() })
                 .ToList();
    }

    private static string Esc(string v) => v != null && (v.Contains(';') || v.Contains('"'))
        ? "\"" + v.Replace("\"", "\"\"") + "\"" : v ?? "";

    private static string[] SplitCsv(string line)
    {
        var res = new List<string>(); var cur = new StringBuilder(); bool q = false;
        foreach (char ch in line)
        {
            if (ch == '"') q = !q;
            else if (ch == ';' && !q) { res.Add(cur.ToString()); cur.Clear(); }
            else cur.Append(ch);
        }
        res.Add(cur.ToString());
        return res.ToArray();
    }
}
