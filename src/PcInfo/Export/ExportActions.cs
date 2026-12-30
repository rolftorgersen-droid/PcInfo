using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using PcInfo.Infrastructure;
using PcInfo.Models;
using PcInfo.Services;

namespace PcInfo.Export;

public enum ExportFormat
{
    Pdf,
    Word,
}

/// <summary>Spara-dialog och export som används från flera vyer.</summary>
public static class ExportActions
{
    public static async Task SaveAsync(ExportFormat format)
    {
        var owner = Application.Current.MainWindow;
        var report = ReportStore.Current;
        if (report is null)
        {
            MessageBox.Show(owner, L.T("Informationen samlas fortfarande in. Försök igen om en stund.", "The information is still being collected. Try again in a moment."), AppInfo.Name);
            return;
        }

        var pdf = format == ExportFormat.Pdf;
        var dlg = new SaveFileDialog
        {
            Title = pdf ? L.T("Spara rapport som PDF", "Save report as PDF") : L.T("Spara rapport som Word", "Save report as Word"),
            Filter = pdf ? L.T("PDF-dokument (*.pdf)|*.pdf", "PDF document (*.pdf)|*.pdf") : L.T("Word-dokument (*.docx)|*.docx", "Word document (*.docx)|*.docx"),
            DefaultExt = pdf ? ".pdf" : ".docx",
            FileName = $"PcInfo-{SafeName(report.ComputerName)}-{report.Created:yyyy-MM-dd}",
            InitialDirectory = Directory.Exists(AppSettings.Current.ReportFolder)
                ? AppSettings.Current.ReportFolder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (dlg.ShowDialog(owner) != true) return;
        var path = dlg.FileName;
        if (System.IO.Path.GetDirectoryName(path) is { Length: > 0 } folder)
        {
            AppSettings.Current.ReportFolder = folder;
            AppSettings.Current.Save();
        }

        var logo = pdf ? LoadLogo() : null;
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            await Task.Run(() =>
            {
                if (pdf) PdfExporter.Save(report, path, logo);
                else WordExporter.Save(report, path);
            });
        }
        catch (IOException ex)
        {
            Mouse.OverrideCursor = null;
            MessageBox.Show(owner, L.T($"Filen kunde inte sparas. Är den öppen i ett annat program?\n\n{ex.Message}", $"The file could not be saved. Is it open in another program?\n\n{ex.Message}"),
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            MessageBox.Show(owner, L.T($"Rapporten kunde inte skapas:\n\n{ex.Message}", $"The report could not be created:\n\n{ex.Message}"),
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }

        var answer = MessageBox.Show(owner, L.T($"Rapporten sparades:\n{path}\n\nVill du öppna den nu?", $"The report was saved:\n{path}\n\nDo you want to open it now?"),
            AppInfo.Name, MessageBoxButton.YesNo, MessageBoxImage.Information);
        if (answer == MessageBoxResult.Yes) Ui.OpenFile(path);
    }

    public static bool CopyText()
    {
        if (ReportStore.Current is not { } report) return false;
        try
        {
            Clipboard.SetText(TextExporter.Create(report));
            return true;
        }
        catch
        {
            // Urklipp kan vara låst av ett annat program.
            return false;
        }
    }

    private static byte[]? LoadLogo()
    {
        try
        {
            var info = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/AppIcon.png"));
            if (info is null) return null;
            using var ms = new MemoryStream();
            using (var s = info.Stream) s.CopyTo(ms);
            return ms.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private static string SafeName(string s)
    {
        foreach (var c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s;
    }
}
