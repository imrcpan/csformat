using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using CsFormat.Core.Format;

namespace CsFormat.Core.Tests;

public sealed class FormatterInvariantTests
{
    private static readonly CSharpParseOptions ParseOptions = CSharpParseOptions.Default
        .WithLanguageVersion(LanguageVersion.Latest);

    [Theory]
    [InlineData("class C{void M(){var values=new[]{1,2,3};foreach(var value in values){Call(value);}}}")]
    [InlineData("/// <summary>Type docs.</summary>\nclass C{/// <summary>Member docs.</summary>\nvoid M(){var value=1;// trailing note\n/* block note */Call(value);}}")]
    [InlineData("#if false\nnot valid {{{\n#else\nclass C{string Value=\"ok\";}\n#endif\n")]
    [InlineData("namespace Example; public class Box(int value){public int Value=>value;public int[] Values=>[1,2,3];public bool Matches(int[] input)=>input is [1,..];public string Message=>$$\"\"\"Value: {{value}}\"\"\";}")]
    public void Format_PreservesTokenStreamAndIsIdempotent(string source)
    {
        SyntaxNode originalRoot = CSharpSyntaxTree.ParseText(source, ParseOptions).GetRoot();
        FormatResult first = CSharpFormatter.Format(source);
        SyntaxNode formattedRoot = CSharpSyntaxTree.ParseText(first.Text, ParseOptions).GetRoot();
        FormatResult second = CSharpFormatter.Format(first.Text);
        var originalTokens = originalRoot.DescendantTokens(descendIntoTrivia: false)
            .Select(token => (token.RawKind, token.Text));
        var formattedTokens = formattedRoot.DescendantTokens(descendIntoTrivia: false)
            .Select(token => (token.RawKind, token.Text));

        Assert.False(first.HasSyntaxErrors);
        Assert.DoesNotContain(
            formattedRoot.GetDiagnostics(),
            diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Equal(originalTokens, formattedTokens);
        Assert.False(second.HasSyntaxErrors);
        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Format_PreservesTokenStreamAndIdempotenceWithConfiguredWrappingAndLineEnding()
    {
        const string source = "class C{void M(){Call(alpha,beta);var values=new[]{1,2,3};}}";
        var options = new FormatOptions
        {
            NewLine = "\r\n",
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.OnePerLine,
                ArrayInitializer = ListWrapStyle.OnePerLine
            }
        };

        SyntaxNode originalRoot = CSharpSyntaxTree.ParseText(source, ParseOptions).GetRoot();
        FormatResult first = CSharpFormatter.Format(source, options);
        SyntaxNode formattedRoot = CSharpSyntaxTree.ParseText(first.Text, ParseOptions).GetRoot();
        FormatResult second = CSharpFormatter.Format(first.Text, options);

        Assert.False(first.HasSyntaxErrors);
        Assert.DoesNotContain(
            formattedRoot.GetDiagnostics(),
            diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Equal(
            originalRoot.DescendantTokens(descendIntoTrivia: false)
                .Select(token => (token.RawKind, token.Text)),
            formattedRoot.DescendantTokens(descendIntoTrivia: false)
                .Select(token => (token.RawKind, token.Text)));
        Assert.DoesNotContain("\n", first.Text.Replace("\r\n", string.Empty, StringComparison.Ordinal));
        Assert.False(second.HasSyntaxErrors);
        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Format_PreservesDocumentationCommentsAndInlineComments()
    {
        const string source = "/// <summary>Type docs.</summary>\nclass C{/// <summary>Member docs.</summary>\nvoid M(){var value=1;// trailing note\n/* block note */Call(value);}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("/// <summary>Type docs.</summary>", result.Text);
        Assert.Contains("/// <summary>Member docs.</summary>", result.Text);
        Assert.Contains("// trailing note", result.Text);
        Assert.Contains("/* block note */", result.Text);
    }

    [Fact]
    public void Format_PreservesPreprocessorDirectivesAndDisabledTextInInvariantSample()
    {
        const string source = "#if false\nnot valid {{{\n#else\nclass C{string Value=\"ok\";}\n#endif\n";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("#if false\nnot valid {{{\n#else\n", result.Text);
        Assert.Contains("#endif\n", result.Text);
    }

    [Fact]
    public void Format_PreservesRawInterpolatedStringAndModernSyntax()
    {
        const string source = "namespace Example; public class Box(int value){public int Value=>value;public int[] Values=>[1,2,3];public bool Matches(int[] input)=>input is [1,..];public string Message=>$$\"\"\"Value: {{value}}\"\"\";}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("$$\"\"\"Value: {{value}}\"\"\"", result.Text);
        Assert.Contains("namespace Example;", result.Text);
        Assert.Contains("=> [1, 2, 3]", result.Text);
        Assert.Contains("is [1, ..]", result.Text);
    }
}
