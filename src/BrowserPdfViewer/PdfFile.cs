namespace BrowserPdfViewer;

internal static class PdfFile
{
    internal static string ToFileUrl(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("PDF ファイルのパスを指定してください。");
        }

        string fullPath = Path.GetFullPath(path);
        if (!string.Equals(Path.GetExtension(fullPath), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("拡張子が .pdf のファイルを指定してください。");
        }

        string url = EncodeFullPath(fullPath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"PDF ファイルを開けません。{Environment.NewLine}{fullPath}", fullPath);
        }

        return url;
    }

    internal static string EncodeFullPath(string path)
    {
        if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
        {
            path = @"\\" + path[8..];
        }
        else if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            path = path[4..];
        }

        // Encode each segment so a literal percent sign cannot be interpreted as an existing escape.
        if (path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '\\')
        {
            return $"file:///{path[..2]}/{EscapeSegments(path[3..])}";
        }

        if (path.StartsWith(@"\\", StringComparison.Ordinal))
        {
            int shareSeparator = path.IndexOf('\\', 2);
            if (shareSeparator > 2)
            {
                string host = path[2..shareSeparator];
                if (Uri.CheckHostName(host) is UriHostNameType.Dns or UriHostNameType.IPv4)
                {
                    string uriHost = new UriBuilder(Uri.UriSchemeFile, host).Uri.IdnHost;
                    return $"file://{uriHost}/{EscapeSegments(path[(shareSeparator + 1)..])}";
                }
            }
        }

        throw new ArgumentException($"PDF のパスをファイル URL に変換できません。{Environment.NewLine}{path}");
    }

    private static string EscapeSegments(string path) =>
        string.Join('/', path.Split('\\').Select(Uri.EscapeDataString));
}
