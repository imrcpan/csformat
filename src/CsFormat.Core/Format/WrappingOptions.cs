using System.Collections.Immutable;

namespace CsFormat.Core.Format;

public enum ListWrapStyle
{
    Preserve,
    OnePerLine,
    WrapWhenNeeded
}

public enum AssignmentBreakPreference
{
    Default,
    PreserveLeft
}

public enum BlankLinePolicy
{
    PreserveAtMostOne
}

public enum ClosingDelimiterPlacement
{
    NextLine,
    SameLine,
    Preserve
}

public enum WrappingCategory
{
    Arguments,
    ElementArguments,
    Parameters,
    BaseTypes,
    AttributeArguments,
    AttributeLists,
    TypeArguments,
    FunctionPointerParameters,
    TypeParameters,
    TypeConstraints,
    TupleExpressions,
    TupleTypes,
    ObjectInitializer,
    AnonymousObjectInitializer,
    ArrayInitializer,
    EnumMembers,
    CollectionInitializer,
    CollectionExpressions,
    FluentCalls,
    ConditionalAccessCalls,
    BinaryExpressions,
    Patterns,
    PropertyPatterns,
    ListPatterns,
    PositionalPatterns,
    RangeExpressions,
    ParenthesizedExpressions,
    LambdaBodies,
    ExpressionBodies,
    CastExpressions,
    AwaitExpressions,
    PrefixUnaryExpressions,
    PrefixKeywordExpressions,
    ThrowExpressions,
    NewExpressions,
    StackAllocExpressions,
    DefaultExpressions,
    CheckedExpressions,
    WithExpressions,
    AsExpressions,
    IsExpressions,
    ConditionalExpressions,
    SwitchExpressions,
    Assignments,
    QueryClauses
}

public enum ControlHeaderKind
{
    If,
    For,
    Foreach,
    While,
    DoWhile,
    Switch,
    Catch,
    Using,
    Lock,
    Fixed
}

public enum ControlHeaderAlignment
{
    Indent,
    BeforeOpenParen,
    AfterOpenParen
}

public sealed record ControlHeaderWrappingOptions
{
    public static ControlHeaderWrappingOptions Default { get; } = new();

    public ListWrapStyle Style { get; init; }

    public ControlHeaderAlignment Alignment { get; init; }

    public int Indentation { get; init; } = 1;
}

public enum SimpleBlockStyle
{
    SingleLine,
    MultiLine,
    Preserve
}

public enum SimpleEmbeddedStatementPlacement
{
    Preserve,
    SameLine,
    NextLine
}

public sealed record WrappingOptions
{
    public ImmutableDictionary<WrappingCategory, int> Widths { get; init; } = ImmutableDictionary<WrappingCategory, int>.Empty;

    public ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement> ClosingDelimiters { get; init; } =
        ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement>.Empty;

    /// <summary>Overrides keyed by category and zero-based list order in the source file.</summary>
    public ImmutableDictionary<(WrappingCategory Category, int Index), ClosingDelimiterPlacement> ClosingDelimiterOverrides { get; init; } =
        ImmutableDictionary<(WrappingCategory Category, int Index), ClosingDelimiterPlacement>.Empty;

    public ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions> ControlHeaders { get; init; } =
        ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions>.Empty;

    public ControlHeaderWrappingOptions GetControlHeader(ControlHeaderKind kind)
    {
        return ControlHeaders.TryGetValue(kind, out ControlHeaderWrappingOptions? options)
            ? options
            : ControlHeaderWrappingOptions.Default;
    }

    public int GetWidth(WrappingCategory category, int defaultWidth)
    {
        return Widths.TryGetValue(category, out int width) ? width : defaultWidth;
    }

    public ListWrapStyle Arguments { get; init; }

    public ListWrapStyle ElementArguments { get; init; }

    public ListWrapStyle Parameters { get; init; }

    public ListWrapStyle BaseTypes { get; init; }

    public ListWrapStyle AttributeArguments { get; init; }

    public ListWrapStyle AttributeLists { get; init; }

    public ListWrapStyle TypeArguments { get; init; }

    public ListWrapStyle FunctionPointerParameters { get; init; }

    public ListWrapStyle TypeParameters { get; init; }

    public ListWrapStyle TypeConstraints { get; init; }

    public ListWrapStyle TupleExpressions { get; init; }

    public ListWrapStyle TupleTypes { get; init; }

    public ListWrapStyle ObjectInitializer { get; init; } = ListWrapStyle.OnePerLine;

    public ListWrapStyle AnonymousObjectInitializer { get; init; } = ListWrapStyle.OnePerLine;

    public ListWrapStyle ArrayInitializer { get; init; }

    public ListWrapStyle EnumMembers { get; init; }

    public ListWrapStyle CollectionInitializer { get; init; }

    public ListWrapStyle? CollectionExpressions { get; init; }

    public ListWrapStyle FluentCalls { get; init; }

    public ListWrapStyle ConditionalAccessCalls { get; init; }

    public ListWrapStyle BinaryExpressions { get; init; }

    public ListWrapStyle Patterns { get; init; }

    public ListWrapStyle PropertyPatterns { get; init; }

    public ListWrapStyle ListPatterns { get; init; }

    public ListWrapStyle PositionalPatterns { get; init; }

    public ListWrapStyle RangeExpressions { get; init; }

    public ListWrapStyle ParenthesizedExpressions { get; init; }

    public ListWrapStyle LambdaBodies { get; init; }

    public ListWrapStyle ExpressionBodies { get; init; }

    public ListWrapStyle CastExpressions { get; init; }

    public ListWrapStyle AwaitExpressions { get; init; }

    public ListWrapStyle PrefixUnaryExpressions { get; init; }

    public ListWrapStyle PrefixKeywordExpressions { get; init; }

    public ListWrapStyle ThrowExpressions { get; init; }

    public ListWrapStyle NewExpressions { get; init; }

    public ListWrapStyle StackAllocExpressions { get; init; }

    public ListWrapStyle DefaultExpressions { get; init; }

    public ListWrapStyle CheckedExpressions { get; init; }

    public ListWrapStyle WithExpressions { get; init; }

    public ListWrapStyle AsExpressions { get; init; }

    public ListWrapStyle IsExpressions { get; init; }

    public ListWrapStyle ConditionalExpressions { get; init; }

    public ListWrapStyle SwitchExpressions { get; init; }

    public ListWrapStyle Assignments { get; init; }

    public AssignmentBreakPreference AssignmentBreakPreference { get; init; } = AssignmentBreakPreference.Default;

    public ListWrapStyle QueryClauses { get; init; }
}
