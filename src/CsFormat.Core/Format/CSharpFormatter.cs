using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CsFormat.Core.Format;

public sealed record FormatOptions
{
    public int IndentSize { get; init; } = 4;

    public int TabWidth { get; init; } = 4;

    public bool UseTabs { get; init; }

    public int? AssignmentContinuationIndent { get; init; }

    public string? NewLine { get; init; }

    public bool? NewLineBeforeElse { get; init; } = true;

    public bool? NewLineBeforeCatch { get; init; } = true;

    public bool? NewLineBeforeFinally { get; init; } = true;

    public bool? NewLineBeforeWhile { get; init; }

    public bool? NewLineBetweenQueryClauses { get; init; } = true;

    public int LineWidth { get; init; }

    public int BlankLinesBetweenMembers { get; init; }

    public BlankLinePolicy? BlankLinePolicy { get; init; }

    public bool FinalNewline { get; init; } = true;

    public bool SpaceAfterComma { get; init; } = true;

    public bool SpaceAroundOperators { get; init; } = true;

    public OperatorSpacingStyle? BinaryOperatorSpacing { get; init; }

    public bool SpaceAfterControlKeyword { get; init; } = true;

    public bool SpaceAfterCast { get; init; }

    public bool SpacesWithinParentheses { get; init; }

    public bool SpacesWithinBrackets { get; init; }

    public bool SpacesWithinAttributes { get; init; }

    public bool SpacesWithinGenericDelimiters { get; init; }

    public bool SpaceBeforeLineComment { get; init; } = true;

    public bool SpaceAroundBlockComments { get; init; } = true;

    public BraceOptions Braces { get; init; } = new();

    public SimpleBlockStyle SimpleBlocks { get; init; } = SimpleBlockStyle.Preserve;

    public SimpleEmbeddedStatementPlacement SimpleEmbeddedStatements { get; init; }

    public WrappingOptions Wrapping { get; init; } = new();

}

public sealed record FormatResult(string Text, bool HasChanges, bool HasSyntaxErrors);

public static class CSharpFormatter
{
    private readonly record struct ControlHeaderInfo(
        ControlHeaderKind Kind,
        SyntaxNode Owner,
        SyntaxToken OpenParenToken,
        SyntaxToken CloseParenToken);

    private readonly record struct AssignmentWrapCandidate(
        SyntaxNode Node,
        int AddedLines,
        int CategoryOrder);

    public static FormatResult Format(string source, FormatOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        FormatOptions formatOptions = options ?? new FormatOptions();
        CheckOptions(formatOptions);

        string sourceNewLine = formatOptions.NewLine ?? GetNewLine(source, configuredNewLine: null);
        string indentation = formatOptions.UseTabs
            ? "\t"
            : new string(' ', formatOptions.IndentSize);
        var parseOptions = CSharpParseOptions.Default
            .WithLanguageVersion(LanguageVersion.Latest);
        var tree = CSharpSyntaxTree.ParseText(source, parseOptions);
        if (tree.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
        {
            return new FormatResult(source, HasChanges: false, HasSyntaxErrors: true);
        }

        var tokens = tree.GetRoot().DescendantTokens(descendIntoTrivia: false).ToArray();
        Dictionary<int, (WrappingCategory Category, int Index)> closingDelimiterIndexes =
            GetClosingDelimiterIndexes(tokens);
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates =
            new Dictionary<SyntaxNode, SyntaxNode>();
        if (formatOptions.Wrapping.AssignmentBreakPreference == AssignmentBreakPreference.PreserveLeft
            && formatOptions.Wrapping.Assignments == ListWrapStyle.WrapWhenNeeded)
        {
            var candidates = new Dictionary<SyntaxNode, SyntaxNode>();
            foreach (AssignmentExpressionSyntax assignment in tree.GetRoot().DescendantNodes().OfType<AssignmentExpressionSyntax>())
            {
                if (assignment.Parent is AssignmentExpressionSyntax parent
                    && (parent.Left == assignment || parent.Right == assignment))
                {
                    continue;
                }

                AssignmentWrapCandidate? selected = SelectAssignmentWrapCandidate(
                    assignment,
                    source,
                    formatOptions,
                    closingDelimiterIndexes);
                if (selected.HasValue)
                {
                    candidates.Add(assignment, selected.Value.Node);
                }
            }

            assignmentWrapCandidates = candidates;
        }

        var output = new StringBuilder(source.Length);
        var controlHeaderOpenParenColumns = new Dictionary<int, long>();
        int previousEnd = 0;
        int depth = 0;
        SyntaxToken previous = default;

        foreach (SyntaxToken token in tokens)
        {
            int gapLength = token.SpanStart - previousEnd;
            if (gapLength >= 0)
            {
                string gap = source.Substring(previousEnd, gapLength);
                int tokenDepth = token.IsKind(SyntaxKind.CloseBraceToken)
                    ? Math.Max(0, depth - 1)
                    : depth;
                tokenDepth += GetSwitchSectionIndent(token);
                AppendGap(
                    output,
                    gap,
                    previous,
                    token,
                    tokenDepth,
                    indentation,
                    formatOptions,
                    source,
                    sourceNewLine,
                    closingDelimiterIndexes,
                    controlHeaderOpenParenColumns,
                    assignmentWrapCandidates);
            }

            if (token.IsKind(SyntaxKind.EndOfFileToken))
            {
                break;
            }

            if (token.IsKind(SyntaxKind.CloseBraceToken))
            {
                depth = Math.Max(0, depth - 1);
            }

            output.Append(token.Text);
            if (TryGetControlHeader(token, out ControlHeaderInfo header)
                && token == header.OpenParenToken)
            {
                controlHeaderOpenParenColumns[token.SpanStart] = GetOutputColumn(output, formatOptions.TabWidth) - 1;
            }

            if (token.IsKind(SyntaxKind.OpenBraceToken))
            {
                depth++;
            }

            previousEnd = token.Span.End;
            previous = token;
        }

        string formatted = output.ToString();
        if (formatOptions.FinalNewline)
        {
            if (formatted.Length > 0 && formatted[^1] != '\n' && formatted[^1] != '\r')
            {
                formatted += GetNewLine(source, formatOptions.NewLine, sourceNewLine);
            }
        }
        else
        {
            while (formatted.EndsWith("\r\n", StringComparison.Ordinal))
            {
                formatted = formatted[..^2];
            }

            while (formatted.EndsWith("\n", StringComparison.Ordinal)
                || formatted.EndsWith("\r", StringComparison.Ordinal))
            {
                formatted = formatted[..^1];
            }
        }

        return new FormatResult(formatted, formatted != source, HasSyntaxErrors: false);
    }

    private static void AppendGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        int depth,
        string indentation,
        FormatOptions options,
        string source,
        string sourceNewLine,
        IReadOnlyDictionary<int, (WrappingCategory Category, int Index)> closingDelimiterIndexes,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates)
    {
        if (TryAppendPreprocessorGap(
                output,
                gap,
                next,
                depth,
                indentation,
                options,
                source,
                sourceNewLine,
                controlHeaderOpenParenColumns))
        {
            return;
        }

        if (TryAppendCommentBoundaryGap(
                output,
                gap,
                previous,
                next,
                depth,
                indentation,
                options,
                source,
                sourceNewLine,
                controlHeaderOpenParenColumns))
        {
            return;
        }

        if (TryAppendCommentPlacementGap(
                output,
                gap,
                previous,
                next,
                depth,
                indentation,
                options,
                source,
                sourceNewLine,
                controlHeaderOpenParenColumns))
        {
            return;
        }

        if (TryAppendLineCommentGap(
                output,
                gap,
                previous,
                next,
                depth,
                indentation,
                options,
                source,
                sourceNewLine,
                controlHeaderOpenParenColumns))
        {
            return;
        }

        if (TryAppendControlHeaderWrapGap(
                output,
                gap,
                previous,
                next,
                depth,
                indentation,
                options,
                source,
                sourceNewLine,
                controlHeaderOpenParenColumns))
        {
            return;
        }

        if (TryAppendConfiguredClosingDelimiterGap(
                output,
                gap,
                previous,
                next,
                depth,
                indentation,
                options,
                source,
                sourceNewLine,
                closingDelimiterIndexes,
                controlHeaderOpenParenColumns,
                assignmentWrapCandidates))
        {
            return;
        }

        if (TryAppendBlockCommentGap(output, gap, previous, next, options))
        {
            return;
        }

        if (options.SimpleBlocks == SimpleBlockStyle.MultiLine
            && TryAppendCompactAutoAccessorGap(output, gap, previous, next, options))
        {
            return;
        }

        if (options.SimpleBlocks == SimpleBlockStyle.MultiLine
            && TryAppendCompactAutoAccessorGap(output, gap, previous, next, options))
        {
            return;
        }

        if (options.SimpleBlocks == SimpleBlockStyle.Preserve
            && IsWhitespace(gap)
            && gap.IndexOfAny(['\r', '\n']) < 0
            && (IsPreservedSimpleBlockGap(previous, next)
                || IsPreservedAccessorListGap(previous, next, source)))
        {
            output.Append(' ');
            return;
        }

        if (!IsWhitespace(gap))
        {
            output.Append(gap);
            return;
        }

        if (options.BlankLinesBetweenMembers > 0 && IsMemberBoundary(previous, next))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            for (int line = 0; line < options.BlankLinesBetweenMembers; line++)
            {
                output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            }

            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (options.BlankLinePolicy == BlankLinePolicy.PreserveAtMostOne
            && CountLineBreaks(gap) > 1
            && (IsMemberBoundary(previous, next)
                || IsStatementBoundary(previous, next)
                || IsSwitchSectionBoundary(previous, next)
                || IsSwitchLabelBoundary(previous, next)))
        {
            string newLine = GetNewLine(gap, options.NewLine, sourceNewLine);
            output.Append(newLine);
            output.Append(newLine);
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapIsExpression(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapAsExpression(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapWithExpression(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapCheckedExpression(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapDefaultExpression(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapStackAllocExpression(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapNewExpression(previous, source, options, depth))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            int newContinuationDepth = options.Wrapping.NewExpressions == ListWrapStyle.OnePerLine
                ? depth
                : depth + 1;
            AppendContinuationIndent(output, indentation, next, source, options, newContinuationDepth, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapThrowOperand(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapPrefixKeywordOperand(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapPrefixUnaryOperand(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapAwaitOperand(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapCastOperand(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapExpressionBody(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapLambdaBody(previous, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            int continuationDepth = HasLineBreak(source, previous.Span.End, next.SpanStart)
                ? depth
                : depth + 1;
            AppendContinuationIndent(output, indentation, next, source, options, continuationDepth, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapConditionalExpression(next, source, options, assignmentWrapCandidates))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            int conditionalContinuationDepth = HasLineBreak(source, previous.Span.End, next.SpanStart)
                ? depth
                : depth + 1;
            AppendContinuationIndent(output, indentation, next, source, options, conditionalContinuationDepth, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapSwitchExpressionStart(previous, source, options)
            || ShouldWrapSwitchExpression(previous, source, options)
            || ShouldWrapSwitchExpressionEnd(next, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + (next.IsKind(SyntaxKind.CloseBraceToken) ? 0 : 1), controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapAssignment(next, source, options, assignmentWrapCandidates))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            int continuationDepth = options.AssignmentContinuationIndent.HasValue
                ? depth + options.AssignmentContinuationIndent.Value
                : depth + 1;
            AppendContinuationIndent(output, indentation, next, source, options, continuationDepth, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapPattern(next, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapRangeExpression(next, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapBinaryExpression(next, source, options, assignmentWrapCandidates))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            int binaryContinuationDepth = HasLineBreak(source, previous.Span.End, next.SpanStart)
                ? depth
                : depth + 1;
            AppendContinuationIndent(output, indentation, next, source, options, binaryContinuationDepth, controlHeaderOpenParenColumns);
            return;
        }

        if (ShouldWrapConditionalAccessChain(next, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (next.IsKind(SyntaxKind.DotToken) && ShouldWrapFluentChain(next, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if ((previous.IsKind(SyntaxKind.OpenParenToken)
                || previous.IsKind(SyntaxKind.OpenBraceToken)
                || previous.IsKind(SyntaxKind.OpenBracketToken)
                    && (previous.Parent is ListPatternSyntax
                        || previous.Parent is CollectionExpressionSyntax
                        || previous.Parent is BracketedArgumentListSyntax
                        || previous.Parent is BracketedParameterListSyntax
                        || previous.Parent is AttributeListSyntax)
                || previous.IsKind(SyntaxKind.LessThanToken) && IsGenericDelimiter(previous)
                || previous.IsKind(SyntaxKind.ColonToken)
                    && (previous.Parent is BaseListSyntax || previous.Parent is TypeParameterConstraintClauseSyntax))
            && ShouldWrapList(previous, source, options, assignmentWrapCandidates))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(
                output,
                indentation,
                next,
                source,
                options,
                depth,
                controlHeaderOpenParenColumns,
                assignmentWrapCandidates);
            return;
        }

        if (previous.IsKind(SyntaxKind.CommaToken)
            && ShouldWrapList(previous, source, options, assignmentWrapCandidates))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(
                output,
                indentation,
                next,
                source,
                options,
                depth,
                controlHeaderOpenParenColumns,
                assignmentWrapCandidates);
            return;
        }

        if ((next.IsKind(SyntaxKind.CloseParenToken)
                || next.IsKind(SyntaxKind.CloseBraceToken)
                    && (next.Parent is InitializerExpressionSyntax
                        || next.Parent is AnonymousObjectCreationExpressionSyntax
                        || next.Parent is EnumDeclarationSyntax
                        || next.Parent is PropertyPatternClauseSyntax)
                || next.IsKind(SyntaxKind.CloseBracketToken)
                    && (next.Parent is ListPatternSyntax
                        || next.Parent is CollectionExpressionSyntax
                        || next.Parent is BracketedArgumentListSyntax
                        || next.Parent is BracketedParameterListSyntax
                        || next.Parent is AttributeListSyntax)
                || next.IsKind(SyntaxKind.GreaterThanToken) && IsGenericDelimiter(next))
            && ShouldWrapList(next, source, options, assignmentWrapCandidates))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        bool? tokenNewLine = GetNewLinePreference(next, options);
        if (tokenNewLine.HasValue)
        {
            if (tokenNewLine.Value)
            {
                output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
                AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            }
            else
            {
                output.Append(' ');
            }

            return;
        }

        if (ShouldWrapQueryClause(next, source, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth + 1, controlHeaderOpenParenColumns);
            return;
        }

        if (options.SimpleEmbeddedStatements != SimpleEmbeddedStatementPlacement.Preserve
            && IsEmbeddedStatement(previous, next))
        {
            if (options.SimpleEmbeddedStatements == SimpleEmbeddedStatementPlacement.SameLine)
            {
                output.Append(' ');
            }
            else
            {
                output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
                AppendIndent(output, indentation, depth + 1);
            }

            return;
        }

        if (options.SimpleBlocks == SimpleBlockStyle.MultiLine
            && next.IsKind(SyntaxKind.OpenBraceToken)
            && next.Parent is AccessorListSyntax accessorList
            && IsAutoAccessorList(accessorList))
        {
            output.Append(' ');
            return;
        }

        if (options.SimpleBlocks == SimpleBlockStyle.SingleLine
            && TryGetSimpleBlock(previous, next, out bool emptyBlock))
        {
            output.Append(emptyBlock ? string.Empty : " ");
            return;
        }

        if (previous.IsKind(SyntaxKind.ColonToken) && previous.Parent is SwitchLabelSyntax)
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (previous.IsKind(SyntaxKind.SemicolonToken)
            && (previous.Parent is LocalDeclarationStatementSyntax
                || previous.Parent is ExpressionStatementSyntax
                || previous.Parent is ReturnStatementSyntax
                || previous.Parent is ThrowStatementSyntax
                || previous.Parent is BreakStatementSyntax
                || previous.Parent is ContinueStatementSyntax
                || previous.Parent is GotoStatementSyntax
                || previous.Parent is YieldStatementSyntax))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (previous.IsKind(SyntaxKind.CloseBraceToken) && IsBranchKeyword(next))
        {
            output.Append(' ');
            return;
        }

        if (previous.IsKind(SyntaxKind.CloseBraceToken) && IsStatementStart(next))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (previous.IsKind(SyntaxKind.OpenBraceToken)
            && IsBlockBrace(previous)
            && !IsConditionalListBrace(previous, options)
            && !next.IsKind(SyntaxKind.CloseBraceToken))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (next.IsKind(SyntaxKind.CloseBraceToken)
            && IsBlockBrace(next)
            && !IsConditionalListBrace(next, options))
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (next.IsKind(SyntaxKind.OpenBraceToken)
            && options.SimpleBlocks == SimpleBlockStyle.Preserve
            && IsSingleLineAccessorList(next, source)
            && gap.IndexOfAny(['\r', '\n']) < 0)
        {
            output.Append(' ');
            return;
        }

        if (next.IsKind(SyntaxKind.OpenBraceToken))
        {
            BracePlacement placement = GetBracePlacement(next, options.Braces);
            if (placement == BracePlacement.SameLine)
            {
                output.Append(' ');
                return;
            }

            if (placement == BracePlacement.NextLine)
            {
                output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
                AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
                return;
            }
        }

        if ((IsMemberBoundary(previous, next)
                || IsAttributeListBoundary(previous, next)
                || IsAttributeDeclarationBoundary(previous, next) && gap.Length == 0)
            && gap.IndexOfAny(['\r', '\n']) < 0)
        {
            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            return;
        }

        if (gap.IndexOfAny(['\r', '\n']) < 0)
        {
            string? spacing = SpacingBetween(previous, next, options);
            output.Append(spacing ?? gap);
            return;
        }

        bool lineStart = false;
        for (int index = 0; index < gap.Length; index++)
        {
            char character = gap[index];
            if (character == '\r' || character == '\n')
            {
                if (character == '\r' && index + 1 < gap.Length && gap[index + 1] == '\n')
                {
                    index++;
                }

                string newLine = options.NewLine ?? (character == '\r' ? "\r\n" : "\n");
                output.Append(newLine);
                lineStart = true;
                continue;
            }

            if (!lineStart)
            {
                output.Append(character);
            }
        }

        if (lineStart)
        {
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        }
    }

    private static bool ExceedsParameterWidth(
        ParameterListSyntax parameterList,
        string source,
        int width,
        FormatOptions options)
    {
        if (parameterList.Parameters.Count == 0)
        {
            return false;
        }

        int declarationStart = GetParameterDeclarationStart(parameterList, source);
        if (HasLineBreak(source, declarationStart, parameterList.Span.End))
        {
            return ExceedsWidth(parameterList, source, width, options.TabWidth);
        }

        int indentationLevel = GetSwitchSectionIndent(parameterList.OpenParenToken);
        foreach (SyntaxNode ancestor in parameterList.Ancestors())
        {
            indentationLevel += ancestor.ChildTokens().Count(token =>
                token.IsKind(SyntaxKind.OpenBraceToken)
                && token.SpanStart < parameterList.SpanStart);
        }

        long column = (long)indentationLevel * (options.UseTabs ? options.TabWidth : options.IndentSize);
        SyntaxToken previous = default;
        SyntaxToken first = (parameterList.Parent ?? parameterList).FindToken(declarationStart);
        for (SyntaxToken token = first; token.RawKind != 0 && token.SpanStart < parameterList.Span.End; token = token.GetNextToken())
        {
            if (previous.RawKind != 0)
            {
                ReadOnlySpan<char> gap = source.AsSpan(previous.Span.End, token.SpanStart - previous.Span.End);
                string? spacing = IsWhitespace(gap) ? SpacingBetween(previous, token, options) : null;
                column = AdvanceColumn(spacing == null ? gap : spacing.AsSpan(), column, options.TabWidth);
            }

            column = AdvanceColumn(source.AsSpan(token.SpanStart, token.Span.Length), column, options.TabWidth);
            if (column > width)
            {
                return true;
            }

            previous = token;
        }

        return false;
    }

    private static int GetParameterDeclarationStart(ParameterListSyntax parameterList, string source)
    {
        SyntaxNode? declaration = parameterList.Parent;
        int declarationStart = declaration switch
        {
            MethodDeclarationSyntax method => GetFirstModifierOrStart(method.Modifiers, method.ReturnType.SpanStart),
            ConstructorDeclarationSyntax constructor => GetFirstModifierOrStart(constructor.Modifiers, constructor.Identifier.SpanStart),
            DestructorDeclarationSyntax destructor => GetFirstModifierOrStart(destructor.Modifiers, destructor.TildeToken.SpanStart),
            OperatorDeclarationSyntax operatorDeclaration => GetFirstModifierOrStart(operatorDeclaration.Modifiers, operatorDeclaration.ReturnType.SpanStart),
            ConversionOperatorDeclarationSyntax conversion => GetFirstModifierOrStart(conversion.Modifiers, conversion.ImplicitOrExplicitKeyword.SpanStart),
            LocalFunctionStatementSyntax localFunction => GetFirstModifierOrStart(localFunction.Modifiers, localFunction.ReturnType.SpanStart),
            DelegateDeclarationSyntax delegateDeclaration => GetFirstModifierOrStart(delegateDeclaration.Modifiers, delegateDeclaration.DelegateKeyword.SpanStart),
            RecordDeclarationSyntax record => GetFirstModifierOrStart(record.Modifiers, record.Keyword.SpanStart),
            _ => declaration?.SpanStart ?? parameterList.OpenParenToken.SpanStart
        };

        if (declaration == null)
        {
            return declarationStart;
        }

        foreach (AttributeListSyntax attributeList in declaration.ChildNodes().OfType<AttributeListSyntax>())
        {
            if (attributeList.Span.End <= declarationStart
                && !HasLineBreak(source, attributeList.Span.End, declarationStart))
            {
                return attributeList.SpanStart;
            }
        }

        return declarationStart;
    }

    private static int GetFirstModifierOrStart(SyntaxTokenList modifiers, int fallback)
    {
        return modifiers.Count > 0 ? modifiers[0].SpanStart : fallback;
    }

    private static ListWrapStyle GetListWrapStyle(SyntaxToken token, FormatOptions options)
    {
        return GetListCategory(token) switch
        {
            WrappingCategory.Arguments => options.Wrapping.Arguments,
            WrappingCategory.ElementArguments => options.Wrapping.ElementArguments,
            WrappingCategory.Parameters => options.Wrapping.Parameters,
            WrappingCategory.BaseTypes => options.Wrapping.BaseTypes,
            WrappingCategory.AttributeArguments => options.Wrapping.AttributeArguments,
            WrappingCategory.AttributeLists => options.Wrapping.AttributeLists,
            WrappingCategory.TypeArguments => options.Wrapping.TypeArguments,
            WrappingCategory.FunctionPointerParameters => options.Wrapping.FunctionPointerParameters,
            WrappingCategory.TypeParameters => options.Wrapping.TypeParameters,
            WrappingCategory.TypeConstraints => options.Wrapping.TypeConstraints,
            WrappingCategory.PropertyPatterns => options.Wrapping.PropertyPatterns,
            WrappingCategory.ListPatterns => options.Wrapping.ListPatterns,
            WrappingCategory.PositionalPatterns => options.Wrapping.PositionalPatterns,
            WrappingCategory.ParenthesizedExpressions => options.Wrapping.ParenthesizedExpressions,
            WrappingCategory.TupleExpressions => options.Wrapping.TupleExpressions,
            WrappingCategory.TupleTypes => options.Wrapping.TupleTypes,
            WrappingCategory.CollectionExpressions =>
                options.Wrapping.CollectionExpressions ?? options.Wrapping.CollectionInitializer,
            WrappingCategory.EnumMembers => options.Wrapping.EnumMembers,
            WrappingCategory.AnonymousObjectInitializer => options.Wrapping.AnonymousObjectInitializer,
            WrappingCategory.ObjectInitializer => options.Wrapping.ObjectInitializer,
            WrappingCategory.ArrayInitializer => options.Wrapping.ArrayInitializer,
            WrappingCategory.CollectionInitializer => options.Wrapping.CollectionInitializer,
            _ => ListWrapStyle.Preserve
        };
    }

    private static int GetListWidth(SyntaxToken token, FormatOptions options)
    {
        WrappingCategory? category = GetListCategory(token);
        return category.HasValue
            ? options.Wrapping.GetWidth(category.Value, options.LineWidth)
            : options.LineWidth;
    }

    private static WrappingCategory? GetListCategory(SyntaxToken token)
    {
        return token.Parent switch
        {
            ArgumentListSyntax => WrappingCategory.Arguments,
            BracketedArgumentListSyntax => WrappingCategory.ElementArguments,
            ParameterListSyntax => WrappingCategory.Parameters,
            BracketedParameterListSyntax => WrappingCategory.Parameters,
            BaseListSyntax => WrappingCategory.BaseTypes,
            AttributeArgumentListSyntax => WrappingCategory.AttributeArguments,
            AttributeListSyntax => WrappingCategory.AttributeLists,
            TypeArgumentListSyntax => WrappingCategory.TypeArguments,
            FunctionPointerParameterListSyntax => WrappingCategory.FunctionPointerParameters,
            TypeParameterListSyntax => WrappingCategory.TypeParameters,
            TypeParameterConstraintClauseSyntax => WrappingCategory.TypeConstraints,
            PropertyPatternClauseSyntax => WrappingCategory.PropertyPatterns,
            ListPatternSyntax => WrappingCategory.ListPatterns,
            PositionalPatternClauseSyntax => WrappingCategory.PositionalPatterns,
            ParenthesizedExpressionSyntax => WrappingCategory.ParenthesizedExpressions,
            ParenthesizedPatternSyntax => WrappingCategory.Patterns,
            TupleExpressionSyntax => WrappingCategory.TupleExpressions,
            TupleTypeSyntax => WrappingCategory.TupleTypes,
            CollectionExpressionSyntax => WrappingCategory.CollectionExpressions,
            EnumDeclarationSyntax => WrappingCategory.EnumMembers,
            AnonymousObjectCreationExpressionSyntax => WrappingCategory.AnonymousObjectInitializer,
            InitializerExpressionSyntax initializer when initializer.IsKind(SyntaxKind.ObjectInitializerExpression) =>
                WrappingCategory.ObjectInitializer,
            InitializerExpressionSyntax initializer when initializer.IsKind(SyntaxKind.ArrayInitializerExpression) =>
                WrappingCategory.ArrayInitializer,
            InitializerExpressionSyntax initializer when initializer.IsKind(SyntaxKind.CollectionInitializerExpression) =>
                WrappingCategory.CollectionInitializer,
            InitializerExpressionSyntax initializer when initializer.IsKind(SyntaxKind.WithInitializerExpression) =>
                WrappingCategory.WithExpressions,
            _ => null
        };
    }

    private static bool IsConditionalListBrace(SyntaxToken token, FormatOptions options)
    {
        return (token.Parent is InitializerExpressionSyntax
                || token.Parent is AnonymousObjectCreationExpressionSyntax
                || token.Parent is EnumDeclarationSyntax)
            && GetListWrapStyle(token, options) == ListWrapStyle.WrapWhenNeeded;
    }

    private static Dictionary<int, (WrappingCategory Category, int Index)> GetClosingDelimiterIndexes(
        SyntaxToken[] tokens)
    {
        var delimiters = new List<(int OpenTokenStart, WrappingCategory Category)>();
        foreach (SyntaxToken token in tokens)
        {
            if (TryGetClosingDelimiterInfo(
                    token,
                    out SyntaxToken openToken,
                    out WrappingCategory category,
                    out _,
                    out _))
            {
                delimiters.Add((openToken.SpanStart, category));
            }
        }

        delimiters.Sort(static (left, right) => left.OpenTokenStart.CompareTo(right.OpenTokenStart));
        var indexes = new Dictionary<int, (WrappingCategory Category, int Index)>();
        var categoryCounts = new Dictionary<WrappingCategory, int>();
        foreach ((int openTokenStart, WrappingCategory category) in delimiters)
        {
            int index = categoryCounts.GetValueOrDefault(category);
            indexes.Add(openTokenStart, (category, index));
            categoryCounts[category] = index + 1;
        }

        return indexes;
    }

    private static bool TryAppendConfiguredClosingDelimiterGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        int depth,
        string indentation,
        FormatOptions options,
        string source,
        string sourceNewLine,
        IReadOnlyDictionary<int, (WrappingCategory Category, int Index)> closingDelimiterIndexes,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates)
    {
        bool hasInlineBlockComment = TryGetInlineBlockCommentBounds(
            gap,
            out int commentStart,
            out int commentLength);
        if ((!IsWhitespace(gap) && !hasInlineBlockComment)
            || !TryGetClosingDelimiterInfo(
                next,
                out SyntaxToken openToken,
                out WrappingCategory category,
                out bool hasItems,
                out SwitchExpressionSyntax? switchExpression)
            || !hasItems
            || !closingDelimiterIndexes.TryGetValue(openToken.SpanStart, out (WrappingCategory Category, int Index) listIdentity))
        {
            return false;
        }

        if (!options.Wrapping.ClosingDelimiterOverrides.TryGetValue(
                (listIdentity.Category, listIdentity.Index),
                out ClosingDelimiterPlacement placement)
            && !options.Wrapping.ClosingDelimiters.TryGetValue(category, out placement))
        {
            return false;
        }

        if (placement == ClosingDelimiterPlacement.Preserve && hasInlineBlockComment)
        {
            return false;
        }

        bool contentsWrap = HasLineBreak(source, openToken.Span.End, next.SpanStart)
            || (switchExpression != null
                ? ShouldWrapSwitchExpression(switchExpression, source, options)
                : ShouldWrapList(openToken, source, options, assignmentWrapCandidates));
        if (!contentsWrap)
        {
            return false;
        }

        bool closeOnNextLine = placement switch
        {
            ClosingDelimiterPlacement.NextLine => true,
            ClosingDelimiterPlacement.SameLine => false,
            ClosingDelimiterPlacement.Preserve => gap.IndexOfAny(['\r', '\n']) >= 0,
            _ => throw new ArgumentOutOfRangeException(nameof(placement))
        };

        if (closeOnNextLine)
        {
            if (hasInlineBlockComment)
            {
                AppendInlineBlockComment(output, gap, commentStart, commentLength, previous, options, closeOnNextLine: true);
            }

            output.Append(GetNewLine(gap, options.NewLine, sourceNewLine));
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        }
        else if (hasInlineBlockComment)
        {
            AppendInlineBlockComment(output, gap, commentStart, commentLength, previous, options, closeOnNextLine: false);
        }
        else
        {
            AppendSameLineClosingDelimiterGap(output, gap, previous, next, options);
        }

        return true;
    }

    private static void AppendSameLineClosingDelimiterGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        FormatOptions options)
    {
        if (next.IsKind(SyntaxKind.CloseBraceToken))
        {
            output.Append(' ');
            return;
        }

        string? spacing = SpacingBetween(previous, next, options);
        if (spacing != null)
        {
            output.Append(spacing);
        }
        else if (gap.IndexOfAny(['\r', '\n']) < 0)
        {
            output.Append(gap);
        }
        else if (next.IsKind(SyntaxKind.CloseBraceToken))
        {
            output.Append(' ');
        }
    }

    private static bool TryGetClosingDelimiterInfo(
        SyntaxToken token,
        out SyntaxToken openToken,
        out WrappingCategory category,
        out bool hasItems,
        out SwitchExpressionSyntax? switchExpression)
    {
        switchExpression = null;
        switch (token.Parent)
        {
            case ArgumentListSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.Arguments;
                hasItems = list.Arguments.Count > 0;
                return true;
            case BracketedArgumentListSyntax list when list.CloseBracketToken == token:
                openToken = list.OpenBracketToken;
                category = WrappingCategory.ElementArguments;
                hasItems = list.Arguments.Count > 0;
                return true;
            case BracketedParameterListSyntax list when list.CloseBracketToken == token:
                openToken = list.OpenBracketToken;
                category = WrappingCategory.Parameters;
                hasItems = list.Parameters.Count > 0;
                return true;
            case ParameterListSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.Parameters;
                hasItems = list.Parameters.Count > 0;
                return true;
            case AttributeArgumentListSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.AttributeArguments;
                hasItems = list.Arguments.Count > 0;
                return true;
            case AttributeListSyntax list when list.CloseBracketToken == token:
                openToken = list.OpenBracketToken;
                category = WrappingCategory.AttributeLists;
                hasItems = list.Attributes.Count > 0;
                return true;
            case TypeArgumentListSyntax list when list.GreaterThanToken == token:
                openToken = list.LessThanToken;
                category = WrappingCategory.TypeArguments;
                hasItems = list.Arguments.Count > 0;
                return true;
            case FunctionPointerParameterListSyntax list when list.GreaterThanToken == token:
                openToken = list.LessThanToken;
                category = WrappingCategory.FunctionPointerParameters;
                hasItems = list.Parameters.Count > 0;
                return true;
            case TypeParameterListSyntax list when list.GreaterThanToken == token:
                openToken = list.LessThanToken;
                category = WrappingCategory.TypeParameters;
                hasItems = list.Parameters.Count > 0;
                return true;
            case TupleExpressionSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.TupleExpressions;
                hasItems = list.Arguments.Count > 0;
                return true;
            case TupleTypeSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.TupleTypes;
                hasItems = list.Elements.Count > 0;
                return true;
            case CollectionExpressionSyntax list when list.CloseBracketToken == token:
                openToken = list.OpenBracketToken;
                category = WrappingCategory.CollectionExpressions;
                hasItems = list.Elements.Count > 0;
                return true;
            case InitializerExpressionSyntax list when list.CloseBraceToken == token:
                openToken = list.OpenBraceToken;
                category = list.Kind() switch
                {
                    SyntaxKind.ObjectInitializerExpression => WrappingCategory.ObjectInitializer,
                    SyntaxKind.ArrayInitializerExpression => WrappingCategory.ArrayInitializer,
                    SyntaxKind.CollectionInitializerExpression => WrappingCategory.CollectionInitializer,
                    SyntaxKind.WithInitializerExpression => WrappingCategory.WithExpressions,
                    _ => WrappingCategory.CollectionInitializer
                };
                hasItems = list.Expressions.Count > 0;
                return true;
            case AnonymousObjectCreationExpressionSyntax list when list.CloseBraceToken == token:
                openToken = list.OpenBraceToken;
                category = WrappingCategory.AnonymousObjectInitializer;
                hasItems = list.Initializers.Count > 0;
                return true;
            case EnumDeclarationSyntax list when list.CloseBraceToken == token:
                openToken = list.OpenBraceToken;
                category = WrappingCategory.EnumMembers;
                hasItems = list.Members.Count > 0;
                return true;
            case PropertyPatternClauseSyntax list when list.CloseBraceToken == token:
                openToken = list.OpenBraceToken;
                category = WrappingCategory.PropertyPatterns;
                hasItems = list.Subpatterns.Count > 0;
                return true;
            case ListPatternSyntax list when list.CloseBracketToken == token:
                openToken = list.OpenBracketToken;
                category = WrappingCategory.ListPatterns;
                hasItems = list.Patterns.Count > 0;
                return true;
            case PositionalPatternClauseSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.PositionalPatterns;
                hasItems = list.Subpatterns.Count > 0;
                return true;
            case ParenthesizedExpressionSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.ParenthesizedExpressions;
                hasItems = true;
                return true;
            case ParenthesizedPatternSyntax list when list.CloseParenToken == token:
                openToken = list.OpenParenToken;
                category = WrappingCategory.Patterns;
                hasItems = true;
                return true;
            case SwitchExpressionSyntax list when list.CloseBraceToken == token:
                openToken = list.OpenBraceToken;
                category = WrappingCategory.SwitchExpressions;
                hasItems = list.Arms.Count > 0;
                switchExpression = list;
                return true;
            default:
                openToken = default;
                category = default;
                hasItems = false;
                return false;
        }
    }

    private static bool ShouldWrapList(
        SyntaxToken token,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode>? assignmentWrapCandidates = null)
    {
        if ((token.Parent is CollectionExpressionSyntax collectionExpression
                && collectionExpression.Elements.Count == 0)
            || (token.Parent is AttributeListSyntax attributeList
                && attributeList.Attributes.Count == 1))
        {
            return false;
        }

        if (token.Parent is TypeArgumentListSyntax typeArgumentList
            && typeArgumentList.Arguments.All(argument => argument is OmittedTypeArgumentSyntax))
        {
            return false;
        }

        ListWrapStyle style = GetListWrapStyle(token, options);
        if (style == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        if (style != ListWrapStyle.WrapWhenNeeded || token.Parent == null)
        {
            return false;
        }

        if (assignmentWrapCandidates != null
            && TryGetAssignmentWrapCandidateForNode(
                token.Parent,
                source,
                options,
                assignmentWrapCandidates,
                out AssignmentWrapCandidate candidate))
        {
            if (candidate.Node == token.Parent)
            {
                return true;
            }

            if (candidate.Node.Span.Contains(token.Parent.Span))
            {
                int nestedWidth = GetEffectiveWidth(GetListWidth(token, options), options.LineWidth);
                if (nestedWidth == 0)
                {
                    return false;
                }

                int depth = GetSyntaxDepth(candidate.Node) + 1 + GetSwitchSectionIndent(token);
                return EstimateNodeWidth(
                    token.Parent,
                    GetIndentColumns(depth, options),
                    source,
                    options) > nestedWidth;
            }
        }

        int width = GetListWidth(token, options);
        if (token.Parent is ParameterListSyntax parameterList
            && options.Wrapping.Widths.ContainsKey(WrappingCategory.Parameters))
        {
            return ExceedsParameterWidth(parameterList, source, width, options);
        }

        return ExceedsRenderedWidth(token.Parent, source, width, options);
    }

    private static bool ExceedsRenderedWidth(
        SyntaxNode node,
        string source,
        int lineWidth,
        FormatOptions options)
    {
        if (lineWidth == 0 || HasLineBreak(source, node.SpanStart, node.Span.End))
        {
            return false;
        }

        int lineStart = node.SpanStart;
        while (lineStart > 0 && source[lineStart - 1] != '\r' && source[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        ReadOnlySpan<char> prefix = source.AsSpan(lineStart, node.SpanStart - lineStart);
        int syntaxDepth = GetSyntaxDepth(node);
        int conditionalContinuationDepth = GetConditionalContinuationDepth(node, source);
        int continuationDepth = syntaxDepth + conditionalContinuationDepth;
        int leadingWhitespaceLength = 0;
        while (leadingWhitespaceLength < prefix.Length
            && char.IsWhiteSpace(prefix[leadingWhitespaceLength]))
        {
            leadingWhitespaceLength++;
        }

        long baseIndent = conditionalContinuationDepth > 0
            ? GetIndentColumns(continuationDepth, options)
                + AdvanceColumn(prefix[leadingWhitespaceLength..], 0, options.TabWidth)
            : IsWhitespace(prefix)
                ? GetIndentColumns(syntaxDepth, options)
                : AdvanceColumn(prefix, 0, options.TabWidth);
        long renderedWidth = EstimateNodeWidth(node, baseIndent, source, options);
        return renderedWidth > lineWidth;
    }

    private static int GetConditionalContinuationDepth(SyntaxNode node, string source)
    {
        int depth = 0;
        for (SyntaxNode? ancestor = node.Parent; ancestor != null; ancestor = ancestor.Parent)
        {
            if (ancestor is ConditionalExpressionSyntax conditional)
            {
                if (conditional.WhenTrue.Span.Contains(node.Span)
                    && HasLineBreak(source, conditional.QuestionToken.Span.End, conditional.WhenTrue.SpanStart))
                {
                    depth++;
                }
                else if (conditional.WhenFalse.Span.Contains(node.Span)
                    && HasLineBreak(source, conditional.ColonToken.Span.End, conditional.WhenFalse.SpanStart))
                {
                    depth++;
                }
            }
        }

        return depth;
    }

    private static bool ShouldWrapIsExpression(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not BinaryExpressionSyntax expression
            || expression.OperatorToken != token
            || !token.IsKind(SyntaxKind.IsKeyword))
        {
            return false;
        }

        if (options.Wrapping.IsExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.IsExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.IsExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapAsExpression(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not BinaryExpressionSyntax expression
            || expression.OperatorToken != token
            || !token.IsKind(SyntaxKind.AsKeyword))
        {
            return false;
        }

        if (options.Wrapping.AsExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.AsExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.AsExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapWithExpression(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not WithExpressionSyntax expression
            || expression.WithKeyword != token)
        {
            return false;
        }

        if (options.Wrapping.WithExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.WithExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.WithExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapCheckedExpression(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not CheckedExpressionSyntax expression
            || expression.Keyword != token)
        {
            return false;
        }

        if (options.Wrapping.CheckedExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.CheckedExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.CheckedExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapDefaultExpression(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not DefaultExpressionSyntax expression
            || expression.Keyword != token)
        {
            return false;
        }

        if (options.Wrapping.DefaultExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.DefaultExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.DefaultExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapStackAllocExpression(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not StackAllocArrayCreationExpressionSyntax expression
            || expression.StackAllocKeyword != token)
        {
            return false;
        }

        if (options.Wrapping.StackAllocExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.StackAllocExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.StackAllocExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapNewExpression(
        SyntaxToken token,
        string source,
        FormatOptions options,
        int depth)
    {
        SyntaxNode? expression = token.Parent;
        bool isNewKeyword = expression is ObjectCreationExpressionSyntax objectCreation
                && objectCreation.NewKeyword == token
            || expression is ImplicitObjectCreationExpressionSyntax implicitObjectCreation
                && implicitObjectCreation.NewKeyword == token
            || expression is AnonymousObjectCreationExpressionSyntax anonymousObjectCreation
                && anonymousObjectCreation.NewKeyword == token
            || expression is ArrayCreationExpressionSyntax arrayCreation
                && arrayCreation.NewKeyword == token;
        if (!isNewKeyword)
        {
            return false;
        }

        if (options.Wrapping.NewExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.NewExpressions == ListWrapStyle.WrapWhenNeeded
            && expression != null
            && ExceedsWidthAtContinuation(
                expression,
                token,
                source,
                options.Wrapping.GetWidth(WrappingCategory.NewExpressions, options.LineWidth),
                options,
                depth);
    }

    private static bool ShouldWrapThrowOperand(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not ThrowExpressionSyntax expression || expression.ThrowKeyword != token)
        {
            return false;
        }

        if (options.Wrapping.ThrowExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.ThrowExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.ThrowExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapPrefixKeywordOperand(SyntaxToken token, string source, FormatOptions options)
    {
        SyntaxNode? expression = token.Parent;
        bool isPrefixKeyword = expression is SizeOfExpressionSyntax sizeOf && sizeOf.Keyword == token
            || expression is TypeOfExpressionSyntax typeOf && typeOf.Keyword == token
            || token.Text == "nameof"
                && expression is IdentifierNameSyntax identifier
                && identifier.Parent is InvocationExpressionSyntax invocation
                && invocation.Expression == identifier;
        if (!isPrefixKeyword)
        {
            return false;
        }

        if (options.Wrapping.PrefixKeywordExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.PrefixKeywordExpressions == ListWrapStyle.WrapWhenNeeded
            && expression != null
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.PrefixKeywordExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapPrefixUnaryOperand(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not PrefixUnaryExpressionSyntax expression || expression.OperatorToken != token)
        {
            return false;
        }

        if (options.Wrapping.PrefixUnaryExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.PrefixUnaryExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.PrefixUnaryExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapAwaitOperand(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not AwaitExpressionSyntax expression || expression.AwaitKeyword != token)
        {
            return false;
        }

        if (options.Wrapping.AwaitExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.AwaitExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.AwaitExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapCastOperand(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not CastExpressionSyntax cast || cast.CloseParenToken != token)
        {
            return false;
        }

        if (options.Wrapping.CastExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.CastExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(cast, source, options.Wrapping.GetWidth(WrappingCategory.CastExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapExpressionBody(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not ArrowExpressionClauseSyntax clause || clause.ArrowToken != token)
        {
            return false;
        }

        if (options.Wrapping.ExpressionBodies == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.ExpressionBodies == ListWrapStyle.WrapWhenNeeded
            && clause.Parent != null
            && ExceedsWidth(clause.Parent, source, options.Wrapping.GetWidth(WrappingCategory.ExpressionBodies, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapLambdaBody(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not LambdaExpressionSyntax lambda
            || lambda.ArrowToken != token
            || lambda.Body is not ExpressionSyntax)
        {
            return false;
        }

        if (options.Wrapping.LambdaBodies == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.LambdaBodies == ListWrapStyle.WrapWhenNeeded
            && (HasLineBreak(source, lambda.ArrowToken.Span.End, lambda.Body.SpanStart)
                || ExceedsWidth(lambda, source, options.Wrapping.GetWidth(WrappingCategory.LambdaBodies, options.LineWidth), options.TabWidth));
    }

    private static bool ShouldWrapConditionalExpression(
        SyntaxToken token,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates)
    {
        if (token.Parent is ConditionalExpressionSyntax expression)
        {
            if (expression.QuestionToken != token && expression.ColonToken != token)
            {
                return false;
            }

            SyntaxNode root = expression;
            while (root.Parent is ConditionalExpressionSyntax parent
                && (parent.Condition == root || parent.WhenTrue == root || parent.WhenFalse == root))
            {
                root = parent;
            }

            return options.Wrapping.ConditionalExpressions == ListWrapStyle.OnePerLine
                || options.Wrapping.ConditionalExpressions == ListWrapStyle.WrapWhenNeeded
                    && (HasLineBreak(source, root.SpanStart, root.Span.End)
                        || HasWrappedDescendantBreak(root, source, options, assignmentWrapCandidates)
                        || ExceedsWidth(root, source, options.Wrapping.GetWidth(WrappingCategory.ConditionalExpressions, options.LineWidth), options.TabWidth));
        }

        return false;
    }

    private static bool HasWrappedDescendantBreak(
        SyntaxNode root,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates)
    {
        foreach (SyntaxToken token in root.DescendantTokens())
        {
            if ((token.IsKind(SyntaxKind.OpenParenToken)
                    || token.IsKind(SyntaxKind.OpenBracketToken)
                    || token.IsKind(SyntaxKind.LessThanToken)
                    || token.IsKind(SyntaxKind.OpenBraceToken))
                && ShouldWrapList(token, source, options, assignmentWrapCandidates))
            {
                return true;
            }

            if (token.Parent is BinaryExpressionSyntax binary
                && binary.OperatorToken == token
                && ShouldWrapBinaryExpression(token, source, options, assignmentWrapCandidates))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ShouldWrapSwitchExpressionStart(SyntaxToken previous, string source, FormatOptions options)
    {
        return previous.IsKind(SyntaxKind.OpenBraceToken)
            && previous.Parent is SwitchExpressionSyntax expression
            && ShouldWrapSwitchExpression(expression, source, options);
    }

    private static bool ShouldWrapSwitchExpression(SyntaxToken previous, string source, FormatOptions options)
    {
        if (previous.IsKind(SyntaxKind.CommaToken)
            && previous.Parent is SwitchExpressionSyntax expression)
        {
            return ShouldWrapSwitchExpression(expression, source, options);
        }

        return false;
    }

    private static bool ShouldWrapSwitchExpressionEnd(SyntaxToken next, string source, FormatOptions options)
    {
        return next.IsKind(SyntaxKind.CloseBraceToken)
            && next.Parent is SwitchExpressionSyntax expression
            && ShouldWrapSwitchExpression(expression, source, options);
    }

    private static bool ShouldWrapSwitchExpression(SwitchExpressionSyntax expression, string source, FormatOptions options)
    {
        return options.Wrapping.SwitchExpressions == ListWrapStyle.OnePerLine
            || options.Wrapping.SwitchExpressions == ListWrapStyle.WrapWhenNeeded
                && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.SwitchExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool ShouldWrapAssignment(
        SyntaxToken token,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates)
    {
        if (token.Parent is AssignmentExpressionSyntax expression && expression.OperatorToken == token)
        {
            SyntaxNode root = expression;
            while (root.Parent is AssignmentExpressionSyntax parent
                && (parent.Left == root || parent.Right == root))
            {
                root = parent;
            }

            if (options.Wrapping.Assignments == ListWrapStyle.OnePerLine)
            {
                return true;
            }

            if (options.Wrapping.Assignments != ListWrapStyle.WrapWhenNeeded)
            {
                return false;
            }

            bool authoredBreak = HasLineBreak(source, expression.Left.Span.End, expression.OperatorToken.SpanStart);
            bool preserveLeft = options.Wrapping.AssignmentBreakPreference == AssignmentBreakPreference.PreserveLeft;
            bool exceedsWidth = preserveLeft
                ? root is AssignmentExpressionSyntax assignment
                    && ExceedsAssignmentWidth(
                        assignment,
                        source,
                        GetEffectiveWidth(
                            options.Wrapping.GetWidth(WrappingCategory.Assignments, options.LineWidth),
                            options.LineWidth),
                        options.TabWidth)
                : ExceedsWidth(
                    root,
                    source,
                    options.Wrapping.GetWidth(WrappingCategory.Assignments, options.LineWidth),
                    options.TabWidth);
            return authoredBreak
                || exceedsWidth && !ShouldPreserveAssignmentLeft(root, options, assignmentWrapCandidates);
        }

        return false;
    }

    private static bool ShouldPreserveAssignmentLeft(
        SyntaxNode root,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates)
    {
        return options.Wrapping.AssignmentBreakPreference == AssignmentBreakPreference.PreserveLeft
            && root is AssignmentExpressionSyntax assignment
            && assignmentWrapCandidates.ContainsKey(assignment);
    }

    private static bool TryGetAssignmentWrapCandidateForNode(
        SyntaxNode? node,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates,
        out AssignmentWrapCandidate candidate)
    {
        candidate = default;
        if (node == null
            || options.Wrapping.AssignmentBreakPreference != AssignmentBreakPreference.PreserveLeft)
        {
            return false;
        }

        for (SyntaxNode? ancestor = node; ancestor != null; ancestor = ancestor.Parent)
        {
            if (ancestor is AssignmentExpressionSyntax assignment
                && assignment.Right.Span.Contains(node.Span))
            {
                if (assignmentWrapCandidates.TryGetValue(assignment, out SyntaxNode? selected))
                {
                    candidate = new AssignmentWrapCandidate(selected, AddedLines: 0, CategoryOrder: 0);
                    return true;
                }

                return false;
            }
        }

        return false;
    }

    private static bool TryGetAssignmentPrefixExtra(AssignmentExpressionSyntax assignment, out int extra)
    {
        if (assignment.Parent is ExpressionStatementSyntax statement && statement.Expression == assignment)
        {
            extra = 0;
            return true;
        }

        if (assignment.Parent is ReturnStatementSyntax returnStatement && returnStatement.Expression == assignment)
        {
            extra = "return ".Length;
            return true;
        }

        if (assignment.Parent is ThrowStatementSyntax throwStatement && throwStatement.Expression == assignment)
        {
            extra = "throw ".Length;
            return true;
        }

        extra = 0;
        return false;
    }

    private static AssignmentWrapCandidate? SelectAssignmentWrapCandidate(
        AssignmentExpressionSyntax assignment,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<int, (WrappingCategory Category, int Index)> closingDelimiterIndexes)
    {
        if (options.Wrapping.AssignmentBreakPreference != AssignmentBreakPreference.PreserveLeft
            || options.Wrapping.Assignments != ListWrapStyle.WrapWhenNeeded)
        {
            return null;
        }

        int assignmentLimit = GetEffectiveWidth(
            options.Wrapping.GetWidth(WrappingCategory.Assignments, options.LineWidth),
            options.LineWidth);
        if (assignmentLimit == 0
            || HasLineBreak(source, assignment.Left.Span.End, assignment.OperatorToken.SpanStart)
            || !ExceedsAssignmentWidth(assignment, source, assignmentLimit, options.TabWidth))
        {
            return null;
        }

        if (!TryGetAssignmentPrefixExtra(assignment, out int prefixExtra))
        {
            return null;
        }

        int depth = GetSyntaxDepth(assignment) + GetSwitchSectionIndent(assignment.GetFirstToken());
        long baseIndent = GetIndentColumns(depth, options);
        long prefixIndent = baseIndent + prefixExtra;
        long continuationIndent = GetIndentColumns(depth + 1, options);

        AssignmentWrapCandidate? best = null;
        foreach (ArgumentListSyntax list in assignment.Right.DescendantNodesAndSelf().OfType<ArgumentListSyntax>())
        {
            if (list.Arguments.Count == 0 || IsNameofArgumentList(list))
            {
                continue;
            }

            ListWrapStyle style = options.Wrapping.Arguments;
            int listWidth = options.Wrapping.GetWidth(WrappingCategory.Arguments, options.LineWidth);
            bool requested = style == ListWrapStyle.OnePerLine
                || style == ListWrapStyle.WrapWhenNeeded;
            int listLimit = GetEffectiveWidth(listWidth, assignmentLimit);
            bool closeOnNextLine = CandidateClosingDelimiterMovesToNextLine(
                list.OpenParenToken,
                WrappingCategory.Arguments,
                closingDelimiterIndexes,
                options);
            long prefixWidth = EstimateAssignmentPrefixWidth(
                assignment,
                list.OpenParenToken.Span.End,
                prefixIndent,
                source,
                options);
            if (!requested
                || !CandidatePrefixFits(assignment, list.OpenParenToken.Span.End, prefixIndent, assignmentLimit, source, options)
                || listLimit > 0 && prefixWidth > listLimit
                || !CandidateListTriviaFits(
                    list.Arguments,
                    list.OpenParenToken,
                    list.CloseParenToken,
                    assignment,
                    prefixIndent,
                    listLimit,
                    source,
                    options)
                || !CandidateArgumentsFit(
                    list,
                    continuationIndent,
                    listLimit,
                    source,
                    options)
                || closeOnNextLine
                    && !CandidateClosingDelimiterFits(list.GetLastToken(), baseIndent, listLimit, options)
                || !closeOnNextLine
                    && !CandidateInlineClosingDelimiterFits(
                        list.Arguments,
                        list.GetLastToken(),
                        assignment,
                        continuationIndent,
                        listLimit,
                        assignmentLimit,
                        source,
                        options)
                || !CandidateSuffixFits(list, assignment, baseIndent, assignmentLimit, source, options))
            {
                continue;
            }

            SyntaxToken openToken = list.GetFirstToken();
            ReadOnlySpan<char> openGap = source.AsSpan(
                openToken.Span.End,
                list.Arguments[0].SpanStart - openToken.Span.End);
            int addedLines = list.Arguments.Count - 1
                + (ContainsCommentTrivia(openGap) ? 0 : 1)
                + (closeOnNextLine ? 1 : 0);
            var candidate = new AssignmentWrapCandidate(list, addedLines, CategoryOrder: 0);
            best = ChooseAssignmentWrapCandidate(best, candidate);
        }

        foreach (BracketedArgumentListSyntax list in assignment.Right.DescendantNodesAndSelf().OfType<BracketedArgumentListSyntax>())
        {
            if (list.Arguments.Count == 0)
            {
                continue;
            }

            ListWrapStyle style = options.Wrapping.ElementArguments;
            int listWidth = options.Wrapping.GetWidth(WrappingCategory.ElementArguments, options.LineWidth);
            bool requested = style == ListWrapStyle.OnePerLine
                || style == ListWrapStyle.WrapWhenNeeded;
            int listLimit = GetEffectiveWidth(listWidth, assignmentLimit);
            bool closeOnNextLine = CandidateClosingDelimiterMovesToNextLine(
                list.OpenBracketToken,
                WrappingCategory.ElementArguments,
                closingDelimiterIndexes,
                options);
            long prefixWidth = EstimateAssignmentPrefixWidth(
                assignment,
                list.OpenBracketToken.Span.End,
                prefixIndent,
                source,
                options);
            if (!requested
                || !CandidatePrefixFits(assignment, list.OpenBracketToken.Span.End, prefixIndent, assignmentLimit, source, options)
                || listLimit > 0 && prefixWidth > listLimit
                || !CandidateListTriviaFits(
                    list.Arguments,
                    list.OpenBracketToken,
                    list.CloseBracketToken,
                    assignment,
                    prefixIndent,
                    listLimit,
                    source,
                    options)
                || !CandidateArgumentsFit(
                    list,
                    continuationIndent,
                    listLimit,
                    source,
                    options)
                || closeOnNextLine
                    && !CandidateClosingDelimiterFits(list.GetLastToken(), baseIndent, listLimit, options)
                || !closeOnNextLine
                    && !CandidateInlineClosingDelimiterFits(
                        list.Arguments,
                        list.GetLastToken(),
                        assignment,
                        continuationIndent,
                        listLimit,
                        assignmentLimit,
                        source,
                        options)
                || !CandidateSuffixFits(list, assignment, baseIndent, assignmentLimit, source, options))
            {
                continue;
            }

            SyntaxToken openToken = list.GetFirstToken();
            ReadOnlySpan<char> openGap = source.AsSpan(
                openToken.Span.End,
                list.Arguments[0].SpanStart - openToken.Span.End);
            int addedLines = list.Arguments.Count - 1
                + (ContainsCommentTrivia(openGap) ? 0 : 1)
                + (closeOnNextLine ? 1 : 0);
            var candidate = new AssignmentWrapCandidate(list, addedLines, CategoryOrder: 0);
            best = ChooseAssignmentWrapCandidate(best, candidate);
        }

        foreach (ParenthesizedExpressionSyntax expression in assignment.Right.DescendantNodesAndSelf().OfType<ParenthesizedExpressionSyntax>())
        {
            ListWrapStyle style = options.Wrapping.ParenthesizedExpressions;
            int expressionWidth = options.Wrapping.GetWidth(WrappingCategory.ParenthesizedExpressions, options.LineWidth);
            int expressionLimit = GetEffectiveWidth(expressionWidth, assignmentLimit);
            long prefixWidth = EstimateAssignmentPrefixWidth(
                assignment,
                expression.OpenParenToken.Span.End,
                prefixIndent,
                source,
                options);
            bool requested = style == ListWrapStyle.OnePerLine
                || style == ListWrapStyle.WrapWhenNeeded;
            if (!requested
                || !CandidatePrefixFits(assignment, expression.OpenParenToken.Span.End, prefixIndent, assignmentLimit, source, options)
                || expressionLimit > 0 && prefixWidth > expressionLimit
                || !CandidateParenthesizedTriviaFits(
                    expression,
                    assignment,
                    prefixIndent,
                    expressionLimit,
                    source,
                    options)
                || !CandidateExpressionFits(
                    expression.Expression,
                    continuationIndent,
                    expressionLimit,
                    source,
                    options)
                || !CandidateClosingDelimiterFits(expression.CloseParenToken, baseIndent, expressionLimit, options)
                || !CandidateSuffixFits(expression, assignment, baseIndent, assignmentLimit, source, options))
            {
                continue;
            }

            ReadOnlySpan<char> openGap = source.AsSpan(
                expression.OpenParenToken.Span.End,
                expression.Expression.SpanStart - expression.OpenParenToken.Span.End);
            int addedLines = ContainsCommentTrivia(openGap) ? 1 : 2;
            var candidate = new AssignmentWrapCandidate(expression, addedLines, CategoryOrder: 1);
            best = ChooseAssignmentWrapCandidate(best, candidate);
        }

        int binaryWidth = options.Wrapping.GetWidth(WrappingCategory.BinaryExpressions, options.LineWidth);
        int binaryLimit = GetEffectiveWidth(binaryWidth, assignmentLimit);
        foreach (BinaryExpressionSyntax expression in assignment.Right.DescendantNodesAndSelf().OfType<BinaryExpressionSyntax>())
        {
            if (expression.Parent is BinaryExpressionSyntax parent
                && (parent.Left == expression || parent.Right == expression))
            {
                continue;
            }

            ListWrapStyle style = options.Wrapping.BinaryExpressions;
            bool requested = style == ListWrapStyle.OnePerLine
                || style == ListWrapStyle.WrapWhenNeeded;
            long rightWidth = AdvanceColumn(expression.OperatorToken.Text.AsSpan(), continuationIndent, options.TabWidth);
            string? operatorSpacing = SpacingBetween(expression.OperatorToken, expression.Right.GetFirstToken(), options);
            if (operatorSpacing != null)
            {
                rightWidth = AdvanceColumn(operatorSpacing.AsSpan(), rightWidth, options.TabWidth);
            }

            rightWidth = EstimateNodeWidth(expression.Right, rightWidth, source, options);
            long prefixWidth = EstimateAssignmentPrefixWidth(
                assignment,
                expression.Left.Span.End,
                prefixIndent,
                source,
                options);
            if (!requested
                || !CandidatePrefixFits(assignment, expression.Left.Span.End, prefixIndent, assignmentLimit, source, options)
                || binaryLimit > 0 && (prefixWidth > binaryLimit || rightWidth > binaryLimit)
                || !CandidateSuffixFits(expression, assignment, continuationIndent, assignmentLimit, source, options))
            {
                continue;
            }

            var candidate = new AssignmentWrapCandidate(expression, 1, CategoryOrder: 2);
            best = ChooseAssignmentWrapCandidate(best, candidate);
        }

        return best;
    }

    private static AssignmentWrapCandidate ChooseAssignmentWrapCandidate(
        AssignmentWrapCandidate? current,
        AssignmentWrapCandidate candidate)
    {
        if (!current.HasValue
            || candidate.AddedLines < current.Value.AddedLines
            || candidate.AddedLines == current.Value.AddedLines
                && (candidate.CategoryOrder < current.Value.CategoryOrder
                    || candidate.CategoryOrder == current.Value.CategoryOrder
                        && candidate.Node.SpanStart < current.Value.Node.SpanStart))
        {
            return candidate;
        }

        return current.Value;
    }

    private static bool CandidateClosingDelimiterMovesToNextLine(
        SyntaxToken openToken,
        WrappingCategory category,
        IReadOnlyDictionary<int, (WrappingCategory Category, int Index)> closingDelimiterIndexes,
        FormatOptions options)
    {
        if (!closingDelimiterIndexes.TryGetValue(openToken.SpanStart, out (WrappingCategory Category, int Index) identity))
        {
            return true;
        }

        if (!options.Wrapping.ClosingDelimiterOverrides.TryGetValue(
                (identity.Category, identity.Index),
                out ClosingDelimiterPlacement placement)
            && !options.Wrapping.ClosingDelimiters.TryGetValue(category, out placement))
        {
            return true;
        }

        return placement == ClosingDelimiterPlacement.NextLine;
    }

    private static bool CandidateInlineClosingDelimiterFits<TNode>(
        SeparatedSyntaxList<TNode> items,
        SyntaxToken closeToken,
        AssignmentExpressionSyntax assignment,
        long continuationIndent,
        int listWidth,
        int assignmentWidth,
        string source,
        FormatOptions options)
        where TNode : SyntaxNode
    {
        SyntaxToken lastItem = items[items.Count - 1].GetFirstToken();
        if (!TokenRangeFits(lastItem, closeToken, continuationIndent, listWidth, source, options))
        {
            return false;
        }

        return TokenRangeFits(
            lastItem,
            GetAssignmentEndToken(assignment),
            continuationIndent,
            assignmentWidth,
            source,
            options);
    }

    private static bool TokenRangeFits(
        SyntaxToken first,
        SyntaxToken last,
        long indentation,
        int width,
        string source,
        FormatOptions options)
    {
        long rangeWidth = EstimateTokenRangeWidth(first, last, indentation, source, options);
        if (rangeWidth <= width)
        {
            return true;
        }

        for (SyntaxToken token = first; token.RawKind != 0; token = token.GetNextToken())
        {
            if (AdvanceColumn(token.Text.AsSpan(), 0, options.TabWidth) > width)
            {
                return true;
            }

            if (token == last)
            {
                break;
            }
        }

        return false;
    }

    private static SyntaxToken GetAssignmentEndToken(AssignmentExpressionSyntax assignment)
    {
        if (assignment.Parent is ExpressionStatementSyntax statement && statement.Expression == assignment)
        {
            return statement.SemicolonToken;
        }

        if (assignment.Parent is ReturnStatementSyntax returnStatement && returnStatement.Expression == assignment)
        {
            return returnStatement.SemicolonToken;
        }

        if (assignment.Parent is ThrowStatementSyntax throwStatement && throwStatement.Expression == assignment)
        {
            return throwStatement.SemicolonToken;
        }

        return assignment.GetLastToken();
    }

    private static bool CandidateClosingDelimiterFits(
        SyntaxToken closeToken,
        long indentation,
        int width,
        FormatOptions options)
    {
        return width == 0
            || AdvanceColumn(closeToken.Text.AsSpan(), indentation, options.TabWidth) <= width
            || AdvanceColumn(closeToken.Text.AsSpan(), 0, options.TabWidth) > width;
    }

    private static bool CandidateSuffixFits(
        SyntaxNode candidate,
        AssignmentExpressionSyntax assignment,
        long indentation,
        int width,
        string source,
        FormatOptions options)
    {
        SyntaxToken first = candidate.GetLastToken();
        SyntaxToken last = assignment.GetLastToken();
        if (assignment.Parent is ExpressionStatementSyntax statement && statement.Expression == assignment)
        {
            last = statement.SemicolonToken;
        }
        else if (assignment.Parent is ReturnStatementSyntax returnStatement && returnStatement.Expression == assignment)
        {
            last = returnStatement.SemicolonToken;
        }
        else if (assignment.Parent is ThrowStatementSyntax throwStatement && throwStatement.Expression == assignment)
        {
            last = throwStatement.SemicolonToken;
        }

        if (first == last)
        {
            return true;
        }

        long suffixWidth = EstimateTokenRangeWidth(first, last, indentation, source, options);
        if (suffixWidth <= width)
        {
            return true;
        }

        for (SyntaxToken token = first; token.RawKind != 0; token = token.GetNextToken())
        {
            if (AdvanceColumn(token.Text.AsSpan(), 0, options.TabWidth) > width)
            {
                return true;
            }

            if (token == last)
            {
                break;
            }
        }

        return false;
    }

    private static long EstimateTokenRangeWidth(
        SyntaxToken first,
        SyntaxToken last,
        long baseIndent,
        string source,
        FormatOptions options)
    {
        long column = baseIndent;
        long maxColumn = column;
        SyntaxToken previous = default;
        for (SyntaxToken token = first; token.RawKind != 0; token = token.GetNextToken())
        {
            if (previous.RawKind != 0)
            {
                ReadOnlySpan<char> gap = source.AsSpan(previous.Span.End, token.SpanStart - previous.Span.End);
                if (gap.ContainsAny((char)13, (char)10))
                {
                    maxColumn = Math.Max(maxColumn, column);
                    column = baseIndent;
                }

                string? spacing = ContainsCommentTrivia(gap) ? null : SpacingBetween(previous, token, options);
                if (spacing != null)
                {
                    column = AdvanceColumn(spacing.AsSpan(), column, options.TabWidth);
                }
                else if (!gap.ContainsAny((char)13, (char)10))
                {
                    column = AdvanceColumn(gap, column, options.TabWidth);
                }
            }

            column = AdvanceColumn(token.Text.AsSpan(), column, options.TabWidth);
            maxColumn = Math.Max(maxColumn, column);
            previous = token;
            if (token == last)
            {
                break;
            }
        }

        return maxColumn;
    }

    private static bool ContainsCommentTrivia(ReadOnlySpan<char> text)
    {
        for (int index = 0; index + 1 < text.Length; index++)
        {
            if (text[index] == '/' && (text[index + 1] == '/' || text[index + 1] == '*'))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CandidatePrefixFits(
        AssignmentExpressionSyntax assignment,
        int endPosition,
        long baseIndent,
        int assignmentLimit,
        string source,
        FormatOptions options)
    {
        long width = EstimateAssignmentPrefixWidth(assignment, endPosition, baseIndent, source, options);
        int globalLimit = options.LineWidth;
        return width <= assignmentLimit && (globalLimit == 0 || width <= globalLimit);
    }

    private static bool CandidateExpressionFits(
        SyntaxNode expression,
        long continuationIndent,
        int expressionWidth,
        string source,
        FormatOptions options)
    {
        int effectiveWidth = GetEffectiveWidth(expressionWidth, options.LineWidth);
        return effectiveWidth == 0
            || EstimateNodeWidth(expression, continuationIndent, source, options) <= effectiveWidth
            || ContainsIndivisibleToken(expression, effectiveWidth, options);
    }

    private static bool CandidateParenthesizedTriviaFits(
        ParenthesizedExpressionSyntax expression,
        AssignmentExpressionSyntax assignment,
        long prefixIndent,
        int width,
        string source,
        FormatOptions options)
    {
        ReadOnlySpan<char> openGap = source.AsSpan(
            expression.OpenParenToken.Span.End,
            expression.Expression.SpanStart - expression.OpenParenToken.Span.End);
        if (ContainsCommentTrivia(openGap)
            && EstimateAssignmentPrefixWidth(
                assignment,
                expression.Expression.Span.End,
                prefixIndent,
                source,
                options) > width
            && !ContainsIndivisibleToken(expression.Expression, width, options))
        {
            return false;
        }

        ReadOnlySpan<char> closeGap = source.AsSpan(
            expression.Expression.Span.End,
            expression.CloseParenToken.SpanStart - expression.Expression.Span.End);
        return !ContainsCommentTrivia(closeGap);
    }

    private static bool CandidateListTriviaFits<TNode>(
        SeparatedSyntaxList<TNode> nodes,
        SyntaxToken openToken,
        SyntaxToken closeToken,
        AssignmentExpressionSyntax assignment,
        long baseIndent,
        int width,
        string source,
        FormatOptions options)
        where TNode : SyntaxNode
    {
        if (nodes.Count == 0)
        {
            return false;
        }

        ReadOnlySpan<char> openGap = source.AsSpan(openToken.Span.End, nodes[0].SpanStart - openToken.Span.End);
        if (ContainsCommentTrivia(openGap)
            && EstimateAssignmentPrefixWidth(assignment, nodes[0].Span.End, baseIndent, source, options) > width)
        {
            return false;
        }

        for (int index = 0; index < nodes.SeparatorCount; index++)
        {
            SyntaxToken separator = nodes.GetSeparator(index);
            ReadOnlySpan<char> separatorGap = source.AsSpan(
                separator.Span.End,
                nodes[index + 1].SpanStart - separator.Span.End);
            if (ContainsCommentTrivia(separatorGap))
            {
                return false;
            }
        }

        ReadOnlySpan<char> closingGap = source.AsSpan(nodes[^1].Span.End, closeToken.SpanStart - nodes[^1].Span.End);
        return !ContainsCommentTrivia(closingGap);
    }

    private static bool CandidateArgumentsFit<TArgumentList>(
        TArgumentList list,
        long continuationIndent,
        int listWidth,
        string source,
        FormatOptions options)
        where TArgumentList : SyntaxNode
    {
        int effectiveWidth = GetEffectiveWidth(listWidth, options.LineWidth);
        if (effectiveWidth == 0)
        {
            return true;
        }

        IEnumerable<SyntaxNode> arguments = list switch
        {
            ArgumentListSyntax argumentList => argumentList.Arguments,
            BracketedArgumentListSyntax bracketedArgumentList => bracketedArgumentList.Arguments,
            _ => Array.Empty<SyntaxNode>()
        };
        foreach (SyntaxNode argument in arguments)
        {
            long width = EstimateNodeWidth(argument, continuationIndent, source, options);
            if (width > effectiveWidth && !ContainsIndivisibleToken(argument, effectiveWidth, options))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ContainsIndivisibleToken(SyntaxNode node, int width, FormatOptions options)
    {
        SyntaxToken[] tokens = node.DescendantTokens().ToArray();
        return tokens.Any(token => AdvanceColumn(token.Text.AsSpan(), 0, options.TabWidth) > width);
    }

    private static int GetEffectiveWidth(int categoryWidth, int lineWidth)
    {
        if (categoryWidth == 0)
        {
            return lineWidth;
        }

        return lineWidth == 0 ? categoryWidth : Math.Min(categoryWidth, lineWidth);
    }

    private static long GetIndentColumns(int depth, FormatOptions options)
    {
        return (long)Math.Max(0, depth) * (options.UseTabs ? options.TabWidth : options.IndentSize);
    }

    private static int GetSyntaxDepth(SyntaxNode node)
    {
        int depth = 0;
        foreach (SyntaxNode ancestor in node.Ancestors())
        {
            depth += ancestor.ChildTokens().Count(token =>
                token.IsKind(SyntaxKind.OpenBraceToken) && token.SpanStart < node.SpanStart);
        }

        return depth;
    }

    private static bool IsNameofArgumentList(ArgumentListSyntax list)
    {
        return list.Parent is InvocationExpressionSyntax invocation
            && invocation.ArgumentList == list
            && invocation.Expression is IdentifierNameSyntax identifier
            && string.Equals(identifier.Identifier.ValueText, "nameof", StringComparison.Ordinal);
    }

    private static bool ExceedsAssignmentWidth(
        AssignmentExpressionSyntax assignment,
        string source,
        int width,
        int tabWidth)
    {
        if (width == 0)
        {
            return false;
        }

        SyntaxNode root = assignment;
        while (root.Parent is AssignmentExpressionSyntax parent
            && (parent.Left == root || parent.Right == root))
        {
            root = parent;
        }

        int end = root.Span.End;
        if (root.Parent is ExpressionStatementSyntax statement && statement.Expression == root)
        {
            end = statement.SemicolonToken.Span.End;
        }
        else if (root.Parent is ReturnStatementSyntax returnStatement && returnStatement.Expression == root)
        {
            end = returnStatement.SemicolonToken.Span.End;
        }
        else if (root.Parent is ThrowStatementSyntax throwStatement && throwStatement.Expression == root)
        {
            end = throwStatement.SemicolonToken.Span.End;
        }

        if (HasLineBreak(source, root.SpanStart, end))
        {
            return false;
        }

        int lineStart = root.SpanStart;
        while (lineStart > 0 && source[lineStart - 1] != '\r' && source[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        return AdvanceColumn(source.AsSpan(lineStart, end - lineStart), 0, tabWidth) > width;
    }

    private static long EstimateAssignmentPrefixWidth(
        AssignmentExpressionSyntax assignment,
        int endPosition,
        long baseIndent,
        string source,
        FormatOptions options)
    {
        long column = baseIndent;
        long maxColumn = column;
        SyntaxToken previous = default;
        foreach (SyntaxToken token in assignment.DescendantTokens())
        {
            if (token.SpanStart < assignment.Left.SpanStart)
            {
                continue;
            }

            if (token.SpanStart >= endPosition)
            {
                break;
            }

            if (previous.RawKind != 0)
            {
                ReadOnlySpan<char> gap = source.AsSpan(previous.Span.End, token.SpanStart - previous.Span.End);
                if (token == assignment.OperatorToken)
                {
                    string? spacing = ContainsCommentTrivia(gap) ? null : SpacingBetween(previous, token, options);
                    column = AdvanceColumn(spacing == null ? gap : spacing.AsSpan(), column, options.TabWidth);
                }
                else if (gap.IndexOfAny(['\r', '\n']) >= 0)
                {
                    maxColumn = Math.Max(maxColumn, column);
                    column = baseIndent + (options.UseTabs ? options.TabWidth : options.IndentSize);
                    string? spacing = SpacingBetween(previous, token, options);
                    if (spacing != null)
                    {
                        column = AdvanceColumn(spacing.AsSpan(), column, options.TabWidth);
                    }
                }
                else
                {
                    string? spacing = ContainsCommentTrivia(gap) ? null : SpacingBetween(previous, token, options);
                    ReadOnlySpan<char> renderedGap = spacing == null ? gap : spacing.AsSpan();
                    column = AdvanceColumn(renderedGap, column, options.TabWidth);
                }
            }

            column = AdvanceColumn(token.Text.AsSpan(), column, options.TabWidth);
            maxColumn = Math.Max(maxColumn, column);
            previous = token;
        }

        return maxColumn;
    }

    private static long EstimateNodeWidth(SyntaxNode node, long baseIndent, string source, FormatOptions options)
    {
        long column = baseIndent;
        long maxColumn = column;
        SyntaxToken previous = default;
        foreach (SyntaxToken token in node.DescendantTokens())
        {
            if (previous.RawKind != 0)
            {
                ReadOnlySpan<char> gap = source.AsSpan(previous.Span.End, token.SpanStart - previous.Span.End);
                if (gap.IndexOfAny(['\r', '\n']) >= 0)
                {
                    maxColumn = Math.Max(maxColumn, column);
                    column = baseIndent;
                }

                string? spacing = ContainsCommentTrivia(gap) ? null : SpacingBetween(previous, token, options);
                if (spacing != null)
                {
                    column = AdvanceColumn(spacing.AsSpan(), column, options.TabWidth);
                }
                else if (gap.IndexOfAny(['\r', '\n']) < 0)
                {
                    column = AdvanceColumn(gap, column, options.TabWidth);
                }
            }

            column = AdvanceColumn(token.Text.AsSpan(), column, options.TabWidth);
            maxColumn = Math.Max(maxColumn, column);
            previous = token;
        }

        return maxColumn;
    }

    private static bool ShouldWrapPattern(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is BinaryPatternSyntax expression && expression.OperatorToken == token)
        {
            if (options.Wrapping.Patterns == ListWrapStyle.OnePerLine)
            {
                return true;
            }

            if (options.Wrapping.Patterns != ListWrapStyle.WrapWhenNeeded)
            {
                return false;
            }

            SyntaxNode root = expression;
            while (root.Parent is BinaryPatternSyntax parent
                && (parent.Left == root || parent.Right == root))
            {
                root = parent;
            }

            return ExceedsWidth(root, source, options.Wrapping.GetWidth(WrappingCategory.Patterns, options.LineWidth), options.TabWidth);
        }

        return false;
    }

    private static bool ShouldWrapRangeExpression(SyntaxToken token, string source, FormatOptions options)
    {
        if (token.Parent is not RangeExpressionSyntax expression || expression.OperatorToken != token)
        {
            return false;
        }

        if (options.Wrapping.RangeExpressions == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        return options.Wrapping.RangeExpressions == ListWrapStyle.WrapWhenNeeded
            && ExceedsWidth(expression, source, options.Wrapping.GetWidth(WrappingCategory.RangeExpressions, options.LineWidth), options.TabWidth);
    }

    private static bool TryAppendControlHeaderWrapGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        int depth,
        string indentation,
        FormatOptions options,
        string source,
        string sourceNewLine,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns)
    {
        if (!IsWhitespace(gap)
            || gap.IndexOfAny(['\r', '\n']) >= 0
            || !TryGetControlHeaderForGap(previous, next, out ControlHeaderInfo header)
            || !options.Wrapping.ControlHeaders.TryGetValue(header.Kind, out ControlHeaderWrappingOptions? configured)
            || configured.Style == ListWrapStyle.Preserve
            || !ShouldWrapControlHeaderAtGap(previous, next, header, configured, source, options))
        {
            return false;
        }

        output.Append(GetNewLine(gap, sourceNewLine));
        AppendControlHeaderIndent(
            output,
            indentation,
            next,
            source,
            options,
            depth,
            header,
            configured,
            controlHeaderOpenParenColumns);
        return true;
    }

    private static bool ShouldWrapControlHeaderAtGap(
        SyntaxToken previous,
        SyntaxToken next,
        ControlHeaderInfo header,
        ControlHeaderWrappingOptions configured,
        string source,
        FormatOptions options)
    {
        if (configured.Style == ListWrapStyle.WrapWhenNeeded
            && !ExceedsControlHeaderWidth(header, source, options.LineWidth, options.TabWidth))
        {
            return false;
        }

        if (previous == header.OpenParenToken)
        {
            return true;
        }

        if (next.Parent is BinaryExpressionSyntax binary && binary.OperatorToken == next)
        {
            return true;
        }

        if (next.Parent is BinaryPatternSyntax pattern && pattern.OperatorToken == next)
        {
            return true;
        }

        if (header.Kind == ControlHeaderKind.For
            && previous.IsKind(SyntaxKind.SemicolonToken)
            && previous.Parent == header.Owner)
        {
            return true;
        }

        return header.Kind == ControlHeaderKind.Foreach
            && next.IsKind(SyntaxKind.InKeyword)
            && next.Parent == header.Owner;
    }

    private static bool ExceedsControlHeaderWidth(
        ControlHeaderInfo header,
        string source,
        int lineWidth,
        int tabWidth)
    {
        int start = header.OpenParenToken.SpanStart;
        int end = header.CloseParenToken.Span.End;
        if (lineWidth == 0 || HasLineBreak(source, start, end))
        {
            return false;
        }

        while (start > 0 && source[start - 1] != '\r' && source[start - 1] != '\n')
        {
            start--;
        }

        return AdvanceColumn(source.AsSpan(start, end - start), 0, tabWidth) > lineWidth;
    }

    private static bool TryGetControlHeaderForGap(
        SyntaxToken previous,
        SyntaxToken next,
        out ControlHeaderInfo header)
    {
        if (TryGetControlHeader(next, out header))
        {
            return true;
        }

        return TryGetControlHeader(previous, out header);
    }

    private static bool TryGetControlHeader(SyntaxToken token, out ControlHeaderInfo header)
    {
        for (SyntaxNode? node = token.Parent; node != null; node = node.Parent)
        {
            switch (node)
            {
                case IfStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.If, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case ForStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.For, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case ForEachStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.Foreach, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case ForEachVariableStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.Foreach, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case WhileStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.While, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case DoStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.DoWhile, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case SwitchStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.Switch, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case CatchDeclarationSyntax declaration when IsControlHeaderToken(token, declaration.OpenParenToken, declaration.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.Catch, declaration, declaration.OpenParenToken, declaration.CloseParenToken);
                    return true;
                case UsingStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.Using, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case LockStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.Lock, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
                case FixedStatementSyntax statement when IsControlHeaderToken(token, statement.OpenParenToken, statement.CloseParenToken):
                    header = new ControlHeaderInfo(ControlHeaderKind.Fixed, statement, statement.OpenParenToken, statement.CloseParenToken);
                    return true;
            }
        }

        header = default;
        return false;
    }

    private static bool IsControlHeaderToken(SyntaxToken token, SyntaxToken openParenToken, SyntaxToken closeParenToken)
    {
        return openParenToken.RawKind != 0
            && closeParenToken.RawKind != 0
            && token.SpanStart >= openParenToken.SpanStart
            && token.Span.End <= closeParenToken.Span.End;
    }

    private static void AppendControlHeaderIndent(
        StringBuilder output,
        string indentation,
        SyntaxToken token,
        string source,
        FormatOptions options,
        int depth,
        ControlHeaderInfo header,
        ControlHeaderWrappingOptions configured,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns)
    {
        if (configured.Alignment != ControlHeaderAlignment.Indent)
        {
            long column = controlHeaderOpenParenColumns.TryGetValue(header.OpenParenToken.SpanStart, out long formattedColumn)
                ? formattedColumn
                : GetSourceColumn(header.OpenParenToken.SpanStart, source, options.TabWidth);
            if (configured.Alignment == ControlHeaderAlignment.AfterOpenParen)
            {
                column++;
            }

            AppendIndentToColumn(output, column, options);
            return;
        }

        AppendIndent(
            output,
            indentation,
            depth + configured.Indentation + GetContinuationIndentExtra(token, source, options));
    }

    private static long GetOutputColumn(StringBuilder output, int tabWidth)
    {
        int lineStart = output.Length;
        while (lineStart > 0 && output[lineStart - 1] != '\r' && output[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        long column = 0;
        for (int index = lineStart; index < output.Length; index++)
        {
            column += output[index] == '\t' ? tabWidth - column % tabWidth : 1;
        }

        return column;
    }

    private static long GetSourceColumn(int position, string source, int tabWidth)
    {
        int lineStart = position;
        while (lineStart > 0 && source[lineStart - 1] != '\r' && source[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        return AdvanceColumn(source.AsSpan(lineStart, position - lineStart), 0, tabWidth);
    }

    private static void AppendIndentToColumn(StringBuilder output, long targetColumn, FormatOptions options)
    {
        long column = 0;
        while (options.UseTabs && column + options.TabWidth - column % options.TabWidth <= targetColumn)
        {
            output.Append('\t');
            column += options.TabWidth - column % options.TabWidth;
        }

        while (column < targetColumn)
        {
            output.Append(' ');
            column++;
        }
    }

    private static bool ShouldWrapBinaryExpression(
        SyntaxToken token,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode> assignmentWrapCandidates)
    {
        SyntaxNode? parentNode = token.Parent;
        if (parentNode is BinaryExpressionSyntax expression && expression.OperatorToken == token)
        {
            if (options.Wrapping.BinaryExpressions == ListWrapStyle.OnePerLine)
            {
                return true;
            }

            if (options.Wrapping.BinaryExpressions != ListWrapStyle.WrapWhenNeeded)
            {
                return false;
            }

            SyntaxNode root = expression;
            while (root.Parent is BinaryExpressionSyntax parent
                && (parent.Left == root || parent.Right == root))
            {
                root = parent;
            }

            if (TryGetAssignmentWrapCandidateForNode(
                    root,
                    source,
                    options,
                    assignmentWrapCandidates,
                    out AssignmentWrapCandidate candidate))
            {
                if (candidate.Node == expression)
                {
                    return true;
                }

                if (candidate.Node is BinaryExpressionSyntax selected
                    && selected.DescendantNodesAndSelf().Contains(expression))
                {
                    return false;
                }
            }

            return ExceedsWidth(root, source, options.Wrapping.GetWidth(WrappingCategory.BinaryExpressions, options.LineWidth), options.TabWidth);
        }

        return false;
    }

    private static bool ShouldWrapConditionalAccessChain(SyntaxToken token, string source, FormatOptions options)
    {
        ListWrapStyle style = options.Wrapping.ConditionalAccessCalls;
        if (style == ListWrapStyle.Preserve)
        {
            return false;
        }

        if (token.Parent is ConditionalAccessExpressionSyntax access && access.OperatorToken == token)
        {
            SyntaxNode chain = access;
            while (true)
            {
                if (chain.Parent is InvocationExpressionSyntax invocation && invocation.Expression == chain)
                {
                    chain = invocation;
                }
                else if (chain.Parent is ConditionalAccessExpressionSyntax outer && outer.Expression == chain)
                {
                    chain = outer;
                }
                else
                {
                    break;
                }
            }

            int invocationCount = chain.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Count();
            return invocationCount > 1
                && (style == ListWrapStyle.OnePerLine
                    || style == ListWrapStyle.WrapWhenNeeded
                        && ExceedsWidth(chain, source, options.Wrapping.GetWidth(WrappingCategory.ConditionalAccessCalls, options.LineWidth), options.TabWidth));
        }

        return false;
    }

    private static bool ShouldWrapFluentChain(SyntaxToken token, string source, FormatOptions options)
    {
        ListWrapStyle style = options.Wrapping.FluentCalls;
        if (style == ListWrapStyle.Preserve
            || token.Parent is not MemberAccessExpressionSyntax access
            || access.Expression is not InvocationExpressionSyntax)
        {
            return false;
        }

        SyntaxNode chain = access;
        while (true)
        {
            if (chain.Parent is InvocationExpressionSyntax invocation && invocation.Expression == chain)
            {
                chain = invocation;
            }
            else if (chain.Parent is MemberAccessExpressionSyntax memberAccess && memberAccess.Expression == chain)
            {
                chain = memberAccess;
            }
            else
            {
                break;
            }
        }

        int invocationCount = 0;
        foreach (SyntaxNode node in chain.DescendantNodesAndSelf())
        {
            if (node is InvocationExpressionSyntax)
            {
                invocationCount++;
            }
        }

        return invocationCount > 1
            && (style == ListWrapStyle.OnePerLine
                || style == ListWrapStyle.WrapWhenNeeded
                    && ExceedsWidth(chain, source, options.Wrapping.GetWidth(WrappingCategory.FluentCalls, options.LineWidth), options.TabWidth));
    }

    private static bool ExceedsWidth(SyntaxNode node, string source, int lineWidth, int tabWidth)
    {
        var span = node.Span;
        if (lineWidth == 0 || HasLineBreak(source, span.Start, span.End))
        {
            return false;
        }

        int lineStart = span.Start;
        while (lineStart > 0 && source[lineStart - 1] != '\r' && source[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        return AdvanceColumn(source.AsSpan(lineStart, span.End - lineStart), 0, tabWidth) > lineWidth;
    }

    private static bool ExceedsWidthAtContinuation(
        SyntaxNode node,
        SyntaxToken firstToken,
        string source,
        int lineWidth,
        FormatOptions options,
        int depth)
    {
        if (lineWidth == 0 || HasLineBreak(source, node.SpanStart, node.Span.End))
        {
            return false;
        }

        int lineStart = node.SpanStart;
        while (lineStart > 0 && source[lineStart - 1] != '\r' && source[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        ReadOnlySpan<char> prefix = source.AsSpan(lineStart, firstToken.SpanStart - lineStart);
        if (!IsWhitespace(prefix))
        {
            return ExceedsWidth(node, source, lineWidth, options.TabWidth);
        }

        long actualIndent = AdvanceColumn(prefix, 0, options.TabWidth);
        long expectedIndent = GetIndentColumns(depth + GetContinuationIndentExtra(firstToken, source, options), options);
        long renderedWidth = AdvanceColumn(
            source.AsSpan(lineStart, node.Span.End - lineStart),
            0,
            options.TabWidth);
        if (expectedIndent > actualIndent)
        {
            renderedWidth += expectedIndent - actualIndent;
        }

        return renderedWidth > lineWidth;
    }

    private static long AdvanceColumn(ReadOnlySpan<char> text, long column, int tabWidth)
    {
        foreach (char character in text)
        {
            column += character == '\t' ? tabWidth - column % tabWidth : 1;
        }

        return column;
    }

    private static int GetContinuationIndentExtra(
        SyntaxToken token,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode>? assignmentWrapCandidates = null)
    {
        int indentation = 0;
        for (SyntaxNode? node = token.Parent; node != null; node = node.Parent)
        {
            if (node is ArgumentListSyntax argumentList
                && IsContinuationList(argumentList.Arguments, argumentList.OpenParenToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is BracketedArgumentListSyntax bracketedArgumentList
                && IsContinuationList(bracketedArgumentList.Arguments, bracketedArgumentList.OpenBracketToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is ParameterListSyntax parameterList
                && IsContinuationList(parameterList.Parameters, parameterList.OpenParenToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is BracketedParameterListSyntax bracketedParameterList
                && IsContinuationList(bracketedParameterList.Parameters, bracketedParameterList.OpenBracketToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is AttributeArgumentListSyntax attributeArgumentList
                && IsContinuationList(attributeArgumentList.Arguments, attributeArgumentList.OpenParenToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is AttributeListSyntax attributeList
                && IsContinuationList(attributeList.Attributes, attributeList.OpenBracketToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is BaseListSyntax baseList
                && IsContinuationList(baseList.Types, baseList.ColonToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is TypeParameterConstraintClauseSyntax constraintClause
                && IsContinuationList(constraintClause.Constraints, constraintClause.ColonToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is ListPatternSyntax listPattern
                && IsContinuationList(listPattern.Patterns, listPattern.OpenBracketToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is PositionalPatternClauseSyntax positionalPatternClause
                && IsContinuationList(positionalPatternClause.Subpatterns, positionalPatternClause.OpenParenToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is CollectionExpressionSyntax collectionExpression
                && IsContinuationList(collectionExpression.Elements, collectionExpression.OpenBracketToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is TupleExpressionSyntax tupleExpression
                && IsContinuationList(tupleExpression.Arguments, tupleExpression.OpenParenToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is TupleTypeSyntax tupleType
                && IsContinuationList(tupleType.Elements, tupleType.OpenParenToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is TypeArgumentListSyntax typeArgumentList
                && IsContinuationList(typeArgumentList.Arguments, typeArgumentList.LessThanToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is TypeParameterListSyntax typeParameterList
                && IsContinuationList(typeParameterList.Parameters, typeParameterList.LessThanToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is FunctionPointerParameterListSyntax functionPointerParameterList
                && IsContinuationList(functionPointerParameterList.Parameters, functionPointerParameterList.LessThanToken, token, source, options, assignmentWrapCandidates))
            {
                indentation++;
            }
            else if (node is ParenthesizedExpressionSyntax parenthesizedExpression
                && parenthesizedExpression.Expression.Span.Contains(token.Span)
                && (ShouldWrapList(parenthesizedExpression.OpenParenToken, source, options, assignmentWrapCandidates)
                    || HasLineBreak(source, parenthesizedExpression.OpenParenToken.Span.End, parenthesizedExpression.Expression.SpanStart)))
            {
                indentation++;
            }
            else if (TryGetNewExpressionContinuation(node, token, source, options, out _))
            {
                indentation++;
            }
            else if (node is ArrowExpressionClauseSyntax arrowClause
                && arrowClause.Expression.GetFirstToken() == token
                && (HasLineBreak(source, arrowClause.ArrowToken.Span.End, arrowClause.Expression.SpanStart)
                    || ShouldWrapExpressionBody(arrowClause.ArrowToken, source, options)))
            {
                indentation++;
            }
            else if (node is ConditionalExpressionSyntax conditional
                && ((conditional.QuestionToken == token
                        && HasLineBreak(source, conditional.Condition.Span.End, token.SpanStart))
                    || (conditional.ColonToken == token
                        && HasLineBreak(source, conditional.WhenTrue.Span.End, token.SpanStart))))
            {
                indentation++;
            }
            else if (node is LambdaExpressionSyntax lambda
                && lambda.Body is ExpressionSyntax expressionBody
                && expressionBody.Span.Contains(token.Span)
                && HasLineBreak(source, lambda.ArrowToken.Span.End, expressionBody.SpanStart))
            {
                indentation++;
            }
            else if (node is IfStatementSyntax ifStatement
                && !ifStatement.Statement.IsKind(SyntaxKind.Block)
                && ifStatement.Statement.Span.Contains(token.Span))
            {
                indentation++;
            }
            else if (node is ElseClauseSyntax elseClause
                && !elseClause.Statement.IsKind(SyntaxKind.Block)
                && elseClause.Statement.Span.Contains(token.Span))
            {
                indentation++;
            }
            else if (node is DelegateDeclarationSyntax delegateDeclaration
                && token.SpanStart >= delegateDeclaration.Identifier.SpanStart
                && HasLineBreak(source, delegateDeclaration.ReturnType.Span.End, delegateDeclaration.Identifier.SpanStart))
            {
                indentation++;
            }
            else if (node is VariableDeclarationSyntax variableDeclaration
                && variableDeclaration.Variables.Count > 0
                && variableDeclaration.Variables[0].Identifier.Span.Contains(token.Span)
                && HasLineBreak(source, variableDeclaration.Type.Span.End, variableDeclaration.Variables[0].Identifier.SpanStart))
            {
                indentation++;
            }
            else if (node is AssignmentExpressionSyntax assignment
                && assignment.Right.Span.Contains(token.Span)
                && HasLineBreak(source, assignment.OperatorToken.Span.End, assignment.Right.SpanStart))
            {
                indentation += options.AssignmentContinuationIndent.GetValueOrDefault();
            }
            else if (node is EqualsValueClauseSyntax initializer
                && initializer.Value.Span.Contains(token.Span)
                && HasLineBreak(source, initializer.EqualsToken.Span.End, initializer.Value.SpanStart))
            {
                indentation += options.AssignmentContinuationIndent.GetValueOrDefault();
            }
            else if (node is BinaryExpressionSyntax binary
                && binary.OperatorToken.IsKind(SyntaxKind.QuestionQuestionToken)
                && binary.Right.Span.Contains(token.Span)
                && binary.Ancestors().Any(ancestor =>
                    ancestor is AssignmentExpressionSyntax
                    || ancestor is EqualsValueClauseSyntax)
                && HasLineBreak(source, binary.OperatorToken.Span.End, binary.Right.SpanStart))
            {
                indentation += options.AssignmentContinuationIndent.GetValueOrDefault();
            }
            else if (node is BinaryExpressionSyntax wrappedBinary
                && wrappedBinary.OperatorToken == token
                && options.Wrapping.BinaryExpressions != ListWrapStyle.Preserve
                && HasLineBreak(source, wrappedBinary.Left.Span.End, wrappedBinary.OperatorToken.SpanStart))
            {
                indentation++;
            }
            else if (options.Wrapping.AssignmentBreakPreference == AssignmentBreakPreference.PreserveLeft
                && node is BinaryExpressionSyntax binaryExpression
                && binaryExpression.Ancestors().Any(ancestor => ancestor is AssignmentExpressionSyntax)
                && (binaryExpression.OperatorToken == token
                    && HasLineBreak(source, binaryExpression.Left.Span.End, binaryExpression.OperatorToken.SpanStart)
                    || binaryExpression.Right.Span.Contains(token.Span)
                        && HasLineBreak(source, binaryExpression.OperatorToken.Span.End, binaryExpression.Right.SpanStart)))
            {
                indentation++;
            }
            else if (node is InvocationExpressionSyntax invocation
                && invocation.Span.Contains(token.Span)
                && invocation.Expression is MemberAccessExpressionSyntax memberAccess
                && memberAccess.OperatorToken.SpanStart <= token.SpanStart
                && HasLineBreak(source, memberAccess.Expression.Span.End, memberAccess.OperatorToken.SpanStart))
            {
                indentation++;
            }
        }

        return indentation;
    }

    private static bool TryGetNewExpressionContinuation(
        SyntaxNode node,
        SyntaxToken token,
        string source,
        FormatOptions options,
        out SyntaxToken newKeyword)
    {
        newKeyword = default;
        switch (node)
        {
            case ObjectCreationExpressionSyntax objectCreation
                when objectCreation.Type.GetFirstToken() == token:
                newKeyword = objectCreation.NewKeyword;
                break;
            case ArrayCreationExpressionSyntax arrayCreation
                when arrayCreation.Type.GetFirstToken() == token:
                newKeyword = arrayCreation.NewKeyword;
                break;
            case AnonymousObjectCreationExpressionSyntax anonymousCreation
                when anonymousCreation.OpenBraceToken == token:
                newKeyword = anonymousCreation.NewKeyword;
                break;
            case ImplicitObjectCreationExpressionSyntax implicitCreation
                when implicitCreation.ArgumentList.OpenParenToken == token:
                newKeyword = implicitCreation.NewKeyword;
                break;
            default:
                return false;
        }

        return options.Wrapping.NewExpressions == ListWrapStyle.OnePerLine
            || HasLineBreak(source, newKeyword.Span.End, token.SpanStart);
    }

    private static bool IsContinuationList<TNode>(
        SeparatedSyntaxList<TNode> nodes,
        SyntaxToken openToken,
        SyntaxToken token,
        string source,
        FormatOptions options,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode>? assignmentWrapCandidates = null)
        where TNode : SyntaxNode
    {
        int itemStart = token.SpanStart;
        int itemIndex = -1;
        bool belongsToList = false;
        for (int index = 0; index < nodes.Count; index++)
        {
            if (nodes[index].Span.Contains(token.Span))
            {
                itemStart = nodes[index].SpanStart;
                itemIndex = index;
                belongsToList = true;
                break;
            }

            if (index < nodes.SeparatorCount && nodes.GetSeparator(index) == token)
            {
                belongsToList = true;
                break;
            }
        }

        if (!belongsToList)
        {
            return false;
        }

        if (GetListWrapStyle(openToken, options) != ListWrapStyle.Preserve
            && ShouldWrapList(openToken, source, options, assignmentWrapCandidates))
        {
            return true;
        }

        if (itemIndex > 0)
        {
            return HasLineBreak(source, nodes.GetSeparator(itemIndex - 1).Span.End, itemStart);
        }

        return HasLineBreak(source, openToken.Span.End, itemStart);
    }

    private static bool HasLineBreak(string source, int start, int end)
    {
        for (int index = start; index < end; index++)
        {
            if (source[index] == '\r' || source[index] == '\n')
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsElseAfterUnbracedIf(SyntaxToken token)
    {
        if (token.Parent is ElseClauseSyntax elseClause
            && elseClause.Parent is IfStatementSyntax ifStatement)
        {
            return !ifStatement.Statement.IsKind(SyntaxKind.Block);
        }

        return false;
    }

    private static bool IsBranchKeyword(SyntaxToken token)
    {
        return token.IsKind(SyntaxKind.ElseKeyword)
            || token.IsKind(SyntaxKind.CatchKeyword)
            || token.IsKind(SyntaxKind.FinallyKeyword);
    }

    private static bool? GetNewLinePreference(SyntaxToken token, FormatOptions options)
    {
        return token.Kind() switch
        {
            SyntaxKind.ElseKeyword => IsElseAfterUnbracedIf(token) ? true : options.NewLineBeforeElse,
            SyntaxKind.CatchKeyword => options.NewLineBeforeCatch,
            SyntaxKind.FinallyKeyword => options.NewLineBeforeFinally,
            SyntaxKind.WhileKeyword when IsDoWhileKeyword(token) => options.NewLineBeforeWhile,
            _ when IsQueryClauseStart(token) => options.NewLineBetweenQueryClauses,
            _ => null
        };
    }

    private static bool ShouldWrapQueryClause(SyntaxToken token, string source, FormatOptions options)
    {
        if (!IsQueryClauseStart(token))
        {
            return false;
        }

        if (options.Wrapping.QueryClauses == ListWrapStyle.OnePerLine)
        {
            return true;
        }

        if (options.Wrapping.QueryClauses != ListWrapStyle.WrapWhenNeeded)
        {
            return false;
        }

        SyntaxNode? query = token.Parent?.AncestorsAndSelf()
            .FirstOrDefault(node => node is QueryExpressionSyntax);
        return query != null
            && ExceedsWidth(query, source, options.Wrapping.GetWidth(WrappingCategory.QueryClauses, options.LineWidth), options.TabWidth);
    }

    private static bool IsQueryClauseStart(SyntaxToken token)
    {
        return token.Parent switch
        {
            FromClauseSyntax clause => clause.FromKeyword == token,
            LetClauseSyntax clause => clause.LetKeyword == token,
            WhereClauseSyntax clause => clause.WhereKeyword == token,
            JoinClauseSyntax clause => clause.JoinKeyword == token,
            OrderByClauseSyntax clause => clause.OrderByKeyword == token,
            SelectClauseSyntax clause => clause.SelectKeyword == token,
            GroupClauseSyntax clause => clause.GroupKeyword == token,
            QueryContinuationSyntax clause => clause.IntoKeyword == token,
            _ => false
        };
    }

    private static bool IsDoWhileKeyword(SyntaxToken token)
    {
        for (SyntaxNode? node = token.Parent; node != null; node = node.Parent)
        {
            if (node is DoStatementSyntax doStatement)
            {
                return doStatement.WhileKeyword == token;
            }
        }

        return false;
    }

    private static bool IsStatementStart(SyntaxToken token)
    {
        return token.IsKind(SyntaxKind.IfKeyword)
            || token.IsKind(SyntaxKind.ForKeyword)
            || token.IsKind(SyntaxKind.ForEachKeyword)
            || token.IsKind(SyntaxKind.WhileKeyword)
            || token.IsKind(SyntaxKind.DoKeyword)
            || token.IsKind(SyntaxKind.SwitchKeyword)
            || token.IsKind(SyntaxKind.TryKeyword)
            || token.IsKind(SyntaxKind.UsingKeyword)
            || token.IsKind(SyntaxKind.LockKeyword)
            || token.IsKind(SyntaxKind.FixedKeyword)
            || token.IsKind(SyntaxKind.ReturnKeyword)
            || token.IsKind(SyntaxKind.ThrowKeyword)
            || token.IsKind(SyntaxKind.BreakKeyword)
            || token.IsKind(SyntaxKind.ContinueKeyword)
            || token.IsKind(SyntaxKind.CaseKeyword)
            || token.IsKind(SyntaxKind.DefaultKeyword);
    }

    private static bool IsEmbeddedStatement(SyntaxToken previous, SyntaxToken next)
    {
        StatementSyntax? statement = next.Parent?.AncestorsAndSelf()
            .OfType<StatementSyntax>()
            .FirstOrDefault();
        if (statement == null || statement is BlockSyntax)
        {
            return false;
        }

        SyntaxNode? owner = statement.Parent;
        if (owner is IfStatementSyntax ifStatement)
        {
            return ifStatement.Statement == statement && ifStatement.CloseParenToken == previous;
        }

        if (owner is ElseClauseSyntax elseClause)
        {
            return elseClause.Statement == statement && previous.IsKind(SyntaxKind.ElseKeyword);
        }

        if (owner is ForStatementSyntax forStatement)
        {
            return forStatement.Statement == statement && forStatement.CloseParenToken == previous;
        }

        if (owner is ForEachStatementSyntax forEachStatement)
        {
            return forEachStatement.Statement == statement && forEachStatement.CloseParenToken == previous;
        }

        if (owner is ForEachVariableStatementSyntax forEachVariableStatement)
        {
            return forEachVariableStatement.Statement == statement
                && forEachVariableStatement.CloseParenToken == previous;
        }

        if (owner is WhileStatementSyntax whileStatement)
        {
            return whileStatement.Statement == statement && whileStatement.CloseParenToken == previous;
        }

        if (owner is UsingStatementSyntax usingStatement)
        {
            return usingStatement.Statement == statement && usingStatement.CloseParenToken == previous;
        }

        if (owner is LockStatementSyntax lockStatement)
        {
            return lockStatement.Statement == statement && lockStatement.CloseParenToken == previous;
        }

        if (owner is FixedStatementSyntax fixedStatement)
        {
            return fixedStatement.Statement == statement && fixedStatement.CloseParenToken == previous;
        }

        if (owner is DoStatementSyntax doStatement)
        {
            return doStatement.Statement == statement && doStatement.DoKeyword == previous;
        }

        return false;
    }

    private static bool TryGetSimpleBlock(SyntaxToken previous, SyntaxToken next, out bool emptyBlock)
    {
        emptyBlock = false;
        BlockSyntax? previousBlock = previous.Parent?.AncestorsAndSelf().OfType<BlockSyntax>().FirstOrDefault();
        BlockSyntax? nextBlock = next.Parent?.AncestorsAndSelf().OfType<BlockSyntax>().FirstOrDefault();
        if (previousBlock == null || nextBlock != previousBlock || previousBlock.Statements.Count > 1)
        {
            return false;
        }

        bool startsBlock = previous.IsKind(SyntaxKind.OpenBraceToken) && previous.Parent == previousBlock;
        bool endsBlock = next.IsKind(SyntaxKind.CloseBraceToken) && next.Parent == previousBlock;
        if (!startsBlock && !endsBlock)
        {
            return false;
        }

        emptyBlock = startsBlock && endsBlock;
        return true;
    }

    private static bool IsPreservedSimpleBlockGap(SyntaxToken previous, SyntaxToken next)
    {
        return TryGetSimpleBlock(previous, next, out bool emptyBlock) && !emptyBlock;
    }

    private static bool TryAppendCompactAutoAccessorGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        FormatOptions options)
    {
        if (!IsWhitespace(gap))
        {
            return false;
        }

        AccessorListSyntax? accessorList = GetAccessorList(previous) ?? GetAccessorList(next);
        if (accessorList == null
            || !IsAutoAccessorList(accessorList)
            || previous.SpanStart < accessorList.OpenBraceToken.SpanStart
            || next.Span.End > accessorList.CloseBraceToken.Span.End)
        {
            return false;
        }

        output.Append(SpacingBetween(previous, next, options) ?? " ");
        return true;
    }

    private static AccessorListSyntax? GetAccessorList(SyntaxToken token)
    {
        return token.Parent?.AncestorsAndSelf().OfType<AccessorListSyntax>().FirstOrDefault();
    }

    private static bool IsAutoAccessorList(AccessorListSyntax accessorList)
    {
        return accessorList.Accessors.Count > 0
            && accessorList.Accessors.All(accessor =>
                accessor.Body == null
                && accessor.ExpressionBody == null
                && accessor.SemicolonToken.RawKind != 0);
    }

    private static bool IsPreservedAccessorListGap(SyntaxToken previous, SyntaxToken next, string source)
    {
        AccessorListSyntax? accessorList = previous.Parent?.AncestorsAndSelf().OfType<AccessorListSyntax>().FirstOrDefault()
            ?? next.Parent?.AncestorsAndSelf().OfType<AccessorListSyntax>().FirstOrDefault();
        if (accessorList == null
            || !IsSingleLineAccessorList(accessorList.OpenBraceToken, source)
            || accessorList.Accessors.Count == 0)
        {
            return false;
        }

        bool startsAccessorList = previous == accessorList.OpenBraceToken
            && accessorList.Accessors[0].Span.Contains(next.Span);
        bool endsAccessorList = next == accessorList.CloseBraceToken
            && accessorList.Accessors[^1].Span.Contains(previous.Span);
        return startsAccessorList || endsAccessorList;
    }

    private static bool IsSingleLineAccessorList(SyntaxToken openBrace, string source)
    {
        AccessorListSyntax? accessorList = openBrace.Parent as AccessorListSyntax;
        return accessorList != null
            && accessorList.Accessors.Count > 0
            && !HasLineBreak(source, accessorList.OpenBraceToken.SpanStart, accessorList.CloseBraceToken.Span.End);
    }

    private static bool IsBlockBrace(SyntaxToken token)
    {
        SyntaxNode? parent = token.Parent;
        return parent is BlockSyntax
            || parent is BaseTypeDeclarationSyntax
            || parent is NamespaceDeclarationSyntax
            || parent is AccessorListSyntax
            || parent is SwitchStatementSyntax
            || parent is InitializerExpressionSyntax;
    }

    private static int GetSwitchSectionIndent(SyntaxToken token)
    {
        int indentation = 0;
        for (SyntaxNode? node = token.Parent; node != null; node = node.Parent)
        {
            if (node is SwitchSectionSyntax section
                && section.Statements.Any(statement => statement.Span.Contains(token.Span)))
            {
                indentation++;
            }
        }

        return indentation;
    }

    private static BracePlacement GetBracePlacement(SyntaxToken token, BraceOptions options)
    {
        SyntaxNode? parent = token.Parent;
        if (parent is BaseTypeDeclarationSyntax)
        {
            return options.Types;
        }

        if (parent is NamespaceDeclarationSyntax)
        {
            return options.Namespaces;
        }

        if (parent is AccessorListSyntax)
        {
            return options.Accessors;
        }

        if (parent is InitializerExpressionSyntax || parent is AnonymousObjectCreationExpressionSyntax)
        {
            return options.Initializers;
        }

        if (parent is SwitchStatementSyntax)
        {
            return options.SwitchStatements ?? options.ControlBlocks;
        }

        if (parent is IfStatementSyntax)
        {
            return options.IfStatements ?? options.ControlBlocks;
        }

        if (parent is ForStatementSyntax
            || parent is ForEachStatementSyntax
            || parent is ForEachVariableStatementSyntax
            || parent is WhileStatementSyntax
            || parent is DoStatementSyntax)
        {
            return options.Loops ?? options.ControlBlocks;
        }

        if (parent is BlockSyntax block)
        {
            SyntaxNode? owner = block.Parent;
            if (owner is AccessorDeclarationSyntax)
            {
                return options.Accessors;
            }

            if (owner is LambdaExpressionSyntax)
            {
                return options.Lambdas;
            }

            if (owner is AnonymousMethodExpressionSyntax)
            {
                return options.AnonymousMethods;
            }

            if (owner is BaseMethodDeclarationSyntax || owner is LocalFunctionStatementSyntax)
            {
                return options.Methods;
            }

            if (owner is SwitchStatementSyntax)
            {
                return options.SwitchStatements ?? options.ControlBlocks;
            }

            if (owner is IfStatementSyntax)
            {
                return options.IfStatements ?? options.ControlBlocks;
            }

            if (owner is ForStatementSyntax
                || owner is ForEachStatementSyntax
                || owner is ForEachVariableStatementSyntax
                || owner is WhileStatementSyntax
                || owner is DoStatementSyntax)
            {
                return options.Loops ?? options.ControlBlocks;
            }

            return options.ControlBlocks;
        }

        return BracePlacement.Preserve;
    }

    private static string GetNewLine(string gap, string? configuredNewLine, string fallbackNewLine = "\n")
    {
        if (configuredNewLine != null)
        {
            return configuredNewLine;
        }

        for (int index = 0; index < gap.Length; index++)
        {
            if (gap[index] == '\r')
            {
                return index + 1 < gap.Length && gap[index + 1] == '\n' ? "\r\n" : "\r";
            }

            if (gap[index] == '\n')
            {
                return "\n";
            }
        }

        return fallbackNewLine;
    }

    private static string? SpacingBetween(SyntaxToken previous, SyntaxToken next, FormatOptions options)
    {
        if (previous.RawKind == 0)
        {
            return string.Empty;
        }

        if (next.IsKind(SyntaxKind.EndOfFileToken))
        {
            return null;
        }

        if (next.IsKind(SyntaxKind.CloseParenToken))
        {
            return options.SpacesWithinParentheses && !previous.IsKind(SyntaxKind.OpenParenToken)
                ? " "
                : string.Empty;
        }

        if (next.IsKind(SyntaxKind.CloseBracketToken))
        {
            return GetBracketSpacing(previous, options) && !previous.IsKind(SyntaxKind.OpenBracketToken)
                ? " "
                : string.Empty;
        }

        if (next.IsKind(SyntaxKind.CommaToken)
            || next.IsKind(SyntaxKind.SemicolonToken)
            || next.IsKind(SyntaxKind.DotToken))
        {
            return string.Empty;
        }

        if (previous.IsKind(SyntaxKind.OpenParenToken))
        {
            return options.SpacesWithinParentheses && !next.IsKind(SyntaxKind.CloseParenToken)
                ? " "
                : string.Empty;
        }

        if (previous.IsKind(SyntaxKind.OpenBracketToken))
        {
            return GetBracketSpacing(previous, options) && !next.IsKind(SyntaxKind.CloseBracketToken)
                ? " "
                : string.Empty;
        }

        if (previous.IsKind(SyntaxKind.DotToken))
        {
            return string.Empty;
        }

        if (previous.IsKind(SyntaxKind.CommaToken))
        {
            return options.SpaceAfterComma ? " " : string.Empty;
        }

        if (previous.IsKind(SyntaxKind.CloseParenToken)
            && previous.Parent is CastExpressionSyntax cast
            && cast.CloseParenToken == previous)
        {
            return options.SpaceAfterCast ? " " : string.Empty;
        }

        if (previous.IsKind(SyntaxKind.SwitchKeyword)
            && next.IsKind(SyntaxKind.OpenBraceToken)
            && next.Parent is SwitchExpressionSyntax)
        {
            return " ";
        }

        if (options.SpaceAfterControlKeyword
            && IsControlKeyword(previous)
            && next.IsKind(SyntaxKind.OpenParenToken))
        {
            return " ";
        }

        if (next.IsKind(SyntaxKind.LessThanToken) && IsGenericDelimiter(next))
        {
            return string.Empty;
        }

        if (previous.IsKind(SyntaxKind.LessThanToken) && IsGenericDelimiter(previous))
        {
            return options.SpacesWithinGenericDelimiters ? " " : string.Empty;
        }

        if (next.IsKind(SyntaxKind.GreaterThanToken) && IsGenericDelimiter(next))
        {
            return options.SpacesWithinGenericDelimiters ? " " : string.Empty;
        }

        bool previousBinaryOperator = IsBinaryOperator(previous);
        bool nextBinaryOperator = IsBinaryOperator(next);
        OperatorSpacingStyle? binaryOperatorSpacing = options.BinaryOperatorSpacing;
        if (binaryOperatorSpacing != null && (previousBinaryOperator || nextBinaryOperator))
        {
            bool addSpace = binaryOperatorSpacing.Value switch
            {
                OperatorSpacingStyle.BeforeAndAfter => true,
                OperatorSpacingStyle.Before => nextBinaryOperator,
                OperatorSpacingStyle.After => previousBinaryOperator,
                OperatorSpacingStyle.None => false,
                _ => options.SpaceAroundOperators
            };
            return addSpace || WouldMergeTokensWithoutSpace(previous, next) ? " " : string.Empty;
        }

        if (options.SpaceAroundOperators && (IsOperator(previous) || IsOperator(next)))
        {
            return " ";
        }

        return null;
    }

    private static bool IsGenericDelimiter(SyntaxToken token)
    {
        return token.Parent is TypeArgumentListSyntax argumentList
                && (argumentList.LessThanToken == token || argumentList.GreaterThanToken == token)
            || token.Parent is TypeParameterListSyntax parameterList
                && (parameterList.LessThanToken == token || parameterList.GreaterThanToken == token)
            || token.Parent is FunctionPointerParameterListSyntax functionPointerParameterList
                && (functionPointerParameterList.LessThanToken == token || functionPointerParameterList.GreaterThanToken == token);
    }

    private static bool GetBracketSpacing(SyntaxToken token, FormatOptions options)
    {
        return token.Parent != null
            && token.Parent.AncestorsAndSelf().OfType<AttributeListSyntax>().Any()
            ? options.SpacesWithinAttributes
            : options.SpacesWithinBrackets;
    }

    private static bool TryAppendCommentBoundaryGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        int depth,
        string indentation,
        FormatOptions options,
        string source,
        string sourceNewLine,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns)
    {
        bool memberBoundary = IsMemberBoundary(previous, next);
        bool statementBoundary = IsStatementBoundary(previous, next)
            || IsSwitchSectionBoundary(previous, next)
            || IsSwitchLabelBoundary(previous, next);
        int lineCommentStart = gap.IndexOf("//", StringComparison.Ordinal);
        int blockCommentStart = gap.IndexOf("/*", StringComparison.Ordinal);
        int commentStart = lineCommentStart < 0
            ? blockCommentStart
            : blockCommentStart < 0 ? lineCommentStart : Math.Min(lineCommentStart, blockCommentStart);
        if (commentStart < 0)
        {
            return false;
        }

        bool documentationComment = next.LeadingTrivia.Any(trivia =>
                trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            && (gap.AsSpan(commentStart).StartsWith("///", StringComparison.Ordinal)
                || gap.AsSpan(commentStart).StartsWith("/**", StringComparison.Ordinal));

        int trailingWhitespaceStart = gap.Length;
        while (trailingWhitespaceStart > commentStart && char.IsWhiteSpace(gap[trailingWhitespaceStart - 1]))
        {
            trailingWhitespaceStart--;
        }

        ReadOnlySpan<char> leadingWhitespace = gap.AsSpan(0, commentStart);
        if (!IsWhitespace(leadingWhitespace))
        {
            return false;
        }

        int leadingLineBreaks = CountLineBreaks(leadingWhitespace);
        int trailingLineBreaks = CountLineBreaks(gap.AsSpan(trailingWhitespaceStart));
        int desiredLeadingLineBreaks = leadingLineBreaks;
        int desiredTrailingLineBreaks = trailingLineBreaks;
        if (memberBoundary && options.BlankLinesBetweenMembers > 0)
        {
            if (documentationComment)
            {
                desiredLeadingLineBreaks = options.BlankLinesBetweenMembers + 1;
                desiredTrailingLineBreaks = 1;
            }
            else
            {
                if (leadingLineBreaks > 0)
                {
                    desiredLeadingLineBreaks = 1;
                }

                desiredTrailingLineBreaks = options.BlankLinesBetweenMembers + 1;
            }
        }
        else if (options.BlankLinePolicy == BlankLinePolicy.PreserveAtMostOne
            && (statementBoundary || (memberBoundary && documentationComment))
            && (leadingLineBreaks > 1 || trailingLineBreaks > 1))
        {
            if (leadingLineBreaks > 1)
            {
                desiredLeadingLineBreaks = 2;
                desiredTrailingLineBreaks = documentationComment
                    ? 1
                    : Math.Min(trailingLineBreaks, 1);
            }
            else
            {
                desiredTrailingLineBreaks = documentationComment ? 1 : 2;
            }
        }
        else if (!(memberBoundary && documentationComment))
        {
            return false;
        }

        if (documentationComment
            && memberBoundary
            && desiredLeadingLineBreaks == 0
            && leadingLineBreaks == 0)
        {
            desiredLeadingLineBreaks = 1;
        }

        if (documentationComment && desiredLeadingLineBreaks > 0)
        {
            string documentationNewLine = GetNewLine(gap, options.NewLine, sourceNewLine);
            for (int line = 0; line < desiredLeadingLineBreaks; line++)
            {
                output.Append(documentationNewLine);
            }

            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        }
        else if (leadingLineBreaks == 0)
        {
            bool lineComment = lineCommentStart >= 0 && lineCommentStart == commentStart;
            if (previous.RawKind != 0
                && ((lineComment && options.SpaceBeforeLineComment)
                    || (!lineComment && options.SpaceAroundBlockComments)))
            {
                output.Append(' ');
            }
            else
            {
                output.Append(leadingWhitespace);
            }
        }
        else if (desiredLeadingLineBreaks == leadingLineBreaks)
        {
            output.Append(leadingWhitespace);
        }
        else
        {
            string newLine = GetNewLine(gap, options.NewLine, sourceNewLine);
            for (int line = 0; line < desiredLeadingLineBreaks; line++)
            {
                output.Append(newLine);
            }

            int indentationStart = leadingWhitespace.Length;
            while (indentationStart > 0
                && leadingWhitespace[indentationStart - 1] != '\r'
                && leadingWhitespace[indentationStart - 1] != '\n')
            {
                indentationStart--;
            }

            if (documentationComment)
            {
                AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            }
            else
            {
                output.Append(leadingWhitespace[indentationStart..]);
            }
        }

        if (documentationComment)
        {
            AppendIndentedCommentText(
                output,
                gap.AsSpan(commentStart, trailingWhitespaceStart - commentStart),
                indentation,
                next,
                source,
                options,
                depth,
                controlHeaderOpenParenColumns,
                GetNewLine(gap, options.NewLine, sourceNewLine),
                gap.AsSpan(commentStart).StartsWith("/**", StringComparison.Ordinal));
        }
        else
        {
            output.Append(gap.AsSpan(commentStart, trailingWhitespaceStart - commentStart));
        }

        if (desiredTrailingLineBreaks == 0)
        {
            if (options.SpaceAroundBlockComments)
            {
                output.Append(' ');
            }
            else
            {
                output.Append(gap.AsSpan(trailingWhitespaceStart));
            }

            return true;
        }

        string trailingNewLine = GetNewLine(gap, options.NewLine, sourceNewLine);
        for (int line = 0; line < desiredTrailingLineBreaks; line++)
        {
            output.Append(trailingNewLine);
        }

        AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        return true;
    }

    private static bool TryAppendCommentPlacementGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        int depth,
        string indentation,
        FormatOptions options,
        string source,
        string sourceNewLine,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns)
    {
        int lineCommentStart = gap.IndexOf("//", StringComparison.Ordinal);
        int blockCommentStart = gap.IndexOf("/*", StringComparison.Ordinal);
        int commentStart = lineCommentStart < 0
            ? blockCommentStart
            : blockCommentStart < 0 ? lineCommentStart : Math.Min(lineCommentStart, blockCommentStart);
        if (commentStart < 0)
        {
            return false;
        }

        bool hasLineBreakBeforeComment = gap.AsSpan(0, commentStart).ContainsAny('\r', '\n');
        bool memberCommentBoundary = IsMemberBoundary(previous, next) && hasLineBreakBeforeComment;
        bool? tokenNewLine = GetNewLinePreference(next, options);

        int trailingWhitespaceStart = gap.Length;
        while (trailingWhitespaceStart > commentStart && char.IsWhiteSpace(gap[trailingWhitespaceStart - 1]))
        {
            trailingWhitespaceStart--;
        }

        bool lineComment = gap[commentStart + 1] == '/';
        bool hasLineComment = ContainsLineComment(gap, commentStart);
        if (!lineComment && IsMemberBoundary(previous, next))
        {
            memberCommentBoundary = true;
        }

        bool continuationCommentBoundary = !memberCommentBoundary
            && !lineComment
            && CountLineBreaks(gap.AsSpan(trailingWhitespaceStart)) > 0
            && GetContinuationIndentExtra(next, source, options) > 0;
        if (!tokenNewLine.HasValue && !memberCommentBoundary && !continuationCommentBoundary)
        {
            return false;
        }

        if (memberCommentBoundary)
        {
            string commentNewLine = GetNewLine(gap, options.NewLine, sourceNewLine);
            int leadingLineBreaks = Math.Max(1, CountLineBreaks(gap.AsSpan(0, commentStart)));
            for (int line = 0; line < leadingLineBreaks; line++)
            {
                output.Append(commentNewLine);
            }

            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        }
        else if (previous.RawKind != 0 && !hasLineBreakBeforeComment)
        {
            if ((lineComment && options.SpaceBeforeLineComment)
                || (!lineComment && options.SpaceAroundBlockComments))
            {
                output.Append(' ');
            }
        }
        else if (continuationCommentBoundary && hasLineBreakBeforeComment)
        {
            ReadOnlySpan<char> leadingWhitespace = gap.AsSpan(0, commentStart);
            int indentationStart = leadingWhitespace.Length;
            while (indentationStart > 0
                && leadingWhitespace[indentationStart - 1] != '\r'
                && leadingWhitespace[indentationStart - 1] != '\n')
            {
                indentationStart--;
            }

            output.Append(leadingWhitespace[..indentationStart]);
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        }
        else
        {
            output.Append(gap.AsSpan(0, commentStart));
        }

        if (memberCommentBoundary || continuationCommentBoundary)
        {
            AppendIndentedCommentText(
                output,
                gap.AsSpan(commentStart, trailingWhitespaceStart - commentStart),
                indentation,
                next,
                source,
                options,
                depth,
                controlHeaderOpenParenColumns,
                GetNewLine(gap, options.NewLine, sourceNewLine));
        }
        else
        {
            output.Append(gap.AsSpan(commentStart, trailingWhitespaceStart - commentStart));
        }
        if (memberCommentBoundary || continuationCommentBoundary)
        {
            int trailingLineBreaks = CountLineBreaks(gap.AsSpan(trailingWhitespaceStart));
            if (memberCommentBoundary)
            {
                trailingLineBreaks = Math.Max(1, trailingLineBreaks);
            }

            if (trailingLineBreaks > 0)
            {
                string newLine = GetNewLine(gap, options.NewLine, sourceNewLine);
                for (int line = 0; line < trailingLineBreaks; line++)
                {
                    output.Append(newLine);
                }

                AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            }
        }
        else if (hasLineComment || tokenNewLine == true)
        {
            string newLine = GetNewLine(gap, options.NewLine, sourceNewLine);
            output.Append(newLine);
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        }
        else if (options.SpaceAroundBlockComments)
        {
            output.Append(' ');
        }

        return true;
    }

    private static void AppendIndentedCommentText(
        StringBuilder output,
        ReadOnlySpan<char> comment,
        string indentation,
        SyntaxToken next,
        string source,
        FormatOptions options,
        int depth,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns,
        string newLine,
        bool preserveDocumentationStarLayout = false)
    {
        for (int index = 0; index < comment.Length; index++)
        {
            char character = comment[index];
            if (character == '\r' || character == '\n')
            {
                if (character == '\r'
                    && index + 1 < comment.Length
                    && comment[index + 1] == '\n')
                {
                    index++;
                }

                output.Append(newLine);
                AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
                int contentStart = index + 1;
                while (contentStart < comment.Length
                    && (comment[contentStart] == ' ' || comment[contentStart] == '\t'))
                {
                    contentStart++;
                }

                if (preserveDocumentationStarLayout
                    && contentStart < comment.Length
                    && comment[contentStart] == '*')
                {
                    output.Append(' ');
                }

                index = contentStart - 1;
            }
            else
            {
                output.Append(character);
            }
        }
    }

    private static bool ContainsLineComment(string gap, int start)
    {
        for (int index = start; index + 1 < gap.Length; index++)
        {
            if (gap[index] != '/')
            {
                continue;
            }

            if (gap[index + 1] == '/')
            {
                return true;
            }

            if (gap[index + 1] == '*')
            {
                int commentEnd = gap.IndexOf("*/", index + 2, StringComparison.Ordinal);
                if (commentEnd < 0)
                {
                    return false;
                }

                index = commentEnd + 1;
            }
        }

        return false;
    }

    private static bool IsStatementBoundary(SyntaxToken previous, SyntaxToken next)
    {
        StatementSyntax? previousStatement = GetStatementInContainingList(previous);
        StatementSyntax? nextStatement = GetStatementInContainingList(next);
        return previousStatement != null
            && nextStatement != null
            && previousStatement != nextStatement
            && previousStatement.Parent == nextStatement.Parent;
    }

    private static bool IsSwitchLabelBoundary(SyntaxToken previous, SyntaxToken next)
    {
        return previous.IsKind(SyntaxKind.ColonToken)
            && previous.Parent is SwitchLabelSyntax
            && (next.IsKind(SyntaxKind.CaseKeyword) || next.IsKind(SyntaxKind.DefaultKeyword));
    }

    private static bool IsSwitchSectionBoundary(SyntaxToken previous, SyntaxToken next)
    {
        SwitchSectionSyntax? previousSection = previous.Parent?.AncestorsAndSelf()
            .OfType<SwitchSectionSyntax>()
            .FirstOrDefault();
        SwitchSectionSyntax? nextSection = next.Parent?.AncestorsAndSelf()
            .OfType<SwitchSectionSyntax>()
            .FirstOrDefault();
        return previousSection != null
            && nextSection != null
            && previousSection != nextSection
            && previousSection.Parent == nextSection.Parent;
    }

    private static StatementSyntax? GetStatementInContainingList(SyntaxToken token)
    {
        for (SyntaxNode? node = token.Parent; node != null; node = node.Parent)
        {
            if (node is StatementSyntax statement
                && (statement.Parent is BlockSyntax || statement.Parent is SwitchSectionSyntax))
            {
                return statement;
            }
        }

        return null;
    }

    private static int CountLineBreaks(ReadOnlySpan<char> text)
    {
        int lineBreaks = 0;
        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] == '\r')
            {
                lineBreaks++;
                if (index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }
            }
            else if (text[index] == '\n')
            {
                lineBreaks++;
            }
        }

        return lineBreaks;
    }

    private static bool IsAttributeDeclarationBoundary(SyntaxToken previous, SyntaxToken next)
    {
        return previous.Parent is AttributeListSyntax attributeList
            && attributeList.CloseBracketToken == previous
            && attributeList.Parent == next.Parent?.AncestorsAndSelf()
                .OfType<MemberDeclarationSyntax>()
                .FirstOrDefault();
    }

    private static bool IsAttributeListBoundary(SyntaxToken previous, SyntaxToken next)
    {
        return previous.Parent is AttributeListSyntax previousList
            && next.Parent is AttributeListSyntax nextList
            && previousList != nextList
            && previousList.Parent == nextList.Parent;
    }

    private static bool IsMemberBoundary(SyntaxToken previous, SyntaxToken next)
    {
        SyntaxNode? previousParent = previous.Parent;
        SyntaxNode? nextParent = next.Parent;
        if (previousParent == null || nextParent == null)
        {
            return false;
        }

        MemberDeclarationSyntax? previousMember = previousParent.AncestorsAndSelf()
            .OfType<MemberDeclarationSyntax>()
            .FirstOrDefault();
        MemberDeclarationSyntax? nextMember = nextParent.AncestorsAndSelf()
            .OfType<MemberDeclarationSyntax>()
            .FirstOrDefault();
        return previousMember != null
            && nextMember != null
            && previousMember != nextMember
            && previousMember.Parent == nextMember.Parent;
    }

    private static bool IsControlKeyword(SyntaxToken token)
    {
        return token.IsKind(SyntaxKind.IfKeyword)
            || token.IsKind(SyntaxKind.ForKeyword)
            || token.IsKind(SyntaxKind.ForEachKeyword)
            || token.IsKind(SyntaxKind.WhileKeyword)
            || token.IsKind(SyntaxKind.SwitchKeyword)
            || token.IsKind(SyntaxKind.CatchKeyword)
            || token.IsKind(SyntaxKind.UsingKeyword)
            || token.IsKind(SyntaxKind.LockKeyword)
            || token.IsKind(SyntaxKind.FixedKeyword);
    }

    private static bool IsBinaryOperator(SyntaxToken token)
    {
        return token.Parent is BinaryExpressionSyntax binary && binary.OperatorToken == token;
    }

    private static bool WouldMergeTokensWithoutSpace(SyntaxToken previous, SyntaxToken next)
    {
        return string.Concat(previous.Text, next.Text) is
            "++" or "--" or "+++" or "---" or "->" or "&&" or "||" or "??" or "?." or "?["
            or "<<" or ">>" or "<=" or ">=" or "==" or "!=" or "=>"
            or "+=" or "-=" or "*=" or "/=" or "%=" or "&=" or "|=" or "^="
            or "<<=" or ">>=" or "??=" or "/*" or "//";
    }

    private static bool IsOperator(SyntaxToken token)
    {
        SyntaxNode? parent = token.Parent;
        if (IsBinaryOperator(token))
        {
            return true;
        }

        if (parent is ConditionalExpressionSyntax conditional
            && (conditional.QuestionToken == token || conditional.ColonToken == token))
        {
            return true;
        }

        if (parent is AssignmentExpressionSyntax assignment && assignment.OperatorToken == token)
        {
            return true;
        }

        if (parent is EqualsValueClauseSyntax equalsValue && equalsValue.EqualsToken == token)
        {
            return true;
        }

        if (parent is LambdaExpressionSyntax lambda && lambda.ArrowToken == token)
        {
            return true;
        }

        if (parent is SwitchExpressionArmSyntax switchArm && switchArm.EqualsGreaterThanToken == token)
        {
            return true;
        }

        return parent is ArrowExpressionClauseSyntax arrow && arrow.ArrowToken == token;
    }

    private static bool TryGetInlineBlockCommentBounds(
        string gap,
        out int commentStart,
        out int commentLength)
    {
        commentStart = 0;
        commentLength = 0;
        while (commentStart < gap.Length && (gap[commentStart] == ' ' || gap[commentStart] == '\t'))
        {
            commentStart++;
        }

        if (commentStart + 1 >= gap.Length
            || gap[commentStart] != '/'
            || gap[commentStart + 1] != '*')
        {
            return false;
        }

        int commentEnd = gap.IndexOf("*/", commentStart + 2, StringComparison.Ordinal);
        if (commentEnd < 0)
        {
            return false;
        }

        commentEnd += 2;
        for (int index = commentStart; index < commentEnd; index++)
        {
            if (gap[index] == '\r' || gap[index] == '\n')
            {
                return false;
            }
        }

        for (int index = commentEnd; index < gap.Length; index++)
        {
            if (!char.IsWhiteSpace(gap[index]))
            {
                return false;
            }
        }

        commentLength = commentEnd - commentStart;
        return true;
    }

    private static void AppendInlineBlockComment(
        StringBuilder output,
        string gap,
        int commentStart,
        int commentLength,
        SyntaxToken previous,
        FormatOptions options,
        bool closeOnNextLine)
    {
        if (previous.RawKind != 0 && options.SpaceAroundBlockComments)
        {
            output.Append(' ');
        }

        output.Append(gap.AsSpan(commentStart, commentLength));
        if (!closeOnNextLine && options.SpaceAroundBlockComments)
        {
            output.Append(' ');
        }
    }

    private static bool TryAppendPreprocessorGap(
        StringBuilder output,
        string gap,
        SyntaxToken next,
        int depth,
        string indentation,
        FormatOptions options,
        string source,
        string sourceNewLine,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns)
    {
        bool hasDirectiveTrivia = next.LeadingTrivia.Any(trivia => trivia.GetStructure() is DirectiveTriviaSyntax);
        bool hasDisabledText = next.LeadingTrivia.Any(trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia));
        if (!hasDirectiveTrivia || hasDisabledText)
        {
            return false;
        }

        string newLine = GetNewLine(gap, options.NewLine, sourceNewLine);
        int directiveDepth = next.IsKind(SyntaxKind.CloseBraceToken) ? depth + 1 : depth;
        int index = 0;
        bool lineAfterBreak = false;
        while (index < gap.Length)
        {
            int lineStart = index;
            while (index < gap.Length && gap[index] != '\r' && gap[index] != '\n')
            {
                index++;
            }

            ReadOnlySpan<char> line = gap.AsSpan(lineStart, index - lineStart);
            int contentStart = 0;
            while (contentStart < line.Length && (line[contentStart] == ' ' || line[contentStart] == '\t'))
            {
                contentStart++;
            }

            if (contentStart < line.Length)
            {
                AppendIndent(output, indentation, directiveDepth);
                output.Append(line[contentStart..]);
                lineAfterBreak = false;
            }

            if (index < gap.Length)
            {
                if (gap[index] == '\r' && index + 1 < gap.Length && gap[index + 1] == '\n')
                {
                    index++;
                }

                index++;
                output.Append(newLine);
                lineAfterBreak = true;
            }
        }

        if (lineAfterBreak)
        {
            AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
        }

        return true;
    }

    private static bool TryAppendBlockCommentGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        FormatOptions options)
    {
        if (!options.SpaceAroundBlockComments)
        {
            return false;
        }

        int commentStart = 0;
        while (commentStart < gap.Length && (gap[commentStart] == ' ' || gap[commentStart] == '\t'))
        {
            commentStart++;
        }

        if (commentStart + 1 >= gap.Length
            || gap[commentStart] != '/'
            || gap[commentStart + 1] != '*')
        {
            return false;
        }

        int commentEnd = gap.IndexOf("*/", commentStart + 2, StringComparison.Ordinal);
        if (commentEnd < 0)
        {
            return false;
        }

        commentEnd += 2;
        for (int index = commentStart; index < commentEnd; index++)
        {
            if (gap[index] == '\r' || gap[index] == '\n')
            {
                return false;
            }
        }

        for (int index = commentEnd; index < gap.Length; index++)
        {
            if (gap[index] != ' ' && gap[index] != '\t')
            {
                return false;
            }
        }

        if (previous.RawKind != 0)
        {
            output.Append(' ');
        }

        output.Append(gap.AsSpan(commentStart, commentEnd - commentStart));
        if (!next.IsKind(SyntaxKind.EndOfFileToken))
        {
            output.Append(' ');
        }

        return true;
    }

    private static bool TryAppendLineCommentGap(
        StringBuilder output,
        string gap,
        SyntaxToken previous,
        SyntaxToken next,
        int depth,
        string indentation,
        FormatOptions options,
        string source,
        string sourceNewLine,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns)
    {
        if (!options.SpaceBeforeLineComment || previous.RawKind == 0)
        {
            return false;
        }

        int commentStart = 0;
        while (commentStart < gap.Length && (gap[commentStart] == ' ' || gap[commentStart] == '\t'))
        {
            commentStart++;
        }

        if (commentStart + 1 >= gap.Length
            || gap[commentStart] != '/'
            || gap[commentStart + 1] != '/')
        {
            return false;
        }

        output.Append(' ');
        int trailingWhitespaceStart = gap.Length;
        while (trailingWhitespaceStart > commentStart && char.IsWhiteSpace(gap[trailingWhitespaceStart - 1]))
        {
            trailingWhitespaceStart--;
        }

        output.Append(gap.AsSpan(commentStart, trailingWhitespaceStart - commentStart));
        ReadOnlySpan<char> trailingWhitespace = gap.AsSpan(trailingWhitespaceStart);
        int trailingLineBreaks = CountLineBreaks(trailingWhitespace);
        if (trailingLineBreaks > 0)
        {
            string newLine = GetNewLine(gap, options.NewLine, sourceNewLine);
            for (int line = 0; line < trailingLineBreaks; line++)
            {
                output.Append(newLine);
            }

            if (!next.IsKind(SyntaxKind.EndOfFileToken))
            {
                AppendContinuationIndent(output, indentation, next, source, options, depth, controlHeaderOpenParenColumns);
            }
        }
        else
        {
            output.Append(trailingWhitespace);
        }

        return true;
    }

    private static bool IsWhitespace(ReadOnlySpan<char> text)
    {
        foreach (char character in text)
        {
            if (character != ' ' && character != '\t' && character != '\r' && character != '\n')
            {
                return false;
            }
        }

        return true;
    }

    private static void AppendContinuationIndent(
        StringBuilder output,
        string indentation,
        SyntaxToken token,
        string source,
        FormatOptions options,
        int depth,
        IReadOnlyDictionary<int, long> controlHeaderOpenParenColumns,
        IReadOnlyDictionary<SyntaxNode, SyntaxNode>? assignmentWrapCandidates = null)
    {
        if (TryGetControlHeader(token, out ControlHeaderInfo header))
        {
            AppendControlHeaderIndent(
                output,
                indentation,
                token,
                source,
                options,
                depth,
                header,
                options.Wrapping.GetControlHeader(header.Kind),
                controlHeaderOpenParenColumns);
            return;
        }

        AppendIndent(
            output,
            indentation,
            depth + GetContinuationIndentExtra(token, source, options, assignmentWrapCandidates));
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

        if (options.AssignmentContinuationIndent.HasValue
            && options.AssignmentContinuationIndent.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Assignment continuation indentation cannot be negative.");
        }

        if (options.TabWidth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Tab width must be positive.");
        }

        if (options.BlankLinesBetweenMembers < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Blank lines between members cannot be negative.");
        }

        if (options.LineWidth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Line width cannot be negative.");
        }

        foreach ((WrappingCategory category, int width) in options.Wrapping.Widths)
        {
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    $"Wrapping width for {category} must be positive.");
            }
        }

        foreach ((ControlHeaderKind kind, ControlHeaderWrappingOptions header) in options.Wrapping.ControlHeaders)
        {
            if (header.Indentation is < 0 or > 2)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    $"Control header indentation for {kind} must be 0, 1, or 2.");
            }
        }

        if (options.NewLine != null && options.NewLine != "\n" && options.NewLine != "\r\n")
        {
            throw new ArgumentException("NewLine must be LF or CRLF.", nameof(options));
        }
    }
}
