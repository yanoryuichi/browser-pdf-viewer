[assembly: DoNotParallelize]

namespace BrowserPdfViewer.Tests;

[TestClass]
public sealed class PdfFileTests
{
    [TestMethod]
    public void RelativeAndAbsolutePathsResolveToTheSameUrl()
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "report.PDF");
        File.WriteAllText(path, "");

        // The launcher resolves relative input against the current working directory.
        string originalDirectory = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(directory.FullPath);
            string url = PdfFile.ToFileUrl(@".\report.PDF");
            Assert.AreEqual(PdfFile.ToFileUrl(path), url);
            Assert.AreEqual(path, new Uri(url).LocalPath);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
        }
    }

    [TestMethod]
    public void EscapesJapaneseSpacesAndLiteralReservedCharacters()
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "資料 #1+%20&[確定].pdf");
        File.WriteAllText(path, "");

        string url = PdfFile.ToFileUrl(path);

        StringAssert.StartsWith(url, "file:///");
        StringAssert.EndsWith(url, "/%E8%B3%87%E6%96%99%20%231%2B%2520%26%5B%E7%A2%BA%E5%AE%9A%5D.pdf");
        Assert.AreEqual(path, new Uri(url).LocalPath);
    }

    [TestMethod]
    [DataRow(@"\\server\share name\日本 #.pdf", "file://server/share%20name/%E6%97%A5%E6%9C%AC%20%23.pdf")]
    [DataRow(@"\\?\UNC\server\share\report.pdf", "file://server/share/report.pdf")]
    [DataRow(@"\\?\C:\report.pdf", "file:///C:/report.pdf")]
    public void EncodesNetworkAndExtendedPathsWithoutAccessingThem(string path, string url) =>
        Assert.AreEqual(url, PdfFile.EncodeFullPath(path));

    [TestMethod]
    public void RejectsMissingFilesAndDirectoriesWithPdfExtension()
    {
        using var directory = new TestDirectory();
        string folder = Directory.CreateDirectory(Path.Combine(directory.FullPath, "folder.pdf")).FullName;
        Assert.ThrowsExactly<FileNotFoundException>(() => PdfFile.ToFileUrl(folder));
        Assert.ThrowsExactly<FileNotFoundException>(
            () => PdfFile.ToFileUrl(Path.Combine(directory.FullPath, "missing.pdf")));
    }

    [TestMethod]
    public void RejectsWrongExtensionAndEmptyPath()
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "report.txt");
        File.WriteAllText(path, "");
        Assert.ThrowsExactly<ArgumentException>(() => PdfFile.ToFileUrl(path));
        Assert.ThrowsExactly<ArgumentException>(() => PdfFile.ToFileUrl(" "));
    }
}
