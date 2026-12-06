using Microsoft.Win32;

namespace BrowserPdfViewer;

internal static class BrowserDetector
{
    internal static string Resolve(AppConfig config)
    {
        string[] installRoots =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        ];
        return Resolve(config, ReadAppPaths, installRoots, File.Exists);
    }

    internal static string Resolve(AppConfig config, Func<string, IEnumerable<string>> appPaths,
        IEnumerable<string> installRoots, Func<string, bool> fileExists)
    {
        if (config.BrowserExecutable is { } configuredPath)
        {
            string fullPath = Path.GetFullPath(configuredPath);
            if (fileExists(fullPath))
            {
                return fullPath;
            }

            throw new FileNotFoundException(
                $"設定されたブラウザが見つかりません。{Environment.NewLine}{fullPath}", fullPath);
        }

        (string executable, string applicationFolder) = config.Browser switch
        {
            "edge" => ("msedge.exe", @"Microsoft\Edge\Application"),
            "chrome" => ("chrome.exe", @"Google\Chrome\Application"),
            _ => throw new ArgumentException("対応するブラウザを指定してください。")
        };

        IEnumerable<string> standardPaths = installRoots
            .Where(root => !string.IsNullOrWhiteSpace(root))
            .Select(root => Path.Combine(root, applicationFolder, executable));

        foreach (string candidate in appPaths(executable).Concat(standardPaths))
        {
            if (Path.IsPathFullyQualified(candidate) &&
                string.Equals(Path.GetFileName(candidate), executable, StringComparison.OrdinalIgnoreCase) &&
                fileExists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(
            $"{executable} が見つかりません。インストール先を確認するか、設定で実行ファイルを指定してください。");
    }

    private static IEnumerable<string> ReadAppPaths(string executable)
    {
        RegistryHive[] hives = [RegistryHive.CurrentUser, RegistryHive.LocalMachine];
        RegistryView[] views = Environment.Is64BitOperatingSystem
            ? [RegistryView.Registry64, RegistryView.Registry32]
            : [RegistryView.Default];

        foreach (RegistryHive hive in hives)
        {
            foreach (RegistryView view in views)
            {
                string? candidate;
                try
                {
                    using RegistryKey root = RegistryKey.OpenBaseKey(hive, view);
                    using RegistryKey? key = root.OpenSubKey(
                        $@"Software\Microsoft\Windows\CurrentVersion\App Paths\{executable}");
                    candidate = (key?.GetValue(null) as string)?.Trim();
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                    or System.Security.SecurityException)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(candidate))
                {
                    yield return candidate.Length >= 2 && candidate[0] == '"' && candidate[^1] == '"'
                        ? candidate[1..^1]
                        : candidate;
                }
            }
        }
    }
}
