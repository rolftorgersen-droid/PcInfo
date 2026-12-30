using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using PcInfo.Infrastructure;
using Format = PcInfo.Infrastructure.Format;
using PcInfo.Models;

namespace PcInfo.Export;

/// <summary>Skapar rapporten som Word-dokument (.docx) med Open XML SDK.</summary>
public static class WordExporter
{
    private const string Ink = "111827";
    private const string Muted = "6B7280";
    private const string Accent = "3B82F6";
    private const string LineColor = "E5E7EB";
    private const string SoftBg = "F3F6FB";

    // A4 i twips (1/20 punkt) och marginaler på 2 cm.
    private const int PageWidth = 11906, PageHeight = 16838, Margin = 1134;
    private const int ContentWidth = PageWidth - 2 * Margin;

    public static void Save(PcReport report, string path)
    {
        using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = doc.AddMainDocumentPart();
        AddStyles(main);

        var body = new Body();
        main.Document = new Document(body);

        doc.PackageProperties.Title = L.T($"Systemrapport – {report.ComputerName}", $"System report – {report.ComputerName}");
        doc.PackageProperties.Creator = $"PcInfo {AppInfo.DisplayVersion}";
        doc.PackageProperties.Created = report.Created;

        // ---- Rubrik ----
        body.Append(Para(L.T("Systemrapport", "System report"), "Title"));
        body.Append(Para(
            [
                RunText(L.T($"{report.ComputerName}  ·  skapad {Format.DateAndTime(report.Created)}  ·  PcInfo {AppInfo.DisplayVersion}", $"{report.ComputerName}  ·  created {Format.DateAndTime(report.Created)}  ·  PcInfo {AppInfo.DisplayVersion}"), color: Muted),
            ]));
        body.Append(Para(
            [
                RunText(L.T("Hälsopoäng: ", "Health score: "), color: Muted, size: 24),
                RunText($"{report.Score}/100", bold: true, color: Format.ScoreHex(report.Score).TrimStart('#'), size: 32),
                RunText($"   {report.Grade}", color: Muted, size: 24),
            ], spacingAfter: 60));
        body.Append(Para(
            [
                RunText(L.T($"{report.Count(Severity.Critical)} allvarliga  ·  ", $"{report.Count(Severity.Critical)} critical  ·  "), color: Format.SeverityHex(Severity.Critical).TrimStart('#'), bold: true),
                RunText(L.T($"{report.Count(Severity.Warning)} varningar  ·  ", $"{report.Count(Severity.Warning)} warnings  ·  "), color: Format.SeverityHex(Severity.Warning).TrimStart('#'), bold: true),
                RunText($"{report.Count(Severity.Info)} tips  ·  ", color: Format.SeverityHex(Severity.Info).TrimStart('#'), bold: true),
                RunText(L.T($"{report.Count(Severity.Good)} styrkor", $"{report.Count(Severity.Good)} strengths"), color: Format.SeverityHex(Severity.Good).TrimStart('#'), bold: true),
            ]));

        // ---- Sammanfattning ----
        body.Append(Para(L.T("Sammanfattning", "Summary"), "Heading1"));
        var summary = NewTable([1700, ContentWidth - 1700], shaded: true);
        foreach (var s in report.Summary)
        {
            var value = new List<OpenXmlElement> { RunText(s.Value, bold: true, color: Ink) };
            if (s.Sub.Length > 0) value.Add(RunText($"   {s.Sub}", color: Muted));
            summary.Append(new TableRow(
                Cell(Para([RunText(s.Label, color: Muted)]), 1700, SoftBg),
                Cell(Para(value), ContentWidth - 1700, SoftBg)));
        }
        body.Append(summary);

        // ---- Analys ----
        body.Append(Para(L.T("Analys och förbättringstips", "Analysis and suggestions"), "Heading1"));
        var findings = NewTable([1300, ContentWidth - 1300], shaded: false);
        foreach (var f in report.Findings)
        {
            var hex = Format.SeverityHex(f.Severity).TrimStart('#');
            var right = new List<Paragraph>
            {
                Para([RunText(f.Title, bold: true, color: Ink), RunText($"   {f.Category}", color: Muted, size: 17)]),
            };
            if (f.Detail.Length > 0) right.Add(Para([RunText(f.Detail)]));
            if (f.Tip.Length > 0) right.Add(Para([RunText(L.T("Tips: ", "Tip: "), bold: true, color: Accent), RunText(f.Tip)]));

            findings.Append(new TableRow(
                Cell(Para([RunText(Format.SeverityText(f.Severity), bold: true, color: "FFFFFF", size: 17)], align: JustificationValues.Center), 1300, hex),
                Cell(right, ContentWidth - 1300, null)));
        }
        body.Append(findings);

        // ---- Detaljer per sektion ----
        foreach (var section in report.Sections)
        {
            body.Append(Para(section.Title, "Heading1"));
            foreach (var g in section.Groups)
            {
                var head = new List<OpenXmlElement> { RunText(g.Title) };
                if (g.Subtitle.Length > 0) head.Add(RunText($"   {g.Subtitle}", color: Muted, size: 18, bold: false));
                body.Append(Para(head, style: "Heading2"));
                if (g.Usage is not null && g.UsageText.Length > 0)
                    body.Append(Para([RunText(g.UsageText, color: Muted)]));
                if (g.Rows.Count == 0) continue;

                var t = NewTable([3000, ContentWidth - 3000], shaded: false);
                foreach (var row in g.Rows)
                {
                    var valueRun = row.Mark is { } m && m != Severity.Info
                        ? RunText(row.Value, bold: true, color: Format.SeverityHex(m).TrimStart('#'))
                        : RunText(row.Value, color: Ink);
                    t.Append(new TableRow(
                        Cell(Para([RunText(row.Label, color: Muted)]), 3000, null),
                        Cell(Para([valueRun]), ContentWidth - 3000, null)));
                }
                body.Append(t);
            }
        }

        body.Append(new SectionProperties(
            new PageSize { Width = (UInt32Value)(uint)PageWidth, Height = (UInt32Value)(uint)PageHeight },
            new PageMargin
            {
                Top = Margin, Bottom = Margin,
                Left = (UInt32Value)(uint)Margin, Right = (UInt32Value)(uint)Margin,
                Header = 600U, Footer = 600U, Gutter = 0U,
            }));

        main.Document.Save();
    }

    // ---------------------------------------------------------------------

    private static Run RunText(string text, bool bold = false, string? color = null, int? size = null)
    {
        var props = new RunProperties();
        if (bold) props.Append(new Bold());
        if (color is not null) props.Append(new Color { Val = color });
        if (size is not null) props.Append(new FontSize { Val = size.Value.ToString() });
        return new Run(props, new Text(text) { Space = SpaceProcessingModeValues.Preserve });
    }

    private static Paragraph Para(string text, string style) =>
        new(new ParagraphProperties(new ParagraphStyleId { Val = style }), new Run(new Text(text)));

    private static Paragraph Para(IEnumerable<OpenXmlElement> runs, string? style) => Para(runs, null, 0, style);

    private static Paragraph Para(IEnumerable<OpenXmlElement> runs, JustificationValues? align = null, int spacingAfter = 0, string? style = null)
    {
        var pPr = new ParagraphProperties();
        if (style is not null) pPr.Append(new ParagraphStyleId { Val = style });
        pPr.Append(new SpacingBetweenLines { Before = "0", After = spacingAfter.ToString() });
        if (align is not null) pPr.Append(new Justification { Val = align.Value });
        var p = new Paragraph(pPr);
        foreach (var r in runs) p.Append(r);
        return p;
    }

    private static Table NewTable(int[] widths, bool shaded)
    {
        var border = shaded ? BorderValues.None : BorderValues.Single;
        var table = new Table(new TableProperties(
            // Elementens ordning måste följa Open XML-schemat, annars klagar Word.
            new TableWidth { Width = ContentWidth.ToString(), Type = TableWidthUnitValues.Dxa },
            new TableBorders(
                new TopBorder { Val = BorderValues.None },
                new LeftBorder { Val = BorderValues.None },
                new BottomBorder { Val = border, Size = 4U, Color = LineColor },
                new RightBorder { Val = BorderValues.None },
                new InsideHorizontalBorder { Val = border, Size = 4U, Color = LineColor },
                new InsideVerticalBorder { Val = BorderValues.None }),
            new TableLayout { Type = TableLayoutValues.Fixed },
            new TableCellMarginDefault(
                new TopMargin { Width = "50", Type = TableWidthUnitValues.Dxa },
                new TableCellLeftMargin { Width = (short)100, Type = TableWidthValues.Dxa },
                new BottomMargin { Width = "50", Type = TableWidthUnitValues.Dxa },
                new TableCellRightMargin { Width = (short)100, Type = TableWidthValues.Dxa })));
        var grid = new TableGrid();
        foreach (var w in widths) grid.Append(new GridColumn { Width = w.ToString() });
        table.Append(grid);
        return table;
    }

    private static TableCell Cell(Paragraph p, int width, string? fill) => Cell(new[] { p }, width, fill);

    private static TableCell Cell(IEnumerable<Paragraph> paragraphs, int width, string? fill)
    {
        var props = new TableCellProperties(new TableCellWidth { Width = width.ToString(), Type = TableWidthUnitValues.Dxa });
        if (fill is not null) props.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = fill });
        props.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Top });
        var cell = new TableCell(props);
        foreach (var p in paragraphs) cell.Append(p);
        return cell;
    }

    private static void AddStyles(MainDocumentPart main)
    {
        var part = main.AddNewPart<StyleDefinitionsPart>();
        var styles = new Styles();

        styles.Append(new DocDefaults(
            new RunPropertiesDefault(new RunPropertiesBaseStyle(
                new RunFonts { Ascii = "Segoe UI", HighAnsi = "Segoe UI", ComplexScript = "Segoe UI", EastAsia = "Segoe UI" },
                new Color { Val = "1F2937" },
                new FontSize { Val = "19" },
                new FontSizeComplexScript { Val = "19" },
                new Languages { Val = L.T("sv-SE", "en-GB") })),
            new ParagraphPropertiesDefault(new ParagraphPropertiesBaseStyle(
                new SpacingBetweenLines { After = "40", Line = "264", LineRule = LineSpacingRuleValues.Auto }))));

        styles.Append(new Style(
            new StyleName { Val = "Normal" },
            new PrimaryStyle())
        { Type = StyleValues.Paragraph, StyleId = "Normal", Default = true });

        styles.Append(Heading("Title", "Title", 44, Ink, 0, 60));
        styles.Append(Heading("Heading1", "heading 1", 28, Accent, 360, 120, 0));
        styles.Append(Heading("Heading2", "heading 2", 22, Ink, 220, 60, 1));

        part.Styles = styles;
        part.Styles.Save();
    }

    private static Style Heading(string id, string name, int halfPoints, string color, int before, int after, int? outline = null)
    {
        var pPr = new StyleParagraphProperties(
            new KeepNext(),
            new SpacingBetweenLines { Before = before.ToString(), After = after.ToString() });
        if (outline is not null) pPr.Append(new OutlineLevel { Val = outline.Value });

        return new Style(
            new StyleName { Val = name },
            new BasedOn { Val = "Normal" },
            new NextParagraphStyle { Val = "Normal" },
            new PrimaryStyle(),
            pPr,
            new StyleRunProperties(
                new Bold(),
                new Color { Val = color },
                new FontSize { Val = halfPoints.ToString() },
                new FontSizeComplexScript { Val = halfPoints.ToString() }))
        { Type = StyleValues.Paragraph, StyleId = id };
    }
}
