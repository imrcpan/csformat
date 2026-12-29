using System.Collections.Concurrent;
using System.Threading.Channels;
using CsFormat.Cli;
using CsFormat.Core.Config.Parse;
using CsFormat.Core.Format;

var configCache = new ConcurrentDictionary<(string Path, FormatOptions Defaults, bool Strict), FormatConfigResult>();
var configPathsCache = new ConcurrentDictionary<string, string[]>(StringComparer.Ordinal);
bool checkOnly = false;
bool checkOnlyMode = false;
bool checkPass = false;
bool diffOnly = false;
bool stdinMode = false;
bool explicitFileSelection = false;
bool includeGenerated = false;
bool strictConfig = false;
bool explainConfig = false;
bool noConfig = false;
bool listFiles = false;
bool validateConfig = false;
bool checkConfig = false;
string? checkConfigPath = null;
bool quiet = false;
bool verbose = false;
int workerCount = 4;
int? lineWidthOverride = null;
int? indentSizeOverride = null;
bool? useTabsOverride = null;
bool? finalNewlineOverride = null;
bool lineEndingOverrideSet = false;
string? lineEndingOverride = null;
string? configPathOverride = null;
string? stdinFilenameOverride = null;
var includePatterns = new List<string>();
var excludePatterns = new List<string>();
var paths = new List<string>();
var statusLock = new object();
int passFiles = 0;
int formattedFiles = 0;
int notPassFiles = 0;
if (!args.Contains("--stdin", StringComparer.Ordinal))
{
    Console.WriteLine($"csformat version {BuildVersion.Value}");
}

for (int index = 0; index < args.Length; index++)
{
    string argument = args[index];
    if (argument == "--help" || argument == "-h")
    {
        WriteUsage(Console.Out);
        return 0;
    }
    else if (argument == "--version" || argument == "-v")
    {
        return 0;
    }
    else if (argument == "--check")
    {
        checkOnly = true;
    }
    else if (argument == "--check-only")
    {
        checkOnly = true;
        checkOnlyMode = true;
    }
    else if (argument == "--check-pass")
    {
        checkPass = true;
    }
    else if (argument == "--diff")
    {
        diffOnly = true;
    }
    else if (argument == "-f" || argument == "--file")
    {
        explicitFileSelection = true;
        int firstPathIndex = index + 1;
        while (index + 1 < args.Length && !args[index + 1].StartsWith("-", StringComparison.Ordinal))
        {
            paths.Add(args[++index]);
        }

        if (index + 1 == firstPathIndex)
        {
            Console.Error.WriteLine($"{argument} requires at least one source file path.");
            return 2;
        }
    }
    else if (argument == "--stdin")
    {
        stdinMode = true;
    }
    else if (argument == "--stdin-filename")
    {
        if (index + 1 >= args.Length
            || string.IsNullOrWhiteSpace(args[index + 1])
            || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("--stdin-filename requires a source file path.");
            return 2;
        }

        stdinFilenameOverride = args[++index];
    }
    else if (argument == "--include-generated")
    {
        includeGenerated = true;
    }
    else if (argument == "--strict-config")
    {
        strictConfig = true;
    }
    else if (argument == "--config" || argument == "-c")
    {
        if (noConfig)
        {
            Console.Error.WriteLine("--config cannot be combined with --no-config.");
            return 2;
        }

        if (index + 1 >= args.Length
            || string.IsNullOrWhiteSpace(args[index + 1])
            || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            Console.Error.WriteLine($"{argument} requires a file path.");
            return 2;
        }

        configPathOverride = args[++index];
    }
    else if (argument == "--explain-config")
    {
        explainConfig = true;
    }
    else if (argument == "--no-config")
    {
        if (configPathOverride != null)
        {
            Console.Error.WriteLine("--no-config cannot be combined with --config.");
            return 2;
        }

        noConfig = true;
    }
    else if (argument == "--list-files")
    {
        listFiles = true;
    }
    else if (argument == "--check-config")
    {
        checkConfig = true;
        if (index + 1 < args.Length && !args[index + 1].StartsWith("-", StringComparison.Ordinal))
        {
            checkConfigPath = args[++index];
        }
    }
    else if (argument == "--validate-config")
    {
        validateConfig = true;
    }
    else if (argument == "--quiet" || argument == "-q")
    {
        quiet = true;
    }
    else if (argument == "--verbose")
    {
        verbose = true;
    }
    else if (argument == "--final-newline")
    {
        finalNewlineOverride = true;
    }
    else if (argument == "--no-final-newline")
    {
        finalNewlineOverride = false;
    }
    else if (argument == "--jobs" || argument == "-j")
    {
        if (index + 1 >= args.Length
            || !int.TryParse(args[index + 1], out workerCount)
            || workerCount < 1)
        {
            Console.Error.WriteLine($"{argument} requires a positive worker count.");
            return 2;
        }

        index++;
    }
    else if (argument.StartsWith("-j", StringComparison.Ordinal)
        && argument.Length > 2
        && int.TryParse(argument.AsSpan(2), out int compactWorkerCount))
    {
        if (compactWorkerCount < 1)
        {
            Console.Error.WriteLine("-j requires a positive worker count.");
            return 2;
        }

        workerCount = compactWorkerCount;
    }
    else if (argument == "--line-width")
    {
        if (index + 1 >= args.Length
            || !int.TryParse(args[index + 1], out int lineWidth)
            || lineWidth < 0)
        {
            Console.Error.WriteLine("--line-width requires a non-negative column count.");
            return 2;
        }

        lineWidthOverride = lineWidth;
        index++;
    }
    else if (argument == "--line-ending")
    {
        if (index + 1 >= args.Length
            || args[index + 1] != "preserve" && args[index + 1] != "lf" && args[index + 1] != "crlf")
        {
            Console.Error.WriteLine("--line-ending requires 'preserve', 'lf', or 'crlf'.");
            return 2;
        }

        lineEndingOverride = args[index + 1] switch
        {
            "lf" => "\n",
            "crlf" => "\r\n",
            _ => null
        };
        lineEndingOverrideSet = true;
        index++;
    }
    else if (argument == "--indent-size")
    {
        if (index + 1 >= args.Length
            || !int.TryParse(args[index + 1], out int indentSize)
            || indentSize < 1)
        {
            Console.Error.WriteLine("--indent-size requires a positive column count.");
            return 2;
        }

        indentSizeOverride = indentSize;
        index++;
    }
    else if (argument == "--indent-style")
    {
        if (index + 1 >= args.Length
            || args[index + 1] != "space" && args[index + 1] != "tab")
        {
            Console.Error.WriteLine("--indent-style requires 'space' or 'tab'.");
            return 2;
        }

        useTabsOverride = args[index + 1] == "tab";
        index++;
    }
    else if (argument == "--include" || argument == "--exclude")
    {
        if (index + 1 >= args.Length
            || string.IsNullOrWhiteSpace(args[index + 1])
            || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            Console.Error.WriteLine($"{argument} requires a glob pattern.");
            return 2;
        }

        List<string> patterns = argument == "--include" ? includePatterns : excludePatterns;
        patterns.Add(args[++index]);
    }
    else
    {
        paths.Add(argument);
    }
}

if (checkPass && !checkOnlyMode)
{
    Console.Error.WriteLine("--check-pass requires --check-only.");
    return 2;
}

if (checkConfig)
{
    if (paths.Count > 0 || stdinMode || configPathOverride != null || noConfig)
    {
        Console.Error.WriteLine("--check-config cannot be combined with source paths or other config selection options.");
        return 2;
    }

    string sourcePath = Path.Combine(Directory.GetCurrentDirectory(), "__csformat_check_config__.cs");
    string[] configPaths;
    try
    {
        configPaths = checkConfigPath == null
            ? FindConfigPaths(sourcePath, configPathsCache, null, noConfig)
            : [Path.GetFullPath(checkConfigPath)];
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"{checkConfigPath ?? Directory.GetCurrentDirectory()}: {exception.Message}");
        return 3;
    }

    if (configPaths.Length == 0)
    {
        Console.WriteLine("No workspace configuration files found.");
        return 0;
    }

    FormatOptions defaults = GetEditorOptions(sourcePath, noConfig);
    int configFailures = 0;
    foreach (string configPath in configPaths)
    {
        string fullConfigPath = Path.GetFullPath(configPath);
        try
        {
            FormatConfigResult config = FormatConfigFileParser.Parse(
                fullConfigPath,
                File.ReadAllText(fullConfigPath),
                strictConfig,
                defaults);
            Console.WriteLine($"{fullConfigPath}: {(config.IsValid ? "valid" : "invalid")}");
            if (!config.IsValid)
            {
                Console.WriteLine($"  error: {config.Error}");
                configFailures++;
                break;
            }

            if (config.Warnings != null)
            {
                foreach (string warning in config.Warnings)
                {
                    Console.WriteLine($"  warning: {warning}");
                }
            }

            defaults = config.Options!;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"{fullConfigPath}: {exception.Message}");
            configFailures++;
            break;
        }
    }

    return configFailures > 0 ? 3 : 0;
}

if (stdinFilenameOverride != null && !stdinMode)
{
    Console.Error.WriteLine("--stdin-filename requires --stdin.");
    return 2;
}

if (stdinMode)
{
    if (paths.Count > 0 || includePatterns.Count > 0 || excludePatterns.Count > 0 || explainConfig || listFiles || validateConfig)
    {
        Console.Error.WriteLine("--stdin cannot be combined with paths, file filters, --validate-config, --explain-config, or file listing options.");
        return 2;
    }

    string source = Console.In.ReadToEnd();
    FormatOptions stdinOptions = new();
    try
    {
        if (stdinFilenameOverride != null)
        {
            stdinOptions = GetEditorOptions(stdinFilenameOverride, noConfig);
        }

        string[] stdinConfigPaths = stdinFilenameOverride == null && configPathOverride == null
            ? []
            : FindConfigPaths(stdinFilenameOverride ?? string.Empty, configPathsCache, configPathOverride, noConfig);
        foreach (string configPath in stdinConfigPaths)
        {
            string fullConfigPath = Path.GetFullPath(configPath);
            FormatConfigResult config = configCache.GetOrAdd(
                (fullConfigPath, stdinOptions, strictConfig),
                key => FormatConfigFileParser.Parse(key.Path, File.ReadAllText(key.Path), key.Strict, key.Defaults));
            if (!config.IsValid)
            {
                Console.Error.WriteLine($"{fullConfigPath}: {config.Error}");
                return 3;
            }

            if (config.Warnings != null)
            {
                foreach (string warning in config.Warnings)
                {
                    Console.Error.WriteLine($"{fullConfigPath}: warning: {warning}");
                }
            }

            stdinOptions = config.Options!;
        }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"{stdinFilenameOverride ?? "stdin"}: {exception.Message}");
        return 3;
    }

    stdinOptions = ApplyCommandLineOverrides(
        stdinOptions,
        lineWidthOverride,
        indentSizeOverride,
        useTabsOverride,
        finalNewlineOverride,
        lineEndingOverrideSet,
        lineEndingOverride);
    FormatResult result = CSharpFormatter.Format(source, stdinOptions);
    if (result.HasSyntaxErrors)
    {
        Console.Error.WriteLine("stdin: C# syntax errors; input was not formatted.");
        return 1;
    }

    if (verbose && !quiet)
    {
        Console.Error.WriteLine(result.HasChanges
            ? "stdin: formatting changes are needed."
            : "stdin: already formatted.");
    }

    if (checkOnlyMode && !quiet)
    {
        Console.WriteLine(result.HasChanges ? "stdin: needs formatting" : "stdin: formatted");
    }

    if (diffOnly)
    {
        if (result.HasChanges)
        {
            Console.Write(UnifiedDiff.Create("stdin", source, result.Text));
        }
    }
    else if (!checkOnly)
    {
        Console.Write(result.Text);
    }

    return checkOnlyMode
        ? checkPass && result.HasChanges ? 1 : 0
        : checkOnly && result.HasChanges ? 2 : 0;
}

if (paths.Count == 0 && !validateConfig && !explainConfig && !listFiles)
{
    return await ProcessWorkspaceStreaming(Directory.GetCurrentDirectory());
}

if (paths.Count == 0 && !validateConfig)
{
    paths.Add(Directory.GetCurrentDirectory());
}

if (paths.Count == 0 && !(validateConfig && configPathOverride != null))
{
    WriteUsage(Console.Error);
    return 2;
}

int failures = 0;
int changedFiles = 0;
var inputPaths = new List<string>();

foreach (string path in paths)
{
    if (explicitFileSelection && Directory.Exists(path))
    {
        Console.Error.WriteLine($"{path}: --file accepts source files, not directories.");
        failures++;
        continue;
    }

    if (!Directory.Exists(path))
    {
        inputPaths.Add(path);
        continue;
    }

    try
    {
        string[] discoveredPaths = DiscoverFiles(path, includeGenerated, includePatterns, excludePatterns);
        inputPaths.AddRange(discoveredPaths);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"{path}: {exception.Message}");
        failures++;
    }
}

var reportedConfigWarnings = new HashSet<string>(StringComparer.Ordinal);
var reportedConfigErrors = new HashSet<string>(StringComparer.Ordinal);
inputPaths = inputPaths
    .Distinct(StringComparer.Ordinal)
    .Order(StringComparer.Ordinal)
    .ToList();

if (validateConfig)
{
    int validationFailures = 0;
    if (configPathOverride != null && paths.Count == 0)
    {
        string fullConfigPath = Path.GetFullPath(configPathOverride);
        try
        {
            FormatConfigResult config = FormatConfigFileParser.Parse(
                fullConfigPath, File.ReadAllText(fullConfigPath), strictConfig, new FormatOptions());
            Console.WriteLine($"{fullConfigPath}: {(config.IsValid ? "valid" : "invalid")}");
            if (!config.IsValid)
            {
                Console.WriteLine($"  error: {config.Error}");
                validationFailures++;
            }
            else if (config.Warnings != null)
            {
                foreach (string warning in config.Warnings)
                {
                    Console.WriteLine($"  warning: {warning}");
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"{fullConfigPath}: {exception.Message}");
            validationFailures++;
        }
    }
    else
    {
        foreach (string path in inputPaths)
        {
            try
            {
                FormatOptions editorOptions = GetEditorOptions(path, noConfig);
                List<(string Path, FormatConfigResult Config)> configs = LoadConfigChain(
                    path, editorOptions, configCache, configPathsCache, strictConfig, configPathOverride, noConfig);
                if (configs.Count == 0)
                {
                    Console.WriteLine($"{path}: no configuration files");
                    continue;
                }

                foreach ((string configPath, FormatConfigResult config) in configs)
                {
                    Console.WriteLine($"{configPath}: {(config.IsValid ? "valid" : "invalid")}");
                    if (!config.IsValid)
                    {
                        Console.WriteLine($"  error: {config.Error}");
                        validationFailures++;
                        break;
                    }

                    if (config.Warnings != null)
                    {
                        foreach (string warning in config.Warnings)
                        {
                            Console.WriteLine($"  warning: {warning}");
                        }
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Console.Error.WriteLine($"{path}: {exception.Message}");
                validationFailures++;
            }
        }
    }

    return validationFailures > 0 ? 3 : 0;
}

if (explainConfig)
{
    int explanationFailures = 0;
    foreach (string path in inputPaths)
    {
        try
        {
            FormatOptions editorOptions = GetEditorOptions(path, noConfig);
            List<(string Path, FormatConfigResult Config)> configs = LoadConfigChain(
                path, editorOptions, configCache, configPathsCache, strictConfig, configPathOverride, noConfig);
            FormatOptions effective = configs.Count == 0
                ? editorOptions
                : configs[^1].Config.Options ?? editorOptions;
            effective = ApplyCommandLineOverrides(
                effective,
                lineWidthOverride,
                indentSizeOverride,
                useTabsOverride,
                finalNewlineOverride,
                lineEndingOverrideSet,
                lineEndingOverride);
            WriteConfigExplanation(
                path,
                editorOptions,
                configs,
                effective,
                lineWidthOverride,
                indentSizeOverride,
                useTabsOverride,
                finalNewlineOverride,
                lineEndingOverrideSet,
                lineEndingOverride);
            if (configs.Any(item => !item.Config.IsValid))
            {
                explanationFailures++;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"{path}: {exception.Message}");
            explanationFailures++;
        }
    }

    return explanationFailures > 0 ? 3 : 0;
}

inputPaths = inputPaths
    .Where(path => MatchesConfiguredFiles(path, configCache, configPathsCache, strictConfig, configPathOverride, noConfig, reportedConfigWarnings, reportedConfigErrors))
    .ToList();

if (listFiles)
{
    foreach (string path in inputPaths)
    {
        Console.WriteLine(path);
    }

    return reportedConfigErrors.Count > 0 ? 3 : 0;
}

var outputTexts = new string?[inputPaths.Count];
var diagnostics = new string?[inputPaths.Count];
var failed = new bool[inputPaths.Count];
var changed = new bool[inputPaths.Count];
int configurationFailures = 0;

Parallel.For(
    0,
    inputPaths.Count,
    new ParallelOptions { MaxDegreeOfParallelism = workerCount },
    index =>
    {
        string path = inputPaths[index];
        try
        {
            FormatOptions editorOptions = GetEditorOptions(path, noConfig);
            FormatOptions? options = editorOptions;
            foreach (string configPath in FindConfigPaths(path, configPathsCache, configPathOverride, noConfig))
            {
                string fullConfigPath = Path.GetFullPath(configPath);
                FormatOptions defaults = options ?? editorOptions;
                FormatConfigResult config = configCache.GetOrAdd(
                    (fullConfigPath, defaults, strictConfig),
                    key => FormatConfigFileParser.Parse(key.Path, File.ReadAllText(key.Path), key.Strict, key.Defaults));
                if (!config.IsValid)
                {
                    System.Threading.Interlocked.Increment(ref configurationFailures);
                    failed[index] = true;
                    ReportFileStatus(path, false, true);
                    return;
                }

                options = config.Options;
            }

            options = ApplyCommandLineOverrides(
                options ?? new FormatOptions(),
                lineWidthOverride,
                indentSizeOverride,
                useTabsOverride,
                finalNewlineOverride,
                lineEndingOverrideSet,
                lineEndingOverride);

            string source = File.ReadAllText(path);
            FormatResult result = CSharpFormatter.Format(source, options);
            if (result.HasSyntaxErrors)
            {
                diagnostics[index] = $"{path}: C# syntax errors; file was not changed.";
                failed[index] = true;
                ReportFileStatus(path, false, true);
                return;
            }

            if (result.HasChanges)
            {
                changed[index] = true;
                if (diffOnly)
                {
                    outputTexts[index] = UnifiedDiff.Create(path, source, result.Text);
                }
                else if (!checkOnly)
                {
                    File.WriteAllText(path, result.Text);
                }
            }

            ReportFileStatus(path, result.HasChanges, false);
            if (outputTexts[index] != null)
            {
                lock (statusLock)
                {
                    Console.Write(outputTexts[index]);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            diagnostics[index] = $"{path}: {exception.Message}";
            failed[index] = true;
            ReportFileStatus(path, false, true);
        }
    });

for (int index = 0; index < inputPaths.Count; index++)
{
    string path = inputPaths[index];
    if (diagnostics[index] != null)
    {
        Console.Error.WriteLine(diagnostics[index]);
    }

    if (failed[index])
    {
        failures++;
    }

    if (changed[index])
    {
        changedFiles++;
    }
}

if (verbose && !quiet)
{
    Console.Error.WriteLine($"Processed {inputPaths.Count} files; {changedFiles} had formatting changes; {failures} failed.");
}

WriteStyleSummary();
return configurationFailures > 0
    ? 3
    : failures > 0
        ? 1
        : checkOnlyMode
            ? checkPass && changedFiles > 0 ? 1 : 0
            : checkOnly && changedFiles > 0 ? 2 : 0;

void ReportFileStatus(string path, bool hasChanges, bool failed)
{
    if (checkOnly)
    {
        if (hasChanges || failed)
        {
            System.Threading.Interlocked.Increment(ref notPassFiles);
            WriteFileStatus("NotPass", path, ConsoleColor.Red);
        }
        else
        {
            System.Threading.Interlocked.Increment(ref passFiles);
            WriteFileStatus("Pass", path, ConsoleColor.Green);
        }

        return;
    }

    if (failed)
    {
        return;
    }

    if (hasChanges)
    {
        System.Threading.Interlocked.Increment(ref formattedFiles);
        WriteFileStatus("Formatted", path, ConsoleColor.Yellow);
    }
    else
    {
        System.Threading.Interlocked.Increment(ref passFiles);
        WriteFileStatus("Pass", path, ConsoleColor.Green);
    }
}

void WriteFileStatus(string status, string path, ConsoleColor color)
{
    if (status == "Pass" && quiet)
    {
        return;
    }

    string relativePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), Path.GetFullPath(path));
    lock (statusLock)
    {
        ConsoleColor previousColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            Console.Write(status);
            Console.ForegroundColor = previousColor;
            Console.WriteLine($" {relativePath}");
        }
        finally
        {
            Console.ForegroundColor = previousColor;
        }
    }
}

void WriteStyleSummary()
{
    Console.WriteLine();
    if (checkOnly)
    {
        Console.WriteLine("Style check complete!");
        Console.WriteLine($"Pass {passFiles} files.");
        Console.WriteLine($"NotPass {notPassFiles} files.");
    }
    else
    {
        Console.WriteLine("Style format complete!");
        Console.WriteLine($"Pass {passFiles} files.");
        Console.WriteLine($"Formatted {formattedFiles} files.");
    }
}

async Task<int> ProcessWorkspaceStreaming(string root)
{
    int readAheadCount = checked(workerCount * 4);
    var queue = Channel.CreateBounded<(string Path, string Source)>(new BoundedChannelOptions(readAheadCount)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = workerCount == 1,
        SingleWriter = true
    });
    var results = new ConcurrentBag<(
        string Path,
        string? Output,
        string? Diagnostic,
        string[] Warnings,
        bool Failed,
        bool ConfigFailed,
        bool Changed)>();
    var reportedWarnings = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
    var reportedErrors = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
    Exception? scanError = null;

    Task producer = Task.Run(async () =>
    {
        try
        {
            foreach (string path in EnumerateWorkspaceFiles(root, includeGenerated, includePatterns, excludePatterns))
            {
                try
                {
                    string source = await File.ReadAllTextAsync(path);
                    await queue.Writer.WriteAsync((path, source));
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
                {
                    results.Add((path, null, $"{path}: {exception.Message}", [], true, false, false));
                    ReportFileStatus(path, false, true);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            scanError = exception;
        }
        finally
        {
            queue.Writer.TryComplete();
        }
    });

    Task[] workers = Enumerable.Range(0, workerCount)
        .Select(_ => Task.Run(async () =>
        {
            await foreach ((string path, string source) in queue.Reader.ReadAllAsync())
            {
                try
                {
                    FormatOptions editorOptions = GetEditorOptions(path, noConfig);
                    FormatOptions? options = editorOptions;
                    bool configFailed = false;
                    bool enabled = true;
                    var warnings = new List<string>();
                    foreach (string configPath in FindConfigPaths(path, configPathsCache, configPathOverride, noConfig))
                    {
                        string fullConfigPath = Path.GetFullPath(configPath);
                        FormatConfigResult config = configCache.GetOrAdd(
                            (fullConfigPath, options!, strictConfig),
                            key => FormatConfigFileParser.Parse(
                                key.Path,
                                File.ReadAllText(key.Path),
                                key.Strict,
                                key.Defaults));
                        if (!config.IsValid || config.Options == null)
                        {
                            string diagnostic = $"{fullConfigPath}: {config.Error}";
                            results.Add((
                                path,
                                null,
                                reportedErrors.TryAdd(diagnostic, 0) ? diagnostic : null,
                                [],
                                true,
                                true,
                                false));
                            configFailed = true;
                            break;
                        }

                        if (!strictConfig
                            && config.Warnings != null
                            && reportedWarnings.TryAdd(fullConfigPath, 0))
                        {
                            warnings.AddRange(config.Warnings.Select(warning => $"{fullConfigPath}: warning: {warning}"));
                        }

                        string relativePath = Path.GetRelativePath(Path.GetDirectoryName(fullConfigPath)!, path)
                            .Replace(Path.DirectorySeparatorChar, '/');
                        if (config.Files != null)
                        {
                            bool included = config.Files.Include.Count == 0
                                || config.Files.Include.Any(pattern => MatchesGlob(pattern, relativePath));
                            bool excluded = config.Files.Exclude.Any(pattern => MatchesGlob(pattern, relativePath));
                            if (!included || excluded)
                            {
                                options = null;
                                break;
                            }
                        }

                        if (config.Overrides != null)
                        {
                            foreach (FormatOverride formatOverride in config.Overrides)
                            {
                                if (formatOverride.Include.Any(pattern => MatchesGlob(pattern, relativePath)))
                                {
                                    enabled = formatOverride.Enabled;
                                }
                            }
                        }

                        options = config.Options;
                    }

                    if (configFailed)
                    {
                        ReportFileStatus(path, false, true);
                        continue;
                    }

                    if (options == null || !enabled)
                    {
                        results.Add((path, null, null, warnings.ToArray(), false, false, false));
                        continue;
                    }

                    options = ApplyCommandLineOverrides(
                        options!,
                        lineWidthOverride,
                        indentSizeOverride,
                        useTabsOverride,
                        finalNewlineOverride,
                        lineEndingOverrideSet,
                        lineEndingOverride);
                    FormatResult result = CSharpFormatter.Format(source, options);
                    if (result.HasSyntaxErrors)
                    {
                        results.Add((path, null, $"{path}: C# syntax errors; file was not changed.", warnings.ToArray(), true, false, false));
                        ReportFileStatus(path, false, true);
                        continue;
                    }

                    if (result.HasChanges && !checkOnly && !diffOnly)
                    {
                        await File.WriteAllTextAsync(path, result.Text);
                    }

                    string? output = result.HasChanges && diffOnly
                        ? UnifiedDiff.Create(path, source, result.Text)
                        : null;
                    results.Add((path, output, null, warnings.ToArray(), false, false, result.HasChanges));
                    ReportFileStatus(path, result.HasChanges, false);
                    if (output != null)
                    {
                        lock (statusLock)
                        {
                            Console.Write(output);
                        }
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
                {
                    results.Add((path, null, $"{path}: {exception.Message}", [], true, false, false));
                    ReportFileStatus(path, false, true);
                }
            }
        }))
        .ToArray();

    await Task.WhenAll(workers.Append(producer));
    if (scanError != null)
    {
        Console.Error.WriteLine($"{root}: {scanError.Message}");
        WriteStyleSummary();
        return 1;
    }

    int failures = 0;
    int configurationFailures = 0;
    int changedFiles = 0;
    foreach (var result in results.OrderBy(item => item.Path, StringComparer.Ordinal))
    {
        foreach (string warning in result.Warnings)
        {
            Console.Error.WriteLine(warning);
        }

        if (result.Diagnostic != null)
        {
            Console.Error.WriteLine(result.Diagnostic);
        }

        if (result.Failed)
        {
            failures++;
            if (result.ConfigFailed)
            {
                configurationFailures++;
            }
        }

        if (result.Changed)
        {
            changedFiles++;
        }
    }

    if (verbose && !quiet)
    {
        Console.Error.WriteLine($"Processed {results.Count} files; {changedFiles} had formatting changes; {failures} failed.");
    }

    WriteStyleSummary();
    return configurationFailures > 0
        ? 3
        : failures > 0
            ? 1
            : checkOnlyMode
                ? checkPass && changedFiles > 0 ? 1 : 0
                : checkOnly && changedFiles > 0 ? 2 : 0;
}

static IEnumerable<string> EnumerateWorkspaceFiles(
    string root,
    bool includeGenerated,
    IReadOnlyList<string> includePatterns,
    IReadOnlyList<string> excludePatterns)
{
    var pending = new Stack<string>();
    pending.Push(root);
    while (pending.Count > 0)
    {
        string directory = pending.Pop();
        foreach (string filePath in Directory.EnumerateFiles(directory, "*.cs", SearchOption.TopDirectoryOnly))
        {
            if ((includeGenerated || !IsGenerated(filePath))
                && MatchesFilePatterns(root, filePath, includePatterns, excludePatterns))
            {
                yield return filePath;
            }
        }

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
}

static FormatOptions ApplyCommandLineOverrides(
    FormatOptions options,
    int? lineWidth,
    int? indentSize,
    bool? useTabs,
    bool? finalNewline,
    bool lineEndingOverrideSet,
    string? lineEnding)
{
    return options with
    {
        LineWidth = lineWidth ?? options.LineWidth,
        IndentSize = indentSize ?? options.IndentSize,
        UseTabs = useTabs ?? options.UseTabs,
        FinalNewline = finalNewline ?? options.FinalNewline,
        NewLine = lineEndingOverrideSet ? lineEnding : options.NewLine
    };
}

static string[] DiscoverFiles(
    string root,
    bool includeGenerated,
    IReadOnlyList<string> includePatterns,
    IReadOnlyList<string> excludePatterns)
{
    var pending = new Stack<string>();
    var files = new List<string>();
    pending.Push(root);

    while (pending.Count > 0)
    {
        string directory = pending.Pop();
        files.AddRange(
            Directory.EnumerateFiles(directory, "*.cs", SearchOption.TopDirectoryOnly)
                .Where(filePath => includeGenerated || !IsGenerated(filePath))
                .Where(filePath => MatchesFilePatterns(root, filePath, includePatterns, excludePatterns)));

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

static bool MatchesFilePatterns(
    string root,
    string filePath,
    IReadOnlyList<string> includePatterns,
    IReadOnlyList<string> excludePatterns)
{
    string relativePath = Path.GetRelativePath(root, filePath)
        .Replace(Path.DirectorySeparatorChar, '/');
    bool included = includePatterns.Count == 0
        || includePatterns.Any(pattern => MatchesGlob(pattern, relativePath));
    bool excluded = excludePatterns.Any(pattern => MatchesGlob(pattern, relativePath));
    return included && !excluded;
}

static bool MatchesGlob(string pattern, string relativePath)
{
    string[] patternParts = pattern.Replace('\\', '/').TrimStart('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
    string[] pathParts = relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
    var current = new bool[pathParts.Length + 1];
    current[0] = true;

    foreach (string patternPart in patternParts)
    {
        var next = new bool[pathParts.Length + 1];
        if (patternPart == "**")
        {
            for (int pathIndex = 0; pathIndex <= pathParts.Length; pathIndex++)
            {
                if (current[pathIndex])
                {
                    for (int matchIndex = pathIndex; matchIndex <= pathParts.Length; matchIndex++)
                    {
                        next[matchIndex] = true;
                    }
                }
            }
        }
        else
        {
            for (int pathIndex = 0; pathIndex < pathParts.Length; pathIndex++)
            {
                if (current[pathIndex] && MatchesSegment(patternPart, pathParts[pathIndex]))
                {
                    next[pathIndex + 1] = true;
                }
            }
        }

        current = next;
    }

    return current[pathParts.Length];
}

static bool MatchesSegment(string pattern, string value)
{
    int patternIndex = 0;
    int valueIndex = 0;
    int starIndex = -1;
    int retryIndex = 0;

    while (valueIndex < value.Length)
    {
        if (patternIndex < pattern.Length
            && (pattern[patternIndex] == '?' || pattern[patternIndex] == value[valueIndex]))
        {
            patternIndex++;
            valueIndex++;
        }
        else if (patternIndex < pattern.Length && pattern[patternIndex] == '*')
        {
            starIndex = patternIndex++;
            retryIndex = valueIndex;
        }
        else if (starIndex >= 0)
        {
            patternIndex = starIndex + 1;
            valueIndex = ++retryIndex;
        }
        else
        {
            return false;
        }
    }

    while (patternIndex < pattern.Length && pattern[patternIndex] == '*')
    {
        patternIndex++;
    }

    return patternIndex == pattern.Length;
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

static bool MatchesConfiguredFiles(
    string sourcePath,
    ConcurrentDictionary<(string Path, FormatOptions Defaults, bool Strict), FormatConfigResult> configCache,
    ConcurrentDictionary<string, string[]> configPathsCache,
    bool strictConfig,
    string? configPathOverride,
    bool noConfig,
    HashSet<string> reportedWarnings,
    HashSet<string> reportedErrors)
{
    List<(string Path, FormatConfigResult Config)> configs;
    try
    {
        FormatOptions editorOptions = GetEditorOptions(sourcePath, noConfig);
        configs = LoadConfigChain(sourcePath, editorOptions, configCache, configPathsCache, strictConfig, configPathOverride, noConfig);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
        return true;
    }

    bool enabled = true;
    foreach ((string configPath, FormatConfigResult config) in configs)
    {
        if (!strictConfig && config.Warnings != null)
        {
            foreach (string warning in config.Warnings)
            {
                string diagnostic = $"{configPath}: warning: {warning}";
                if (reportedWarnings.Add(diagnostic))
                {
                    Console.Error.WriteLine(diagnostic);
                }
            }
        }

        if (!config.IsValid)
        {
            string diagnostic = $"{configPath}: {config.Error}";
            if (reportedErrors.Add(diagnostic))
            {
                Console.Error.WriteLine(diagnostic);
            }

            return true;
        }

        string configRoot = Path.GetDirectoryName(configPath)!;
        string relativePath = Path.GetRelativePath(configRoot, Path.GetFullPath(sourcePath))
            .Replace(Path.DirectorySeparatorChar, '/');
        if (config.Files != null)
        {
            bool included = config.Files.Include.Count == 0
                || config.Files.Include.Any(pattern => MatchesGlob(pattern, relativePath));
            bool excluded = config.Files.Exclude.Any(pattern => MatchesGlob(pattern, relativePath));
            if (!included || excluded)
            {
                return false;
            }
        }

        if (config.Overrides != null)
        {
            foreach (FormatOverride formatOverride in config.Overrides)
            {
                if (formatOverride.Include.Any(pattern => MatchesGlob(pattern, relativePath)))
                {
                    enabled = formatOverride.Enabled;
                }
            }
        }
    }

    return enabled;
}

static List<(string Path, FormatConfigResult Config)> LoadConfigChain(
    string sourcePath,
    FormatOptions editorOptions,
    ConcurrentDictionary<(string Path, FormatOptions Defaults, bool Strict), FormatConfigResult> configCache,
    ConcurrentDictionary<string, string[]> configPathsCache,
    bool strictConfig,
    string? configPathOverride,
    bool noConfig)
{
    var configs = new List<(string Path, FormatConfigResult Config)>();
    FormatOptions defaults = editorOptions;
    foreach (string configPath in FindConfigPaths(sourcePath, configPathsCache, configPathOverride, noConfig))
    {
        string fullConfigPath = Path.GetFullPath(configPath);
        FormatConfigResult config = configCache.GetOrAdd(
            (fullConfigPath, defaults, strictConfig),
            key => FormatConfigFileParser.Parse(key.Path, File.ReadAllText(key.Path), key.Strict, key.Defaults));
        configs.Add((fullConfigPath, config));
        if (!config.IsValid)
        {
            break;
        }

        defaults = config.Options!;
    }

    return configs;
}

static void WriteUsage(TextWriter writer)
{
    writer.WriteLine("Usage: csformat [--help] [-v|--version] [--check] [--check-only [--check-pass]] [-f|--file <file.cs> [...]] [--diff] [-c|--config <path>] [--no-config] [--list-files] [--validate-config] [--check-config [<path>]] [--explain-config] [--quiet] [--verbose] [-j<count>|-j <count>|--jobs <count>] [--indent-style <space|tab>] [--indent-size <columns>] [--final-newline|--no-final-newline] [--line-ending <preserve|lf|crlf>] [--line-width <columns>] [--include <glob>] [--exclude <glob>] [--include-generated] [--strict-config] [--stdin [--stdin-filename <path>] | <file.cs|directory> [...]]");
}

static void WriteConfigExplanation(
    string sourcePath,
    FormatOptions editorOptions,
    IReadOnlyList<(string Path, FormatConfigResult Config)> configs,
    FormatOptions effective,
    int? lineWidthOverride,
    int? indentSizeOverride,
    bool? useTabsOverride,
    bool? finalNewlineOverride,
    bool lineEndingOverrideSet,
    string? lineEndingOverride)
{
    bool selected = true;
    bool enabled = true;
    Console.WriteLine($"{sourcePath}:");
    if (configs.Count == 0)
    {
        Console.WriteLine("  config: none");
    }

    foreach ((string configPath, FormatConfigResult config) in configs)
    {
        Console.WriteLine($"  config: {configPath} ({(config.IsValid ? "applied" : "invalid")})");
        if (!config.IsValid)
        {
            Console.WriteLine($"    error: {config.Error}");
            continue;
        }

        string configRoot = Path.GetDirectoryName(configPath)!;
        string relativePath = Path.GetRelativePath(configRoot, Path.GetFullPath(sourcePath))
            .Replace(Path.DirectorySeparatorChar, '/');
        if (config.Files != null)
        {
            bool included = config.Files.Include.Count == 0
                || config.Files.Include.Any(pattern => MatchesGlob(pattern, relativePath));
            bool excluded = config.Files.Exclude.Any(pattern => MatchesGlob(pattern, relativePath));
            selected = selected && included && !excluded;
            Console.WriteLine($"    files: {(included && !excluded ? "included" : "excluded")}");
        }

        if (config.Overrides != null)
        {
            foreach (FormatOverride formatOverride in config.Overrides)
            {
                if (formatOverride.Include.Any(pattern => MatchesGlob(pattern, relativePath)))
                {
                    enabled = formatOverride.Enabled;
                    Console.WriteLine($"    override: {(formatOverride.Enabled ? "enabled" : "disabled")} ({string.Join(", ", formatOverride.Include)})");
                }
            }
        }
    }

    Console.WriteLine($"  selected: {selected && enabled}");
    var commandLineOverrides = new List<string>();
    if (lineWidthOverride != null)
    {
        commandLineOverrides.Add($"lineWidth={lineWidthOverride.Value}");
    }

    if (indentSizeOverride != null)
    {
        commandLineOverrides.Add($"indentSize={indentSizeOverride.Value}");
    }

    if (useTabsOverride != null)
    {
        commandLineOverrides.Add($"useTabs={useTabsOverride.Value}");
    }

    if (finalNewlineOverride != null)
    {
        commandLineOverrides.Add($"finalNewline={finalNewlineOverride.Value}");
    }

    if (lineEndingOverrideSet)
    {
        commandLineOverrides.Add($"lineEnding={lineEndingOverride}");
    }

    Console.WriteLine($"  command-line overrides: {(commandLineOverrides.Count == 0 ? "none" : string.Join(", ", commandLineOverrides))}");

    FormatOptions defaults = new();
    string lineWidthSource = editorOptions.LineWidth == defaults.LineWidth ? "built-in defaults" : "EditorConfig";
    string indentSizeSource = editorOptions.IndentSize == defaults.IndentSize ? "built-in defaults" : "EditorConfig";
    string useTabsSource = editorOptions.UseTabs == defaults.UseTabs ? "built-in defaults" : "EditorConfig";
    string finalNewlineSource = editorOptions.FinalNewline == defaults.FinalNewline ? "built-in defaults" : "EditorConfig";
    string lineEndingSource = editorOptions.NewLine == defaults.NewLine ? "built-in defaults" : "EditorConfig";
    FormatOptions previous = editorOptions;
    foreach ((string configPath, FormatConfigResult config) in configs)
    {
        if (!config.IsValid || config.Options == null)
        {
            continue;
        }

        FormatOptions configured = config.Options;
        if (configured.LineWidth != previous.LineWidth)
        {
            lineWidthSource = configPath;
        }

        if (configured.IndentSize != previous.IndentSize)
        {
            indentSizeSource = configPath;
        }

        if (configured.UseTabs != previous.UseTabs)
        {
            useTabsSource = configPath;
        }

        if (configured.FinalNewline != previous.FinalNewline)
        {
            finalNewlineSource = configPath;
        }

        if (configured.NewLine != previous.NewLine)
        {
            lineEndingSource = configPath;
        }

        previous = configured;
    }

    if (lineWidthOverride != null)
    {
        lineWidthSource = "command line";
    }

    if (indentSizeOverride != null)
    {
        indentSizeSource = "command line";
    }

    if (useTabsOverride != null)
    {
        useTabsSource = "command line";
    }

    if (finalNewlineOverride != null)
    {
        finalNewlineSource = "command line";
    }

    if (lineEndingOverrideSet)
    {
        lineEndingSource = "command line";
    }

    Console.WriteLine($"  sources: lineWidth={lineWidthSource}, indentSize={indentSizeSource}, useTabs={useTabsSource}, finalNewline={finalNewlineSource}, lineEnding={lineEndingSource}");
    Console.WriteLine($"  effective: lineWidth={effective.LineWidth}, indentSize={effective.IndentSize}, useTabs={effective.UseTabs}, finalNewline={effective.FinalNewline}, lineEnding={effective.NewLine switch { "\n" => "lf", "\r\n" => "crlf", _ => "preserve" }}");
}

static FormatOptions GetEditorOptions(string sourcePath, bool noConfig)
{
    return noConfig ? new FormatOptions() : EditorConfigParser.Parse(sourcePath);
}

static string[] FindConfigPaths(
    string sourcePath,
    ConcurrentDictionary<string, string[]> configPathsCache,
    string? configPathOverride,
    bool noConfig)
{
    if (noConfig)
    {
        return [];
    }

    if (configPathOverride != null)
    {
        return [configPathOverride];
    }

    string directory = Path.GetDirectoryName(Path.GetFullPath(sourcePath))!;
    return GetConfigPaths(directory, configPathsCache);
}

static string[] GetConfigPaths(
    string directory,
    ConcurrentDictionary<string, string[]> configPathsCache)
{
    return configPathsCache.GetOrAdd(directory, currentDirectory =>
    {
        string[] names = [".csformat.json", ".csformat.toml", ".csformat.xml", ".csformat"];
        string[] discoveredPaths = names
            .Select(name => Path.Combine(currentDirectory, name))
            .Where(File.Exists)
            .ToArray();
        if (discoveredPaths.Length > 1)
        {
            throw new InvalidDataException($"Multiple configuration files found in '{currentDirectory}': {string.Join(", ", discoveredPaths.Select(Path.GetFileName))}.");
        }

        string? configPath = discoveredPaths.Length == 0 ? null : discoveredPaths[0];
        if (configPath != null && FormatConfigFileParser.HasRootMarker(configPath, File.ReadAllText(configPath)))
        {
            return [configPath];
        }

        string[] inheritedPaths = Directory.GetParent(currentDirectory) is DirectoryInfo parent
            ? GetConfigPaths(parent.FullName, configPathsCache)
            : [];
        if (configPath == null)
        {
            return inheritedPaths;
        }

        var configPaths = new string[inheritedPaths.Length + 1];
        inheritedPaths.CopyTo(configPaths, 0);
        configPaths[^1] = configPath;
        return configPaths;
    });
}
