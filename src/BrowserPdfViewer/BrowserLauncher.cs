using System.Diagnostics;

namespace BrowserPdfViewer;

internal static class BrowserLauncher
{
    private const string AllowBrowserSignIn = "--allow-browser-signin";
    private const string EdgeImplicitSignInFeature = "msImplicitSignin";

    internal static void Launch(string executable, string pdfUrl, AppConfig config)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        ProcessStartInfo startInfo = CreateStartInfo(executable, pdfUrl, config, localAppData);
        using Process? process = Process.Start(startInfo);
    }

    internal static ProcessStartInfo CreateStartInfo(string executable, string pdfUrl, AppConfig config,
        string localAppData)
    {
        var startInfo = new ProcessStartInfo(executable) { UseShellExecute = false };
        startInfo.ArgumentList.Add($"--app={pdfUrl}");

        var additionalArguments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string argument in config.BrowserArguments)
        {
            int separator = argument.IndexOf('=');
            string name = separator < 0 ? argument : argument[..separator];
            // Chromium uses the last value for a repeated switch.
            additionalArguments[name] = argument;
        }

        if (config.IsolatedProfile)
        {
            string browserFolder = config.Browser == "edge" ? "Edge" : "Chrome";
            string profilePath = Path.Combine(localAppData, "BrowserPdfViewer", "Profiles", browserFolder);
            startInfo.ArgumentList.Add($"--user-data-dir={profilePath}");
            ApplyIsolatedProfileArguments(config.Browser, additionalArguments);
        }

        foreach (string argument in additionalArguments.Values)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }

    private static void ApplyIsolatedProfileArguments(string browser, Dictionary<string, string> arguments)
    {
        arguments.Remove("--force-first-run");
        arguments["--no-first-run"] = "--no-first-run";
        arguments["--no-default-browser-check"] = "--no-default-browser-check";
        arguments["--disable-sync"] = "--disable-sync";

        switch (browser)
        {
            case "edge":
                ApplyEdgeSignInArguments(arguments);
                break;
            case "chrome":
                arguments[AllowBrowserSignIn] = $"{AllowBrowserSignIn}=false";
                break;
        }
    }

    private static void ApplyEdgeSignInArguments(Dictionary<string, string> arguments)
    {
        const string disableFeatures = "--disable-features";
        const string enableFeatures = "--enable-features";

        string[] disabled = ReadFeatureList(arguments, disableFeatures);
        arguments[disableFeatures] = $"{disableFeatures}={string.Join(',', disabled.Append(EdgeImplicitSignInFeature))}";

        if (arguments.ContainsKey(enableFeatures))
        {
            string[] enabled = ReadFeatureList(arguments, enableFeatures);
            if (enabled.Length > 0)
            {
                arguments[enableFeatures] = $"{enableFeatures}={string.Join(',', enabled)}";
            }
            else
            {
                arguments.Remove(enableFeatures);
            }
        }

        // Preserve the opt-out in existing Edge configs and prevent an explicit opt-in.
        if (arguments.ContainsKey(AllowBrowserSignIn))
        {
            arguments[AllowBrowserSignIn] = $"{AllowBrowserSignIn}=false";
        }
    }

    private static string[] ReadFeatureList(Dictionary<string, string> arguments, string switchName)
    {
        if (!arguments.TryGetValue(switchName, out string? argument) || argument.Length <= switchName.Length)
        {
            return [];
        }

        return argument[(switchName.Length + 1)..]
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(feature => !IsEdgeImplicitSignInFeature(feature))
            .ToArray();
    }

    private static bool IsEdgeImplicitSignInFeature(string entry)
    {
        ReadOnlySpan<char> name = entry.AsSpan().TrimStart('*');
        int suffix = name.IndexOfAny('<', ':');
        return (suffix < 0 ? name : name[..suffix]).SequenceEqual(EdgeImplicitSignInFeature);
    }
}
