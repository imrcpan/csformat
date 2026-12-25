using System.Diagnostics;
using CsFormat.Core.Format;

namespace CsFormat.Core.Tests;

public sealed class CliStdinTests
{
    private static readonly Lazy<Task<string>> BuiltCliPath = new(BuildCliAsync);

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
    public async Task StdinDiffWritesOnlyChangedInput()
    {
        CliResult result = await RunCli("class C{}", "--stdin", "--diff");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("--- a/stdin", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    private static async Task<CliResult> RunCli(string input, params string[] arguments)
    {
        string cliPath = await BuiltCliPath.Value;
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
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
            "CsFormat.Cli.dll");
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

    private sealed record CliResult(int ExitCode, string Stdout, string Stderr);
}
