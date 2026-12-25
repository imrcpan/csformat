using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CsFormat.Core.Format;

public sealed record FormatOptions
{
    public int IndentSize { get; init; } = 4;

    public bool UseTabs { get; init; }

    public string NewLine { get; init; } = "\n";
}

public sealed record FormatResult(string Text, bool HasChanges);

public static class CSharpFormatter
{
    public static FormatResult Format(string source, FormatOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        FormatOptions formatOptions = options ?? new FormatOptions();
        CheckOptions(formatOptions);

        string indentation = formatOptions.UseTabs
            ? "\t"
            : new string(' ', formatOptions.IndentSize);
        var parseOptions = CSharpParseOptions.Default
            .WithLanguageVersion(LanguageVersion.Latest);
        var tree = CSharpSyntaxTree.ParseText(source, parseOptions);
        var root = tree.GetRoot();
        var output = new StringBuilder(source.Length);
        int depth = 0;
        bool lineStart = true;

        foreach (var token in root.DescendantTokens(descendIntoTrivia: false))
        {
            if (token.IsKind(SyntaxKind.CloseBraceToken))
            {
                depth = Math.Max(0, depth - 1);
            }

            bool isEndOfFile = token.IsKind(SyntaxKind.EndOfFileToken);
            AppendTrivia(output, token.LeadingTrivia, formatOptions.NewLine, indentation, depth, isEndOfFile, ref lineStart);

            if (!isEndOfFile)
            {
                if (lineStart)
                {
                    AppendIndent(output, indentation, depth);
                }

                output.Append(token.Text);
                lineStart = false;
            }

            if (token.IsKind(SyntaxKind.OpenBraceToken))
            {
                depth++;
            }

            AppendTrivia(output, token.TrailingTrivia, formatOptions.NewLine, indentation, depth, isEndOfFile, ref lineStart);
        }

        string formatted = output.ToString();
        return new FormatResult(formatted, formatted != source);
    }

    private static void AppendTrivia(
        StringBuilder output,
        SyntaxTriviaList triviaList,
        string newLine,
        string indentation,
        int depth,
        bool isEndOfFile,
        ref bool lineStart)
    {
        foreach (var trivia in triviaList)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                output.Append(newLine);
                lineStart = true;
                continue;
            }

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                if (!lineStart)
                {
                    output.Append(trivia.ToFullString());
                }

                continue;
            }

            if (lineStart && !isEndOfFile)
            {
                AppendIndent(output, indentation, depth);
                lineStart = false;
            }

            output.Append(trivia.ToFullString());
        }
    }

    private static void AppendIndent(StringBuilder output, string indentation, int depth)
    {
        for (int level = 0; level < depth; level++)
        {
            output.Append(indentation);
        }
    }

    private static void CheckOptions(FormatOptions options)
    {
        if (options.IndentSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Indent size must be positive.");
        }

        if (options.NewLine != "\n" && options.NewLine != "\r\n")
        {
            throw new ArgumentException("NewLine must be LF or CRLF.", nameof(options));
        }
    }
}
