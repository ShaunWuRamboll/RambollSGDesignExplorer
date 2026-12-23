// #! csharp
// Design Explorer 3D link for Rhino 8 Grasshopper (C# Script component).
// After a Colibri run, press the Button to write <csv>_with_3d.csv beside Colibri's CSV,
// with a threeD column linking each row to its GLB from ColibriGlbExport.cs.
//   ColibriFolder <- the Aggregator's Folder panel
//   GlbFolder     <- the GLB export component's Folder panel
//   Run           <- a Button
// The Colibri CSV is never modified. Same rules as tools/link_glb.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Rhino;
using Grasshopper;
using Grasshopper.Kernel;

public class Script_Instance : GH_ScriptInstance
{
    private void RunScript(string ColibriFolder, string GlbFolder, bool Run, ref object Status, ref object Csv)
    {
        if (!Run) { Status = "Press Run after the Colibri run has finished."; return; }
        try { Status = Link(ColibriFolder, GlbFolder, out var output); Csv = output; }
        catch (Exception e) { Status = "Failed: " + e.Message; }
    }

    private static string Link(string colibriFolder, string glbFolder, out string output)
    {
        output = null;
        if (!Directory.Exists(colibriFolder)) return "Colibri folder not found: " + colibriFolder;
        if (!Directory.Exists(glbFolder)) return "GLB folder not found: " + glbFolder;

        var csvs = Directory.GetFiles(colibriFolder, "*.csv")
            .Where(f => !Path.GetFileNameWithoutExtension(f).EndsWith("_with_3d", StringComparison.OrdinalIgnoreCase)).ToList();
        var input = csvs.FirstOrDefault(f => Path.GetFileName(f).Equals("data.csv", StringComparison.OrdinalIgnoreCase))
            ?? (csvs.Count == 1 ? csvs[0] : null);
        if (input == null) return csvs.Count == 0 ? "No CSV in the Colibri folder." : "Several CSVs found; expected data.csv.";

        var rows = ParseCsv(File.ReadAllText(input));
        if (rows.Count == 0) return "Empty CSV: " + input;
        var header = rows[0];
        var inCols = Enumerable.Range(0, header.Count).Where(i => header[i].StartsWith("in:", StringComparison.OrdinalIgnoreCase)).ToList();
        if (inCols.Count == 0) return "No in: columns in " + Path.GetFileName(input);

        var col = header.FindIndex(h => h.Trim().Equals("threeD", StringComparison.OrdinalIgnoreCase));
        if (col < 0) { header.Add("threeD"); col = header.Count - 1; }

        var available = new HashSet<string>(Directory.GetFiles(glbFolder, "*.glb").Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
        var outDir = Path.GetDirectoryName(Path.GetFullPath(input));
        var models = Path.GetFullPath(glbFolder);
        var invalid = Path.GetInvalidFileNameChars();
        int linked = 0; string firstMissing = null;
        foreach (var row in rows.Skip(1))
        {
            while (row.Count < header.Count) row.Add("");
            var name = new string(string.Join("_", inCols.Select(i => row[i].Replace(" ", ""))).Where(c => !invalid.Contains(c)).ToArray()) + ".glb";
            if (available.Contains(name))
            {
                var rel = Path.GetRelativePath(outDir, Path.Combine(models, name)).Replace('\\', '/');
                row[col] = string.Join("/", rel.Split('/').Select(Uri.EscapeDataString));
                linked++;
            }
            else firstMissing = firstMissing ?? name;
        }

        output = Path.Combine(outDir, Path.GetFileNameWithoutExtension(input) + "_with_3d.csv");
        var sb = new StringBuilder();
        foreach (var row in rows) sb.Append(string.Join(",", row.Select(Quote))).Append("\r\n");
        File.WriteAllText(output, sb.ToString(), new UTF8Encoding(false));

        var total = rows.Count - 1;
        var msg = string.Format("Linked {0} of {1} rows -> {2}", linked, total, Path.GetFileName(output));
        return linked < total ? msg + string.Format("\n{0} rows have no GLB, e.g. {1}", total - linked, firstMissing) : msg;
    }

    private static string Quote(string field) =>
        field.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + field.Replace("\"", "\"\"") + "\"" : field;

    private static List<List<string>> ParseCsv(string text)
    {
        if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false, any = false;
        for (int i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else field.Append(c);
            }
            else if (c == '"') { quoted = true; any = true; }
            else if (c == ',') { row.Add(field.ToString()); field.Clear(); any = true; }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                if (any || field.Length > 0) { row.Add(field.ToString()); rows.Add(row); }
                row = new List<string>(); field.Clear(); any = false;
            }
            else { field.Append(c); any = true; }
        }
        if (any || field.Length > 0) { row.Add(field.ToString()); rows.Add(row); }
        return rows;
    }
}
