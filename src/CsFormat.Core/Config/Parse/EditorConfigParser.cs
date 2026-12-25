using System.Globalization;
using CsFormat.Core.Format;

namespace CsFormat.Core.Config.Parse;

public static class EditorConfigParser
{
    public static FormatOptions Parse(string sourcePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        string fullSourcePath = Path.GetFullPath(sourcePath);
        string? directory = Path.GetDirectoryName(fullSourcePath);
        var configs = new List<(string Directory, string Text)>();
        while (!string.IsNullOrEmpty(directory))
        {
            string configPath = Path.Combine(directory, ".editorconfig");
            if (File.Exists(configPath))
            {
                string text;
                try
                {
                    text = File.ReadAllText(configPath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    directory = Directory.GetParent(directory)?.FullName;
                    continue;
                }

                configs.Add((directory, text));
                if (HasRootMarker(text))
                {
                    break;
                }
            }

            directory = Directory.GetParent(directory)?.FullName;
        }

        FormatOptions options = new();
        for (int index = configs.Count - 1; index >= 0; index--)
        {
            (string configDirectory, string text) = configs[index];
            string relativePath = Path.GetRelativePath(configDirectory, fullSourcePath)
                .Replace(Path.DirectorySeparatorChar, '/');
            options = Apply(text, relativePath, options);
        }

        return options;
    }

    private static bool HasRootMarker(string text)
    {
        bool inSection = false;
        foreach (string sourceLine in text.Split('\n'))
        {
            string line = sourceLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                inSection = true;
                continue;
            }

            if (inSection)
            {
                continue;
            }

            int separator = line.IndexOf('=');
            if (separator > 0
                && line[..separator].Trim().Equals("root", StringComparison.OrdinalIgnoreCase)
                && line[(separator + 1)..].Trim().Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static FormatOptions Apply(string text, string relativePath, FormatOptions options)
    {
        string fileName = Path.GetFileName(relativePath);
        string? section = null;
        bool applies = true;
        foreach (string sourceLine in text.Split('\n'))
        {
            string line = sourceLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                string candidate = section.Contains('/') ? relativePath : fileName;
                applies = MatchesGlob(section, candidate);
                continue;
            }

            int separator = line.IndexOf('=');
            if (separator < 1 || section != null && !applies)
            {
                continue;
            }

            string key = line[..separator].Trim();
            string value = line[(separator + 1)..].Trim();
            options = ApplyOption(options, key, value);
        }

        return options;
    }

    private static FormatOptions ApplyOption(FormatOptions options, string key, string value)
    {
        if (key.Equals("indent_style", StringComparison.OrdinalIgnoreCase))
        {
            if (value.Equals("tab", StringComparison.OrdinalIgnoreCase))
            {
                return options with { UseTabs = true };
            }

            if (value.Equals("space", StringComparison.OrdinalIgnoreCase))
            {
                return options with { UseTabs = false };
            }
        }
        else if (key.Equals("indent_size", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int indentSize)
            && indentSize > 0)
        {
            return options with { IndentSize = indentSize };
        }
        else if (key.Equals("tab_width", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int tabWidth)
            && tabWidth > 0)
        {
            return options with { TabWidth = tabWidth };
        }
        else if (key.Equals("end_of_line", StringComparison.OrdinalIgnoreCase))
        {
            if (value.Equals("lf", StringComparison.OrdinalIgnoreCase))
            {
                return options with { NewLine = "\n" };
            }

            if (value.Equals("crlf", StringComparison.OrdinalIgnoreCase))
            {
                return options with { NewLine = "\r\n" };
            }
        }
        else if (key.Equals("insert_final_newline", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool finalNewline))
        {
            return options with { FinalNewline = finalNewline };
        }
        else if (key.Equals("csharp_new_line_before_open_brace", StringComparison.OrdinalIgnoreCase))
        {
            return ApplyBracePlacement(options, value);
        }
        else if (key.Equals("csharp_new_line_before_else", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool newLineBeforeElse))
        {
            return options with { NewLineBeforeElse = newLineBeforeElse };
        }
        else if (key.Equals("csharp_new_line_before_catch", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool newLineBeforeCatch))
        {
            return options with { NewLineBeforeCatch = newLineBeforeCatch };
        }
        else if (key.Equals("csharp_new_line_before_finally", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool newLineBeforeFinally))
        {
            return options with { NewLineBeforeFinally = newLineBeforeFinally };
        }
        else if (key.Equals("csharp_new_line_before_while", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool newLineBeforeWhile))
        {
            return options with { NewLineBeforeWhile = newLineBeforeWhile };
        }
        else if (key.Equals("csharp_new_line_between_query_expression_clauses", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool newLineBetweenQueryClauses))
        {
            return options with { NewLineBetweenQueryClauses = newLineBetweenQueryClauses };
        }
        else if (key.Equals("csharp_space_around_binary_operators", StringComparison.OrdinalIgnoreCase))
        {
            return ApplyBinaryOperatorSpacing(options, value);
        }
        else if (key.Equals("csharp_space_after_comma", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool spaceAfterComma))
        {
            return options with { SpaceAfterComma = spaceAfterComma };
        }
        else if (key.Equals("csharp_space_after_cast", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool spaceAfterCast))
        {
            return options with { SpaceAfterCast = spaceAfterCast };
        }
        else if (key.Equals("csharp_space_after_keywords_in_control_flow_statements", StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(value, out bool spaceAfterControlKeyword))
        {
            return options with { SpaceAfterControlKeyword = spaceAfterControlKeyword };
        }
        else if (key.Equals("max_line_length", StringComparison.OrdinalIgnoreCase))
        {
            if (value.Equals("off", StringComparison.OrdinalIgnoreCase))
            {
                return options with { LineWidth = 0 };
            }

            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int lineWidth)
                && lineWidth > 0)
            {
                return options with { LineWidth = lineWidth };
            }
        }

        return options;
    }

    private static FormatOptions ApplyBinaryOperatorSpacing(FormatOptions options, string value)
    {
        if (value.Equals("before_and_after", StringComparison.OrdinalIgnoreCase))
        {
            return options with { BinaryOperatorSpacing = OperatorSpacingStyle.BeforeAndAfter };
        }

        if (value.Equals("before", StringComparison.OrdinalIgnoreCase))
        {
            return options with { BinaryOperatorSpacing = OperatorSpacingStyle.Before };
        }

        if (value.Equals("after", StringComparison.OrdinalIgnoreCase))
        {
            return options with { BinaryOperatorSpacing = OperatorSpacingStyle.After };
        }

        if (value.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return options with { BinaryOperatorSpacing = OperatorSpacingStyle.None };
        }

        return options;
    }

    private static FormatOptions ApplyBracePlacement(FormatOptions options, string value)
    {
        if (value.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            return options with { Braces = CreateBraceOptions(BracePlacement.NextLine) };
        }

        if (value.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return options with { Braces = CreateBraceOptions(BracePlacement.SameLine) };
        }

        BraceOptions braces = CreateBraceOptions(BracePlacement.SameLine);
        bool matched = false;
        foreach (string rawCategory in value.Split(','))
        {
            switch (rawCategory.Trim().ToLowerInvariant())
            {
                case "types":
                    braces = braces with { Types = BracePlacement.NextLine };
                    matched = true;
                    break;
                case "methods":
                case "local_functions":
                    braces = braces with { Methods = BracePlacement.NextLine };
                    matched = true;
                    break;
                case "properties":
                case "accessors":
                case "events":
                case "indexers":
                    braces = braces with { Accessors = BracePlacement.NextLine };
                    matched = true;
                    break;
                case "control_blocks":
                    braces = braces with
                    {
                        ControlBlocks = BracePlacement.NextLine,
                        IfStatements = BracePlacement.NextLine,
                        Loops = BracePlacement.NextLine,
                        SwitchStatements = BracePlacement.NextLine
                    };
                    matched = true;
                    break;
                case "lambdas":
                    braces = braces with { Lambdas = BracePlacement.NextLine };
                    matched = true;
                    break;
                case "anonymous_methods":
                    braces = braces with { AnonymousMethods = BracePlacement.NextLine };
                    matched = true;
                    break;
                case "anonymous_types":
                case "object_collection_array_initializers":
                    braces = braces with { Initializers = BracePlacement.NextLine };
                    matched = true;
                    break;
            }
        }

        return matched ? options with { Braces = braces } : options;
    }

    private static BraceOptions CreateBraceOptions(BracePlacement placement)
    {
        return new BraceOptions
        {
            Types = placement,
            Methods = placement,
            Accessors = placement,
            ControlBlocks = placement,
            Initializers = placement,
            Namespaces = placement,
            Lambdas = placement,
            AnonymousMethods = placement,
            IfStatements = placement,
            Loops = placement,
            SwitchStatements = placement
        };
    }

    private static bool MatchesGlob(string pattern, string path)
    {
        int openBrace = pattern.IndexOf('{');
        if (openBrace >= 0)
        {
            int closeBrace = FindMatchingBrace(pattern, openBrace);
            if (closeBrace > openBrace)
            {
                string prefix = pattern[..openBrace];
                string suffix = pattern[(closeBrace + 1)..];
                List<string>? alternatives = GetAlternatives(pattern, openBrace + 1, closeBrace);
                if (alternatives != null)
                {
                    foreach (string alternative in alternatives)
                    {
                        if (MatchesGlob(prefix + alternative + suffix, path))
                        {
                            return true;
                        }
                    }

                    return false;
                }
            }
        }

        var memo = new Dictionary<long, bool>();
        return Match(0, 0);

        bool Match(int patternIndex, int pathIndex)
        {
            long key = ((long)patternIndex << 32) | (uint)pathIndex;
            if (memo.TryGetValue(key, out bool result))
            {
                return result;
            }

            if (patternIndex == pattern.Length)
            {
                result = pathIndex == path.Length;
            }
            else if (pattern[patternIndex] == '*')
            {
                bool doubleStar = patternIndex + 1 < pattern.Length && pattern[patternIndex + 1] == '*';
                int nextPattern = patternIndex + (doubleStar ? 2 : 1);
                result = Match(nextPattern, pathIndex);
                if (!result && doubleStar && nextPattern < pattern.Length && pattern[nextPattern] == '/')
                {
                    result = Match(nextPattern + 1, pathIndex);
                }

                for (int index = pathIndex; !result && index < path.Length; index++)
                {
                    if (!doubleStar && path[index] == '/')
                    {
                        break;
                    }

                    result = Match(nextPattern, index + 1);
                }
            }
            else if (pattern[patternIndex] == '?')
            {
                result = pathIndex < path.Length
                    && path[pathIndex] != '/'
                    && Match(patternIndex + 1, pathIndex + 1);
            }
            else if (pattern[patternIndex] == '['
                && TryMatchCharacterClass(pattern, patternIndex, path, pathIndex, out int nextPattern))
            {
                result = pathIndex < path.Length
                    && path[pathIndex] != '/'
                    && nextPattern > patternIndex
                    && IsCharacterClassMatch(pattern, patternIndex, nextPattern, path[pathIndex])
                    && Match(nextPattern + 1, pathIndex + 1);
            }
            else
            {
                result = pathIndex < path.Length
                    && pattern[patternIndex] == path[pathIndex]
                    && Match(patternIndex + 1, pathIndex + 1);
            }

            memo[key] = result;
            return result;
        }
    }

    private static int FindMatchingBrace(string pattern, int openBrace)
    {
        int depth = 0;
        for (int index = openBrace; index < pattern.Length; index++)
        {
            if (pattern[index] == '{')
            {
                depth++;
            }
            else if (pattern[index] == '}' && --depth == 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static List<string>? GetAlternatives(string pattern, int start, int end)
    {
        var alternatives = new List<string>();
        int segmentStart = start;
        int depth = 0;
        for (int index = start; index <= end; index++)
        {
            if (index == end || pattern[index] == ',' && depth == 0)
            {
                alternatives.Add(pattern[segmentStart..index]);
                segmentStart = index + 1;
            }
            else if (pattern[index] == '{')
            {
                depth++;
            }
            else if (pattern[index] == '}')
            {
                depth--;
            }
        }

        return alternatives.Count > 1 ? alternatives : null;
    }

    private static bool TryMatchCharacterClass(
        string pattern,
        int patternIndex,
        string path,
        int pathIndex,
        out int nextPattern)
    {
        nextPattern = pattern.IndexOf(']', patternIndex + 1);
        return nextPattern > patternIndex + 1 && pathIndex < path.Length;
    }

    private static bool IsCharacterClassMatch(string pattern, int patternIndex, int nextPattern, char value)
    {
        int contentStart = patternIndex + 1;
        bool negated = pattern[contentStart] == '!' || pattern[contentStart] == '^';
        if (negated)
        {
            contentStart++;
        }

        bool matched = false;
        for (int index = contentStart; index < nextPattern; index++)
        {
            if (index + 2 < nextPattern && pattern[index + 1] == '-')
            {
                matched |= value >= pattern[index] && value <= pattern[index + 2];
                index += 2;
            }
            else
            {
                matched |= value == pattern[index];
            }
        }

        return negated ? !matched : matched;
    }
}
