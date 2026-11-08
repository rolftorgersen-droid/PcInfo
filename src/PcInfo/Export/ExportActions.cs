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
            MessageBox.Show(owner, "Informationen samlas fortfarande in. Försök igen om en stund.", AppInfo.Name);
            return;
        }

        var pdf = format == ExportFormat.Pdf;
        var dlg = new SaveFileDialog
        {
            Title = pdf ? "Spara rapport som PDF" : "Spara rapport som Word",
            Filter = pdf ? "PDF-dokument (*.pdf)|*.pdf" : "Word-dokument (*.docx)|*.docx",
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
            MessageBox.Show(owner, $"Filen kunde inte sparas. Är den öppen i ett annat program?\n\n{ex.Message}",
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            MessageBox.Show(owner, $"Rapporten kunde inte skapas:\n\n{ex.Message}",
                AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }

        var answer = MessageBox.Show(owner, $"Rapporten sparades:\n{path}\n\nVill du öppna den nu?",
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
