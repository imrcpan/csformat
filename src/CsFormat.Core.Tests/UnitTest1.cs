using CsFormat.Core.Format;

namespace CsFormat.Core.Tests;

public sealed class CSharpFormatterTests
{
    [Fact]
    public void Format_AddsConfiguredTokenSpacing()
    {
        const string source = "class C{void M(){int x=1+2;Call(x,2);if(x>0){x+=1;}}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.Contains("x = 1 + 2", result.Text);
        Assert.Contains("Call(x, 2)", result.Text);
        Assert.Contains("if (x > 0)", result.Text);
        Assert.Contains("x += 1", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_UsesConfiguredIndentationAndLineEnding()
    {
        const string source = "class C{\nvoid M(){\nint x=1;\n}\n}";
        var options = new FormatOptions { IndentSize = 2, NewLine = "\r\n" };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("\r\n  void M()", result.Text);
        Assert.Contains("\r\n    int x = 1;", result.Text);
        Assert.DoesNotContain("\n", result.Text.Replace("\r\n", string.Empty, StringComparison.Ordinal));
    }
}
