using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PcInfo.Infrastructure;
using PcInfo.Models;
using PcInfo.Services;

namespace PcInfo.Views;

/// <summary>Visar en sektion av rapporten (Processor, Grafik, Minne …). Samma vy används för alla.</summary>
public partial class SectionView : UserControl
{
    public sealed record RowVm(string Label, string Value, Brush Brush, FontWeight Weight);

    public sealed record GroupVm(
        string Title, string Subtitle, Visibility SubtitleVisibility,
        double Usage, string UsageText, Brush UsageBrush, Visibility UsageVisibility,
        List<RowVm> Rows);

    /// <summary>Ett analysresultat som hör till sidan.</summary>
    public sealed record FindingVm(string Title, string Tip, Visibility TipVisibility, string Icon, Brush Brush, Brush SoftBrush)
    {
        public static FindingVm From(Finding f) => new(
            f.Title, f.Tip, f.Tip.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
            f.Severity switch
            {
                Severity.Good => "",
                Severity.Info => "",
                Severity.Warning => "",
                _ => "",
            },
            Ui.SeverityBrush(f.Severity), Ui.SeveritySoftBrush(f.Severity));
    }

    private readonly string _key;

    private void Glossary_Click(object sender, RoutedEventArgs e)
    {
        var show = GlossaryList.Visibility != Visibility.Visible;
        GlossaryList.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        GlossaryButtonText.Text = show ? L.T("Dölj förklaringarna", "Hide explanations") : L.T("Vad betyder det?", "What does it mean?");
    }

    /// <summary>Vilka analyskategorier som visas på vilken sida.</summary>
    private static readonly Dictionary<string, string[]> CategoryMap = new()
    {
        ["system"] = ["Windows", "Firmware", L.T("Stabilitet", "Stability")],
        ["cpu"] = ["Processor"],
        ["gpu"] = [L.T("Grafik", "Graphics")],
        ["ram"] = [L.T("Minne", "Memory")],
        ["storage"] = [L.T("Lagring", "Storage")],
        ["security"] = [L.T("Säkerhet", "Security")],
        ["network"] = [L.T("Nätverk", "Network")],
        ["battery"] = [L.T("Batteri", "Battery")],
    };

    public SectionView(string key)
    {
        _key = key;
        InitializeComponent();
        var terms = Glossary.For(key);
        GlossaryList.ItemsSource = terms;
        GlossaryCard.Visibility = terms.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Loaded += (_, _) =>
        {
            ReportStore.Changed -= Render;
            ReportStore.Changed += Render;
            Render();
        };
        Unloaded += (_, _) => ReportStore.Changed -= Render;
    }

    private void Render()
    {
        var report = ReportStore.Current;
        var section = report?.Section(_key);
        if (report is null || section is null)
        {
            EmptyText.Visibility = Visibility.Visible;
            Groups.ItemsSource = null;
            Findings.ItemsSource = null;
            return;
        }

        EmptyText.Visibility = Visibility.Collapsed;
        IconText.Text = section.Icon;
        TitleText.Text = section.Title;
        DescriptionText.Text = section.Description;

        var cats = CategoryMap.TryGetValue(_key, out var c) ? c : [];
        Findings.ItemsSource = report.Findings
            .Where(f => cats.Contains(f.Category) && f.Severity != Severity.Good)
            .Select(FindingVm.From)
            .ToList();

        var text = Ui.Res("TextBrush");
        Groups.ItemsSource = section.Groups.Select(g => new GroupVm(
            g.Title,
            g.Subtitle,
            g.Subtitle.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
            g.Usage ?? 0,
            g.UsageText,
            Ui.UsageBrush(g.Usage ?? 0),
            g.Usage is null ? Visibility.Collapsed : Visibility.Visible,
            g.Rows.Select(r => new RowVm(
                r.Label,
                r.Value,
                r.Mark is { } m && m != Severity.Info ? Ui.SeverityBrush(m) : text,
                r.Mark is Severity.Warning or Severity.Critical ? FontWeights.SemiBold : FontWeights.Normal)).ToList()
        )).ToList();
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        var section = ReportStore.Current?.Section(_key);
        if (section is null) return;
        var sb = new StringBuilder();
        sb.AppendLine(section.Title);
        foreach (var g in section.Groups)
        {
            sb.AppendLine();
            sb.AppendLine(g.Subtitle.Length > 0 ? $"{g.Title} – {g.Subtitle}" : g.Title);
            foreach (var r in g.Rows) sb.AppendLine($"  {r.Label}: {r.Value}");
        }
        try
        {
            Clipboard.SetText(sb.ToString());
        }
        catch
        {
            // Urklipp låst av ett annat program.
        }
    }
}
