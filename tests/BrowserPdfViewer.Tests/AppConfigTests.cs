using System.Text.Json;

namespace BrowserPdfViewer.Tests;

[TestClass]
public sealed class AppConfigTests
{
    [TestMethod]
    public void CreatesAndReloadsDefaults()
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "settings", "config.json");

        AppConfig config = AppConfig.Load(path);

        Assert.AreEqual("edge", config.Browser);
        Assert.IsNull(config.BrowserExecutable);
        Assert.IsTrue(config.IsolatedProfile);
        Assert.IsEmpty(config.BrowserArguments);
        using JsonDocument saved = JsonDocument.Parse(File.ReadAllText(path));
        Assert.AreEqual("edge", saved.RootElement.GetProperty("browser").GetString());
        Assert.AreEqual(JsonValueKind.Null, saved.RootElement.GetProperty("browserExecutable").ValueKind);
        Assert.AreEqual(0, saved.RootElement.GetProperty("browserArguments").GetArrayLength());
        Assert.AreEqual(config.Browser, AppConfig.Load(path).Browser);
    }

    [TestMethod]
    public async Task ConcurrentLoadsCreateOneCompleteConfig()
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "settings", "config.json");
        Task<AppConfig>[] loads = Enumerable.Range(0, 12)
            .Select(_ => Task.Run(() => AppConfig.Load(path)))
            .ToArray();

        AppConfig[] configs = await Task.WhenAll(loads);

        Assert.IsTrue(configs.All(config => config.Browser == "edge"));
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(Path.GetDirectoryName(path)!));
    }

    [TestMethod]
    public void LoadsCustomSettingsWithoutRewritingThem()
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "config.json");
        const string json = """
            {
              "browser": "chrome",
              "browserExecutable": "C:\\My Browser\\chrome.exe",
              "isolatedProfile": false,
              "browserArguments": ["--lang=ja", "--test-option=space here"]
            }
            """;
        File.WriteAllText(path, json);

        AppConfig config = AppConfig.Load(path);

        Assert.AreEqual("chrome", config.Browser);
        Assert.AreEqual(@"C:\My Browser\chrome.exe", config.BrowserExecutable);
        Assert.IsFalse(config.IsolatedProfile);
        CollectionAssert.AreEqual(new[] { "--lang=ja", "--test-option=space here" }, config.BrowserArguments);
        Assert.AreEqual(json, File.ReadAllText(path));
    }

    [TestMethod]
    [DataRow("{")]
    [DataRow("null")]
    [DataRow("""{"browser":"firefox"}""")]
    [DataRow("""{"browser":null}""")]
    [DataRow("""{"browser":"edge","browser":"chrome"}""")]
    [DataRow("""{"isolatedProfile":"true"}""")]
    [DataRow("""{"unknown":false}""")]
    [DataRow("""{"browserExecutable":"chrome.exe"}""")]
    [DataRow("""{"browserExecutable":"C:\\chrome.txt"}""")]
    [DataRow("""{"browserArguments":null}""")]
    [DataRow("""{"browserArguments":[null]}""")]
    [DataRow("""{"browserArguments":["--APP=example"]}""")]
    [DataRow("""{"browserArguments":["--app-id=value"]}""")]
    [DataRow("""{"browserArguments":["--user-data-dir=C:\\tmp"]}""")]
    [DataRow("""{"browserArguments":["--profile-directory=Default"]}""")]
    [DataRow("""{"browserArguments":["/app=example"]}""")]
    [DataRow("""{"browserArguments":["-app=example"]}""")]
    [DataRow("""{"browserArguments":["https://example.com"]}""")]
    [DataRow("""{"browserArguments":["--"]}""")]
    public void RejectsInvalidConfigAndKeepsOriginalFile(string json)
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "config.json");
        File.WriteAllText(path, json);

        InvalidDataException exception = Assert.ThrowsExactly<InvalidDataException>(() => AppConfig.Load(path));

        StringAssert.Contains(exception.Message, path);
        Assert.AreEqual(json, File.ReadAllText(path));
    }
}
