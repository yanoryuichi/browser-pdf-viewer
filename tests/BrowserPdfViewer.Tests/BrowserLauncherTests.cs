using System.Diagnostics;

namespace BrowserPdfViewer.Tests;

[TestClass]
public sealed class BrowserLauncherTests
{
    [TestMethod]
    [DataRow("edge", "Edge", "--disable-features=msImplicitSignin")]
    [DataRow("chrome", "Chrome", "--allow-browser-signin=false")]
    public void GeneratesOneArgumentPerOptionAndUsesTheSelectedProfile(
        string browser, string folder, string signInArgument)
    {
        var config = new AppConfig
        {
            Browser = browser,
            BrowserArguments = ["--lang=ja", "--test-option=space here"]
        };
        const string executable = @"C:\Browser Install\browser.exe";
        ProcessStartInfo startInfo = BrowserLauncher.CreateStartInfo(executable,
            "file:///C:/PDF/a%20%23.pdf", config, @"C:\Users\PDF Viewer\AppData\Local");

        Assert.AreEqual(executable, startInfo.FileName);
        Assert.IsFalse(startInfo.UseShellExecute);
        CollectionAssert.AreEqual(new[]
        {
            "--app=file:///C:/PDF/a%20%23.pdf",
            $@"--user-data-dir=C:\Users\PDF Viewer\AppData\Local\BrowserPdfViewer\Profiles\{folder}",
            "--lang=ja",
            "--test-option=space here",
            "--no-first-run",
            "--no-default-browser-check",
            "--disable-sync",
            signInArgument
        }, startInfo.ArgumentList.ToArray());
    }

    [TestMethod]
    public void OmitsDedicatedProfileWhenDisabled()
    {
        var config = new AppConfig { IsolatedProfile = false, BrowserArguments = [] };
        ProcessStartInfo startInfo = BrowserLauncher.CreateStartInfo(
            @"C:\msedge.exe", "file:///C:/report.pdf", config, @"C:\Local");

        CollectionAssert.AreEqual(new[] { "--app=file:///C:/report.pdf" }, startInfo.ArgumentList.ToArray());
    }

    [TestMethod]
    [DataRow("edge")]
    [DataRow("chrome")]
    public void DoesNotAddOrOverrideSignInSwitchesForTheNormalProfile(string browser)
    {
        var config = new AppConfig
        {
            Browser = browser,
            IsolatedProfile = false,
            BrowserArguments = ["--allow-browser-signin=true", "--enable-features=msImplicitSignin", "--force-first-run"]
        };

        CollectionAssert.AreEqual(
            new[] { "--app=file:///C:/report.pdf", "--allow-browser-signin=true",
                "--enable-features=msImplicitSignin", "--force-first-run" },
            GetArguments(config));
    }

    [TestMethod]
    public void ExistingEdgeConfigLoadsUnchangedAndUsesManagedArgumentsOnce()
    {
        using var directory = new TestDirectory();
        string path = Path.Combine(directory.FullPath, "config.json");
        const string json = """
            {
              "browser": "edge",
              "browserExecutable": null,
              "isolatedProfile": true,
              "browserArguments": [
                "--no-first-run",
                "--no-default-browser-check",
                "--disable-sync",
                "--disable-signin-promo",
                "--allow-browser-signin=false"
              ]
            }
            """;
        File.WriteAllText(path, json);

        string[] arguments = GetArguments(AppConfig.Load(path));

        CollectionAssert.AreEquivalent(new[]
        {
            "--app=file:///C:/report.pdf",
            @"--user-data-dir=C:\Local\BrowserPdfViewer\Profiles\Edge",
            "--no-first-run", "--no-default-browser-check", "--disable-sync",
            "--disable-signin-promo", "--allow-browser-signin=false",
            "--disable-features=msImplicitSignin"
        }, arguments);
        Assert.AreEqual(json, File.ReadAllText(path));
    }

    [TestMethod]
    public void EdgePreservesUnrelatedFeaturesAndRemovesConflictingOverrides()
    {
        var config = new AppConfig
        {
            BrowserArguments =
            [
                "--disable-features=OldFeature",
                "--DISABLE-FEATURES=Translate,msImplicitSignin,msImplicitSignin",
                "--enable-features=msImplicitSignin<Trial,OtherFeature:key/value,msImplicitSigninRetry",
                "--allow-browser-signin=true", "--force-first-run"
            ]
        };

        CollectionAssert.AreEquivalent(new[]
        {
            "--app=file:///C:/report.pdf",
            @"--user-data-dir=C:\Local\BrowserPdfViewer\Profiles\Edge",
            "--no-first-run", "--no-default-browser-check", "--disable-sync",
            "--disable-features=Translate,msImplicitSignin",
            "--enable-features=OtherFeature:key/value,msImplicitSigninRetry",
            "--allow-browser-signin=false"
        }, GetArguments(config));
    }

    [TestMethod]
    public void ChromeUsesManagedSignInValueAndLastValueOfCustomSwitches()
    {
        var config = new AppConfig
        {
            Browser = "chrome",
            BrowserArguments =
            [
                "--lang=en", "--ALLOW-BROWSER-SIGNIN=true", "--disable-sync=false",
                "--lang=ja", "--disable-features=Translate"
            ]
        };

        CollectionAssert.AreEquivalent(new[]
        {
            "--app=file:///C:/report.pdf",
            @"--user-data-dir=C:\Local\BrowserPdfViewer\Profiles\Chrome",
            "--no-first-run", "--no-default-browser-check", "--disable-sync",
            "--allow-browser-signin=false", "--lang=ja", "--disable-features=Translate"
        }, GetArguments(config));
    }

    private static string[] GetArguments(AppConfig config) => BrowserLauncher.CreateStartInfo(
        @"C:\browser.exe", "file:///C:/report.pdf", config, @"C:\Local").ArgumentList.ToArray();
}
