using System.Text;
using PcInfo.Infrastructure;
using PcInfo.Models;

namespace PcInfo.Export;

/// <summary>Rapporten som ren text (för urklipp).</summary>
public static class TextExporter
{
    public static string Create(PcReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine(L.T($"PcInfo {AppInfo.DisplayVersion} – Systemrapport", $"PcInfo {AppInfo.DisplayVersion} – System report"));
        sb.AppendLine(L.T($"Dator: {report.ComputerName}   Skapad: {Format.DateAndTime(report.Created)}", $"Computer: {report.ComputerName}   Created: {Format.DateAndTime(report.Created)}"));
        sb.AppendLine(L.T($"Hälsopoäng: {report.Score}/100 ({report.Grade})", $"Health score: {report.Score}/100 ({report.Grade})"));
        sb.AppendLine(new string('=', 60));
        sb.AppendLine();

        sb.AppendLine(L.T("SAMMANFATTNING", "SUMMARY"));
        foreach (var s in report.Summary)
            sb.AppendLine($"  {s.Label,-12} {s.Value}{(s.Sub.Length > 0 ? $"  ({s.Sub})" : "")}");
        sb.AppendLine();

        sb.AppendLine(L.T("ANALYS OCH TIPS", "ANALYSIS AND TIPS"));
        foreach (var f in report.Findings)
        {
            sb.AppendLine($"  [{Format.SeverityText(f.Severity)}] {f.Category}: {f.Title}");
            if (f.Detail.Length > 0) sb.AppendLine($"      {f.Detail}");
            if (f.Tip.Length > 0) sb.AppendLine(L.T($"      Tips: {f.Tip}", $"      Tip: {f.Tip}"));
        }
        sb.AppendLine();

        foreach (var section in report.Sections)
        {
            sb.AppendLine(section.Title.ToUpperInvariant());
            foreach (var g in section.Groups)
            {
                sb.AppendLine($"  {g.Title}{(g.Subtitle.Length > 0 ? $" – {g.Subtitle}" : "")}");
                foreach (var row in g.Rows)
                    sb.AppendLine($"    {row.Label,-30} {row.Value}");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
