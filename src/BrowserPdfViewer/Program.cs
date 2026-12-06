using System.ComponentModel;
using System.Security;

namespace BrowserPdfViewer;

internal static class Program
{
    private const string AppName = "Browser PDF Viewer";

    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        try
        {
            string? path = args.Length switch
            {
                0 => SelectPdf(),
                1 => args[0],
                _ => throw new ArgumentException("PDF ファイルを 1 つ指定してください。")
            };

            if (path is null)
            {
                return 0;
            }

            string pdfUrl = PdfFile.ToFileUrl(path);
            string configPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "BrowserPdfViewer", "config.json");
            AppConfig config = AppConfig.Load(configPath);
            string executable = BrowserDetector.Resolve(config);
            BrowserLauncher.Launch(executable, pdfUrl, config);
            return 0;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException
            or InvalidDataException or UnauthorizedAccessException or SecurityException
            or Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(exception.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static string? SelectPdf()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "PDF ファイルを開く",
            Filter = "PDF ファイル (*.pdf)|*.pdf",
            CheckFileExists = true,
            RestoreDirectory = true
        };
        return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
    }
}
