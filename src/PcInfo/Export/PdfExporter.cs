using PcInfo.Infrastructure;
using PcInfo.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PcInfo.Export;

/// <summary>Skapar rapporten som PDF med QuestPDF.</summary>
public static class PdfExporter
{
    private const string Ink = "#111827";
    private const string Body = "#1F2937";
    private const string Muted = "#6B7280";
    private const string Line = "#E5E7EB";
    private const string Accent = "#3B82F6";
    private const string SoftBg = "#F3F6FB";

    static PdfExporter()
    {
        // Gratis Community-licens: privatpersoner, ideella och företag under 1 MUSD i omsättning.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static void Save(PcReport report, string path, byte[]? logoPng)
    {
        Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(34);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(t => t.FontSize(9.5f).FontColor(Body));

                page.Header().Element(c => Header(c, report, logoPng));
                page.Content().PaddingTop(14).Element(c => Content(c, report));
                page.Footer().PaddingTop(8).Row(row =>
                {
                    row.RelativeItem().Text($"PcInfo {AppInfo.DisplayVersion} · {report.ComputerName} · {Format.DateAndTime(report.Created)}")
                        .FontSize(7.5f).FontColor(Muted);
                    row.ConstantItem(80).AlignRight().Text(t =>
                    {
                        t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Muted));
                        t.Span(L.T("Sida ", "Page "));
                        t.CurrentPageNumber();
                        t.Span(L.T(" av ", " of "));
                        t.TotalPages();
                    });
                });
            });
        }).GeneratePdf(path);
    }

    private static void Header(IContainer c, PcReport report, byte[]? logo)
    {
        c.BorderBottom(1.5f).BorderColor(Accent).PaddingBottom(10).Row(row =>
        {
            if (logo is not null) row.ConstantItem(40).Height(40).Image(logo);
            row.RelativeItem().PaddingLeft(logo is null ? 0 : 12).Column(col =>
            {
                col.Item().Text(L.T("Systemrapport", "System report")).FontSize(18).Bold().FontColor(Ink);
                col.Item().Text(L.T($"{report.ComputerName} · skapad {Format.DateAndTime(report.Created)}", $"{report.ComputerName} · created {Format.DateAndTime(report.Created)}")).FontColor(Muted);
            });
            row.ConstantItem(120).AlignRight().AlignMiddle().Column(col =>
            {
                col.Item().AlignRight().Text($"{report.Score}/100").FontSize(20).Bold().FontColor(Format.ScoreHex(report.Score));
                col.Item().AlignRight().Text(report.Grade).FontSize(9).FontColor(Muted);
            });
        });
    }

    private static void Content(IContainer c, PcReport report)
    {
        c.Column(col =>
        {
            col.Spacing(6);

            // ---- Sammanfattning ----
            col.Item().Element(x => Heading(x, L.T("Sammanfattning", "Summary")));
            col.Item().Background(SoftBg).Padding(10).Table(t =>
            {
                t.ColumnsDefinition(cd => { cd.ConstantColumn(80); cd.RelativeColumn(); });
                foreach (var s in report.Summary)
                {
                    t.Cell().PaddingVertical(3).Text(s.Label).FontColor(Muted);
                    t.Cell().PaddingVertical(3).Text(x =>
                    {
                        x.Span(s.Value).SemiBold().FontColor(Ink);
                        if (s.Sub.Length > 0) x.Span($"   {s.Sub}").FontColor(Muted);
                    });
                }
            });

            col.Item().PaddingTop(4).Row(row =>
            {
                void Count(Severity sev, string label)
                {
                    row.RelativeItem().Border(0.75f).BorderColor(Line).Padding(8).Column(cc =>
                    {
                        cc.Item().Text(report.Count(sev).ToString()).FontSize(16).Bold().FontColor(Format.SeverityHex(sev));
                        cc.Item().Text(label).FontSize(8.5f).FontColor(Muted);
                    });
                }
                Count(Severity.Critical, L.T("Allvarliga problem", "Critical problems"));
                row.ConstantItem(6);
                Count(Severity.Warning, L.T("Varningar", "Warnings"));
                row.ConstantItem(6);
                Count(Severity.Info, "Tips");
                row.ConstantItem(6);
                Count(Severity.Good, L.T("Styrkor", "Strengths"));
            });

            // ---- Analys ----
            col.Item().PaddingTop(10).Element(x => Heading(x, L.T("Analys och förbättringstips", "Analysis and suggestions")));
            if (report.Findings.Count == 0)
                col.Item().Text(L.T("Inga anmärkningar.", "No remarks.")).FontColor(Muted);
            foreach (var f in report.Findings)
            {
                col.Item().ShowEntire().BorderBottom(0.5f).BorderColor(Line).PaddingBottom(6).Row(row =>
                {
                    row.ConstantItem(64).AlignTop().PaddingTop(1).Background(Format.SeverityHex(f.Severity)).PaddingVertical(2)
                        .AlignCenter().Text(Format.SeverityText(f.Severity)).FontSize(7.5f).Bold().FontColor(Colors.White);
                    row.RelativeItem().PaddingLeft(10).Column(cc =>
                    {
                        cc.Item().Text(t =>
                        {
                            t.Span(f.Title).SemiBold().FontColor(Ink);
                            t.Span($"   {f.Category}").FontSize(8).FontColor(Muted);
                        });
                        if (f.Detail.Length > 0) cc.Item().PaddingTop(1).Text(f.Detail);
                        if (f.Tip.Length > 0)
                            cc.Item().PaddingTop(2).Text(t =>
                            {
                                t.Span(L.T("Tips: ", "Tip: ")).SemiBold().FontColor(Accent);
                                t.Span(f.Tip);
                            });
                    });
                });
            }

            // ---- Detaljer ----
            foreach (var section in report.Sections)
            {
                col.Item().PaddingTop(12).Element(x => Heading(x, section.Title));
                foreach (var g in section.Groups)
                {
                    col.Item().EnsureSpace(70).PaddingTop(4).Column(gc =>
                    {
                        gc.Item().Text(t =>
                        {
                            t.Span(g.Title).SemiBold().FontSize(10.5f).FontColor(Ink);
                            if (g.Subtitle.Length > 0) t.Span($"   {g.Subtitle}").FontSize(8.5f).FontColor(Muted);
                        });
                        if (g.Usage is { } u)
                        {
                            gc.Item().PaddingTop(4).Row(r =>
                            {
                                var pct = (float)Math.Clamp(u, 0, 100);
                                var hex = pct >= 90 ? "#EF4444" : pct >= 80 ? "#F59E0B" : Accent;
                                r.RelativeItem().AlignMiddle().Height(6).Row(bar =>
                                {
                                    if (pct > 0) bar.RelativeItem(Math.Max(pct, 0.5f)).Background(hex);
                                    if (pct < 100) bar.RelativeItem(Math.Max(100 - pct, 0.5f)).Background(Line);
                                });
                                r.ConstantItem(170).PaddingLeft(8).AlignMiddle().Text(g.UsageText).FontSize(8.5f).FontColor(Muted);
                            });
                        }
                        if (g.Rows.Count > 0)
                        {
                            gc.Item().PaddingTop(3).Table(t =>
                            {
                                t.ColumnsDefinition(cd => { cd.ConstantColumn(170); cd.RelativeColumn(); });
                                foreach (var row in g.Rows)
                                {
                                    t.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(2.5f).Text(row.Label).FontColor(Muted);
                                    var cell = t.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(2.5f);
                                    if (row.Mark is { } m && m != Severity.Info)
                                        cell.Text(row.Value).FontColor(Format.SeverityHex(m)).SemiBold();
                                    else
                                        cell.Text(row.Value).FontColor(Ink);
                                }
                            });
                        }
                    });
                }
            }
        });
    }

    private static void Heading(IContainer c, string text) =>
        c.PaddingBottom(2).Text(text).FontSize(13).Bold().FontColor(Accent);
}
