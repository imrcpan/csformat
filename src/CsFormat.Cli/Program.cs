using CsFormat.Core.Config.Parse;
using CsFormat.Core.Format;

var configCache = new Dictionary<string, FormatConfigResult>(StringComparer.Ordinal);
bool checkOnly = args.Contains("--check", StringComparer.Ordinal);
bool diffOnly = args.Contains("--diff", StringComparer.Ordinal);
bool stdinMode = args.Contains("--stdin", StringComparer.Ordinal);
bool includeGenerated = args.Contains("--include-generated", StringComparer.Ordinal);
string[] paths = args
    .Where(argument => argument != "--check"
        && argument != "--diff"
        && argument != "--stdin"
        && argument != "--include-generated")
    .ToArray();

if (stdinMode)
{
    if (paths.Length > 0)
    {
        Console.Error.WriteLine("--stdin cannot be combined with file or directory paths.");
        return 2;
    }

    string source = Console.In.ReadToEnd();
    FormatResult result = CSharpFormatter.Format(source);
    if (result.HasSyntaxErrors)
    {
        Console.Error.WriteLine("stdin: C# syntax errors; input was not formatted.");
        return 1;
    }

    if (result.HasChanges)
    {
        if (diffOnly)
        {
            WriteDiff("stdin", source, result.Text);
        }
        else if (!checkOnly)
        {
            Console.Write(result.Text);
        }
    }

    return checkOnly && result.HasChanges ? 2 : 0;
}

if (paths.Length == 0)
{
    Console.Error.WriteLine("Usage: csformat [--check] [--diff] [--include-generated] [--stdin | <file.cs|directory> [...]]");
    return 2;
}

int failures = 0;
int changedFiles = 0;
var inputPaths = new List<string>();

foreach (string path in paths)
{
    if (!Directory.Exists(path))
    {
        inputPaths.Add(path);
        continue;
    }

    try
    {
        string[] discoveredPaths = DiscoverFiles(path, includeGenerated);
        inputPaths.AddRange(discoveredPaths);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"{path}: {exception.Message}");
        failures++;
    }
}

foreach (string path in inputPaths)
{
    try
    {
        FormatOptions? options = null;
        string? configPath = FindConfigPath(path);
        if (configPath != null)
        {
            string fullConfigPath = Path.GetFullPath(configPath);
            if (!configCache.TryGetValue(fullConfigPath, out FormatConfigResult? config))
            {
                config = FormatConfigParser.Parse(File.ReadAllText(fullConfigPath));
                configCache.Add(fullConfigPath, config);
            }

            if (!config.IsValid)
            {
                Console.Error.WriteLine($"{fullConfigPath}: {config.Error}");
                failures++;
                continue;
            }

            options = config.Options;
        }

        string source = File.ReadAllText(path);
        FormatResult result = CSharpFormatter.Format(source, options);
        if (result.HasSyntaxErrors)
        {
            Console.Error.WriteLine($"{path}: C# syntax errors; file was not changed.");
            failures++;
            continue;
        }

        if (result.HasChanges)
        {
            if (diffOnly)
            {
                WriteDiff(path, source, result.Text);
            }
            else if (!checkOnly)
            {
                File.WriteAllText(path, result.Text);
            }

            if (checkOnly)
            {
                changedFiles++;
                if (!diffOnly)
                {
                    Console.WriteLine(path);
                }
            }
        }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"{path}: {exception.Message}");
        failures++;
    }
}

return failures > 0 ? 1 : checkOnly && changedFiles > 0 ? 2 : 0;

static string[] DiscoverFiles(string root, bool includeGenerated)
{
    var pending = new Stack<string>();
    var files = new List<string>();
    pending.Push(root);

    while (pending.Count > 0)
    {
        string directory = pending.Pop();
        files.AddRange(
            Directory.EnumerateFiles(directory, "*.cs", SearchOption.TopDirectoryOnly)
                .Where(filePath => includeGenerated || !IsGenerated(filePath)));

        foreach (string child in Directory.EnumerateDirectories(
            directory,
            "*",
            new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint }))
        {
            if (!IsExcludedDirectory(child))
            {
                pending.Push(child);
            }
        }
    }

    return files.Order(StringComparer.Ordinal).ToArray();
}

static bool IsExcludedDirectory(string path)
{
    string directoryName = Path.GetFileName(path);
    return directoryName.Equals("bin", StringComparison.OrdinalIgnoreCase)
        || directoryName.Equals("obj", StringComparison.OrdinalIgnoreCase)
        || directoryName.Equals(".git", StringComparison.OrdinalIgnoreCase)
        || directoryName.Equals(".nuget", StringComparison.OrdinalIgnoreCase)
        || directoryName.Equals("node_modules", StringComparison.OrdinalIgnoreCase);
}

static bool IsGenerated(string path)
{
    string fileName = Path.GetFileName(path);
    return fileName.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
        || fileName.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)
        || fileName.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase);
}

static void WriteDiff(string path, string original, string formatted)
{
    string[] oldLines = SplitLines(original);
    string[] newLines = SplitLines(formatted);
    var diff = new List<string>
    {
        $"--- a/{path}",
        $"+++ b/{path}",
        $"@@ -{GetRange(1, oldLines.Length)} +{GetRange(1, newLines.Length)} @@"
    };

    foreach (string line in oldLines)
    {
        diff.Add($"-{line}");
    }

    if (oldLines.Length > 0 && !HasFinalNewline(original))
    {
        diff.Add("\\ No newline at end of file");
    }

    foreach (string line in newLines)
    {
        diff.Add($"+{line}");
    }

    if (newLines.Length > 0 && !HasFinalNewline(formatted))
    {
        diff.Add("\\ No newline at end of file");
    }

    Console.WriteLine(string.Join(Environment.NewLine, diff));
}

static string[] SplitLines(string text)
{
    if (text.Length == 0)
    {
        return [];
    }

    var lines = new List<string>();
    int lineStart = 0;
    for (int index = 0; index < text.Length; index++)
    {
        if (text[index] != '\r' && text[index] != '\n')
        {
            continue;
        }

        lines.Add(text[lineStart..index]);
        if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
        {
            index++;
        }

        lineStart = index + 1;
    }

    if (lineStart < text.Length)
    {
        lines.Add(text[lineStart..]);
    }

    return lines.ToArray();
}

static bool HasFinalNewline(string text)
{
    return text.Length > 0 && (text[^1] == '\r' || text[^1] == '\n');
}

static string GetRange(int start, int count)
{
    return count == 0 ? $"{start - 1},0" : $"{start},{count}";
}

static string? FindConfigPath(string sourcePath)
{
    string fullPath = Path.GetFullPath(sourcePath);
    string? directory = Path.GetDirectoryName(fullPath);

    while (!string.IsNullOrEmpty(directory))
    {
        string configPath = Path.Combine(directory, ".csformat");
        if (File.Exists(configPath))
        {
            return configPath;
        }

        directory = Directory.GetParent(directory)?.FullName;
    }

    return null;
}
