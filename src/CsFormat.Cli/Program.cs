using CsFormat.Core.Config.Parse;
using CsFormat.Core.Format;

var configCache = new Dictionary<string, FormatConfigResult>(StringComparer.Ordinal);

if (args.Length == 0)
{
    Console.Error.WriteLine("Usage: csformat <file.cs> [...]");
    return 2;
}

int failures = 0;

foreach (string path in args)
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
            File.WriteAllText(path, result.Text);
        }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"{path}: {exception.Message}");
        failures++;
    }
}

return failures == 0 ? 0 : 1;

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
