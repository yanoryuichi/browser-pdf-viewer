namespace BrowserPdfViewer.Tests;

[TestClass]
public sealed class BrowserDetectorTests
{
    [TestMethod]
    public void ExplicitExecutableTakesPriorityOverAllDiscovery()
    {
        const string path = @"C:\Custom Edge\edge-wrapper.exe";
        var config = new AppConfig { BrowserExecutable = path };

        Assert.AreEqual(path, BrowserDetector.Resolve(config,
            _ => throw new AssertFailedException("Unexpected registry lookup."), [], candidate => candidate == path));
    }

    [TestMethod]
    public void MissingExplicitExecutableDoesNotFallBack()
    {
        var config = new AppConfig { BrowserExecutable = @"C:\Missing\edge.exe" };

        Assert.ThrowsExactly<FileNotFoundException>(() => BrowserDetector.Resolve(config,
            _ => throw new AssertFailedException("Unexpected registry lookup."), [], _ => false));
    }

    [TestMethod]
    public void UsesFirstExistingAppPathsEntryBeforeStandardLocations()
    {
        const string preferredPath = @"C:\Registered Chrome\chrome.exe";
        var config = new AppConfig { Browser = "chrome" };

        string executable = BrowserDetector.Resolve(config, name =>
        {
            Assert.AreEqual("chrome.exe", name);
            return [@"C:\Old Chrome\chrome.exe", "chrome.exe", @"C:\Wrong\msedge.exe", preferredPath];
        }, [@"C:\Program Files"], candidate => candidate == preferredPath ||
            candidate == @"C:\Program Files\Google\Chrome\Application\chrome.exe");

        Assert.AreEqual(preferredPath, executable);
    }

    [TestMethod]
    [DataRow(@"C:\Program Files")]
    [DataRow(@"C:\Program Files (x86)")]
    [DataRow(@"C:\Users\PDF Viewer\AppData\Local")]
    public void SearchesEachStandardRoot(string installationRoot)
    {
        string path = Path.Combine(installationRoot, @"Microsoft\Edge\Application\msedge.exe");

        Assert.AreEqual(path, BrowserDetector.Resolve(new AppConfig(), _ => [@"C:\Missing\msedge.exe"],
            [@"C:\Program Files", @"C:\Program Files (x86)", @"C:\Users\PDF Viewer\AppData\Local"],
            candidate => candidate == path));
    }

    [TestMethod]
    public void MissingBrowserIsReported()
    {
        Assert.ThrowsExactly<FileNotFoundException>(() => BrowserDetector.Resolve(
            new AppConfig(), _ => [], [@"C:\Program Files"], _ => false));
    }
}
