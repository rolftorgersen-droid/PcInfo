using System.Windows;
using System.Windows.Controls;
using PcInfo.Export;
using PcInfo.Services;

namespace PcInfo.Views;

public partial class ReportView : UserControl
{
    public ReportView()
    {
        InitializeComponent();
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
        Preview.Text = ReportStore.Current is { } r ? TextExporter.Create(r) : L.T("Informationen samlas in…", "Collecting information…");
    }

    private async void SavePdf_Click(object sender, RoutedEventArgs e) => await ExportActions.SaveAsync(ExportFormat.Pdf);

    private async void SaveWord_Click(object sender, RoutedEventArgs e) => await ExportActions.SaveAsync(ExportFormat.Word);

    private async void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (!ExportActions.CopyText()) return;
        CopiedText.Visibility = Visibility.Visible;
        await Task.Delay(2000);
        CopiedText.Visibility = Visibility.Collapsed;
    }
}
