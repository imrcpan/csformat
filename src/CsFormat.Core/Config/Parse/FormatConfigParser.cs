using System.Collections.Immutable;
using System.Text.Json;
using CsFormat.Core.Format;

namespace CsFormat.Core.Config.Parse;

public sealed record FormatFilePatterns(IReadOnlyList<string> Include, IReadOnlyList<string> Exclude);

public sealed record FormatOverride(IReadOnlyList<string> Include, bool Enabled);

public sealed record FormatConfigResult(
    FormatOptions? Options,
    string? Error,
    FormatFilePatterns? Files = null,
    IReadOnlyList<FormatOverride>? Overrides = null,
    IReadOnlyList<string>? Warnings = null,
    bool StopsInheritance = false)
{
    public bool IsValid => Options != null;
}

public static class FormatConfigParser
{
    private static readonly (string Name, WrappingCategory Category)[] WrappingWidthCategories =
    [
        ("arguments", WrappingCategory.Arguments),
        ("elementArguments", WrappingCategory.ElementArguments),
        ("parameters", WrappingCategory.Parameters),
        ("baseTypes", WrappingCategory.BaseTypes),
        ("attributeArguments", WrappingCategory.AttributeArguments),
        ("attributeLists", WrappingCategory.AttributeLists),
        ("typeArguments", WrappingCategory.TypeArguments),
        ("functionPointerParameters", WrappingCategory.FunctionPointerParameters),
        ("typeParameters", WrappingCategory.TypeParameters),
        ("typeConstraints", WrappingCategory.TypeConstraints),
        ("tupleExpressions", WrappingCategory.TupleExpressions),
        ("tupleTypes", WrappingCategory.TupleTypes),
        ("objectInitializer", WrappingCategory.ObjectInitializer),
        ("anonymousObjectInitializer", WrappingCategory.AnonymousObjectInitializer),
        ("arrayInitializer", WrappingCategory.ArrayInitializer),
        ("enumMembers", WrappingCategory.EnumMembers),
        ("collectionInitializer", WrappingCategory.CollectionInitializer),
        ("collectionExpressions", WrappingCategory.CollectionExpressions),
        ("fluentCalls", WrappingCategory.FluentCalls),
        ("conditionalAccessCalls", WrappingCategory.ConditionalAccessCalls),
        ("binaryExpressions", WrappingCategory.BinaryExpressions),
        ("patterns", WrappingCategory.Patterns),
        ("propertyPatterns", WrappingCategory.PropertyPatterns),
        ("listPatterns", WrappingCategory.ListPatterns),
        ("positionalPatterns", WrappingCategory.PositionalPatterns),
        ("rangeExpressions", WrappingCategory.RangeExpressions),
        ("parenthesizedExpressions", WrappingCategory.ParenthesizedExpressions),
        ("lambdaBodies", WrappingCategory.LambdaBodies),
        ("expressionBodies", WrappingCategory.ExpressionBodies),
        ("castExpressions", WrappingCategory.CastExpressions),
        ("awaitExpressions", WrappingCategory.AwaitExpressions),
        ("prefixUnaryExpressions", WrappingCategory.PrefixUnaryExpressions),
        ("prefixKeywordExpressions", WrappingCategory.PrefixKeywordExpressions),
        ("throwExpressions", WrappingCategory.ThrowExpressions),
        ("newExpressions", WrappingCategory.NewExpressions),
        ("stackAllocExpressions", WrappingCategory.StackAllocExpressions),
        ("defaultExpressions", WrappingCategory.DefaultExpressions),
        ("checkedExpressions", WrappingCategory.CheckedExpressions),
        ("withExpressions", WrappingCategory.WithExpressions),
        ("asExpressions", WrappingCategory.AsExpressions),
        ("isExpressions", WrappingCategory.IsExpressions),
        ("conditionalExpressions", WrappingCategory.ConditionalExpressions),
        ("switchExpressions", WrappingCategory.SwitchExpressions),
        ("assignments", WrappingCategory.Assignments),
        ("queryClauses", WrappingCategory.QueryClauses)
    ];

    private static readonly (string Name, ControlHeaderKind Kind)[] ControlHeaderKinds =
    [
        ("if", ControlHeaderKind.If),
        ("for", ControlHeaderKind.For),
        ("foreach", ControlHeaderKind.Foreach),
        ("while", ControlHeaderKind.While),
        ("doWhile", ControlHeaderKind.DoWhile),
        ("switch", ControlHeaderKind.Switch),
        ("catch", ControlHeaderKind.Catch),
        ("using", ControlHeaderKind.Using),
        ("lock", ControlHeaderKind.Lock),
        ("fixed", ControlHeaderKind.Fixed)
    ];

    private static readonly (string Name, WrappingCategory Category)[] ClosingDelimiterCategories =
    [
        ("arguments", WrappingCategory.Arguments),
        ("elementArguments", WrappingCategory.ElementArguments),
        ("parameters", WrappingCategory.Parameters),
        ("attributeArguments", WrappingCategory.AttributeArguments),
        ("attributeLists", WrappingCategory.AttributeLists),
        ("typeArguments", WrappingCategory.TypeArguments),
        ("functionPointerParameters", WrappingCategory.FunctionPointerParameters),
        ("typeParameters", WrappingCategory.TypeParameters),
        ("tupleExpressions", WrappingCategory.TupleExpressions),
        ("tupleTypes", WrappingCategory.TupleTypes),
        ("objectInitializer", WrappingCategory.ObjectInitializer),
        ("anonymousObjectInitializer", WrappingCategory.AnonymousObjectInitializer),
        ("arrayInitializer", WrappingCategory.ArrayInitializer),
        ("enumMembers", WrappingCategory.EnumMembers),
        ("collectionInitializer", WrappingCategory.CollectionInitializer),
        ("collectionExpressions", WrappingCategory.CollectionExpressions),
        ("withExpressions", WrappingCategory.WithExpressions),
        ("patterns", WrappingCategory.Patterns),
        ("propertyPatterns", WrappingCategory.PropertyPatterns),
        ("listPatterns", WrappingCategory.ListPatterns),
        ("positionalPatterns", WrappingCategory.PositionalPatterns),
        ("parenthesizedExpressions", WrappingCategory.ParenthesizedExpressions),
        ("switchExpressions", WrappingCategory.SwitchExpressions)
    ];

    private static readonly string[] ClosingDelimiterPropertyNames =
        ClosingDelimiterCategories.Select(category => category.Name).ToArray();

    private static readonly string[] WrappingWidthPropertyNames =
        WrappingWidthCategories.Select(category => category.Name).ToArray();

    public static FormatConfigResult Parse(
        string text,
        bool strict = false,
        FormatOptions? defaults = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(
                text,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                    MaxDepth = 32
                });
        }
        catch (JsonException exception)
        {
            long line = (exception.LineNumber ?? 0) + 1;
            long column = (exception.BytePositionInLine ?? 0) + 1;
            return new FormatConfigResult(
                null,
                $"Invalid JSONC at line {line}, column {column}: {exception.Message}");
        }

        using (document)
        {
            var warnings = new List<string>();
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Invalid("The configuration root must be an object.");
            }

            if (!root.TryGetPropertyIgnoreCase("version", out JsonElement version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out int versionNumber)
                || versionNumber != 1)
            {
                string location = TryFindVersionLocation(text, out long line, out long column)
                    ? $"line {line}, column {column}"
                    : "line 1, column 1";
                return Invalid($"The configuration must specify version 1 ({location}).");
            }

            string? rootError = CheckProperties(root, strict, warnings, "$schema", "version", "root", "baseStyle", "files", "format", "overrides");
            if (rootError != null)
            {
                return Invalid(rootError);
            }

            bool stopsInheritance = false;
            if (root.TryGetPropertyIgnoreCase("root", out JsonElement rootMarker))
            {
                if (rootMarker.ValueKind != JsonValueKind.True && rootMarker.ValueKind != JsonValueKind.False)
                {
                    return Invalid("root must be a boolean.");
                }

                stopsInheritance = rootMarker.GetBoolean();
            }

            if (root.TryGetPropertyIgnoreCase("baseStyle", out JsonElement baseStyle)
                && (baseStyle.ValueKind != JsonValueKind.String || !string.Equals(baseStyle.GetString(), "default", StringComparison.OrdinalIgnoreCase)))
            {
                return Invalid("Only the default baseStyle is currently supported.");
            }

            FormatFilePatterns? files = null;
            if (root.TryGetPropertyIgnoreCase("files", out JsonElement filesElement))
            {
                if (filesElement.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The files setting must be an object.");
                }

                string? filesError = CheckProperties(filesElement, strict, warnings, "include", "exclude");
                if (filesError != null)
                {
                    return Invalid(filesError);
                }

                var include = new List<string>();
                var exclude = new List<string>();
                if (!ReadPatterns(filesElement, "include", include, out string? error)
                    || !ReadPatterns(filesElement, "exclude", exclude, out error))
                {
                    return Invalid(error!);
                }

                files = new FormatFilePatterns(include, exclude);
            }

            var overrides = new List<FormatOverride>();
            if (root.TryGetPropertyIgnoreCase("overrides", out JsonElement overridesElement))
            {
                if (overridesElement.ValueKind != JsonValueKind.Array)
                {
                    return Invalid("overrides must be an array.");
                }

                int overrideIndex = 0;
                foreach (JsonElement overrideElement in overridesElement.EnumerateArray())
                {
                    if (overrideElement.ValueKind != JsonValueKind.Object)
                    {
                        return Invalid($"overrides[{overrideIndex}] must be an object.");
                    }

                    string? overrideError = CheckProperties(overrideElement, strict, warnings, "include", "format");
                    if (overrideError != null)
                    {
                        return Invalid(overrideError);
                    }

                    var include = new List<string>();
                    if (!ReadPatterns(
                        overrideElement,
                        "include",
                        include,
                        out string? patternError,
                        $"overrides[{overrideIndex}]"))
                    {
                        return Invalid(patternError!);
                    }

                    if (include.Count == 0)
                    {
                        return Invalid($"overrides[{overrideIndex}].include must contain at least one pattern.");
                    }

                    if (!overrideElement.TryGetPropertyIgnoreCase("format", out JsonElement overrideFormat)
                        || overrideFormat.ValueKind != JsonValueKind.Object)
                    {
                        return Invalid($"overrides[{overrideIndex}].format must be an object.");
                    }

                    string? overrideFormatError = CheckProperties(overrideFormat, strict, warnings, "enabled");
                    if (overrideFormatError != null)
                    {
                        return Invalid(overrideFormatError);
                    }

                    if (!overrideFormat.TryGetPropertyIgnoreCase("enabled", out JsonElement enabled)
                        || enabled.ValueKind != JsonValueKind.True && enabled.ValueKind != JsonValueKind.False)
                    {
                        return Invalid($"overrides[{overrideIndex}].format.enabled must be a boolean.");
                    }

                    overrides.Add(new FormatOverride(include, enabled.GetBoolean()));
                    overrideIndex++;
                }
            }

            FormatOptions options = defaults ?? new();
            if (!root.TryGetPropertyIgnoreCase("format", out JsonElement format))
            {
                return new FormatConfigResult(options, null, files, overrides, warnings, stopsInheritance);
            }

            if (format.ValueKind != JsonValueKind.Object)
            {
                return Invalid("The format setting must be an object.");
            }

            string? formatError = CheckProperties(format, strict, warnings, "indentation", "lineEnding", "lineWidth", "blankLinesBetweenMembers", "blankLinePolicy", "finalNewline", "newLines", "spacing", "braces", "wrapping", "blocks");
            if (formatError != null)
            {
                return Invalid(formatError);
            }

            if (format.TryGetPropertyIgnoreCase("indentation", out JsonElement indentation))
            {
                if (indentation.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The indentation setting must be an object.");
                }

                string? indentationError = CheckProperties(indentation, strict, warnings, "style", "size", "tabWidth", "assignmentContinuation");
                if (indentationError != null)
                {
                    return Invalid(indentationError);
                }

                bool useTabs = options.UseTabs;
                if (indentation.TryGetPropertyIgnoreCase("style", out JsonElement style))
                {
                    if (style.ValueKind != JsonValueKind.String)
                    {
                        return Invalid("indentation.style must be a string.");
                    }

                    string? styleName = style.GetString();
                    if (!string.Equals(styleName, "space", StringComparison.OrdinalIgnoreCase) && !string.Equals(styleName, "tab", StringComparison.OrdinalIgnoreCase))
                    {
                        return Invalid("indentation.style must be 'space' or 'tab'.");
                    }

                    useTabs = string.Equals(styleName, "tab", StringComparison.OrdinalIgnoreCase);
                }

                int indentSize = options.IndentSize;
                if (indentation.TryGetPropertyIgnoreCase("size", out JsonElement size))
                {
                    if (size.ValueKind != JsonValueKind.Number
                        || !size.TryGetInt32(out indentSize)
                        || indentSize < 1)
                    {
                        return Invalid("indentation.size must be a positive integer.");
                    }
                }

                int tabWidth = options.TabWidth;
                if (indentation.TryGetPropertyIgnoreCase("tabWidth", out JsonElement tabWidthElement))
                {
                    if (tabWidthElement.ValueKind != JsonValueKind.Number
                        || !tabWidthElement.TryGetInt32(out tabWidth)
                        || tabWidth < 1)
                    {
                        return Invalid("indentation.tabWidth must be a positive integer.");
                    }
                }

                int? assignmentContinuation = options.AssignmentContinuationIndent;
                if (indentation.TryGetPropertyIgnoreCase("assignmentContinuation", out JsonElement assignmentContinuationElement))
                {
                    if (assignmentContinuationElement.ValueKind != JsonValueKind.Number
                        || !assignmentContinuationElement.TryGetInt32(out int configuredAssignmentContinuation)
                        || configuredAssignmentContinuation < 0)
                    {
                        return Invalid("indentation.assignmentContinuation must be a non-negative integer.");
                    }

                    assignmentContinuation = configuredAssignmentContinuation;
                }

                options = options with
                {
                    UseTabs = useTabs,
                    IndentSize = indentSize,
                    TabWidth = tabWidth,
                    AssignmentContinuationIndent = assignmentContinuation
                };
            }

            if (format.TryGetPropertyIgnoreCase("finalNewline", out JsonElement finalNewline))
            {
                if (finalNewline.ValueKind != JsonValueKind.True && finalNewline.ValueKind != JsonValueKind.False)
                {
                    return Invalid("finalNewline must be a boolean.");
                }

                options = options with { FinalNewline = finalNewline.GetBoolean() };
            }

            if (format.TryGetPropertyIgnoreCase("lineWidth", out JsonElement lineWidth))
            {
                if (lineWidth.ValueKind != JsonValueKind.Number
                    || !lineWidth.TryGetInt32(out int width)
                    || width < 1)
                {
                    return Invalid("lineWidth must be a positive integer.");
                }

                options = options with { LineWidth = width };
            }

            if (format.TryGetPropertyIgnoreCase("blankLinesBetweenMembers", out JsonElement blankLines))
            {
                if (blankLines.ValueKind != JsonValueKind.Number
                    || !blankLines.TryGetInt32(out int count)
                    || count < 0)
                {
                    return Invalid("blankLinesBetweenMembers must be a non-negative integer.");
                }

                options = options with { BlankLinesBetweenMembers = count };
            }

            if (format.TryGetPropertyIgnoreCase("blankLinePolicy", out JsonElement blankLinePolicy))
            {
                if (blankLinePolicy.ValueKind != JsonValueKind.String
                    || !string.Equals(blankLinePolicy.GetString(), "preserveAtMostOne", StringComparison.OrdinalIgnoreCase))
                {
                    return Invalid("blankLinePolicy must be 'preserveAtMostOne'.");
                }

                options = options with { BlankLinePolicy = BlankLinePolicy.PreserveAtMostOne };
            }

            if (format.TryGetPropertyIgnoreCase("lineEnding", out JsonElement lineEnding))
            {
                if (lineEnding.ValueKind != JsonValueKind.String)
                {
                    return Invalid("lineEnding must be a string.");
                }

                string? value = lineEnding.GetString();
                if (!string.Equals(value, "preserve", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(value, "lf", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(value, "crlf", StringComparison.OrdinalIgnoreCase))
                {
                    return Invalid("lineEnding must be 'preserve', 'lf', or 'crlf'.");
                }

                string? newLine = string.Equals(value, "lf", StringComparison.OrdinalIgnoreCase)
                    ? "\n"
                    : string.Equals(value, "crlf", StringComparison.OrdinalIgnoreCase)
                        ? "\r\n"
                        : null;
                options = options with { NewLine = newLine };
            }

            if (format.TryGetPropertyIgnoreCase("spacing", out JsonElement spacing))
            {
                if (spacing.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The spacing setting must be an object.");
                }

                string? spacingError = CheckProperties(
                    spacing,
                    strict,
                    warnings,
                    "spaceAfterComma",
                    "spaceAroundOperators",
                    "binaryOperatorSpacing",
                    "spaceAfterControlKeyword",
                    "spaceAfterCast",
                    "spaceBeforeLineComment",
                    "spaceAroundBlockComments",
                    "spacesWithinParentheses",
                    "spacesWithinBrackets",
                    "spacesWithinAttributes",
                    "spacesWithinGenericDelimiters");
                if (spacingError != null)
                {
                    return Invalid(spacingError);
                }

                bool spaceAfterComma = options.SpaceAfterComma;
                bool spaceAroundOperators = options.SpaceAroundOperators;
                OperatorSpacingStyle? binaryOperatorSpacing = options.BinaryOperatorSpacing;
                bool spaceAfterControlKeyword = options.SpaceAfterControlKeyword;
                bool spaceAfterCast = options.SpaceAfterCast;
                bool spaceBeforeLineComment = options.SpaceBeforeLineComment;
                bool spaceAroundBlockComments = options.SpaceAroundBlockComments;
                bool spacesWithinParentheses = options.SpacesWithinParentheses;
                bool spacesWithinBrackets = options.SpacesWithinBrackets;
                bool spacesWithinAttributes = options.SpacesWithinAttributes;
                bool spacesWithinGenericDelimiters = options.SpacesWithinGenericDelimiters;

                if (!ReadBoolean(spacing, "spaceAfterComma", ref spaceAfterComma, out string? error)
                    || !ReadBoolean(spacing, "spaceAroundOperators", ref spaceAroundOperators, out error)
                    || !ReadOperatorSpacing(spacing, "binaryOperatorSpacing", ref binaryOperatorSpacing, out error)
                    || !ReadBoolean(spacing, "spaceAfterControlKeyword", ref spaceAfterControlKeyword, out error)
                    || !ReadBoolean(spacing, "spaceAfterCast", ref spaceAfterCast, out error)
                    || !ReadBoolean(spacing, "spaceBeforeLineComment", ref spaceBeforeLineComment, out error)
                    || !ReadBoolean(spacing, "spaceAroundBlockComments", ref spaceAroundBlockComments, out error)
                    || !ReadBoolean(spacing, "spacesWithinParentheses", ref spacesWithinParentheses, out error)
                    || !ReadBoolean(spacing, "spacesWithinBrackets", ref spacesWithinBrackets, out error)
                    || !ReadBoolean(spacing, "spacesWithinAttributes", ref spacesWithinAttributes, out error)
                    || !ReadBoolean(spacing, "spacesWithinGenericDelimiters", ref spacesWithinGenericDelimiters, out error))
                {
                    return Invalid(error!);
                }

                options = options with
                {
                    SpaceAfterComma = spaceAfterComma,
                    SpaceAroundOperators = spaceAroundOperators,
                    BinaryOperatorSpacing = binaryOperatorSpacing,
                    SpaceAfterControlKeyword = spaceAfterControlKeyword,
                    SpaceAfterCast = spaceAfterCast,
                    SpaceBeforeLineComment = spaceBeforeLineComment,
                    SpaceAroundBlockComments = spaceAroundBlockComments,
                    SpacesWithinParentheses = spacesWithinParentheses,
                    SpacesWithinBrackets = spacesWithinBrackets,
                    SpacesWithinAttributes = spacesWithinAttributes,
                    SpacesWithinGenericDelimiters = spacesWithinGenericDelimiters
                };
            }

            if (format.TryGetPropertyIgnoreCase("braces", out JsonElement bracesElement))
            {
                if (bracesElement.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The braces setting must be an object.");
                }

                string? bracesError = CheckProperties(
                    bracesElement,
                    strict,
                    warnings,
                    "types",
                    "methods",
                    "accessors",
                    "controlBlocks",
                    "initializers",
                    "namespaces",
                    "lambdas",
                    "anonymousMethods",
                    "ifStatements",
                    "loops",
                    "switchStatements");
                if (bracesError != null)
                {
                    return Invalid(bracesError);
                }

                BraceOptions braces = options.Braces;
                BracePlacement types = braces.Types;
                BracePlacement methods = braces.Methods;
                BracePlacement accessors = braces.Accessors;
                BracePlacement controlBlocks = braces.ControlBlocks;
                if (!ReadBrace(bracesElement, "controlBlocks", ref controlBlocks, out string? error))
                {
                    return Invalid(error!);
                }

                BracePlacement ifStatements = braces.IfStatements ?? controlBlocks;
                BracePlacement loops = braces.Loops ?? controlBlocks;
                BracePlacement switchStatements = braces.SwitchStatements ?? controlBlocks;
                BracePlacement initializers = braces.Initializers;
                BracePlacement namespaces = braces.Namespaces;
                BracePlacement lambdas = braces.Lambdas;
                BracePlacement anonymousMethods = braces.AnonymousMethods;

                if (!ReadBrace(bracesElement, "types", ref types, out error)
                    || !ReadBrace(bracesElement, "methods", ref methods, out error)
                    || !ReadBrace(bracesElement, "accessors", ref accessors, out error)
                    || !ReadBrace(bracesElement, "initializers", ref initializers, out error)
                    || !ReadBrace(bracesElement, "namespaces", ref namespaces, out error)
                    || !ReadBrace(bracesElement, "lambdas", ref lambdas, out error)
                    || !ReadBrace(bracesElement, "anonymousMethods", ref anonymousMethods, out error)
                    || !ReadBrace(bracesElement, "ifStatements", ref ifStatements, out error)
                    || !ReadBrace(bracesElement, "loops", ref loops, out error)
                    || !ReadBrace(bracesElement, "switchStatements", ref switchStatements, out error))
                {
                    return Invalid(error!);
                }

                options = options with
                {
                    Braces = braces with
                    {
                        Types = types,
                        Methods = methods,
                        Accessors = accessors,
                        ControlBlocks = controlBlocks,
                        Initializers = initializers,
                        Namespaces = namespaces,
                        Lambdas = lambdas,
                        AnonymousMethods = anonymousMethods,
                        IfStatements = ifStatements,
                        Loops = loops,
                        SwitchStatements = switchStatements
                    }
                };
            }

            if (format.TryGetPropertyIgnoreCase("wrapping", out JsonElement wrappingElement))
            {
                if (wrappingElement.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The wrapping setting must be an object.");
                }

                string? wrappingError = CheckProperties(
                    wrappingElement,
                    strict,
                    warnings,
                    "arguments",
                    "elementArguments",
                    "parameters",
                    "baseTypes",
                    "attributeArguments",
                    "attributeLists",
                    "typeArguments",
                    "functionPointerParameters",
                    "typeParameters",
                    "typeConstraints",
                    "tupleExpressions",
                    "tupleTypes",
                    "objectInitializer",
                    "anonymousObjectInitializer",
                    "arrayInitializer",
                    "enumMembers",
                    "collectionInitializer",
                    "collectionExpressions",
                    "fluentCalls",
                    "conditionalAccessCalls",
                    "binaryExpressions",
                    "patterns",
                    "propertyPatterns",
                    "listPatterns",
                    "positionalPatterns",
                    "rangeExpressions",
                    "parenthesizedExpressions",
                    "lambdaBodies",
                    "expressionBodies",
                    "castExpressions",
                    "awaitExpressions",
                    "prefixUnaryExpressions",
                    "prefixKeywordExpressions",
                    "throwExpressions",
                    "newExpressions",
                    "stackAllocExpressions",
                    "defaultExpressions",
                    "checkedExpressions",
                    "withExpressions",
                    "asExpressions",
                    "isExpressions",
                    "conditionalExpressions",
                    "switchExpressions",
                    "assignments",
                    "assignmentBreakPreference",
                    "queryClauses",
                    "controlHeaders",
                    "widths",
                    "closingDelimiters",
                    "closingDelimiterOverrides");
                if (wrappingError != null)
                {
                    return Invalid(wrappingError);
                }

                ListWrapStyle arguments = options.Wrapping.Arguments;
                ListWrapStyle elementArguments = options.Wrapping.ElementArguments;
                ListWrapStyle parameters = options.Wrapping.Parameters;
                ListWrapStyle baseTypes = options.Wrapping.BaseTypes;
                ListWrapStyle attributeArguments = options.Wrapping.AttributeArguments;
                ListWrapStyle attributeLists = options.Wrapping.AttributeLists;
                ListWrapStyle typeArguments = options.Wrapping.TypeArguments;
                ListWrapStyle functionPointerParameters = options.Wrapping.FunctionPointerParameters;
                ListWrapStyle typeParameters = options.Wrapping.TypeParameters;
                ListWrapStyle typeConstraints = options.Wrapping.TypeConstraints;
                ListWrapStyle tupleExpressions = options.Wrapping.TupleExpressions;
                ListWrapStyle tupleTypes = options.Wrapping.TupleTypes;
                ListWrapStyle objectInitializer = options.Wrapping.ObjectInitializer;
                ListWrapStyle anonymousObjectInitializer = options.Wrapping.AnonymousObjectInitializer;
                ListWrapStyle arrayInitializer = options.Wrapping.ArrayInitializer;
                ListWrapStyle enumMembers = options.Wrapping.EnumMembers;
                ListWrapStyle collectionInitializer = options.Wrapping.CollectionInitializer;
                ListWrapStyle? collectionExpressions = options.Wrapping.CollectionExpressions;
                ListWrapStyle fluentCalls = options.Wrapping.FluentCalls;
                ListWrapStyle conditionalAccessCalls = options.Wrapping.ConditionalAccessCalls;
                ListWrapStyle binaryExpressions = options.Wrapping.BinaryExpressions;
                ListWrapStyle patterns = options.Wrapping.Patterns;
                ListWrapStyle propertyPatterns = options.Wrapping.PropertyPatterns;
                ListWrapStyle listPatterns = options.Wrapping.ListPatterns;
                ListWrapStyle positionalPatterns = options.Wrapping.PositionalPatterns;
                ListWrapStyle rangeExpressions = options.Wrapping.RangeExpressions;
                ListWrapStyle parenthesizedExpressions = options.Wrapping.ParenthesizedExpressions;
                ListWrapStyle lambdaBodies = options.Wrapping.LambdaBodies;
                ListWrapStyle expressionBodies = options.Wrapping.ExpressionBodies;
                ListWrapStyle castExpressions = options.Wrapping.CastExpressions;
                ListWrapStyle awaitExpressions = options.Wrapping.AwaitExpressions;
                ListWrapStyle prefixUnaryExpressions = options.Wrapping.PrefixUnaryExpressions;
                ListWrapStyle prefixKeywordExpressions = options.Wrapping.PrefixKeywordExpressions;
                ListWrapStyle throwExpressions = options.Wrapping.ThrowExpressions;
                ListWrapStyle newExpressions = options.Wrapping.NewExpressions;
                ListWrapStyle stackAllocExpressions = options.Wrapping.StackAllocExpressions;
                ListWrapStyle defaultExpressions = options.Wrapping.DefaultExpressions;
                ListWrapStyle checkedExpressions = options.Wrapping.CheckedExpressions;
                ListWrapStyle withExpressions = options.Wrapping.WithExpressions;
                ListWrapStyle asExpressions = options.Wrapping.AsExpressions;
                ListWrapStyle isExpressions = options.Wrapping.IsExpressions;
                ListWrapStyle conditionalExpressions = options.Wrapping.ConditionalExpressions;
                ListWrapStyle switchExpressions = options.Wrapping.SwitchExpressions;
                ListWrapStyle assignments = options.Wrapping.Assignments;
                AssignmentBreakPreference assignmentBreakPreference = options.Wrapping.AssignmentBreakPreference;
                ListWrapStyle queryClauses = options.Wrapping.QueryClauses;
                if (!ReadListWrap(wrappingElement, "arguments", ref arguments, out string? error)
                    || !ReadListWrap(wrappingElement, "elementArguments", ref elementArguments, out error)
                    || !ReadListWrap(wrappingElement, "parameters", ref parameters, out error)
                    || !ReadListWrap(wrappingElement, "baseTypes", ref baseTypes, out error)
                    || !ReadListWrap(wrappingElement, "attributeArguments", ref attributeArguments, out error)
                    || !ReadListWrap(wrappingElement, "attributeLists", ref attributeLists, out error)
                    || !ReadListWrap(wrappingElement, "typeArguments", ref typeArguments, out error)
                    || !ReadListWrap(wrappingElement, "functionPointerParameters", ref functionPointerParameters, out error)
                    || !ReadListWrap(wrappingElement, "typeParameters", ref typeParameters, out error)
                    || !ReadListWrap(wrappingElement, "typeConstraints", ref typeConstraints, out error)
                    || !ReadListWrap(wrappingElement, "tupleExpressions", ref tupleExpressions, out error)
                    || !ReadListWrap(wrappingElement, "tupleTypes", ref tupleTypes, out error)
                    || !ReadListWrap(wrappingElement, "objectInitializer", ref objectInitializer, out error)
                    || !ReadListWrap(wrappingElement, "anonymousObjectInitializer", ref anonymousObjectInitializer, out error)
                    || !ReadListWrap(wrappingElement, "arrayInitializer", ref arrayInitializer, out error)
                    || !ReadListWrap(wrappingElement, "enumMembers", ref enumMembers, out error)
                    || !ReadListWrap(wrappingElement, "collectionInitializer", ref collectionInitializer, out error)
                    || !ReadListWrap(wrappingElement, "fluentCalls", ref fluentCalls, out error)
                    || !ReadListWrap(wrappingElement, "conditionalAccessCalls", ref conditionalAccessCalls, out error)
                    || !ReadListWrap(wrappingElement, "binaryExpressions", ref binaryExpressions, out error)
                    || !ReadListWrap(wrappingElement, "patterns", ref patterns, out error)
                    || !ReadListWrap(wrappingElement, "propertyPatterns", ref propertyPatterns, out error)
                    || !ReadListWrap(wrappingElement, "listPatterns", ref listPatterns, out error)
                    || !ReadListWrap(wrappingElement, "positionalPatterns", ref positionalPatterns, out error)
                    || !ReadListWrap(wrappingElement, "rangeExpressions", ref rangeExpressions, out error)
                    || !ReadListWrap(wrappingElement, "parenthesizedExpressions", ref parenthesizedExpressions, out error)
                    || !ReadListWrap(wrappingElement, "lambdaBodies", ref lambdaBodies, out error)
                    || !ReadListWrap(wrappingElement, "expressionBodies", ref expressionBodies, out error)
                    || !ReadListWrap(wrappingElement, "castExpressions", ref castExpressions, out error)
                    || !ReadListWrap(wrappingElement, "awaitExpressions", ref awaitExpressions, out error)
                    || !ReadListWrap(wrappingElement, "prefixUnaryExpressions", ref prefixUnaryExpressions, out error)
                    || !ReadListWrap(wrappingElement, "prefixKeywordExpressions", ref prefixKeywordExpressions, out error)
                    || !ReadListWrap(wrappingElement, "throwExpressions", ref throwExpressions, out error)
                    || !ReadListWrap(wrappingElement, "newExpressions", ref newExpressions, out error)
                    || !ReadListWrap(wrappingElement, "stackAllocExpressions", ref stackAllocExpressions, out error)
                    || !ReadListWrap(wrappingElement, "defaultExpressions", ref defaultExpressions, out error)
                    || !ReadListWrap(wrappingElement, "checkedExpressions", ref checkedExpressions, out error)
                    || !ReadListWrap(wrappingElement, "withExpressions", ref withExpressions, out error)
                    || !ReadListWrap(wrappingElement, "asExpressions", ref asExpressions, out error)
                    || !ReadListWrap(wrappingElement, "isExpressions", ref isExpressions, out error)
                    || !ReadListWrap(wrappingElement, "conditionalExpressions", ref conditionalExpressions, out error)
                    || !ReadListWrap(wrappingElement, "switchExpressions", ref switchExpressions, out error)
                    || !ReadListWrap(wrappingElement, "assignments", ref assignments, out error)
                    || !ReadAssignmentBreakPreference(wrappingElement, ref assignmentBreakPreference, out error)
                    || !ReadListWrap(wrappingElement, "queryClauses", ref queryClauses, out error))
                {
                    return Invalid(error!);
                }

                ListWrapStyle collectionExpressionsValue = collectionExpressions ?? collectionInitializer;
                if (!ReadListWrap(wrappingElement, "collectionExpressions", ref collectionExpressionsValue, out error))
                {
                    return Invalid(error!);
                }

                if (wrappingElement.TryGetPropertyIgnoreCase("collectionExpressions", out _))
                {
                    collectionExpressions = collectionExpressionsValue;
                }

                ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions> controlHeaders =
                    options.Wrapping.ControlHeaders;
                if (!ReadControlHeaders(wrappingElement, strict, warnings, ref controlHeaders, out error))
                {
                    return Invalid(error!);
                }

                ImmutableDictionary<WrappingCategory, int> widths = options.Wrapping.Widths;
                if (!ReadWidthOverrides(wrappingElement, strict, warnings, ref widths, out error))
                {
                    return Invalid(error!);
                }

                ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement> closingDelimiters =
                    options.Wrapping.ClosingDelimiters;
                ImmutableDictionary<(WrappingCategory Category, int Index), ClosingDelimiterPlacement> closingDelimiterOverrides =
                    options.Wrapping.ClosingDelimiterOverrides;
                if (!ReadClosingDelimiters(
                        wrappingElement,
                        strict,
                        warnings,
                        ref closingDelimiters,
                        ref closingDelimiterOverrides,
                        out error))
                {
                    return Invalid(error!);
                }

                options = options with
                {
                    Wrapping = options.Wrapping with
                    {
                        Arguments = arguments,
                        ElementArguments = elementArguments,
                        Parameters = parameters,
                        BaseTypes = baseTypes,
                        AttributeArguments = attributeArguments,
                        AttributeLists = attributeLists,
                        TypeArguments = typeArguments,
                        FunctionPointerParameters = functionPointerParameters,
                        TypeParameters = typeParameters,
                        TypeConstraints = typeConstraints,
                        TupleExpressions = tupleExpressions,
                        TupleTypes = tupleTypes,
                        ObjectInitializer = objectInitializer,
                        AnonymousObjectInitializer = anonymousObjectInitializer,
                        ArrayInitializer = arrayInitializer,
                        EnumMembers = enumMembers,
                        CollectionInitializer = collectionInitializer,
                        CollectionExpressions = collectionExpressions,
                        FluentCalls = fluentCalls,
                        ConditionalAccessCalls = conditionalAccessCalls,
                        BinaryExpressions = binaryExpressions,
                        Patterns = patterns,
                        PropertyPatterns = propertyPatterns,
                        ListPatterns = listPatterns,
                        PositionalPatterns = positionalPatterns,
                        RangeExpressions = rangeExpressions,
                        ParenthesizedExpressions = parenthesizedExpressions,
                        LambdaBodies = lambdaBodies,
                        ExpressionBodies = expressionBodies,
                        CastExpressions = castExpressions,
                        AwaitExpressions = awaitExpressions,
                        PrefixUnaryExpressions = prefixUnaryExpressions,
                        PrefixKeywordExpressions = prefixKeywordExpressions,
                        ThrowExpressions = throwExpressions,
                        NewExpressions = newExpressions,
                        StackAllocExpressions = stackAllocExpressions,
                        DefaultExpressions = defaultExpressions,
                        CheckedExpressions = checkedExpressions,
                        WithExpressions = withExpressions,
                        AsExpressions = asExpressions,
                        IsExpressions = isExpressions,
                        ConditionalExpressions = conditionalExpressions,
                        SwitchExpressions = switchExpressions,
                        Assignments = assignments,
                        AssignmentBreakPreference = assignmentBreakPreference,
                        QueryClauses = queryClauses,
                        Widths = widths,
                        ControlHeaders = controlHeaders,
                        ClosingDelimiters = closingDelimiters,
                        ClosingDelimiterOverrides = closingDelimiterOverrides
                    }
                };
            }

            if (format.TryGetPropertyIgnoreCase("newLines", out JsonElement newLines))
            {
                if (newLines.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The newLines setting must be an object.");
                }

                string? newLinesError = CheckProperties(newLines, strict, warnings, "beforeElse", "beforeCatch", "beforeFinally", "beforeWhile", "betweenQueryClauses");
                if (newLinesError != null)
                {
                    return Invalid(newLinesError);
                }

                bool? newLineBeforeElse = options.NewLineBeforeElse;
                bool? newLineBeforeCatch = options.NewLineBeforeCatch;
                bool? newLineBeforeFinally = options.NewLineBeforeFinally;
                bool? newLineBeforeWhile = options.NewLineBeforeWhile;
                bool? newLineBetweenQueryClauses = options.NewLineBetweenQueryClauses;
                if (!ReadOptionalBoolean(newLines, "beforeElse", ref newLineBeforeElse, out newLinesError)
                    || !ReadOptionalBoolean(newLines, "beforeCatch", ref newLineBeforeCatch, out newLinesError)
                    || !ReadOptionalBoolean(newLines, "beforeFinally", ref newLineBeforeFinally, out newLinesError)
                    || !ReadOptionalBoolean(newLines, "beforeWhile", ref newLineBeforeWhile, out newLinesError)
                    || !ReadOptionalBoolean(newLines, "betweenQueryClauses", ref newLineBetweenQueryClauses, out newLinesError))
                {
                    return Invalid($"newLines.{newLinesError}");
                }

                options = options with
                {
                    NewLineBeforeElse = newLineBeforeElse,
                    NewLineBeforeCatch = newLineBeforeCatch,
                    NewLineBeforeFinally = newLineBeforeFinally,
                    NewLineBeforeWhile = newLineBeforeWhile,
                    NewLineBetweenQueryClauses = newLineBetweenQueryClauses
                };
            }

            if (format.TryGetPropertyIgnoreCase("blocks", out JsonElement blocks))
            {
                if (blocks.ValueKind != JsonValueKind.Object)
                {
                    return Invalid("The blocks setting must be an object.");
                }

                string? blocksError = CheckProperties(blocks, strict, warnings, "simpleBlocks", "simpleEmbeddedStatements");
                if (blocksError != null)
                {
                    return Invalid(blocksError);
                }

                if (blocks.TryGetPropertyIgnoreCase("simpleEmbeddedStatements", out JsonElement embeddedStatements))
                {
                    if (embeddedStatements.ValueKind != JsonValueKind.String)
                    {
                        return Invalid("blocks.simpleEmbeddedStatements must be a string.");
                    }

                    string? placement = embeddedStatements.GetString();
                    if (string.Equals(placement, "preserve", StringComparison.OrdinalIgnoreCase))
                    {
                        options = options with
                        {
                            SimpleEmbeddedStatements = SimpleEmbeddedStatementPlacement.Preserve
                        };
                    }
                    else if (string.Equals(placement, "sameLine", StringComparison.OrdinalIgnoreCase))
                    {
                        options = options with
                        {
                            SimpleEmbeddedStatements = SimpleEmbeddedStatementPlacement.SameLine
                        };
                    }
                    else if (string.Equals(placement, "nextLine", StringComparison.OrdinalIgnoreCase))
                    {
                        options = options with
                        {
                            SimpleEmbeddedStatements = SimpleEmbeddedStatementPlacement.NextLine
                        };
                    }
                    else
                    {
                        return Invalid("blocks.simpleEmbeddedStatements must be 'preserve', 'sameLine', or 'nextLine'.");
                    }
                }

                if (blocks.TryGetPropertyIgnoreCase("simpleBlocks", out JsonElement simpleBlocks))
                {
                    if (simpleBlocks.ValueKind != JsonValueKind.String)
                    {
                        return Invalid("blocks.simpleBlocks must be a string.");
                    }

                    string? style = simpleBlocks.GetString();
                    if (string.Equals(style, "singleLine", StringComparison.OrdinalIgnoreCase))
                    {
                        options = options with { SimpleBlocks = SimpleBlockStyle.SingleLine };
                    }
                    else if (string.Equals(style, "multiLine", StringComparison.OrdinalIgnoreCase))
                    {
                        options = options with { SimpleBlocks = SimpleBlockStyle.MultiLine };
                    }
                    else if (string.Equals(style, "preserve", StringComparison.OrdinalIgnoreCase))
                    {
                        options = options with { SimpleBlocks = SimpleBlockStyle.Preserve };
                    }
                    else
                    {
                        return Invalid("blocks.simpleBlocks must be 'singleLine', 'multiLine', or 'preserve'.");
                    }
                }
            }

            return new FormatConfigResult(options, null, files, overrides, warnings, stopsInheritance);
        }
    }

    public static bool HasRootMarker(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        try
        {
            using JsonDocument document = JsonDocument.Parse(
                text,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                    MaxDepth = 32
                });
            JsonElement root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetPropertyIgnoreCase("root", out JsonElement rootMarker)
                && rootMarker.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryFindVersionLocation(string text, out long line, out long column)
    {
        byte[] utf8 = System.Text.Encoding.UTF8.GetBytes(text);
        var reader = new Utf8JsonReader(
            utf8,
            new JsonReaderOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
                MaxDepth = 32
            });

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName
                && reader.CurrentDepth == 1
                && string.Equals(reader.GetString(), "version", StringComparison.OrdinalIgnoreCase)
                && reader.Read())
            {
                GetLocation(utf8, reader.TokenStartIndex, out line, out column);
                return true;
            }
        }

        line = 0;
        column = 0;
        return false;
    }

    private static void GetLocation(byte[] utf8, long byteOffset, out long line, out long column)
    {
        line = 1;
        column = 1;
        int limit = (int)Math.Clamp(byteOffset, 0, utf8.Length);
        for (int index = 0; index < limit; index++)
        {
            if (utf8[index] == (byte)'\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
        }
    }

    private static bool ReadPatterns(
        JsonElement parent,
        string name,
        List<string> patterns,
        out string? error,
        string section = "files")
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase(name, out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.Array)
        {
            error = $"{section}.{name} must be an array of non-empty strings.";
            return false;
        }

        foreach (JsonElement pattern in element.EnumerateArray())
        {
            if (pattern.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(pattern.GetString()))
            {
                error = $"{section}.{name} must be an array of non-empty strings.";
                return false;
            }

            patterns.Add(pattern.GetString()!);
        }

        return true;
    }

    private static bool ReadOperatorSpacing(
        JsonElement parent,
        string name,
        ref OperatorSpacingStyle? style,
        out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase(name, out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            error = $"spacing.{name} must be a string.";
            return false;
        }

        string? value = element.GetString();
        if (string.Equals(value, "beforeAndAfter", StringComparison.OrdinalIgnoreCase))
        {
            style = OperatorSpacingStyle.BeforeAndAfter;
            return true;
        }

        if (string.Equals(value, "before", StringComparison.OrdinalIgnoreCase))
        {
            style = OperatorSpacingStyle.Before;
            return true;
        }

        if (string.Equals(value, "after", StringComparison.OrdinalIgnoreCase))
        {
            style = OperatorSpacingStyle.After;
            return true;
        }

        if (string.Equals(value, "none", StringComparison.OrdinalIgnoreCase))
        {
            style = OperatorSpacingStyle.None;
            return true;
        }

        error = $"spacing.{name} must be 'beforeAndAfter', 'before', 'after', or 'none'.";
        return false;
    }

    private static bool ReadListWrap(
        JsonElement parent,
        string name,
        ref ListWrapStyle style,
        out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase(name, out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            error = $"wrapping.{name} must be a string.";
            return false;
        }

        string? value = element.GetString();
        if (string.Equals(value, "preserve", StringComparison.OrdinalIgnoreCase))
        {
            style = ListWrapStyle.Preserve;
            return true;
        }

        if (string.Equals(value, "onePerLine", StringComparison.OrdinalIgnoreCase))
        {
            style = ListWrapStyle.OnePerLine;
            return true;
        }

        if (string.Equals(value, "wrapWhenNeeded", StringComparison.OrdinalIgnoreCase))
        {
            style = ListWrapStyle.WrapWhenNeeded;
            return true;
        }

        error = $"wrapping.{name} must be 'preserve', 'onePerLine', or 'wrapWhenNeeded'.";
        return false;
    }

    private static bool ReadAssignmentBreakPreference(
        JsonElement parent,
        ref AssignmentBreakPreference preference,
        out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase("assignmentBreakPreference", out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            error = "wrapping.assignmentBreakPreference must be a string.";
            return false;
        }

        string? value = element.GetString();
        if (string.Equals(value, "default", StringComparison.OrdinalIgnoreCase))
        {
            preference = AssignmentBreakPreference.Default;
            return true;
        }

        if (string.Equals(value, "preserveLeft", StringComparison.OrdinalIgnoreCase))
        {
            preference = AssignmentBreakPreference.PreserveLeft;
            return true;
        }

        error = "wrapping.assignmentBreakPreference must be 'default' or 'preserveLeft'.";
        return false;
    }

    private static bool ReadClosingDelimiters(
        JsonElement parent,
        bool strict,
        List<string> warnings,
        ref ImmutableDictionary<WrappingCategory, ClosingDelimiterPlacement> categories,
        ref ImmutableDictionary<(WrappingCategory Category, int Index), ClosingDelimiterPlacement> overrides,
        out string? error)
    {
        error = null;
        if (parent.TryGetPropertyIgnoreCase("closingDelimiters", out JsonElement categoryElement))
        {
            if (categoryElement.ValueKind != JsonValueKind.Object)
            {
                error = "wrapping.closingDelimiters must be an object.";
                return false;
            }

            string? propertiesError = CheckProperties(categoryElement, strict, warnings, ClosingDelimiterPropertyNames);
            if (propertiesError != null)
            {
                error = propertiesError;
                return false;
            }

            foreach ((string name, WrappingCategory category) in ClosingDelimiterCategories)
            {
                if (!categoryElement.TryGetPropertyIgnoreCase(name, out JsonElement placementElement))
                {
                    continue;
                }

                if (!TryReadClosingDelimiterPlacement(placementElement, out ClosingDelimiterPlacement placement))
                {
                    error = $"wrapping.closingDelimiters.{name} must be 'nextLine', 'sameLine', or 'preserve'.";
                    return false;
                }

                categories = categories.SetItem(category, placement);
            }
        }

        if (!parent.TryGetPropertyIgnoreCase("closingDelimiterOverrides", out JsonElement overridesElement))
        {
            return true;
        }

        if (overridesElement.ValueKind != JsonValueKind.Array)
        {
            error = "wrapping.closingDelimiterOverrides must be an array.";
            return false;
        }

        int entryIndex = 0;
        foreach (JsonElement entry in overridesElement.EnumerateArray())
        {
            string itemPrefix = $"wrapping.closingDelimiterOverrides[{entryIndex}]";
            if (entry.ValueKind != JsonValueKind.Object)
            {
                error = $"{itemPrefix} must be an object.";
                return false;
            }

            string? entryPropertiesError = CheckProperties(entry, strict, warnings, "category", "index", "placement");
            if (entryPropertiesError != null)
            {
                error = entryPropertiesError;
                return false;
            }

            if (!entry.TryGetPropertyIgnoreCase("category", out JsonElement categoryNameElement)
                || categoryNameElement.ValueKind != JsonValueKind.String
                || !TryGetWrappingCategory(categoryNameElement.GetString()!, out WrappingCategory category))
            {
                error = $"{itemPrefix}.category must name a supported wrapping category.";
                return false;
            }

            if (!entry.TryGetPropertyIgnoreCase("index", out JsonElement listIndexElement)
                || listIndexElement.ValueKind != JsonValueKind.Number
                || !listIndexElement.TryGetInt32(out int listIndex)
                || listIndex < 0)
            {
                error = $"{itemPrefix}.index must be a non-negative integer.";
                return false;
            }

            if (!entry.TryGetPropertyIgnoreCase("placement", out JsonElement listPlacementElement)
                || !TryReadClosingDelimiterPlacement(listPlacementElement, out ClosingDelimiterPlacement placement))
            {
                error = $"{itemPrefix}.placement must be 'nextLine', 'sameLine', or 'preserve'.";
                return false;
            }

            var key = (category, listIndex);
            if (overrides.ContainsKey(key))
            {
                error = $"{itemPrefix} duplicates the closing delimiter override for {category} list {listIndex}.";
                return false;
            }

            overrides = overrides.Add(key, placement);
            entryIndex++;
        }

        return true;
    }

    private static bool TryReadClosingDelimiterPlacement(JsonElement element, out ClosingDelimiterPlacement placement)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            switch (element.GetString()?.ToLowerInvariant())
            {
                case "nextline":
                    placement = ClosingDelimiterPlacement.NextLine;
                    return true;
                case "sameline":
                    placement = ClosingDelimiterPlacement.SameLine;
                    return true;
                case "preserve":
                    placement = ClosingDelimiterPlacement.Preserve;
                    return true;
            }
        }

        placement = default;
        return false;
    }

    private static bool TryGetWrappingCategory(string name, out WrappingCategory category)
    {
        foreach ((string categoryName, WrappingCategory value) in ClosingDelimiterCategories)
        {
            if (string.Equals(categoryName, name, StringComparison.OrdinalIgnoreCase))
            {
                category = value;
                return true;
            }
        }

        category = default;
        return false;
    }

    private static bool ReadControlHeaders(
        JsonElement parent,
        bool strict,
        List<string> warnings,
        ref ImmutableDictionary<ControlHeaderKind, ControlHeaderWrappingOptions> controlHeaders,
        out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase("controlHeaders", out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            error = "wrapping.controlHeaders must be an object.";
            return false;
        }

        string[] headerNames = ControlHeaderKinds.Select(header => header.Name).ToArray();
        string? propertiesError = CheckProperties(element, strict, warnings, headerNames);
        if (propertiesError != null)
        {
            error = propertiesError;
            return false;
        }

        foreach ((string name, ControlHeaderKind kind) in ControlHeaderKinds)
        {
            if (!element.TryGetPropertyIgnoreCase(name, out JsonElement headerElement))
            {
                continue;
            }

            string prefix = $"wrapping.controlHeaders.{name}";
            if (headerElement.ValueKind != JsonValueKind.Object)
            {
                error = $"{prefix} must be an object.";
                return false;
            }

            string? headerPropertiesError = CheckProperties(headerElement, strict, warnings, "style", "alignment", "indentation");
            if (headerPropertiesError != null)
            {
                error = headerPropertiesError;
                return false;
            }

            ControlHeaderWrappingOptions configured = controlHeaders.TryGetValue(kind, out ControlHeaderWrappingOptions? existing)
                ? existing
                : ControlHeaderWrappingOptions.Default;
            ListWrapStyle style = configured.Style;
            ControlHeaderAlignment alignment = configured.Alignment;
            int indentation = configured.Indentation;

            if (headerElement.TryGetPropertyIgnoreCase("style", out JsonElement styleElement))
            {
                if (styleElement.ValueKind != JsonValueKind.String)
                {
                    error = $"{prefix}.style must be a string.";
                    return false;
                }

                switch (styleElement.GetString()?.ToLowerInvariant())
                {
                    case "preserve":
                        style = ListWrapStyle.Preserve;
                        break;
                    case "oneperline":
                        style = ListWrapStyle.OnePerLine;
                        break;
                    case "wrapwhenneeded":
                        style = ListWrapStyle.WrapWhenNeeded;
                        break;
                    default:
                        error = $"{prefix}.style must be 'preserve', 'onePerLine', or 'wrapWhenNeeded'.";
                        return false;
                }
            }

            if (headerElement.TryGetPropertyIgnoreCase("alignment", out JsonElement alignmentElement))
            {
                if (alignmentElement.ValueKind != JsonValueKind.String)
                {
                    error = $"{prefix}.alignment must be a string.";
                    return false;
                }

                switch (alignmentElement.GetString()?.ToLowerInvariant())
                {
                    case "indent":
                        alignment = ControlHeaderAlignment.Indent;
                        break;
                    case "beforeopenparen":
                        alignment = ControlHeaderAlignment.BeforeOpenParen;
                        break;
                    case "afteropenparen":
                        alignment = ControlHeaderAlignment.AfterOpenParen;
                        break;
                    default:
                        error = $"{prefix}.alignment must be 'indent', 'beforeOpenParen', or 'afterOpenParen'.";
                        return false;
                }
            }

            if (headerElement.TryGetPropertyIgnoreCase("indentation", out JsonElement indentationElement))
            {
                if (indentationElement.ValueKind != JsonValueKind.Number
                    || !indentationElement.TryGetInt32(out indentation)
                    || indentation is < 0 or > 2)
                {
                    error = $"{prefix}.indentation must be 0, 1, or 2.";
                    return false;
                }
            }

            controlHeaders = controlHeaders.SetItem(
                kind,
                configured with { Style = style, Alignment = alignment, Indentation = indentation });
        }

        return true;
    }

    private static bool ReadWidthOverrides(
        JsonElement parent,
        bool strict,
        List<string> warnings,
        ref ImmutableDictionary<WrappingCategory, int> widths,
        out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase("widths", out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            error = "wrapping.widths must be an object.";
            return false;
        }

        string? propertiesError = CheckProperties(element, strict, warnings, WrappingWidthPropertyNames);
        if (propertiesError != null)
        {
            error = propertiesError;
            return false;
        }

        foreach ((string name, WrappingCategory category) in WrappingWidthCategories)
        {
            if (!element.TryGetPropertyIgnoreCase(name, out JsonElement widthElement))
            {
                continue;
            }

            if (widthElement.ValueKind != JsonValueKind.Number
                || !widthElement.TryGetInt32(out int width)
                || width < 1)
            {
                error = $"wrapping.widths.{name} must be a positive integer.";
                return false;
            }

            widths = widths.SetItem(category, width);
        }

        return true;
    }

    private static bool ReadBrace(
        JsonElement parent,
        string name,
        ref BracePlacement placement,
        out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase(name, out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            error = $"braces.{name} must be a string.";
            return false;
        }

        string? value = element.GetString();
        if (string.Equals(value, "preserve", StringComparison.OrdinalIgnoreCase))
        {
            placement = BracePlacement.Preserve;
            return true;
        }

        if (string.Equals(value, "sameLine", StringComparison.OrdinalIgnoreCase))
        {
            placement = BracePlacement.SameLine;
            return true;
        }

        if (string.Equals(value, "nextLine", StringComparison.OrdinalIgnoreCase))
        {
            placement = BracePlacement.NextLine;
            return true;
        }

        error = $"braces.{name} must be 'preserve', 'sameLine', or 'nextLine'.";
        return false;
    }

    private static bool ReadOptionalBoolean(JsonElement parent, string name, ref bool? value, out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase(name, out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.True && element.ValueKind != JsonValueKind.False)
        {
            error = $"{name} must be a boolean.";
            return false;
        }

        value = element.GetBoolean();
        return true;
    }

    private static bool ReadBoolean(JsonElement parent, string name, ref bool value, out string? error)
    {
        error = null;
        if (!parent.TryGetPropertyIgnoreCase(name, out JsonElement element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.True && element.ValueKind != JsonValueKind.False)
        {
            error = $"{name} must be a boolean.";
            return false;
        }

        value = element.GetBoolean();
        return true;
    }

    private static bool TryGetPropertyIgnoreCase(this JsonElement parent, string name, out JsonElement element)
    {
        element = default;
        if (parent.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        bool found = false;
        foreach (JsonProperty property in parent.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                element = property.Value;
                found = true;
            }
        }

        return found;
    }

    private static string? CheckProperties(
        JsonElement element,
        bool strict,
        List<string> warnings,
        params string[] supported)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            bool found = false;
            foreach (string name in supported)
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                if (strict)
                {
                    return $"Unsupported configuration setting '{property.Name}'.";
                }

                warnings.Add($"Unknown configuration setting '{property.Name}'; ignored.");
            }
        }

        return null;
    }

    private static FormatConfigResult Invalid(string error)
    {
        return new FormatConfigResult(null, error);
    }
}
