using System.Text;
using Microsoft.VisualBasic.FileIO;
using PasswordManagerApp.Models;

namespace PasswordManagerApp.Services;

public sealed record CsvImportResult(IReadOnlyList<PasswordEntry> Entries, int SkippedRows);

public sealed class CsvVaultService
{
    private static readonly string[] TitleCandidates = ["name", "title", "site", "service"];
    private static readonly string[] UrlCandidates = ["url", "website", "origin", "formactionorigin", "hostname"];
    private static readonly string[] UsernameCandidates = ["username", "user", "login", "email", "userid"];
    private static readonly string[] PasswordCandidates = ["password", "pass", "secret"];
    private static readonly string[] NotesCandidates = ["note", "notes", "comment", "memo"];

    public CsvImportResult ImportFromCsv(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var imported = new List<PasswordEntry>();
        var skipped = 0;

        using var parser = new TextFieldParser(filePath, Encoding.UTF8)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");

        if (parser.EndOfData)
        {
            return new CsvImportResult(imported, skipped);
        }

        var headers = parser.ReadFields() ?? Array.Empty<string>();
        var map = BuildHeaderMap(headers);

        while (!parser.EndOfData)
        {
            string[]? fields;
            try
            {
                fields = parser.ReadFields();
            }
            catch (MalformedLineException)
            {
                skipped++;
                continue;
            }

            if (fields is null)
            {
                skipped++;
                continue;
            }

            var password = GetField(fields, map.Password);
            if (string.IsNullOrWhiteSpace(password))
            {
                skipped++;
                continue;
            }

            var title = GetField(fields, map.Title);
            var url = GetField(fields, map.Url);
            var username = GetField(fields, map.Username);
            var notes = GetField(fields, map.Notes);

            imported.Add(new PasswordEntry
            {
                Title = ResolveTitle(title, url, username),
                Url = url,
                Username = username,
                Password = password,
                Notes = notes,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
        }

        return new CsvImportResult(imported, skipped);
    }

    public void ExportToCsv(string filePath, IEnumerable<PasswordEntry> entries)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(entries);

        using var writer = new StreamWriter(filePath, append: false, new UTF8Encoding(false));
        writer.WriteLine("name,url,username,password,note");

        foreach (var entry in entries)
        {
            var values = new[]
            {
                Escape(entry.Title),
                Escape(entry.Url),
                Escape(entry.Username),
                Escape(entry.Password),
                Escape(entry.Notes)
            };
            writer.WriteLine(string.Join(",", values));
        }
    }

    private static HeaderMap BuildHeaderMap(IReadOnlyList<string> headers)
    {
        var normalizedMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            var key = NormalizeHeader(headers[i]);
            if (!normalizedMap.ContainsKey(key))
            {
                normalizedMap[key] = i;
            }
        }

        return new HeaderMap(
            FindColumn(normalizedMap, TitleCandidates),
            FindColumn(normalizedMap, UrlCandidates),
            FindColumn(normalizedMap, UsernameCandidates),
            FindColumn(normalizedMap, PasswordCandidates),
            FindColumn(normalizedMap, NotesCandidates));
    }

    private static int FindColumn(IDictionary<string, int> map, IEnumerable<string> candidates)
    {
        foreach (var candidate in candidates)
        {
            if (map.TryGetValue(candidate, out var index))
            {
                return index;
            }
        }

        return -1;
    }

    private static string GetField(IReadOnlyList<string> row, int index)
    {
        if (index < 0 || index >= row.Count)
        {
            return string.Empty;
        }

        return row[index]?.Trim() ?? string.Empty;
    }

    private static string NormalizeHeader(string header)
    {
        return new string(header
            .Where(char.IsLetterOrDigit)
            .Select(char.ToLowerInvariant)
            .ToArray());
    }

    private static string ResolveTitle(string title, string url, string username)
    {
        if (!string.IsNullOrWhiteSpace(title))
        {
            return title.Trim();
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host))
        {
            return uri.Host;
        }

        if (!string.IsNullOrWhiteSpace(username))
        {
            return $"{username.Trim()} account";
        }

        return "Imported entry";
    }

    private static string Escape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return value;
    }

    private sealed record HeaderMap(int Title, int Url, int Username, int Password, int Notes);
}
