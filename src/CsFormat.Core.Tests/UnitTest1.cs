using System.Collections.Immutable;
using CsFormat.Core.Config.Parse;
using CsFormat.Core.Format;

namespace CsFormat.Core.Tests;

public sealed class CSharpFormatterTests
{
    [Fact]
    public void Format_WrapsIsExpressionsOnePerLine()
    {
        const string source = "class C{bool M(object value){return value is VeryLongTypeName;}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { IsExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("is\n", result.Text);
        Assert.Contains("VeryLongTypeName", result.Text);
    }

    [Fact]
    public void Format_WrapsIsExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{bool M(object value){return value is VeryLongTypeName;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 32,
            Wrapping = new WrappingOptions { IsExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("is\n", narrow.Text);
        Assert.Contains("value is VeryLongTypeName", wide.Text);
    }

    [Fact]
    public void Format_WrapsAsExpressionsOnePerLine()
    {
        const string source = "class C{VeryLongTypeName M(object value){return value as VeryLongTypeName;}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { AsExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("as\n", result.Text);
        Assert.Contains("VeryLongTypeName", result.Text);
    }

    [Fact]
    public void Format_WrapsAsExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{VeryLongTypeName M(object value){return value as VeryLongTypeName;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 32,
            Wrapping = new WrappingOptions { AsExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("as\n", narrow.Text);
        Assert.Contains("value as VeryLongTypeName", wide.Text);
    }

    [Fact]
    public void Format_WrapsWithExpressionsOnePerLine()
    {
        const string source = "class C{Record M(Record value){return value with { VeryLongPropertyName = 1 };}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { WithExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("with\n", result.Text);
        Assert.Contains("VeryLongPropertyName = 1", result.Text);
    }

    [Fact]
    public void Format_WrapsWithExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{Record M(Record value){return value with { VeryLongPropertyName = 1 };}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 36,
            Wrapping = new WrappingOptions { WithExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("with\n", narrow.Text);
        Assert.Contains("with", wide.Text);
        Assert.Contains("VeryLongPropertyName = 1", wide.Text);
    }

    [Fact]
    public void Format_WrapsCheckedExpressionsOnePerLine()
    {
        const string source = "class C{int M(int value){return checked(VeryLongValueExpression);}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { CheckedExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("checked\n            (VeryLongValueExpression)", result.Text);
    }

    [Fact]
    public void Format_WrapsCheckedExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{int M(int value){return unchecked(VeryLongValueExpression);}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 30,
            Wrapping = new WrappingOptions { CheckedExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("unchecked\n", narrow.Text);
        Assert.Contains("unchecked(VeryLongValueExpression)", wide.Text);
    }

    [Fact]
    public void Format_WrapsDefaultExpressionsOnePerLine()
    {
        const string source = "class C{VeryLongTypeName M(){return default(VeryLongTypeName);}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { DefaultExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("default\n            (VeryLongTypeName)", result.Text);
    }

    [Fact]
    public void Format_WrapsDefaultExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{VeryLongTypeName M(){return default(VeryLongTypeName);}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 28,
            Wrapping = new WrappingOptions { DefaultExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("default\n", narrow.Text);
        Assert.Contains("default(VeryLongTypeName)", wide.Text);
    }

    [Fact]
    public void Format_WrapsStackAllocExpressionsOnePerLine()
    {
        const string source = "class C{Span<int> M(){return stackalloc int[VeryLongArrayLength];}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { StackAllocExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("stackalloc\n            int[VeryLongArrayLength]", result.Text);
    }

    [Fact]
    public void Format_WrapsStackAllocExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{Span<int> M(){return stackalloc int[VeryLongArrayLength];}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 38,
            Wrapping = new WrappingOptions { StackAllocExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("stackalloc\n", narrow.Text);
        Assert.Contains("stackalloc int[VeryLongArrayLength]", wide.Text);
    }

    [Fact]
    public void Format_WrapsNewExpressionsOnePerLine()
    {
        const string source = "class C{object M(){return new VeryLongObjectTypeName();}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { NewExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("new\n            VeryLongObjectTypeName()", result.Text);
    }

    [Fact]
    public void Format_WrapsNewExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{object M(){return new VeryLongObjectTypeName();}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 36,
            Wrapping = new WrappingOptions { NewExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("new\n", narrow.Text);
        Assert.Contains("new VeryLongObjectTypeName()", wide.Text);
    }

    [Fact]
    public void Format_WrapsThrowExpressionsOnePerLine()
    {
        const string source = "class C{object M(bool condition,object value){return condition?value:throw new VeryLongExceptionTypeName();}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { ThrowExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("throw\n            new VeryLongExceptionTypeName()", result.Text);
    }

    [Fact]
    public void Format_WrapsThrowExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{object M(bool condition,object value){return condition?value:throw new VeryLongExceptionTypeName();}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { ThrowExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("throw\n", narrow.Text);
        Assert.Contains("throw new VeryLongExceptionTypeName()", wide.Text);
    }

    [Fact]
    public void Format_WrapsPrefixKeywordExpressionsOnePerLine()
    {
        const string source = "class C{string M(){return nameof(VeryLongPropertyName);}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { PrefixKeywordExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("nameof\n            (VeryLongPropertyName)", result.Text);
    }

    [Fact]
    public void Format_WrapsPrefixKeywordExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{string M(){return nameof(VeryLongPropertyName);}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 20,
            Wrapping = new WrappingOptions { PrefixKeywordExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("nameof\n", narrow.Text);
        Assert.Contains("nameof(VeryLongPropertyName)", wide.Text);
    }

    [Fact]
    public void Format_WrapsPrefixUnaryExpressionsOnePerLine()
    {
        const string source = "class C{bool M(bool first,bool second){return !first&&second;}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { PrefixUnaryExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("!\n            first", result.Text);
    }

    [Fact]
    public void Format_WrapsPrefixUnaryExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{bool M(bool first,bool second){return !VeryLongBooleanProperty&&second;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { PrefixUnaryExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("!\n", narrow.Text);
        Assert.Contains("!VeryLongBooleanProperty", wide.Text);
    }

    [Fact]
    public void Format_WrapsAwaitExpressionsOnePerLine()
    {
        const string source = "class C{async Task<int> M(){return await VeryLongServiceName.GetValueAsync();}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { AwaitExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("await\n            VeryLongServiceName", result.Text);
    }

    [Fact]
    public void Format_WrapsAwaitExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{async Task<int> M(){return await VeryLongServiceName.GetValueAsync();}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { AwaitExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("await\n", narrow.Text);
        Assert.Contains("await VeryLongServiceName.GetValueAsync()", wide.Text);
    }

    [Fact]
    public void Format_WrapsCastExpressionsOnePerLine()
    {
        const string source = "class C{object M(object value){return (SomeVeryLongTypeName)value;}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { CastExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("(SomeVeryLongTypeName)\n            value", result.Text);
    }

    [Fact]
    public void Format_WrapsCastExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{object M(object value){return (SomeVeryLongTypeName)value;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 20,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            SpaceAfterCast = true,
            Wrapping = new WrappingOptions { CastExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("SomeVeryLongTypeName)\n", narrow.Text);
        Assert.Contains("(SomeVeryLongTypeName) value", wide.Text);
    }

    [Fact]
    public void Format_WrapsExpressionBodiesOnePerLine()
    {
        const string source = "class C{int M(int first,int second)=>first+second+first;}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { ExpressionBodies = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("=>\n        first + second + first", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, new FormatOptions
        {
            Wrapping = new WrappingOptions { ExpressionBodies = ListWrapStyle.OnePerLine }
        }).Text);
    }

    [Fact]
    public void Format_WrapsExpressionBodiesWhenTheirWidthIsExceeded()
    {
        const string source = "class C{int M(int first,int second,int third)=>first+second+third+first+second;}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 38,
            Wrapping = new WrappingOptions { ExpressionBodies = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("=>\n", narrow.Text);
        Assert.Contains("=> first + second + third + first + second", wide.Text);
    }

    [Fact]
    public void Format_PreservesPreWrappedExpressionBodyIndentationWhenNeeded()
    {
        const string source = "class C{public int Value =>\n        VeryLongValue;}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions { ExpressionBodies = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Value =>\n        VeryLongValue;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesPreWrappedExpressionBodyIndentationWhenOnePerLine()
    {
        const string source = "class C{public int Value =>\n        VeryLongValue;}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions { ExpressionBodies = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Value =>\n        VeryLongValue;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesPreWrappedExpressionBodyIndentationWhenPreserved()
    {
        const string source = "class C{public int Value =>\n        VeryLongValue;}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions { ExpressionBodies = ListWrapStyle.Preserve }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Value =>\n        VeryLongValue;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrappedExpressionBodyReachesFixedPointWithExpectedIndentation()
    {
        const string source = "class C{public IReadOnlyList<ChatToolDefinition> ToolDefinitions => toolCatalog.Definitions;}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions { ExpressionBodies = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("ToolDefinitions =>\n        toolCatalog.Definitions;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesExpressionBodyBinaryContinuationIndentation()
    {
        const string source = "class C{public int Value => first + second + third + fourth + fifth + sixth;}";
        FormatOptions options = new()
        {
            LineWidth = 38,
            Wrapping = new WrappingOptions
            {
                ExpressionBodies = ListWrapStyle.Preserve,
                BinaryExpressions = ListWrapStyle.WrapWhenNeeded
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("\n        + second", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesExpressionBodyArgumentContinuationIndentation()
    {
        const string source = "class C{public int Value => Make(first,second,third,fourth,fifth,sixth);}";
        FormatOptions options = new()
        {
            LineWidth = 38,
            Wrapping = new WrappingOptions
            {
                ExpressionBodies = ListWrapStyle.WrapWhenNeeded,
                Arguments = ListWrapStyle.WrapWhenNeeded
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Value =>\n        Make(", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesExpressionBodyIndentationBeforeLongArgumentToken()
    {
        const string source = "class C{public int Value => Make(ThisIsAnIndivisibleIdentifierThatExceedsTheConfiguredLineWidth);}";
        FormatOptions options = new()
        {
            LineWidth = 20,
            Wrapping = new WrappingOptions
            {
                ExpressionBodies = ListWrapStyle.WrapWhenNeeded,
                Arguments = ListWrapStyle.WrapWhenNeeded
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Value =>\n        Make(", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_NestedCollectionArgumentsAndObjectCreationReachFixedPoint()
    {
        const string source = "class Repro{void Run(){DemoStreamEvent completed = new(DemoStreamEventKind.ProgressUpdate, \"\");var sample = new SampleHarness([completed],[new DemoStreamEvent(DemoStreamEventKind.ProgressUpdate, \"sample-\"),completed]);}}class SampleHarness(params DemoStreamEvent[][] batches){}record DemoStreamEvent(DemoStreamEventKind Kind,string Text);enum DemoStreamEventKind{ProgressUpdate}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                CollectionExpressions = ListWrapStyle.OnePerLine,
                NewExpressions = ListWrapStyle.WrapWhenNeeded
            }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        FormatResult second = CSharpFormatter.Format(first.Text, options);
        FormatResult third = CSharpFormatter.Format(second.Text, options);

        Assert.Equal(first.Text, second.Text);
        Assert.Equal(second.Text, third.Text);
        Assert.DoesNotContain("new\n                DemoStreamEvent", first.Text);
    }

    [Fact]
    public void Format_NewExpressionOnePerLineReachesFixedPoint()
    {
        const string source = "class C{Item M(){return new Item(first,second,third);}}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions
            {
                NewExpressions = ListWrapStyle.OnePerLine,
                Arguments = ListWrapStyle.OnePerLine
            }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        FormatResult second = CSharpFormatter.Format(first.Text, options);

        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Format_NewExpressionWithInitializerOnePerLineReachesFixedPoint()
    {
        const string source = "class C{Item M(){return new Item(first,second){A=1,B=2};}}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions
            {
                NewExpressions = ListWrapStyle.OnePerLine,
                Arguments = ListWrapStyle.OnePerLine,
                ObjectInitializer = ListWrapStyle.OnePerLine
            }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        FormatResult second = CSharpFormatter.Format(first.Text, options);

        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Format_NestedNewExpressionInsideWrappedArgumentsReachesFixedPoint()
    {
        const string source = "class C{void M(){Wrap(new Item{A=Call(first,second),B=[third,fourth]},Outer(fifth,sixth));}}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.OnePerLine,
                CollectionExpressions = ListWrapStyle.OnePerLine,
                ObjectInitializer = ListWrapStyle.OnePerLine,
                NewExpressions = ListWrapStyle.OnePerLine
            }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        FormatResult second = CSharpFormatter.Format(first.Text, options);

        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Format_RepeatedNewExpressionsInArgumentListReachFixedPoint()
    {
        const string source = "class C{void M(int a,int b){Foo(new FirstType(a),new OtherType(a,b));}}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions { NewExpressions = ListWrapStyle.OnePerLine }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        Assert.Equal(first.Text, CSharpFormatter.Format(first.Text, options).Text);
    }

    [Fact]
    public void Format_ObjectInitializerBeforeNewArgumentReachesFixedPoint()
    {
        const string source = "class C{void M(int a,int b){Foo(new Item{A=a},new OtherType(a,b));}}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions { NewExpressions = ListWrapStyle.OnePerLine }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        Assert.Equal(first.Text, CSharpFormatter.Format(first.Text, options).Text);
    }

    [Fact]
    public void Format_CollectionAfterObjectInitializerReachesFixedPoint()
    {
        const string source = "class C{void M(int a,int b){Foo(new Item{A=a},[a,b]);}}";
        FormatOptions options = new()
        {
            Wrapping = new WrappingOptions { CollectionExpressions = ListWrapStyle.OnePerLine }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        Assert.Equal(first.Text, CSharpFormatter.Format(first.Text, options).Text);
    }

    [Fact]
    public void Format_ConditionalCollectionExpressionInTupleReachesFixedPoint()
    {
        const string source = "using System.Collections.Generic;using System.Linq;public sealed record Goal(int Id);public sealed record TaskRow(int Id);public sealed class Repro{public static (IReadOnlyList<Goal> Goals,TaskRow[] Tasks) Run(Goal? goal,TaskRow[] tasks){return (goal == null ? [] : [goal],tasks.OrderBy(task => task.Id).ToArray());}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Braces = new BraceOptions { Types = BracePlacement.SameLine },
            Wrapping = new WrappingOptions
            {
                ConditionalExpressions = ListWrapStyle.WrapWhenNeeded,
                CollectionExpressions = ListWrapStyle.OnePerLine
            }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        FormatResult second = CSharpFormatter.Format(first.Text, options);
        FormatResult third = CSharpFormatter.Format(second.Text, options);

        Assert.False(first.HasSyntaxErrors);
        Assert.Contains(
            "return (goal == null\n"
                + "            ? []\n"
                + "            : [\n"
                + "            goal\n"
                + "        ],",
            first.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(first.Text).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray());
        Assert.Equal(first.Text, second.Text);
        Assert.Equal(second.Text, third.Text);
    }

    [Fact]
    public void Format_ConditionalBranchListsUseRenderedWidthOnFirstPass()
    {
        const string source = "class C{void M(bool condition){var value=condition?\n[first,second,third]:\n(fourth,fifth,sixth);}}";
        FormatOptions options = new()
        {
            LineWidth = 20,
            Wrapping = new WrappingOptions
            {
                ConditionalExpressions = ListWrapStyle.Preserve,
                CollectionExpressions = ListWrapStyle.WrapWhenNeeded,
                TupleExpressions = ListWrapStyle.WrapWhenNeeded
            }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        FormatResult second = CSharpFormatter.Format(first.Text, options);

        Assert.Contains("[\n", first.Text);
        Assert.Contains("(\n", first.Text);
        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Format_ConditionalBranchesSeeForcedBinaryBreaksOnFirstPass()
    {
        const string source = "class C{void M(bool condition){var value=condition?alpha+beta+gamma:delta+epsilon+zeta;}}";
        FormatOptions options = new()
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Braces = new BraceOptions
            {
                Types = BracePlacement.SameLine,
                Initializers = BracePlacement.SameLine
            },
            Wrapping = new WrappingOptions
            {
                ConditionalExpressions = ListWrapStyle.WrapWhenNeeded,
                BinaryExpressions = ListWrapStyle.OnePerLine
            }
        };

        FormatResult first = CSharpFormatter.Format(source, options);
        FormatResult second = CSharpFormatter.Format(first.Text, options);

        Assert.Contains("condition\n            ? alpha", first.Text);
        Assert.Contains("+ gamma\n            : delta", first.Text);
        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Format_ConditionalArgumentBranchesUseRenderedWidthOnFirstPass()
    {
        const string source = "class C{void M(bool condition){var value=condition?\nCall(first,second,third):\nCall(fourth,fifth,sixth);}}";
        foreach (ListWrapStyle conditionalStyle in new[]
        {
            ListWrapStyle.Preserve,
            ListWrapStyle.OnePerLine,
            ListWrapStyle.WrapWhenNeeded
        })
        {
            FormatOptions options = new()
            {
                LineWidth = 30,
                Wrapping = new WrappingOptions
                {
                    ConditionalExpressions = conditionalStyle,
                    Arguments = ListWrapStyle.WrapWhenNeeded
                }
            };

            FormatResult first = CSharpFormatter.Format(source, options);
            FormatResult second = CSharpFormatter.Format(first.Text, options);

            Assert.False(first.HasSyntaxErrors);
            Assert.Contains("Call(\n", first.Text);
            Assert.Equal(first.Text, second.Text);
        }
    }

    [Fact]
    public void Format_WrapsLambdaBodiesOnePerLine()
    {
        const string source = "class C{Func<int,int> M(){return value=>value+value+value;}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { LambdaBodies = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("value =>\n            value + value + value", result.Text);
    }

    [Fact]
    public void Format_WrapsLambdaBodiesWhenTheirWidthIsExceeded()
    {
        const string source = "class C{Func<int,int> M(){return value=>value+first+second+third;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { LambdaBodies = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("value =>\n", narrow.Text);
        Assert.Contains("value => value + first + second + third", wide.Text);
    }

    [Fact]
    public void Format_IndentsCallArgumentLambdaBodiesBeyondTheirArrowLines()
    {
        const string source = "class C{void M(){Assert.Throws<ArgumentException>(()=>\nnew ApprovalRequest(Guid.Empty,call));}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { LambdaBodies = ListWrapStyle.Preserve }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("Assert.Throws<ArgumentException>(() =>\n            new ApprovalRequest(Guid.Empty, call));", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsNestedLambdaBodiesBeyondTheirArrowLines()
    {
        const string source = "private static readonly CheckSpec[] ExpectedChecks = [\n    .. Tables\n        .SelectMany(table => table.CheckDefinitions.Select(definition =>\n            new CheckSpec(table.Name, definition, true)))\n];";
        var options = new FormatOptions
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions { LambdaBodies = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("definition =>\n            new CheckSpec(table.Name, definition, true)", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsParenthesizedExpressionsOnePerLine()
    {
        const string source = "class C{int M(int first,int second){return (first+second+first);}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { ParenthesizedExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("return (\n            first + second + first\n        );", result.Text);
    }

    [Fact]
    public void Format_WrapsParenthesizedExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{int M(int first,int second,int third){return (first+second+third+first+second);}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { ParenthesizedExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("return (\n", narrow.Text);
        Assert.Contains("return (first + second + third + first + second)", wide.Text);
    }

    [Fact]
    public void Format_WrapsRangeExpressionsOnePerLine()
    {
        const string source = "class C{int[] M(int[] value){return value[LongStartIndex..LongEndIndex];}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { RangeExpressions = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("LongStartIndex\n            ..LongEndIndex", result.Text);
    }

    [Fact]
    public void Format_WrapsRangeExpressionsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{int[] M(int[] value){return value[LongStartIndex..LongEndIndex];}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { RangeExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("LongStartIndex\n", narrow.Text);
        Assert.Contains("LongStartIndex..LongEndIndex", wide.Text);
    }

    [Fact]
    public void Format_WrapsPositionalPatternSubpatternsOnePerLine()
    {
        const string source = "class C{bool M(object value){return value is Point(1, 2, 3);}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { PositionalPatterns = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("Point(\n            1,\n            2,\n            3\n        )", result.Text);
    }

    [Fact]
    public void Format_WrapsPositionalPatternSubpatternsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{bool M(object value){return value is Point(FirstPattern, SecondPattern, ThirdPattern, FourthPattern);}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { PositionalPatterns = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 140 });

        Assert.Contains("Point(\n", narrow.Text);
        Assert.Contains("Point(FirstPattern, SecondPattern, ThirdPattern, FourthPattern)", wide.Text);
    }

    [Fact]
    public void Format_WrapsListPatternSubpatternsOnePerLine()
    {
        const string source = "class C{bool M(int[] value){return value is [1, 2, ..];}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { ListPatterns = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("value is [\n            1,\n            2,\n            ..\n        ]", result.Text);
    }

    [Fact]
    public void Format_WrapsListPatternSubpatternsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{bool M(int[] value){return value is [1, 2, 3, 4, 5, 6];}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 42,
            Wrapping = new WrappingOptions { ListPatterns = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("value is [\n", narrow.Text);
        Assert.Contains("value is [1, 2, 3, 4, 5, 6]", wide.Text);
    }

    [Fact]
    public void Format_WrapsPropertyPatternSubpatternsOnePerLine()
    {
        const string source = "class C{bool M(Item value){return value is { First: 1, Second: 2, Third: 3 };}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { PropertyPatterns = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("value is {\n            First: 1,\n            Second: 2,\n            Third: 3\n        }", result.Text);
    }

    [Fact]
    public void Format_WrapsPropertyPatternSubpatternsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{bool M(Item value){return value is { FirstProperty: 1, SecondProperty: 2, ThirdProperty: 3 };}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 45,
            Wrapping = new WrappingOptions { PropertyPatterns = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("value is {\n", narrow.Text);
        Assert.Contains("value is { FirstProperty: 1, SecondProperty: 2, ThirdProperty: 3 }", wide.Text);
    }

    [Fact]
    public void Format_WrapsConditionalAccessCallsOnePerLine()
    {
        const string source = "class C{void M(){service?.Start()?.Then()?.Finish();}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { ConditionalAccessCalls = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("\n            ?.Start()", result.Text);
        Assert.Contains("\n            ?.Then()", result.Text);
        Assert.Contains("\n            ?.Finish()", result.Text);
    }

    [Fact]
    public void Format_WrapsConditionalAccessCallsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{void M(){service?.Start()?.Then()?.Finish();}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 38,
            Wrapping = new WrappingOptions { ConditionalAccessCalls = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 100 });

        Assert.Contains("\n            ?.Start()", narrow.Text);
        Assert.Contains("service?.Start()?.Then()?.Finish()", wide.Text);
    }

    [Fact]
    public void Format_WrapsQueryClausesOnePerLine()
    {
        const string source = "class C{void M(int[] values){var query=from n in values where n>0 select n;}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            NewLineBetweenQueryClauses = null,
            Wrapping = new WrappingOptions { QueryClauses = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("\n            from n in values", result.Text);
        Assert.Contains("\n            where n > 0", result.Text);
        Assert.Contains("\n            select n", result.Text);
    }

    [Fact]
    public void Format_WrapsQueryClausesWhenTheirWidthIsExceeded()
    {
        const string source = "class C{void M(int[] values){var query=from n in values where n>0 select n;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 38,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            NewLineBetweenQueryClauses = null,
            Wrapping = new WrappingOptions { QueryClauses = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 100 });

        Assert.Contains("\n            where n > 0", narrow.Text);
        Assert.Contains("from n in values where n > 0 select n", wide.Text);
    }

    [Fact]
    public void Format_WrapsFunctionPointerParametersOnePerLine()
    {
        const string source = "unsafe class C{delegate*<int,string,void> field;}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { FunctionPointerParameters = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("delegate*<\n", result.Text);
        Assert.Contains("int,\n", result.Text);
        Assert.Contains("string,\n", result.Text);
        Assert.Contains("void\n", result.Text);
    }

    [Fact]
    public void Format_WrapsFunctionPointerParametersWhenTheirWidthIsExceeded()
    {
        const string source = "unsafe class C{delegate*<VeryLongParameterType,AnotherLongParameterType,void> field;}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 40,
            Wrapping = new WrappingOptions { FunctionPointerParameters = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("delegate*<\n", narrow.Text);
        Assert.Contains("delegate*<VeryLongParameterType, AnotherLongParameterType, void>", wide.Text);
    }

    [Fact]
    public void Format_WrapsPatternCombinatorsOnePerLine()
    {
        const string source = "class C{bool M(int value){return value is 1 or 2 or 3;}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { Patterns = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("value is 1\n", result.Text);
        Assert.Contains("or 2\n", result.Text);
        Assert.Contains("or 3", result.Text);
    }

    [Fact]
    public void Format_WrapsPatternCombinatorsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{bool M(int value){return value is 1 or 2 or 3 or 4 or 5;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 45,
            Wrapping = new WrappingOptions { Patterns = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 100 });

        Assert.Contains("value is 1\n", narrow.Text);
        Assert.Contains("value is 1 or 2 or 3 or 4 or 5", wide.Text);
    }

    [Fact]
    public void Format_WrapsTypeConstraintsOnePerLine()
    {
        const string source = "class C<T> where T : IDisposable, new() {}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { TypeConstraints = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("where T :\n    IDisposable,\n    new()", result.Text);
    }

    [Fact]
    public void Format_WrapsTypeConstraintsWhenTheirWidthIsExceeded()
    {
        const string source = "class C<T> where T : IDisposable, IComparable<T>, new() {}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 28,
            Wrapping = new WrappingOptions { TypeConstraints = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 100 });

        Assert.Contains("where T :\n", narrow.Text);
        Assert.Contains("where T : IDisposable, IComparable<T>, new()", wide.Text);
    }

    [Fact]
    public void Format_WrapsAnonymousObjectMembersOnePerLine()
    {
        const string source = "class C{object M(){return new{First=1,Second=2,Third=3};}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { AnonymousObjectInitializer = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("First=1,\n", result.Text);
        Assert.Contains("Second=2,\n", result.Text);
        Assert.Contains("Third=3", result.Text);
    }

    [Fact]
    public void Format_WrapsAnonymousObjectMembersWhenTheirWidthIsExceeded()
    {
        const string source = "class C{object M(){return new{First=1,Second=2,Third=3};}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 20,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Braces = new BraceOptions { Initializers = BracePlacement.SameLine },
            Wrapping = new WrappingOptions { AnonymousObjectInitializer = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("new {\n", narrow.Text);
        Assert.Contains("new {First=1, Second=2, Third=3}", wide.Text);
    }

    [Fact]
    public void Format_WrapsEnumMembersOnePerLine()
    {
        const string source = "enum E{First,Second,Third}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { EnumMembers = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("First,\n    Second,\n    Third\n}", result.Text);
    }

    [Fact]
    public void Format_WrapsEnumMembersWhenTheirWidthIsExceeded()
    {
        const string source = "enum E{First,Second,Third}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 18,
            Braces = new BraceOptions { Types = BracePlacement.SameLine },
            Wrapping = new WrappingOptions { EnumMembers = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("{\n", narrow.Text);
        Assert.Contains("enum E {First, Second, Third}", wide.Text);
    }

    [Fact]
    public void Format_WrapsAttributeListsOnePerLine()
    {
        const string source = "[First,Second] class C{}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { AttributeLists = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("[\n    First,\n    Second\n]", result.Text);
    }

    [Fact]
    public void Format_LeavesSingletonAttributeListsCompactInOnePerLineMode()
    {
        const string source = "using System;\nnamespace Survey;\n[Fact] class One { }\n[Trait(\"Category\", \"Fast\"),Trait(\"Layer\", \"Core\")] class Two { }\n";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { AttributeLists = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("[Fact]", result.Text);
        Assert.Contains("[\n    Trait(\"Category\", \"Fast\"),\n    Trait(\"Layer\", \"Core\")\n]", result.Text);
        Assert.StartsWith("using System;\nnamespace Survey;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsAttributeListsWhenTheirWidthIsExceeded()
    {
        const string source = "[First,Second,Third] class C{}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 12,
            Wrapping = new WrappingOptions { AttributeLists = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("[\n", narrow.Text);
        Assert.Contains("[First, Second, Third]", wide.Text);
    }

    [Fact]
    public void Format_WrapsArrayInitializerElementsOnePerLine()
    {
        const string source = "class C{int[] M(){return new int[] {1,2,3};}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Braces = new BraceOptions { Initializers = BracePlacement.SameLine },
            Wrapping = new WrappingOptions { ArrayInitializer = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("new int[] {\n", result.Text);
        Assert.Contains("1,\n", result.Text);
        Assert.Contains("2,\n", result.Text);
        Assert.Contains("3\n", result.Text);
    }

    [Fact]
    public void Format_WrapsArrayInitializersWhenTheirWidthIsExceeded()
    {
        const string source = "class C{int[] M(){return new int[] {1,2,3};}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 18,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Braces = new BraceOptions { Initializers = BracePlacement.SameLine },
            Wrapping = new WrappingOptions { ArrayInitializer = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("new int[] {\n", narrow.Text);
        Assert.Contains("new int[] {1, 2, 3}", wide.Text);
    }

    [Fact]
    public void Format_WrapsElementArgumentsOnePerLine()
    {
        const string source = "class C{void M(int[,] values){var item=values[0,1];}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { ElementArguments = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("values[\n", result.Text);
        Assert.Contains("0,\n", result.Text);
        Assert.Contains("1\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, new FormatOptions
        {
            Wrapping = new WrappingOptions { ElementArguments = ListWrapStyle.OnePerLine }
        }).Text);
    }

    [Fact]
    public void Format_WrapsElementArgumentsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{void M(int[,] values){var item=values[0,1];}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 4,
            Wrapping = new WrappingOptions { ElementArguments = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("values[\n", narrow.Text);
        Assert.Contains("values[0, 1]", wide.Text);
    }

    [Fact]
    public void Format_WrapsBaseTypesOnePerLine()
    {
        const string source = "class C:BaseOne,IFirst,ISecond{}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { BaseTypes = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("class C:\n    BaseOne,\n    IFirst,\n    ISecond", result.Text);
    }

    [Fact]
    public void Format_WrapsBaseTypesWhenTheirWidthIsExceeded()
    {
        const string source = "class C:BaseOne,IFirst,ISecond{}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 20,
            Wrapping = new WrappingOptions { BaseTypes = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("class C:\n", narrow.Text);
        Assert.Contains("class C:BaseOne, IFirst, ISecond", wide.Text);
    }

    [Fact]
    public void Format_WrapsAttributeArgumentsOnePerLine()
    {
        const string source = "[Info(first,second)] class C{}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            Wrapping = new WrappingOptions { AttributeArguments = ListWrapStyle.OnePerLine }
        });

        Assert.Contains("Info(\n    first,\n    second\n)", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, new FormatOptions
        {
            Wrapping = new WrappingOptions { AttributeArguments = ListWrapStyle.OnePerLine }
        }).Text);
    }

    [Fact]
    public void Format_WrapsAttributeArgumentsWhenTheirWidthIsExceeded()
    {
        const string source = "[Info(alpha,beta,gamma)] class C{}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 16,
            Wrapping = new WrappingOptions { AttributeArguments = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("Info(\n", narrow.Text);
        Assert.Contains("Info(alpha, beta, gamma)", wide.Text);
    }

    [Fact]
    public void Format_WrapsTupleExpressionsAndTupleTypesIndependently()
    {
        const string source = "class C{(int First,string Second) value;void M(){var pair=(first,second);}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                TupleTypes = ListWrapStyle.OnePerLine,
                TupleExpressions = ListWrapStyle.OnePerLine
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("int First,\n", result.Text);
        Assert.Contains("string Second", result.Text);
        Assert.Contains("pair = (\n", result.Text);
        Assert.Contains("first,\n", result.Text);
        Assert.Contains("second\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsTupleListsWhenTheirWidthIsExceeded()
    {
        const string source = "class C{(int First,string Second) value;void M(){var pair=(first,second);}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 15,
            Wrapping = new WrappingOptions
            {
                TupleTypes = ListWrapStyle.WrapWhenNeeded,
                TupleExpressions = ListWrapStyle.WrapWhenNeeded
            }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 80 });

        Assert.Contains("int First,\n", narrow.Text);
        Assert.Contains("pair = (\n", narrow.Text);
        Assert.Contains("(int First, string Second)", wide.Text);
        Assert.Contains("(first, second)", wide.Text);
    }

    [Fact]
    public void Format_AddsConfiguredTokenSpacing()
    {
        const string source = "class C{void M(){int x=1+2;Call(x,2);if(x>0){x+=1;}}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.Contains("x = 1 + 2", result.Text);
        Assert.Contains("Call(x, 2)", result.Text);
        Assert.Contains("if (x > 0)", result.Text);
        Assert.Contains("x += 1", result.Text);
        Assert.Contains("x += 1; }", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);

        var braceOptions = new FormatOptions
        {
            Braces = new BraceOptions
            {
                Types = BracePlacement.NextLine,
                Methods = BracePlacement.NextLine
            }
        };
        FormatResult braced = CSharpFormatter.Format("class C{void M(){}}", braceOptions);

        Assert.Contains("class C\n{", braced.Text);
        Assert.Contains("void M()\n    {", braced.Text);
    }

    [Fact]
    public void Format_UsesConfiguredCommaAndControlKeywordSpacing()
    {
        const string source = "class C{void M(){if(ready){Call(first,second);}}}";
        var options = new FormatOptions
        {
            SpaceAfterComma = false,
            SpaceAfterControlKeyword = false
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("if(ready)", result.Text);
        Assert.Contains("Call(first,second)", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData(true, null, null)]
    [InlineData(false, null, null)]
    [InlineData(null, true, null)]
    [InlineData(null, false, null)]
    [InlineData(null, null, true)]
    [InlineData(null, null, false)]
    [InlineData(true, true, true)]
    public void Format_HonorsBranchKeywordNewLineSettings(bool? beforeElse, bool? beforeCatch, bool? beforeFinally)
    {
        const string source = "class C{void M(){if(true){}else{}try{}catch{}finally{}}}";
        var options = new FormatOptions
        {
            NewLineBeforeElse = beforeElse,
            NewLineBeforeCatch = beforeCatch,
            NewLineBeforeFinally = beforeFinally
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        bool elseOnNewLine = beforeElse == true;
        bool catchOnNewLine = beforeCatch == true;
        bool finallyOnNewLine = beforeFinally == true;
        Assert.Equal(elseOnNewLine, result.Text.Contains("}\n        else", StringComparison.Ordinal));
        Assert.Equal(!elseOnNewLine, result.Text.Contains("} else", StringComparison.Ordinal));
        Assert.Equal(catchOnNewLine, result.Text.Contains("}\n        catch", StringComparison.Ordinal));
        Assert.Equal(!catchOnNewLine, result.Text.Contains("} catch", StringComparison.Ordinal));
        Assert.Equal(finallyOnNewLine, result.Text.Contains("}\n        finally", StringComparison.Ordinal));
        Assert.Equal(!finallyOnNewLine, result.Text.Contains("} finally", StringComparison.Ordinal));
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_AlwaysPlacesElseAfterUnbracedEmbeddedStatementOnNewLine()
    {
        const string source = "class C{void M(){if(true)return;\nelse return;}}";
        FormatResult defaultLayout = CSharpFormatter.Format(source);
        FormatResult beforeElseFalse = CSharpFormatter.Format(source, new FormatOptions { NewLineBeforeElse = false });
        FormatResult beforeElseTrue = CSharpFormatter.Format(source, new FormatOptions { NewLineBeforeElse = true });

        Assert.Contains("return;\n        else return;", defaultLayout.Text);
        Assert.Contains("return;\n        else return;", beforeElseFalse.Text);
        Assert.Contains("return;\n        else return;", beforeElseTrue.Text);
        Assert.Equal(beforeElseFalse.Text, CSharpFormatter.Format(beforeElseFalse.Text, new FormatOptions { NewLineBeforeElse = false }).Text);
    }

    [Theory]
    [InlineData(null, "}\n        while (ready)")]
    [InlineData(false, "} while (ready)")]
    [InlineData(true, "}\n        while (ready)")]
    public void Format_ControlsNewLineBeforeDoWhileKeyword(bool? newLineBeforeWhile, string expected)
    {
        const string source = "class C{void M(){do{}while(ready);}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            NewLineBeforeWhile = newLineBeforeWhile
        });

        Assert.Contains(expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, new FormatOptions
        {
            NewLineBeforeWhile = newLineBeforeWhile
        }).Text);
    }

    [Fact]
    public void Format_ControlsNewLineBeforeDoWhileAfterEmbeddedStatement()
    {
        const string source = "class C{void M(){do Call(); while(ready);}}";
        FormatResult defaultLayout = CSharpFormatter.Format(source);
        FormatResult sameLine = CSharpFormatter.Format(source, new FormatOptions { NewLineBeforeWhile = false });
        FormatResult nextLine = CSharpFormatter.Format(source, new FormatOptions { NewLineBeforeWhile = true });

        Assert.Contains("Call();\n        while (ready);", defaultLayout.Text);
        Assert.Contains("Call(); while (ready);", sameLine.Text);
        Assert.Contains("Call();\n        while (ready);", nextLine.Text);
    }

    [Fact]
    public void Format_ControlsNewLinesBetweenQueryClauses()
    {
        const string source = "class C{void M(){var values=from item in items where item>0 select item;}}";
        var options = new FormatOptions { SimpleBlocks = SimpleBlockStyle.MultiLine };
        FormatResult defaultLayout = CSharpFormatter.Format(source, options);
        FormatResult sameLine = CSharpFormatter.Format(source, options with { NewLineBetweenQueryClauses = false });
        FormatResult nextLine = CSharpFormatter.Format(source, options with { NewLineBetweenQueryClauses = true });

        Assert.Contains("var values =\n        from item in items\n        where item > 0\n        select item;", defaultLayout.Text);
        Assert.Contains("from item in items where item > 0 select item", sameLine.Text);
        Assert.Contains("var values =\n        from item in items\n        where item > 0\n        select item;", nextLine.Text);
        Assert.Equal(nextLine.Text, CSharpFormatter.Format(nextLine.Text, options with
        {
            NewLineBetweenQueryClauses = true
        }).Text);
    }

    [Theory]
    [InlineData(OperatorSpacingStyle.BeforeAndAfter, "left + right")]
    [InlineData(OperatorSpacingStyle.Before, "left +right")]
    [InlineData(OperatorSpacingStyle.After, "left+ right")]
    [InlineData(OperatorSpacingStyle.None, "left+right")]
    public void Format_UsesBinaryOperatorSpacing(OperatorSpacingStyle spacing, string expected)
    {
        const string source = "class C{void M(){int value=left+right;}}";

        FormatResult result = CSharpFormatter.Format(
            source,
            new FormatOptions { BinaryOperatorSpacing = spacing });

        Assert.Contains(expected, result.Text);
    }

    [Theory]
    [InlineData(OperatorSpacingStyle.None)]
    [InlineData(OperatorSpacingStyle.Before)]
    public void Format_PreservesAdjacentUnaryAndBinaryOperatorTokens(OperatorSpacingStyle spacing)
    {
        const string source = "unsafe class C{int Positive(int a,int b){return a+ +b;}int Negative(int a,int b){return a- -b;}int PreIncrement(int a,int b){return a+ ++b;}int PreDecrement(int a,int b){return a- --b;}int Divide(int a,int* pointer){return a/ *pointer;}}";
        var options = new FormatOptions { BinaryOperatorSpacing = spacing };

        FormatResult result = CSharpFormatter.Format(source, options);
        Microsoft.CodeAnalysis.SyntaxNode formattedRoot = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot();

        Assert.False(result.HasSyntaxErrors);
        Assert.DoesNotContain(
            formattedRoot.GetDiagnostics(),
            diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)),
            formattedRoot.DescendantTokens().Select(token => (token.RawKind, token.Text)));
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsArgumentsAndParametersOnSeparateLines()
    {
        const string source = "class C{void M(int a,int b){Call(a,b);}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.OnePerLine,
                Parameters = ListWrapStyle.OnePerLine
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("void M(\n        int a,\n        int b\n    )", result.Text);
        Assert.Contains("Call(\n            a,\n            b\n        )", result.Text);
    }

    [Fact]
    public void Format_IndentsArgumentsAfterLineCommentsInWrappedLists()
    {
        const string source = "class C{void M(){Call(first, // keep\nsecond, third);}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(
            "Call(\n            first, // keep\n            second,\n            third\n        );",
            result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)));
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsNestedWrappedArgumentsBySyntaxDepth()
    {
        const string source = "class C{void M(){Outer(Inner(alpha,beta),gamma);}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains(
            "        Outer(\n            Inner(\n                alpha,\n                beta\n            ),\n            gamma\n        )",
            result.Text);
    }

    [Fact]
    public void Format_ReindentsPreservedNestedArgumentBreaksBySyntaxDepth()
    {
        const string source = "class C{void M(){Outer(\nInner(\nalpha,\nbeta\n),\ngamma\n);}}";
        var options = new FormatOptions { SimpleBlocks = SimpleBlockStyle.MultiLine };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains(
            "        Outer(\n            Inner(\n                alpha,\n                beta\n            ),\n            gamma\n        );",
            result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_WrapsGenericTypeArgumentsAndParametersIndependently()
    {
        const string source = "class Box<TLeft,TRight>{}class C{Box<First,Second> value;void M<TFirst,TSecond>(){}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                TypeArguments = ListWrapStyle.OnePerLine,
                TypeParameters = ListWrapStyle.OnePerLine
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("class Box<\n    TLeft,\n    TRight\n>", result.Text);
        Assert.Contains("Box<\n        First,\n        Second\n    >", result.Text);
        Assert.Contains("M<\n        TFirst,\n        TSecond\n    >()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsGenericListsOnlyWhenLineWidthIsExceeded()
    {
        const string source = "class C{Dictionary<First,Second> value;}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 24,
            Wrapping = new WrappingOptions { TypeArguments = ListWrapStyle.WrapWhenNeeded }
        };
        var wideOptions = narrowOptions with { LineWidth = 80 };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, wideOptions);

        Assert.Contains("Dictionary<\n", narrow.Text);
        Assert.Contains("Dictionary<First, Second>", wide.Text);
    }

    [Fact]
    public void Format_WrapsNestedGenericListsBySyntaxDepth()
    {
        const string source = "class C{Dictionary<First,List<Second>> value;}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { TypeArguments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Dictionary<\n", result.Text);
        Assert.Contains("List<\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_LeavesComparisonsShiftsAndUnboundGenericsAlone()
    {
        const string source = "class C{bool M(int x,int y){var type=typeof(Dictionary<,>);return x<y&&x<<1>0;}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { TypeArguments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.DoesNotContain("Dictionary<\n", result.Text);
        Assert.Contains("x < y", result.Text);
        Assert.Contains("x << 1", result.Text);
    }

    [Fact]
    public void Format_IndentsNestedBinaryContinuationsBySyntaxDepth()
    {
        const string source = "class C{void M(){Call(alpha+beta+gamma);}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.OnePerLine,
                BinaryExpressions = ListWrapStyle.OnePerLine
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Call(\n            alpha\n                + beta\n                + gamma\n        )", result.Text);
    }

    [Fact]
    public void Format_DoesNotIndentInlineLambdaBodyAsWrappedArgument()
    {
        const string source = "class C{void M(){Call(()=>{Do();});}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Braces = new BraceOptions { Lambdas = BracePlacement.SameLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("Call(() => {\n            Do();\n        });", result.Text);
    }

    [Fact]
    public void Format_IndentsIndexerAndCollectionContinuationsBySyntaxDepth()
    {
        const string source = "class C{void M(){var item=matrix[\nrow,\ncolumn\n];int[] values=[\nalpha,\nbeta\n];}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.Contains("matrix[\n            row,\n            column\n        ]", result.Text);
        Assert.Contains("values = [\n            alpha,\n            beta\n        ]", result.Text);
    }

    [Theory]
    [InlineData(ClosingDelimiterPlacement.NextLine, "int second\n    )")]
    [InlineData(ClosingDelimiterPlacement.SameLine, "int second)")]
    public void Format_UsesConfiguredParameterClosingDelimiterPlacement(
        ClosingDelimiterPlacement placement,
        string expected)
    {
        const string source = "class C{void Accepts(int first,int second){}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                Parameters = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.Parameters, placement)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_KeepsExistingClosingDelimiterBehaviorWhenUnconfigured()
    {
        const string source = "class C{void M(int first,int second){}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { Parameters = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("int second\n    )", result.Text);
    }

    [Fact]
    public void Format_PreservesSourceClosingDelimiterPlacementWhenConfigured()
    {
        const string sameLineSource = "class C{void M(int first,\nint second){}}";
        const string nextLineSource = "class C{void M(int first,\nint second\n){}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                Parameters = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.Parameters, ClosingDelimiterPlacement.Preserve)
            }
        };

        FormatResult sameLine = CSharpFormatter.Format(sameLineSource, options);
        FormatResult nextLine = CSharpFormatter.Format(nextLineSource, options);

        Assert.Contains("int second)", sameLine.Text);
        Assert.Contains("int second\n    )", nextLine.Text);
        Assert.Equal(sameLine.Text, CSharpFormatter.Format(sameLine.Text, options).Text);
        Assert.Equal(nextLine.Text, CSharpFormatter.Format(nextLine.Text, options).Text);
    }

    [Fact]
    public void Format_UsesClosingDelimiterSettingsIndependentlyByCategory()
    {
        const string source = "class C{void Accepts(int first,int second){}void M(){Call(first,second);}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                Parameters = ListWrapStyle.OnePerLine,
                Arguments = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.Parameters, ClosingDelimiterPlacement.NextLine)
                    .Add(WrappingCategory.Arguments, ClosingDelimiterPlacement.SameLine)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("int second\n    )", result.Text);
        Assert.Contains("Call(\n            first,\n            second);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PerListClosingDelimiterOverrideTakesPrecedence()
    {
        const string source = "class C{void First(int one,int two){}void Second(int one,int two){}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                Parameters = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.Parameters, ClosingDelimiterPlacement.NextLine),
                ClosingDelimiterOverrides = ImmutableDictionary<(WrappingCategory Category, int Index), ClosingDelimiterPlacement>.Empty
                    .Add((WrappingCategory.Parameters, 1), ClosingDelimiterPlacement.SameLine)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("int two\n    )", result.Text);
        Assert.Contains("int two)\n    {", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Parse_ReadsClosingDelimiterDefaultsAndListOverrides()
    {
        const string config = "{ \"version\": 1, \"format\": { \"wrapping\": { \"parameters\": \"onePerLine\", \"closingDelimiters\": { \"parameters\": \"nextLine\", \"arguments\": \"sameLine\" }, \"closingDelimiterOverrides\": [{ \"category\": \"parameters\", \"index\": 1, \"placement\": \"preserve\" }] } } }";

        FormatConfigResult result = FormatConfigParser.Parse(config, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(ClosingDelimiterPlacement.NextLine, result.Options!.Wrapping.ClosingDelimiters[WrappingCategory.Parameters]);
        Assert.Equal(ClosingDelimiterPlacement.SameLine, result.Options.Wrapping.ClosingDelimiters[WrappingCategory.Arguments]);
        Assert.Equal(ClosingDelimiterPlacement.Preserve, result.Options.Wrapping.ClosingDelimiterOverrides[(WrappingCategory.Parameters, 1)]);
    }

    [Fact]
    public void Parse_ReadsWithExpressionClosingDelimiterCategory()
    {
        const string config = """
            { "version": 1, "format": { "wrapping": { "closingDelimiters": { "withExpressions": "nextLine" } } } }
            """;

        FormatConfigResult result = FormatConfigParser.Parse(config, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(ClosingDelimiterPlacement.NextLine, result.Options!.Wrapping.ClosingDelimiters[WrappingCategory.WithExpressions]);
    }

    [Fact]
    public void Format_AppliesClosingDelimiterPlacementToCollectionExpressionsAndInitializers()
    {
        const string source = "class C{int[] values=[first,second];Item item=new Item{First=first,Second=second};}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                CollectionExpressions = ListWrapStyle.OnePerLine,
                ObjectInitializer = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.CollectionExpressions, ClosingDelimiterPlacement.SameLine)
                    .Add(WrappingCategory.ObjectInitializer, ClosingDelimiterPlacement.SameLine)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("second];", result.Text);
        Assert.Contains("Second = second };", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(ClosingDelimiterPlacement.NextLine, "second /* trailing */\n        );")]
    [InlineData(ClosingDelimiterPlacement.SameLine, "second /* trailing */ );")]
    public void Format_AppliesClosingDelimiterPlacementAfterBlockComment(
        ClosingDelimiterPlacement placement,
        string expected)
    {
        const string source = "class C{void M(){Call(first,second /* trailing */);}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.Arguments, placement)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_UsesSeparateClosingPlacementForWithInitializers()
    {
        const string source = "class C{Item M(Item value){return value with{First=first,Second=second};}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                WithExpressions = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.CollectionInitializer, ClosingDelimiterPlacement.SameLine)
                    .Add(WrappingCategory.WithExpressions, ClosingDelimiterPlacement.NextLine)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("Second = second\n        };", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_AppliesClosingDelimiterPlacementToSwitchExpressions()
    {
        const string source = "class C{int M(int value){return value switch{1=>first,2=>second};}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                SwitchExpressions = ListWrapStyle.OnePerLine,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.SwitchExpressions, ClosingDelimiterPlacement.SameLine)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("2 => second };", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(".csformat.jsonc", "{ \"version\": 1, \"format\": { \"wrapping\": { \"closingDelimiters\": { \"parameters\": \"nextLine\" } } } }", ClosingDelimiterPlacement.NextLine)]
    [InlineData(".csformat.toml", "version = 1\n[format.wrapping.closingDelimiters]\nparameters = \"sameLine\"\n", ClosingDelimiterPlacement.SameLine)]
    [InlineData(".csformat.xml", "<csformat version=\"1\"><format><wrapping><closingDelimiters><parameters>preserve</parameters></closingDelimiters></wrapping></format></csformat>", ClosingDelimiterPlacement.Preserve)]
    public void ParseFile_ReadsClosingDelimiterSettings(string path, string text, ClosingDelimiterPlacement expected)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse(path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(expected, result.Options!.Wrapping.ClosingDelimiters[WrappingCategory.Parameters]);
    }

    [Theory]
    [InlineData(".csformat.jsonc", "{ \"version\": 1, \"format\": { \"wrapping\": { \"closingDelimiterOverrides\": [{ \"category\": \"parameters\", \"index\": 1, \"placement\": \"sameLine\" }] } } }")]
    [InlineData(".csformat.toml", "version = 1\n[format.wrapping]\nclosingDelimiterOverrides = [{ category = \"parameters\", index = 1, placement = \"sameLine\" }]\n")]
    [InlineData(".csformat.xml", "<csformat version=\"1\"><format><wrapping><closingDelimiterOverrides><override><category>parameters</category><index>1</index><placement>sameLine</placement></override></closingDelimiterOverrides></wrapping></format></csformat>")]
    public void ParseFile_ReadsClosingDelimiterOverrides(string path, string text)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse(path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(
            ClosingDelimiterPlacement.SameLine,
            result.Options!.Wrapping.ClosingDelimiterOverrides[(WrappingCategory.Parameters, 1)]);
    }

    [Theory]
    [InlineData("{ \"version\": 1, \"format\": { \"wrapping\": { \"closingDelimiters\": { \"parameters\": \"outside\" } } } }")]
    [InlineData("{ \"version\": 1, \"format\": { \"wrapping\": { \"closingDelimiterOverrides\": [{ \"category\": \"parameters\", \"index\": -1, \"placement\": \"sameLine\" }] } } }")]
    [InlineData("{ \"version\": 1, \"format\": { \"wrapping\": { \"closingDelimiterOverrides\": [{ \"category\": \"baseTypes\", \"index\": 0, \"placement\": \"sameLine\" }] } } }")]
    public void Parse_RejectsInvalidClosingDelimiterSettings(string config)
    {
        FormatConfigResult result = FormatConfigParser.Parse(config, strict: true);

        Assert.False(result.IsValid);
        Assert.Contains("closingDelimiter", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Format_WrapsListsOnlyWhenLineWidthIsExceeded()
    {
        const string source = "class C{void M(){Call(alpha,beta,gamma);}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 25,
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.WrapWhenNeeded }
        };
        var wideOptions = narrowOptions with { LineWidth = 80 };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, wideOptions);

        Assert.Contains("Call(\n", narrow.Text);
        Assert.Contains("Call(alpha, beta, gamma)", wide.Text);
    }

    [Theory]
    [InlineData(80, 50, false, 4, true)]
    [InlineData(80, 49, false, 4, false)]
    [InlineData(80, 50, true, 4, true)]
    [InlineData(80, 50, true, 8, false)]
    [InlineData(80, null, false, 4, true)]
    [InlineData(49, null, false, 4, false)]
    [InlineData(49, 50, false, 4, true)]
    public void Format_UsesParameterWidthOverrideAndCountsIndentation(
        int globalWidth,
        int? parameterWidth,
        bool useTabs,
        int tabWidth,
        bool staysOnOneLine)
    {
        const string source = "class C\n{\n    void AtLimitX(int firstValue, int secondValue) { }\n}\n";
        var wrapping = new WrappingOptions { Parameters = ListWrapStyle.WrapWhenNeeded };
        if (parameterWidth.HasValue)
        {
            wrapping = wrapping with { Widths = wrapping.Widths.Add(WrappingCategory.Parameters, parameterWidth.Value) };
        }

        var options = new FormatOptions
        {
            LineWidth = globalWidth,
            UseTabs = useTabs,
            TabWidth = tabWidth,
            Wrapping = wrapping
        };
        string indent = useTabs ? "\t" : "    ";
        string expected = staysOnOneLine
            ? $"{indent}void AtLimitX(int firstValue, int secondValue)"
            : $"{indent}void AtLimitX(\n{indent}{indent}int firstValue,\n{indent}{indent}int secondValue\n{indent})";

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(50, "    void AtLimitX(int firstValue, int secondValue)")]
    [InlineData(49, "    void AtLimitX(\n        int firstValue,\n        int secondValue\n    )")]
    public void Format_ChecksFormattedParameterSpacingInCompactInput(int width, string expected)
    {
        const string source = "class C{void AtLimitX(int firstValue,int secondValue){}}";
        var wrapping = new WrappingOptions { Parameters = ListWrapStyle.WrapWhenNeeded };
        var options = new FormatOptions
        {
            LineWidth = 80,
            Wrapping = wrapping with { Widths = wrapping.Widths.Add(WrappingCategory.Parameters, width) }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains(expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_ParameterWidthDoesNotChangeArgumentWidth()
    {
        const string source = "class C\n{\n    void AtLimitX(int firstValue, int secondValue)\n    {\n        AtLimitX(firstValue, secondValue);\n    }\n}\n";
        var wrapping = new WrappingOptions
        {
            Parameters = ListWrapStyle.WrapWhenNeeded,
            Arguments = ListWrapStyle.WrapWhenNeeded
        };
        var options = new FormatOptions
        {
            LineWidth = 80,
            Wrapping = wrapping with { Widths = wrapping.Widths.Add(WrappingCategory.Parameters, 30) }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("void AtLimitX(\n", result.Text);
        Assert.Contains("AtLimitX(firstValue, secondValue);", result.Text);
    }

    [Theory]
    [InlineData(false, "[first, second]")]
    [InlineData(true, "[\n")]
    public void Format_CollectionExpressionsInheritStyleButNotWidth(bool overrideExpressionWidth, string expected)
    {
        const string source = "class C\n{\n    int[] values = [first, second];\n}\n";
        var wrapping = new WrappingOptions { CollectionInitializer = ListWrapStyle.WrapWhenNeeded };
        var widths = wrapping.Widths.Add(WrappingCategory.CollectionInitializer, 25);
        if (overrideExpressionWidth)
        {
            widths = widths.Add(WrappingCategory.CollectionExpressions, 25);
        }

        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            LineWidth = 80,
            Wrapping = wrapping with { Widths = widths }
        });

        Assert.Contains(expected, result.Text);
    }

    [Fact]
    public void Format_UsesTabWidthWhenCheckingLineWidth()
    {
        const string source = "class C{void M(){\tCall(alpha,beta,gamma);}}";
        var options = new FormatOptions
        {
            LineWidth = 45,
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult narrowTabs = CSharpFormatter.Format(source, options with { TabWidth = 4 });
        FormatResult wideTabs = CSharpFormatter.Format(source, options with { TabWidth = 8 });

        Assert.Contains("Call(alpha, beta, gamma)", narrowTabs.Text);
        Assert.Contains("Call(\n", wideTabs.Text);
    }

    [Fact]
    public void Parse_CombinesEditorConfigSectionsUntilRootMarker()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), $"csformat-{Guid.NewGuid():N}");
        string root = Path.Combine(tempRoot, "Project");
        string nested = Path.Combine(root, "Nested");
        Directory.CreateDirectory(nested);
        try
        {
            File.WriteAllText(Path.Combine(tempRoot, ".editorconfig"), "[*.cs]\nindent_size = 8\n");
            File.WriteAllText(
                Path.Combine(root, ".editorconfig"),
                "root = true\n[*.cs]\nindent_style = space\nindent_size = 2\ntab_width = 8\ninsert_final_newline = true\ncsharp_new_line_before_open_brace = types, methods\ncsharp_new_line_before_else = true\ncsharp_new_line_before_catch = false\ncsharp_new_line_before_finally = true\ncsharp_new_line_before_while = false\ncsharp_new_line_between_query_expression_clauses = true\ncsharp_space_after_comma = false\ncsharp_space_after_cast = false\ncsharp_space_after_keywords_in_control_flow_statements = false\ncsharp_space_around_binary_operators = before\n[*.{cs,csx}]\nindent_size = 5\n[File[0-9].cs]\nindent_size = 3\n[File[!0-9].cs]\nindent_size = 4\n");
            File.WriteAllText(Path.Combine(nested, ".editorconfig"), "[*.cs]\nindent_size = 6\n");

            FormatOptions rootOptions = EditorConfigParser.Parse(Path.Combine(root, "Root.cs"));
            FormatOptions nestedOptions = EditorConfigParser.Parse(Path.Combine(nested, "Child.cs"));
            FormatOptions rangeOptions = EditorConfigParser.Parse(Path.Combine(root, "File7.cs"));
            FormatOptions negatedOptions = EditorConfigParser.Parse(Path.Combine(root, "Filex.cs"));
            FormatOptions csxOptions = EditorConfigParser.Parse(Path.Combine(root, "Source.csx"));
            FormatOptions unmatchedOptions = EditorConfigParser.Parse(Path.Combine(root, "Source.vb"));

            Assert.Equal(5, rootOptions.IndentSize);
            Assert.Equal(8, rootOptions.TabWidth);
            Assert.Equal(8, nestedOptions.TabWidth);
            Assert.Equal(6, nestedOptions.IndentSize);
            Assert.Equal(3, rangeOptions.IndentSize);
            Assert.Equal(4, negatedOptions.IndentSize);
            Assert.Equal(5, csxOptions.IndentSize);
            Assert.Equal(4, unmatchedOptions.IndentSize);
            Assert.True(nestedOptions.FinalNewline);
            Assert.Equal(BracePlacement.NextLine, rootOptions.Braces.Types);
            Assert.Equal(BracePlacement.NextLine, rootOptions.Braces.Methods);
            Assert.Equal(BracePlacement.SameLine, rootOptions.Braces.ControlBlocks);
            Assert.Equal(BracePlacement.SameLine, rootOptions.Braces.IfStatements);
            Assert.Equal<bool?>(true, rootOptions.NewLineBeforeElse);
            Assert.Equal<bool?>(false, rootOptions.NewLineBeforeCatch);
            Assert.Equal<bool?>(true, rootOptions.NewLineBeforeFinally);
            Assert.Equal<bool?>(false, rootOptions.NewLineBeforeWhile);
            Assert.Equal<bool?>(true, rootOptions.NewLineBetweenQueryClauses);
            Assert.False(rootOptions.SpaceAfterComma);
            Assert.False(rootOptions.SpaceAfterCast);
            Assert.False(rootOptions.SpaceAfterControlKeyword);
            Assert.Equal(OperatorSpacingStyle.Before, rootOptions.BinaryOperatorSpacing);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Parse_MatchesSlashRelativeEditorConfigGlobsAtZeroAndNestedDepths()
    {
        string root = Path.Combine(Path.GetTempPath(), $"csformat-editorconfig-glob-{Guid.NewGuid():N}");
        string directDirectory = Path.Combine(root, "src");
        string nestedDirectory = Path.Combine(directDirectory, "deep", "nested");
        Directory.CreateDirectory(nestedDirectory);
        string configPath = Path.Combine(root, ".editorconfig");
        try
        {
            File.WriteAllText(
                configPath,
                "root = true\n[src/**/*.cs]\nindent_size = 3\n[src/deep/**/*.cs]\nindent_size = 5\n");

            FormatOptions direct = EditorConfigParser.Parse(Path.Combine(directDirectory, "Input.cs"));
            FormatOptions nested = EditorConfigParser.Parse(Path.Combine(nestedDirectory, "Input.cs"));

            Assert.Equal(3, direct.IndentSize);
            Assert.Equal(5, nested.IndentSize);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Format_ConfiguresGenericDelimiterSpacingWithoutChangingComparisons()
    {
        const string source = "class C<T>{System.Collections.Generic.List<T> Values;bool M(int x,int y){return x<y;}}";
        FormatResult compact = CSharpFormatter.Format(source);
        FormatResult spaced = CSharpFormatter.Format(source, new FormatOptions
        {
            SpacesWithinGenericDelimiters = true
        });

        Assert.Contains("class C<T>", compact.Text);
        Assert.Contains("List<T> Values", compact.Text);
        Assert.Contains("class C< T >", spaced.Text);
        Assert.Contains("List< T > Values", spaced.Text);
        Assert.Contains("x < y", spaced.Text);
    }

    [Theory]
    [InlineData(false, "} else {")]
    [InlineData(true, "}\n        else {")]
    public void Format_UsesBeforeElseForBracedIfBodies(bool beforeElse, string expected)
    {
        const string source = "class C{void M(bool interrupt){if(interrupt){CallInterrupt();}else{Call();}}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Braces = new BraceOptions
            {
                IfStatements = BracePlacement.SameLine,
                ControlBlocks = BracePlacement.SameLine
            },
            NewLineBeforeElse = beforeElse
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Format_AlwaysStartsElseOnNewLineAfterUnbracedIfBody(bool beforeElse)
    {
        const string source = "class C{void M(bool interrupt){if(interrupt)CallInterrupt();else Call();}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            SimpleEmbeddedStatements = SimpleEmbeddedStatementPlacement.NextLine,
            NewLineBeforeElse = beforeElse
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("CallInterrupt();\n        else", result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_UsesConfiguredEmbeddedStatementPlacement()
    {
        const string source = "class C{void M(){if(true)return;}}";
        FormatResult nextLine = CSharpFormatter.Format(source, new FormatOptions
        {
            SimpleEmbeddedStatements = SimpleEmbeddedStatementPlacement.NextLine
        });
        FormatResult sameLine = CSharpFormatter.Format(source, new FormatOptions
        {
            SimpleEmbeddedStatements = SimpleEmbeddedStatementPlacement.SameLine
        });

        Assert.Contains("if (true)\n            return;", nextLine.Text);
        Assert.Contains("if (true) return;", sameLine.Text);
    }

    [Fact]
    public void Format_PreservesPreprocessorDirectivesAndDisabledText()
    {
        const string source = "#if false\nnot valid {{{\n#else\nclass C{void M(){}}\n#endif\n";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.Contains("#if false\nnot valid {{{\n#else\n", result.Text);
        Assert.Contains("class C\n{\n    void M()\n    {\n    }", result.Text);
        Assert.Contains("#endif\n", result.Text);
    }

    [Fact]
    public void Format_NormalizesSpacingAroundInlineBlockComments()
    {
        const string source = "class C{void M(){Call();/* note */Call();}}";
        FormatResult spaced = CSharpFormatter.Format(source);
        FormatResult preserved = CSharpFormatter.Format(source, new FormatOptions { SpaceAroundBlockComments = false });

        Assert.Contains("Call(); /* note */ Call();", spaced.Text);
        Assert.Contains("Call();/* note */Call();", preserved.Text);
    }

    [Fact]
    public void Format_NormalizesSpaceBeforeLineComments()
    {
        const string source = "class C{void M(){Call();// note\nCall();}}";
        FormatResult spaced = CSharpFormatter.Format(source);
        FormatResult preserved = CSharpFormatter.Format(source, new FormatOptions { SpaceBeforeLineComment = false });

        Assert.Contains("Call(); // note\n", spaced.Text);
        Assert.Contains("Call();// note\n", preserved.Text);
    }

    [Fact]
    public void Format_AppliesBranchPlacementAfterInlineComments()
    {
        const string source = "class C{void M(bool value){if(value){}/* else note */else{}try{}/* catch note */catch{}try{}/* finally note */finally{}do{}/* while note */while(value);}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            NewLineBeforeWhile = true
        });

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("} /* else note */\n        else", result.Text);
        Assert.Contains("} /* catch note */\n        catch", result.Text);
        Assert.Contains("} /* finally note */\n        finally", result.Text);
        Assert.Contains("} /* while note */\n        while", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, new FormatOptions
        {
            NewLineBeforeWhile = true
        }).Text);

        FormatResult sameLine = CSharpFormatter.Format(source, new FormatOptions
        {
            NewLineBeforeElse = false,
            NewLineBeforeCatch = false,
            NewLineBeforeFinally = false,
            NewLineBeforeWhile = false
        });

        Assert.Contains("} /* else note */ else", sameLine.Text);
        Assert.Contains("} /* catch note */ catch", sameLine.Text);
        Assert.Contains("} /* finally note */ finally", sameLine.Text);
        Assert.Contains("} /* while note */ while", sameLine.Text);
        Assert.Equal(sameLine.Text, CSharpFormatter.Format(sameLine.Text, new FormatOptions
        {
            NewLineBeforeElse = false,
            NewLineBeforeCatch = false,
            NewLineBeforeFinally = false,
            NewLineBeforeWhile = false
        }).Text);

        const string lineCommentSource = "class C{void M(bool value){if(value){}/* block */ // trailing\nelse{}}}";
        FormatResult lineComment = CSharpFormatter.Format(lineCommentSource, new FormatOptions
        {
            NewLineBeforeElse = false
        });

        Assert.False(lineComment.HasSyntaxErrors);
        Assert.Contains("// trailing\n        else", lineComment.Text);
        Assert.False(CSharpFormatter.Format(lineComment.Text).HasSyntaxErrors);
    }

    [Fact]
    public void Format_UsesConfiguredSimpleBlockLayout()
    {
        const string source = "class C{void M(){if(true){return;}if(false){}}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.SingleLine,
            Braces = new BraceOptions { ControlBlocks = BracePlacement.SameLine }
        });

        Assert.Contains("if (true) { return; }\n        if (false) {}", result.Text);
    }

    [Fact]
    public void Format_ExpandsSimpleBlocksButKeepsAutoPropertyAccessorsCompact()
    {
        const string source = "using System;\nnamespace Survey;\nclass C{public int Value\n{\nget;\nset;\n}public int Created{get;init;}public int Computed{get=>Compute();}public int Blocked{get{return Compute();}}public void Run(){Execute();}public Func<int> Lambda=()=>{return Compute();};int Compute()=>1;void Execute(){}}\n";
        var options = new FormatOptions { SimpleBlocks = SimpleBlockStyle.MultiLine };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("public int Value { get; set; }", result.Text);
        Assert.Contains("public int Created { get; init; }", result.Text);
        Assert.Contains("public int Computed\n    {\n        get => Compute();\n    }", result.Text);
        Assert.Contains("public int Blocked\n    {\n        get\n        {\n            return Compute();\n        }\n    }", result.Text);
        Assert.Contains("public void Run()\n    {\n        Execute();\n    }", result.Text);
        Assert.Contains("Lambda = () =>\n    {\n        return Compute();\n    };", result.Text);
        Assert.Contains("return Compute();", result.Text);
        Assert.StartsWith("using System;\nnamespace Survey;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesMultilineAutoPropertyAccessorsInPreserveMode()
    {
        const string source = "class C\n{\n    public int Value\n    {\n        get;\n        set;\n    }\n}\n";
        var options = new FormatOptions { SimpleBlocks = SimpleBlockStyle.Preserve };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("public int Value\n    {\n        get;\n        set;\n    }", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesSingleLineAutoPropertyAccessors()
    {
        const string source = "class C{public int Value { get; set; }}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.Contains("public int Value { get; set; }", result.Text);
    }

    [Fact]
    public void Format_UsesIndependentControlFlowBracePlacement()
    {
        const string source = "class C{void M(){int x=0;if(x>0){x++;}for(int i=0;i<1;i++){x++;}switch(x){case 0:break;}}}";
        var options = new FormatOptions
        {
            Braces = new BraceOptions
            {
                ControlBlocks = BracePlacement.NextLine,
                IfStatements = BracePlacement.SameLine,
                Loops = BracePlacement.NextLine,
                SwitchStatements = BracePlacement.SameLine
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("if (x > 0) {", result.Text);
        Assert.Contains("i++)\n", result.Text);
        Assert.Contains("switch (x) {", result.Text);
    }

    [Fact]
    public void Format_IndentsSwitchSectionStatements()
    {
        const string source = "class C{void M(int value){switch(value){case 1:Call();break;default:break;}}}";

        FormatResult result = CSharpFormatter.Format(source);
        Assert.Contains(
            "switch (value)\n        {\n            case 1:\n                Call();\n                break;\n            default:\n                break;\n        }",
            result.Text);
    }

    [Fact]
    public void Format_UsesIndependentLambdaBracePlacement()
    {
        const string source = "class C{void M(){Action run=()=>{return;};Action callback=delegate{return;};}}";
        var options = new FormatOptions
        {
            Braces = new BraceOptions
            {
                Methods = BracePlacement.SameLine,
                Lambdas = BracePlacement.NextLine,
                AnonymousMethods = BracePlacement.NextLine
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("run = () =>\n        {", result.Text);
        Assert.Contains("callback = delegate\n        {", result.Text);
    }

    [Theory]
    [InlineData("\n\n", "\n\n")]
    [InlineData("\n\n\n\n", "\n\n")]
    [InlineData("\n", "\n")]
    public void Format_PreservesAtMostOneAuthoredBlankLineBetweenStatements(string sourceGap, string expectedGap)
    {
        string source = "class C{void M(){ToolCall call=Create();" + sourceGap + "AssertCall(call);}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("ToolCall call = Create();" + expectedGap + "        AssertCall(call);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesBlankLinesAfterUnbracedControlStatementsAndControlBlocks()
    {
        const string source = "class C{void M(bool flag,int[] items){if(flag)Work();\n\nresult=1;foreach(var item in items)Work(item);\n\nresult=2;foreach(var item in items){Work(item);}\n\n\n\nresult=3;}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("Work();\n\n        result = 1;", result.Text);
        Assert.Contains("Work(item);\n\n        result = 2;", result.Text);
        Assert.Contains("            Work(item);\n        }\n\n        result = 3;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesReportedControlBoundariesWithMemberSpacingConfigured()
    {
        const string source = "class C{void M(){foreach(var item in Items()){\nUse(item);\n}\n\nif(condition)\nThrow();\n\nContinue();}}";
        const string config = "{ \"version\": 1, \"format\": { \"blankLinesBetweenMembers\": 1, \"blankLinePolicy\": \"preserveAtMostOne\" } }";
        FormatConfigResult parsed = FormatConfigParser.Parse(config, strict: true);

        Assert.True(parsed.IsValid, parsed.Error);
        FormatResult result = CSharpFormatter.Format(source, parsed.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("Use(item);\n        }\n\n        if (condition)", result.Text);
        Assert.Contains("Throw();\n\n        Continue();", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, parsed.Options).Text);
    }

    [Fact]
    public void Format_DoesNotInsertControlBoundaryBlankLinesWhenNoneWereAuthored()
    {
        const string source = "class C{void M(){foreach(var item in Items()){Use(item);}if(condition)Throw();Continue();}}";
        const string config = "{ \"version\": 1, \"format\": { \"blankLinesBetweenMembers\": 1, \"blankLinePolicy\": \"preserveAtMostOne\" } }";
        FormatConfigResult parsed = FormatConfigParser.Parse(config, strict: true);

        Assert.True(parsed.IsValid, parsed.Error);
        FormatResult result = CSharpFormatter.Format(source, parsed.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.DoesNotContain("}\n\n        if (condition)", result.Text);
        Assert.DoesNotContain("Throw();\n\n        Continue();", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, parsed.Options).Text);
    }

    [Theory]
    [InlineData("class C{void M(){A(); // trailing\nB();}}", "// trailing\n", "// trailing\n\n\n")]
    [InlineData("class C{void M(){A(); // trailing\n\nB();}}", "// trailing\n\n", "// trailing\n\n\n")]
    [InlineData("class C{void M(){A(); // trailing\n\n\nB();}}", "// trailing\n\n", "// trailing\n\n\n")]
    [InlineData("class C{void M(){A();\n// standalone\n\n\nB();}}", "// standalone\n\n", "// standalone\n\n\n")]
    [InlineData("class C{void M(){A();\n\n\n// leading\nB();}}", "A();\n\n// leading\n", "A();\n\n\n// leading")]
    [InlineData("class C{void M(){A();\n\n\n// both\n\n\nB();}}", "A();\n\n// both\n        B();", "// both\n\n\n")]
    [InlineData("class C{void M(){A();\n/* block\ncomment */\n\n\nB();}}", "comment */\n\n", "comment */\n\n\n")]
    [InlineData("class C{void M(int value){switch(value){case 1:break; // section end\n\n\ncase 2:break;}}}", "// section end\n\n", "// section end\n\n\n")]
    [InlineData("class C{void M(int value){switch(value){case 1:break;\n\n\n// section note\ncase 2:break;}}}", "break;\n\n// section note\n            case 2:", "break;\n\n\n// section note")]
    public void Format_CollapsesRepeatedBlankLinesAfterComments(string source, string expected, string repeatedGap)
    {
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 1,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.DoesNotContain(repeatedGap, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(true, "/* note */ B();")]
    [InlineData(false, "/* note */B();")]
    public void Format_PreservesBlockCommentSpacingAfterLeadingBlankLine(bool spaceAroundComments, string expected)
    {
        const string source = "class C{void M(){A();\n\n/* note */B();}}";
        var options = new FormatOptions
        {
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            SpaceAroundBlockComments = spaceAroundComments
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("A();\n\n" + expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesOneBlankLineBetweenEmptySwitchSections()
    {
        const string source = "class C{void M(int value){switch(value){case 1:\n\n\ncase 2:Work();break;}}}";
        var options = new FormatOptions { BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("case 1:\n\n            case 2:", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_UsesConfiguredNewLineForCollapsedCommentGaps()
    {
        const string source = "class C{void M(){A(); // note\n\n\nB();}}";
        var options = new FormatOptions
        {
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            NewLine = "\r\n"
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("// note\r\n\r\n", result.Text);
        Assert.DoesNotContain("// note\r\n\r\n\r\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesOneBlankLineBetweenSwitchSections()
    {
        const string source = "class C{void M(int value){switch(value){case 1:Work();break;\n\n\ncase 2:Work();break;\ncase 3:Work();break;}}}";
        var options = new FormatOptions { BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("break;\n\n            case 2:", result.Text);
        Assert.Contains("break;\n            case 3:", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData("class C{void First(){} /* note */ void Second(){}}", "/* note */")]
    [InlineData("class C{void First(){}    /* note */ void Second(){}}", "/* note */")]
    [InlineData("class C{void First(){} // note\nvoid Second(){}}", "// note")]
    [InlineData("class C{void First(){}\n\n\n// note\nvoid Second(){}}", "// note")]
    public void Format_AppliesConfiguredMemberSpacingAfterComments(string source, string comment)
    {
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 2,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(comment + "\n\n\n    void Second", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(true, "} /* note */")]
    [InlineData(false, "}    /* note */")]
    public void Format_NormalizesInlineSpacingBeforeMemberComments(bool spaceAroundComments, string expected)
    {
        const string source = "class C{void First(){}    /* note */ void Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 2,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            SpaceAroundBlockComments = spaceAroundComments
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected + "\n\n\n    void Second", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_DoesNotInsertBlankLinesBetweenPropertiesWithPreservePolicy()
    {
        const string source = "class C{int First{get;set;}\nint Second{get;set;}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("int First { get; set; }\n    int Second { get; set; }", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(0, "}\n\n/// <summary>Decision.</summary>\npublic sealed record ApprovalDecision;")]
    [InlineData(1, "}\n\n/// <summary>Decision.</summary>\npublic sealed record ApprovalDecision;")]
    [InlineData(2, "}\n\n\n/// <summary>Decision.</summary>\npublic sealed record ApprovalDecision;")]
    public void Format_KeepsXmlDocumentationWithTargetDeclaration(int blankLinesBetweenMembers, string expected)
    {
        const string source = "enum E { Value }\n\n/// <summary>Decision.</summary>\npublic sealed record ApprovalDecision;";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = blankLinesBetweenMembers,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.DoesNotContain("</summary>\n\npublic sealed record", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData("class C{void First(){}/// <summary>Doc</summary>\nvoid Second(){}}")]
    [InlineData("class C{void First(){}    /// <summary>Doc</summary>\nvoid Second(){}}")]
    public void Format_IndentsCompactXmlDocumentationBeforeTarget(string source)
    {
        var options = new FormatOptions { BlankLinesBetweenMembers = 1 };
        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("}\n\n    /// <summary>Doc</summary>\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData("class ApprovalRequest{\npublic string SessionId=>Call.SessionId;\npublic string AgentId=>Call.AgentId;\npublic long AgentTurnNumber=>Call.TurnNumber;\npublic Guid ApprovalId{get;}\npublic Guid ToolCallId=>Call.Id;\npublic ToolCall Call{get;}\n}")]
    [InlineData("class C{int First{get;set;}\nint Second{get;set;}\nint Third{get;set;}}")]
    public void Format_PreservesAdjacentMembersWithZeroSpacing(string source)
    {
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            SimpleBlocks = SimpleBlockStyle.MultiLine
        };
        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.DoesNotContain("SessionId => Call.SessionId;\n\n", result.Text);
        Assert.DoesNotContain("First { get; set; }\n\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesMultilineStarDocumentationLayout()
    {
        const string source = "class C{void First(){}\n/**\n * note\n */\nvoid Second(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    /**\n     * note\n     */\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_IndentsMultilineDocumentationCommentBeforeTarget()
    {
        const string source = "class C{void First(){}\n/** <summary>Doc</summary>*/\nvoid Second(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("}\n    /** <summary>Doc</summary>*/\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_SeparatesOrdinaryBlockCommentFromFollowingMember()
    {
        const string source = "class C{void First(){}\n/* note */\nvoid Second(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("}\n    /* note */\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_IndentsXmlDocumentationWithoutAuthoredBlankLine()
    {
        const string source = "class C{void First(){}\n/// <summary>Doc</summary>\nvoid Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };
        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("}\n    /// <summary>Doc</summary>\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesMixedOrdinaryAndXmlCommentOrder()
    {
        const string source = "class C{void First(){}\n/* ordinary */\n/// <summary>Doc</summary>\nvoid Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };
        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    /* ordinary */\n    /// <summary>Doc</summary>\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData("\n", "\n")]
    [InlineData("\r\n", "\r\n")]
    public void Format_IndentsStandaloneCommentsBetweenMembers(string newLine, string expectedNewLine)
    {
        string source = "class C{" + newLine
            + "void First(){}" + newLine
            + "// note" + newLine
            + "void Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            NewLine = expectedNewLine
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    // note" + expectedNewLine + "    void Second", result.Text);
        Assert.DoesNotContain("First(){}" + expectedNewLine + "// note", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData("class C{void First(){}void Second(){}}", "    void First()\n    {\n    }\n    void Second()")]
    [InlineData("namespace N{class C{void First(){}void Second(){}}}", "        void First()\n        {\n        }\n        void Second()")]
    public void Format_SeparatesCompactAdjacentMembers(string source, string expected)
    {
        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_SeparatesCompactAttributeListsAndMembers()
    {
        const string source = "class C{[Obsolete][Serializable]void A(){}[CLSCompliant(true)]void B(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    [Obsolete]\n    [Serializable]\n    void A()", result.Text);
        Assert.Contains("    }\n    [CLSCompliant(true)]\n    void B()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Theory]
    [InlineData("class C{void First(){}/* note */void Second(){}}", "    /* note */\n    void Second()")]
    [InlineData("class C{void First(){} /* block */ // line\nvoid Second(){}}", "    /* block */ // line\n    void Second()")]
    [InlineData("class C{void First(){}/* note */[Obsolete]void Second(){}}", "    /* note */\n    [Obsolete]\n    void Second()")]
    public void Format_SeparatesCompactBlockCommentsFromMembers(string source, string expected)
    {
        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expected, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_IndentsPreprocessorDirectivesAndMembersInsideTypes()
    {
        const string source = "class C{\n#if true\nvoid A(){}\n#endif\nvoid B(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    #if true\n    void A()", result.Text);
        Assert.Contains("    }\n    #endif\n    void B()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_IndentsMultilineXmlDocumentationWithConfiguredLineEnding()
    {
        const string source = "class C{void First(){}\r\n/// <summary>\r\n/// line\r\n/// </summary>\r\nvoid Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            NewLine = "\n"
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("}\n    /// <summary>\n    /// line\n    /// </summary>\n    void Second", result.Text);
        Assert.DoesNotContain("\r", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_NormalizesCompactLineCommentWithConfiguredLineEnding()
    {
        const string source = "class C{void First(){}// note\r\nvoid Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            NewLine = "\n"
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("} // note\n    void Second", result.Text);
        Assert.DoesNotContain("\r", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsLeadingLineCommentWithConfiguredLineEnding()
    {
        const string source = "class C{void First(){}\r\n// note\r\nvoid Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            NewLine = "\n"
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("}\n    // note\n    void Second", result.Text);
        Assert.DoesNotContain("\r", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsWrappedArgumentsAfterBlockComments()
    {
        const string source = "class C{void M(){Call(first, /* keep */\nsecond, third);}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.DoesNotContain("\nsecond", result.Text);
        Assert.Contains("\n            second", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsMultilineBlockCommentsInWrappedArguments()
    {
        const string source = "class C{void M(){Call(first, /* keep\n * note */\nsecond, third);}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("/* keep\n            * note */", result.Text);
        Assert.Contains("*/\n            second", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_NormalizesReverseConfiguredLineEnding()
    {
        const string source = "class C{void First(){}// note\nvoid Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            NewLine = "\r\n"
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("} // note\r\n    void Second", result.Text);
        Assert.DoesNotContain("\n    void Second", result.Text.Replace("\r\n", string.Empty, StringComparison.Ordinal));
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_DoesNotTreatCommentMarkerTextAsDocumentation()
    {
        const string source = "class C{void First(){}\n/* says /// syntax and /** syntax */\nvoid Second(){}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    /* says /// syntax and /** syntax */\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesIndentedDisabledText()
    {
        const string source = "class C{\n#if false\n      int   disabled = 1;\n#endif\nvoid M(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("#if false\n      int   disabled = 1;\n#endif", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_DoesNotTreatDirectiveTextInsideBlockCommentsAsActive()
    {
        const string source = "class C{void A(){/*\n#if false\n  disabled\n#endif\n*/}void B(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("/*\n#if false\n  disabled\n#endif\n*/", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_PreservesPreprocessorDirectiveTrailingComments()
    {
        const string source = "class C{\n#if true // marker\nvoid A(){}\n#endif // end\nvoid B(){}}";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    #if true // marker\n    void A()", result.Text);
        Assert.Contains("    #endif // end\n    void B()", result.Text);
        Assert.DoesNotContain("\n// end", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_IndentsNestedClosingPreprocessorDirective()
    {
        const string source = "#if true\nnamespace N{\n#if true\nclass C{void A(){}void B(){}}\n#endif\n}\n#endif";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    #endif\n}", result.Text);
        Assert.Contains("#endif\n", result.Text[^7..]);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text).Text);
    }

    [Fact]
    public void Format_CollapsesRepeatedBlankLinesBetweenMembersWithZeroSpacing()
    {
        const string source = "class C{int First{get;set;}\n\n\nint Second{get;set;}}";
        var options = new FormatOptions
        {
            BlankLinesBetweenMembers = 0,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            SimpleBlocks = SimpleBlockStyle.MultiLine
        };
        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("First { get; set; }\n\n    int Second", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesAtMostOneBlankLineInsideLambdaBodies()
    {
        const string source = "class C{void M(){Action run=()=>{ToolCall call=Create();\n\n\nAssertCall(call);};}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("ToolCall call = Create();\n\n            AssertCall(call);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_DoesNotInsertBlankLinesBetweenMembersWhenNoneWereAuthored()
    {
        const string source = "class C{void First(){}\nvoid Second(){}}";
        var options = new FormatOptions { BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("void First()\n    {\n    }\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreservesOneAuthoredBlankLineBetweenMembers()
    {
        const string source = "class C{void First(){}\n\n\nvoid Second(){}}";
        var options = new FormatOptions { BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("void First()\n    {\n    }\n\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_MemberBlankLineCountOverridesPreservedBlankLinePolicy()
    {
        const string source = "class C{void First(){ }\n\n\nvoid Second(){ }}";
        var options = new FormatOptions
        {
            BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne,
            BlankLinesBetweenMembers = 2
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("void First()\n    {\n    }\n\n\n    void Second()", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_AddsConfiguredBlankLinesBetweenMembers()
    {
        const string source = "class C{void A(){}void B(){}}";
        FormatResult result = CSharpFormatter.Format(source, new FormatOptions { BlankLinesBetweenMembers = 1 });

        Assert.Contains("void A()\n    {\n    }\n\n    void B()", result.Text);
    }

    [Fact]
    public void Format_ControlsSpacesWithinAttributes()
    {
        const string source = "[Obsolete] class C{}";
        FormatResult compact = CSharpFormatter.Format(source);
        FormatResult spaced = CSharpFormatter.Format(source, new FormatOptions { SpacesWithinAttributes = true });

        Assert.Contains("[Obsolete]", compact.Text);
        Assert.Contains("[ Obsolete ]", spaced.Text);
    }

    [Fact]
    public void Format_ControlsSpacesWithinBrackets()
    {
        const string source = "class C{void M(){var value=array[index];}}";
        FormatResult compact = CSharpFormatter.Format(source);
        FormatResult spaced = CSharpFormatter.Format(source, new FormatOptions { SpacesWithinBrackets = true });

        Assert.Contains("array[index]", compact.Text);
        Assert.Contains("array[ index ]", spaced.Text);
    }

    [Fact]
    public void Format_ControlsSpacesWithinParentheses()
    {
        const string source = "class C{void M(){Call(value);}}";
        FormatResult compact = CSharpFormatter.Format(source);
        FormatResult spaced = CSharpFormatter.Format(source, new FormatOptions { SpacesWithinParentheses = true });

        Assert.Contains("Call(value)", compact.Text);
        Assert.Contains("Call( value )", spaced.Text);
    }

    [Fact]
    public void Format_ControlsSpacingAfterCasts()
    {
        const string source = "class C{void M(){var value=(int)input;}}";
        FormatResult compact = CSharpFormatter.Format(source);
        FormatResult spaced = CSharpFormatter.Format(source, new FormatOptions { SpaceAfterCast = true });

        Assert.Contains("(int)input", compact.Text);
        Assert.Contains("(int) input", spaced.Text);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(1, true)]
    public void Format_IndentsDelegateDeclarationContinuation(int? assignmentContinuation, bool useTabs)
    {
        const string source = "class C{public delegate ValueTask<ChatConversationHistory>\nAgentConversationHistoryResolver(\nstring sessionId,string agentId,ChatRequest template,\nCancellationToken cancel);}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = assignmentContinuation,
            UseTabs = useTabs
        };
        string indent = useTabs ? "\t" : "    ";

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(
            indent + "public delegate ValueTask<ChatConversationHistory>\n"
                + indent + indent + "AgentConversationHistoryResolver(\n"
                + indent + indent + indent + "string sessionId, string agentId, ChatRequest template,\n"
                + indent + indent + indent + "CancellationToken cancel);",
            result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(1, true)]
    public void Format_IndentsWrappedFieldDeclarationContinuation(int? assignmentContinuation, bool useTabs)
    {
        const string source = "class C{private readonly AgentRuntimeContextSnapshotResolver?\nruntimeContextResolver;}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = assignmentContinuation,
            UseTabs = useTabs
        };
        string indent = useTabs ? "\t" : "    ";

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(
            indent + "private readonly AgentRuntimeContextSnapshotResolver?\n"
                + indent + indent + "runtimeContextResolver;",
            result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_DoesNotAddDeclarationIndentWhenNamesStayOnTheLine()
    {
        const string source = "class C{public delegate Type Resolver(\nstring value);private Type field;}";
        var options = new FormatOptions { LineWidth = 80 };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    public delegate Type Resolver(\n        string value);", result.Text);
        Assert.Contains("    private Type field;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_DoesNotAddTypeIndentToSecondFieldDeclarator()
    {
        const string source = "class C{private Type first,\nsecond;}";
        var options = new FormatOptions { LineWidth = 80 };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    private Type first,\n    second;", result.Text);
        Assert.DoesNotContain("    private Type first,\n        second;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsCommentsBetweenDeclarationTypeAndName()
    {
        const string source = "class C{Type\n/* field note */\nfield;public delegate R\n/* delegate note */\nD(string value);}";
        var options = new FormatOptions { LineWidth = 80 };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    Type\n        /* field note */\n        field;", result.Text);
        Assert.Contains("    public delegate R\n        /* delegate note */\n        D(string value);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsDeclarationContinuationsWithTabsAndCrLf()
    {
        const string source = "class C{public delegate Type\nResolver(\nstring value);private Type\nfield;}";
        var options = new FormatOptions
        {
            NewLine = "\r\n",
            UseTabs = true
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("\tpublic delegate Type\r\n\t\tResolver(\r\n\t\t\tstring value);", result.Text);
        Assert.Contains("\tprivate Type\r\n\t\tfield;", result.Text);
        Assert.DoesNotContain("\n", result.Text.Replace("\r\n", string.Empty, StringComparison.Ordinal));
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsConstructorDeclarationParametersAfterBreaks()
    {
        const string source = "class C{public C(FirstType first,\nSecondType second){}}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { Parameters = ListWrapStyle.Preserve }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    public C(FirstType first,\n        SecondType second)", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_CombinesDeclarationAndAssignmentContinuations()
    {
        const string source = "class C{private Type\nfield =\nCreate();void M(){Type\nvalue =\nCreate();}}";
        var options = new FormatOptions
        {
            AssignmentContinuationIndent = 1,
            SimpleBlocks = SimpleBlockStyle.MultiLine
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    private Type\n        field =\n        Create();", result.Text);
        Assert.Contains("        Type\n            value =\n            Create();", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsReportedConstructorArgumentWithExistingMultilineBody()
    {
        const string source = "class C{\n    void M()\n    {\n        currentContext = new AgentContextSnapshot(++contextVersion,\nrequest);\n    }\n}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = 1
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        currentContext = new AgentContextSnapshot(++contextVersion,\n            request);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsConstructorArgumentWhenAssignmentRhsAlsoWraps()
    {
        const string source = "class C{\n    void M()\n    {\n        currentContext =\n            new AgentContextSnapshot(++contextVersion,\nrequest);\n    }\n}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = 1
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        currentContext =\n            new AgentContextSnapshot(++contextVersion,\n                request);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Format_IndentsReportedConstructorArgumentIndependentOfAssignmentLevel(int? assignmentContinuation)
    {
        const string source = "class C{\n    void M()\n    {\n        currentContext = new AgentContextSnapshot(++contextVersion,\nrequest);\n    }\n}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = assignmentContinuation
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        currentContext = new AgentContextSnapshot(++contextVersion,\n            request);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsReportedConstructorArgumentFromParsedConfiguration()
    {
        const string configText = "{ \"version\": 1, \"format\": { \"lineWidth\": 80, \"indentation\": { \"assignmentContinuation\": 1 }, \"wrapping\": { \"arguments\": \"preserve\" } } }";
        const string source = "class C{\n    void M()\n    {\n        currentContext = new AgentContextSnapshot(++contextVersion,\nrequest);\n    }\n}";
        FormatConfigResult config = FormatConfigParser.Parse(configText, strict: true);

        Assert.True(config.IsValid, config.Error);
        FormatResult result = CSharpFormatter.Format(source, config.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        currentContext = new AgentContextSnapshot(++contextVersion,\n            request);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, config.Options).Text);
    }

    [Fact]
    public void Format_IndentsAllReportedContinuationsWithFullConfiguration()
    {
        const string configText = "{ \"version\": 1, \"format\": { \"indentation\": { \"style\": \"Space\", \"size\": 4, \"tabWidth\": 4, \"assignmentContinuation\": 1 }, \"lineWidth\": 80, \"wrapping\": { \"arguments\": \"WrapWhenNeeded\", \"parameters\": \"WrapWhenNeeded\", \"newExpressions\": \"WrapWhenNeeded\", \"assignments\": \"WrapWhenNeeded\", \"widths\": { \"assignments\": 60 } } } }";
        const string source = "class C{public delegate ValueTask<ChatConversationHistory>\nAgentConversationHistoryResolver(\nstring sessionId,string agentId,ChatRequest template,\nCancellationToken cancel);private readonly AgentRuntimeContextSnapshotResolver?\nruntimeContextResolver;void M(){this.compactionOptions = compactionOptions ??\nnew ContextCompactionOptions();currentContext = new AgentContextSnapshot(++contextVersion,\nrequest);}}";
        FormatConfigResult config = FormatConfigParser.Parse(configText, strict: true);

        Assert.True(config.IsValid, config.Error);
        FormatResult result = CSharpFormatter.Format(source, config.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("    public delegate ValueTask<ChatConversationHistory>\n        AgentConversationHistoryResolver(\n            string sessionId, string agentId, ChatRequest template,\n            CancellationToken cancel);", result.Text);
        Assert.Contains("    private readonly AgentRuntimeContextSnapshotResolver?\n        runtimeContextResolver;", result.Text);
        Assert.Contains("        this.compactionOptions = compactionOptions ??\n            new ContextCompactionOptions();", result.Text);
        Assert.Contains("        currentContext = new AgentContextSnapshot(++contextVersion,\n            request);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, config.Options).Text);
    }

    [Fact]
    public void Format_IndentsAutomaticallyWrappedConstructorArguments()
    {
        const string source = "class C{void M(){currentContext = new AgentContextSnapshot(++contextVersion,requestObjectWithLongName);}}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = 1,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(
            "        currentContext = new AgentContextSnapshot(\n"
                + "            ++contextVersion,\n"
                + "            requestObjectWithLongName\n"
                + "        );",
            result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsWrappedConstructorArgumentContinuation()
    {
        const string source = "class C{void M(){currentContext = new AgentContextSnapshot(++contextVersion,\nrequest);}}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = 1,
            SimpleBlocks = SimpleBlockStyle.MultiLine
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        currentContext = new AgentContextSnapshot(++contextVersion,\n            request);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsWrappedInvocationArgumentContinuation()
    {
        const string source = "class C{void M(){Call(first,\nsecond);}}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = 1,
            SimpleBlocks = SimpleBlockStyle.MultiLine
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        Call(first,\n            second);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(ListWrapStyle.Preserve)]
    [InlineData(ListWrapStyle.WrapWhenNeeded)]
    [InlineData(ListWrapStyle.OnePerLine)]
    public void Format_IndentsSeparatedArgumentsForEveryListWrapStyle(ListWrapStyle style)
    {
        const string source = "class C{void M(){Call(first,\nsecond);}}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            AssignmentContinuationIndent = 1,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { Arguments = style }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        if (style == ListWrapStyle.OnePerLine)
        {
            Assert.Contains("        Call(\n            first,\n            second", result.Text);
        }
        else
        {
            Assert.Contains("        Call(first,\n            second);", result.Text);
        }
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsLongInvocationArgumentsWithContinuationIndent()
    {
        const string source = "class C{void M(){Call(firstArgumentName,secondArgumentName,thirdArgumentName);}}";
        var options = new FormatOptions
        {
            LineWidth = 60,
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("\n            firstArgumentName,\n            secondArgumentName,\n            thirdArgumentName", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_UsesConfiguredLineEndingForArgumentContinuation()
    {
        const string source = "class C{void M(){Call(first,\nsecond);}}";
        var options = new FormatOptions
        {
            NewLine = "\r\n",
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Wrapping = new WrappingOptions { Arguments = ListWrapStyle.Preserve }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        Call(first,\r\n            second);", result.Text);
        Assert.DoesNotContain("\n", result.Text.Replace("\r\n", string.Empty, StringComparison.Ordinal));
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_UsesParsedContinuationConfigurationForLists()
    {
        const string configText = "{ \"version\": 1, \"format\": { \"lineWidth\": 80, \"indentation\": { \"assignmentContinuation\": 1 }, \"blocks\": { \"simpleBlocks\": \"multiLine\" }, \"wrapping\": { \"arguments\": \"wrapWhenNeeded\" } } }";
        const string source = "class C{void M(){Call(first,\nsecond);}}";
        FormatConfigResult config = FormatConfigParser.Parse(configText, strict: true);

        Assert.True(config.IsValid, config.Error);
        FormatResult result = CSharpFormatter.Format(source, config.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("        Call(first,\n            second);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, config.Options).Text);
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(1, 12)]
    [InlineData(2, 16)]
    public void Format_UsesConfiguredContinuationIndentForVariableInitializers(int levels, int spaces)
    {
        const string source = "class C{void M(){string json =\nJsonSerializer.Serialize(request,JsonSerializerOptions.Web);}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            AssignmentContinuationIndent = levels
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("string json =\n" + new string(' ', spaces) + "JsonSerializer.Serialize(request, JsonSerializerOptions.Web);", result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(0, "        new ChatConversationHistory(template.Messages);")]
    [InlineData(1, "            new ChatConversationHistory(template.Messages);")]
    [InlineData(2, "                new ChatConversationHistory(template.Messages);")]
    public void Format_IndentsNullCoalescingAssignmentContinuation(int levels, string expectedLine)
    {
        const string source = "class C{void M(){var history=initialHistory??\nnew ChatConversationHistory(template.Messages);}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            AssignmentContinuationIndent = levels,
            Wrapping = new WrappingOptions { Assignments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(expectedLine, result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_DoesNotApplyAssignmentContinuationToReturnExpressions()
    {
        const string source = "class C{object M(object value){return value??\nfallback;}}";
        var options = new FormatOptions
        {
            AssignmentContinuationIndent = 2,
            Wrapping = new WrappingOptions { Assignments = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("return value ??\n        fallback;", result.Text);
        Assert.DoesNotContain("return value ??\n                fallback;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsNullCoalescingAssignmentFromParsedConfiguration()
    {
        const string configText = "{ \"version\": 1, \"format\": { \"indentation\": { \"assignmentContinuation\": 1 }, \"wrapping\": { \"assignments\": \"onePerLine\" } } }";
        FormatConfigResult config = FormatConfigParser.Parse(configText, strict: true);
        const string source = "class C{void M(){var history=initialHistory??\nnew ChatConversationHistory(template.Messages);}}";

        Assert.True(config.IsValid, config.Error);
        FormatResult result = CSharpFormatter.Format(source, config.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("initialHistory ??\n            new ChatConversationHistory", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, config.Options).Text);
    }

    [Fact]
    public void Format_AssignmentContinuationDefaultsToLegacyIndentation()
    {
        const string source = "class C{void M(){string json =\nJsonSerializer.Serialize(request,JsonSerializerOptions.Web);}}";
        var options = new FormatOptions { SimpleBlocks = SimpleBlockStyle.MultiLine };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("string json =\n        JsonSerializer.Serialize(request, JsonSerializerOptions.Web);", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_UsesConfiguredContinuationIndentForAssignmentExpressions()
    {
        const string source = "class C{void M(){string result;result =\nCalculate(first,second);}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            AssignmentContinuationIndent = 1
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("result =\n            Calculate(first, second);", result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    public void Format_UsesAssignmentContinuationForWrappedDeconstructionOperator(
        int? configuredLevel,
        int expectedContinuationLevels)
    {
        const string source = "class C\n{\n    void M()\n    {\n        var (kind, text, index, id, name, arguments, reason, usage) = item;\n    }\n}";
        string continuationSetting = configuredLevel.HasValue
            ? $", \"assignmentContinuation\": {configuredLevel.Value}"
            : string.Empty;
        string configText = "{ \"version\": 1, \"format\": { \"indentation\": { \"size\": 4" + continuationSetting
            + " }, \"wrapping\": { \"assignments\": \"wrapWhenNeeded\", \"widths\": { \"assignments\": 60 } } } }";
        FormatConfigResult config = FormatConfigParser.Parse(configText, strict: true);

        Assert.True(config.IsValid, config.Error);
        FormatResult result = CSharpFormatter.Format(source, config.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(
            "        var (kind, text, index, id, name, arguments, reason, usage)\n"
                + new string(' ', 8 + expectedContinuationLevels * 4)
                + "= item;",
            result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, config.Options).Text);
    }

    [Fact]
    public void Format_IndentsNestedContinuationsFromPublicConfiguration()
    {
        const string configText = """
            {
              "version": 1,
              "format": {
                "indentation": { "size": 4, "assignmentContinuation": 2 },
                "blocks": { "simpleEmbeddedStatements": "nextLine" },
                "wrapping": {
                  "arguments": "wrapWhenNeeded",
                  "lambdaBodies": "wrapWhenNeeded",
                  "conditionalExpressions": "wrapWhenNeeded",
                  "widths": { "arguments": 60, "lambdaBodies": 60, "conditionalExpressions": 60 }
                }
              }
            }
            """;
        const string source = """
            class C{async Task M(bool confirm,Exception failure,Task steps){
            if(confirm)
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await steps.MoveNextAsync());
            else
            Assert.Same(failure,
            await Assert.ThrowsAsync<IOException>(async () =>
            await steps.MoveNextAsync()));
            string[] expected = confirm
            ? ["first", "last", "same"]
            : ["first", "same", "last", "same"];
            string json =
            JsonSerializer.Serialize(request);
            }}
            """;
        FormatConfigResult config = FormatConfigParser.Parse(configText, strict: true);

        Assert.True(config.IsValid, config.Error);
        FormatResult result = CSharpFormatter.Format(source, config.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(JoinLines(
            "await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>",
            "                await steps.MoveNextAsync());"), result.Text);
        Assert.Contains(JoinLines(
            "Assert.Same(failure,",
            "                await Assert.ThrowsAsync<IOException>(async () =>",
            "                    await steps.MoveNextAsync()));"), result.Text);
        Assert.Contains(JoinLines(
            "string[] expected = confirm",
            "            ? [\"first\", \"last\", \"same\"]",
            "            : [\"first\", \"same\", \"last\", \"same\"];"), result.Text);
        Assert.Contains(JoinLines(
            "string json =",
            "                JsonSerializer.Serialize(request);"), result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => token.Text).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, config.Options).Text);
    }

    [Fact]
    public void Format_WrapsLongAssignmentsByLineWidth()
    {
        const string source = "class C{void M(){result=first+second+third;}}";
        var options = new FormatOptions
        {
            LineWidth = 30,
            Wrapping = new WrappingOptions { Assignments = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("result\n", result.Text);
        Assert.Contains("= first", result.Text);
    }

    [Fact]
    public void Format_WrapsLongConditionalExpressionsByLineWidth()
    {
        const string source = "class C{void M(){var value=condition?first:second;}}";
        var options = new FormatOptions
        {
            LineWidth = 35,
            Wrapping = new WrappingOptions { ConditionalExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("condition\n", result.Text);
        Assert.Contains("? first", result.Text);
        Assert.Contains(": second", result.Text);
    }

    [Fact]
    public void Format_WrapsSwitchExpressionArmsOnSeparateLines()
    {
        const string source = "class C{void M(){var value=code switch{1=>first,2=>second,_=>third};}}";
        var options = new FormatOptions
        {
            LineWidth = 35,
            Wrapping = new WrappingOptions { SwitchExpressions = ListWrapStyle.WrapWhenNeeded }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("switch {", result.Text);
        Assert.Contains("1 => first,\n", result.Text);
        Assert.Contains("2 => second,\n", result.Text);
    }

    [Fact]
    public void Format_WrapsLongBinaryExpressionsByLineWidth()
    {
        const string source = "class C{void M(){var value=alpha+beta+gamma+delta;}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 35,
            Wrapping = new WrappingOptions { BinaryExpressions = ListWrapStyle.WrapWhenNeeded }
        };
        var wideOptions = narrowOptions with { LineWidth = 80 };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, wideOptions);

        Assert.Contains("alpha\n", narrow.Text);
        Assert.Contains("+ beta", narrow.Text);
        Assert.Contains("alpha + beta + gamma + delta", wide.Text);
    }

    [Fact]
    public void Format_WrapsEachConfiguredControlHeaderIndependently()
    {
        (ControlHeaderKind Kind, string Source, string Header, string FirstPart)[] samples =
        [
            (ControlHeaderKind.If, "if (firstCondition && secondCondition) Work();", "if (\n", "firstCondition"),
            (ControlHeaderKind.For, "for (var index = 0; index < count; index++) Work();", "for (\n", "var index"),
            (ControlHeaderKind.Foreach, "foreach (var item in values) Work(item);", "foreach (\n", "var item"),
            (ControlHeaderKind.Foreach, "foreach (var (first, second) in values) Work(first);", "foreach (\n", "var (first, second)"),
            (ControlHeaderKind.While, "while (firstCondition && secondCondition) Work();", "while (\n", "firstCondition"),
            (ControlHeaderKind.DoWhile, "do Work(); while (firstCondition && secondCondition);", "while (\n", "firstCondition"),
            (ControlHeaderKind.Switch, "switch (choice) { default: break; }", "switch (\n", "choice"),
            (ControlHeaderKind.Catch, "try { Work(); } catch (System.Exception error) { Work(); }", "catch (\n", "System.Exception"),
            (ControlHeaderKind.Using, "using (var resource = GetResource()) { Work(); }", "using (\n", "var resource"),
            (ControlHeaderKind.Lock, "lock (gate) { Work(); }", "lock (\n", "gate"),
            (ControlHeaderKind.Fixed, "fixed (int* pointer = null) { Work(); }", "fixed (\n", "int* pointer")
        ];

        foreach ((ControlHeaderKind kind, string source, string header, string firstPart) in samples)
        {
            var options = new FormatOptions
            {
                Wrapping = new WrappingOptions
                {
                    ControlHeaders = ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions>.Empty
                        .Add(kind, new ControlHeaderWrappingOptions { Style = ListWrapStyle.OnePerLine })
                }
            };

            FormatResult result = CSharpFormatter.Format(source, options);

            Assert.False(result.HasSyntaxErrors);
            Assert.Contains(header, result.Text);
            Assert.Contains(firstPart, result.Text);
            if (kind == ControlHeaderKind.Foreach)
            {
                Assert.Contains(firstPart + "\n    in values", result.Text);
            }
            else if (kind == ControlHeaderKind.For)
            {
                Assert.Contains("var index = 0;\n    index\n    < count;\n    index++", result.Text);
            }

            Assert.Equal(
                Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                    .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray(),
                Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                    .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray());
            Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
        }
    }

    [Theory]
    [InlineData(ControlHeaderAlignment.Indent, 4)]
    [InlineData(ControlHeaderAlignment.BeforeOpenParen, 8)]
    [InlineData(ControlHeaderAlignment.AfterOpenParen, 9)]
    public void Format_AlignsControlHeaderWrapsByConfiguredAnchor(ControlHeaderAlignment alignment, int expectedColumns)
    {
        const string source = "foreach (var item in values) Work(item);";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                ControlHeaders = ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions>.Empty
                    .Add(ControlHeaderKind.Foreach, new ControlHeaderWrappingOptions
                    {
                        Style = ListWrapStyle.OnePerLine,
                        Alignment = alignment
                    })
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("foreach (\n" + new string(' ', expectedColumns) + "var item", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(ControlHeaderAlignment.BeforeOpenParen, 0)]
    [InlineData(ControlHeaderAlignment.AfterOpenParen, 1)]
    public void Format_AlignsControlHeadersWithNormalizedOpeningParenColumn(
        ControlHeaderAlignment alignment,
        int columnOffset)
    {
        const string source = "class C {\nvoid M() {\nif (firstCondition && secondCondition) Work();\n}\n}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                ControlHeaders = ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions>.Empty
                    .Add(ControlHeaderKind.If, new ControlHeaderWrappingOptions
                    {
                        Style = ListWrapStyle.OnePerLine,
                        Alignment = alignment
                    })
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);
        string headerLine = result.Text.Split('\n').Single(line => line.Contains("if (", StringComparison.Ordinal));
        string conditionLine = result.Text.Split('\n').Single(line => line.Contains("firstCondition", StringComparison.Ordinal));
        int openParenColumn = headerLine.IndexOf('(');
        int conditionColumn = conditionLine.IndexOf("firstCondition", StringComparison.Ordinal);

        Assert.True(openParenColumn >= 0);
        Assert.Equal(openParenColumn + columnOffset, conditionColumn);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsPatternOperatorsInsideConfiguredControlHeaders()
    {
        const string source = "if (value is > 0 and < 100 or 999) Work();";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                ControlHeaders = ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions>.Empty
                    .Add(ControlHeaderKind.If, new ControlHeaderWrappingOptions { Style = ListWrapStyle.OnePerLine })
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("> 0\n    and < 100", result.Text);
        Assert.Contains("< 100\n    or 999", result.Text);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Format_UsesConfiguredControlHeaderIndentationLevels(int indentation)
    {
        const string source = "if (firstCondition && secondCondition) Work();";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                ControlHeaders = ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions>.Empty
                    .Add(ControlHeaderKind.If, new ControlHeaderWrappingOptions
                    {
                        Style = ListWrapStyle.OnePerLine,
                        Alignment = ControlHeaderAlignment.Indent,
                        Indentation = indentation
                    })
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("if (\n" + new string(' ', indentation * options.IndentSize) + "firstCondition", result.Text);
        Assert.Contains("firstCondition\n" + new string(' ', indentation * options.IndentSize) + "&& secondCondition", result.Text);
    }

    [Fact]
    public void Format_WrapsControlHeaderConditionsOnlyWhenWidthIsExceeded()
    {
        const string source = "if (firstCondition && secondCondition) Work();";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 28,
            Wrapping = new WrappingOptions
            {
                ControlHeaders = ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions>.Empty
                    .Add(ControlHeaderKind.If, new ControlHeaderWrappingOptions
                    {
                        Style = ListWrapStyle.WrapWhenNeeded,
                        Alignment = ControlHeaderAlignment.AfterOpenParen
                    })
            }
        };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, narrowOptions with { LineWidth = 120 });

        Assert.Contains("if (\n    firstCondition", narrow.Text);
        Assert.Contains("firstCondition\n    && secondCondition", narrow.Text);
        Assert.Contains("if (firstCondition && secondCondition)", wide.Text);
    }

    [Fact]
    public void Format_UsesOneIndentLevelForPreservedControlHeaderBreaksByDefault()
    {
        const string source = "if (firstCondition &&\nsecondCondition) Work();";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.Contains("&&\n    secondCondition", result.Text);
    }

    [Fact]
    public void Format_WrapsBinaryExpressionsOneOperatorPerLine()
    {
        const string source = "class C{void M(){var value=alpha+beta+gamma;}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { BinaryExpressions = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("alpha\n", result.Text);
        Assert.Contains("+ beta\n", result.Text);
        Assert.Contains("+ gamma", result.Text);
    }

    [Fact]
    public void Format_AlignsNestedFluentCallsInsideWrappedLambdaBodies()
    {
        const string source = "class C{async Task M(){\nawait Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>\nawait Runner(model, requests: recorder)\n.RunAsync(sessionId, \"agent-test\", 1, Request(), 2, stop.Token)\n.ToListAsync());\n}}";
        var options = new FormatOptions
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Arguments, 60)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(
            "await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>\n"
                + "            await Runner(model, requests: recorder)\n"
                + "                .RunAsync(\n"
                + "                    sessionId,\n"
                + "                    \"agent-test\",\n"
                + "                    1,\n"
                + "                    Request(),\n"
                + "                    2,\n"
                + "                    stop.Token\n"
                + "                )\n"
                + "                .ToListAsync());",
            result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_IndentsConditionalBranchesOneLevelInsideWrappedArrayElements()
    {
        const string source = "class C{void M(int dispatches,Event[] events){Assert.Equal(new[]{ModelRequestStatus.Starting,dispatches==0?ModelRequestStatus.Interrupted:ModelRequestStatus.Completed},events);}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                ArrayInitializer = ListWrapStyle.WrapWhenNeeded,
                ConditionalExpressions = ListWrapStyle.WrapWhenNeeded,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.ArrayInitializer, 55)
                    .Add(WrappingCategory.ConditionalExpressions, 55)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains(
            "ModelRequestStatus.Starting,\n            dispatches == 0\n                ? ModelRequestStatus.Interrupted\n                : ModelRequestStatus.Completed",
            result.Text);
        Assert.Equal(
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray(),
            Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(result.Text).GetRoot()
                .DescendantTokens().Select(token => (token.RawKind, token.Text)).ToArray());
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_WrapsLongFluentChainsByLineWidth()
    {
        const string source = "class C{void M(){service.Start().Then().Finish();}}";
        var narrowOptions = new FormatOptions
        {
            LineWidth = 35,
            Wrapping = new WrappingOptions { FluentCalls = ListWrapStyle.WrapWhenNeeded }
        };
        var wideOptions = narrowOptions with { LineWidth = 80 };

        FormatResult narrow = CSharpFormatter.Format(source, narrowOptions);
        FormatResult wide = CSharpFormatter.Format(source, wideOptions);

        Assert.Contains("Start()\n", narrow.Text);
        Assert.Contains(".Then()", narrow.Text);
        Assert.Contains("service.Start().Then().Finish()", wide.Text);
    }

    [Fact]
    public void Format_WrapsFluentCallsOnePerLine()
    {
        const string source = "class C{void M(){service.Start().Then().Finish();}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { FluentCalls = ListWrapStyle.OnePerLine }
        };

        FormatResult chain = CSharpFormatter.Format(source, options);
        FormatResult singleCall = CSharpFormatter.Format("class C{void M(){service.Start();}}", options);

        Assert.Contains("Start()\n", chain.Text);
        Assert.Contains(".Then()\n", chain.Text);
        Assert.Contains(".Finish()", chain.Text);
        Assert.Contains("service.Start()", singleCall.Text);
    }

    [Fact]
    public void Format_WrapsInitializerElementsOnSeparateLines()
    {
        const string source = "class C{void M(){var value=new Item{A=1,B=2};}}";
        var options = new FormatOptions
        {
            SimpleBlocks = SimpleBlockStyle.MultiLine,
            Braces = new BraceOptions { Initializers = BracePlacement.SameLine },
            Wrapping = new WrappingOptions { ObjectInitializer = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("new Item {\n            A = 1,\n            B = 2\n        }", result.Text);
    }

    [Fact]
    public void Format_WrapsCollectionExpressionElementsOnSeparateLines()
    {
        const string source = "class C{int[] M(){return [1,2,3];}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions
            {
                CollectionInitializer = ListWrapStyle.Preserve,
                CollectionExpressions = ListWrapStyle.OnePerLine
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("return [\n            1,\n            2,\n            3\n        ];", result.Text);
    }

    [Fact]
    public void Format_LeavesEmptyCollectionExpressionsCompactInOnePerLineMode()
    {
        const string source = "using System.Collections.Generic;\nnamespace Survey;\nclass C{List<string> empty=[];List<string> values=[\"first\",\"second\"]; }\n";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { CollectionExpressions = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("List<string> empty = [];", result.Text);
        Assert.Contains("List<string> values = [\n        \"first\",\n        \"second\"\n    ];", result.Text);
        Assert.StartsWith("using System.Collections.Generic;\nnamespace Survey;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Theory]
    [InlineData(ListWrapStyle.Preserve)]
    [InlineData(ListWrapStyle.OnePerLine)]
    [InlineData(ListWrapStyle.WrapWhenNeeded)]
    public void Format_LeavesEmptyCollectionExpressionsCompactInEveryWrappingMode(ListWrapStyle wrapStyle)
    {
        const string source = "class C{int[] values=[];}";
        var options = new FormatOptions
        {
            LineWidth = 1,
            Wrapping = new WrappingOptions { CollectionExpressions = wrapStyle }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("int[] values = [];", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_UsesCollectionInitializerStyleWhenExpressionStyleIsOmitted()
    {
        const string source = "class C{int[] M(){return [1,2,3];}}";
        var options = new FormatOptions
        {
            Wrapping = new WrappingOptions { CollectionInitializer = ListWrapStyle.OnePerLine }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("return [\n            1,\n            2,\n            3\n        ];", result.Text);
    }

    [Fact]
    public void Format_LeavesInvalidSyntaxUnchanged()
    {
        const string source = "class C{void M( {";

        FormatResult result = CSharpFormatter.Format(source);

        Assert.True(result.HasSyntaxErrors);
        Assert.False(result.HasChanges);
        Assert.Equal(source, result.Text);
    }

    [Fact]
    public void Format_RemovesTrailingLineEndingsWhenDisabled()
    {
        FormatResult result = CSharpFormatter.Format("class C{}\n", new FormatOptions { FinalNewline = false });

        Assert.Contains("class C\n{\n}", result.Text);
        Assert.False(result.Text.EndsWith('\n'));
        Assert.False(result.Text.EndsWith('\r'));
    }

    [Fact]
    public void Format_ControlsFinalNewline()
    {
        FormatResult withNewline = CSharpFormatter.Format("class C{}", new FormatOptions { FinalNewline = true });
        FormatResult withoutNewline = CSharpFormatter.Format("class C{}", new FormatOptions { FinalNewline = false });

        Assert.EndsWith("\n", withNewline.Text);
        Assert.False(withoutNewline.Text.EndsWith('\n'));
        Assert.True(withoutNewline.HasChanges);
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

    [Fact]
    public void Format_PreservesSourceLineEndingForInsertedBreaks()
    {
        const string source = "class C{void M(){int value=1;}}\r\n";
        var options = new FormatOptions { SimpleBlocks = SimpleBlockStyle.MultiLine };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("\r\n    void M()", result.Text);
        Assert.Contains("\r\n        int value = 1;", result.Text);
        Assert.DoesNotContain("\n", result.Text.Replace("\r\n", string.Empty, StringComparison.Ordinal));
        Assert.EndsWith("\r\n", result.Text);
    }

    [Fact]
    public void Parse_InheritsParentOptionsUntilRootMarker()
    {
        FormatConfigResult parent = FormatConfigParser.Parse(
            "{ \"version\": 1, \"format\": { \"lineWidth\": 72, \"indentation\": { \"size\": 2 }, \"newLines\": { \"beforeElse\": true } } }");
        FormatConfigResult child = FormatConfigParser.Parse(
            "{ \"version\": 1, \"root\": true, \"format\": { \"finalNewline\": false, \"newLines\": { \"beforeCatch\": false } } }",
            defaults: parent.Options);

        Assert.True(parent.IsValid);
        Assert.True(child.IsValid);
        Assert.Equal(72, child.Options!.LineWidth);
        Assert.Equal(2, child.Options.IndentSize);
        Assert.False(child.Options.FinalNewline);
        Assert.Equal<bool?>(true, child.Options.NewLineBeforeElse);
        Assert.Equal<bool?>(false, child.Options.NewLineBeforeCatch);
        Assert.Equal<bool?>(true, child.Options.NewLineBeforeFinally);
        Assert.True(child.StopsInheritance);
    }

    [Fact]
    public void Parse_ReadsJsoncAndSupportedFormatOptions()
    {
        const string text = """
            {
              // Project formatting defaults.
              "version": 1,
              "root": true,
              "files": { "include": ["src/**/*.cs"], "exclude": ["src/Generated/**"] },
              "overrides": [{ "include": ["src/Generated/**"], "format": { "enabled": false } }],
              "format": {
                "indentation": { "style": "tab", "size": 2, "tabWidth": 8, "assignmentContinuation": 2 },
                "lineEnding": "preserve",
                "lineWidth": 72,
                "blankLinesBetweenMembers": 1,
                "blankLinePolicy": "preserveAtMostOne",
                "finalNewline": false,
                "newLines": { "beforeElse": true, "beforeCatch": false, "beforeFinally": true, "beforeWhile": false, "betweenQueryClauses": true },
                "spacing": { "spaceAfterComma": false, "spaceAfterCast": false, "binaryOperatorSpacing": "after", "spacesWithinParentheses": true, "spacesWithinBrackets": true, "spacesWithinAttributes": true, "spacesWithinGenericDelimiters": true, "spaceBeforeLineComment": false, "spaceAroundBlockComments": false },
                "braces": { "types": "nextLine", "methods": "sameLine", "lambdas": "nextLine", "anonymousMethods": "nextLine", "ifStatements": "nextLine", "loops": "sameLine", "switchStatements": "nextLine" },
                "blocks": { "simpleBlocks": "singleLine", "simpleEmbeddedStatements": "nextLine" },
                "wrapping": {
                  "arguments": "wrapWhenNeeded",
                  "elementArguments": "onePerLine",
                  "parameters": "preserve",
                  "baseTypes": "onePerLine",
                  "attributeArguments": "wrapWhenNeeded",
                  "attributeLists": "onePerLine",
                  "typeArguments": "wrapWhenNeeded",
                  "functionPointerParameters": "onePerLine",
                  "typeParameters": "onePerLine",
                  "typeConstraints": "wrapWhenNeeded",
                  "tupleExpressions": "wrapWhenNeeded",
                  "tupleTypes": "onePerLine",
                  "objectInitializer": "onePerLine",
                  "anonymousObjectInitializer": "wrapWhenNeeded",
                  "arrayInitializer": "wrapWhenNeeded",
                  "enumMembers": "onePerLine",
                  "collectionInitializer": "preserve",
                  "collectionExpressions": "onePerLine",
                  "fluentCalls": "wrapWhenNeeded",
                  "conditionalAccessCalls": "onePerLine",
                  "binaryExpressions": "wrapWhenNeeded",
                  "patterns": "onePerLine",
                  "propertyPatterns": "onePerLine",
                  "listPatterns": "wrapWhenNeeded",
                  "positionalPatterns": "onePerLine",
                  "rangeExpressions": "wrapWhenNeeded",
                  "parenthesizedExpressions": "onePerLine",
                  "lambdaBodies": "wrapWhenNeeded",
                  "expressionBodies": "onePerLine",
                  "castExpressions": "wrapWhenNeeded",
                  "awaitExpressions": "onePerLine",
                  "prefixUnaryExpressions": "wrapWhenNeeded",
                  "prefixKeywordExpressions": "onePerLine",
                  "throwExpressions": "wrapWhenNeeded",
                  "newExpressions": "onePerLine",
                  "stackAllocExpressions": "wrapWhenNeeded",
                  "defaultExpressions": "onePerLine",
                  "checkedExpressions": "wrapWhenNeeded",
                  "withExpressions": "onePerLine",
                  "asExpressions": "wrapWhenNeeded",
                  "isExpressions": "onePerLine",
                  "conditionalExpressions": "wrapWhenNeeded",
                  "switchExpressions": "onePerLine",
                  "assignments": "wrapWhenNeeded",
                  "assignmentBreakPreference": "preserveLeft",
                  "queryClauses": "onePerLine"
                }
              }
            }
            """;

        FormatConfigResult result = FormatConfigParser.Parse(
            text,
            defaults: new FormatOptions
            {
                IndentSize = 6,
                UseTabs = true,
                LineWidth = 120,
                SpaceAroundOperators = false
            });

        Assert.True(result.IsValid);
        Assert.True(result.StopsInheritance);
        Assert.True(FormatConfigParser.HasRootMarker(text));
        Assert.False(result.Options!.SpaceAroundOperators);
        Assert.Equal(["src/**/*.cs"], result.Files!.Include);
        Assert.Equal(["src/Generated/**"], result.Files.Exclude);
        Assert.Equal(["src/Generated/**"], result.Overrides![0].Include);
        Assert.False(result.Overrides[0].Enabled);
        Assert.True(result.Options!.UseTabs);
        Assert.Equal(2, result.Options.IndentSize);
        Assert.Equal(8, result.Options.TabWidth);
        Assert.Equal<int?>(2, result.Options.AssignmentContinuationIndent);
        Assert.Null(result.Options.NewLine);
        Assert.Equal(72, result.Options.LineWidth);
        Assert.Equal(1, result.Options.BlankLinesBetweenMembers);
        Assert.Equal(BlankLinePolicy.PreserveAtMostOne, result.Options.BlankLinePolicy);
        Assert.False(result.Options.FinalNewline);
        Assert.Equal<bool?>(true, result.Options.NewLineBeforeElse);
        Assert.Equal<bool?>(false, result.Options.NewLineBeforeCatch);
        Assert.Equal<bool?>(true, result.Options.NewLineBeforeFinally);
        Assert.Equal<bool?>(false, result.Options.NewLineBeforeWhile);
        Assert.Equal<bool?>(true, result.Options.NewLineBetweenQueryClauses);
        Assert.False(result.Options.SpaceAfterComma);
        Assert.False(result.Options.SpaceAfterCast);
        Assert.Equal(OperatorSpacingStyle.After, result.Options.BinaryOperatorSpacing);
        Assert.True(result.Options.SpacesWithinParentheses);
        Assert.True(result.Options.SpacesWithinBrackets);
        Assert.True(result.Options.SpacesWithinAttributes);
        Assert.False(result.Options.SpaceBeforeLineComment);
        Assert.False(result.Options.SpaceAroundBlockComments);
        Assert.Equal(BracePlacement.NextLine, result.Options.Braces.Types);
        Assert.Equal(BracePlacement.SameLine, result.Options.Braces.Methods);
        Assert.Equal(BracePlacement.NextLine, result.Options.Braces.Lambdas);
        Assert.Equal(BracePlacement.NextLine, result.Options.Braces.AnonymousMethods);
        Assert.Equal(BracePlacement.NextLine, result.Options.Braces.IfStatements);
        Assert.Equal(BracePlacement.SameLine, result.Options.Braces.Loops);
        Assert.Equal(BracePlacement.NextLine, result.Options.Braces.SwitchStatements);
        Assert.Equal(SimpleBlockStyle.SingleLine, result.Options.SimpleBlocks);
        Assert.Equal(SimpleEmbeddedStatementPlacement.NextLine, result.Options.SimpleEmbeddedStatements);
        Assert.True(result.Options.SpacesWithinGenericDelimiters);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.Arguments);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.ElementArguments);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.BaseTypes);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.AttributeArguments);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.AttributeLists);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.TypeArguments);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.FunctionPointerParameters);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.TypeParameters);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.TypeConstraints);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.TupleExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.TupleTypes);
        Assert.Equal(ListWrapStyle.Preserve, result.Options.Wrapping.Parameters);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.ObjectInitializer);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.AnonymousObjectInitializer);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.ArrayInitializer);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.EnumMembers);
        Assert.Equal(ListWrapStyle.Preserve, result.Options.Wrapping.CollectionInitializer);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.CollectionExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.FluentCalls);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.ConditionalAccessCalls);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.BinaryExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.Patterns);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.PropertyPatterns);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.ListPatterns);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.PositionalPatterns);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.RangeExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.ParenthesizedExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.LambdaBodies);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.ExpressionBodies);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.CastExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.AwaitExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.PrefixUnaryExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.PrefixKeywordExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.ThrowExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.NewExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.StackAllocExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.DefaultExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.CheckedExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.WithExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.AsExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.IsExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.ConditionalExpressions);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.SwitchExpressions);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, result.Options.Wrapping.Assignments);
        Assert.Equal(AssignmentBreakPreference.PreserveLeft, result.Options.Wrapping.AssignmentBreakPreference);
        Assert.Equal(ListWrapStyle.OnePerLine, result.Options.Wrapping.QueryClauses);
    }

    [Fact]
    public void ParseFile_AutodetectsJsoncTomlAndXml()
    {
        FormatConfigResult jsonc = FormatConfigFileParser.Parse(
            "project/.csformat",
            "{ \"version\": 1, \"format\": { \"lineWidth\": 81 } }");
        FormatConfigResult toml = FormatConfigFileParser.Parse(
            "project/.csformat.toml",
            "version = 1\n[format]\nlineWidth = 92\nfinalNewline = false\n");
        FormatConfigResult xml = FormatConfigFileParser.Parse(
            "project/.csformat.xml",
            "<csformat version=\"1\"><format><lineWidth>103</lineWidth><finalNewline>true</finalNewline></format></csformat>");

        Assert.True(jsonc.IsValid, jsonc.Error);
        Assert.Equal(81, jsonc.Options!.LineWidth);
        Assert.True(toml.IsValid, toml.Error);
        Assert.Equal(92, toml.Options!.LineWidth);
        Assert.False(toml.Options.FinalNewline);
        Assert.True(xml.IsValid, xml.Error);
        Assert.Equal(103, xml.Options!.LineWidth);
        Assert.True(xml.Options.FinalNewline);
    }

    [Fact]
    public void ParseFile_ReadsSingleXmlFilePatterns()
    {
        const string text = "<CsFormat Version=\"1\"><Files><Include>src/**/*.cs</Include><Exclude>src/Generated/**</Exclude></Files><Format><Wrapping><ClosingDelimiterOverrides><Override><Category>parameters</Category><Index>1</Index><Placement>sameLine</Placement></Override></ClosingDelimiterOverrides></Wrapping></Format></CsFormat>";

        FormatConfigResult result = FormatConfigFileParser.Parse("project/.csformat.xml", text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(["src/**/*.cs"], result.Files!.Include);
        Assert.Equal(["src/Generated/**"], result.Files.Exclude);
        Assert.Equal(
            ClosingDelimiterPlacement.SameLine,
            result.Options!.Wrapping.ClosingDelimiterOverrides[(WrappingCategory.Parameters, 1)]);
    }

    [Fact]
    public void ParseFile_ReadsMultilineTomlFilePatterns()
    {
        const string text = """
            version = 1
            root = true
            [files]
            include = [
                "src/**/*.cs",
                "src/**/*.csx",
            ]
            exclude = [
                "src/Generated/**"
            ]
            """;

        FormatConfigResult result = FormatConfigFileParser.Parse("project/.csformat.toml", text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.True(result.StopsInheritance);
        Assert.Equal(["src/**/*.cs", "src/**/*.csx"], result.Files!.Include);
        Assert.Equal(["src/Generated/**"], result.Files.Exclude);
    }

    [Theory]
    [InlineData(".csformat", "{ \"version\": 1, \"overrides\": [{ \"include\": [\"**/*.g.cs\"], \"format\": { \"enabled\": false } }] }")]
    [InlineData(".csformat.toml", "version = 1\n[[overrides]]\ninclude = [\"**/*.g.cs\"]\nformat = { enabled = false }\n")]
    [InlineData(".csformat.toml", "version = 1\n[[overrides]]\ninclude = [\"**/*.g.cs\"]\n[overrides.format]\nenabled = false\n")]
    [InlineData(".csformat.xml", "<CsFormat Version=\"1\"><Overrides><Include>**/*.g.cs</Include><Format><Enabled>false</Enabled></Format></Overrides></CsFormat>")]
    public void ParseFile_ReadsSingleFileOverrideAcrossFormats(string path, string text)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse("project/" + path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Single(result.Overrides!);
        Assert.Equal(["**/*.g.cs"], result.Overrides[0].Include);
        Assert.False(result.Overrides[0].Enabled);
    }

    [Theory]
    [InlineData(".csformat", "{ \"version\": 1, \"root\": true, \"format\": { \"indentation\": { \"size\": 2 } } }")]
    [InlineData(".csformat.toml", "version = 1\nroot = true\n[format.indentation]\nsize = 2\n")]
    [InlineData(".csformat.xml", "<CsFormat Version=\"1\" Root=\"true\"><Format><Indentation><Size>2</Size></Indentation></Format></CsFormat>")]
    public void ParseFile_PreservesDefaultsAcrossFormatsWithRootMarker(string path, string text)
    {
        var defaults = new FormatOptions { IndentSize = 6, LineWidth = 120, FinalNewline = false };

        FormatConfigResult result = FormatConfigFileParser.Parse("project/" + path, text, strict: true, defaults);

        Assert.True(result.IsValid, result.Error);
        Assert.True(result.StopsInheritance);
        Assert.Equal(2, result.Options!.IndentSize);
        Assert.Equal(120, result.Options.LineWidth);
        Assert.False(result.Options.FinalNewline);
    }

    [Theory]
    [InlineData(".csformat", "{ \"version\": 1, \"format\": { \"unknownRule\": true } }")]
    [InlineData(".csformat.toml", "version = 1\n[format]\nunknownRule = true\n")]
    [InlineData(".csformat.xml", "<CsFormat Version=\"1\"><Format><UnknownRule>true</UnknownRule></Format></CsFormat>")]
    public void ParseFile_UnknownSettingWarnsOrFailsAcrossFormats(string path, string text)
    {
        FormatConfigResult permissive = FormatConfigFileParser.Parse("project/" + path, text);
        FormatConfigResult strict = FormatConfigFileParser.Parse("project/" + path, text, strict: true);

        Assert.True(permissive.IsValid, permissive.Error);
        Assert.Contains(permissive.Warnings!, warning => warning.Contains("unknownRule", StringComparison.OrdinalIgnoreCase));
        Assert.False(strict.IsValid);
        Assert.Contains("unknownRule", strict.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(".csformat.jsonc", "{ \"version\": 1, \"format\": { \"indentation\": { \"assignmentContinuation\": 1 } } }", 1)]
    [InlineData(".csformat.toml", "version = 1\n[format.indentation]\nassignmentContinuation = 2\n", 2)]
    [InlineData(".csformat.xml", "<csformat version=\"1\"><format><indentation><assignmentContinuation>3</assignmentContinuation></indentation></format></csformat>", 3)]
    public void ParseFile_ReadsAssignmentContinuationIndent(string path, string text, int expected)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse(path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal<int?>(expected, result.Options!.AssignmentContinuationIndent);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("\"2\"")]
    public void Parse_RejectsInvalidAssignmentContinuationIndent(string value)
    {
        string config = $$"""{ "version": 1, "format": { "indentation": { "assignmentContinuation": {{value}} } } }""";

        FormatConfigResult result = FormatConfigParser.Parse(config, strict: true);

        Assert.False(result.IsValid);
        Assert.Contains("indentation.assignmentContinuation", result.Error);
    }

    [Theory]
    [InlineData(".csformat.jsonc", "{ \"version\": 1, \"format\": { \"blankLinePolicy\": \"preserveAtMostOne\" } }")]
    [InlineData(".csformat.toml", "version = 1\n[format]\nblankLinePolicy = \"preserveAtMostOne\"\n")]
    [InlineData(".csformat.xml", "<csformat version=\"1\"><format><blankLinePolicy>preserveAtMostOne</blankLinePolicy></format></csformat>")]
    public void ParseFile_ReadsBlankLinePolicy(string path, string text)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse(path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(BlankLinePolicy.PreserveAtMostOne, result.Options!.BlankLinePolicy);
    }

    [Theory]
    [InlineData("\"preserve\"")]
    [InlineData("1")]
    public void Parse_RejectsInvalidBlankLinePolicy(string value)
    {
        string config = $$"""{ "version": 1, "format": { "blankLinePolicy": {{value}} } }""";

        FormatConfigResult result = FormatConfigParser.Parse(config, strict: true);

        Assert.False(result.IsValid);
        Assert.Contains("blankLinePolicy", result.Error);
    }

    [Theory]
    [InlineData(".csformat.jsonc", "{ \"version\": 1, \"format\": { \"wrapping\": { \"controlHeaders\": { \"if\": { \"style\": \"wrapWhenNeeded\", \"alignment\": \"afterOpenParen\", \"indentation\": 2 }, \"for\": { \"style\": \"onePerLine\", \"alignment\": \"beforeOpenParen\", \"indentation\": 0 } } } } }")]
    [InlineData(".csformat.toml", "version = 1\n[format.wrapping.controlHeaders.if]\nstyle = \"wrapWhenNeeded\"\nalignment = \"afterOpenParen\"\nindentation = 2\n[format.wrapping.controlHeaders.for]\nstyle = \"onePerLine\"\nalignment = \"beforeOpenParen\"\nindentation = 0\n")]
    [InlineData(".csformat.xml", "<csformat version=\"1\"><format><wrapping><controlHeaders><if><style>wrapWhenNeeded</style><alignment>afterOpenParen</alignment><indentation>2</indentation></if><for><style>onePerLine</style><alignment>beforeOpenParen</alignment><indentation>0</indentation></for></controlHeaders></wrapping></format></csformat>")]
    public void ParseFile_ReadsControlHeaderWrapping(string path, string text)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse(path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        ControlHeaderWrappingOptions ifHeader = result.Options!.Wrapping.GetControlHeader(ControlHeaderKind.If);
        ControlHeaderWrappingOptions forHeader = result.Options.Wrapping.GetControlHeader(ControlHeaderKind.For);
        ControlHeaderWrappingOptions foreachHeader = result.Options.Wrapping.GetControlHeader(ControlHeaderKind.Foreach);
        Assert.Equal(ListWrapStyle.WrapWhenNeeded, ifHeader.Style);
        Assert.Equal(ControlHeaderAlignment.AfterOpenParen, ifHeader.Alignment);
        Assert.Equal(2, ifHeader.Indentation);
        Assert.Equal(ListWrapStyle.OnePerLine, forHeader.Style);
        Assert.Equal(ControlHeaderAlignment.BeforeOpenParen, forHeader.Alignment);
        Assert.Equal(0, forHeader.Indentation);
        Assert.Equal(ListWrapStyle.Preserve, foreachHeader.Style);
        Assert.Equal(ControlHeaderAlignment.Indent, foreachHeader.Alignment);
        Assert.Equal(1, foreachHeader.Indentation);
    }

    [Theory]
    [InlineData("{ \"version\": 1, \"format\": { \"wrapping\": { \"controlHeaders\": { \"if\": { \"indentation\": -1 } } } } }")]
    [InlineData("{ \"version\": 1, \"format\": { \"wrapping\": { \"controlHeaders\": { \"foreach\": { \"indentation\": 3 } } } } }")]
    [InlineData("{ \"version\": 1, \"format\": { \"wrapping\": { \"controlHeaders\": { \"while\": { \"alignment\": \"insideParen\" } } } } }")]
    public void Parse_RejectsInvalidControlHeaderWrapping(string text)
    {
        FormatConfigResult result = FormatConfigParser.Parse(text, strict: true);

        Assert.False(result.IsValid);
        Assert.Contains("wrapping.controlHeaders", result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(".csformat.jsonc", "{ \"version\": 1, \"format\": { \"lineWidth\": 80, \"wrapping\": { \"widths\": { \"parameters\": 50 } } } }")]
    [InlineData(".csformat.toml", "version = 1\n[format]\nlineWidth = 80\n[format.wrapping.widths]\nparameters = 50\n")]
    [InlineData(".csformat.xml", "<csformat version=\"1\"><format><lineWidth>80</lineWidth><wrapping><widths><parameters>50</parameters></widths></wrapping></format></csformat>")]
    public void ParseFile_ReadsWrappingWidths(string path, string text)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse(path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        FormatOptions options = result.Options!;
        Assert.Equal(50, options.Wrapping.Widths[WrappingCategory.Parameters]);
        Assert.Equal(80, options.Wrapping.GetWidth(WrappingCategory.Arguments, options.LineWidth));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("\"50\"")]
    public void Parse_RejectsInvalidWrappingWidths(string value)
    {
        string text = $$"""{ "version": 1, "format": { "wrapping": { "widths": { "parameters": {{value}} } } } }""";

        FormatConfigResult result = FormatConfigParser.Parse(text);

        Assert.False(result.IsValid);
        Assert.Contains("wrapping.widths.parameters must be a positive integer", result.Error);
    }

    [Fact]
    public void Parse_ReportsLocationsForMalformedJsonAndUnsupportedVersions()
    {
        FormatConfigResult malformed = FormatConfigParser.Parse("{\n  \"version\": 1,\n  \"format\": {\n}");
        FormatConfigResult unsupported = FormatConfigParser.Parse("{\n  \"version\": 2\n}");

        Assert.False(malformed.IsValid);
        Assert.Contains("line", malformed.Error);
        Assert.Contains("column", malformed.Error);
        Assert.False(unsupported.IsValid);
        Assert.Contains("line 2, column 14", unsupported.Error);
    }

    [Fact]
    public void Parse_WarnsOnUnknownSettingsUnlessStrictModeIsEnabled()
    {
        const string text = "{ \"version\": 1, \"format\": { \"unknownRule\": true } }";

        FormatConfigResult permissive = FormatConfigParser.Parse(text);
        FormatConfigResult strict = FormatConfigParser.Parse(text, strict: true);

        Assert.True(permissive.IsValid);
        Assert.Contains(permissive.Warnings!, warning => warning.Contains("unknownRule", StringComparison.Ordinal));
        Assert.False(strict.IsValid);
        Assert.Contains("unknownRule", strict.Error);
    }

    private static string JoinLines(params string[] lines) => string.Join(Environment.NewLine, lines);
    [Fact]
    public void Format_PreserveLeftWrapsNestedArgumentsBeforeAssignmentOperator()
    {
        const string source = "class C{void M(){this.agentId = AgentIdentity.Require(agentId, nameof(agentId));}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                BinaryExpressions = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 70)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("this.agentId = AgentIdentity.Require(\n", result.Text);
        Assert.DoesNotContain("this.agentId\n", result.Text);
        Assert.Contains("agentId,\n            nameof(agentId)\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreserveLeftWrapsBinaryExpressionBeforeAssignmentOperator()
    {
        const string source = "class C{void M(){historyLoaded = initialHistory != null || historyResolver == null;}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                BinaryExpressions = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 70)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("historyLoaded = initialHistory != null\n", result.Text);
        Assert.Contains("            || historyResolver == null;", result.Text);
        Assert.DoesNotContain("historyLoaded\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreserveLeftWorksWithCompleteReportConfiguration()
    {
        const string configText = "{ \"version\": 1, \"format\": { \"indentation\": { \"style\": \"space\", \"size\": 4, \"tabWidth\": 4, \"assignmentContinuation\": 1 }, \"lineWidth\": 80, \"wrapping\": { \"arguments\": \"wrapWhenNeeded\", \"parameters\": \"wrapWhenNeeded\", \"binaryExpressions\": \"wrapWhenNeeded\", \"assignments\": \"wrapWhenNeeded\", \"assignmentBreakPreference\": \"preserveLeft\", \"widths\": { \"parameters\": 70, \"baseTypes\": 70, \"attributeArguments\": 70, \"typeConstraints\": 70, \"assignments\": 70 } } } }";
        const string source = "class C{void M(){this.agentId = AgentIdentity.Require(agentId, nameof(agentId)); historyLoaded = initialHistory != null || historyResolver == null;}}";
        FormatConfigResult config = FormatConfigParser.Parse(configText, strict: true);

        Assert.True(config.IsValid, config.Error);
        FormatResult result = CSharpFormatter.Format(source, config.Options);

        Assert.False(result.HasSyntaxErrors);
        Assert.Contains("this.agentId = AgentIdentity.Require(\n", result.Text);
        Assert.Contains("agentId,\n            nameof(agentId)\n", result.Text);
        Assert.Contains("historyLoaded = initialHistory != null\n", result.Text);
        Assert.Contains("            || historyResolver == null;", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, config.Options).Text);
    }

    [Fact]
    public void Format_PreserveLeftWrapsParenthesizedNestedExpression()
    {
        const string source = "class C{void M(){value = (firstValue + secondValue);}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                ParenthesizedExpressions = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 40)
                    .Add(WrappingCategory.ParenthesizedExpressions, 40)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("value = (\n", result.Text);
        Assert.Contains("firstValue + secondValue\n", result.Text);
        Assert.DoesNotContain("value\n", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreserveLeftSupportsInlineCommentBeforeArgument()
    {
        const string source = "class C{void M(){this.agentId = AgentIdentity.Require(/* keep */ agentId, nameof(agentId));}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 70)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.DoesNotContain("this.agentId\n", result.Text);
        Assert.Contains("/* keep */", result.Text);
        Assert.Contains("nameof(agentId)", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreserveLeftFallsBackForEmptyArguments()
    {
        const string source = "class C{void M(){value = Make().ToString();}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 35)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("value\n", result.Text);
        Assert.Contains("= Make().ToString();", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreserveLeftFallsBackWhenArgumentWidthConflicts()
    {
        const string source = "class C{void M(){value = Create(alpha + beta + gamma);}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 30)
                    .Add(WrappingCategory.Arguments, 20)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("value\n", result.Text);
        Assert.Contains("= Create", result.Text);
    }

    [Fact]
    public void Format_PreserveLeftWrapsArgumentsInChainedCalls()
    {
        const string source = "class C{void M(){value = Create(inputValue).Normalize();}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 35)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("value = Create(\n", result.Text);
        Assert.Contains(").Normalize();", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreserveLeftRejectsCandidateWithOverWidthSuffix()
    {
        const string source = "class C{void M(){result = Make(a, b) + this.first.second.third.fourth.fifth.sixth.seventh.eighth.ninth.tenth.eleventh;}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                BinaryExpressions = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 70)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("result\n", result.Text);
        Assert.DoesNotContain("result = Make", result.Text);
        Assert.Contains("eleventh;", result.Text);
    }

    [Fact]
    public void Format_PreserveLeftFallsBackWhenSameLineCloserOverflows()
    {
        const string source = "class C{void M(){result = Make(first, second) + this.one.two.three.four;}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                ClosingDelimiters = ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty
                    .Add(WrappingCategory.Arguments, ClosingDelimiterPlacement.SameLine),
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 39)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("result\n", result.Text);
        Assert.DoesNotContain("result = Make", result.Text);
    }

    [Fact]
    public void Format_PreserveLeftKeepsAuthoredAssignmentContinuation()
    {
        const string source = "class C{void M(){value\n= Build(first, second);}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            AssignmentContinuationIndent = 1,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 40)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("value\n            = Build", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_PreserveLeftFallsBackWhenNoNestedCandidateExists()
    {
        const string source = "class C{void M(){longValue = \"1234567890123456789012345678901234567890\";}}";
        FormatOptions options = new()
        {
            LineWidth = 40,
            Wrapping = new WrappingOptions
            {
                Assignments = ListWrapStyle.WrapWhenNeeded,
                AssignmentBreakPreference = AssignmentBreakPreference.PreserveLeft
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("longValue\n", result.Text);
        Assert.Contains("= \"1234567890123456789012345678901234567890\";", result.Text);
        Assert.Equal(result.Text, CSharpFormatter.Format(result.Text, options).Text);
    }

    [Fact]
    public void Format_OmittedAssignmentBreakPreferenceKeepsExistingAssignmentBreak()
    {
        const string source = "class C{void M(){this.agentId = AgentIdentity.Require(agentId, nameof(agentId));}}";
        FormatOptions options = new()
        {
            LineWidth = 80,
            Wrapping = new WrappingOptions
            {
                Arguments = ListWrapStyle.WrapWhenNeeded,
                Assignments = ListWrapStyle.WrapWhenNeeded,
                Widths = ImmutableDictionary<WrappingCategory, int>.Empty
                    .Add(WrappingCategory.Assignments, 70)
            }
        };

        FormatResult result = CSharpFormatter.Format(source, options);

        Assert.Contains("this.agentId\n", result.Text);
        Assert.Contains("= AgentIdentity.Require", result.Text);
    }

    [Theory]
    [InlineData(".csformat.jsonc", "{ \"version\": 1, \"format\": { \"wrapping\": { \"assignmentBreakPreference\": \"preserveLeft\" } } }")]
    [InlineData(".csformat.toml", "version = 1\n[format.wrapping]\nassignmentBreakPreference = \"PRESERVELEFT\"\n")]
    [InlineData(".csformat.xml", "<csformat version=\"1\"><format><wrapping><assignmentBreakPreference>PreserveLeft</assignmentBreakPreference></wrapping></format></csformat>")]
    public void ParseFile_ReadsAssignmentBreakPreferenceAcrossFormats(string path, string text)
    {
        FormatConfigResult result = FormatConfigFileParser.Parse(path, text, strict: true);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(AssignmentBreakPreference.PreserveLeft, result.Options!.Wrapping.AssignmentBreakPreference);
    }

    [Fact]
    public void Parse_OmittedAssignmentBreakPreferenceUsesDefault()
    {
        FormatConfigResult result = FormatConfigParser.Parse("{ \"version\": 1, \"format\": { \"wrapping\": { \"assignments\": \"wrapWhenNeeded\" } } }");

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(AssignmentBreakPreference.Default, result.Options!.Wrapping.AssignmentBreakPreference);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("\"nestedExpressionsFirst\"")]
    public void Parse_RejectsInvalidAssignmentBreakPreference(string value)
    {
        string config = $$"""{ "version": 1, "format": { "wrapping": { "assignmentBreakPreference": {{value}} } } }""";

        FormatConfigResult result = FormatConfigParser.Parse(config, strict: true);

        Assert.False(result.IsValid);
        Assert.Contains("wrapping.assignmentBreakPreference", result.Error);
    }
}
