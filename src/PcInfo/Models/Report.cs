namespace PcInfo.Models;

public enum Severity
{
    Good,
    Info,
    Warning,
    Critical,
}

/// <summary>Ett resultat från analysen: en styrka, en upplysning, en svaghet eller ett allvarligt problem.</summary>
public sealed record Finding(Severity Severity, string Category, string Title, string Detail, string Tip = "");

/// <summary>En rad "Etikett: värde" i en grupp.</summary>
public sealed record InfoRow(string Label, string Value, Severity? Mark = null);

/// <summary>En grupp rader, t.ex. ett grafikkort eller en minnesmodul. Kan ha en användningsstapel.</summary>
public sealed class InfoGroup
{
    public InfoGroup(string title, string subtitle = "")
    {
        Title = title;
        Subtitle = subtitle;
    }

    public string Title { get; }
    public string Subtitle { get; }
    public List<InfoRow> Rows { get; } = [];

    /// <summary>Användning 0–100 (visas som stapel), eller null.</summary>
    public double? Usage { get; set; }
    public string UsageText { get; set; } = "";

    public InfoGroup Add(string label, string? value, Severity? mark = null)
    {
        if (!string.IsNullOrWhiteSpace(value)) Rows.Add(new InfoRow(label, value.Trim(), mark));
        return this;
    }
}

/// <summary>En flik/rubrik i rapporten, t.ex. "Processor".</summary>
public sealed class InfoSection
{
    public InfoSection(string key, string title, string description, string icon)
    {
        Key = key;
        Title = title;
        Description = description;
        Icon = icon;
    }

    public string Key { get; }
    public string Title { get; }
    public string Description { get; }
    /// <summary>Tecken i Segoe Fluent Icons.</summary>
    public string Icon { get; }
    public List<InfoGroup> Groups { get; } = [];
}

/// <summary>Kort sammanfattning som visas på översikten och först i rapporten.</summary>
public sealed record SummaryItem(string Key, string Label, string Value, string Sub);

/// <summary>Den färdiga rapporten.</summary>
public sealed class PcReport
{
    public required RawData Raw { get; init; }
    public required List<SummaryItem> Summary { get; init; }
    public required List<InfoSection> Sections { get; init; }
    public required List<Finding> Findings { get; init; }
    public required int Score { get; init; }

    public DateTime Created => Raw.Collected;
    public string ComputerName => Raw.Machine.ComputerName;

    public string Grade => Score switch
    {
        >= 90 => L.T("Utmärkt", "Excellent"),
        >= 75 => L.T("Bra", "Good"),
        >= 60 => L.T("Godkänt", "Fair"),
        >= 40 => L.T("Behöver åtgärdas", "Needs attention"),
        _ => L.T("Dåligt", "Poor"),
    };

    public int Count(Severity s) => Findings.Count(f => f.Severity == s);

    public InfoSection? Section(string key) => Sections.FirstOrDefault(s => s.Key == key);
}
