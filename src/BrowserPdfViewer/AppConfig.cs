using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace BrowserPdfViewer;

internal sealed class AppConfig
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    private static readonly Regex BrowserSwitch = new(
        @"\A--(?<name>[a-zA-Z0-9][a-zA-Z0-9-]*)(?:=[^\x00-\x1F\x7F]*)?\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static readonly HashSet<string> ManagedSwitches = new(StringComparer.OrdinalIgnoreCase)
    {
        "app", "app-id", "app-auto-launched", "app-launch-url-for-shortcuts-menu-item",
        "user-data-dir", "profile-directory", "profile-email"
    };

    public string Browser { get; init; } = "edge";
    public string? BrowserExecutable { get; init; }
    public bool IsolatedProfile { get; init; } = true;
    public string[] BrowserArguments { get; init; } = [];

    internal static AppConfig Load(string path)
    {
        try
        {
            try
            {
                return Read(path);
            }
            catch (FileNotFoundException)
            {
                return CreateDefault(path);
            }
            catch (DirectoryNotFoundException)
            {
                return CreateDefault(path);
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException
            or IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new InvalidDataException(
                $"設定ファイルを読み込めません。{Environment.NewLine}{path}{Environment.NewLine}{exception.Message}",
                exception);
        }
    }

    private static AppConfig Read(string path)
    {
        // Another launch may still hold the rename handle after publishing the complete file.
        using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        using var reader = new StreamReader(stream);
        AppConfig config = JsonSerializer.Deserialize<AppConfig>(reader.ReadToEnd(), JsonOptions)
            ?? throw new InvalidDataException("設定は JSON オブジェクトで指定してください。");
        config.Validate();
        return config;
    }

    private static AppConfig CreateDefault(string path)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        string temporaryPath = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        var config = new AppConfig();

        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, config, JsonOptions);
            }

            try
            {
                File.Move(temporaryPath, path);
                return config;
            }
            catch (IOException) when (File.Exists(path))
            {
                // A concurrent launch created the file first.
                return Read(path);
            }
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private void Validate()
    {
        if (Browser is not ("edge" or "chrome"))
        {
            throw new InvalidDataException("browser には edge または chrome を指定してください。");
        }

        if (BrowserExecutable is not null &&
            (!Path.IsPathFullyQualified(BrowserExecutable) ||
             !string.Equals(Path.GetExtension(Path.GetFullPath(BrowserExecutable)), ".exe",
                 StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidDataException("browserExecutable には .exe の絶対パスまたは null を指定してください。");
        }

        if (BrowserArguments is null)
        {
            throw new InvalidDataException("browserArguments には配列を指定してください。");
        }

        foreach (string argument in BrowserArguments)
        {
            Match match = BrowserSwitch.Match(argument ?? "");
            if (!match.Success || ManagedSwitches.Contains(match.Groups["name"].Value))
            {
                throw new InvalidDataException($"browserArguments には指定できない引数です。{Environment.NewLine}{argument}");
            }
        }
    }
}
