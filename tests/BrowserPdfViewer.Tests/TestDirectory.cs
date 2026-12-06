namespace BrowserPdfViewer.Tests;

internal sealed class TestDirectory : IDisposable
{
    internal string FullPath { get; } =
        Directory.CreateTempSubdirectory("BrowserPdfViewer.Tests.").FullName;

    public void Dispose() => Directory.Delete(FullPath, recursive: true);
}
