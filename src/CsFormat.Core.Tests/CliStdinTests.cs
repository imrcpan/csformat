using System.Diagnostics;
using CsFormat.Core.Format;

namespace CsFormat.Core.Tests;

public sealed class CliStdinTests
{
    private static readonly Lazy<Task<string>> BuiltCliPath = new(BuildCliAsync);

    [Fact]
    public async Task VersionWritesVersionAndExitsSuccessfully()
    {
        CliResult result = await RunCli(string.Empty, "-v");

        Assert.Equal(0, result.ExitCode);
        Assert.Matches(@"\Acsformat version \S+\r?\n\z", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task CheckConfigUsesWorkspaceDefaultOrExplicitPath()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-check-config-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string workspaceConfig = Path.Combine(root, ".csformat.xml");
        string explicitConfig = Path.Combine(root, "custom.any");
        try
        {
            await File.WriteAllTextAsync(
                workspaceConfig,
                "<csformat version=\"1\"><format><lineWidth>90</lineWidth></format></csformat>");
            await File.WriteAllTextAsync(explicitConfig, "version = 1\n[format]\nlineWidth = 88\n");

            CliResult workspace = await RunCliInDirectory(string.Empty, root, "--check-config");
            CliResult explicitFile = await RunCli(string.Empty, "--check-config", explicitConfig);

            Assert.Equal(0, workspace.ExitCode);
            Assert.Contains($"{workspaceConfig}: valid", workspace.Stdout);
            Assert.Equal(0, explicitFile.ExitCode);
            Assert.Contains($"{explicitConfig}: valid", explicitFile.Stdout);

            await File.WriteAllTextAsync(explicitConfig, "version = 2\n");
            CliResult invalid = await RunCli(string.Empty, "--check-config", explicitConfig);
            Assert.Equal(3, invalid.ExitCode);
            Assert.Contains("invalid", invalid.Stdout);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExplicitFileListTouchesOnlyNamedFiles()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-file-list-{Guid.NewGuid():N}");
        string nested = Path.Combine(root, "nested");
        Directory.CreateDirectory(nested);
        string first = Path.Combine(root, "First.cs");
        string second = Path.Combine(nested, "Second.cs");
        string ignored = Path.Combine(root, "Ignored.cs");
        const string source = "class C{}\n";
        const string invalid = "class {";
        try
        {
            await File.WriteAllTextAsync(first, source);
            await File.WriteAllTextAsync(second, source);
            await File.WriteAllTextAsync(ignored, invalid);

            CliResult result = await RunCli(string.Empty, "-f", first, second);

            Assert.Equal(0, result.ExitCode);
            Assert.NotEqual(source, await File.ReadAllTextAsync(first));
            Assert.NotEqual(source, await File.ReadAllTextAsync(second));
            Assert.Equal(invalid, await File.ReadAllTextAsync(ignored));
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task NoFileListFormatsTheCurrentWorkspaceRecursively()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-workspace-{Guid.NewGuid():N}");
        string nested = Path.Combine(root, "nested");
        Directory.CreateDirectory(nested);
        string first = Path.Combine(root, "First.cs");
        string second = Path.Combine(nested, "Second.cs");
        const string source = "class C{}\n";
        try
        {
            await File.WriteAllTextAsync(first, source);
            await File.WriteAllTextAsync(second, source);

            CliResult result = await RunCliInDirectory(string.Empty, root);

            Assert.Equal(0, result.ExitCode);
            Assert.NotEqual(source, await File.ReadAllTextAsync(first));
            Assert.NotEqual(source, await File.ReadAllTextAsync(second));
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task WorkspaceModeAcceptsCompactAndSeparatedJobCounts()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-workspace-jobs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string first = Path.Combine(root, "First.cs");
        string second = Path.Combine(root, "Second.cs");
        const string source = "class C{}\n";
        try
        {
            await File.WriteAllTextAsync(first, source);
            await File.WriteAllTextAsync(second, source);

            CliResult compact = await RunCliInDirectory(string.Empty, root, "--check-only", "-j8");
            CliResult separated = await RunCliInDirectory(string.Empty, root, "--check-only", "-j", "8");

            Assert.Equal(0, compact.ExitCode);
            Assert.Equal(0, separated.ExitCode);
            Assert.Contains("NotPass First.cs", compact.Stdout);
            Assert.Contains("NotPass Second.cs", compact.Stdout);
            Assert.Contains("NotPass First.cs", separated.Stdout);
            Assert.Contains("NotPass Second.cs", separated.Stdout);
            Assert.Contains(JoinLines("Style check complete!", "Pass 0 files.", "NotPass 2 files."), compact.Stdout);
            Assert.Contains(JoinLines("Style check complete!", "Pass 0 files.", "NotPass 2 files."), separated.Stdout);
            Assert.Equal(source, await File.ReadAllTextAsync(first));
            Assert.Equal(source, await File.ReadAllTextAsync(second));
            Assert.Empty(compact.Stderr);
            Assert.Empty(separated.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task QuietHidesPassButKeepsFormattedStatusAndSummary()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-quiet-status-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string passed = Path.Combine(root, "Pass.cs");
        string formatted = Path.Combine(root, "Formatted.cs");
        try
        {
            await File.WriteAllTextAsync(passed, CSharpFormatter.Format("class C{}\n").Text);
            await File.WriteAllTextAsync(formatted, "class D{}\n");

            CliResult result = await RunCli(string.Empty, "--quiet", "-f", passed, formatted);

            Assert.Equal(0, result.ExitCode);
            Assert.DoesNotContain($"Pass {Path.GetRelativePath(Environment.CurrentDirectory, passed)}", result.Stdout);
            Assert.Contains($"Formatted {Path.GetRelativePath(Environment.CurrentDirectory, formatted)}", result.Stdout);
            Assert.Contains(JoinLines("Style format complete!", "Pass 1 files.", "Formatted 1 files."), result.Stdout);

            await File.WriteAllTextAsync(formatted, "class D{}\n");
            CliResult shortOption = await RunCli(string.Empty, "-q", "--check-only", "-f", passed, formatted);

            Assert.Equal(0, shortOption.ExitCode);
            Assert.DoesNotContain($"Pass {Path.GetRelativePath(Environment.CurrentDirectory, passed)}", shortOption.Stdout);
            Assert.Contains($"NotPass {Path.GetRelativePath(Environment.CurrentDirectory, formatted)}", shortOption.Stdout);
            Assert.Contains(JoinLines("Style check complete!", "Pass 1 files.", "NotPass 1 files."), shortOption.Stdout);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CheckOnlyReportsStatusAndCheckPassControlsExitCode()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-check-only-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string path = Path.Combine(root, "Input.cs");
        const string unformatted = "class C{}\n";
        try
        {
            await File.WriteAllTextAsync(path, unformatted);

            CliResult reportOnly = await RunCli(string.Empty, "--check-only", path);
            CliResult failOnChanges = await RunCli(string.Empty, "--check-only", "--check-pass", path);

            Assert.Equal(0, reportOnly.ExitCode);
            Assert.Contains("NotPass", reportOnly.Stdout);
            Assert.Contains(JoinLines("Style check complete!", "Pass 0 files.", "NotPass 1 files."), reportOnly.Stdout);
            Assert.Equal(1, failOnChanges.ExitCode);
            Assert.Equal(unformatted, await File.ReadAllTextAsync(path));

            string formatted = CSharpFormatter.Format(unformatted).Text;
            await File.WriteAllTextAsync(path, formatted);
            CliResult passes = await RunCli(string.Empty, "--check-only", "--check-pass", path);

            Assert.Equal(0, passes.ExitCode);
            Assert.Contains("Pass", passes.Stdout);
            Assert.Contains(JoinLines("Style check complete!", "Pass 1 files.", "NotPass 0 files."), passes.Stdout);
            Assert.Equal(formatted, await File.ReadAllTextAsync(path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ConfigShortOptionLoadsCustomTomlPath()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-custom-config-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, "format.conf");
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}\n");
            await File.WriteAllTextAsync(configPath, "version = 1\n[format]\nfinalNewline = false\n");

            CliResult result = await RunCli(string.Empty, "-c", configPath, sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.False((await File.ReadAllTextAsync(sourcePath)).EndsWith("\n", StringComparison.Ordinal));
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ZeroMemberSpacingKeepsAdjacentPropertiesThroughCli()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-adjacent-members-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, "format.jsonc");
        const string source = """
            public sealed class ApprovalRequest
            {
                public string SessionId => Call.SessionId;
                public string AgentId => Call.AgentId;
                public long AgentTurnNumber => Call.TurnNumber;
                public Guid ApprovalId { get; }
                public Guid ToolCallId => Call.Id;
                public ToolCall Call { get; }
            }
            """;
        try
        {
            await File.WriteAllTextAsync(sourcePath, source);
            await File.WriteAllTextAsync(
                configPath,
                "{ \"version\": 1, \"format\": { \"blankLinesBetweenMembers\": 0, \"blankLinePolicy\": \"preserveAtMostOne\" } }");

            CliResult result = await RunCli(string.Empty, "--config", configPath, sourcePath);
            string formatted = await File.ReadAllTextAsync(sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.DoesNotContain("SessionId => Call.SessionId;\n\n", formatted);
            Assert.DoesNotContain("AgentId => Call.AgentId;\n\n", formatted);
            Assert.DoesNotContain("AgentTurnNumber => Call.TurnNumber;\n\n", formatted);
            Assert.DoesNotContain("ApprovalId { get; }\n\n", formatted);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task PreserveBlankLinesKeepsControlBoundariesWithMemberSpacing()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-control-blank-lines-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, "format.jsonc");
        const string source = """
            class C
            {
                void M()
                {
                    foreach (var item in Items()) {
                        Use(item);
                    }

                    if (condition)
                        Throw();

                    Continue();
                }
            }
            """;
        try
        {
            await File.WriteAllTextAsync(sourcePath, source);
            await File.WriteAllTextAsync(
                configPath,
                "{ \"version\": 1, \"format\": { \"blankLinesBetweenMembers\": 1, \"blankLinePolicy\": \"preserveAtMostOne\" } }");

            CliResult result = await RunCli(string.Empty, "--config", configPath, sourcePath);
            string formatted = await File.ReadAllTextAsync(sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains(JoinLines("Use(item);", "        }", "", "        if (condition)"), formatted);
            Assert.Contains(JoinLines("Throw();", "", "        Continue();"), formatted);
            Assert.Equal(formatted, CSharpFormatter.Format(formatted, new FormatOptions
            {
                BlankLinesBetweenMembers = 1,
                BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
            }).Text);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task PreserveBlankLinesKeepsCommentsAndSwitchSectionsThroughCli()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-comment-blank-lines-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, "format.jsonc");
        const string source = """
            class C
            {
                void First() { } /* member note */ void Second() { }

                void M(int value)
                {
                    A(); // trailing


                    B();
                    switch (value)
                    {
                        case 1:
                            A();
                            break;


                        case 2:
                            B();
                            break;
                    }
                }
            }
            """;
        try
        {
            await File.WriteAllTextAsync(sourcePath, source);
            await File.WriteAllTextAsync(
                configPath,
                "{ \"version\": 1, \"format\": { \"blankLinesBetweenMembers\": 1, \"blankLinePolicy\": \"preserveAtMostOne\" } }");

            CliResult result = await RunCli(string.Empty, "--config", configPath, sourcePath);
            string formatted = await File.ReadAllTextAsync(sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains(JoinLines("/* member note */", "", "    void Second"), formatted);
            Assert.Contains(JoinLines("// trailing", "", "        B();"), formatted);
            Assert.Contains(JoinLines("break;", "", "            case 2:"), formatted);
            Assert.Equal(formatted, CSharpFormatter.Format(formatted, new FormatOptions
            {
                BlankLinesBetweenMembers = 1,
                BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
            }).Text);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task MultipleDiscoveredConfigFormatsFailWithConflict()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-config-conflict-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}\n");
            await File.WriteAllTextAsync(Path.Combine(root, ".csformat.json"), "{ \"version\": 1 }");
            await File.WriteAllTextAsync(Path.Combine(root, ".csformat.toml"), "version = 1\n");

            CliResult result = await RunCli(string.Empty, sourcePath);

            Assert.NotEqual(0, result.ExitCode);
            Assert.Contains("Multiple configuration files", result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task StdinFilenameLoadsPathConfiguration()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-stdin-config-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, ".csformat");
        try
        {
            await File.WriteAllTextAsync(sourcePath, string.Empty);
            await File.WriteAllTextAsync(configPath, "{ \"version\": 1, \"format\": { \"finalNewline\": false } }");

            CliResult result = await RunCli("class C{}", "--stdin", "--stdin-filename", sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.False(result.Stdout.EndsWith("\n", StringComparison.Ordinal));
            Assert.Empty(result.Stderr);
            Assert.Equal(string.Empty, await File.ReadAllTextAsync(sourcePath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task StdinFilenameLoadsInheritedProjectConfigurations()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-stdin-config-chain-{Guid.NewGuid():N}");
        string sourceDirectory = Path.Combine(root, "src");
        Directory.CreateDirectory(sourceDirectory);
        string sourcePath = Path.Combine(sourceDirectory, "Input.cs");
        string parentConfigPath = Path.Combine(root, ".csformat");
        string childConfigPath = Path.Combine(sourceDirectory, ".csformat");
        try
        {
            await File.WriteAllTextAsync(sourcePath, string.Empty);
            await File.WriteAllTextAsync(
                parentConfigPath,
                "{ \"version\": 1, \"format\": { \"indentation\": { \"size\": 2 } } }");
            await File.WriteAllTextAsync(
                childConfigPath,
                "{ \"version\": 1, \"format\": { \"finalNewline\": false } }");

            CliResult result = await RunCli(
                "class C{void M(){int value=1;}}",
                "--stdin",
                "--stdin-filename",
                sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("\n  void M()", result.Stdout, StringComparison.Ordinal);
            Assert.Contains("\n  { int value = 1; }", result.Stdout, StringComparison.Ordinal);
            Assert.False(result.Stdout.EndsWith("\n", StringComparison.Ordinal));
            Assert.Empty(result.Stderr);
            Assert.Equal(string.Empty, await File.ReadAllTextAsync(sourcePath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExplicitConfigPathControlsFormattingOutsideSourceDirectory()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-config-{Guid.NewGuid():N}");
        string sourceDirectory = Path.Combine(root, "source");
        string configDirectory = Path.Combine(root, "config");
        Directory.CreateDirectory(sourceDirectory);
        Directory.CreateDirectory(configDirectory);
        string path = Path.Combine(sourceDirectory, "Input.cs");
        string configPath = Path.Combine(configDirectory, "custom.csformat");
        try
        {
            await File.WriteAllTextAsync(path, "class C{}\n");
            await File.WriteAllTextAsync(configPath, "{ \"version\": 1, \"format\": { \"finalNewline\": false } }");

            CliResult result = await RunCli(string.Empty, "--config", configPath, path);
            string formatted = await File.ReadAllTextAsync(path);

            Assert.Equal(0, result.ExitCode);
            Assert.False(formatted.EndsWith("\n", StringComparison.Ordinal));
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task NoConfigSkipsDiscoveredProjectConfiguration()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-no-config-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string path = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, ".csformat");
        try
        {
            await File.WriteAllTextAsync(path, "class C{}\n");
            await File.WriteAllTextAsync(configPath, "{ \"version\": 1, \"format\": { \"finalNewline\": false } }");

            CliResult result = await RunCli(string.Empty, "--no-config", path);
            string formatted = await File.ReadAllTextAsync(path);

            Assert.Equal(0, result.ExitCode);
            Assert.EndsWith("\n", formatted, StringComparison.Ordinal);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task NoConfigSkipsEditorConfigFiles()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-no-editorconfig-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string editorConfigPath = Path.Combine(root, ".editorconfig");
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}");
            await File.WriteAllTextAsync(
                editorConfigPath,
                "root = true\n[*.cs]\ninsert_final_newline = false\n");

            CliResult result = await RunCli(string.Empty, "--no-config", sourcePath);
            CliResult stdin = await RunCli("class C{}", "--no-config", "--stdin", "--stdin-filename", sourcePath);
            string formatted = await File.ReadAllTextAsync(sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(0, stdin.ExitCode);
            Assert.EndsWith("\n", formatted, StringComparison.Ordinal);
            Assert.EndsWith("\n", stdin.Stdout, StringComparison.Ordinal);
            Assert.Empty(result.Stderr);
            Assert.Empty(stdin.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ListFilesReportsSelectedFilesWithoutFormatting()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-list-{Guid.NewGuid():N}");
        string nested = Path.Combine(root, "nested");
        Directory.CreateDirectory(nested);
        string first = Path.Combine(root, "First.cs");
        string second = Path.Combine(nested, "Second.cs");
        string excluded = Path.Combine(root, "Skip.cs");
        try
        {
            await File.WriteAllTextAsync(first, "class First{}\n");
            await File.WriteAllTextAsync(second, "class Second{}\n");
            await File.WriteAllTextAsync(excluded, "class Skip{}\n");

            CliResult result = await RunCli(string.Empty, "--list-files", "--exclude", "Skip.cs", root);

            Assert.Equal(0, result.ExitCode);
            string[] outputLines = result.Stdout.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            Assert.Matches(@"\Acsformat version \S+\z", outputLines[0]);
            Assert.Equal(new[] { first, second, string.Empty }, outputLines[1..]);
            Assert.Empty(result.Stderr);
            Assert.Equal("class First{}\n", await File.ReadAllTextAsync(first));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ListFilesReturnsFailureForInvalidStrictConfig()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-list-strict-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, ".csformat");
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}\n");
            await File.WriteAllTextAsync(configPath, "{ \"version\": 1, \"unknownSetting\": true }");

            CliResult result = await RunCliInDirectory(
                string.Empty,
                root,
                "--list-files",
                "--strict-config",
                sourcePath);

            Assert.Equal(3, result.ExitCode);
            Assert.Contains(sourcePath, result.Stdout, StringComparison.Ordinal);
            Assert.Contains("unknownSetting", result.Stderr, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ValidateConfigReportsValidAndInvalidExplicitFiles()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-validate-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string configPath = Path.Combine(root, "custom.csformat");
        try
        {
            await File.WriteAllTextAsync(configPath, "{ \"version\": 1, \"unknownSetting\": true }");
            CliResult warning = await RunCli(string.Empty, "--validate-config", "--config", configPath);
            CliResult strict = await RunCli(string.Empty, "--validate-config", "--strict-config", "--config", configPath);

            await File.WriteAllTextAsync(configPath, "{ \"version\": 99 }");
            CliResult invalid = await RunCli(string.Empty, "--validate-config", "--config", configPath);

            Assert.Equal(0, warning.ExitCode);
            Assert.Contains("valid", warning.Stdout, StringComparison.Ordinal);
            Assert.Contains("warning:", warning.Stdout, StringComparison.Ordinal);
            Assert.Empty(warning.Stderr);
            Assert.Equal(3, strict.ExitCode);
            Assert.Contains("invalid", strict.Stdout, StringComparison.Ordinal);
            Assert.Contains("error:", strict.Stdout, StringComparison.Ordinal);
            Assert.Equal(3, invalid.ExitCode);
            Assert.Contains("invalid", invalid.Stdout, StringComparison.Ordinal);
            Assert.Contains("error:", invalid.Stdout, StringComparison.Ordinal);
            Assert.Empty(invalid.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ValidateConfigChecksDiscoveredConfigurationChain()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-validate-chain-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string sourcePath = Path.Combine(root, "Input.cs");
        string configPath = Path.Combine(root, ".csformat");
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}\n");
            await File.WriteAllTextAsync(configPath, "{ \"version\": 1 }");
            CliResult valid = await RunCli(string.Empty, "--validate-config", sourcePath);

            await File.WriteAllTextAsync(configPath, "{ \"version\": 99 }");
            CliResult invalid = await RunCli(string.Empty, "--validate-config", sourcePath);

            Assert.Equal(0, valid.ExitCode);
            Assert.Contains($"{configPath}: valid", valid.Stdout, StringComparison.Ordinal);
            Assert.Equal(3, invalid.ExitCode);
            Assert.Contains($"{configPath}: invalid", invalid.Stdout, StringComparison.Ordinal);
            Assert.Empty(valid.Stderr);
            Assert.Empty(invalid.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExplainConfigCombinesEditorConfigProjectConfigsAndCommandLineOverrides()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-config-precedence-{Guid.NewGuid():N}");
        string sourceDirectory = Path.Combine(root, "src");
        Directory.CreateDirectory(sourceDirectory);
        string sourcePath = Path.Combine(sourceDirectory, "Test.cs");
        string editorConfigPath = Path.Combine(root, ".editorconfig");
        string parentConfigPath = Path.Combine(root, ".csformat");
        string childConfigPath = Path.Combine(sourceDirectory, ".csformat");
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}\n");
            await File.WriteAllTextAsync(editorConfigPath, "root = true\n[*.cs]\nindent_style = tab\nindent_size = 3\n");
            await File.WriteAllTextAsync(
                parentConfigPath,
                "{ \"version\": 1, \"format\": { \"indentation\": { \"size\": 2 }, \"lineWidth\": 72 } }");
            await File.WriteAllTextAsync(
                childConfigPath,
                "{ \"version\": 1, \"format\": { \"finalNewline\": false } }");

            CliResult result = await RunCliInDirectory(
                string.Empty,
                sourceDirectory,
                "--indent-size",
                "6",
                "--explain-config",
                sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains($"config: {parentConfigPath} (applied)", result.Stdout, StringComparison.Ordinal);
            Assert.Contains($"config: {childConfigPath} (applied)", result.Stdout, StringComparison.Ordinal);
            Assert.Contains("command-line overrides: indentSize=6", result.Stdout, StringComparison.Ordinal);
            Assert.Contains("effective: lineWidth=72, indentSize=6, useTabs=True, finalNewline=False", result.Stdout, StringComparison.Ordinal);
            Assert.Contains("sources: lineWidth=" + parentConfigPath + ", indentSize=command line, useTabs=EditorConfig", result.Stdout, StringComparison.Ordinal);
            Assert.Contains("finalNewline=" + childConfigPath, result.Stdout, StringComparison.Ordinal);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExplainConfigKeepsAncestorFileExclusionsEffectiveAfterChildOverrides()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-explain-selection-{Guid.NewGuid():N}");
        string sourceDirectory = Path.Combine(root, "src");
        Directory.CreateDirectory(sourceDirectory);
        string sourcePath = Path.Combine(sourceDirectory, "Input.cs");
        string parentConfigPath = Path.Combine(root, ".csformat");
        string childConfigPath = Path.Combine(sourceDirectory, ".csformat");
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}\n");
            await File.WriteAllTextAsync(
                parentConfigPath,
                "{ \"version\": 1, \"files\": { \"exclude\": [\"src/Input.cs\"] } }");
            await File.WriteAllTextAsync(
                childConfigPath,
                "{ \"version\": 1, \"overrides\": [{ \"include\": [\"Input.cs\"], \"format\": { \"enabled\": true } }] }");

            CliResult explanation = await RunCliInDirectory(string.Empty, sourceDirectory, "--explain-config", sourcePath);
            CliResult listing = await RunCliInDirectory(string.Empty, sourceDirectory, "--list-files", sourcePath);

            Assert.Equal(0, explanation.ExitCode);
            Assert.Contains("files: excluded", explanation.Stdout, StringComparison.Ordinal);
            Assert.Contains("override: enabled (Input.cs)", explanation.Stdout, StringComparison.Ordinal);
            Assert.Contains("selected: False", explanation.Stdout, StringComparison.Ordinal);
            Assert.Equal(0, listing.ExitCode);
            Assert.DoesNotContain(sourcePath, listing.Stdout, StringComparison.Ordinal);
            Assert.Empty(explanation.Stderr);
            Assert.Empty(listing.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(".csformat", "{ \"version\": 1, \"root\": true, \"format\": { \"indentation\": { \"size\": 6 } } }")]
    [InlineData(".csformat.toml", "version = 1\nroot = true\n[format.indentation]\nsize = 6\n")]
    [InlineData(".csformat.xml", "<CsFormat Version=\"1\" Root=\"true\"><Format><Indentation><Size>6</Size></Indentation></Format></CsFormat>")]
    public async Task ChildRootConfigIgnoresAncestorConfigurationConflicts(string childConfigName, string childConfigText)
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-root-marker-{Guid.NewGuid():N}");
        string parent = Path.Combine(root, "Parent");
        string child = Path.Combine(parent, "Child");
        Directory.CreateDirectory(child);
        string sourcePath = Path.Combine(child, "Test.cs");
        string jsonConfigPath = Path.Combine(parent, ".csformat.json");
        string tomlConfigPath = Path.Combine(parent, ".csformat.toml");
        string childConfigPath = Path.Combine(child, childConfigName);
        try
        {
            await File.WriteAllTextAsync(sourcePath, "class C{}\n");
            await File.WriteAllTextAsync(jsonConfigPath, "{ \"version\": 1 }");
            await File.WriteAllTextAsync(tomlConfigPath, "version = 1\n");
            await File.WriteAllTextAsync(childConfigPath, childConfigText);

            CliResult result = await RunCliInDirectory(string.Empty, child, "--explain-config", sourcePath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains($"config: {childConfigPath} (applied)", result.Stdout, StringComparison.Ordinal);
            Assert.Contains("effective: lineWidth=0, indentSize=6", result.Stdout, StringComparison.Ordinal);
            Assert.DoesNotContain(jsonConfigPath, result.Stdout, StringComparison.Ordinal);
            Assert.DoesNotContain(tomlConfigPath, result.Stdout, StringComparison.Ordinal);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task StdinRejectsConfigValidationWithClearDiagnostic()
    {
        CliResult result = await RunCli(
            "class C{}",
            "--stdin",
            "--stdin-filename",
            "Input.cs",
            "--validate-config");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("--validate-config", result.Stderr, StringComparison.Ordinal);
        Assert.Empty(result.Stdout);
    }

    [Fact]
    public async Task StdinPreservesConstructorArgumentContinuationFromConfig()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-constructor-continuation-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string configPath = Path.Combine(root, ".csformat");
        try
        {
            await File.WriteAllTextAsync(
                configPath,
                "{ \"version\": 1, \"format\": { \"lineWidth\": 80, \"indentation\": { \"assignmentContinuation\": 1 }, \"wrapping\": { \"arguments\": \"preserve\" } } }");
            const string source = "class C{\n    void M()\n    {\n        currentContext = new AgentContextSnapshot(++contextVersion,\nrequest);\n    }\n}";

            CliResult result = await RunCli(
                source,
                "--stdin",
                "--stdin-filename",
                Path.Combine(root, "Constructor.cs"),
                "--config",
                configPath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("currentContext = new AgentContextSnapshot(++contextVersion,\n            request);", result.Stdout);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task StdinPreservesConstructorContinuationWithFullReportConfiguration()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-full-continuation-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string configPath = Path.Combine(root, ".csformat");
        try
        {
            await File.WriteAllTextAsync(
                configPath,
                "{ \"version\": 1, \"format\": { \"indentation\": { \"style\": \"Space\", \"size\": 4, \"tabWidth\": 4, \"assignmentContinuation\": 1 }, \"lineWidth\": 80, \"wrapping\": { \"arguments\": \"WrapWhenNeeded\", \"parameters\": \"WrapWhenNeeded\", \"newExpressions\": \"WrapWhenNeeded\", \"assignments\": \"WrapWhenNeeded\", \"widths\": { \"assignments\": 60 } } } }");
            const string source = "class C{void M(){currentContext = new AgentContextSnapshot(++contextVersion,\nrequest);}}";

            CliResult result = await RunCli(
                source,
                "--stdin",
                "--stdin-filename",
                Path.Combine(root, "Constructor.cs"),
                "--config",
                configPath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("currentContext = new AgentContextSnapshot(++contextVersion,\n            request);", result.Stdout);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task StdinWritesFormattedOutputOnRepeatedPasses()
    {
        CliResult first = await RunCli("class C{}", "--stdin");
        CliResult second = await RunCli(first.Stdout, "--stdin");

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(0, second.ExitCode);
        Assert.Empty(first.Stderr);
        Assert.Empty(second.Stderr);
        Assert.NotEmpty(first.Stdout);
        Assert.Equal(first.Stdout, second.Stdout);
    }

    [Theory]
    [InlineData("--check")]
    [InlineData("--diff")]
    public async Task StdinDoesNotWriteWhenInputIsAlreadyFormatted(string mode)
    {
        string formatted = CSharpFormatter.Format("class C{}").Text;

        CliResult result = await RunCli(formatted, "--stdin", mode);

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task StdinCheckReturnsChangesNeededWithoutWritingOutput()
    {
        CliResult result = await RunCli("class C{}", "--stdin", "--check");

        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task StdinDiffWritesContextAroundLocalizedChange()
    {
        const string source = "class C\n{\n    void M()\n    {\n        int value=1;\n        int other = 2;\n    }\n}\n";
        const string expected = "--- a/stdin\n+++ b/stdin\n@@ -2,7 +2,7 @@\n {\n     void M()\n     {\n-        int value=1;\n+        int value = 1;\n         int other = 2;\n     }\n }\n";

        CliResult result = await RunCli(source, "--stdin", "--diff");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(expected, result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task StdinDiffAndCheckReturnsChangesNeeded()
    {
        CliResult result = await RunCli("class C{}", "--stdin", "--check", "--diff");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("--- a/stdin\n+++ b/stdin\n", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task StdinDiffSeparatesDistantChanges()
    {
        const string source = "class C\n{\n    void M()\n    {\n        int first=1;\n        int middle1 = 1;\n        int middle2 = 2;\n        int middle3 = 3;\n        int middle4 = 4;\n        int middle5 = 5;\n        int middle6 = 6;\n        int middle7 = 7;\n        int middle8 = 8;\n        int last=2;\n    }\n}\n";

        CliResult result = await RunCli(source, "--stdin", "--diff");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(2, result.Stdout.Split("@@ -", StringSplitOptions.None).Length - 1);
        Assert.Contains("-        int first=1;\n+        int first = 1;", result.Stdout);
        Assert.Contains("-        int last=2;\n+        int last = 2;", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task StdinDiffKeepsRepeatedLinesInContext()
    {
        const string source = "class C\n{\n    void M()\n    {\n        int repeated = 2;\n        int repeated = 2;\n        int value=3;\n        int repeated = 2;\n        int repeated = 2;\n    }\n}\n";

        CliResult result = await RunCli(source, "--stdin", "--diff");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(1, result.Stdout.Split("@@ -", StringSplitOptions.None).Length - 1);
        Assert.Contains("-        int value=3;\n+        int value = 3;", result.Stdout);
        Assert.Contains(" int repeated = 2;", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task StdinDiffPreservesCrlfAndMarksMissingFinalNewline()
    {
        CliResult crlf = await RunCli("class C\n{\n}\n", "--stdin", "--diff", "--line-ending", "crlf");
        CliResult missingOriginalNewline = await RunCli("class C{}", "--stdin", "--diff");
        CliResult missingFormattedNewline = await RunCli("class C{}", "--stdin", "--diff", "--no-final-newline");

        Assert.Contains("+class C\r\n", crlf.Stdout);
        Assert.Contains("+{\r\n", crlf.Stdout);
        Assert.Contains("+}\r\n", crlf.Stdout);
        Assert.Contains("-class C{}\n\\ No newline at end of file\n", missingOriginalNewline.Stdout);
        Assert.Contains("+}\n\\ No newline at end of file\n", missingFormattedNewline.Stdout);
        Assert.Empty(crlf.Stderr);
        Assert.Empty(missingOriginalNewline.Stderr);
        Assert.Empty(missingFormattedNewline.Stderr);
    }

    [Fact]
    public async Task FileDiffUsesContextualOutputWithoutModifyingTheFile()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"csformat-diff-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "Input.cs");
        const string source = "class C {\n    void M() {\n        int value=1;\n    }\n}\n";
        try
        {
            await File.WriteAllTextAsync(path, source);

            CliResult result = await RunCli(string.Empty, "--diff", path);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains($"--- a/{path}\n+++ b/{path}\n", result.Stdout);
            Assert.Equal(source, await File.ReadAllTextAsync(path));
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ExplainConfigReportsConfigurationChainAndEffectiveOptions()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"csformat-explain-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "Input.cs");
        string configPath = Path.Combine(directory, ".csformat");
        const string source = "class C{}\n";
        try
        {
            await File.WriteAllTextAsync(path, source);
            await File.WriteAllTextAsync(configPath, "{ \"version\": 1, \"format\": { \"lineWidth\": 80 } }");

            CliResult result = await RunCli(string.Empty, "--explain-config", path);
            CliResult overridden = await RunCli(string.Empty, "--explain-config", "--line-width", "120", path);

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(0, overridden.ExitCode);
            Assert.Contains($"config: {configPath} (applied)", result.Stdout);
            Assert.Contains("effective: lineWidth=80", result.Stdout);
            Assert.Contains($"sources: lineWidth={configPath}", result.Stdout);
            Assert.Contains("command-line overrides: lineWidth=120", overridden.Stdout);
            Assert.Contains("sources: lineWidth=command line", overridden.Stdout);
            Assert.Contains("effective: lineWidth=120", overridden.Stdout);

            await File.WriteAllTextAsync(configPath, "{ \"version\": 1, \"files\": { \"exclude\": [\"Input.cs\"] } }");
            CliResult excluded = await RunCli(string.Empty, "--explain-config", path);

            Assert.Equal(0, excluded.ExitCode);
            Assert.Contains("files: excluded", excluded.Stdout);
            Assert.Contains("selected: False", excluded.Stdout);
            Assert.Equal(source, await File.ReadAllTextAsync(path));
            Assert.Empty(result.Stderr);
            Assert.Empty(overridden.Stderr);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task StdinDiffLeavesEmptyInputSilent()
    {
        CliResult result = await RunCli(string.Empty, "--stdin", "--diff");

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task StdinPreservesAssignmentLeftWithCompleteConfiguration()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-assignment-preference-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        string configPath = Path.Combine(root, ".csformat");
        try
        {
            await File.WriteAllTextAsync(
                configPath,
                "{ \"version\": 1, \"format\": { \"indentation\": { \"style\": \"space\", \"size\": 4, \"tabWidth\": 4, \"assignmentContinuation\": 1 }, \"lineWidth\": 80, \"spacing\": { \"spaceAfterComma\": true, \"spaceAroundOperators\": true }, \"wrapping\": { \"arguments\": \"wrapWhenNeeded\", \"parameters\": \"wrapWhenNeeded\", \"binaryExpressions\": \"wrapWhenNeeded\", \"newExpressions\": \"wrapWhenNeeded\", \"assignments\": \"wrapWhenNeeded\", \"assignmentBreakPreference\": \"preserveLeft\", \"widths\": { \"parameters\": 70, \"baseTypes\": 70, \"attributeArguments\": 70, \"typeConstraints\": 70, \"assignments\": 70 } } } }");
            const string source = "class C{void M(){this.agentId = AgentIdentity.Require(agentId, nameof(agentId)); historyLoaded = initialHistory != null || historyResolver == null;}}";

            CliResult result = await RunCli(
                source,
                "--stdin",
                "--stdin-filename",
                Path.Combine(root, "Assignment.cs"),
                "--config",
                configPath);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("this.agentId = AgentIdentity.Require(\n            agentId,\n            nameof(agentId)\n        );", result.Stdout);
            Assert.Contains("historyLoaded = initialHistory != null\n            || historyResolver == null;", result.Stdout);
            Assert.DoesNotContain("assignmentBreakPreference", result.Stderr, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(result.Stderr);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static Task<CliResult> RunCli(string input, params string[] arguments)
    {
        return RunCliInDirectory(input, Environment.CurrentDirectory, arguments);
    }

    private static async Task<CliResult> RunCliInDirectory(
        string input,
        string workingDirectory,
        params string[] arguments)
    {
        string cliPath = await BuiltCliPath.Value;
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory
        };
        startInfo.ArgumentList.Add(cliPath);
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start the CLI process.");
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();
        await process.WaitForExitAsync();

        return new CliResult(process.ExitCode, await stdoutTask, await stderrTask);
    }

    private static async Task<string> BuildCliAsync()
    {
        DirectoryInfo currentDirectory = new(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(currentDirectory.FullName, "CsFormat.slnx")))
        {
            currentDirectory = currentDirectory.Parent
                ?? throw new InvalidOperationException("Could not locate the repository root for CLI tests.");
        }

        string sourceDirectory = Directory.Exists(Path.Combine(currentDirectory.FullName, "CsFormat.Cli"))
            ? currentDirectory.FullName
            : Path.Combine(currentDirectory.FullName, "src");
        var testOutput = new DirectoryInfo(AppContext.BaseDirectory);
        string configuration = testOutput.Parent?.Name ?? "Debug";
        string targetFramework = testOutput.Name;
        string cliProject = Path.Combine(sourceDirectory, "CsFormat.Cli", "CsFormat.Cli.csproj");
        string cliPath = Path.Combine(
            sourceDirectory,
            "CsFormat.Cli",
            "bin",
            configuration,
            targetFramework,
            "csformat.dll");
        var buildInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = currentDirectory.FullName
        };
        buildInfo.ArgumentList.Add("build");
        buildInfo.ArgumentList.Add(cliProject);
        buildInfo.ArgumentList.Add("--configuration");
        buildInfo.ArgumentList.Add(configuration);
        buildInfo.ArgumentList.Add("--nologo");

        using Process build = Process.Start(buildInfo)
            ?? throw new InvalidOperationException("Could not start the CLI build process.");
        Task<string> outputTask = build.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = build.StandardError.ReadToEndAsync();
        await build.WaitForExitAsync();
        string output = await outputTask;
        string error = await errorTask;
        if (build.ExitCode != 0)
        {
            throw new InvalidOperationException($"The CLI test build failed.\n{output}\n{error}");
        }

        return cliPath;
    }

    private static string JoinLines(params string[] lines) => string.Join(Environment.NewLine, lines);

    private sealed record CliResult(int ExitCode, string Stdout, string Stderr);
}
